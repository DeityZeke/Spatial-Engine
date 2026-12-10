using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private readonly record struct BlockInput(ulong Occupancy, VoxelRay Ray, RayInterval Range, GridPoint Min);

    private void TraversalBlocks()
    {
        var diagonal = new VoxelRay(new(-.5, .25, 1.25), new(1, .5, -.125), 6);
        var tied = new VoxelRay(new(-1, -1, -1), new(1, 1, 1), 7);
        (string Label, BlockInput Input)[] authored =
        [
            ("axis-first", Local(1, Ray(-1, .5, .5, 7))),
            ("axis-last", Local(1UL << SpatialBlock64.Index(3, 0, 0), Ray(-1, .5, .5, 7))),
            ("axis-row-miss", Local(1UL << 63, Ray(-1, .5, .5, 7))),
            ("axis-negative", Local(1, new VoxelRay(new(5, .5, .5), new(-1, 0, 0), 7))),
            ("axis-full", Local(ulong.MaxValue, Ray(-1, .5, .5, 7))),
            ("diagonal-first", Local(1UL << SpatialBlock64.Index(0, 0, 1), diagonal)),
            ("diagonal-last", Local(1UL << SpatialBlock64.Index(3, 2, 0), diagonal)),
            ("diagonal-octant-miss", Local(1UL << 63, diagonal)),
            ("diagonal-fragmented", Local(0xAA55AA55AA55AA55UL, diagonal)),
            ("tied-corner", Local(1UL << 63, tied)),
            ("grazing-boundary", Local(1UL << SpatialBlock64.Index(0, 0, 1),
                new VoxelRay(new(-1, 0, 2), new(1, 1, 0), 2)))
        ];
        foreach (var (name, input) in authored)
        {
            Check(Read(input) == Scalar(input), name + " scalar parity");
            Measure(name, 1, 65_536, _ => Read(input), DescribeBlock(input));
        }

        // Use a stable prepared input buffer and stride over it independently of the query timer.
        var small = new BlockInput[256];
        var large = new BlockInput[2_097_152];
        uint seed = KickoffFixture.Seed;
        for (int i = 0; i < large.Length; i++)
        {
            seed = KickoffFixture.Next(seed);
            var input = authored[(int)(seed % (uint)authored.Length)].Input;
            long x = ((long)i - (large.Length / 2)) * 8;
            var min = new GridPoint(x, 0, 0);
            var ray = input.Ray with { Origin = input.Ray.Origin with { X = input.Ray.Origin.X + x } };
            large[i] = input with { Min = min, Ray = ray };
            if (i < small.Length)
                small[i] = large[i];
            if (i % 8191 == 0)
                Check(Read(large[i]) == Scalar(large[i]), "working-set block parity");
        }
        int bytesPerInput = Unsafe.SizeOf<BlockInput>();
        Measure("coherent-inputs", 1, 65_536, i => Read(authored[i / 1024 % authored.Length].Input), new { WorkingBytes = authored.Length * bytesPerInput });
        Measure("shuffled-inputs", 1, 65_536, i => Read(small[(i * 153) & 255]), new { WorkingBytes = small.Length * bytesPerInput });
        Measure("large-inputs", 1, 131_072, i => Read(large[(i * 104_729) & (large.Length - 1)]),
            new { WorkingBytes = large.LongLength * bytesPerInput });

        foreach (int batch in new[] { 1, 16, 256 })
        {
            var results = new ulong[batch];
            Measure("preformed-batch", batch, 65_536 / batch, i =>
            {
                int start = i * batch;
                for (int j = 0; j < batch; j++)
                    results[j] = Read(small[(start + j) & 255]);
                ulong result = 0;
                for (int j = 0; j < batch; j++)
                    result = Mix(result, results[j]);
                return result;
            }, new { RaysPerBatch = batch, WorkingBytes = small.Length * bytesPerInput + results.Length * sizeof(ulong) });
        }

        BlockInput Local(ulong occupancy, VoxelRay ray)
        {
            Check(BlockRayTraversal.TryClip(ray, out var range), "terminal case clip");
            return new BlockInput(occupancy, ray, range, default);
        }
    }

    private ulong Read(in BlockInput input)
    {
        if (rayOptions == RayOptions.Scalar)
            return Scalar(in input);
        var plan = new RayPreparation(rayOptions, input.Ray.Direction);
        return (plan.TerminalExperiment
            ? BlockRayExperiment.Walk(input.Occupancy, input.Ray, input.Min, input.Range, in plan, default, out var hit, out _)
            : BlockRayTraversal.Walk(input.Occupancy, input.Ray, input.Min, input.Range, default, out hit, out _)) ? HashLocal(hit) : 0;
    }

    private static ulong Scalar(in BlockInput input) => BlockRayTraversal.Walk(input.Occupancy, input.Ray, input.Min,
        input.Range, default, out var hit, out _) ? HashLocal(hit) : 0;

    private static ulong HashLocal(VoxelHit hit) => Mix(Mix(1UL + (ulong)SpatialBlock64.Index(hit.Cell.X, hit.Cell.Y, hit.Cell.Z),
        BitConverter.DoubleToUInt64Bits(hit.Interval.Enter)), BitConverter.DoubleToUInt64Bits(hit.Interval.Exit));

    private object DescribeBlock(in BlockInput input)
    {
        Span<VoxelVisit> visits = stackalloc VoxelVisit[BlockRayTraversal.MaxVisits];
        var plan = new RayPreparation(rayOptions, input.Ray.Direction);
        var study = new BlockStudy();
        BlockRayExperiment.Walk(input.Occupancy, input.Ray, input.Min, input.Range, in plan, visits, out _, out int steps, study);
        BlockRayTraversal.Walk(input.Occupancy, input.Ray, input.Min, input.Range, visits, out _, out int scalarSteps);
        return new { study.Strategy, study.OccupancyTests, study.OctantsTested, study.OctantRejects, study.PlaneSteps,
            ActualFine = steps, ScalarFine = scalarSteps, CandidateMask = Hex(study.CandidateMask), RejectedOctants = study.RejectedOctants };
    }

    private void TraversalWorlds()
    {
        var compared = uniform.HasValue ? null : World();
        var explicitUniform = uniform.HasValue ? new UniformBrickGrid(Lattice, uniform.Value) : null;
        var oracle = new LabReference();
        foreach (var cell in new GridPoint[] { new(0, 0, 0), new(3, 1, 0), new(0, 4, 0), new(4096L * 48 + 2, 2, 2), new(4096L * 48 + 2, 5, 0) })
            Occupy(cell);
        for (int x = 0; x < 1024; x += 4)
        {
            Occupy(new GridPoint(x, 9 + (x / 4 % 5), 1));
            Occupy(new GridPoint(x + 3, 10, 2));
        }
        var unknown = new GridPoint(1024, 1, 0);
        compared?.SetNonresident(unknown);
        explicitUniform?.SetRegion(Lattice.ResolveFinest(BrickCoordinates.MinCell(unknown), Lattice.MaxDepth - 2), CoverageKind.Unavailable);
        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, unknown)]);

        // Hold a separate filled aligned component beside the authored sparse and fragmented lanes.
        var solidMin = new GridPoint(-32, 32, 32);
        explicitUniform?.SetRegion(Lattice.ResolveFinest(solidMin, Lattice.MaxDepth - 5), CoverageKind.Full);
        for (int z = 0; z < 32; z++)
        for (int y = 0; y < 32; y++)
        for (int x = 0; x < 32; x++)
        {
            var point = new GridPoint(x + solidMin.X, y + solidMin.Y, z + solidMin.Z);
            if (((x | y | z) & 3) == 0)
                compared?.SetBrick(BrickCoordinates.OfCell(point), new SpatialBlock64(ulong.MaxValue));
            oracle.Apply([new LabEdit(LabEditKind.Occupy, point)]);
        }

        var snapshot = compared?.Publish();
        var native = explicitUniform?.Publish();
        const double far = 4096 * 48 + 8;
        var cases = new[]
        {
            ("short-first", Ray(-1, .5, .5, 7)), ("short-last", Ray(-1, 1.5, .5, 7)),
            ("short-miss", Ray(-1, 2.5, .5, 7)), ("long-root-miss", Ray(-1, 8.5, 1.5, 1028)),
            ("fragmented-hit", Ray(-1, 10.5, 2.5, 1028)),
            ("fragmented-diagonal", new VoxelRay(new(-1, 8.5, 1.5), new(1, .002, .0001), 1028)),
            ("wide-late", Ray(-1, 2.5, 2.5, far)), ("wide-miss", Ray(-1, 3.5, 2.5, far)),
            ("gap-before-hit", Ray(-1, 5.5, .5, far)), ("aligned-solid", Ray(-35, 33.5, 33.5, 39))
        };

        foreach (var (name, ray) in cases)
        foreach (var mode in Enum.GetValues<RayQuery>())
        {
            CheckRay(oracle.Query(ray, mode), Query(ray, mode, null, int.MaxValue), mode, name);
            int count = name.StartsWith("short-", StringComparison.Ordinal) || name == "aligned-solid" ? 16_384
                : backend == ComparedBackend.BrickGrid && name is "wide-late" or "wide-miss" or "gap-before-hit" ? 12 : 2048;
            Measure($"{name}-{mode}", 1, count, _ => Hash(Query(ray, mode, null, int.MaxValue)), Witness(ray, mode, null, int.MaxValue));
        }
        foreach (var (name, ray) in cases.Where(c => c.Item1 is "gap-before-hit" or "wide-late" or "aligned-solid"))
        foreach (var (cap, budget) in new[] { (9, int.MaxValue), (11, 23), (12, 12) })
        {
            var expected = native?.Query(ray, RayQuery.Closest, cap, budget) ?? snapshot!.Value.Query(ray, RayQuery.Closest, cap, budget);
            Check(Query(ray, RayQuery.Closest, cap, budget) == expected, "bounded traversal result");
            Measure(name + "-capped-" + cap, budget, 2048, _ => Hash(Query(ray, RayQuery.Closest, cap, budget)),
                Witness(ray, RayQuery.Closest, cap, budget));
        }

        var shuffled = new VoxelRay[256];
        uint state = KickoffFixture.Seed;
        for (int i = 0; i < shuffled.Length; i++)
        {
            state = KickoffFixture.Next(state);
            shuffled[i] = cases[(int)(state % (backend == ComparedBackend.BrickGrid ? 6u : (uint)cases.Length))].Item2;
        }
        Measure("world-shuffled", 1, 8192, i => Hash(Query(shuffled[i & 255], RayQuery.Closest, null, int.MaxValue)),
            new { WorkingBytes = shuffled.Length * Unsafe.SizeOf<VoxelRay>() },
            native is not null ? CoverageMemory(new UniformView(native, null), Lattice, 0) : Memory(snapshot!.Value, GC.GetTotalMemory(false)));

        void Occupy(GridPoint point)
        {
            compared?.SetCell(point, true);
            explicitUniform?.SetCell(point, true);
            oracle.Apply([new LabEdit(LabEditKind.Occupy, point)]);
        }

        BrickRayResult Query(VoxelRay ray, RayQuery query, int? cap, int budget) => native?.Query(ray, query, cap, budget, options: rayOptions)
            ?? snapshot!.Value.Query(ray, query, rayOptions, cap, budget);

        object Witness(VoxelRay ray, RayQuery query, int? cap, int budget)
        {
            if (snapshot?.Flat is { } flat)
            {
                var brickTrace = new BrickRayTrace([], []);
                var result = BrickRayTraversal.Query(flat, ray, query, ref brickTrace, cap, budget, rayOptions);
                return new { Result = result, brickTrace.Counters.DirectoryProbes, brickTrace.Counters.OccupancyLoads,
                    ActualFine = brickTrace.Counters.LocalSteps };
            }
            var study = new BlockStudy();
            var trace = new TreeRayTrace(0, 0, expandUniformAny: false, measureRootLookup: true, terminalStudy: study);
            var hit = native?.Query(ray, query, cap, budget, trace, rayOptions)
                ?? TreeRayTraversal.Query(snapshot!.Value.Tree!, ray, query, cap, budget, trace, rayOptions);
            Check(hit == Query(ray, query, cap, budget), "diagnostic world parity");
            return new { Result = hit, trace.RootTests, trace.RootProbes, trace.IndexVisits, trace.ChildTests, trace.ClipTests, trace.NodeVisits,
                trace.TerminalLoads, trace.Paths, ActualFine = trace.LocalSteps, study.OccupancyTests, study.OctantRejects,
                study.OctantsTested, study.AxisCalls, study.MovingCalls, LookupInstrumentedNs = ToNs(trace.RootLookupTicks) };
        }
    }

    private void TraversalPhases()
    {
        var ray = new VoxelRay(new(-4.25, .25, 1.25), new(1, .125, -.0625), 15);
        var bounds = TreeCoordinates.Box(default, 8);
        Check(CellRayStepper.Clip(ray, bounds, out var range), "stepper phase clip");
        var rays = new VoxelRay[256];
        for (int i = 0; i < rays.Length; i++)
            rays[i] = ray with { MaxParameter = ray.MaxParameter + i / 16d, Direction = ray.Direction with { X = 1 + i / 128d } };
        const int ops = 65_536;
        Measure("validate-input", 1, ops, i => { var r = rays[i & 255]; BrickRayTraversal.ValidateRay(r); return BitConverter.DoubleToUInt64Bits(r.MaxParameter); });
        Measure("clip-world-entry", 1, ops, i => CellRayStepper.Clip(rays[i & 255], bounds, out var span) ? BitConverter.DoubleToUInt64Bits(span.Enter) : 0);
        Measure("setup-signs", 1, ops, i => (ulong)(RaySigns.From(rays[i & 255].Direction).Axis + 1));
        Measure("initial-cell", 1, ops, i => (ulong)CellRayStepper.Initial(0, 8, ray.Origin.X, rays[i & 255].Direction.X, 0, range.Enter));
        Measure("plane-parameter", 1, ops, i => BitConverter.DoubleToUInt64Bits(BlockRayTraversal.ExitTime(i & 3, 1, ray.Origin.X, rays[i & 255].Direction.X, 0)));
        Measure("stepper-setup-and-first", 1, ops, i =>
        {
            var step = new CellRayStepper(rays[i & 255], bounds, 0, range);
            return step.MoveNext(out var key, out var span) ? Mix((ulong)key.X, BitConverter.DoubleToUInt64Bits(span.Exit)) : 0;
        });
        var preformed = new CellRayStepper(ray, bounds, 0, range);
        Measure("stepper-prepared-walk", 1, ops, _ =>
        {
            var step = preformed;
            ulong hash = 0;
            while (step.MoveNext(out var key, out var span))
                hash = Mix(hash, Mix((ulong)key.X, BitConverter.DoubleToUInt64Bits(span.Exit)));
            return hash;
        });
        Measure("morton-arithmetic-byte", 1, ops, i => (uint)TreeCoordinates.Morton(i & 3, (i >> 2) & 3, (i >> 4) & 3));
        Measure("morton-table-byte", 1, ops, i => (uint)RayChildTables.Key(i & 3, (i >> 2) & 3, (i >> 4) & 3));
        Measure("offset-arithmetic-byte", 1, ops, i => Coordinate(TreeCoordinates.ChildMin(default, i & 63, 4)));
        Measure("offset-table-byte", 1, ops, i => Coordinate(RayChildTables.Min(default, i & 63, 4)));
        Measure("presence-and-rank", 1, ops, i =>
        {
            ulong bit = 1UL << (i & 63);
            const ulong mask = 0x5555555555555555UL;
            return (mask & bit) == 0 ? 0 : (ulong)TreeReadStorage.Rank(mask, bit) + 1;
        });
        Measure("hit-result-and-consumption", 1, ops, i => Hash(new BrickRayResult(RayProof.Hit, QueryStop.Complete,
            new WorldVoxelHit(new GridPoint(i & 63, 1, 2), new RayInterval(i, i + 1)))));
        Measure("row-table-build", 1, 4096, i => RayRows.Build()[i % 48], new { TableBytes = RayRows.PayloadBytes });
        Measure("child-tables-build", 1, 4096, i => RayChildTables.Build().Offsets[i % 64], new { TableBytes = RayChildTables.PayloadBytes });

        int reciprocalDiff = 0, incrementDiff = 0, ties = 0, lostTies = 0;
        for (int i = 1; i <= 65536; i++)
        {
            double numerator = i / 31d;
            double divisor = (i * 17 % 8191 + 1) / 257d;
            double quotient = numerator / divisor;
            if (quotient != numerator * (1d / divisor)) reciprocalDiff++;
            if ((numerator + 1) / divisor != quotient + 1d / divisor) incrementDiff++;
            int scale = i % 6 + 2;
            double otherN = numerator * scale, otherD = divisor * scale;
            if (quotient == otherN / otherD)
            {
                ties++;
                if (numerator * (1d / divisor) != otherN * (1d / otherD)) lostTies++;
            }
        }
        Measure("direction-arithmetic-screen", 1, ops, i => BitConverter.DoubleToUInt64Bits(rays[i & 255].MaxParameter / rays[i & 255].Direction.X),
            new { ReciprocalDifferences = reciprocalDiff, IncrementDifferences = incrementDiff, EqualDividedTies = ties, LostTies = lostTies });
        Measure("state-layout", 1, 4096, _ => (ulong)(Unsafe.SizeOf<RayPreparation>() + Unsafe.SizeOf<CellRayStepper>()),
            new { SignsBytes = Unsafe.SizeOf<RaySigns>(), PreparedBytes = Unsafe.SizeOf<RayPreparation>(), StepperBytes = Unsafe.SizeOf<CellRayStepper>(),
                RowBytes = RayRows.PayloadBytes, ChildBytes = RayChildTables.PayloadBytes });

        static ulong Coordinate(GridPoint min) => (ulong)(min.X | min.Y << 6 | min.Z << 12);
    }
}
