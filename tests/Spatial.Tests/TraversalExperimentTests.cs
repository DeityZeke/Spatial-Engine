using SpatialLab;

internal static class TraversalExperimentTests
{
    private static readonly RayOptions[] Options = [RayOptions.PreparedSigns, RayOptions.MovingMorton, RayOptions.AxisRows,
        RayOptions.OctantCull, RayOptions.ChildTables, RayOptions.PreparedSigns | RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.OctantCull | RayOptions.ChildTables];

    public static void TablesAndAxisRows()
    {
        for (int key = 0; key < 64; key++)
        {
            var coord = TreeCoordinates.ChildMin(default, key, 0);
            Check.Equal(key, RayChildTables.Key((int)coord.X, (int)coord.Y, (int)coord.Z));
            foreach (int shift in new[] { 0, 1, 14, 30 })
            {
                var basePoint = new GridPoint(-17, 36, -64);
                Check.Equal(TreeCoordinates.ChildMin(basePoint, key, shift), RayChildTables.Min(basePoint, key, shift));
            }
        }

        foreach (long baseX in new[] { -4L, 0L, DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - 4 })
        for (int axis = 0; axis < 3; axis++)
        for (int a = 0; a < 4; a++)
        for (int b = 0; b < 4; b++)
        foreach (int sign in new[] { -1, 1 })
        {
            var min = new GridPoint(baseX, baseX, baseX);
            ulong mask = 0;
            for (int i = 0; i < 4; i++)
                mask |= 1UL << CellIndex(Along(axis, i, a, b));
            Check.Equal(mask, RayRows.Mask(axis, a, b));
            foreach (var (from, end, speed) in new[] { (sign > 0 ? -1d : 4d, 6d, 1d), (2d, 1.25d, 1d), (1.5d, 3d, .75d),
                (sign > 0 ? -1d : 4d, 8e-300, 1e300), (sign > 0 ? -1d : 4d, 8e300, 1e-300) })
            {
                var o = Along(axis, from, a + .5, b + .5);
                var ray = new VoxelRay(new(min.X + o.X, min.Y + o.Y, min.Z + o.Z), Along(axis, sign * speed, 0, -0d), end);
                for (int i = 0; i < 64; i++)
                    Compare(1UL << i, ray, min, RayOptions.AxisRows);
                Compare(mask, ray, min, RayOptions.AxisRows);
            }
        }
    }

    public static void MultiAxisAndTies()
    {
        var random = new Random(0x17F2026);
        ulong[] masks = [0, ulong.MaxValue, 1, 1UL << 63, 0x5555AA55AA5555AAUL];
        var mins = new[] { new GridPoint(0, 0, 0), new GridPoint(-32, -4, 8),
            new GridPoint(DomainLattice.MaxFinestCoordinateExclusive - 4, -4, DomainLattice.MinFinestCoordinate) };
        foreach (var min in mins)
        for (int z = -1; z <= 1; z++)
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            if ((x | y | z) == 0)
                continue;
            foreach (double start in new[] { -1d, 0d, 1d, 2.5d, 4d, 5d })
            foreach (ulong mask in masks)
            {
                var ray = new VoxelRay(new(min.X + (x < 0 ? 4 - start : start), min.Y + (y < 0 ? 4 - start : start),
                    min.Z + (z < 0 ? 4 - start : start)), new(x, y, z), 8);
                foreach (var mode in Options)
                    Compare(mask, ray, min, mode);
            }
        }
        for (int i = 0; i < 3600; i++)
        {
            var min = mins[i % mins.Length];
            var ray = new VoxelRay(new(min.X + random.NextDouble() * 10 - 3, min.Y + random.NextDouble() * 10 - 3,
                min.Z + random.NextDouble() * 10 - 3), new(random.NextDouble() - .5, random.NextDouble() - .5, random.NextDouble() - .5),
                random.NextDouble() * 35);
            ulong mask = i % 2 == 0 ? 1UL << random.Next(64) : (ulong)random.NextInt64();
            foreach (var mode in Options)
                Compare(mask, ray, min, mode);
        }
    }

    public static void WorldProofsAndBudgets()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        ComparisonWorld[] trees = [new(lattice, ComparedBackend.BrickGrid), new(lattice, ComparedBackend.Octree),
            new(lattice, ComparedBackend.Wide64, incremental: true),
            new(lattice, ComparedBackend.Wide64, pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash256),
            new(lattice, ComparedBackend.Wide64, compress: true, acceleration: RootAccelerationMode.SpatialMidpoint)];
        var uniform = new UniformBrickGrid(lattice, UniformLayout.Overlay);
        var oracle = new LabReference();
        var missing = new GridPoint(-33, 0, 0);
        uniform.SetRegion(lattice.ResolveFinest(BrickCoordinates.MinCell(missing), 5), CoverageKind.Unavailable);
        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, missing)]);
        foreach (var tree in trees)
            tree.SetNonresident(missing);
        var cells = new List<GridPoint> { new(1026, 0, 0), new(7, 1, 0), new(-150, 2, 0), new(63, 4, 11) };
        var random = new Random(617);
        for (int i = 0; i < 120; i++)
            cells.Add(new GridPoint(random.Next(-160, 161), random.Next(3, 14), random.Next(0, 15)));
        foreach (var cell in cells)
        {
            uniform.SetCell(cell, true);
            oracle.Apply([new LabEdit(LabEditKind.Occupy, cell)]);
            foreach (var tree in trees)
                tree.SetCell(cell, true);
        }
        var native = uniform.Publish();
        var snapshots = trees.Select(t => t.Publish()).ToArray();
        for (int i = 0; i < 90; i++)
        {
            var ray = new VoxelRay(new(-161, i == 0 ? .5 : i % 17 * .5, i == 0 ? .5 : i % 9 * .5),
                new(1, i % 7 == 0 && i != 0 ? .025 : 0, i % 5 == 0 && i != 0 ? -.02 : 0), i == 0 ? 1200 : 310);
            foreach (var query in Enum.GetValues<RayQuery>())
            {
                var exact = oracle.Query(ray, query);
                foreach (var snapshot in snapshots)
                    Check.Equal(exact, snapshot.Query(ray, query));
                Check.Equal(exact, native.Query(ray, query));
                foreach (var options in Options)
                foreach (int cap in new[] { 3, 5, 6, 7 })
                foreach (int budget in new[] { 0, 19, int.MaxValue })
                {
                    foreach (var snapshot in snapshots)
                        Check.Equal(snapshot.Query(ray, query, cap, budget), snapshot.Query(ray, query, options, cap, budget));
                    Check.Equal(native.Query(ray, query, cap, budget), native.Query(ray, query, cap, budget, options: options));
                }
            }
        }

        var gapRay = new VoxelRay(new(-161, .5, .5), new(1, 0, 0), 1200);
        var aTrace = new TreeRayTrace(512, 1024, false);
        var bTrace = new TreeRayTrace(512, 1024, false, terminalStudy: new BlockStudy());
        var last = snapshots[^1].Tree!;
        var aResult = TreeRayTraversal.Query(last, gapRay, RayQuery.Closest, trace: aTrace);
        var bResult = TreeRayTraversal.Query(last, gapRay, RayQuery.Closest, trace: bTrace, options: Options[^1]);
        Check.Equal(QueryStop.Nonresident, bResult.Stop);
        Check.Equal(new GridPoint(1026, 0, 0), bResult.Candidate!.Value.Cell);
        Check.Equal(aResult, bResult);
        Check.Equal((aTrace.RootTests, aTrace.ChildTests, aTrace.IndexVisits, aTrace.Paths, aTrace.TerminalLoads),
            (bTrace.RootTests, bTrace.ChildTests, bTrace.IndexVisits, bTrace.Paths, bTrace.TerminalLoads));
        Check.Equal(true, bTrace.TerminalStudy!.AxisCalls > 0);
    }

    private static DomainPoint Along(int axis, double x, double a, double b) => axis == 0 ? new(x, a, b) : axis == 1 ? new(a, x, b) : new(a, b, x);
    private static int CellIndex(DomainPoint point) => SpatialBlock64.Index((int)point.X, (int)point.Y, (int)point.Z);

    private static void Compare(ulong occupancy, VoxelRay ray, GridPoint min, RayOptions options)
    {
        if (!CellRayStepper.Clip(ray, TreeCoordinates.Box(min, 4), out var interval))
            return;
        var expected = Oracle(occupancy, ray, min, interval);
        bool scalar = BlockRayTraversal.Walk(occupancy, ray, min, interval, default, out var reference, out _);
        var plan = new RayPreparation(options, ray.Direction);
        bool actual = BlockRayExperiment.Walk(occupancy, ray, min, interval, in plan, default, out var hit, out _);
        Check.Equal(expected, scalar ? reference : (VoxelHit?)null);
        Check.Equal(expected, actual ? hit : (VoxelHit?)null);
    }

    private static VoxelHit? Oracle(ulong occupancy, VoxelRay ray, GridPoint min, RayInterval range)
    {
        VoxelHit? result = null;
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            if ((occupancy & (1UL << SpatialBlock64.Index(x, y, z))) == 0)
                continue;
            var a = Slab(min.X + x, ray.Origin.X, ray.Direction.X);
            var b = Slab(min.Y + y, ray.Origin.Y, ray.Direction.Y);
            var c = Slab(min.Z + z, ray.Origin.Z, ray.Direction.Z);
            double enter = Math.Max(range.Enter, Math.Max(a.Enter, Math.Max(b.Enter, c.Enter)));
            double exit = Math.Min(range.Exit, Math.Min(a.Exit, Math.Min(b.Exit, c.Exit)));
            if (enter < exit && (result is null || enter < result.Value.Interval.Enter))
                result = new VoxelHit(new VoxelCell(x, y, z), new RayInterval(enter, exit));
        }
        return result;

        static RayInterval Slab(long lo, double o, double d)
        {
            if (d == 0)
                return o >= lo && o < lo + 1 ? new RayInterval(double.NegativeInfinity, double.PositiveInfinity)
                    : new RayInterval(double.PositiveInfinity, double.NegativeInfinity);
            return d > 0 ? new RayInterval((lo - o) / d, (lo + 1 - o) / d) : new RayInterval((lo + 1 - o) / d, (lo - o) / d);
        }
    }
}
