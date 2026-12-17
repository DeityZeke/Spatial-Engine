using ChunkLab;
using System.Runtime.CompilerServices;
namespace Baseline;

static partial class Program
{
    // Supplemental ownership only. Fixed slot counts isolate the 252–256 tie from directory growth.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void BoundarySize(string m,int n)
    {
        var baseline=Live();
        var s=new Owner(m);
        for(int j=0;j<128;j++)
        for(int i=0;i<n;i++)
        {
            var p=Cell(i);
            s.Set(p with{X=j*16+p.X},Occupied);
        }
        var v=s.Read(true);
        var live=Live()-baseline;
        var q=new GridPoint(0,0,0);
        long alloc=Bytes();
        s.Set(q,Empty);
        long traffic=Bytes()-alloc,staged=Live()-baseline-live;
        Check(v.GetCell(q)==Occupied&&s.Read().GetCell(q)==Occupied,"pending");
        var next=s.Read(true);
        Check(v.GetCell(q)==Occupied&&next.GetCell(q)==Empty,"historical");
        Log(new{kind="density",m,n,live,traffic,staged,details=Details(v)});
        GC.KeepAlive(s);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Grow(ChunkWriter writer,int count)
    {
        for(int i=0;i<count;i++)
        {
            for(int k=0;k<256;k++)writer.Set(new(k*32,0,0),Occupied);
            var prior=writer.Publish();
            for(int k=0;k<256;k++)writer.Set(new(k*32,0,0),Empty);
            var next=writer.Publish();
            Check(!next.Entries().Any()&&next.Envelope==null&&prior.Entries().Count()==256,"growth");
        }
    }
    static void Density()
    {
        foreach(string m in worker==1?new[]{"C0","C2"}:new[]{"C2","C0"})
        {
            BoundarySize(m,3);
            foreach(int n in new[]{1,2,64,128,192,252,253,254,255,256,257,3840,3841,4032,4095,4096})BoundarySize(m,n);
        }
        foreach(var mode in Enum.GetValues<Travel>())
        {
            var w=new ChunkWriter(EncodingPolicy.C2,mode);
            Grow(w,8);
            long start=Live();
            Grow(w,128);
            long end=Live();
            Log(new{kind="growth",mode=mode.ToString(),cycles=128,delta=end-start,w.Capacity,details=Details(new(default,w.Acquire()))});
            GC.KeepAlive(w);
        }
    }
}
