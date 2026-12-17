using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static long LargeHeap()=>GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes;
    static long PortLive()
    {
        GC.Collect(2,GCCollectionMode.Forced,true,true);
        return GC.GetTotalMemory(true);
    }
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static object PortMemory(string mode,int width)
    {
        long start=PortLive(),loh0=LargeHeap();
        var o=new Opening(mode,width);
        long mapped=PortLive();
        long alloc=GC.GetAllocatedBytesForCurrentThread();
        o.Prepare(1);
        long setupBytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
        long staged=GC.GetTotalMemory(false);
        long ready=PortLive(),loh1=LargeHeap();
        var prior=o.Heat.Field.Acquire();
        o.Advance(.2);o.Heat.Field.Publish();
        long history=PortLive();
        Host.Refresh();
        var data=new{mode,width,start,mapped,setupBytes,retained=ready-start,air=ready-mapped,history=history-ready,
            stagedDelta=staged-mapped,loh0,loh1,Host.PeakWorkingSet64,
            projectionPayload=o.Air==null?0:(o.Air.InteriorLinks+o.Air.Ports)*24,
            topology=o.Air==null?null:PortMetrics(o.Air),o.Flux.MaxOut,o.Flux.Iterations,
            cells=o.Heat.Grid.Count,thermalPointReads=o.Heat.Grid.Count,active=o.Flux.Active.Length};
        GC.KeepAlive(o);GC.KeepAlive(prior);
        return data;
    }
    static void PortExtent()
    {
        List<object> memory=[],runs=[];
        foreach(string mode in new[]{"T0","T1","T3","Fine","Mixed"})
        {
            foreach(int width in mode is "Fine" or "Mixed"?new[]{32,64}:new[]{32})
            {
                var warm=new PortTotals();
                warm.Measure(mode,width);
                memory.Add(PortMemory(mode,width));
                for(int j=0;j<5;j++)
                {
                    var t=new PortTotals();
                    long cpu=Host.TotalProcessorTime.Ticks;
                    long a=GC.GetAllocatedBytesForCurrentThread();
                    for(int i=0;i<4;i++) t.Measure(mode,width);
                    a=GC.GetAllocatedBytesForCurrentThread()-a;
                    cpu=Host.TotalProcessorTime.Ticks-cpu;
                    runs.Add(new{mode,width,j,t,a,cpu});
                    PortBudget(t.Steps);
                }
                PortBudget(warm.Steps+10);
                Save("portExtent",new{memory,runs,portSteps,Stopwatch.Frequency});
            }
        }
    }
    static void PortWorkshop()
    {
        List<object> rows=[];
        foreach(string mode in new[]{"T3","Fine","Mixed"})
        {
            var shop=new HeatWorkshop();
            var e=shop.E;var f=e.Field;
            for(int stage=0;stage<4;stage++)
            {
                long cpu=Host.TotalProcessorTime.Ticks,alloc=GC.GetAllocatedBytesForCurrentThread();
                long start=Stopwatch.GetTimestamp();
                if(stage==0) f.RegisterSource(1,HeatWorkshop.Heater,5000);
                if(stage==1) shop.SetDoor(1);
                if(stage==3){f.RemoveSource(1);shop.SetDoor(0);}
                int axis=stage<2?1:-1;
                double speed=stage is 0 or 3?0:1;
                long edit=Stopwatch.GetTimestamp()-start;
                long wind=e.WeatherTicks,faces=e.FaceTicks,samples=e.Samples;
                PortAir? air=mode=="T3"?null:new(e.Scene,e.Grid,axis,mode=="Mixed",adjustable:true);
                var flux=air?.Bind(e)??e.Prepare(3,axis);
                long valid=Stopwatch.GetTimestamp()-start;
                var view=f.Acquire();
                double check=0;
                long advance=0,publish=0,read=0;
                double limit=f.Limit(flux,1);
                int n=Math.Max(4,(int)Math.Ceiling(.2/limit));
                for(int i=0;i<10;i++)
                {
                    long t=Stopwatch.GetTimestamp();
                    for(int j=0;j<n;j++) Check(f.Transport(flux,speed,.2/n,20)==1,"workshop CFL");
                    long p=Stopwatch.GetTimestamp();
                    view=f.Publish();
                    long r=Stopwatch.GetTimestamp();
                    check+=view.Sample(HeatWorkshop.Heater);
                    long end=Stopwatch.GetTimestamp();
                    advance+=p-t;publish+=r-p;read+=end-r;
                }
                long elapsed=Stopwatch.GetTimestamp()-start;
                alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
                cpu=Host.TotalProcessorTime.Ticks-cpu;
                double aperture=0;
                foreach(var face in flux.Active)
                {
                    if(face.Axis!=1) continue;
                    var pos=e.Center(face.A);
                    if(pos.X==-13.5&&pos.Y is >1 and <4&&pos.Z is >-2 and <0) aperture+=face.Q;
                }
                Check(shop.Door!=0||aperture==0,"closed workshop");
                double west=0;
                for(int j=0;j<e.Grid.Count;j++)
                    if(!flux.Map.Occupied[j]&&e.Center(j).X<-14) west+=(f.Celsius(j)-20)*1000;
                var balance=view.Measure();
                rows.Add(new{mode,stage,axis,speed,aperture,west,check,elapsed,valid,edit,advance,publish,read,cpu,alloc,
                    steps=n*10,flux.MaxOut,flux.Iterations,active=flux.Active.Length,balance,error=AuditHeat(e,view),
                    air=air==null?null:PortMetrics(air),legacyWind=e.WeatherTicks-wind,legacyFaces=e.FaceTicks-faces,
                    legacySamples=e.Samples-samples});
                PortBudget(n*10);
                Save("portWorkshop",new{rows,portSteps,Stopwatch.Frequency});
            }
        }
    }
    static void PortFinal()
    {
        var errors=new List<string>();
        foreach(Action action in new Action[]{PortChecks,PortExtent,PortWorkshop})
        {
            try{action();}
            catch(Exception ex){errors.Add(ex.ToString());Console.WriteLine(ex);}
            PortBudget(0);
        }
        Save("portFinal",new{errors,checks,portSteps});
        if(errors.Count!=0) throw new InvalidOperationException("5B final gate");
        Console.WriteLine($"5B complete {checks} checks");
    }
}
