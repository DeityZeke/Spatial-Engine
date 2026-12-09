using SpatialLab;

internal static class RootAccelerationTests
{
    private static readonly RootAccelerationMode[] Modes = [RootAccelerationMode.Median, RootAccelerationMode.SpatialMidpoint];

    public static void CompletenessAndOrdering()
    {
        foreach (var mode in Modes)
        {
            var lattice = new DomainLattice(3, 3, 3, 3);
            var spatial = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, acceleration: mode);
            var reference = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64);
            var oracle = new LabReference();
            var keys = new HashSet<GridPoint>();
            var random = new Random(1704);
            for (int i = 0; i < 180; i++)
                keys.Add(new GridPoint(random.Next(-24, 25), random.Next(-2, 3), random.Next(-2, 3)));
            foreach (var x in new[] { -25, -15, -1, 0, 1, 14, 27 })
                keys.Add(new GridPoint(x, 0, 0));
            foreach (var key in keys)
            {
                var cell = new GridPoint(key.X * 8, key.Y * 8 + 2, key.Z * 8 + 2);
                spatial.SetCell(cell, true);
                reference.SetCell(cell, true);
                oracle.Apply([new LabEdit(LabEditKind.Occupy, cell)]);
            }
            var next = spatial.Publish();
            var prior = reference.Publish();
            var index = next.Accelerator!;
            Check.Equal(keys.Count, index.Roots);
            Check.Equal(56, RootAcceleration.DescriptorBytes);
            Check.Equal(keys.Count * 2 - 1, index.Nodes.Length);
            var actual = index.Nodes.ToArray().Where(n => n.Leaf).Select(n => RootAcceleration.Key(n.Bounds.Min, 3));
            Check.Equal(true, keys.SetEquals(actual));

            var trace = new TreeRayTrace(2048, 64);
            var control = new TreeRayTrace(2048, 64);
            foreach (int sign in new[] { -1, 1 })
            {
                var ray = new VoxelRay(new(-256 * sign, 1, 1), new(sign, 0, 0), 512);
                Check.Equal(oracle.Query(ray, RayQuery.Closest), TreeRayTraversal.Query(next, ray, RayQuery.Closest, trace: trace));
                Check.Equal(true, trace.UsedRootIndex);
                var expected = keys.Where(p => p.Y == 0 && p.Z == 0).OrderBy(p => p.X * sign).ToArray();
                var candidates = trace.Steps[..trace.Count].Where(s => s.Kind == TreeStepKind.RootIndexCandidate)
                    .Select(s => RootAcceleration.Key(s.Bounds.Min, 3)).ToArray();
                Check.Equal(true, expected.SequenceEqual(candidates));
                Check.Equal(expected.Length, trace.RootProbes);
                Check.Equal(true, trace.IndexVisits > trace.IndexCandidates);
                Check.Equal(true, trace.SkippedRoots > 0);
            }

            for (int i = 0; i < 240; i++)
            {
                int axis = i % 3, sign = i % 2 == 0 ? 1 : -1;
                double x = random.Next(-230, 231) + i % 4 * .25;
                double lateral = random.Next(-17, 17) + i % 4 * .25;
                var origin = axis == 0 ? new DomainPoint(x, lateral, lateral) : new DomainPoint(lateral, x, lateral);
                var direction = axis == 0 ? new DomainPoint(sign, 0, 0) : axis == 1 ? new DomainPoint(0, sign, 0) : new DomainPoint(0, 0, sign);
                if (i % 7 == 0)
                    direction = new DomainPoint(sign, sign, 0); // Ties and grazing use the reference stepper.
                var ray = new VoxelRay(origin, direction, random.Next(0, 520));
                foreach (var query in Enum.GetValues<RayQuery>())
                {
                    Check.Equal(oracle.Query(ray, query), TreeRayTraversal.Query(next, ray, query));
                    foreach (int cap in new[] { 0, 2, 3 })
                    foreach (int budget in new[] { 0, 3, 14, 50, int.MaxValue })
                    {
                        Check.Equal(TreeRayTraversal.Query(prior, ray, query, cap, budget, control),
                            TreeRayTraversal.Query(next, ray, query, cap, budget, trace));
                        Check.Equal(control.RootTests, trace.RootTests);
                        Check.Equal(control.NodeVisits, trace.NodeVisits);
                        Check.Equal(control.LocalSteps, trace.LocalSteps);
                        if (i % 7 == 0)
                            Check.Equal(false, trace.UsedRootIndex);
                    }
                }
            }
        }
    }

    public static void ExtremeBudgetsAndProofs()
    {
        var lattice = new DomainLattice(2, 2, 2, 2);
        foreach (var mode in Modes)
        foreach (long left in new[] { DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - (1L << 36) })
        {
            const long gap = 1L << 34;
            var world = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true, acceleration: mode);
            var early = new GridPoint(left / 4, 0, 0);
            var late = new GridPoint(left + gap, 0, 0);
            world.SetNonresident(early);
            world.SetCell(late, true);
            var snapshot = world.Publish();
            var ray = new VoxelRay(new(left, .5, .5), new(1, 0, 0), gap + 4);
            var trace = new TreeRayTrace(1, 0);
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: QueryStop.Nonresident),
                TreeRayTraversal.Query(snapshot, ray, RayQuery.Closest, trace: trace));
            Check.Equal(int.MaxValue, trace.RootTests);
            Check.Equal(int.MaxValue - 1, trace.SkippedRoots);
            Check.Equal(1, trace.RootProbes);
            Check.Equal(true, trace.Truncated);
            var reverse = new VoxelRay(new(left + gap + 1, .5, .5), new(-1, 0, 0), gap + 1);
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(late, new RayInterval(0, 1))),
                TreeRayTraversal.Query(snapshot, reverse, RayQuery.Closest));
        }

        var tree = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, compress: true,
            directory: RootDirectoryMode.Hash256, acceleration: RootAccelerationMode.Median);
        var oracle = new LabReference();
        var distant = new GridPoint(40_000_000L, 0, 0);
        tree.SetNonresident(default);
        tree.SetCell(distant, true);
        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, default), new LabEdit(LabEditKind.Occupy, distant)]);
        var far = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), distant.X + 2);
        var published = tree.Publish();
        foreach (var query in Enum.GetValues<RayQuery>())
            Check.Equal(oracle.Query(far, query), TreeRayTraversal.Query(published, far, query));
        int throughEmpty = (int)(distant.X / 4);
        Check.Equal(QueryStop.WorkBudget, TreeRayTraversal.Query(published, far, RayQuery.Closest, maxRegions: throughEmpty).Stop);
        Check.Equal(oracle.Query(far, RayQuery.Closest), TreeRayTraversal.Query(published, far, RayQuery.Closest, maxRegions: throughEmpty + 1));
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident),
            TreeRayTraversal.Query(published, far with { MaxParameter = distant.X + 1 }, RayQuery.Closest, maxRegions: throughEmpty));

        foreach (int axis in new[] { 0, 1, 2 })
        foreach (int sign in new[] { -1, 1 })
        {
            var rotated = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, acceleration: RootAccelerationMode.SpatialMidpoint);
            var dda = new HierarchicalBrickGrid(lattice, TreeLayout.Octree);
            var held = DomainLattice.MaxFinestCoordinateExclusive - 8;
            GridPoint Point(long p, long q, long r) => axis == 0 ? new(p, q, r) : axis == 1 ? new(r, p, q) : new(q, r, p);
            foreach (var cell in new[] { Point(held - 96, 0, 0), Point(held, 12, 0), Point(held - 96, 12, 0) })
            {
                rotated.SetCell(cell, true);
                dda.SetCell(cell, true);
            }
            // This ray crosses the global bounds halfway between two separate occupied root rows.
            var direction = Point(sign, 0, 0);
            var origin = Point(sign > 0 ? held - 96 : held, 8, 0);
            var miss = new VoxelRay(new(origin.X, origin.Y, origin.Z), new(direction.X, direction.Y, direction.Z), 96);
            var count = new TreeRayTrace(16, 4);
            var plain = dda.Publish();
            var indexed = rotated.Publish();
            foreach (int budget in new[] { 0, 23, 24, 25, int.MaxValue })
            {
                Check.Equal(TreeRayTraversal.Query(plain, miss, RayQuery.Closest, maxRegions: budget),
                    TreeRayTraversal.Query(indexed, miss, RayQuery.Closest, maxRegions: budget, trace: count));
                Check.Equal(true, count.UsedRootIndex);
                Check.Equal(0, count.IndexCandidates);
                Check.Equal(0, count.RootProbes);
                Check.Equal(Math.Min(budget, 24), count.RootTests);
            }
        }
    }

    public static void PublicationAndReaders()
    {
        var lattice = new DomainLattice(4, 4, 4, 4);
        foreach (var mode in Modes)
        {
            var world = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels,
                directory: RootDirectoryMode.Hash256, acceleration: mode);
            const int distance = 4096;
            var high = new GridPoint(distance, 0, 0);
            var ray = new VoxelRay(new(-.5, .5, .5), new(1, 0, 0), distance + 8);
            Check.Equal(null, world.Published.Accelerator);
            world.SetCell(high, true);
            world.SetNonresident(default);
            var before = world.Publish();
            var expected = TreeRayTraversal.Query(before, ray, RayQuery.Closest);
            Check.Equal(high, expected.Candidate!.Value.Cell);
            Check.Equal(QueryStop.Nonresident, expected.Stop);

            var trace = new TreePublicationTrace();
            world.Trace = trace;
            world.SetCell(high with { Y = 2 }, true);
            var sameMembership = world.Publish();
            Check.Equal(true, ReferenceEquals(before.Accelerator, sameMembership.Accelerator));
            Check.Equal(0L, trace.RootIndexAllocatedBytes);
            var accounting = new SnapshotAccounting();
            before.Account(accounting);
            sameMembership.Account(accounting);
            Check.Equal(3L * RootAcceleration.DescriptorBytes, accounting.RootIndexBytes);

            var reader = Task.Run(() =>
            {
                for (int i = 0; i < 600; i++)
                    Check.Equal(expected, TreeRayTraversal.Query(before, ray, RayQuery.Closest));
            });
            for (int i = 0; i < 32; i++)
            {
                var brick = new GridPoint(-32 - i, 0, 0);
                world.SetNonresident(brick);
                var added = world.Publish();
                Check.Equal(3, added.Accelerator!.Roots);
                Check.Equal(added.Revision, added.Accelerator.Revision);
                world.SetBrick(brick, default);
                Check.Equal(2, world.Publish().Accelerator!.Roots);
            }
            reader.GetAwaiter().GetResult();
            world.SetNonresident(new(8, 0, 0));
            world.SetBrick(new(8, 0, 0), default);
            var unchanged = world.Published.Accelerator;
            Check.Equal(true, ReferenceEquals(unchanged, world.Publish().Accelerator));
            var latest = world.Published;
            Check.Throws<InvalidOperationException>(() => world.SetCell(default, true));
            Check.Equal(true, ReferenceEquals(latest, world.Publish()));
            world.SetBrick(default, default);
            Check.Equal(1, world.Publish().Accelerator!.Roots);
            world.SetBrick(new(distance / 4, 0, 0), default);
            var empty = world.Publish();
            Check.Equal(null, empty.Accelerator);
            Check.Equal(BrickCoordinates.EmptyBounds, empty.Bounds);
            Check.Equal(expected, TreeRayTraversal.Query(before, ray, RayQuery.Closest));
        }
    }
}
