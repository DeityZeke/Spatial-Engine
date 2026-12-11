using SpatialLab;

internal static class TraversalReuseTests
{
    public static void AxisIntervals()
    {
        foreach (long min in new[] { DomainLattice.MinFinestCoordinate, -64L, 0, DomainLattice.MaxFinestCoordinateExclusive - 64 })
        foreach (int axis in new[] { 0, 1, 2 })
        foreach (int shift in new[] { 0, 2, 4 })
        foreach (double speed in new[] { -1e300, -1d, -1e-300, -double.Epsilon, double.Epsilon, 1e-300, 1d, 1e300 })
        foreach (double origin in new[] { min - 2d, Math.BitDecrement((double)min), min, Math.BitIncrement((double)min), min + 32d, min + 63.75d, min + 66d })
        {
            var box = TreeCoordinates.Box(new(min, min, min), 64);
            var ray = new VoxelRay(Along(axis, origin, min + 2d, Math.BitDecrement(min + 32d)), Along(axis, speed, -0d, 0), double.MaxValue);
            if (!CellRayStepper.Clip(ray, box, out var range))
                continue;
            var ordinary = new CellRayStepper(ray, box, shift, range);
            var reused = CellRayStepper.AlongAxis(ray, box, shift, range, RaySigns.From(ray.Direction));
            int steps = 0;
            while (ordinary.MoveNext(out var key, out var span))
            {
                Check.Equal(true, reused.MoveNext(out var actual, out var interval));
                Check.Equal(key, actual);
                Check.Equal(span, interval);
                Check.Equal(true, ++steps <= 65);
            }
            Check.Equal(false, reused.MoveNext(out _, out _));
        }
    }

    public static void Proofs()
    {
        const RayOptions candidate = RayOptions.HierarchyAxis | RayOptions.FullClosest;
        foreach (int depth in new[] { 7, 12, 30 })
        foreach (var pages in new[] { TreePageMode.None, TreePageMode.TwoLevels, TreePageMode.UpperCompressedPages, TreePageMode.ParentPackedPoints,
            TreePageMode.ParentCompressedSingle })
        {
            Run(depth, pages, candidate);
        }

        // Integer translations and axis permutations preserve this half-open unit ray exactly.
        foreach (long offset in new[] { -4096L, 0, 4096 })
        for (int axis = 0; axis < 3; axis++)
        {
            var writer = new HierarchicalBrickGrid(new(12, 12, 12, 12), TreeLayout.Wide64, pages: TreePageMode.TwoLevels);
            var min = new GridPoint(offset, offset, offset);
            writer.SetBrick(BrickCoordinates.OfCell(min), new(ulong.MaxValue));
            var ray = new VoxelRay(Along(axis, offset - 1.5, offset + .5, offset + .5), Along(axis, 1, -0d, 0), 9);
            var result = TreeRayTraversal.Query(writer.Publish(), ray, RayQuery.Closest, options: candidate);
            Check.Equal<WorldVoxelHit?>(new WorldVoxelHit(min, new(1.5, 2.5)), result.Candidate);
        }
    }

    public static void DepthAndStack()
    {
        var result = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                const int depth = 30;
                var lattice = new DomainLattice(depth, depth, depth, depth);
                var upper = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages,
                    awareness: CompressionAwareness.Handoff);
                var native = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true,
                    backing: UniformBacking.PackedTerminals, directPoints: true);
                for (int d = 2; d < depth; d++)
                {
                    var fork = new GridPoint(1L << d, 0, 0);
                    upper.SetCell(fork, true);
                    native.SetCell(fork, true);
                }
                var compressedSibling = new GridPoint(0, 1L << 28, 0);
                upper.SetCell(compressedSibling, true);
                native.SetCell(compressedSibling, true);
                upper.SetCell(default, true);
                native.SetCell(default, true);
                var explicitView = upper.Publish();
                var nativeView = native.Publish();
                var trace = new TreeRayTrace(512, 128);
                var ray = new VoxelRay(new(-.5, .5, .5), new(1, 0, 0), 7);
                var expected = new WorldVoxelHit(default, new(.5, 1.5));
                Check.Equal<WorldVoxelHit?>(expected, TreeRayTraversal.Query(explicitView, ray, RayQuery.Closest, trace: trace).Candidate);
                Check.Equal(depth, trace.Deepest);
                Check.Equal(true, trace.SubtreeHandoffs > 0);
                Check.Equal<WorldVoxelHit?>(expected, nativeView.Query(ray, RayQuery.Closest, trace: trace).Candidate);
                Check.Equal(depth, trace.Deepest);
                var sparse = ray with { Origin = new(-.5, compressedSibling.Y + .5, .5) };
                Check.Equal<GridPoint?>(compressedSibling, TreeRayTraversal.Query(explicitView, sparse, RayQuery.Closest, trace: trace).Candidate?.Cell);
                Check.Equal(true, trace.PathEndpoints > 0);
                upper.SetCell(compressedSibling, false);
                native.SetCell(compressedSibling, false);
                Check.Equal(PointOccupancy.Empty, upper.Publish().GetCell(compressedSibling));
                Check.Equal(PointOccupancy.Empty, native.Publish().GetCell(compressedSibling));
                Check.Equal(PointOccupancy.Occupied, explicitView.GetCell(compressedSibling));
                Check.Equal(PointOccupancy.Occupied, nativeView.GetCell(compressedSibling));
                result.SetResult();
            }
            catch (Exception error)
            {
                result.SetException(error);
            }
        }, maxStackSize: 256 * 1024);
        thread.Start();
        thread.Join();
        result.Task.GetAwaiter().GetResult();
    }

    private static void Run(int depth, TreePageMode pages, RayOptions options)
    {
        var lattice = new DomainLattice(depth, depth, depth, depth);
        var tracked = pages is TreePageMode.UpperCompressedPages or TreePageMode.ParentCompressedSingle;
        var preferred = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true, pages: pages,
            directory: RootDirectoryMode.Hash256, awareness: tracked ? CompressionAwareness.Handoff : CompressionAwareness.Disabled);
        var reference = new SparseBrickGrid(lattice);
        var full = new SpatialBlock64(ulong.MaxValue);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            Put(new(x - 4, y, z), full);
        preferred.SetNonresident(new(-5, 0, 0));
        reference.SetNonresident(new(-5, 0, 0));
        Put(new(3, 0, 0), new(1));
        Put(new(0, 4, 4), new(1UL << 63));
        var held = preferred.Publish();
        var oldReference = reference.Publish();
        var axis = new VoxelRay(new(-24, .5, .5), new(1, -0d, 0), 40);
        var a = new TreeRayTrace(32, 16, expandUniformAny: false);
        var b = new TreeRayTrace(32, 16, expandUniformAny: false);
        Check.Equal(TreeRayTraversal.Query(held, axis, RayQuery.Closest, trace: a), TreeRayTraversal.Query(held, axis, RayQuery.Closest, trace: b, options: options));
        Check.Equal(QueryStop.Nonresident, TreeRayTraversal.Query(held, axis, RayQuery.Closest, options: options).Stop);
        Check.Equal(1, b.AnalyticalFullRegions);
        Check.Equal(a.ChildTests, b.ChildTests);
        Check.Equal(true, b.TerminalLoads < a.TerminalLoads);
        foreach (int budget in Enumerable.Range(0, depth + 4))
            Check.Equal(TreeRayTraversal.Query(held, axis, RayQuery.Closest, maxRegions: budget),
                TreeRayTraversal.Query(held, axis, RayQuery.Closest, maxRegions: budget, options: options));
        var adjacent = axis with { Origin = axis.Origin with { Y = Math.BitDecrement(axis.Origin.Y) } };
        Check.Equal(TreeRayTraversal.Query(held, adjacent, RayQuery.Closest),
            TreeRayTraversal.Query(held, adjacent, RayQuery.Closest, trace: b, options: options));
        Check.Equal(0, b.AnalyticalFullRegions);

        var random = new Random(0x17B2026);
        for (int revision = 0; revision < 5; revision++)
        {
            var target = new GridPoint(random.Next(-4, 0), random.Next(4), random.Next(4));
            Put(target, (revision & 1) == 0 ? new(0x5533) : default);
            var current = preferred.Publish();
            var oracle = reference.Publish();
            for (int i = 0; i < 192; i++)
            {
                var origin = new DomainPoint(random.Next(-28, 17), random.Next(0, 18) + .5, random.Next(0, 18) + .5);
                var directions = new DomainPoint[] { new(1, 0, -0d), new(-1, 0, 0), new(1, -1, 0), new(1, Math.BitIncrement(1.0), 1), new(1e300, 0, 0) };
                var dir = directions[i % directions.Length];
                var ray = new VoxelRay(origin, dir, dir.X == 1e300 ? 64e-300 : 64);
                var view = (i & 1) == 0 ? held : current;
                var flat = (i & 1) == 0 ? oldReference : oracle;
                foreach (var query in Enum.GetValues<RayQuery>())
                {
                    var baseline = TreeRayTraversal.Query(view, ray, query, trace: a);
                    Check.Equal(baseline, TreeRayTraversal.Query(view, ray, query, trace: b, options: options));
                    if (query == RayQuery.Closest)
                        Check.Equal(BrickRayTraversal.Query(flat, ray, query), baseline);
                    Check.Equal(a.ChildTests, b.ChildTests);
                    Check.Equal(a.RootTests, b.RootTests);
                    int cap = random.Next(depth + 1);
                    int budget = random.Next(24);
                    Check.Equal(TreeRayTraversal.Query(view, ray, query, cap, budget), TreeRayTraversal.Query(view, ray, query, cap, budget, options: options));
                }
            }
        }

        void Put(GridPoint brick, SpatialBlock64 block)
        {
            preferred.SetBrick(brick, block);
            reference.SetBrick(brick, block);
        }
    }

    private static DomainPoint Along(int axis, double longitudinal, double a, double b) => axis switch
    {
        0 => new(longitudinal, a, b), 1 => new(a, longitudinal, b), _ => new(a, b, longitudinal)
    };
}
