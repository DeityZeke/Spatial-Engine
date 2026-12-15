using System.Diagnostics;
using System.Runtime;
using SpatialLab.Downstream;
using SpatialLab.Flow;

static partial class Program
{
    private record Trial(long Cost,long Prepare,long Readable,long Geometry,long Reuse,long[] Builds,long[] Edits,
        long Alloc,long Pauses,int Overlap,long Sampling,long Motion,long Acquisition,long High,double Checksum,long Samples);
    private record Pair(Trial Steady,Trial Dynamic);
    private record Window(double Seconds,double Median,double[] Static,double[] Dynamic,long Cpu100ns,
        int[] GCCounts,long Heap,long LOH,long Pause100ns,Pair[] Episodes);

    private static readonly Process Self=Process.GetCurrentProcess();
    private static readonly long Hz=Stopwatch.Frequency;

    private static Trial Episode(WindScene scene,SweepOptions options,bool edits,List<object>? memory)
    {
        var rebuild=new long[edits?11:1];
        var latency=new long[edits?10:0];
        int build=0, overlap=0;
        long acquire=0, high=0;
        long prep=0, read=0, geo=0, reuse=0;
        long allocated=GC.GetAllocatedBytesForCurrentThread();
        long pause=GC.GetTotalPauseDuration().Ticks;
        long start=Stopwatch.GetTimestamp();
        scene.Wind=new();
        WindTracks points=new();
        points.SheetB();
        DownstreamView? held=null;
        for(int tick=0;tick<100;tick++)
        {
            bool edit=edits && tick%10==5;
            if(edit)
            {
                held=scene.View;
                long stage=Stopwatch.GetTimestamp();
                scene.Toggle();
                geo+=Stopwatch.GetTimestamp()-stage;
            }
            long prior=edit||tick==0?GC.GetTotalPauseDuration().Ticks:0;
            long begin=Stopwatch.GetTimestamp();
            scene.Bind(options);
            long acquireStart=options.Detail ? Stopwatch.GetTimestamp() : 0;
            var current=scene.View;
            if(options.Detail) acquire+=Stopwatch.GetTimestamp()-acquireStart;
            long delta=Stopwatch.GetTimestamp()-begin;
            read+=delta;
            if(scene.Last is {} work)
            {
                if(!current.Resolved || work.ExchangeResidual>1e-6) throw new InvalidOperationException("unresolved");
                if(prior!=GC.GetTotalPauseDuration().Ticks) overlap++;
                if(edit) latency[build-1]=delta;
                prep+=work.PrepareTicks;
                rebuild[build++]=work.PrepareTicks;
                if(options.Detail) high=Math.Max(high,GC.GetTotalMemory(false));
                if(memory is { Count:<64 })
                    memory.Add(new {tick,work,delta,current.PayloadBytes,heldBytes=held?.PayloadBytes??0,
                        heap=GC.GetTotalMemory(false)});
            }
            else reuse+=delta;
            for(int step=0;step<12;step++) points.Advance(scene,options.Detail);
            if(tick%10==6) { GC.KeepAlive(held); held=null; }
        }
        long elapsed=Stopwatch.GetTimestamp()-start;
        if(build!=rebuild.Length || scene.Closed) throw new InvalidOperationException("episode mismatch");
        return new(elapsed,prep,read,geo,reuse,rebuild,latency,GC.GetAllocatedBytesForCurrentThread()-allocated,
            GC.GetTotalPauseDuration().Ticks-pause,overlap,points.SamplingTicks,points.MovementTicks,acquire,high,
            points.Points.Sum(p=>p.Position.Z),points.Samples);
    }

    private static double Median(IEnumerable<double> data)
    {
        var a=data.Order().ToArray();
        return (a[(a.Length-1)/2]+a[a.Length/2])*.5;
    }

    private static void Campaign(string[] args)
    {
        long processToEntry=DateTime.UtcNow.Ticks-Self.StartTime.ToUniversalTime().Ticks;
        string label=args[2], round=args[3];
        bool detail=round=="detail";
        var opt=label=="A"?new SweepOptions():Model(label switch {"N"=>BeamLayout.Split,"M"=>BeamLayout.Merge,_=>BeamLayout.Fine});
        opt=opt with{Detail=detail};
        List<object>? memory=detail?[]:null;
        long start=Stopwatch.GetTimestamp();
        var scene=WindScene.Sparse();
        long setup=Stopwatch.GetTimestamp()-start;
        Pair Run()=>new(Episode(scene,opt,false,memory),Episode(scene,opt,true,memory));
        var cold=Run();
        Window Collect()
        {
            List<Pair> pairs=[];
            long cpu=Self.TotalProcessorTime.Ticks;
            long pause=GC.GetTotalPauseDuration().Ticks;
            int[] gc=[GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2)];
            long t=Stopwatch.GetTimestamp();
            do { pairs.Add(Run()); } while(Stopwatch.GetTimestamp()-t<Hz);
            double seconds=(Stopwatch.GetTimestamp()-t)/(double)Hz;
            cpu=Self.TotalProcessorTime.Ticks-cpu;
            for(int i=0;i<3;i++) gc[i]=GC.CollectionCount(i)-gc[i];
            var info=GC.GetGCMemoryInfo();
            double[] Summarize(IEnumerable<Trial> rows)=>[
                Median(rows.Select(x=>(double)x.Prepare)),Median(rows.Select(x=>(double)x.Readable)),
                Median(rows.Select(x=>(double)x.Cost))];
            return new(seconds,Median(pairs.Select(p=>(double)p.Steady.Cost+p.Dynamic.Cost)),
                Summarize(pairs.Select(p=>p.Steady)),Summarize(pairs.Select(p=>p.Dynamic)),cpu,gc,
                GC.GetTotalMemory(false),info.GenerationInfo[3].SizeAfterBytes,
                GC.GetTotalPauseDuration().Ticks-pause,pairs.ToArray());
        }
        List<Window> warm=[];
        bool stable=false;
        while(warm.Sum(x=>x.Seconds)<30)
        {
            warm.Add(Collect());
            if(warm.Sum(x=>x.Seconds)<5 || warm.Sum(x=>x.Episodes.Length)<10) continue;
            var trio=warm.TakeLast(3).ToArray();
            double median=Median(trio.SelectMany(x=>x.Episodes.Select(p=>(double)p.Steady.Cost+p.Dynamic.Cost)));
            stable=trio.All(x=>Math.Abs(x.Median/median-1)<=.05) && Math.Abs(trio[2].Median/trio[0].Median-1)<=.03;
            if(stable) break;
        }
        scene=WindScene.Sparse();
        memory?.Clear();
        var windows=Enumerable.Range(0,10).Select(_=>Collect()).ToArray();
        bool drift=false;
        foreach(var group in new[]{windows.Select(w=>w.Static).ToArray(),windows.Select(w=>w.Dynamic).ToArray()})
            for(int key=0;key<3;key++)
                drift|=Math.Abs(Median(group.TakeLast(3).Select(x=>x[key]))/Median(group.Take(3).Select(x=>x[key]))-1)>.1;
        Save($"perf-{label}-{round}",new {label,round,Hz,processToEntry,setup,cold,stable,drift,warm,windows,memory,
            Environment.ProcessId,Environment.Version,gc=GC.GetConfigurationVariables(),
            tier=Environment.GetEnvironmentVariable("DOTNET_TieredCompilation")??"default",
            pgo=Environment.GetEnvironmentVariable("DOTNET_TieredPGO")??"default",GCSettings.IsServerGC});
        Console.WriteLine($"{round} {label} warm {warm.Count} stable {stable} drift {drift}");
    }
}
