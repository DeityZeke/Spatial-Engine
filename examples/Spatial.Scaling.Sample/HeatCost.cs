using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static HeatExperiment CostField(WebCase s,int h=1)
    {
        HeatExperiment e=new(s,p=>HeatExperiment.Inside(p)?30:20,h,1);
        e.Field.RegisterSource(1,h==1&&s.Name!="wall"?HeatWorkshop.Heater:e.Center(e.Grid.Count/2),5000);
        return e;
    }

    static void HeatMemory(string name)
    {
        List<object> rows=[];
        var scene=HeatExperiment.Shop(0);
        long Live()
        {
            GC.Collect(2,GCCollectionMode.Forced,true,true);
            return GC.GetTotalMemory(true);
        }
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        void Probe(int model)
        {
            long start=Live();
            var e=CostField(scene);
            long map=Live();
            long bytes=GC.GetAllocatedBytesForCurrentThread();
            var q=e.Prepare(model,1);
            bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            long ready=Live();
            var old=e.Field.Acquire();
            e.Field.Transport(q,1,.1,20);
            e.Field.Publish();
            long historical=Live();
            rows.Add(new{model,start,map,ready,historical,bytes,retained=ready-start,derived=ready-map,
                faces=q.Active.Length,wind=e.Wind?.Payload??0,n=e.Grid.Count,record=System.Runtime.CompilerServices.Unsafe.SizeOf<AirFace>()});
            GC.KeepAlive(old);
            GC.KeepAlive(e);
        }
        Probe(2);
        rows.Clear();
        foreach(int model in name.EndsWith('1')?new[]{0,1,2,3}:new[]{3,2,1,0}) Probe(model);
        CheckHeatBudget(5);
        Save(name,new{rows,retired=Live()});
    }

    static void HeatTime(string name)
    {
        int round=name[^1]-'1';
        var shop=HeatExperiment.Shop(0);
        var air=HeatExperiment.Empty();
        var wall=DirectionalScenes.Get("wall");
        var rows=new List<object>();
        var order=new List<(string key,WebCase scene,int model,int h,int speed)>();
        foreach(int speed in new[]{1,5})
        {
            foreach(string key in new[]{"T0","T1","F0","F1","dup","T3"})
                order.Add((key,shop,key switch{"T0"=>0,"T1"=>1,"T3"=>3,_=>2},1,speed));
            foreach(int h in new[]{1,2,4}) order.Add(("air",air,1,h,speed));
            order.Add(("wall",wall,2,1,speed));
        }
        void Window((string key,WebCase scene,int model,int h,int speed) item,int window)
        {
            var (key,scene,model,h,speed)=item;
            var e=CostField(scene,h);
            var f=e.Field;
            bool direct=key=="F0";
            var q=e.Prepare(model,scene.Box.Axis);
            int frames=window<0?12:30;
            var ticks=new long[frames];
            long pause=GC.GetTotalPauseDuration().Ticks;
            var counts=Enumerable.Range(0,3).Select(GC.CollectionCount).ToArray();
            long cpu=Host.TotalProcessorTime.Ticks;
            long alloc=GC.GetAllocatedBytesForCurrentThread();
            long initialFace=e.FaceTicks,initialWind=e.WeatherTicks,samples=e.Samples;
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<frames;i++)
            {
                long t=Stopwatch.GetTimestamp();
                q=e.Prepare(model,scene.Box.Axis,rebuild:direct);
                f.Transport(q,speed,.1,20);
                ticks[i]=Stopwatch.GetTimestamp()-t;
            }
            long elapsed=Stopwatch.GetTimestamp()-start;
            alloc=GC.GetAllocatedBytesForCurrentThread()-alloc;
            cpu=Host.TotalProcessorTime.Ticks-cpu;
            pause=GC.GetTotalPauseDuration().Ticks-pause;
            for(int k=0;k<3;k++) counts[k]=GC.CollectionCount(k)-counts[k];
            var v=f.Publish();
            CheckHeatBudget(f.Substeps);
            Check(Math.Abs(v.SimulationSeconds-.1*frames)<1e-8,"time");
            if(window<0) return;
            rows.Add(new{window,key,model,h,speed,frames,ticks,elapsed,cpu,alloc,pause,counts,f.Substeps,initialFace,initialWind,
                faces=e.FaceTicks-initialFace,weather=e.WeatherTicks-initialWind,wind=e.Samples-samples,
                cells=e.Grid.Count,active=q.Active.Length,q.Inspected,q.MaxOut,checksum=v.Measure(),error=AuditHeat(e,v)});
        }
        int offset=round*7;
        var rotated=order.Skip(offset).Concat(order.Take(offset)).ToArray();
        for(int pass=-1;pass<4;pass++)
        {
            foreach(var item in (pass+round)%2==0?rotated.AsEnumerable():rotated.Reverse()) Window(item,pass);
            Console.WriteLine($"{name} pass {pass} steps {heatSteps}");
            Save(name,new{rows,round,checks,heatSteps,Stopwatch.Frequency});
        }
    }
}
