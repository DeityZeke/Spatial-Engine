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
    static void StageLifetime(string m)
    {
        long start=Live();
        var w=Roots(m,4096).Custom!;
        var first=w.Acquire();
        long bulk=Live()-start;
        Check(w.Publish()==first,"empty");
        long empty=Live()-start;
        int slots=w.Capacity;
        GridPoint p=new(0,0,0);
        w.Set(p,Empty);
        long active=Live()-start;
        Check(first.GetCell(p)==Occupied,"history");
        w.Publish();
        long single=Live()-start;
        for(int i=0;i<129;i++){
            w.Set(p,i%2==0?Occupied:Empty);
            w.Publish();
        }
        long before=Live()-start;
        w.TrimIdleForMeasurement();
        long after=Live()-start;
        Check(w.Acquire().GetCell(p)==Occupied,"trim");
        Log(new{kind="staging",m,bulk,empty,active,single,before,after,slots,w.Capacity,released=before-after});
        GC.KeepAlive(w);
    }
    static void Memory()
    {
        foreach(string m in Layouts)Details(Roots(m,2).Read());
        foreach(string m in worker==1?Layouts:Layouts.Reverse())
        {
            Size(m,"roots",4096,null);
            foreach(string scene in new[]{"single","spread64","n255","n256","hole","checker","mixed"})
                Size(m,scene,1,Data(scene));
            foreach(int held in worker==1?Holds:Holds.Reverse())MeasureHold(m,4096,held);
            StageLifetime(m);
        }
    }
}
