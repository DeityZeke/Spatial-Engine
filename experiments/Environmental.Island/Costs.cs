using System.Diagnostics;
using static System.Diagnostics.Stopwatch;
namespace IslandLab;

static class Costs
{
    public static void Run(string dir,int worker)
    {
        using var output=new StreamWriter(Path.Combine(dir,$"worker{worker}.csv")) { AutoFlush=true };
        output.WriteLine("worker,caseName,n,width,layers,active,steps,solves,dtMin,pubEvery,frames,reads,retained,initMs,elapsedMs,cpuMs,thermalMs,momentumMs,pressureMs,boundaryMs,transportMs,moistureMs,auditMs,publishMs,sampleMs,stepP50us,stepP99us,stateB,scratchB,meshB,retainedB,allocInitB,allocRunB,managedEndB,workingSetB,gc0,gc1,gc2,pauseMs,check");
        var s=new Scene("Base",Moist:true,Rain:true);
        var cases=new (Scene Scene,int Every,int Keep)[]{
            (s,0,0),(s with {Name="Extent",Width=36000},0,0),
            (s with {Name="Pitch",Width=36000,N=48},0,0),
            (s with {Name="Horizontal",N=48},0,0),(s with {Name="Vertical",Layers=9},0,0),
            (s with {Name="Periodic"},600,1),(s with {Name="Frequent"},60,1),(s with {Name="History"},60,4)
        };
        using var process=Process.GetCurrentProcess();
        _=process.TotalProcessorTime;
        Measure(s with {Name="Startup"},60,1,600);
        Measure(s with {Name="Rehearsal"},60,4,3600);
        if(worker==2) Array.Reverse(cases);
        foreach(var item in cases) Measure(item.Scene,item.Every,item.Keep,3600);

        void Measure(Scene scene,int every,int keep,int duration)
        {
            static double Ms(long ticks)=>ticks*1000d/Frequency;
            double[] samples=new double[duration*4];
            long initB=GC.GetAllocatedBytesForCurrentThread(), t=GetTimestamp();
            var a=new Atmosphere(scene);
            var ring=new Frame?[keep];
            double init=Ms(GetTimestamp()-t);
            long alloc=GC.GetAllocatedBytesForCurrentThread();
            int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
            var gc=GC.GetTotalPauseDuration();
            double check=0;
            int pubs=0;
            long publishing=0,reading=0;
            TimeSpan cpu=process.TotalProcessorTime;
            long start=GetTimestamp();
            while(a.Time<duration)
            {
                t=GetTimestamp();
                a.Step(duration-a.Time);
                samples[a.Steps-1]=Ms(GetTimestamp()-t)*1000;
                if(every==0 || a.Time%every!=0) continue;
                t=GetTimestamp();
                var frame=new Frame(a);
                ring[pubs++%keep]=frame;
                publishing+=GetTimestamp()-t;
                t=GetTimestamp();
                for(int j=0;j<128;j++)
                    check+=frame.Sample((j%16-8)*900,(j/16-4)*1100,1500,a.Time)!.Value.AirC;
                reading+=GetTimestamp()-t;
            }
            double wall=Ms(GetTimestamp()-start);
            long traffic=GC.GetAllocatedBytesForCurrentThread()-alloc;
            double processor=(process.TotalProcessorTime-cpu).TotalMilliseconds;
            double pause=(GC.GetTotalPauseDuration()-gc).TotalMilliseconds;
            g0=GC.CollectionCount(0)-g0; g1=GC.CollectionCount(1)-g1; g2=GC.CollectionCount(2)-g2;
            long endHeap=GC.GetTotalMemory(false);
            process.Refresh();
            Checks.Need(endHeap<1L<<30 && wall<300000,"budget");
            Array.Sort(samples,0,(int)a.Steps);
            double p50=samples[(a.Steps-1)/2],p99=samples[(int)Math.Ceiling(.99*a.Steps)-1];
            long held=ring.Sum(f=>f?.Bytes??0);
            output.WriteLine($"{worker},{scene.Name},{scene.N},{scene.Width},{scene.Layers},{a.Active},{a.Steps},{a.Solves},{a.Shortest},{every},{pubs},{pubs*128},{keep},{init},{wall},{processor},{Ms(a.ThermalTicks)},{Ms(a.MomentumTicks)},{Ms(a.PressureTicks)},{Ms(a.BoundaryTicks)},{Ms(a.TransportTicks)},{Ms(a.MoistureTicks)},{Ms(a.AuditTicks)},{Ms(publishing)},{Ms(reading)},{p50},{p99},{a.StateBytes},{a.ScratchBytes},{a.MeshBytes},{held},{alloc-initB},{traffic},{endHeap},{process.WorkingSet64},{g0},{g1},{g2},{pause},{check}");
            GC.KeepAlive(a);
        }
    }
}
