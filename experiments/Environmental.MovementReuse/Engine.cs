using System.Diagnostics;
using static System.Math;
namespace ThroughFlow;

sealed class Engine
{
    public readonly World W;
    public readonly Trial Trial;
    public readonly Policy Policy;
    public readonly Channel[] Channels;
    public int Projections,Iterations,Reused,Missed,Changes,Builds,Longest,Run,Refresh,Steady;
    public long ProjectionTime,PreparationTime,TransportTime,ObservationTime,DecideTime;
    public double Through,Reverse,Read;
    public bool Skip,Changed;
    public Drivers Prior;
    double[]? view;
    double held;
    int inletCount;
    double positive,negative;
    public long Backing=>W.Payload+W.Extra+16L*W.N*(Channels.Length-1);
    public Engine(Trial trial,Policy policy)
    {
        Trial=trial;Policy=policy;
        W=new(trial.Grid);
        if(trial.Name=="exact")W.SeedPlug();
        Channels=new Channel[trial.Channels];
        for(int j=0;j<Channels.Length;j++)Channels[j]=new(W,j==0);
        inletCount=W.Rooms[0].Plane;
    }
    public void Step(int t,bool instrument=false)
    {
        long Clock()=>instrument?Stopwatch.GetTimestamp():0;
        long start=Clock();
        var next=Trial.At(t);
        Changed=next!=Prior;
        bool structural=next.Stage!=Prior.Stage||next.Slide!=Prior.Slide;
        if(Changed)
        {
            W.ApplyDrivers(next,Prior);
            if(t>=0)Changes++;
        }
        // Structural changes always invalidate addresses. Convergence alone
        // is an intentionally blind control for nonstructural changes.
        Skip=t>=0&&!structural&&(Policy switch
        {
            Policy.Full=>false,
            Policy.Fixed=>!Changed&&Run<15,
            Policy.Convergence=>Steady>=4,
            Policy.Dependency=>!Changed,
            _=>!Changed&&Steady>=4
        });
        if(Skip&&Changed)Missed++;
        Prior=next;
        long a=Clock();
        if(!Skip)
        {
            if(Changed)Steady=0;
            if(t>=0&&Steady>=4&&!Changed)Refresh++;
            W.Project(next.Fan?1:0,false);
            Steady=W.Change<=1e-10?Steady+1:0;
            positive=negative=0;
            for(int i=0;i<inletCount;i++)
            {
                double v=W.U[i];
                positive+=Max(v,0)*Case.Dt*W.Area;
                negative+=Max(-v,0)*Case.Dt*W.Area;
            }
            if(t>=0)
            {
                Projections++;
                Iterations+=W.Iterations;
            }
            Run=0;
        }
        else
        {
            Reused++;
            Longest=Max(Longest,++Run);
        }
        long b=Clock();
        if(Run==1&&Policy is Policy.Flux or Policy.Weights)
        {
            W.Prepare(Policy);
            Builds++;
        }
        long d=Clock();
        if(t>=0){Through+=positive;Reverse+=negative;}
        for(int j=0;j<Channels.Length;j++)
        {
            // Extra passive channels begin empty on their release tick.
            if(j>0&&t<7*j)break;
            var ch=Channels[j];
            if(j>0)ch.Stores.CopyTo(W.Rooms,0);
            ch.Move(W,t,Trial.Mark(t,j),Skip?Policy:Policy.Full);
        }
        if(Channels.Length>1)Channels[0].Stores.CopyTo(W.Rooms,0);
        long e=Clock();
        if(t>=0&&Trial.Name=="readers")
        {
            if(t==43)
            {
                view=(double[])W.U.Clone();
                held=view.Sum();
            }
            if(t is >=43 and <230)Read+=W.Rooms[0].Dye[1];
            if(t is >=60 and <190)
                foreach(var r in W.Rooms)Read+=r.Dye.Max();
            if(t==230)
            {
                W.Check(view!.Sum()==held,"held snapshot");
                view=null;
            }
        }
        if(instrument)
        {
            ObservationTime+=Clock()-e;
            DecideTime+=a-start;
            ProjectionTime+=b-a;
            PreparationTime+=d-b;
            TransportTime+=e-d;
        }
    }
}
