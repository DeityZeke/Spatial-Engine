using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Thermal;
using static ThermalSlab;
using static ThermalWorker;

internal sealed class RefinementWorker(string trace,string mode,int pins)
{
    private readonly RefinementFixture _scene = new(trace);
    private readonly double[] _samples = new double[64];
    private ThermalField? _dense;
    private RefinedThermalField? _local;
    private double _sink;
    private object? _held;

    private void Create()
    {
        if (mode=="patch") _local = _scene.Refined(pins);
        else _dense = _scene.Dense(mode=="fine"?1:4);
    }

    private struct Window
    {
        public long TotalTicks,AdvanceTicks,PublishTicks,ReadTicks,EditTicks,BindTicks,AdvanceBytes,PublishBytes,
            BindBytes,ReadBytes,TotalBytes,Queries,Classifications,StabilityParents,StabilityLeaves,Records,Changes;
        public int Edits,Substeps,Slow,SlowWithPause,Pauses,Fallbacks;
        public double MaxMs,MaxPauseMs;
    }
    private static long Bytes => GC.GetAllocatedBytesForCurrentThread();
    private static long Clock => Stopwatch.GetTimestamp();

    private Window Cycle()
    {
        Window w = default;
        long baseline = Bytes, start = Clock;
        for (int i = 0; i < 24; i++)
        {
            var paused = GC.GetTotalPauseDuration();
            long begin = Clock;
            var change = _scene.Edit(i);
            if (change != null)
            {
                w.Edits++;
                w.EditTicks += Clock-begin;
                long a = Bytes, t = Clock;
                if (_local != null) _local.BindGeometry(change);
                else _dense!.BindGeometry(change.After);
                w.BindTicks += Clock-t;
                w.BindBytes += Bytes-a;
                if (_local != null)
                {
                    var m = _local.LastWork;
                    w.Queries += m.Points;
                    w.Classifications += m.Classifications;
                    w.StabilityParents += m.StabilityParents;
                    w.StabilityLeaves += m.StabilityLeaves;
                    w.Records += m.FaceRecords;
                    w.Changes += m.Replacements;
                    w.Fallbacks += m.FullFallbacks;
                }
                else if (!change.Before.SharesPublicationWith(change.After)) w.Queries += 131072;
            }
            long bytes = Bytes, tick = Clock;
            w.Substeps += _local?.Advance(2) ?? _dense!.Advance(2);
            w.AdvanceTicks += Clock-tick;
            w.AdvanceBytes += Bytes-bytes;
            if (i%2==1)
            {
                bytes = Bytes;
                tick = Clock;
                if (_local != null) _local.Publish();
                else _dense!.Publish();
                w.PublishTicks += Clock-tick;
                w.PublishBytes += Bytes-bytes;
            }
            bytes = Bytes;
            tick = Clock;
            if (_local != null)
            {
                var v = _local.Acquire();
                v.SamplePositions(_scene.Points,_samples);
                _sink += v.Sample(Probe)+v.Average(Source)+_samples[i];
            }
            else
            {
                var v = _dense!.Acquire();
                v.SamplePositions(_scene.Points,_samples);
                _sink += v.Sample(Probe)+v.Average(Source)+_samples[i];
            }
            w.ReadTicks += Clock-tick;
            w.ReadBytes += Bytes-bytes;
            double ms = Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            double pause = (GC.GetTotalPauseDuration()-paused).TotalMilliseconds;
            if (ms>5) { w.Slow++; if (pause>0) w.SlowWithPause++; }
            if (pause>0) w.Pauses++;
            w.MaxPauseMs = Math.Max(w.MaxPauseMs,pause);
            w.MaxMs = Math.Max(w.MaxMs,ms);
        }
        w.TotalTicks = Clock-start;
        w.TotalBytes = Bytes-baseline;
        return w;
    }

    private static object Heap()
    {
        var info = GC.GetGCMemoryInfo();
        var loh = info.GenerationInfo[3];
        return new { info.Index,info.HeapSizeBytes,Loh=loh.SizeAfterBytes,Free=loh.FragmentationAfterBytes };
    }

    private object Pipeline()
    {
        using var proc = Process.GetCurrentProcess();
        var warm = new List<long>();
        long start = Clock;
        do { warm.Add(Cycle().TotalTicks); } while (warm.Count<8 || Stopwatch.GetElapsedTime(start).TotalSeconds<.75);
        if (trace=="wall") _scene.Geometry.Apply(_scene.DoorSteps[0]);
        Create();
        _sink = 0;
        var windows = new Window[7];
        var before = Heap();
        var cpu = proc.TotalProcessorTime;
        int a = GC.CollectionCount(0), b = GC.CollectionCount(1), c = GC.CollectionCount(2);
        var paused = GC.GetTotalPauseDuration();
        start = Clock;
        for (int i = 0; i < 7; i++) windows[i] = Cycle();
        double elapsedMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        double cpuMs = (proc.TotalProcessorTime-cpu).TotalMilliseconds;
        var runtime = new { elapsedMs,cpuMs,Gen0=GC.CollectionCount(0)-a,Gen1=GC.CollectionCount(1)-b,
            Gen2=GC.CollectionCount(2)-c,PauseMs=(GC.GetTotalPauseDuration()-paused).TotalMilliseconds,before,after=Heap() };
        var balance = _local?.Acquire().Measure() ?? _dense!.Acquire().Measure();
        int leaves = _local?.LeafCount ?? _dense!.Grid.Count;
        long faces = _local?.FaceCount ?? _dense!.Grid.Faces;
        long steps = _local?.Substeps ?? _dense!.Substeps;
        long published = _local?.Acquire().Revision ?? _dense!.Acquire().Revision;
        int blocks = _local?.FineBlocks ?? 0;
        if (!(balance.AbsoluteErrorJ<=1e-5+1e-10*(Math.Abs(balance.InitialJ)+balance.InjectedJ)) ||
            !double.IsFinite(_sink) || balance.InjectedJ!=(trace=="wall"?0:336*6400) || published!=84 ||
            _local!=null && (blocks!=(trace=="wall"?128:pins) || leaves!=2048+63*blocks ||
                _local.ProcessedLeaves!=steps*leaves || _local.ProcessedFaces!=steps*faces))
            throw new InvalidOperationException("Workload invariant");
        return new { warm,windows,runtime,balance,leaves,faces,steps,published,blocks,Checksum=_sink,
            CoarseLeaves=mode=="fine"?0:2048-blocks,FineLeaves=mode=="fine"?leaves:64*blocks,
            ProcessedLeaves=steps*leaves,ProcessedFaces=steps*faces,SeamSubfaces=_local?.SeamSubfaces??0,
            _local?.SeamToFineJ,_local?.SeamAbsoluteJ,StableSeconds=_local?.StableSeconds??_dense!.StableSeconds,
            EnergyBytes=8L*leaves,CapacityBytes=8L*leaves,LinkBytes=_local?.LinkBytes??24L*leaves,
            Seconds=336,Dt=336d/steps,SnapshotPayload=_local?.Acquire().PayloadBytes??8L*leaves };
    }

    private object Diagnostics()
    {
        var d = _dense;
        var f = _local;
        var work = new ThermalWork();
        int steps = 0;
        for (int i=0;i<24;i++) steps += f?.Advance(2,work) ?? d!.Advance(2,work);
        var geometry = _scene.Geometry.Acquire();
        object? map = null;
        if (f!=null)
        {
            var same = Bulk(8192,_=>f.BindGeometry(geometry));
            // Isolate one edit even in static workers. Alternate two effective publications.
            var cell = trace=="wall"?new GridPoint(1,2,1):RefinementFixture.Toggle;
            var changes = Enumerable.Range(0,10).Select(i=>_scene.Geometry.Apply([new(cell,(i%2==0)==(trace!="wall"))])).ToArray();
            var bindings = new List<object>();
            foreach (var change in changes)
            {
                long bytes=Bytes, t=Clock;
                f.BindGeometry(change);
                bindings.Add(new {Ticks=Clock-t,Allocated=Bytes-bytes,f.LastWork});
            }
            var full = Bulk(2,i=>f.BindGeometry(changes[i].After));
            var rebuild = Bulk(1,_=>GC.KeepAlive(_scene.Refined(pins)));
            map = new {same,bindings,full,rebuild,FullWork=f.LastWork};
        }
        var lab = f?.Acquire();
        var dense = d?.Acquire();
        return new {steps,work.ExchangeTicks,work.SourceTicks,map,
            Acquire=Bulk(32768,_=>_held=f!=null?(object)f.Acquire():d!.Acquire()),
            Point=Bulk(32768,i=>_sink+=lab?.Sample(_scene.Points[i&63])??dense!.Sample(_scene.Points[i&63])),
            Batch=Bulk(512,i=>{
                if (lab!=null) lab.SamplePositions(_scene.Points,_samples);
                else dense!.SamplePositions(_scene.Points,_samples);
                _sink+=_samples[i&63];
            }),
            Average=Bulk(2048,_=>_sink+=lab?.Average(Source)??dense!.Average(Source)) };
    }

    private object Publish()
    {
        if (_local!=null) { _local.Advance(2); return _local.Publish(); }
        _dense!.Advance(2);
        return _dense.Publish();
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private long Retain()
    {
        var a=Publish();
        var b=Publish();
        Publish();
        long held=GC.GetTotalMemory(true);
        GC.KeepAlive(a);
        GC.KeepAlive(b);
        return held;
    }

    private object Ownership()
    {
        _local=null; _dense=null; _held=null;
        long baseline=GC.GetTotalMemory(true);
        Create();
        Publish();
        long current=GC.GetTotalMemory(true);
        long held=Retain();
        long released=GC.GetTotalMemory(true);
        return new {baseline,current,held,released,Live=current-baseline,Extra=held-current,Recovery=released-current};
    }

    private static object Recovery()
    {
        var f=new RefinedThermalField(RefinementFixture.Background,new ThermalGeometry().Acquire(),Air,Block,_=>21);
        long baseline=GC.GetTotalMemory(true);
        long splitBytes=0,mergeBytes=0,splitTicks=0,mergeTicks=0;
        for (int i=0;i<128;i++)
        {
            long b=Bytes,t=Clock;
            f.SetRefined(Probe,true);
            splitTicks+=Clock-t;
            splitBytes+=Bytes-b;
            b=Bytes; t=Clock;
            f.SetRefined(Probe,false);
            mergeTicks+=Clock-t;
            mergeBytes+=Bytes-b;
        }
        f.Publish();
        long end=GC.GetTotalMemory(true);
        if (f.Merges!=128 || f.FineBlocks!=0 || f.Acquire().Measure().AbsoluteErrorJ>1e-5) throw new InvalidOperationException();
        return new {splitBytes,mergeBytes,splitTicks,mergeTicks,f.Merges,f.Splits,f.FineBlocks,f.SplitResidualJ,f.MergeResidualJ,
            RecoveredDelta=end-baseline,f.LeafCount,f.FaceCount};
    }

    public static void Run(string[] args)
    {
        if (args is not [_, "wall" or "source" or "physical" or "distributed", "fine" or "coarse" or "patch", _, _, _, _, _])
            throw new ArgumentException();
        var worker = new RefinementWorker(args[1],args[2],int.Parse(args[3]));
        long bytes=Bytes,t=Clock;
        worker.Create();
        var setup = new {Ticks=Clock-t,Allocated=Bytes-bytes,Initial=worker._local?.LastWork,
            InitialFinePointReads=worker._local?.LastWork.Points??131072};
        var pipeline=worker.Pipeline();
        var diagnostic=worker.Diagnostics();
        var ownership=worker.Ownership();
        var result = new { args,Trace=args[1],Mode=args[2],Pins=int.Parse(args[3]),Repeat=int.Parse(args[4]),Revision=args[5],
            Plan=args[6],Stopwatch.Frequency,RuntimeInformation.FrameworkDescription,Arch=RuntimeInformation.ProcessArchitecture.ToString(),
            Build=typeof(RefinementWorker).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration,
            GCSettings=GC.GetConfigurationVariables(),worker._scene.Empty,worker._scene.Solid,Source,AdvanceHz=10,PublishHz=5,
            setup,pipeline,diagnostic,ownership,Recovery=worker._local==null?null:Recovery() };
        File.WriteAllText(args[7],JsonSerializer.Serialize(result,new JsonSerializerOptions {IncludeFields=true}));
    }
}
