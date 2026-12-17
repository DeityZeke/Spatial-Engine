using SpatialLab;
using SpatialLab.Smoke;
using System.Diagnostics;
using System.Text.Json;

internal static partial class Program
{

    readonly record struct Case(int Width,int Count=1,bool Overlap=false,SmokeMode Mode=SmokeMode.Adaptive)
    {
        public void Register(SmokeField f)
        {
            for(int i=0;i<Count;i++)
                Source(f,Overlap?0:(2*i-Count+1)*32,0,2,i);
        }
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object Live(Case c)
    {
        long baseline=GC.GetTotalMemory(true),bytes=Bytes();
        var f=new SmokeField(c.Mode,widthMeters:c.Width);
        long empty=GC.GetTotalMemory(true);
        c.Register(f);
        for(int i=0;i<(c.Width==8?32:2);i++) f.Advance(.25);
        long traffic=Bytes()-bytes;
        long live=GC.GetTotalMemory(true);
        var held=f.Publish();
        long history=GC.GetTotalMemory(true);
        var result=new{c,traffic,empty=empty-baseline,live=live-baseline,history=history-live,complete=history-baseline,
            f.Records,f.Sites,f.PeakRecords,f.PeakSites,f.PeakEdges,f.Links,f.EdgeCapacityBytes,f.ScratchBytes,
            active=held.Cells.ToArray().Count(v=>v.Active),audit=Audit(held),held.Ledger,loh=Loh()};
        GC.KeepAlive(held);GC.KeepAlive(f);
        return result;
    }

    static object ScaleTrial(Case c,int w,int n)
    {
        long build=0,register=0,emit=0,propagate=0,publish=0,sample=0;
        double checksum=0;
        var cpu=Host.TotalProcessorTime;
        int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
        long bytes=Bytes(),start=Stamp();
        SmokeView v=null!;
        for(int i=0;i<n;i++)
        {
            long t=Stamp();
            var f=new SmokeField(c.Mode,widthMeters:c.Width);
            long b=Stamp();
            c.Register(f);
            long e=Stamp();
            f.Advance(.25);
            long p=Stamp();
            f.Advance(.25);
            long a=Stamp();
            v=f.Publish();
            long r=Stamp();
            v.Read(new(0,2,0),out var probe);
            checksum+=probe.Concentration+v.Quantity(new(-8,0,-8),new(8,16,8));
            long end=Stamp();
            build+=b-t;register+=e-b;emit+=p-e;propagate+=a-p;publish+=r-a;sample+=end-r;
        }
        long elapsed=Stamp()-start,allocated=Bytes()-bytes;
        double cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        Audit(v);Guard();
        var all=v.Cells.ToArray();
        int reach=all.Max(a=>Math.Max(Math.Abs(a.P.X),Math.Abs(a.P.X+a.H)));
        Check(reach<2*c.Width && Math.Abs(v.Ledger.Current-c.Count)<1e-8,"extent isolation");
        return new{c,w,n,elapsed,allocated,cpuMs,build,register,emit,propagate,publish,sample,checksum,reach,
            records=all.Length,active=all.Count(a=>a.Active),filled=all.Where(a=>a.Concentration>=.10).Sum(a=>a.Volume),
            g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2};
    }

    static void Scale()
    {
        List<Case> cases=[new(512),new(1024),new(2048),new(512,4),new(512,16),new(512,16,true)];
        if(task.EndsWith('2')) cases.Reverse();
        List<object> rows=[],live=[];
        long t=Stamp();
        do foreach(var c in cases) ScaleTrial(c,-1,1);
        while(Stopwatch.GetElapsedTime(t).TotalSeconds<2);
        for(int w=0;w<9;w++)
        for(int i=0;i<cases.Count;i++)
        {
            var c=cases[(i+w)%cases.Count];
            rows.Add(ScaleTrial(c,w,c.Count==1?16:2));
        }
        foreach(var c in cases) live.Add(Live(c));
        foreach(var m in Enum.GetValues<SmokeMode>())
        {
            var c=new Case(8,Mode:m);
            Live(c);live.Add(Live(c));
        }
        Save(new{rows,live});
    }
}
