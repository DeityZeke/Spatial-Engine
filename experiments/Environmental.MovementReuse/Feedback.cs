using static System.Math;
using Rooms;
using ThroughFlow;
using World=Rooms.World;
namespace Movement;

enum Guard { Full, Certified, Stale }
sealed class Feedback
{
    public static readonly string[] Names=["still","momentum","thermal"];
    public const int Steps=220;
    public readonly World W;
    public int Skips;
    readonly Guard guard;
    readonly string name;
    bool live;
    public Feedback(string name,Guard guard)
    {
        this.name=name;this.guard=guard;
        W=new(new Scene(name,2,Scene.Chain(2),[],[]),Strategy.Independent);
        W.Prepare([new Edit(0,2)]);
    }

    public void Step(int t)
    {
        Forcing f=new(200,name=="thermal"&&t is >=30 and <130?1200:0,
            t is >=35 and <55?1:0,name=="momentum"&&t==30?.30:0);
        if(f.Impulse!=0||f.Heat!=0)live=true;
        // Exact rest proof only. Once disturbed the full solver owns every
        // subsequent update, including cooling after the heater switches off.
        if(guard==Guard.Full||t==0||guard==Guard.Certified&&live||
            guard==Guard.Stale&&t<=31)
        {
            W.Advance(f);
            return;
        }
        Skips++;
        foreach(var z in W.Rooms)W.Div=Max(W.Div,z.TransferInterior());
        if(!(W.Div<=1e-5))throw new InvalidDataException("held flow divergence");
        W.Edges[0].Transfer();
        // Same source stencil as EF.3A World.Advance, source owner zero.
        var r=W.Rooms[0];
        for(int k=2;k<6;k++)
        for(int x=2;x<6;x++)
        {
            int i=r.At(x,0,k);
            r.Heat[i]+=f.Heat*.1/(16*(1206*.25*.25*.25));
            r.Mass[i]+=f.Smoke*.1/16;
        }
        foreach(var z in W.Rooms)z.Apply();
    }

    public static void Audit(Csv csv)
    {
        foreach(var name in Names)
        foreach(var mode in new[]{Guard.Certified,Guard.Stale})
        {
            Feedback reference=new(name,Guard.Full),candidate=new(name,mode);
            double u=0,p=0,temp=0,dye=0,air=0,err=0;
            for(int t=0;t<Steps;t++)
            {
                reference.Step(t);candidate.Step(t);
                double mass=0,heat=0;
                for(int j=0;j<2;j++)
                {
                    var a=candidate.W.Rooms[j];var b=reference.W.Rooms[j];
                    foreach(int i in a.Cells)
                    {
                        mass+=a.M[i];heat+=a.T[i]*1206*.25*.25*.25;
                        u=Max(u,Max(Abs(a.U[i]-b.U[i]),Max(Abs(a.V[i]-b.V[i]),Abs(a.W[i]-b.W[i]))));
                        p=Max(p,Abs(a.P[i]-b.P[i]));
                        temp=Max(temp,Abs(a.T[i]-b.T[i]));
                        dye=Max(dye,Abs(a.M[i]-b.M[i]));
                    }
                }
                double supplied=name=="thermal"?Clamp(t-29,0,100)*120:0;
                err=Max(err,Max(Abs(heat-supplied)/Max(1,supplied),Abs(mass-Clamp(t-34,0,20)*.1)));
                var flux=candidate.W.Edges[0].Flux;
                air+=flux.Forward+flux.Back;
            }
            bool exact=u==0&&p==0&&temp==0&&dye==0;
            if(!(err<1e-8)||exact!=(mode==Guard.Certified||name=="still"))
                throw new InvalidDataException($"{mode} {name} error {err}, velocity {u}");
            csv.Write("feedback","scene,policy,steps,skips,fullSweeps,sweeps,speedError,pressureError,temperatureError,smokeError,grossVolume,ledger,exact",
                name,mode,Steps,candidate.Skips,reference.W.RoomSweeps,candidate.W.RoomSweeps,u,p,temp,dye,air,err,exact);
        }
    }
}
