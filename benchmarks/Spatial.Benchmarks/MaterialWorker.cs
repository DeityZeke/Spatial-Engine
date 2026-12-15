using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Thermal;
using static ThermalSlab;
using static ThermalWorker;

internal sealed class MaterialWorker(int h, string trace, int every)
{
    private readonly ThermalSlab _slab = new(h,trace);
    private double _sink;
    private OccupancyView _view;
    private ThermalView? _reader;

    private struct Window
    {
        public long EditTicks, BindTicks, AdvanceTicks, PublishTicks, ReadTicks, AdvanceBytes, BindBytes,
            PublishBytes, ReadBytes, Substeps, Allocated;
        public int Publications, Advances, Edits;
        public double TotalUs;
    }

    private Window Execute(ThermalField field, int cycles)
    {
        Window w = default;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int cycle = 0; cycle < cycles; cycle++)
        for (int i = 0; i < 24; i++)
        {
            long a, t;
            if (trace == "dynamic" && i%12 == 0)
            {
                t = Stopwatch.GetTimestamp();
                var geometry = _slab.Door(i == 12);
                w.EditTicks += Stopwatch.GetTimestamp()-t;
                w.Edits++;
                a = GC.GetAllocatedBytesForCurrentThread();
                t = Stopwatch.GetTimestamp();
                field.BindGeometry(geometry);
                w.BindTicks += Stopwatch.GetTimestamp()-t;
                w.BindBytes += GC.GetAllocatedBytesForCurrentThread()-a;
            }
            a = GC.GetAllocatedBytesForCurrentThread();
            t = Stopwatch.GetTimestamp();
            w.Substeps += field.Advance(2);
            w.AdvanceTicks += Stopwatch.GetTimestamp()-t;
            w.AdvanceBytes += GC.GetAllocatedBytesForCurrentThread()-a;
            w.Advances++;
            if ((i+1)%every == 0)
            {
                a = GC.GetAllocatedBytesForCurrentThread();
                t = Stopwatch.GetTimestamp();
                field.Publish();
                w.PublishTicks += Stopwatch.GetTimestamp()-t;
                w.PublishBytes += GC.GetAllocatedBytesForCurrentThread()-a;
                w.Publications++;
            }
            a = GC.GetAllocatedBytesForCurrentThread();
            t = Stopwatch.GetTimestamp();
            var view = field.Acquire();
            _sink += view.Sample(Probe)+view.Average(Source);
            w.ReadTicks += Stopwatch.GetTimestamp()-t;
            w.ReadBytes += GC.GetAllocatedBytesForCurrentThread()-a;
        }
        w.TotalUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        w.Allocated = GC.GetAllocatedBytesForCurrentThread()-bytes;
        return w;
    }

    private static object Heap()
    {
        var gc = GC.GetGCMemoryInfo();
        var loh = gc.GenerationInfo[3];
        return new { gc.Index, gc.HeapSizeBytes, gc.TotalCommittedBytes, LohAfter=loh.SizeAfterBytes,
            LohFree=loh.FragmentationAfterBytes };
    }

    private object Pipeline()
    {
        using var proc = Process.GetCurrentProcess();
        var warm = new List<double>();
        var f = _slab.Create();
        long start = Stopwatch.GetTimestamp();
        do { warm.Add(Execute(f,1).TotalUs); }
        while (warm.Count < 8 || Stopwatch.GetElapsedTime(start).TotalSeconds < .75);
        int cycles = trace == "dynamic" ? 1 : h*h;
        f = _slab.Create();
        _sink = 0;
        var windows = new Window[7];
        var before = Heap();
        var cpu = proc.TotalProcessorTime;
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        var paused = GC.GetTotalPauseDuration();
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < windows.Length; i++) windows[i] = Execute(f,cycles);
        double elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        double cpuMs = (proc.TotalProcessorTime - cpu).TotalMilliseconds;
        var runtime = new { elapsedMs,cpuMs,Gen0=GC.CollectionCount(0)-gen0,Gen1=GC.CollectionCount(1)-gen1,
            Gen2=GC.CollectionCount(2)-gen2,PauseMs=(GC.GetTotalPauseDuration()-paused).TotalMilliseconds,before,after=Heap() };
        var view = f.Acquire();
        var balance = view.Measure();
        if (view.SimulationSeconds != 7*cycles*48 || balance.InjectedJ != 6400*view.SimulationSeconds ||
            !(balance.AbsoluteErrorJ <= 1e-5+1e-10*balance.InjectedJ) || !double.IsFinite(_sink))
            throw new InvalidOperationException("Energy");
        return new
        {
            WarmCycleUs=warm,CyclesPerWindow=cycles,windows,runtime,balance,Checksum=_sink,
            view.Substeps,view.SimulationSeconds,Publications=view.Revision,f.SourceCount,f.StableSeconds,
            MinDt=windows.Min(w=>2d*w.Advances/w.Substeps),MaxDt=windows.Max(w=>2d*w.Advances/w.Substeps),
            ProcessedCells=view.Substeps*_slab.Grid.Count,Exchanges=view.Substeps*_slab.Grid.Faces,
            FaceSlots=view.Substeps*(_slab.Mapped ? 3L*_slab.Grid.Count : _slab.Grid.Faces),
            OccupancyPointQueries=windows.Sum(w=>w.Edits)*131072L,RegionalClassifications=0,
            Observations=windows.Sum(w=>w.Advances)
        };
    }

    private object Diagnostics()
    {
        var f = _slab.Create();
        Execute(f,1);
        var held = f.Acquire();
        var work = new ThermalWork();
        long steps = f.Substeps;
        for (int i = 0; i < 24; i++) f.Advance(2,work);
        var v = f.Publish();
        object? map = null;
        if (_slab.Mapped)
        {
            var initial = new ThermalWork();
            var edits = new ThermalWork();
            var geo = _slab.World.Acquire();
            var same = Bulk(8192,_=>f.BindGeometry(geo));
            var creation = Bulk(1,_=>GC.KeepAlive(new ThermalMap(_slab.Grid,geo,_slab.Empty,_slab.Solid,null)));
            for (int i = 0; i < 6; i++)
            {
                GC.KeepAlive(new ThermalMap(_slab.Grid,geo,_slab.Empty,_slab.Solid,null,work:initial));
                f.BindGeometry(_slab.Door(i%2==1),null,edits);
            }
            map = new { initial,edits,Passes=6,same,creation };
        }
        var result = new
        {
            map,Substeps=f.Substeps-steps,work.ExchangeTicks,work.SourceTicks,
            FirstCycle=new { Local=held.Sample(Probe),Mean=held.Average(Source),Balance=held.Measure() },
            OccupancyAcquire=Bulk(65536,_=>_view=_slab.World.Acquire()),
            Acquire=Bulk(65536,_=>_reader=f.Acquire()),
            Point=Bulk(65536,_=>_sink+=v.Sample(Probe)),
            Average=Bulk(8192,_=>_sink+=v.Average(Source)),
            HeldRead=Bulk(8192,_=>_sink+=held.Sample(Probe)+held.Average(Source))
        };
        GC.KeepAlive(_view);
        GC.KeepAlive(_reader);
        _reader = null;
        return result;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private object Ownership()
    {
        long baseline = GC.GetTotalMemory(true);
        var f = _slab.Create();
        f.Advance(2);
        f.Publish();
        long current = GC.GetTotalMemory(true);
        long held = Hold(f);
        long released = GC.GetTotalMemory(true);
        GC.KeepAlive(f);
        return new { baseline,current,held,released,CurrentDelta=current-baseline,TwoExtraDelta=held-current,
            AfterRelease=released-current,BufferBytes=8L*_slab.Grid.Count,CapacityBytes=_slab.Mapped?8L*_slab.Grid.Count:0,
            MaskBytes=_slab.Mapped?_slab.Grid.Count:0,FaceBytes=_slab.Mapped?24L*_slab.Grid.Count:0 };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private long Hold(ThermalField f)
    {
        var one = f.Acquire();
        if (trace == "dynamic") f.BindGeometry(_slab.Door(false));
        f.Advance(2);
        var two = f.Publish();
        if (trace == "dynamic") f.BindGeometry(_slab.Door(true));
        f.Advance(2);
        f.Publish();
        long held = GC.GetTotalMemory(true);
        GC.KeepAlive(one);
        GC.KeepAlive(two);
        return held;
    }

    internal static void Run(string[] args)
    {
        if (args is not [_, "1" or "2" or "4", "homogeneous" or "static" or "dynamic" or "physical",
            "2" or "4", "1" or "2" or "3", _, _, _] || args[3]=="4" && (args[1]=="4" || args[2]!="static"))
            throw new ArgumentException("width trace every repeat revision plan file");
        var worker = new MaterialWorker(int.Parse(args[1]),args[2],int.Parse(args[3]));
        var slab = worker._slab;
        long bytes;
        long t = Stopwatch.GetTimestamp();
        var first = slab.World.Acquire();
        long acquireTicks = Stopwatch.GetTimestamp()-t;
        GC.KeepAlive(first);
        bytes = GC.GetAllocatedBytesForCurrentThread();
        t = Stopwatch.GetTimestamp();
        var cold = slab.Create();
        var setup = new { acquireTicks,Us=Stopwatch.GetElapsedTime(t).TotalMicroseconds,Bytes=GC.GetAllocatedBytesForCurrentThread()-bytes };
        GC.KeepAlive(cold);
        var pipeline = worker.Pipeline();
        var diagnostic = worker.Diagnostics();
        var ownership = worker.Ownership();
        var report = new
        {
            args,Revision=args[5],Plan=args[6],Repeat=int.Parse(args[4]),Trace=args[2],PublishEvery=int.Parse(args[3]),
            grid=slab.Grid,slab.Mapped,slab.Empty,slab.Solid,AdvanceSeconds=2,AdvanceHz=10,Source,Probe,Stopwatch.Frequency,
            RuntimeInformation.FrameworkDescription,RuntimeInformation.OSDescription,Arch=RuntimeInformation.ProcessArchitecture.ToString(),
            Build=typeof(MaterialWorker).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration,
            GCSettings.IsServerGC,Latency=GCSettings.LatencyMode.ToString(),Settings=GC.GetConfigurationVariables(),
            setup,pipeline,diagnostic,ownership
        };
        File.WriteAllText(args[7],JsonSerializer.Serialize(report,new JsonSerializerOptions { IncludeFields=true }));
    }
}
