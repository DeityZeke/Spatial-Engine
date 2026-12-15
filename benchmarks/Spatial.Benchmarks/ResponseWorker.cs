using System.Diagnostics;
using System.Numerics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Wind;

internal sealed class ResponseWorker
{
    private static readonly DomainBounds Bounds = new(new(-20,1.25,-14), new(20,6,14));
    private readonly SandboxWorld _world = new(new SandboxSize(64,32,64));
    private readonly ActiveLocalFlow _active;
    private readonly WindField _wind;
    private WindDirectional _directional = null!;
    private readonly DomainPoint[] _seed, _positions, _scratch;
    private readonly Vector3[] _velocity;
    private readonly FlowSample[] _results;
    private readonly string _mode, _trace;
    private readonly DisturbanceEdit[] _edits;
    private Vector3 _checksum;
    private double _integrated;
    private int _queries, _unknown;
    private int _peakSources;
    private readonly Phase _advance = new(), _publish = new(), _mutate = new(), _rebind = new(), _sample = new(),
        _integrate = new(), _history = new(), _post = new(), _other = new(), _changed = new(), _unchanged = new();
    private readonly List<double> _acquire = new(16);
    private readonly List<long> _acquireBytes = new(16);
    private readonly List<object> _events = new();
    private readonly double[] _warm = new double[8], _measured = new double[7];
    private ResponseQueries? _diagnostic;
    private Read _sink;
    private readonly record struct Read(ActiveFlowObservation Flow, ResponsiveFlow Response, WindDirectional Wind, double Time);

    private sealed class Phase
    {
        private readonly double[] _us = new double[512];
        private int _count;
        private long _bytes;
        public void Add(Stamp stamp, Phase? subset = null)
        {
            double elapsed = stamp.Elapsed;
            long bytes = stamp.Bytes;
            _us[_count++] = elapsed;
            _bytes += bytes;
            if (subset != null)
            {
                subset._us[subset._count++] = elapsed;
                subset._bytes += bytes;
            }
        }
        public object Summary() => new { Microseconds = _us[.._count], Allocated = _bytes };
    }

    private readonly record struct Stamp(long Start, long Allocated)
    {
        public static Stamp Now => new(Stopwatch.GetTimestamp(), GC.GetAllocatedBytesForCurrentThread());
        public double Elapsed => Stopwatch.GetElapsedTime(Start).TotalMicroseconds;
        public long Bytes => GC.GetAllocatedBytesForCurrentThread() - Allocated;
    }

    private ResponseWorker(string mode, string trace)
    {
        _mode = mode;
        _trace = trace;
        int n = trace == "large" ? 1920 : 192;
        _positions = new DomainPoint[n];
        _seed = new DomainPoint[n];
        _scratch = new DomainPoint[n];
        _velocity = new Vector3[n];
        _results = new FlowSample[n];
        WindAdvection.Initialize(_seed, Bounds, 291);
        _seed[0] = new(-12.5, 2.5, -1.5);
        _seed[1] = new(-12.5, 2.5, -.5);
        var lattice = _world.Lattice;
        _active = new(new LocalFlowField(new(FlowSource.Uniform(lattice, new(2,0,.4f)),0,4,4), LocalFlowLayout.Compressed));
        _wind = new(lattice, WindSource.Constant(new(5,0,0)), 4);
        Bind();
        var source = new FlowDisturbance(lattice.Resolve(_seed[0],2), new(0,.3f,1), 5, -.65);
        _edits = [DisturbanceEdit.Set(1, source),
            DisturbanceEdit.Set(1, source with { Cell = lattice.Resolve(new DomainPoint(-5.5,2.5,3.5),2) }), DisturbanceEdit.Remove(1)];
        if (trace == "stress")
        {
            var sources = new DisturbanceEdit[1024];
            int id = 0;
            for (int oz = -2; oz < 2; oz++)
            for (int ox = -2; ox < 2; ox++)
            for (int i = 0; i < 64; i++)
            {
                var point = new DomainPoint(ox*16 + (i&7) + .5, 2.5, oz*16 + (i>>3) + .5);
                sources[id] = DisturbanceEdit.Set(100+id, new(lattice.Resolve(point,4), new(.1f,0,1), 2+(i&3), .25));
                id++;
            }
            _active.Advance(0, sources);
            _active.Publish();
        }
        Positions(0);
    }

    private void Positions(int tick)
    {
        if (_trace == "stationary") { _seed.CopyTo(_positions,0); return; }
        for (int i = 0; i < _seed.Length; i++)
        {
            var p = _seed[i];
            _positions[i] = new(-14 + p.X*.2 + tick/60d, p.Y, -1 + p.Z*.35);
        }
    }

    private void Bind()
    {
        if (_mode != "B") return;
        var view = _diagnostic?.Record(_world.View) ?? _world.View;
        _directional = new(new WindShelter(_wind, view, new(8,4,4,RayQuery.Closest),new(.25f)),new(7,2,4,4),new(.8f));
    }

    private Read Acquire(int tick)
    {
        if (_mode == "B") return new(null!, default, _directional, tick/60d);
        var flow = _active.Acquire();
        if (_mode == "A") return new(flow, default, null!, 0);
        var geometry = _world.Acquire().Core;
        return new(flow, new(_diagnostic?.Record(geometry) ?? geometry, flow), null!, 0);
    }

    private void Sample(Read read)
    {
        if (_mode == "A") read.Flow.SamplePositions(_positions, _velocity);
        else if (_mode == "C")
        {
            _queries += read.Response.SamplePositions(_positions, _results);
            for (int i = 0; i < _positions.Length; i++)
            {
                if (!_results[i].Resolved) _unknown++;
                _velocity[i] = _results[i].Velocity;
            }
        }
        else
        {
            for (int i = 0; i < _positions.Length; i++)
                _velocity[i] = read.Wind.SampleVelocity(_positions[i],read.Time);
        }
    }

    private void Cycle(bool measure)
    {
        var held = _recordEvents ? default : Acquire(0);
        for (int tick = 1; tick <= 120; tick++)
        {
            bool edit = tick % 20 == 0 && tick < 120;
            if (edit)
            {
                var t = Stamp.Now;
                var result = tick switch
                {
                    20 => _world.Door(false),
                    40 => _world.Edit([new(new(-14,2,-2),true)]),
                    60 => _world.Door(true),
                    _ => _world.Edit([new(SandboxWorld.LocalEdit,tick == 80)])
                };
                if (measure) _mutate.Add(t);
                if (result.Changed != (tick == 20 ? 6 : tick == 60 ? 5 : 1)) throw new InvalidOperationException("Edit");
                _world.ClearDirty();
                if (_mode == "B")
                {
                    t = Stamp.Now;
                    Bind();
                    if (measure) _rebind.Add(t);
                }
            }
            if (tick % 3 == 0)
            {
                int cmd = _trace == "stress" ? -1 : tick switch { 3 => 0, 51 => 1, 96 => 2, _ => -1 };
                var t = Stamp.Now;
                _active.Advance(.05, cmd < 0 ? default : _edits.AsSpan(cmd,1));
                if (measure) _advance.Add(t);
                _peakSources = Math.Max(_peakSources, _active.ActiveCount);
            }
            if (tick % 5 == 0)
            {
                var t = Stamp.Now;
                var publication = _active.Publish();
                if (measure)
                {
                    _publish.Add(t, publication.Changed ? _changed : _unchanged);
                }
                if (_recordEvents)
                {
                    var flow = _active.Acquire();
                    if (tick == 30) _duringActivity = new { Flow = ActiveFlowObservation.MeasureStorage([flow]),
                        Occupancy = ((TreeSnapshot)_world.View.Backing).Memory };
                    _events.Add(new { tick, Geometry = _world.View.Revision, Flow = flow.Revision, flow.SimulationSeconds,
                        _active.ActiveCount, publication });
                }
            }
            if (tick % 2 != 0) continue;
            Positions(tick);
            _diagnostic?.Cells(_positions);
            var start = Stamp.Now;
            Sample(Acquire(tick));
            if (measure)
            {
                _sample.Add(start, edit ? _post : _other);
            }
            _checksum += _velocity[tick % _positions.Length];
            start = Stamp.Now;
            _positions.CopyTo(_scratch,0);
            for (int i = 0; i < _positions.Length; i++)
                WindAdvection.AdvanceUniform(_scratch.AsSpan(i,1), _velocity[i], Bounds, 1d/30);
            if (measure) _integrate.Add(start);
            _integrated += _scratch[tick].X;
        }
        if (_recordEvents) return;
        var saved = _queries;
        var historical = Stamp.Now;
        Sample(held);
        if (measure) _history.Add(historical);
        _queries = saved;
        _checksum += _velocity[0];
    }
    private bool _recordEvents;
    private object? _duringActivity;

    private object Measure()
    {
        var process = Process.GetCurrentProcess();
        var first = Stamp.Now;
        Sample(Acquire(0));
        double coldUs = first.Elapsed;
        long coldBytes = first.Bytes;
        for (int k = 0; k < _warm.Length; k++)
        {
            var t = Stamp.Now;
            Cycle(false);
            _warm[k] = t.Elapsed;
            AcquireMany();
        }
        _acquire.Clear();
        _acquireBytes.Clear();
        _queries = _unknown = 0;
        long cpu = process.TotalProcessorTime.Ticks;
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        var pause = GC.GetTotalPauseDuration();
        var begin = Stamp.Now;
        for (int k = 0; k < _measured.Length; k++)
        {
            var t = Stamp.Now;
            Cycle(true);
            _measured[k] = t.Elapsed;
        }
        double elapsedUs = begin.Elapsed;
        long allocated = begin.Bytes;
        double cpuMs = TimeSpan.FromTicks(process.TotalProcessorTime.Ticks - cpu).TotalMilliseconds;
        var runtime = new { elapsedUs, allocated, cpuMs, PauseMs = (GC.GetTotalPauseDuration()-pause).TotalMilliseconds,
            Gen0 = GC.CollectionCount(0)-g0, Gen1 = GC.CollectionCount(1)-g1, Gen2 = GC.CollectionCount(2)-g2 };
        int queries = _queries, unresolved = _unknown;
        if (unresolved != 0 || queries != (_mode == "C" ? 420 * _positions.Length : 0))
            throw new InvalidOperationException("Response accounting");
        for (int i = 0; i < 7; i++) AcquireMany();
        var checksum = new { _checksum.X, _checksum.Y, _checksum.Z, _integrated };
        var backing = ActiveFlowObservation.MeasureStorage([_active.Acquire()]);
        if (_mode != "A") _diagnostic = new();
        _recordEvents = true;
        Bind();
        Cycle(false);
        var diagnostics = _diagnostic?.Report();
        return new { coldUs, coldBytes, runtime, checksum, queries, unresolved, backing, _peakSources,
            WarmUs = _warm, MeasuredUs = _measured, Samples = _positions.Length,
            Acquire4096Us = _acquire, Acquire4096Bytes = _acquireBytes,
            Advance = _advance.Summary(), Publish = _publish.Summary(), Changed = _changed.Summary(),
            Unchanged = _unchanged.Summary(), Mutation = _mutate.Summary(), Rebind = _rebind.Summary(),
            Sample = _sample.Summary(), Integration = _integrate.Summary(), Historical = _history.Summary(),
            PostEdit = _post.Summary(), Other = _other.Summary(), DiagnosticCycle = _events, DuringActivity = _duringActivity, diagnostics };

        void AcquireMany()
        {
            var t = Stamp.Now;
            for (int i = 0; i < 4096; i++) _sink = Acquire(i);
            _acquire.Add(t.Elapsed);
            _acquireBytes.Add(t.Bytes);
            if (_mode == "C" && !_sink.Response.Geometry.SharesPublicationWith(_world.View)) throw new InvalidOperationException();
        }
    }

    public static void Run(string[] args)
    {
        if (args is not [_, "A" or "B" or "C", "stationary" or "moving" or "large" or "stress", "1" or "2" or "3", _, _] ||
            args[2] == "stress" && args[1] == "B") throw new ArgumentException("mode trace repeat revision output");
        var start = Stamp.Now;
        var worker = new ResponseWorker(args[1], args[2]);
        var setup = new { Us = start.Elapsed, Bytes = start.Bytes };
        var result = worker.Measure();
        File.WriteAllText(args[5], JsonSerializer.Serialize(new { args, Revision = args[4], Mode = args[1], Trace = args[2],
            Repeat = args[3], RuntimeInformation.FrameworkDescription, RuntimeInformation.OSDescription,
            Architecture = RuntimeInformation.ProcessArchitecture.ToString(), System.Runtime.GCSettings.IsServerGC,
            Latency = GCSettings.LatencyMode.ToString(), Settings = GCSettings.IsServerGC ? "server" : "workstation",
            Overrides = new[]{"DOTNET_TieredPGO","DOTNET_TieredCompilation","DOTNET_gcConcurrent","DOTNET_gcServer"}
                .ToDictionary(k => k, Environment.GetEnvironmentVariable), Stopwatch.Frequency,
            Build = typeof(ResponseWorker).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
                .Cast<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration,
            Seed = 291, AdvanceHz = 20, PublishHz = 12, ConsumeHz = 30, Profile = worker._world.View.Profile.ToString(),
            setup, result }));
    }
}
