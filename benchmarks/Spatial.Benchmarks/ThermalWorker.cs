using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Thermal;

internal sealed class ThermalWorker
{
    private const int Seed = 317;
    private readonly ThermalGrid _grid;
    private readonly string _trace;
    private readonly int _publishEvery;
    private readonly DomainPoint[] _positions = new DomainPoint[256];
    private readonly double[] _results = new double[256];
    private static readonly DomainBounds Box = new(new(-14,-2,-4),new(-6,6,4));
    private double _sink;
    private ThermalView? _read;

    private ThermalWorker(int h, string trace, int cadence)
    {
        _grid = ThermalSlice.Grid(h);
        _trace = trace;
        _publishEvery = cadence;
        var random = new Random(Seed);
        for (int i = 0; i < _positions.Length; i++)
            _positions[i] = new(random.NextDouble()*64-32,random.NextDouble()*32-8,random.NextDouble()*64-32);
    }

    private ThermalField Create()
    {
        var f = new ThermalField(_grid);
        if (_trace != "uniform") f.RegisterSource(1,ThermalSlice.Left,1000);
        if (_trace == "moving") f.RegisterSource(2,ThermalSlice.Left,500);
        return f;
    }

    private void Move(ThermalField f, int step)
    {
        if (_trace == "moving" && step % 6 == 0)
            f.MoveSource(1,step % 12 == 0 ? ThermalSlice.Left : ThermalSlice.Right);
    }

    private struct Window
    {
        public long AdvanceTicks, PublishTicks, ReadTicks, AdvanceBytes, PublishBytes, ReadBytes, Substeps;
        public int Publications, Advances;
        public double TotalUs;
        public long Allocated;
    }

    private Window Execute(ThermalField field, int cycles)
    {
        Window w = default;
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int cycle = 0; cycle < cycles; cycle++)
        for (int i = 0; i < 24; i++)
        {
            Move(field,i);
            long a = GC.GetAllocatedBytesForCurrentThread();
            long t = Stopwatch.GetTimestamp();
            w.Substeps += field.Advance(2);
            w.AdvanceTicks += Stopwatch.GetTimestamp()-t;
            w.AdvanceBytes += GC.GetAllocatedBytesForCurrentThread()-a;
            w.Advances++;
            if ((i+1) % _publishEvery == 0)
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
            var v = field.Acquire();
            _sink += v.Sample(ThermalSlice.Left);
            v.SamplePositions(_positions,_results);
            _sink += _results[i] + v.Average(Box);
            w.ReadTicks += Stopwatch.GetTimestamp()-t;
            w.ReadBytes += GC.GetAllocatedBytesForCurrentThread()-a;
        }
        w.TotalUs = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        w.Allocated = GC.GetAllocatedBytesForCurrentThread()-bytes;
        return w;
    }

    private object Pipeline()
    {
        var proc = Process.GetCurrentProcess();
        var warm = new List<double>();
        var f = Create();
        long start = Stopwatch.GetTimestamp();
        do { warm.Add(Execute(f,1).TotalUs); }
        while (warm.Count < 8 || Stopwatch.GetElapsedTime(start).TotalSeconds < .75);

        int cycles = _grid.CellMetres * _grid.CellMetres;
        f = Create();
        _sink = 0;
        var windows = new Window[7];
        var cpu = proc.TotalProcessorTime;
        int gen0 = GC.CollectionCount(0), gen1 = GC.CollectionCount(1), gen2 = GC.CollectionCount(2);
        var paused = GC.GetTotalPauseDuration();
        start = Stopwatch.GetTimestamp();
        for (int i = 0; i < windows.Length; i++) windows[i] = Execute(f,cycles);
        double elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        double cpuMs = (proc.TotalProcessorTime - cpu).TotalMilliseconds;
        var runtime = new { elapsedMs, cpuMs, Gen0=GC.CollectionCount(0)-gen0, Gen1=GC.CollectionCount(1)-gen1,
            Gen2=GC.CollectionCount(2)-gen2, PauseMs=(GC.GetTotalPauseDuration()-paused).TotalMilliseconds };
        var view = f.Acquire();
        var balance = view.Measure();
        double expected = view.SimulationSeconds * (_trace == "moving" ? 1500 : _trace == "stationary" ? 1000 : 0);
        if (view.SimulationSeconds != 7*cycles*48 || balance.InjectedJ != expected ||
            !(balance.AbsoluteErrorJ <= 1e-5+1e-10*expected) || !double.IsFinite(_sink)) throw new InvalidOperationException("Energy");
        return new
        {
            WarmCycleUs = warm, CyclesPerWindow = cycles, windows, runtime, balance, Checksum=_sink,
            view.Substeps, view.SimulationSeconds, Publications=view.Revision, f.SourceCount,
            ProcessedCells=view.Substeps*_grid.Count, Exchanges=view.Substeps*_grid.Faces,
            Samples=windows.Sum(w=>w.Advances)*257, Boxes=windows.Sum(w=>w.Advances)
        };
    }

    private object Diagnostics()
    {
        var f = Create();
        var work = new ThermalWork();
        var slice = new double[_grid.Width*_grid.Depth];
        ThermalView? before = null;
        for (int i = 0; i < 24; i++)
        {
            if (i == 23) before = f.Publish();
            Move(f,i);
            f.Advance(2,work);
        }
        var view = f.Publish();
        int changed = 0;
        for (int z = 0; z < _grid.Depth; z++)
        for (int y = 0; y < _grid.Height; y++)
        for (int x = 0; x < _grid.Width; x++)
        {
            var p = _grid.Center(x,y,z);
            if (Math.Abs(view.Sample(p)-before!.Sample(p)) > 1e-6) changed++;
        }
        // Repeat complete cycles to amortize the phase clocks. Source time includes the empty-loop clock floor.
        work = new();
        int cycles = 4*_grid.CellMetres*_grid.CellMetres;
        long steps = f.Substeps;
        for (int n = 0; n < cycles; n++)
        for (int i = 0; i < 24; i++)
        {
            Move(f,i);
            f.Advance(2,work);
        }
        var result = new
        {
            changed, ThresholdK=1e-6, ComparedSeconds=new[]{46,48}, Left=view.Sample(ThermalSlice.Left),
            Right=view.Sample(ThermalSlice.Right), Mean=view.Average(Box), Balance=view.Measure(),
            Substeps=f.Substeps-steps, work.ExchangeTicks, work.SourceTicks,
            Acquire = Bulk(65536, _ => _read=f.Acquire()),
            Point = Bulk(65536, i => _sink+=view.Sample(_positions[i&255])),
            Batch = Bulk(512, i => { view.SamplePositions(_positions,_results); _sink+=_results[i&255]; }),
            Average = Bulk(2048, _ => _sink+=view.Average(Box)),
            Slice = Bulk(128, i => { ThermalSlice.Prepare(view,slice); _sink+=slice[i]; }),
            Registration = Registration(f),
            RegisterRemove = Bulk(8192, _ => { f.RegisterSource(99,ThermalSlice.Left,1000); f.RemoveSource(99); }),
            Move = Movement(f),
            UniformConstruction = Bulk(4, _ => _read=new ThermalField(_grid).Acquire()),
            InitializedConstruction = Bulk(4, _ => _read=new ThermalField(_grid, p => p.X < 0 ? 21 : 20).Acquire())
        };
        GC.KeepAlive(_read);
        return result;
    }

    private static object Registration(ThermalField field)
    {
        // Ascending inserts and reverse removals preserve the existing trace's membership.
        const int count = 256;
        var us = new double[7];
        var bytes = new long[7];
        for (int round = -2; round < us.Length; round++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++) field.RegisterSource(100+i,ThermalSlice.Left,1000);
            if (round >= 0)
            {
                us[round] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                bytes[round] = GC.GetAllocatedBytesForCurrentThread()-allocated;
            }
            for (int i = count-1; i >= 0; i--) field.RemoveSource(100+i);
        }
        return new { count, us, bytes };
    }

    private static object Movement(ThermalField f)
    {
        f.RegisterSource(99,ThermalSlice.Left,1000);
        var moves = Bulk(16384, i => f.MoveSource(99,(i&1)==0 ? ThermalSlice.Right : ThermalSlice.Left));
        f.RemoveSource(99);
        return moves;
    }

    internal static object Bulk(int count, Action<int> operation)
    {
        var us = new double[7];
        var bytes = new long[7];
        for (int r = -2; r < us.Length; r++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < count; i++) operation(i);
            if (r < 0) continue;
            us[r] = Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            bytes[r] = GC.GetAllocatedBytesForCurrentThread()-allocated;
        }
        return new { count, us, bytes };
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private object Ownership()
    {
        _read = null;
        long baseline = GC.GetTotalMemory(true);
        var f = Create();
        f.Advance(2);
        var first = f.Publish();
        long current = GC.GetTotalMemory(true);
        f.Advance(2);
        var second = f.Publish();
        f.Advance(2);
        var third = f.Publish();
        long held = GC.GetTotalMemory(true);
        GC.KeepAlive(first);
        GC.KeepAlive(second);
        GC.KeepAlive(third);
        GC.KeepAlive(f);
        return new { baseline, current, held, CurrentDelta=current-baseline, TwoExtraDelta=held-current,
            BufferBytes=8L*_grid.Count, WriterBuffers=2, CurrentPublished=1, HeldReaders=2 };
    }

    public static void Run(string[] args)
    {
        if (args is not [_, "1" or "2" or "4", "uniform" or "stationary" or "moving", "1" or "2", "1" or "2" or "3", _, _] ||
            args[3]=="1" && (args[1]!="2" || args[2]!="moving")) throw new ArgumentException("width trace every repeat revision file");
        var worker = new ThermalWorker(int.Parse(args[1]),args[2],int.Parse(args[3]));
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        long t = Stopwatch.GetTimestamp();
        var cold = worker.Create();
        var setup = new { Us=Stopwatch.GetElapsedTime(t).TotalMicroseconds, Bytes=GC.GetAllocatedBytesForCurrentThread()-bytes };
        GC.KeepAlive(cold);
        var pipeline = worker.Pipeline();
        var diagnostic = worker.Diagnostics();
        var ownership = worker.Ownership();
        var grid = worker._grid;
        var report = new
        {
            args, Revision=args[5], Repeat=int.Parse(args[4]), Trace=worker._trace, PublishEvery=worker._publishEvery,
            Seed, grid, AdvanceSeconds=2, AdvanceHz=10, BatchSize=256, Box, Stopwatch.Frequency,
            RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription, Arch=RuntimeInformation.ProcessArchitecture.ToString(),
            Build=typeof(ThermalWorker).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration,
            GCSettings.IsServerGC, Latency=GCSettings.LatencyMode.ToString(),
            Overrides=new[]{"DOTNET_TieredCompilation","DOTNET_TieredPGO","DOTNET_gcServer","DOTNET_gcConcurrent"}
                .ToDictionary(x=>x,Environment.GetEnvironmentVariable),
            setup, pipeline, diagnostic, ownership
        };
        File.WriteAllText(args[6],JsonSerializer.Serialize(report,new JsonSerializerOptions { IncludeFields=true }));
    }
}
