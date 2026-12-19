using System.Diagnostics;
using static System.Math;
namespace ThroughFlow;

sealed class Replay
{
    public long Setup, Formation, Edit, Projection, Transfer, Observe;
    public double Read;
    public int Views;
    public long Held;
    public long[] Samples=[];
    public World Run(Case c,bool phases=false,Audit? audit=null)
    {
        long Clock()=>phases?Stopwatch.GetTimestamp():0;
        if(phases)Samples=new long[c.Duration];
        long start=Clock();
        World w=new(c);
        Setup=Clock()-start;
        double[]? first=null, latest=null;
        double digest=0;
        start=Clock();
        for(int t=-Case.Formation;t<c.Duration;t++)
        {
            long a=Clock();
            w.Configure(c.Stage(t));
            long b=Clock();
            w.Project(t,audit!=null,phases&&t>=0);
            long d=Clock();
            w.Transport(t==0);
            long e=Clock();
            if(t==-1)
            {
                w.Check(w.Change<=1e-8&&w.U[0]>0,"establishment");
                Formation=e-start;
            }
            if(t>=0)
            {
                if(c.Views==1)
                {
                    foreach(var r in w.Rooms)Read+=r.Dye[r.Size/2];
                }
                if(c.Views==2 && t%4==0)
                {
                    latest=new double[w.N*2+w.U.Length];
                    foreach(var r in w.Rooms)
                    {
                        r.Pressure.CopyTo(latest,r.Start);
                        r.Dye.CopyTo(latest,w.N+r.Start);
                    }
                    w.U.CopyTo(latest,w.N*2);
                    if(first==null)
                    {
                        first=latest;
                        digest=first.Sum();
                    }
                    Read+=latest[w.N+t%w.N];
                    Views++;
                    Held=latest.LongLength*16;
                }
                if(phases)
                {
                    long f=Clock();
                    Samples[t]=f-a;
                    Edit+=b-a;
                    Projection+=d-b;
                    Transfer+=e-d;
                    Observe+=f-e;
                }
            }
            audit?.Step(w,t);
        }
        if(first!=null)w.Check(first.Sum()==digest,"mutated observation");
        GC.KeepAlive(latest);
        return w;
    }
}
