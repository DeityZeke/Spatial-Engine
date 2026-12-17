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
    // Repeat the same eight versions with an independent, already churned writer.
    // Let every stack that touched previous reads return before collecting.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Versions(Owner s,Observation[] ring,bool fill)
    {
        for(int i=0;i<8;i++){
            if(i<ring.Length)ring[i]=s.Read();
            s.Set(new(16*i,2,0),fill?Occupied:Empty);s.Read(true);
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ValidateVersions(Owner s,Observation[] ring){
        for(int i=0;i<8;i++){
            GridPoint p=new(16*i,2,0);
            Check(s.Read().GetCell(p)==PointOccupancy.Occupied,"latest");
            for(int j=0;j<ring.Length;j++)Check(ring[j].GetCell(p)==(j>i?PointOccupancy.Occupied:PointOccupancy.Empty),"history");
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void MeasureHold(string m,int count,int held)
    {
        var s=Roots(m,count);
        var ring=new Observation[held];
        Versions(s,[],true);Versions(s,[],false);
        long start=Live(),b=Bytes();
        Versions(s,ring,true);
        long traffic=Bytes()-b;
        ValidateVersions(s,ring);
        long owned=Live();
        Array.Clear(ring);
        long released=Live();
        Log(new{kind="retention",m,count,held,traffic,added=owned-start,reclaimed=owned-released,residual=released-start});
        GC.KeepAlive(s);GC.KeepAlive(ring);
    }

    static object Details(Observation v)
    {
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
    [MethodImpl(MethodImplOptions.NoInlining)]
    static Observation BuildLive(string m,int n,PointOccupancy[]? map,long baseline,out long live,out long traffic,out int? staging)
    {
        long start=Bytes();
        var s=map==null?Roots(m,n):Load(m,map);
        var v=s.Read();
        staging=s.Custom?.Capacity??s.Fixed?.StagingCapacity;
        traffic=Bytes()-start;
        live=Live()-baseline;
        GC.KeepAlive(s);
        return v;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Size(string m,string scene,int n,PointOccupancy[]? map)
    {
        long baseline=Live();
        var v=BuildLive(m,n,map,baseline,out long live,out long traffic,out int? staging);
        long reader=Live()-baseline;
        Log(new{kind="size",m,scene,n,live,reader,traffic,staging,filled=map?.Count(x=>x==Occupied)??n,account=Details(v)});
        GC.KeepAlive(v);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Remote(string m,StorageFixture fixture)
    {
        long baseline=Live(),start=Bytes();
        if(m=="A5")
        {
            var a=new FrozenChunks(fixture);
            long alloc=Bytes()-start;
            Log(new{kind="sparse",m,fixture.Name,live=Live()-baseline,alloc});
            GC.KeepAlive(a);return;
        }
        var s=new Owner(m);
        Span<ulong> words=stackalloc ulong[64];
        for(int i=0;i<fixture.Locations;i++)
        {
            fixture.Fill(i,words);
            for(int j=0;j<64;j++)for(ulong b=words[j];b!=0;b&=b-1)
                s.Set(StorageFixture.Cell(fixture.Key(i),64*j+BitOperations.TrailingZeroCount(b)),Occupied);
        }
        var view=s.Read(true);
        long traffic=Bytes()-start,owned=Live()-baseline;
        Log(new{kind="sparse",m,fixture.Name,live=owned,alloc=traffic,account=Details(view)});
        GC.KeepAlive(s);
    }
    static void Memory()
    {
        var models=All.Concat(["T1","T2"]).ToArray();
        foreach(string m in models)Details(Roots(m,2).Read());
        foreach(string m in worker==1?models:models.Reverse())
        {
            foreach(int n in new[]{1,16,256,4096,16384,65536})Size(m,"roots",n,null);
            foreach(string shape in Shapes.Except(["inherited"]).Concat(Extra))Size(m,shape,1,Map(shape));
            if(m!="A4")foreach(int held in worker==1?Holds:Holds.Reverse())MeasureHold(m,4096,held);
        }
        foreach(string name in new[]{"c1","r8192"})
        foreach(string m in All.Append("A5"))Remote(m,StorageFixture.Parse(name));
    }
}
