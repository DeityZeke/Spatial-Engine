using SpatialLab.Smoke;
using static SpatialLab.Draft.Atmosphere;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Cache=SpatialLab.Scaling.DirectionCache;

internal static partial class Program
{
    static long Bytes()=>GC.GetTotalAllocatedBytes(true);
    static object Costs()
    {
        int worker=task[^1]-'1';
        string[] keys=["C0","C3","D1","W1","W2","dup"];
        var ports=Ports("low");
        var starts=new[]{0,3}.ToDictionary(x=>x,x=>File.ReadAllBytes($"docs/evidence/sandbox.6b/C{x}-1024.br"));
        var balanced=new Grid(ports,true);
        List<object> warm=[],windows=[],trace=[];
        double Trial(string key,int w,int slot)
        {
            bool diag=w==-2;
            int lane=key is "C0" or "dup" or "D1"?0:3;
            long begin=Stamp();
            var f=SmokeField.LoadStart(new MemoryStream(starts[lane]),diag);
            Off(f);f.AuditEnabled=diag;
            double restore=Ms(begin);
            long splits=f.Splits,merges=f.Merges,steps=f.Steps,transfers=f.Transfers;
            long[] calls=new long[40];
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            long alloc=Bytes(),bind=0,acquire=0,advance=0,publish=0,sample=0;
            double sum=0;var cpu=host.TotalProcessorTime;var pause=GC.GetTotalPauseDuration();
            begin=Stamp();
            long t=Stamp();
            f.Bind(Discharge.Passive,ports);bind=Stamp()-t;
            t=Stamp();
            if(key is "D1" or "W1")f.Acquire(new Local(f.Support,"low",2));
            if(key=="W2")f.Acquire(new Lift(f.Support,balanced,2));
            acquire=Stamp()-t;
            for(int i=0;i<40;i++)
            {
                long a=Stamp();f.Advance(.025);long b=Stamp();
                var v=f.Publish();long c=Stamp();
                v.Read(new(12,5,0),out var point);
                sum+=point.Concentration+v.Quantity(new(12,4,-4),new(16,8,4));
                long end=Stamp();
                advance+=b-a;publish+=c-b;sample+=end-c;calls[i]=end-a;
            }
            double elapsed=Ms(begin),cpuMs=(host.TotalProcessorTime-cpu).TotalMilliseconds;
            long traffic=Bytes()-alloc;
            if(w>=0)windows.Add(new{key,w,slot,restore,elapsed,cpuMs,traffic,bind,acquire,advance,publish,sample,calls,sum,
                g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,
                pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes});
            if(diag)trace.Add(new{key,f.Ticks,f.ExteriorTicks,f.Samples,f.Driven,steps=f.Steps-steps,
                splits=f.Splits-splits,merges=f.Merges-merges,f.Rebuilt,f.Records,f.Links,transfers=f.Transfers-transfers,sum});
            return elapsed;
        }
        string Key(int j,int w)=>keys[((w%2==0?j:5-j)+2*worker+w)%6];
        for(int i=0;i<6;i++)
        {
            string key=Key(i,0);
            List<double> trials=[];bool stable=false;long start=Stamp();
            while(trials.Count<20&&Ms(start)<10000)
            {
                trials.Add(Trial(key,-1,i));
                if(trials.Count>=4&&trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min()){stable=true;break;}
            }
            warm.Add(new{key,trials,stable});Guard();
        }
        for(int w=0;w<5;w++)for(int slot=0;slot<6;slot++)
        {
            double span=0;
            do span+=Trial(Key(slot,w),w,slot);while(span<100);
            Guard();
        }
        foreach(var key in keys)Trial(key,-2,0);
        return new{warm,windows,trace};
    }

    static object Integrated()
    {
        var rows=new List<object>();
        int worker=task[^1]-'1';
        string[] providers=["A1","D2","D4","W2"];
        for(int i=0;i<4;i++)
        {
            string provider=providers[(i+worker)%4];
            var f=Start(3);Off(f);
            var cache=new Cache();
            SpatialLab.Scaling.WebCase? shell=null;
            Grid? grid=null;
            foreach(string stage in new[]{"initial","reuse","strength","turn","close","reopen"})
            {
                bool balanced=provider=="W2";
                bool edit=stage is "initial" or "close" or "reopen";
                var ports=Ports("low",stage=="close"?1:3);
                var cpu=host.TotalProcessorTime;long alloc=Bytes();long begin=Stamp();
                if(edit)f.Bind(Discharge.Passive,ports);
                long prepare=Stamp();
                if(edit&&!balanced)shell=Shell(ports);
                long setup=Stamp();
                double multiplier=stage is "initial" or "reuse"?1:2;
                double angle=stage is "turn" or "close" or "reopen"?(provider=="A1"?180:150):0;
                if(balanced){if(edit)grid=new(ports,true);if(angle!=0)multiplier*=-1;}
                else
                {
                    var v=cache.Bind(shell!,16,provider=="D4"?4:2,angle,1,false);
                    if(edit||stage=="turn")grid=new(ports,false,v);
                }
                long acquire=Stamp();
                var d=new Lift(f.Support,grid!,multiplier);f.Acquire(d);
                long advance=Stamp(),sampleStart=f.Samples,before=f.Steps;
                Advance(f,40);long publication=Stamp();var state=f.Publish();long sample=Stamp();
                double q=state.Quantity(new(8,4,-4),new(16,12,4));long end=Stamp();
                double cpuMs=(host.TotalProcessorTime-cpu).TotalMilliseconds;long traffic=Bytes()-alloc;
                var expanded=Expand(state);var r=Read(state,expanded,8);
                rows.Add(new{provider,stage,angle,multiplier,bind=prepare-begin,scene=setup-prepare,form=acquire-setup,
                    acquire=advance-acquire,advance=publication-advance,publish=sample-publication,sample=end-sample,
                    total=end-begin,cpuMs,traffic,q,cache.Hits,cache.Misses,cache.Payload,cache.Queries,grid!.Solve,
                    r,state.Ledger,flux=Carrier(d,ports),samples=f.Samples-sampleStart,steps=f.Steps-before});
                Guard();
            }
        }
        return rows;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Owner(string key)
    {
        long empty=GC.GetTotalMemory(true);
        var f=Start(key=="D1"?0:3);Off(f);
        var p=Ports("low");f.Bind(Discharge.Passive,p);
        long bare=GC.GetTotalMemory(true)-empty;
        Grid? grid=key=="W2"?new(p,true):null;
        if(key=="A1")grid=new(p,false,new Cache().Bind(Shell(p),16,2,0,1,false));
        if(grid!=null)f.Acquire(new Lift(f.Support,grid,2));
        else if(key!="C3")f.Acquire(new Local(f.Support,"low",2));
        long bound=GC.GetTotalMemory(true)-empty;
        Advance(f,40);
        long active=GC.GetTotalMemory(true)-empty;
        var v=f.Publish();
        long reader=GC.GetTotalMemory(true)-empty-active;
        long capacity=f.EdgeCapacityBytes;
        f.Bind(Discharge.Sealed,[]);f.Decay=1;Advance(f,1200);
        long retained=GC.GetTotalMemory(true)-empty-reader;
        GC.KeepAlive(v);GC.KeepAlive(f);
        return new{key,bare,bound,active,reader,capacity,retained,f.Records,f.EdgeCapacityBytes,v.Ledger};
    }
    static object Live()
    {
        var rows=new List<object>();
        var keys=new[]{"D1","C3","W1","W2","A1"};
        foreach(var key in task.EndsWith('1')?keys:keys.Reverse()){rows.Add(Owner(key));Guard();}
        return rows;
    }

    sealed class Counter(SmokeDrift inner,SmokeView view):SmokeDrift(inner.Support,inner.OutgoingBound)
    {
        internal HashSet<(Site,int,int,int)> faces=[];
        internal HashSet<Site> touched=[];
        public override double Normal(Site p,int axis,int w,int h)
        {
            double u=inner.Normal(p,axis,w,h);faces.Add((p,axis,w,h));
            if(u!=0)
            {
                if(view.Read(p,out var b)==Coverage.Air)touched.Add(b.P);
                if(view.Read(p.Shift(axis,-1),out var a)==Coverage.Air)touched.Add(a.P);
            }
            return u;
        }
    }
    static object Meter()
    {
        List<object> rows=[];
        double[] dense=new double[32768];
        long start=Stamp();
        for(int i=0;i<dense.Length;i++)dense[i]=Profile((i/32%32+.5)/4,false);
        double fill=Ms(start);
        var ports=Ports("low");
        foreach(int lane in new[]{0,3})
        foreach(string kind in new[]{"bands","table","1m","4m","weak","strong","empty","small","normal","tall"})
        {
            bool profile=kind is "bands" or "table",outdoor=profile||kind is "weak" or "strong" or "empty" or "small";
            var f=outdoor?Empty(lane,true):Start(lane);
            if(outdoor){if(kind!="empty")Emit(f);}
            else if(kind is "normal" or "tall")f.Bind(Discharge.Passive,[new(0,Surface.Ceiling,-4,-4,8)],kind=="normal"?16:32);
            else f.Bind(Discharge.Passive,ports);
            start=Stamp();
            SmokeDrift d=kind switch{
                "table"=>new Local(f.Support,"table",1,dense:dense),
                "1m" or "4m"=>new Lift(f.Support,new Grid(ports,false,pitch:kind=="1m"?1:4),1),
                "normal" or "tall"=>new Local(f.Support,"roof",2),
                _=>new Local(f.Support,kind,kind=="strong"?8:kind=="weak"?.25:1)};
            double setup=Ms(start),sum=0,error=0;
            start=Stamp();
            for(int rep=0;rep<10;rep++)for(int i=0;i<32768;i++)
            {
                var p=new Site(i%32-16,i/32%32,i/1024-16);
                double u=d.Normal(p,0,1,1);sum+=u;

            }
            double eval=Ms(start);
            if(profile)for(int i=0;i<32768;i++)
            {
                var p=new Site(i%32-16,i/32%32,i/1024-16);
                error=Math.Max(error,Math.Abs(d.Normal(p,0,1,1)-Profile((p.Y+.5)/4,false)));
            }
            f.Acquire(d);long samples=f.Samples,steps=f.Steps;
            start=Stamp();Advance(f,40);double elapsed=Ms(start);
            var v=f.Publish();var r=Read(v,Expand(v),8);
            long before=f.Samples,substeps=f.Steps-steps;
            var counter=new Counter(d,v);f.Acquire(counter);f.Advance(.025);
            rows.Add(new{kind,lane,setup,eval,elapsed,sum,error,r,f.Records,steps=substeps,
                distinct=counter.faces.Count,influenced=counter.touched.Count,samples=before-samples,extra=f.Samples-before});
            Guard();
        }
        return new{rows,fill};
    }
}
