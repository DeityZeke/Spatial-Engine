using Micro;
using System.Runtime.CompilerServices;
namespace Baseline;
static partial class Program
{
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void RetainFields(int mask,ScalarPacking pack,int[] source)
    {
        const int n=1024;
        var writers=new ScalarWriter[n];
        var prior=new ScalarView[n];
        long start=Live();
        for(int i=0;i<n;i++)writers[i]=new(default,256,source,pack);
        long resident=Live()-start;
        for(int i=0;i<n;i++){
            prior[i]=writers[i].Acquire();
            writers[i].Set(0,-1);writers[i].Publish();
        }
        long held=Live()-start;
        int payload=prior[0].Bytes;
        Array.Clear(prior);
        long current=Live()-start;
        Check(resident>0&&current>0&&held>current,"scalar ownership");
        Log(new{kind="fields",mask,pack=pack.ToString(),n,payload,resident,held,current,live=(double)resident/n});
        GC.KeepAlive(writers);GC.KeepAlive(prior);GC.KeepAlive(source);
    }

    // Instrumented latency distributions only, excluded from canonical timing screens.
    static void Audit()
    {
        foreach(int mask in worker==1?Enumerable.Range(0,8):Enumerable.Range(0,8).Reverse())
            foreach(var pack in Enum.GetValues<ScalarPacking>())RetainFields(mask,pack,Values(mask));
        foreach(string m in worker==1?Orders:Orders.Reverse()){
            var owner=Roots(m,4096);
            var samples=new long[8192];
            for(int i=-1024;i<samples.Length;i++){
                var t=Now();
                owner.Set(new(1,0,0),(i&1)==0?Occupied:Empty);
                long result=owner.Read(true).Revision;
                long elapsed=Now()-t;
                sink^=result;
                if(i>=0)samples[i]=elapsed;
            }
            Log(new{kind="latency",m,samples});
        }
        foreach(var mode in Enum.GetValues<Discovery>()){
            var w=new Writer(mode:mode);
            w.Set(new(-1,0,0),Nonresident);w.Set(new(1048576,0,0),Occupied);
            var v=w.Publish();
            var ray=new VoxelRay(new(-2,.5,.5),new(1,0,0),1048580);
            var hit=v.Cast(Bounds,ray);
            Check(hit.Proof==RayProof.Unresolved&&hit.Candidate?.Cell.X==1048576,"gap");
            var stop=v.Cast(Bounds,ray,budget:mode==Discovery.Coarse?4:3);
            Check(stop.Stop==QueryStop.WorkBudget&&stop.EarlierGap==QueryStop.Nonresident,"earlier gap");
            w.Set(new(-1,0,0),Empty);
            Check(w.Publish().Cast(Bounds,ray).Proof==RayProof.Hit&&v.Cast(Bounds,ray)==hit,"old gap");
            w.Set(new(1048576,0,0),Empty);
            Check(w.Publish().Cast(Bounds,ray).Proof==RayProof.Miss,"clear");
        }
    }
}
