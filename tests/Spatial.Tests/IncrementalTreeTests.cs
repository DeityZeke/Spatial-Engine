using SpatialLab;

internal static class IncrementalTreeTests
{
    public static void RandomizedPublications()
    {
        foreach (var layout in Enum.GetValues<TreeLayout>())
        foreach (int depth in new[] { 2, 3, 5, 12 })
        foreach (var (pages, compress) in new[] { (TreePageMode.None, false), (TreePageMode.OneLevel, false),
            (TreePageMode.TwoLevels, false), (TreePageMode.TwoLevelsEntries, false), (TreePageMode.None, true) })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var rebuilt = new HierarchicalBrickGrid(lattice, layout);
            var writer = new HierarchicalBrickGrid(lattice, layout, incremental: true, pages: pages, compress: compress);
            var oracle = new LabReference();
            var random = new Random(0x17A2026 + depth);
            var catalog = Enumerable.Range(0, 48).Select(i =>
                new GridPoint(i % 12 - 6, (i / 12) % 2 - 1, i / 24)).ToArray();
            var rays = Enumerable.Range(0, 12).Select(i => new VoxelRay(new(-28, i % 6 - 3 + 0.5, i / 6 * 4 + 0.5),
                new(1, 0, 0), 60)).ToArray();
            var history = new Queue<(TreeSnapshot Rebuilt, TreeSnapshot Published)>();
            for (int tick = 0; tick < 40; tick++)
            {
                var before = writer.Published;
                for (int i = 0; i < 14; i++)
                {
                    var brick = catalog[random.Next(catalog.Length)];
                    var origin = new GridPoint(brick.X * 4, brick.Y * 4, brick.Z * 4);
                    int kind = random.Next(5);
                    if (kind == 0)
                    {
                        rebuilt.SetNonresident(brick);
                        writer.SetNonresident(brick);
                        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, brick)]);
                        continue;
                    }

                    ulong mask = kind switch { 1 => 0, 2 => ulong.MaxValue, _ => 1UL << random.Next(64) };
                    rebuilt.SetBrick(brick, new SpatialBlock64(mask));
                    writer.SetBrick(brick, new SpatialBlock64(mask));
                    oracle.Apply([new LabEdit(LabEditKind.EmptyBrick, brick)]);
                    foreach (var p in Cells(mask, origin))
                        oracle.Apply([new LabEdit(LabEditKind.Occupy, p)]);
                    if (mask == 0)
                        continue;

                    var point = origin with { X = origin.X + 1 };
                    bool occupied = random.Next(2) == 0;
                    rebuilt.SetCell(point, occupied);
                    writer.SetCell(point, occupied);
                    oracle.Apply([new LabEdit(occupied ? LabEditKind.Occupy : LabEditKind.Clear, point)]);
                }

                Check.Equal(before, writer.Published);
                var a = rebuilt.Publish();
                var b = writer.Publish();
                Equivalent(a, b, catalog, rays);
                Check.Equal(oracle.OccupiedVoxels, b.Memory.OccupiedVoxels);
                foreach (var ray in rays)
                foreach (var mode in Enum.GetValues<RayQuery>())
                    Check.Equal(oracle.Query(ray, mode), TreeRayTraversal.Query(b, ray, mode));
                foreach (var brick in catalog)
                {
                    var origin = new GridPoint(4 * brick.X, 4 * brick.Y, 4 * brick.Z);
                    Check.Equal(oracle.GetCell(origin), b.GetCell(origin));
                    foreach (int d in new[] { depth - 2, depth - 1, depth })
                    {
                        var address = lattice.ResolveFinest(origin, d);
                        Check.Equal(oracle.Classify(lattice.GetFinestBounds(address)), b.Classify(address).Occupancy);
                    }
                }

                history.Enqueue((a, b));
                if (history.Count > 5)
                    history.Dequeue();
                foreach (var (oldA, oldB) in history)
                    Equivalent(oldA, oldB, catalog, rays);
            }
        }
    }

    public static void DeduplicatedPathsAndSummaries()
    {
        var lattice = KickoffFixture.CreateLattice();
        foreach (var layout in Enum.GetValues<TreeLayout>())
        {
            var writer = new HierarchicalBrickGrid(lattice, layout, incremental: true);
            for (int i = 0; i < 512; i++)
                writer.SetCell(new GridPoint(4 * i, 0, 0), true);
            var before = writer.Publish();
            writer.SetCell(new(1, 0, 0), true);
            writer.SetCell(new(2, 0, 0), true);
            writer.SetCell(new(2, 0, 0), false);
            var next = writer.Publish();
            int levels = layout == TreeLayout.Wide64 ? 5 : 10;
            var work = next.Publication.Incremental;
            Check.Equal(0, next.Publication.BricksRebuilt);
            Check.Equal(1, work.TerminalsChanged);
            Check.Equal(levels, work.PathsVisited);
            Check.Equal(0, work.ChangedMasks);
            Check.Equal(levels, work.UnchangedMasks);
            Check.Equal(levels, work.BranchGroupsWritten);
            Check.Equal(1, work.TerminalGroupsWritten);
            Check.Equal(next.Memory.Groups - levels - 1, next.Publication.ReusedGroups);
            Check.Equal(before.Bounds, next.Bounds);
            Check.Equal(PointOccupancy.Empty, before.GetCell(new(1, 0, 0)));

            var one = new SnapshotAccounting();
            next.Account(one);
            Check.Equal(next.Memory.NodeBytes, one.NodeBytes);
            Check.Equal(next.Memory.TerminalBytes, one.TerminalBytes);
            Check.Equal(next.Memory.Groups * 24L, one.GroupHeaderEstimateBytes);
            long nextOnly = one.ReservedBytes + one.GroupHeaderEstimateBytes;
            before.Account(one);
            Check.Equal(true, one.ReservedBytes + one.GroupHeaderEstimateBytes < 2 * nextOnly);

            writer.SetCell(new(1, 0, 0), false);
            writer.SetCell(new(1, 0, 0), true);
            var reverted = writer.Publish();
            Check.Equal(next.Revision + 1, reverted.Revision);
            Check.Equal(0, reverted.Publication.Incremental.PathsVisited);
            Check.Equal(reverted.Memory.Groups, reverted.Publication.ReusedGroups);
            Check.Equal(reverted, writer.Publish());
        }
    }

    public static void ExtremaAndRejectedWrites()
    {
        var lattice = KickoffFixture.CreateLattice();
        foreach (var layout in Enum.GetValues<TreeLayout>())
        {
            var writer = new HierarchicalBrickGrid(lattice, layout, incremental: true);
            writer.SetNonresident(new(-1025, -1025, 4));
            writer.SetBrick(new(-1024, -1024, 7), new SpatialBlock64(ulong.MaxValue));
            writer.SetBrick(default, new SpatialBlock64(1));
            var original = writer.Publish();
            Check.Throws<InvalidOperationException>(() => writer.SetCell(new(-4100, -4100, 16), true));
            Check.Throws<ArgumentOutOfRangeException>(() => writer.SetBrick(new(long.MaxValue, 0, 0), default));
            Check.Equal(original, writer.Publish());
            writer.SetBrick(new(-1025, -1025, 4), default);
            writer.SetBrick(default, default);
            var single = writer.Publish();
            Check.Equal(1, single.Memory.Roots);
            Check.Equal(1, single.Memory.ResidentBricks);
            Check.Equal(0, single.Memory.NonresidentBricks);
            Check.Equal(BrickCoordinates.BoundsOf(new(-1024, -1024, 7)), single.Bounds);
            Check.Equal(PointOccupancy.Nonresident, original.GetCell(new(-4100, -4100, 16)));
            writer.SetNonresident(new(-1024, -1024, 7));
            var gap = writer.Publish();
            Check.Equal(1, gap.Memory.NonresidentBricks);
            Check.Equal(0L, gap.Memory.OccupiedVoxels);
            writer.SetBrick(new(-1024, -1024, 7), default);
            var empty = writer.Publish();
            Check.Equal(default, empty.Memory);
            Check.Equal(BrickCoordinates.EmptyBounds, empty.Bounds);
            Check.Equal(PointOccupancy.Occupied, single.GetCell(new(-4096, -4096, 28)));
        }
    }

    public static void ConcurrentHistoricalReaders()
    {
        var lattice = KickoffFixture.CreateLattice();
        foreach (var pages in Enum.GetValues<TreePageMode>())
            CheckReaders(lattice, pages);
    }

    private static void CheckReaders(DomainLattice lattice, TreePageMode pages)
    {
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true, pages: pages);
        var far = new GridPoint(4097, 0, 0);
        writer.SetCell(default, true);
        var near = writer.Publish();
        writer.SetNonresident(default);
        writer.SetCell(far, true);
        var unknown = writer.Publish();
        var ray = new VoxelRay(new(-1, 0.5, 0.5), new(1, 0, 0), 4100);
        var bounds = unknown.Bounds;
        using var start = new Barrier(3);
        var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 1200; i++)
            {
                Check.Equal(RayProof.Hit, TreeRayTraversal.Query(near, ray, RayQuery.Closest).Proof);
                var gap = TreeRayTraversal.Query(unknown, ray, RayQuery.Closest);
                Check.Equal(RayProof.Unresolved, gap.Proof);
                Check.Equal(far, gap.Candidate!.Value.Cell);
                Check.Equal(bounds, unknown.Bounds);
                Check.Equal(PointOccupancy.Nonresident, unknown.GetCell(default));
                var current = writer.Published;
                var point = current.GetCell(default);
                Check.Equal(point is PointOccupancy.Occupied or PointOccupancy.Nonresident, true);
                Check.Equal(point == PointOccupancy.Occupied ? 2L : 1L, current.Memory.OccupiedVoxels);
            }
        })).ToArray();

        start.SignalAndWait();
        for (int i = 0; i < 200; i++)
        {
            if ((i & 1) == 0)
                writer.SetBrick(default, new SpatialBlock64(1));
            else
                writer.SetNonresident(default);
            writer.Publish();
        }
        Task.WaitAll(readers);
    }

    private static void Equivalent(TreeSnapshot a, TreeSnapshot b, GridPoint[] catalog, VoxelRay[] rays)
    {
        Check.Equal(a.Revision, b.Revision);
        Check.Equal(a.Bounds, b.Bounds);
        Check.Equal(a.Memory.Roots, b.Memory.Roots);
        Check.Equal(a.Memory.Nodes, b.Memory.Nodes + b.Memory.OmittedNodes);
        Check.Equal(a.Memory.ResidentBricks, b.Memory.ResidentBricks);
        Check.Equal(a.Memory.NonresidentBricks, b.Memory.NonresidentBricks);
        Check.Equal(a.Memory.OccupiedVoxels, b.Memory.OccupiedVoxels);
        foreach (var brick in catalog)
            Check.Equal(a.GetBrick(brick), b.GetBrick(brick));
        var point = new GridPoint(-1, -1, 0);
        for (int depth = 0; depth <= a.Lattice.MaxDepth; depth++)
        {
            var address = a.Lattice.ResolveFinest(point, depth);
            foreach (int cap in new[] { depth, a.Lattice.MaxDepth })
            foreach (int work in new[] { 0, 7, int.MaxValue })
                Check.Equal(a.Classify(address, cap, work), b.Classify(address, cap, work));
        }

        foreach (var ray in rays)
        foreach (var mode in Enum.GetValues<RayQuery>())
        foreach (int cap in new[] { a.Lattice.MaxDepth - 1, a.Lattice.MaxDepth })
        foreach (int work in new[] { 0, 4, 16, int.MaxValue })
            Check.Equal(TreeRayTraversal.Query(a, ray, mode, cap, work), TreeRayTraversal.Query(b, ray, mode, cap, work));
    }

    private static IEnumerable<GridPoint> Cells(ulong mask, GridPoint min)
    {
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            if ((mask & (1UL << SpatialBlock64.Index(x, y, z))) != 0)
                yield return new GridPoint(min.X + x, min.Y + y, min.Z + z);
    }
}
