using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace SpatialLab;

internal sealed class CampaignAggregate(bool native, string mode, int maxResident)
{
    private const int Samples = 5;
    private const int Warmups = 2;
    private const int Rounds = 16;
    private const ulong Seed = 14695981039346656037UL;
    private readonly AggregateIdentity _identity = mode == "CachedSnapshot" ? AggregateIdentity.Snapshot : AggregateIdentity.Backing;
    private readonly AggregatePolicy? _policy = mode switch
    {
        "Disabled" => null,
        "CachedSnapshot" => AggregatePolicy.Cached,
        _ => Enum.Parse<AggregatePolicy>(mode)
    };
    private readonly List<Result> _results = [];

    private sealed record Result(string Case, int Axis, int Operations, string Checksum, double[] NsPerOp, double[] AllocatedBytesPerOp,
        object Work, object Memory);

    private sealed record Trace(string Name, int Roots = 4, int Bricks = 32, int Depth = 7, int Edits = 8, int Requests = 1,
        int Capacity = 1024, int Retained = 1, string Locality = "coherent", string Observation = "current", int Rays = 8,
        bool Components = false, int MomentsEvery = 1);

    public static void Run(string group, string variant, int maxResident)
    {
        var layout = variant.Split('+');
        var worker = new CampaignAggregate(layout[0] == "UniformOverlay", layout[1], maxResident);
        if (group == "Y")
            worker.Complete();
        else if (group == "Z")
            worker.Isolated();
        else
            throw new ArgumentException("Unknown aggregate group.", nameof(group));
        using var process = Process.GetCurrentProcess();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Group = group, Variant = variant, Samples, Warmups, Rounds, Runtime = RuntimeInformation.FrameworkDescription,
            Architecture = RuntimeInformation.ProcessArchitecture, ProcessPeakWorkingSetBytes = process.PeakWorkingSet64,
            ProcessPeakPagedBytes = process.PeakPagedMemorySize64, Cases = worker._results, Skips = Array.Empty<object>()
        }, new JsonSerializerOptions { IncludeFields = true }));
    }

    private void Complete()
    {
        foreach (int requests in new[] { 0, 1, 2, 4, 8, 16, 32 })
            Measure(new Trace("request-sweep", Requests: requests));
        Measure(new Trace("one-after-many", Edits: 32, Observation: "last"));
        Measure(new Trace("single-edit", Edits: 1));
        Measure(new Trace("one-terminal", Edits: 32, Locality: "terminal"));
        Measure(new Trace("scattered-edits", Roots: 32, Edits: 16, Locality: "scattered", Requests: 4));
        Measure(new Trace("unrelated-edits", Locality: "unrelated", Requests: 4));
        Measure(new Trace("resident-sparse", Roots: 128, Locality: "unrelated", Requests: 1));
        Measure(new Trace("resident-broad", Roots: 128, Locality: "scattered", Observation: "broad", Edits: 4, Requests: 32, Capacity: 4096));
        Measure(new Trace("read-only", Edits: 0, Requests: 16));
        Measure(new Trace("coverage-only", Requests: 8, MomentsEvery: 0));
        Measure(new Trace("coverage-heavy", Requests: 8, MomentsEvery: 8));
        Measure(new Trace("history", Retained: 2, Observation: "history", Requests: 4, Capacity: 4096));
        Measure(new Trace("history", Retained: 8, Observation: "history", Requests: 4, Capacity: 4096));
        Measure(new Trace("cache-pressure", Capacity: 8, Requests: 8, Observation: "broad"));
        Measure(new Trace("cache-pressure", Capacity: 128, Requests: 8, Observation: "broad"));
        Measure(new Trace("deep-path", Depth: 30, Requests: 4, Retained: 8));
        Measure(new Trace("shallow-sparse", Depth: 4, Bricks: 4, Requests: 4));
        Measure(new Trace("context-revisions", Requests: 4, Retained: 8, Locality: "unrelated", Components: true));
        if (native)
            Measure(new Trace("inherited-authority", Depth: 30, Roots: 2, Bricks: 0, Edits: 2, Requests: 4, Retained: 8, Locality: "inherited"));
    }

    private void Measure(Trace trace)
    {
        if ((_policy is null && trace.Requests != 0) || trace.Roots * trace.Bricks > maxResident)
            return;
        var elapsed = new double[Samples];
        var allocations = new double[Samples];
        var lifetime = new double[Samples];
        var setup = new double[Samples];
        var stage = new double[Samples];
        var publication = new double[Samples];
        var setupAllocated = new double[Samples];
        ulong checksum = Seed;
        AggregateWork tracked = default;
        AggregateWork priming = default;
        object? memory = null;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            var world = new World(native, trace);
            var history = new AggregateView[trace.Retained];
            var provider = AggregateProvider.Create(3);
            AggregateWork work = default;
            long stageTicks = 0, publicationTicks = 0;
            checksum = Seed;
            long setupAllocationStart = GC.GetAllocatedBytesForCurrentThread();
            long lifetimeStart = Stopwatch.GetTimestamp();
            var session = _policy is { } policy ? world.Attach(policy, _identity, trace.Capacity) : null;
            priming = session?.Prime(world.Roots) ?? default;
            long start = Stopwatch.GetTimestamp();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int round = 0; round < Rounds; round++)
            {
                if (trace.Edits != 0)
                {
                    long stageStart = Stopwatch.GetTimestamp();
                    for (int edit = 0; edit < trace.Edits; edit++)
                        world.Edit(session, round, edit);
                    long phase = Stopwatch.GetTimestamp();
                    stageTicks += phase - stageStart;
                    history[round % history.Length] = world.Publish(session, ref work);
                    publicationTicks += Stopwatch.GetTimestamp() - phase;
                }
                else
                    history[round % history.Length] = world.Current;

                var current = history[round % history.Length];
                for (int r = 0; r < trace.Rays; r++)
                    checksum = Mix(checksum, Ray(current, r));

                if (trace.Components)
                    provider = round % 3 == 0 ? provider.SetDelta((short)(round % 5)) : provider.ChangeUnrelated();
                if (trace.Observation == "last" && round != Rounds - 1)
                    continue;
                for (int request = 0; request < trace.Requests; request++)
                {
                    int which = trace.Observation == "broad" ? (round * trace.Requests + request) % trace.Roots : 0;
                    var root = world.Roots[which];
                    var read = trace.Observation == "history" ? history[System.Math.Max(0, round - request % trace.Retained) % history.Length] : current;
                    if (trace.Components)
                    {
                        var c = session!.Reader.ReadComponent(read, root, new((short)(round % 7), provider), out var delta);
                        checksum = Hash(checksum, c);
                        work.Add(delta);
                    }
                    else
                    {
                        var kind = trace.MomentsEvery > 0 && (request + 1) % trace.MomentsEvery == 0
                            ? AggregateKind.Moments : AggregateKind.Coverage;
                        var aggregate = session!.Reader.Read(read, new CellAddress(root, default, 0), kind, out var delta);
                        checksum = Hash(checksum, aggregate);
                        work.Add(delta);
                    }
                }
            }
            long end = Stopwatch.GetTimestamp();
            if (sample < 0)
                continue;
            elapsed[sample] = Ns(end - start);
            lifetime[sample] = Ns(end - lifetimeStart);
            setup[sample] = Ns(start - lifetimeStart);
            stage[sample] = Ns(stageTicks);
            publication[sample] = Ns(publicationTicks);
            setupAllocated[sample] = allocated - setupAllocationStart;
            allocations[sample] = GC.GetAllocatedBytesForCurrentThread() - allocated;
            tracked = work;
            if (sample == Samples - 1)
            {
                long live = Backing(history.AsSpan((Rounds - 1) % history.Length, 1));
                var storage = session?.Reader.Storage ?? default;
                memory = new
                {
                    CacheEntries = storage.Entries, CacheBytes = storage.Bytes, storage.PayloadBytes, storage.IndexBytes,
                    ScratchBytes = session?.ScratchBytes ?? 0, MandatoryAggregateBytes = 0,
                    BackingBytes = live, HistoricalBytes = Backing(history) - live, HeldRevisions = trace.Retained
                };
            }
        }
        int axis = trace.Name switch
        {
            "history" => trace.Retained,
            "cache-pressure" => trace.Capacity,
            _ => trace.Requests
        };
        _results.Add(new(trace.Name, axis, 1, checksum.ToString("X16"), elapsed, allocations,
            new { Trace = trace, Timed = tracked, Priming = priming, LifetimeNs = lifetime, SetupNs = setup, SetupAllocatedBytes = setupAllocated,
                StageNs = stage, PublicationNs = publication }, memory!));
    }

    private void Isolated()
    {
        if (_policy is null)
            return;
        foreach (string phase in new[] { "first", "warm", "validate", "replace", "evict", "relative", "base-recompute", "absolute", "provider",
            "parallel-same", "parallel-different" })
        {
            if (phase == "validate" && _policy == AggregatePolicy.OnDemand)
                continue;
            MeasurePhase(phase);
        }
    }

    private void MeasurePhase(string phase)
    {
        const int operations = 24;
        var trace = new Trace(phase);
        var world = new World(native, trace);
        var before = world.Current;
        var address = new CellAddress(default, default, 0);
        world.Edit(null, 1, 0);
        AggregateWork ignored = default;
        var later = world.Publish(null, ref ignored);
        var values = new double[Samples];
        var bytes = new double[Samples];
        var times = new List<double>();
        AggregateWork tracked = default;
        ulong checksum = Seed;
        bool concurrent = phase.StartsWith("parallel", StringComparison.Ordinal);
        var provider = AggregateProvider.Create(9);
        using var process = Process.GetCurrentProcess();
        AggregateStorage storage = default;
        int iterations = concurrent ? 512 : operations;
        TimeSpan cpuStart = default;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            checksum = Seed;
            long elapsed = 0, allocated = 0;
            AggregateWork work = default;
            if (concurrent && sample == 0)
                cpuStart = process.TotalProcessorTime;
            for (int repetition = 0; repetition < iterations; repetition++)
            {
                int capacity = _policy == AggregatePolicy.OnDemand ? 0 : phase == "evict" ? 1 : 1024;
                var reader = new AggregateReader(_identity, capacity);
                if (phase is "warm" or "replace" or "evict" or "validate")
                    reader.Read(before, address, AggregateKind.Moments, out _);
                if (phase == "evict")
                    reader.Read(later, address, AggregateKind.Moments, out _);
                var frame = new ComponentFrame(8, provider, phase == "absolute" ? 0 : -1, 2, Relative: phase != "base-recompute");
                if (phase is "relative" or "base-recompute" or "absolute" or "provider")
                    reader.ReadComponent(before, default, frame, out _);
                var outputs = concurrent ? new (RegionAggregate Value, AggregateWork Work)[8] : null;
                long previousAllocation = concurrent ? GC.GetTotalAllocatedBytes(false) : GC.GetAllocatedBytesForCurrentThread();
                long start = Stopwatch.GetTimestamp();
                RegionAggregate result = default;
                ComponentAggregate component = default;
                AggregateWork one = default;
                bool validated = false;
                if (concurrent)
                {
                    Parallel.For(0, outputs!.Length, i =>
                    {
                        var target = phase == "parallel-same" ? address : address with { Root = world.Roots[i % 4] };
                        outputs[i].Value = reader.Read(before, target, AggregateKind.Moments, out outputs[i].Work);
                    });
                }
                else if (phase == "validate")
                    validated = reader.IsRootCached(before, default, AggregateKind.Moments);
                else if (phase is "relative" or "base-recompute" or "absolute" or "provider")
                    component = reader.ReadComponent(before, default, phase == "provider" ? frame with { Provider = provider.SetDelta(15) }
                        : frame with { Base = 12 }, out one);
                else
                    result = reader.Read(phase == "replace" ? later : before, address, AggregateKind.Moments, out one);
                long ticks = Stopwatch.GetTimestamp() - start;
                elapsed += ticks;
                allocated += (concurrent ? GC.GetTotalAllocatedBytes(false) : GC.GetAllocatedBytesForCurrentThread()) - previousAllocation;
                if (phase == "validate" && !validated)
                    throw new InvalidOperationException("The prepared entry failed validation.");
                work.Add(one);
                checksum = Hash(Hash(checksum, result), component);
                if (concurrent)
                    foreach (var item in outputs!)
                    {
                        work.Add(item.Work);
                        checksum = Hash(checksum, item.Value);
                    }
                if (sample >= 0)
                    times.Add(Ns(ticks)); // A parallel observation is elapsed wall time for the whole eight-request group.
                storage = reader.Storage;
            }
            if (sample < 0)
                continue;
            values[sample] = Ns(elapsed) / iterations;
            bytes[sample] = (double)allocated / iterations;
            tracked = work;
        }
        double cpuNs = concurrent ? (process.TotalProcessorTime - cpuStart).TotalMilliseconds * 1_000_000 / (Samples * iterations) : 0;
        times.Sort();
        _results.Add(new(phase, 0, concurrent ? 8 : 1, checksum.ToString("X16"), values, bytes,
            new { Timed = tracked, P50 = Percentile(times, .5), P95 = Percentile(times, .95), P99 = Percentile(times, .99),
                CpuNsPerGroupIncludingSetup = cpuNs, TimedGroups = iterations },
            new { CacheEntries = storage.Entries, CacheBytes = storage.Bytes, storage.PayloadBytes, storage.IndexBytes, MandatoryAggregateBytes = 0 }));
    }

    private static double Percentile(List<double> values, double percentile) => values[(int)Math.Ceiling(values.Count * percentile) - 1];
    private static double Ns(long ticks) => ticks * (1_000_000_000.0 / Stopwatch.Frequency);
    private static ulong Mix(ulong hash, ulong value) => (hash ^ value) * 1099511628211UL;
    private static ulong Mix(ulong hash, UInt128 value) => Mix(Mix(hash, (ulong)value), (ulong)(value >> 64));
    private static ulong Hash(ulong hash, RegionAggregate a) => Mix(Mix(Mix(Mix(Mix(Mix(hash, a.Occupied), a.Unavailable), a.MixedTiles), a.X), a.Y), a.Z);
    private static ulong Hash(ulong hash, ComponentAggregate a) => Mix(Mix(Mix(hash, a.Count), a.Unavailable), unchecked((UInt128)a.Sum));

    private static ulong Ray(AggregateView view, int index)
    {
        var ray = new VoxelRay(new(-2, .5 + (index % 4) * 4, .5 + index % 2), new(1, 0, 0), 72);
        var result = view.Native?.Query(ray, RayQuery.Closest) ?? TreeRayTraversal.Query(view.Explicit!, ray, RayQuery.Closest);
        return Mix((ulong)result.Proof | ((ulong)result.Stop << 8), unchecked((ulong)(result.Candidate?.Cell.X ?? 0)));
    }

    private static long Backing(ReadOnlySpan<AggregateView> snapshots)
    {
        if (snapshots[0].Native is not null)
        {
            var accounting = new UniformAccounting();
            foreach (var view in snapshots)
                view.Native!.Account(accounting);
            return accounting.DirectoryBytes + accounting.BackingBytes;
        }
        var explicitAccounting = new SnapshotAccounting();
        foreach (var view in snapshots)
            view.Explicit!.Account(explicitAccounting);
        return explicitAccounting.ReservedBytes + explicitAccounting.GroupHeaderEstimateBytes;
    }

    private sealed class World
    {
        private const ulong Pattern = 0xA55A_FF00_5533_6969;
        private readonly UniformBrickGrid? _uniform;
        private readonly HierarchicalBrickGrid? _tree;
        private readonly int _stride;
        private readonly Trace _trace;
        public GridPoint[] Roots { get; }
        public AggregateView Current => _uniform is { } uniform ? new(uniform.Published) : new(_tree!.Published);

        public World(bool native, Trace trace)
        {
            _trace = trace;
            var lattice = new DomainLattice(trace.Depth, trace.Depth, trace.Depth, trace.Depth);
            if (native)
                _uniform = new(lattice, UniformLayout.Overlay);
            else
                _tree = new(lattice, TreeLayout.Octree, incremental: true);
            _stride = 1 << (trace.Depth - 2);
            Roots = Enumerable.Range(0, trace.Roots).Select(i => new GridPoint(i, 0, 0)).ToArray();
            for (int root = 0; root < trace.Roots; root++)
            {
                if (trace.Locality == "inherited")
                    _uniform!.SetRegion(new CellAddress(Roots[root], default, 0), CoverageKind.Full);
                for (int i = 0; i < trace.Bricks; i++)
                {
                    var brick = At(root, i);
                    if (i % 11 == 3)
                    {
                        if (_uniform is { } uniform)
                            uniform.SetRegion(lattice.ResolveFinest(BrickCoordinates.MinCell(brick), trace.Depth - 2), CoverageKind.Unavailable);
                        else
                            _tree!.SetNonresident(brick);
                    }
                    else
                        Write(null, brick, new(BitOperations.RotateLeft(Pattern, i + root)));
                }
            }
            if (_uniform is { } nativeWriter)
                nativeWriter.Publish();
            else
                _tree!.Publish();
        }

        private GridPoint At(int root, int i) => new(
            (long)root * _stride + i % 4, i / 4 % 4, i / 16);

        public AggregateMaintenance Attach(AggregatePolicy policy, AggregateIdentity identity, int capacity) => _uniform is { } uniform
            ? new(uniform, policy, identity, capacity) : new(_tree!, policy, identity, capacity);

        public void Edit(AggregateMaintenance? session, int round, int edit)
        {
            if (_trace.Locality == "inherited")
            {
                var address = new CellAddress(default, new GridPoint(edit, 0, 0), 1);
                var kind = ((round + edit) % 3) switch
                {
                    0 => CoverageKind.Full,
                    1 => CoverageKind.Empty,
                    _ => CoverageKind.Unavailable
                };
                if (session is null)
                    _uniform!.SetRegion(address, kind);
                else
                    session.SetRegion(address, kind);
                return;
            }
            int root = _trace.Locality switch
            {
                "scattered" => (edit * 7 + round * 13) % _trace.Roots,
                "unrelated" => 1 + round % (_trace.Roots - 1),
                _ => 0
            };
            int tile = _trace.Locality switch
            {
                "terminal" => 0,
                "scattered" => (round * 11 + edit * 13) % _trace.Bricks,
                _ => edit % Math.Min(_trace.Bricks, 8)
            };
            Write(session, At(root, tile), new(BitOperations.RotateLeft(Pattern ^ (uint)round, edit + round)));
        }

        private void Write(AggregateMaintenance? session, GridPoint brick, SpatialBlock64 block)
        {
            if (session is not null)
                session.SetBrick(brick, block);
            else if (_uniform is { } uniform)
                uniform.SetBrick(brick, block);
            else
                _tree!.SetBrick(brick, block);
        }

        public AggregateView Publish(AggregateMaintenance? session, ref AggregateWork work)
        {
            if (session is null)
                return _uniform is { } uniform ? new(uniform.Publish()) : new(_tree!.Publish());
            var published = session.Publish(out var stage, out var maintenance);
            work.Add(stage);
            work.Add(maintenance);
            return published;
        }
    }
}
