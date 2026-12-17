using SpatialLab.Draft;
using SpatialLab.Smoke;
using static SpatialLab.Draft.Atmosphere;
using System.Runtime.CompilerServices;

internal static partial class Program
{
    static readonly string[] configurations=["none","H","W","S","SW","SH","HW","SHW","duplicate","idle","slow","balance","mix"];
    sealed class Chamber
    {
        internal readonly SmokeField? Smoke;
        internal readonly Fire? Heat;
        internal SmokeDrift? Wind;
        internal SmokeView? View;
        readonly bool balanced,wind;
        readonly int stride;
        internal long Setup,Geometry,HeatTicks,HeatPublish,SmokeTicks,Publish,Read,Reuse;
        internal double Result;
        internal int Publications;
        internal Chamber(string key,bool trace=false)
        {
            long a=Stamp();
            string recipe=key.Length>3||key=="mix"?"SHW":key;
            if(key=="none")recipe="";
            stride=key=="slow"?8:1;
            balanced=key=="balance";
            wind=recipe.Contains('W');
            if(recipe.Contains('H'))Heat=new Fire(0,flame);
            if(recipe.Contains('S'))Smoke=new(SmokeMode.Adaptive,diagnostics:trace,policy:Condensation.Profile){ShearMixing=key=="mix"};
            if(key!="idle")
            {
                Heat?.Control(flame,40000);
                if(Smoke!=null)Fire.Emit(Smoke,0,new(-1,1,-1),2);
            }
            Setup=Stamp()-a;
            Bind(3);
        }
        internal void Bind(int mask)
        {
            if(!wind&&Smoke==null)return;
            long a=Stamp();
            var ports=Ports("low",mask);
            Smoke?.Bind(Discharge.Passive,ports);
            if(wind)
            {
                var token=Smoke?.Support??new object();
                Wind=balanced?new Lift(token,new Grid(ports,true),2):new Local(token,"low",4,mask:mask);
                Smoke?.Acquire(Wind);
            }
            Geometry+=Stamp()-a;
        }
        internal void Run(long[]? calls=null)
        {
            for(int i=0;i<40;i++)
            {
                long start=Stamp(),a=start;
                if(i%4==0)
                {
                    if(Wind!=null)
                    {
                        Smoke?.Acquire(Wind);
                        Result+=Wind.Normal(new(0,5,0),0,1,1);
                    }
                    Smoke?.ObserveTemperature(Heat?.Reading);
                    long b=Stamp();Reuse+=b-a;a=b;
                }
                if(Smoke!=null)
                {
                    Smoke.Advance(.025);long b=Stamp();SmokeTicks+=b-a;a=b;
                    if((i+1)%stride==0)
                    {
                        View=Smoke.Publish();Publications++;
                        b=Stamp();Publish+=b-a;a=b;
                        View.Read(new(12,5,0),out var point);
                        Result+=point.Concentration+View.Quantity(new(12,4,-4),new(16,8,4));
                        b=Stamp();Read+=b-a;a=b;
                    }
                }
                if(i%4==3&&Heat!=null)
                {
                    Heat.Advance();long b=Stamp();HeatTicks+=b-a;a=b;
                    Result+=Heat.Publish().Sample(0,.375,0)!.Value;
                    HeatPublish+=Stamp()-a;
                }
                if(calls!=null)calls[i]=Stamp()-start;
            }
        }
        internal object Detail()=>new{Setup,Geometry,HeatTicks,HeatPublish,SmokeTicks,Publish,Read,Reuse,Publications,
            Smoke?.Samples,Smoke?.ShearReads,Smoke?.TemperatureReads,Smoke?.Records,Smoke?.Steps,Smoke?.Splits,Smoke?.Merges,
            Smoke?.Rebuilt,Smoke?.Ticks,Smoke?.ExteriorTicks,thermal=Heat?.Reading.Count,thermalSteps=Heat?.Steps,
            View?.Ledger,Heat?.Reading.Balance,Result};
    }
    static object FireCosts()
    {
        int worker=task[^1]-'1',n=configurations.Length;
        List<object> warm=[],windows=[],trace=[];
        string Key(int i,int w)=>configurations[((w%2==0?i:n-i-1)+worker*4+w)%n];
        double Run(string key,int w,int slot)
        {
            int batch=key switch{"none" or "W"=>2048,"H" or "HW"=>16,_=>1};
            long[] calls=new long[40];
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            var pause=GC.GetTotalPauseDuration();
            var cpu=host.TotalProcessorTime;long bytes=GC.GetAllocatedBytesForCurrentThread(),begin=Stamp();
            double sum=0;Chamber? last=null;
            for(int i=0;i<batch;i++){last=new Chamber(key);last.Run(calls);sum+=last.Result;}
            double elapsed=Ms(begin);
            long traffic=GC.GetAllocatedBytesForCurrentThread()-bytes;
            if(w>=0)windows.Add(new{key,w,slot,batch,elapsed,cpu=(host.TotalProcessorTime-cpu).TotalMilliseconds,traffic,
                g0=GC.CollectionCount(0)-g0,g1=GC.CollectionCount(1)-g1,g2=GC.CollectionCount(2)-g2,
                pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes,
                calls,sum,detail=last!.Detail()});
            return elapsed;
        }
        for(int i=0;i<n;i++)
        {
            string key=Key(i,0);
            List<double> trials=[];bool stable=false;long start=Stamp();
            while(trials.Count<20&&Ms(start)<10000)
            {
                trials.Add(Run(key,-1,i));
                if(trials.Count>=4&&trials.TakeLast(3).Max()<=1.15*trials.TakeLast(3).Min()){stable=true;break;}
            }
            warm.Add(new{key,trials,stable});Guard();
        }
        for(int w=0;w<5;w++)for(int slot=0;slot<n;slot++)
        {
            double span=0;
            do span+=Run(Key(slot,w),w,slot);while(span<100);
            Guard();
        }
        foreach(string key in configurations){var c=new Chamber(key,true);c.Run();trace.Add(new{key,detail=c.Detail()});}
        return new{warm,windows,trace};
    }
    static object FireHost()
    {
        List<object> rows=[];
        string[] setups=["SHW","balance","slow"];
        SmokeView? frequent=null,slow=null;
        for(int k=0;k<3;k++)
        {
            string key=setups[(k+task[^1]-'1')%3];
            Chamber? c=null;
            foreach(string stage in new[]{"setup","reuse","close","reopen"})
            {
                var cpu=host.TotalProcessorTime;long bytes=Bytes(),start=Stamp();
                c??=new(key);
                long before=c.Geometry;
                if(stage is "close" or "reopen")c.Bind(stage=="close"?1:3);
                long bind=c.Geometry-before;c.Run();
                double ms=Ms(start);
                rows.Add(new{key,stage,ms,cpu=(host.TotalProcessorTime-cpu).TotalMilliseconds,traffic=Bytes()-bytes,bind,cumulative=c.Detail()});
                Guard();
            }
            if(key=="SHW")frequent=c!.View;
            if(key=="slow")slow=c!.View;
        }
        Expect(frequent!.Cells.SequenceEqual(slow!.Cells)&&frequent.Ledger==slow.Ledger,"cadence drift");
        foreach(string other in new[]{"absent","idle","SHW"})
        {
            long bytes=Bytes(),a=Stamp();
            var x=new Chamber("SHW");Chamber? y=other=="absent"?null:new(other);
            x.Run();y?.Run();double ms=Ms(a);
            rows.Add(new{other,ms,traffic=Bytes()-bytes,x=x.Detail(),y=y?.Detail()});
        }
        return rows;
    }
    [MethodImpl(MethodImplOptions.NoInlining)]
    static object Footprint(string key)
    {
        long baseline=GC.GetTotalMemory(true);
        var chambers=Enumerable.Range(0,4).Select(_=>new Chamber(key)).ToArray();
        long init=GC.GetTotalMemory(true);
        foreach(var c in chambers)c.Run();
        long active=GC.GetTotalMemory(true);
        foreach(var c in chambers)c.View=null;
        long owners=GC.GetTotalMemory(true);
        GC.KeepAlive(chambers);
        return new{key,init=(init-baseline)/4,active=(active-baseline)/4,owner=(owners-baseline)/4,reader=(active-owners)/4};
    }
    static object FireMemory()
    {
        Footprint("SHW");Footprint("balance");
        return (task.EndsWith('1')?configurations:configurations.Reverse()).Select(Footprint).ToArray();
    }
}
