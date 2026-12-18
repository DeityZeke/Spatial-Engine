using Block=ChunkLab.Block;
using System.Reflection;
using System.Runtime.CompilerServices;
using ChunkLab;
namespace Baseline;
static partial class Program
{
    static long Live(){GC.Collect();GC.WaitForPendingFinalizers();return GC.GetTotalMemory(true);}
    static object Account(SandboxRead r)
    {
        if(r.Chunks is {} chunks){
            var buckets=chunks.Buckets.Where(b=>b!=null).ToArray();
            long count=buckets.Sum(b=>b!.Count);
            long directory=8L*chunks.Buckets.Length+44L*buckets.Sum(b=>b!.EnsureCapacity(0));
            long payload=512*(count+buckets.Sum(b=>b!.Values.Count(c=>c.Unknown!=null)));
            return new{directory,payload,count};
        }
        var a=new SnapshotAccounting();
        switch(r.Core.Backing){
            case TreeSnapshot t:t.Account(a);return new{directory=a.DirectoryReservedBytes+a.DirectoryTableBytes,payload=a.TerminalBytes,a.NodeBytes,a.ReservedBytes,t.Publication};
            case BrickGridSnapshot b:b.Account(a);return new{directory=a.DirectoryReservedBytes+a.DirectoryTableBytes,payload=a.TerminalBytes,a.ShardSlotsBytes,a.ReservedBytes};
            case UniformSnapshot u:var h=new UniformAccounting();u.Account(h);return new{directory=h.DirectoryBytes,payload=h.PayloadBytes,h.AccountedBytes,h.Descriptors,h.Terminals,h.Overrides};
            case WsvtSnapshot w:var s=WsvtSnapshot.Measure(w);return new{directory=s.DirectoryBytes,payload=s.AuthorityBytes+s.CoverageBytes,s.RawBytes,s.Units};
            default:throw new ArgumentException();
        }
    }
    static object Details(Observation v)
    {
        if(v.View!=null)return v.View.Measure();
        if(v.Path!=null)return v.Path.Measure();
        if(v.Chunks is not {} t)return Account(v.Existing);
        var blocks=t.Entries().Select(e=>e.Value).ToArray();
        int slots=t.Table.Sum(b=>b?.Capacity??0);
        int descriptor=Unsafe.SizeOf<Block>();
        return new{slots,descriptor,count=blocks.Length,directory=2048L+(36L+descriptor)*slots,
            dense=blocks.Sum(b=>b.Dense?512L:0L),sparse=blocks.Sum(b=>b.Dense?0L:b.Bytes),
            coverage=blocks.Sum(b=>(long)b.GapBytes),payload=blocks.Sum(b=>(long)b.Bytes+b.GapBytes),
            states=blocks.GroupBy(b=>b.Kind).ToDictionary(g=>g.Key,g=>g.Count()),
            index=t.Summary?.Count??0,indexSlots=t.Summary?.Capacity??0};
    }
    static IEnumerable<GridPoint> SandboxCells(GridBounds b){
        for(long z=b.Min.Z;z<b.Max.Z;z++)
        for(long y=b.Min.Y;y<b.Max.Y;y++)
        for(long x=b.Min.X;x<b.Max.X;x++)
            if(SandboxWorld.Seed(new(x,y,z)))yield return new(x,y,z);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Observation BuildLive(string m,GridPoint[] points,long baseline,out long live,out long traffic,out int staging){
        long start=Bytes();
        var w=new Owner(m);
        foreach(var p in points)w.Set(p,Occupied);
        var v=w.Read(true);
        traffic=Bytes()-start;
        staging=w.Slots;
        live=Live()-baseline;
        GC.KeepAlive(w);
        return v;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Size(string m,string scene,int n,GridPoint[] ps){
        long baseline=Live();
        var v=BuildLive(m,ps,baseline,out long live,out long traffic,out int staging);
        long reader=Live()-baseline;
        Log(new{kind="size",m,scene,n,live,reader,traffic,staging,filled=ps.Length,account=Details(v)});
        GC.KeepAlive(v);
    }
    static void Memory(){
        string[] models=[..Orders,"Lean","Uniform","L2","C","E1"];
        foreach(string m in models)Details(Roots(m,2).Read());
        void Test(string scene,GridPoint[] ps,bool all){
            int n=ps.Select(p=>(p.X>>4,p.Y>>4,p.Z>>4)).Distinct().Count();
            var group=all?models:Orders;
            foreach(var m in worker==1?group:group.Reverse())Size(m,scene,n,ps);
        }
        foreach(int n in new[]{1,16,256,4096,16384,65536}){
            Test("roots",Enumerable.Range(0,n).Select(i=>new GridPoint(16*i,0,0)).ToArray(),n==4096||n==65536);
            Test("cluster",Enumerable.Range(0,n).Select(i=>new GridPoint(16*(i%64),16*(i/4096),16*(i/64%64))).ToArray(),false);
        }
        foreach(string scene in new[]{"brick64","checker","forest","hole","dense","room"}){
            var map=Pattern(scene);
            Test(scene,Enumerable.Range(0,256).SelectMany(i=>Cube(new(16*i,0,0),16).Where(p=>
                map[(p.X&15)+16*p.Y+256*p.Z]==Occupied)).ToArray(),false);
        }
        Test("ordinary",SandboxCells(new SandboxSize(64,32,64).Bounds).ToArray(),false);
        Test("resident",SandboxExpanded.Generate(false,4096),false);
        Test("expanded",SandboxExpanded.Generate(true,4096),false);
    }
    static readonly int[] Holds=[0,1,2,4,8];
    static void History(){
        foreach(var m in worker==1?MainModels:MainModels.Reverse()){
            Growth(m);
            foreach(string scenario in new[]{"repeat","same","different","cluster","spread","cancel","stream","convert","gap","sustained"})
            foreach(int held in Holds)MeasureHistory(m,scenario,held);
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void PublishAndDrop(Owner w)=>w.Read(true);
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Growth(string m,bool isolate=false){
        long b=Live();
        var w=new Owner(m);
        long init=Live()-b;
        void Batch(int n,PointOccupancy state){
            for(int i=0;i<n;i++)w.Set(new(i*16,0,0),state);
        }
        Batch(4096,Occupied);
        long staged=Live()-b;
        if(isolate)PublishAndDrop(w);else w.Read(true);
        long published=Live()-b;
        w.Set(new(3,0,0),Occupied);if(isolate)PublishAndDrop(w);else w.Read(true);
        long edit=Live()-b;
        Batch(16384,Occupied);if(isolate)PublishAndDrop(w);else w.Read(true);
        long burst=Live()-b;
        w.Set(new(3,0,0),Empty);if(isolate)PublishAndDrop(w);else w.Read(true);
        long idle=Live()-b;
        Batch(16384,Empty);if(isolate)PublishAndDrop(w);else w.Read(true);
        long retired=Live()-b;
        Log(new{kind=isolate?"releasedGrowth":"growth",m,init,staged,published,edit,burst,idle,retired,w.Slots});
        GC.KeepAlive(w);
    }
    static GridPoint[] Addresses(string scene){
        var ids=Enumerable.Range(0,4096).GroupBy(i=>Ordinary.Snapshot.Partition(new(i,0,0)));
        return scene switch{
            "stream"=>[new(-16,0,0)],"repeat" or "cancel" or "gap"=>[new(1,0,0)],
            "same"=>ids.First(g=>g.Count()>=8).Take(8).Select(i=>new GridPoint(16*i+1,0,0)).ToArray(),
            "different"=>ids.Take(8).Select(g=>new GridPoint(16*g.First()+1,0,0)).ToArray(),
            "cluster" or "convert"=>Cube(new(1,1,1),8).ToArray(),
            _=>Enumerable.Range(0,256).Select(i=>new GridPoint(i*128+1,0,0)).ToArray()
        };
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static (long copies,long payload) Advance(Owner w,string scene,Observation[] ring,GridPoint[] ps){
        long copied=0,payload=0;
        int count=scene=="sustained"?1024:8;
        PointOccupancy Value(int step,int j){
            if(step<0||scene=="cancel")return Empty;
            if(scene is "same" or "different" or "sustained")return j<=step&&(step-j)/ps.Length%2==0?Occupied:Empty;
            if(scene=="cluster")return j<=step*64?Occupied:Empty;
            return step%2==0?(scene=="gap"?Nonresident:Occupied):Empty;
        }
        for(int i=0;i<count;i++){
            if(ring.Length>0)ring[i%ring.Length]=w.Read();
            for(int j=0;j<ps.Length;j++){
                if(scene=="cancel")w.Set(ps[j],Occupied);
                if(Value(i,j)!=Value(i-1,j)||scene=="cancel")w.Set(ps[j],Value(i,j));
            }
            var v=w.Read(true);
            copied+=w.Writer?.Last.Copied??0;
            payload+=w.Writer?.Last.NewPayload??0;
            for(int j=0;j<ps.Length;j++){
                if(v.GetCell(ps[j])!=Value(i,j))throw new InvalidDataException(scene);
                for(int k=0;k<Math.Min(i+1,ring.Length);k++)
                    if(ring[(i-k)%ring.Length].GetCell(ps[j])!=Value(i-k-1,j))throw new InvalidDataException("history "+scene);
            }
        }
        return(copied,payload);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void MeasureHistory(string m,string scene,int held){
        var ps=Addresses(scene);
        var w=Roots(m,4096);
        var ring=new Observation[held];
        long b=Live(),start=Bytes();
        var work=Advance(w,scene,ring,ps);
        long traffic=Bytes()-start,owned=Live();
        Array.Clear(ring);
        long released=Live();
        Log(new{kind="history",scene,m,held,work.copies,work.payload,traffic,b,added=owned-b,reclaimed=owned-released,net=released-b});
        GC.KeepAlive(w);GC.KeepAlive(ring);
    }
}
