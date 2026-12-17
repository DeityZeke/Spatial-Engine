using System.Reflection;
using System.Runtime.CompilerServices;
using SpatialLab.Smoke;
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
    static void Memory()
    {
        foreach(string m in Models)Account(Roots(m,2).Read());
        foreach(var (shape,m,values) in Content())MeasureStore(m,shape,0,values);
        foreach(string m in Models.Append("mutable"))foreach(int count in new[]{256,4096})MeasureStore(m,"roots",count,null);
        foreach(string scene in Rooms)MeasureRoom(scene);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void MeasureStore(string m,string shape,int count,PointOccupancy[]? values)
    {
        long start=Live(),alloc=Bytes();
        var store=values==null?Roots(m,count):new Store(m);
        if(values!=null)store.Fill(shape,values);
        long traffic=Bytes()-alloc,live=Live()-start;
        var view=store.Read();
        Log(new{kind="ownership",m,shape,count,filled=values?.Count(x=>x==PointOccupancy.Occupied)??count,live,traffic,
            staging=store.chunks?.StagingCapacity,account=Account(view),loh=Loh()});
        if(values==null&&m!="mutable"){
            view=default;
            foreach(int held in Holds){
                var row=History(store,held);
                long released=Live();
                Log(new{kind="history",m,count,held,row.current,row.added,row.traffic,residual=released-row.current});
            }
        }
        GC.KeepAlive(store);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static (long current,long added,long traffic) History(Store s,int held)
    {
        // Eight identical changes at every retention level. Pre-condition the writer.
        for(int i=0;i<8;i++)s.Set(new(16*i,2,0),false);
        s.Read(true);
        long current=Live(),alloc=Bytes();
        var keep=new SandboxRead[held];
        for(int i=0;i<8;i++){
            if(i<held)keep[i]=s.Read();
            s.Set(new(16*i,2,0),true);s.Read(true);
        }
        long traffic=Bytes()-alloc,added=Live()-current;
        for(int i=0;i<held;i++)Check(keep[i].GetCell(new(16*i,2,0))==PointOccupancy.Empty,"old");
        GC.KeepAlive(keep);
        return(current,added,traffic);
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void MeasureRoom(string scene)
    {
        Room(scene).Publish();
        long start=Live();
        var f=Room(scene);long owner=Live()-start;
        var v=f.Publish();long reader=Live()-owner-start;
        Log(new{kind="smokeMemory",scene,owner,reader,loh=Loh(),f.Records,f.Links,f.EdgeCapacityBytes,f.ExteriorCells});
        GC.KeepAlive(f);GC.KeepAlive(v);
    }
    // Repeat the same eight versions with an independent, already churned writer.
    // Let every stack that touched previous reads return before collecting.
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void Versions(Store s,SandboxRead[] ring,bool fill)
    {
        for(int i=0;i<8;i++){
            if(i<ring.Length)ring[i]=s.Read();
            s.Set(new(16*i,2,0),fill);s.Read(true);
        }
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static void ValidateVersions(Store s,SandboxRead[] ring){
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
        var ring=new SandboxRead[held];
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
    static void Retention(){
        foreach(string m in Models)foreach(int n in new[]{256,4096})
        foreach(int held in worker==1?Holds:Holds.Reverse())MeasureHold(m,n,held);
    }
    static void Diagnostics()
    {
        var f=Loaded();
        var v=f.Publish();
        var groups=v.Cells.ToArray().GroupBy(c=>c.P.Align(4)).ToArray();
        int fine=groups.Count(g=>g.Count()==64&&g.All(c=>c.H==1));
        int slabs=groups.Count(g=>g.Count()==4&&g.All(c=>c.Slab));
        var audit=f.ContactAudit();
        var edges=(System.Collections.IEnumerable)typeof(SmokeField).GetField("edges",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(f)!;
        Site Position(object n)=>(Site)n.GetType().GetField("P",BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(n)!;
        int same=0;
        foreach(object edge in edges){
            Site End(string name)=>Position(edge.GetType().GetProperty(name)!.GetValue(edge)!);
            if(End("A").Align(4)==End("B").Align(4))same++;
        }
        Log(new{kind="contact",fine,slabs,same,audit.regular,audit.meaningful,f.Links,f.EdgeCapacityBytes});
        Check(same==fine*144+slabs*3&&same==14304,"family arithmetic");
        f.AuditEnabled=true;
        f.Bind(Discharge.Passive,[new(1,Surface.Ceiling,-14,-14,1)]);
        Log(new{kind="pulse",f.Links,f.Records,f.Rebuilt,f.EdgeCapacityBytes});
        foreach(var scene in Rooms){
            var owner=Room(scene,true);owner.AuditEnabled=true;
            var prior=owner.Publish();
            long start=owner.ExteriorTicks,contacts=owner.ExteriorContacts,steps=owner.Steps,eval=owner.Evaluations;
            Array.Clear(owner.Ticks);
            for(int i=0;i<10;i++)owner.Advance(.025);
            long b=Bytes();var view=owner.Publish();long bytes=Bytes()-b;
            VerifySmoke(view);
            var cells=view.Cells.ToArray();
            Log(new{kind="exterior",scene,owner.Records,owner.Links,owner.ExteriorCells,steps=owner.Steps-steps,
                exterior=owner.ExteriorTicks-start,contacts=owner.ExteriorContacts-contacts,eval=owner.Evaluations-eval,
                owner.Ticks,owner.Rebuilt,bytes,active=cells.Count(c=>c.Active),empty=cells.Count(c=>c.Mass==0),
                outside=view.Ventilation?.Inventory??0,prior=prior.Ventilation?.Inventory??0,
                sameLayout=prior.Cells.ToArray().Select(c=>(c.P,c.H,c.Slab)).SequenceEqual(cells.Select(c=>(c.P,c.H,c.Slab)))});
        }
        foreach(var m in Models){
            var store=Roots(m,4096);store.Set(new(0,0,1),true);var r=store.Read(true);
            Log(new{kind="copy",m,account=Account(r),store.chunks?.CopiedEntries,store.wide?.LastPublication});
        }
    }
}
