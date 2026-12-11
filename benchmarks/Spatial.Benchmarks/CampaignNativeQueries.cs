using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class CampaignUniformBatch
{
    private void RayScreen()
    {
        const int depth = 10;
        var lattice = Lattice(depth);
        ulong stripe = 0;
        for (int x = 0; x < 4; x++)
            stripe |= 1UL << SpatialBlock64.Index(x, 1, 0);
        var initial = new List<Edit>();
        var oracle = new LabReference();
        for (int i = 0; i < 256; i++)
        {
            int x = i * 4;
            ulong word = stripe | (i == 255 ? 1UL << SpatialBlock64.Index(3, 0, 0) : 0);
            initial.Add(At(lattice, new(x, 0, 0), depth - 2, CoverageKind.Full) with { Brick = word });
            oracle.Apply(Enumerable.Range(0, 4).Select(j => new LabEdit(LabEditKind.Occupy, new(x + j, 1, 0))).ToArray());
        }
        var gap = new GridPoint(-1, 0, 0);
        initial.Add(At(lattice, gap, depth - 2, CoverageKind.Unavailable));
        oracle.Apply([new(LabEditKind.NonresidentBrick, new(-1, 0, 0)), new(LabEditKind.Occupy, new(1023, 0, 0))]);
        var fixture = new Fixture("ray-fixtures", 0, lattice, initial.ToArray(), [], [], []);
        var writer = new Writer(fixture, _writer);
        writer.Apply(fixture.Initial);
        var view = writer.Publish();
        foreach (var (name, ray) in new[]
        {
            ("early", new VoxelRay(new(-.5, 1.5, .5), new(1, 0, 0), 3)),
            ("late", new VoxelRay(new(0, .5, .5), new(1, 0, 0), 1024)),
            ("long-terminal-miss", new VoxelRay(new(0, .5, .5), new(1, 0, 0), 1023)),
            ("diagonal", new VoxelRay(new(-1, 0, .5), new(1, .125, 0), 1030)),
            ("tied", new VoxelRay(new(-1, -1, -1), new(1, 1, 1), 10)),
            ("unavailable-before-hit", new VoxelRay(new(-4, .5, .5), new(1, 0, 0), 1030)),
            ("reverse", new VoxelRay(new(1024, 1.5, .5), new(-1, 0, 0), 12))
        })
        foreach (var query in Enum.GetValues<RayQuery>())
        {
            var expected = oracle.Query(ray, query);
            if (view.Query(ray, query) != expected)
                throw new InvalidOperationException($"Native ray fixture drifted from the independent oracle: {name}/{query}.");
            ReadRay($"{name}-{query}", view, ray, query);
            ReadRay($"{name}-{query}-capped", view, ray, query, cap: depth - 1);
            ReadRay($"{name}-{query}-budget", view, ray, query, budget: 4);
        }

        if (IsExplicit(_writer))
            return;
        var deep = Lattice(30);
        var solid = new Fixture("solid", 0, deep, [At(deep, default, 0, CoverageKind.Full)], [], [], []);
        var deepWriter = new Writer(solid, _writer);
        deepWriter.Apply(solid.Initial);
        var whole = deepWriter.Publish();
        var surface = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 16);
        var hit = new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(default, new RayInterval(1, 2)));
        if (whole.Query(surface) != hit || whole.Occupied != System.Numerics.BigInteger.One << 90)
            throw new InvalidOperationException("Depth-30 uniform authority mismatch.");
        ReadRay("analytical-closest", whole, surface, RayQuery.Closest);
        ReadRay("analytical-any", whole, surface, RayQuery.Any);
        ReadRay("analytical-any-capped", whole, surface, RayQuery.Any, cap: 0);
    }

    private void ReadRay(string name, View view, VoxelRay ray, RayQuery query, int? cap = null, int budget = int.MaxValue)
    {
        var control = new TreeRayTrace(0, 0);
        var tested = new TreeRayTrace(0, 0);
        var baseline = view.Query(ray, query, cap: cap, budget: budget, trace: control);
        var candidate = view.Query(ray, query, Options, cap, budget, tested);
        if (baseline != candidate || control.RootTests != tested.RootTests || control.ChildTests != tested.ChildTests)
            throw new InvalidOperationException($"Traversal option changed proof or logical work at {name}.");
        int probes = candidate.Proof == RayProof.Unresolved || name.Contains("early", StringComparison.Ordinal) ? 2048 : 512;
        var times = new double[Samples];
        var bytes = new double[Samples];
        ulong checksum = 0;
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            long allocated = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            ulong hash = Seed;
            for (int i = 0; i < probes; i++)
                hash = Mix(hash, RayHash(view.Query(ray, query, Options, cap, budget)));
            var ticks = Stopwatch.GetTimestamp() - start;
            if (sample == -Warmups)
                checksum = hash;
            if (hash != checksum)
                throw new InvalidOperationException($"Unstable proof at {name}.");
            if (sample < 0)
                continue;
            times[sample] = Ns(ticks) / probes;
            bytes[sample] = (double)(GC.GetAllocatedBytesForCurrentThread() - allocated) / probes;
        }
        _results.Add(new
        {
            Case = name, Axis = 1, Operations = probes, Checksum = checksum.ToString("X16"),
            NsPerOp = times, AllocatedBytesPerOp = bytes, Work = new { RayWork = DescribeRay(view, ray, Options, query, cap, budget) }
        });
    }

    private static object DescribeRay(View view, VoxelRay ray, RayOptions options, RayQuery query = RayQuery.Closest,
        int? cap = null, int budget = int.MaxValue)
    {
        var counters = new BlockStudy();
        var trace = new TreeRayTrace(0, 0, terminalStudy: counters);
        var result = view.Query(ray, query, options, cap, budget, trace);
        return new
        {
            result.Proof, result.Stop, result.Candidate, result.EarlierGap,
            trace.RootTests, trace.RootProbes, trace.ChildTests, trace.NodeVisits, trace.ClipTests, trace.TerminalLoads, trace.LocalSteps,
            trace.NativeChildResolutions, trace.NativeMixedReferences, trace.NativePackedTerminals,
            counters.OccupancyTests, counters.AxisCalls, counters.OctantsTested, counters.OctantRejects
        };
    }

    private void ConcurrentScreen()
    {
        var fixture = Fragmented(4);
        var writer = new Writer(fixture, _writer);
        writer.Apply(fixture.Initial);
        var old = writer.Publish();
        writer.Apply(fixture.Change);
        var changed = writer.Publish();
        var canceledEdits = fixture.Restore.Concat(fixture.Change).ToArray();
        writer.Apply(canceledEdits);
        var canceled = writer.Publish();
        var settings = _composition!;
        foreach (var (phase, before, after, prime) in new[]
        {
            ("cold", old, old, false),
            ("warm", old, old, true),
            ("changed", old, changed, true),
            ("canceled", changed, canceled, true)
        })
        foreach (bool same in new[] { true, false })
        {
            const int groups = 512, width = 8;
            var elapsed = new double[Samples];
            var allocation = new double[Samples];
            var groupTails = new long[Samples * groups];
            var requestTails = new long[Samples * groups * width];
            var targets = Enumerable.Range(0, width).Select(i => new CellAddress(new GridPoint(same ? 0 : i % 4, 0, 0), default, 0)).ToArray();
            var outputs = new (RegionAggregate Value, AggregateWork Work, long Ticks)[width];
            var baseline = new AggregateReader(AggregateIdentity.Backing, 0);
            var beforeView = new AggregateView(before.Native!);
            var afterView = new AggregateView(after.Native!);
            var expected = targets.Select(t => baseline.Read(afterView, t, AggregateKind.Moments, out _)).ToArray();
            AggregateStorage storage = default;
            AggregateWork work = default;
            ulong checksum = Seed;
            using var process = Process.GetCurrentProcess();
            TimeSpan cpuStart = default;
            for (int sample = -Warmups; sample < Samples; sample++)
            {
                work = default;
                checksum = Seed;
                if (sample == 0)
                    cpuStart = process.TotalProcessorTime;
                long wall = 0, bytes = 0;
                for (int iteration = 0; iteration < groups; iteration++)
                {
                    var reader = new AggregateReader(settings.Identity, settings.Policy == "OnDemand" ? 0 : settings.Capacity);
                    if (prime)
                        for (int root = 0; root < (same ? 1 : 4); root++)
                            reader.Read(beforeView, targets[root], AggregateKind.Moments, out _);
                    long allocated = GC.GetTotalAllocatedBytes(false), start = Stopwatch.GetTimestamp();
                    Parallel.For(0, width, i =>
                    {
                        long requestStart = Stopwatch.GetTimestamp();
                        var result = reader.Read(afterView, targets[i], AggregateKind.Moments, out var request);
                        outputs[i] = (result, request, Stopwatch.GetTimestamp() - requestStart);
                    });
                    long ticks = Stopwatch.GetTimestamp() - start;
                    bytes += GC.GetTotalAllocatedBytes(false) - allocated;
                    wall += ticks;
                    if (sample >= 0)
                        groupTails[sample * groups + iteration] = ticks;
                    for (int i = 0; i < width; i++)
                    {
                        var output = outputs[i];
                        if (output.Value != expected[i])
                            throw new InvalidOperationException($"Concurrent {phase} aggregate result mismatch.");
                        if (sample >= 0)
                            requestTails[(sample * groups + iteration) * width + i] = output.Ticks;
                        work.Add(output.Work);
                        checksum = MixWide(MixWide(checksum, output.Value.Occupied), output.Value.X);
                    }
                    storage = reader.Storage;
                }
                if (sample < 0)
                    continue;
                elapsed[sample] = Ns(wall) / groups;
                allocation[sample] = bytes / (double)groups;
            }
            double cpu = (process.TotalProcessorTime - cpuStart).TotalMilliseconds * 1e6 / (groups * Samples);
            Array.Sort(groupTails);
            Array.Sort(requestTails);
            _results.Add(new
            {
                Case = $"parallel-{phase}-{(same ? "same" : "different")}", Axis = width, Operations = groups,
                Checksum = checksum.ToString("X16"), NsPerOp = elapsed, AllocatedBytesPerOp = allocation,
                Work = new
                {
                    Requests = width, ObservationWork = work, CpuNsPerGroup = cpu, ReferencePreserved = before == after,
                    GroupP95Ns = Ns(groupTails[(int)Math.Ceiling(groupTails.Length * .95) - 1]),
                    RequestP95Ns = Ns(requestTails[(int)Math.Ceiling(requestTails.Length * .95) - 1])
                },
                Memory = new { CacheBytes = storage.Bytes, storage.Entries, storage.IndexBytes, storage.PayloadBytes }
            });
        }
    }
}
