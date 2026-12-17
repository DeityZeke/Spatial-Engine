using System.Runtime.CompilerServices;
using Tuned;
namespace Baseline;

static partial class Program
{
    // Supplementary distributions, kept outside the three-process median screens.
    static void Audit()
    {
        string[] models=[..Factorial,"Fast"];
        foreach(string m in worker==1?models:models.Reverse()){
            var w=new Owner(m);
            var truth=new Dictionary<GridPoint,PointOccupancy>();
            var ps=Enumerable.Range(0,768).Select(i=>new GridPoint(i%32-16,i/32%8-4,i/256-1)).ToArray();
            var random=new Random(71623);
            for(int j=0;j<96;j++){
                var held=w.Read();
                var past=ps.Select(held.GetCell).ToArray();
                for(int k=0;k<1+j%29;k++){
                    var p=ps[random.Next(ps.Length)];
                    var v=(PointOccupancy)random.Next(3);
                    w.Set(p,v);truth[p]=v;
                }
                Check(w.Read().Revision==held.Revision,"before");
                var next=w.Read(true);
                Check(next.Revision==held.Revision+1&&w.Read(true).Revision==next.Revision,"revision");
                for(int i=0;i<ps.Length;i++){
                    Check(past[i]==held.GetCell(ps[i])&&next.GetCell(ps[i])==truth.GetValueOrDefault(ps[i]),"pair differential");
                }
            }
            foreach(int n in new[]{256,65536})Tail(m,n);
        }
        foreach(var m in new[]{"M1","M2","M3","M4","Fast"}){
            var w=new Owner(m);
            foreach(var p in Cube(default,16))w.Set(p,Occupied);
            var old=w.Read(true);
            foreach(var p in Cube(default,16))w.Set(p,Empty);
            var now=w.Read(true);
            foreach(var p in Cube(default,16))Check(old.GetCell(p)==Occupied&&now.GetCell(p)==Empty,"restore");
        }
        // One branch alternates polarity to millimetres, then parent clears descendants.
        var detail=new Writer();
        for(int d=4;d<=14;d++){
            detail.Direct(At(default,d),d%2==0?Occupied:Empty);
            var v=detail.PublishLocal();
            for(int h=4;h<=d;h++){
                var q=new GridPoint((1<<(14-h))-1,0,0);
                Check(v.At(q).Value==(h%2==0?Occupied:Empty),"branch");
            }
        }
        var prior=detail.Acquire();var work=detail.Direct(At(default,1),Empty);
        Check(work.Removed==10&&detail.PublishLocal().Measure().Regions==0&&prior.At(default).Value==Occupied,"branch removal");
        Log(new{kind="audit",work,passes=96,models});
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Tail(string m,int n)
    {
        var w=Roots(m,n);
        var ring=new Observation[8];
        long[] samples=new long[1024];
        for(int i=0;i<samples.Length+64;i++){
            ring[i%8]=w.Read();
            long start=Now();
            w.Set(new(2,0,0),i%2==0?Occupied:Empty);
            w.Read(true);
            if(i>=64)samples[i-64]=Now()-start;
        }
        var ordered=samples.Order().ToArray();
        var slots=w.Slots;
        var a=w.Read();
        var staged=Live();
        var bytes=Bytes();
        for(int i=0;i<8192;i++)Check(w.Read().Revision==a.Revision,"idle");
        var traffic=Bytes()-bytes;
        var shift=Live()-staged;
        Check(slots==w.Slots&&traffic==0,"idle staging");
        Log(new{kind="latency",m,n,samples,p50=ordered[511],p95=ordered[972],p99=ordered[1013],slots,shift,traffic});
        GC.KeepAlive(w);GC.KeepAlive(ring);
    }
}
