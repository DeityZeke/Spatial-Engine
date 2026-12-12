using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab.Wind;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static WindRegionSampler CreateRegional(string strategy, int depth)
    {
        int slots = strategy == "sparse" ? 0 : checked((int)(1L << (depth * 2)));
        return strategy switch
        {
            "dense" => new(WindPreparationMode.Dense, slots),
            "packed" => new(WindPreparationMode.Dense, slots, true),
            "lazy" => new(WindPreparationMode.LazyDense, slots),
            "sparse" => new(WindPreparationMode.Sparse, 4096, true),
            _ => throw new ArgumentException("Unknown regional strategy.", nameof(strategy))
        };
    }

    private static void MeasureRegional(List<AppMeasurement> rows, string strategy, int depth)
    {
        var field = BuildWind("bilinear", 256).Field.WithEvaluationDepth(depth);
        var region = WindRegion.WholeRoot(-1, -1, depth);
        long before = GC.GetAllocatedBytesForCurrentThread();
        var prepare = CreateRegional(strategy, depth);
        long capacityAllocation = GC.GetAllocatedBytesForCurrentThread() - before;
        Check(prepare.TryPrepare(field, region, 0), "bounded regional setup");
        var points = new DomainPoint[4096];
        WindAdvection.Initialize(points, WindBox, 9);
        var keys = new long[points.Length];
        var addresses = points.Select(p => field.Lattice.Resolve(p, depth)).ToArray();
        var expected = new ulong[points.Length];
        WindPreparationWork work = default;
        for (int i = 0; i < points.Length; i++)
        {
            Check(prepare.TryGetLocalIndex(points[i], out keys[i]), "regional local index");
            var value = prepare.SampleTracked(points[i], ref work);
            Check(value == field.SampleAtCenter(addresses[i], 0), "regional value parity");
            expected[i] = WindHash(value);
        }
        var counts = new { Unique = keys.Distinct().Count(), work.Hits, work.Misses, work.Probes, work.Collisions,
            work.Fallbacks, work.SourceEvaluations, prepare.PreparedCount };
        var memory = new { StructuralBytes = prepare.BackingBytes, prepare.VelocityBytes, prepare.ValidityBytes, prepare.KeyBytes,
            CapacityAllocation = capacityAllocation, SourceBytes = field.Source.TextureBacking!.PayloadBytes,
            AddressBytes = Unsafe.SizeOf<CellAddress>(), KeyBytesPerRequest = sizeof(long) };
        MeasureApp(rows, "Q02", "positional-lookup", points.Length, 8192,
            i => WindHash(prepare.Sample(points[i & 4095])), i => expected[i & 4095], counts, memory);
        MeasureApp(rows, "Q02", "contextual-key-lookup", points.Length, 8192,
            i => WindHash(prepare.SampleLocal(keys[i & 4095])), i => expected[i & 4095], counts, memory);
        MeasureApp(rows, "Q02", "address-to-key", points.Length, 8192,
            i => prepare.TryGetLocalIndex(addresses[i & 4095], out long key) ? (ulong)key : ulong.MaxValue,
            i => (ulong)keys[i & 4095], memory: memory);
        MeasureApp(rows, "Q02", "position-to-key", points.Length, 8192,
            i => prepare.TryGetLocalIndex(points[i & 4095], out long key) ? (ulong)key : ulong.MaxValue,
            i => (ulong)keys[i & 4095], memory: memory);
        MeasureApp(rows, "Q02", "direct-discrete", points.Length, 8192,
            i => WindHash(field.Evaluate(points[i & 4095], 0)), i => expected[i & 4095], memory: memory);
        MeasureApp(rows, "Q02", "refresh-and-first-read", prepare.Capacity, depth >= 8 ? 4 : 32, i =>
        {
            double t = 1 + (i & 1);
            prepare.TryPrepare(field, region, t);
            return WindHash(prepare.Sample(points[0]));
        }, i => WindHash(field.Evaluate(points[0], 1 + (i & 1))), memory: memory);

        if (strategy is "lazy" or "sparse")
        {
            const int count = 256;
            var miss = new double[count];
            long ticks = 0;
            ulong proof = 0, actual = 0;
            for (int i = -128; i < count; i++)
            {
                double t = i + 500;
                prepare.TryPrepare(field, region, t);
                long start = Stopwatch.GetTimestamp();
                var velocity = prepare.Sample(points[0]);
                long elapsed = Stopwatch.GetTimestamp() - start;
                if (i < 0) continue;
                ticks += elapsed;
                miss[i] = ToNs(elapsed);
                actual = Mix(actual, WindHash(velocity));
                proof = Mix(proof, WindHash(field.Evaluate(points[0], t)));
            }
            Check(actual == proof, "first regional miss parity");
            Array.Sort(miss);
            rows.Add(new("Q02", "first-miss-only", 1, count, Hex(proof), [ToNs(ticks) / count], [0],
                miss[243], miss[253], count * (1e9 / ToNs(ticks)), [0], new { PreparationExcluded = true }, memory));
        }
    }

    private static void MeasurePreparedParticles(List<AppMeasurement> rows, string profile, int count, string distribution)
    {
        int split = profile.LastIndexOf('-');
        string strategy = profile[..split];
        int depth = int.Parse(profile.AsSpan(split + 1));
        var field = BuildWind("bilinear", 256).Field.WithEvaluationDepth(depth);
        var region = WindRegion.WholeRoot(-1, -1, depth);
        var bounds = distribution == "boundary" ? new DomainBounds(new(-256, 0, -256), new(256, 16, 256)) : WindBox;
        var initial = new DomainPoint[count];
        WindAdvection.Initialize(initial, bounds, 71);
        Adjust();
        double stepSize = distribution switch { "stationary" => 0, "boundary" => .75, "churn" => .25, _ => .0625 };
        int steps = distribution == "runtime" ? 24 : count >= 100000 ? 6 : 12;
        bool prepared = strategy is "dense" or "packed" or "lazy" or "sparse";
        var oracle = initial.ToArray();
        for (int i = 0; i < steps; i++)
        {
            ReplaceMembers(oracle, i);
            WindAdvection.AdvanceR20(oracle, field, bounds, i * stepSize, stepSize);
        }
        ulong expected = oracle.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p)));
        var positions = initial.ToArray();
        long initialAllocated = GC.GetAllocatedBytesForCurrentThread();
        var sample = prepared ? CreateRegional(strategy, depth) : null;
        long bufferAllocation = GC.GetAllocatedBytesForCurrentThread() - initialAllocated;
        var quantizer = field.Lattice.PrepareQuantization(depth);
        var keys = new HashSet<GridPoint>();
        WindPreparationWork work = default;
        int refreshes = 0;
        long directCells = 0, eagerCells = 0, coherentRuns = 0;
        for (int i = 0; i < steps; i++)
        {
            ReplaceMembers(positions, i);
            double time = i * stepSize;
            if (sample is not null && !sample.Matches(field, region, time))
            {
                sample.TryPrepare(field, region, time);
                eagerCells += sample.PreparedCount;
                refreshes++;
            }
            keys.Clear();
            GridPoint prior = new(long.MinValue, 0, 0);
            foreach (var position in positions)
            {
                var cell = quantizer.GetHorizontalIndices(position);
                keys.Add(cell);
                if (prior != cell) coherentRuns++;
                prior = cell;
                if (sample is not null)
                    Check(sample.SampleTracked(position, ref work) == field.Evaluate(position, time), "tracked regional particle oracle");
            }
            directCells += keys.Count;
            Step(positions, sample, time);
        }
        Check(positions.AsSpan().SequenceEqual(oracle), "complete prepared particle parity");
        var diagnostics = new { Samples = (long)count * steps, UniqueSum = directCells, Reuse = 1 - directCells / (double)(count * steps),
            work.Hits, work.Misses, work.Fallbacks, work.Probes, work.Collisions, Refreshes = refreshes, Eager = eagerCells,
            SourceEvaluations = sample is not null ? eagerCells + work.SourceEvaluations : strategy == "coherent" ? coherentRuns : (long)count * steps,
            PreparedCount = sample?.PreparedCount ?? 0, Steps = steps, StepSize = stepSize };
        var memory = new { StructuralBytes = sample?.BackingBytes ?? 0, BufferCreationBytes = bufferAllocation,
            RawSourcePayload = field.Source.TextureBacking!.PayloadBytes, TraceKeyBytes = sizeof(long),
            ActiveParticleBytes = (long)count * Unsafe.SizeOf<DomainPoint>() };

        var replay = new double[5];
        var steady = new double[5];
        var preparation = new double[5];
        var allocation = new double[5];
        var cpu = new double[5];
        var first = new double[5];
        var coldBytes = new double[5];
        var firstProof = initial.ToArray();
        WindAdvection.AdvanceR20(firstProof, field, bounds, 0, stepSize);
        ulong firstHash = firstProof.Aggregate(0UL, (h, p) => Mix(h, WindPointHash(p)));
        using var process = Process.GetCurrentProcess();
        if (distribution == "runtime")
        {
            initial.CopyTo(positions, 0);
            for (int i = 0; i < 240; i++)
            {
                sample?.TryPrepare(field, region, i * stepSize);
                Step(positions, sample, i * stepSize);
            }
        }
        for (int trial = -2; trial < replay.Length; trial++)
        {
            initial.CopyTo(positions, 0);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var cold = prepared ? CreateRegional(strategy, depth) : null;
            cold?.TryPrepare(field, region, 0);
            Step(positions, cold, 0);
            long elapsed = Stopwatch.GetTimestamp() - start, initialCost = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Check(positions.AsSpan().SequenceEqual(firstProof), "cold whole particle step");

            initial.CopyTo(positions, 0);
            if (sample is not null) sample.TryPrepare(field, region, -1);
            var cpuStart = process.TotalProcessorTime;
            allocated = GC.GetAllocatedBytesForCurrentThread();
            long stage = 0, integrate = 0;
            start = Stopwatch.GetTimestamp();
            for (int i = 0; i < steps; i++)
            {
                ReplaceMembers(positions, i);
                long pivot = Stopwatch.GetTimestamp();
                sample?.TryPrepare(field, region, i * stepSize);
                long next = Stopwatch.GetTimestamp();
                Step(positions, sample, i * stepSize);
                stage += next - pivot;
                integrate += Stopwatch.GetTimestamp() - next;
            }
            long total = Stopwatch.GetTimestamp() - start, allocatedReplay = GC.GetAllocatedBytesForCurrentThread() - allocated;
            double elapsedCpu = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
            Check(positions.AsSpan().SequenceEqual(oracle), "timed whole particle step replay");
            if (trial < 0) continue;
            first[trial] = ToNs(elapsed);
            coldBytes[trial] = initialCost;
            replay[trial] = ToNs(total) / steps;
            steady[trial] = ToNs(integrate) / steps;
            preparation[trial] = ToNs(stage) / steps;
            allocation[trial] = (double)allocatedReplay / steps;
            cpu[trial] = elapsedCpu;
        }
        rows.Add(new("Q03", $"exact-complete-step-{depth}", count, steps, Hex(expected), replay, allocation,
            0, 0, 1e9 * count / replay.Order().ElementAt(2), cpu,
            new { Diagnostics = diagnostics, PreparationNs = preparation, IntegrationNs = steady, ExplicitWarmSteps = distribution == "runtime" ? 240 : 0 },
            memory));
        rows.Add(new("Q03", $"exact-cold-step-{depth}", count, 1, Hex(firstHash), first, coldBytes, 0, 0,
            1e9 * count / first.Order().ElementAt(2), [0], diagnostics, memory));

        void Step(Span<DomainPoint> values, WindRegionSampler? cache, double time)
        {
            if (cache is not null) WindAdvection.AdvancePrepared(values, cache, bounds, stepSize);
            else if (strategy == "legacy") WindAdvection.AdvanceR20(values, field, bounds, time, stepSize);
            else if (strategy == "coherent") WindAdvection.AdvanceCoherent(values, field, bounds, time, stepSize);
            else WindAdvection.Advance(values, field, bounds, time, stepSize, WindSampling.Discrete);
        }

        void Adjust()
        {
            if (distribution is "clustered" or "ordered")
                for (int i = 0; i < initial.Length; i++)
                {
                    int offset = (i & 3) * 58;
                    initial[i] = initial[i] with { X = -246 + offset + (initial[i].X + 256) / 32,
                        Z = -246 + offset + (initial[i].Z + 256) / 32 };
                }
            if (distribution == "ordered")
            {
                var locator = field.Lattice.PrepareQuantization(depth);
                Array.Sort(initial, (a, b) =>
                {
                    var firstCell = locator.GetHorizontalIndices(a);
                    var secondCell = locator.GetHorizontalIndices(b);
                    int z = firstCell.Z.CompareTo(secondCell.Z);
                    return z != 0 ? z : firstCell.X.CompareTo(secondCell.X);
                });
            }
            if (distribution == "boundary")
                for (int i = 0; i < initial.Length; i++)
                    initial[i] = initial[i] with { X = initial[i].X / 32, Z = initial[i].Z / 2 - 64 };
        }

        void ReplaceMembers(Span<DomainPoint> values, int step)
        {
            if (distribution != "churn" || step == 0) return;
            for (int i = step & 1; i < values.Length; i += 2)
                values[i] = initial[(i + 17 * step) % initial.Length];
        }
    }
}
