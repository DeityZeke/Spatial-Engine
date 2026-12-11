using System.Runtime.CompilerServices;
using SpatialLab;

internal static class CompressedColumnTests
{
    public static void DirectRootPoints()
    {
        foreach (var directory in new[] { RootDirectoryMode.Flat, RootDirectoryMode.Hash256 })
        foreach (var mode in new[] { TreePageMode.ParentCompressed, TreePageMode.ParentCompressedSingle })
        {
            var lattice = new DomainLattice(7, 7, 7, 7);
            var subject = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: mode, directory: directory, directColumnRoots: true);
            var control = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: mode, directory: directory);
            var root = new GridPoint(-1, 0, 0);
            GridPoint[] bricks = [new(-32, 0, 0), new(-31, 1, 0), new(-20, 0, 0), new(-19, 4, 1)];
            foreach (var writer in new[] { subject, control })
            {
                foreach (var brick in bricks)
                    writer.SetBrick(brick, new(1));
                writer.SetNonresident(new(-18, 4, 1));
            }
            var held = subject.Publish();
            var expected = control.Publish();
            Check.Equal(true, held.DirectColumnRoots);
            Check.Equal(true, held.TryGetSibling(root, out var denseRoot));
            Check.Equal(false, denseRoot.HasCompressedPaths);
            Compare(held, expected);
            foreach (var writer in new[] { subject, control })
                foreach (var brick in bricks[1..].Append(new GridPoint(-18, 4, 1)))
                    writer.SetBrick(brick, default);
            var sparse = subject.Publish();
            Check.Equal(true, sparse.TryGetSibling(root, out var sparseRoot));
            Check.Equal(true, sparseRoot.HasCompressedPaths);
            Compare(sparse, control.Publish());
            Compare(held, expected);

            static void Compare(TreeSnapshot actual, TreeSnapshot expected)
            {
                for (int x = -129; x < 0; x++)
                for (int y = 0; y <= 16; y++)
                    Check.Equal(expected.GetCell(new(x, y, 4)), actual.GetCell(new(x, y, 4)));
                Check.Equal(expected.GetCell(new(-128, 0, 0)), actual.GetCell(new(-128, 0, 0)));
            }
        }
        Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(new(7, 7, 7, 7), TreeLayout.Wide64, directColumnRoots: true));
        Check.Throws<ArgumentOutOfRangeException>(() => new HierarchicalBrickGrid(new(7, 7, 7, 7), (TreeLayout)42));
        Check.Throws<ArgumentOutOfRangeException>(() => new HierarchicalBrickGrid(new(7, 7, 7, 7), TreeLayout.Wide64, pages: (TreePageMode)42));
    }

    public static void RanksAndSpans()
    {
        var lattice = new DomainLattice(11, 11, 11, 11);
        var min = new GridPoint(-512, 0, -512);
        var key = new GridPoint(-1, 0, -1);
        foreach (bool singleton in new[] { false, true })
        {
            var world = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: singleton
                ? TreePageMode.ParentCompressedSingle : TreePageMode.ParentCompressed);
            for (int rank = 0; rank < 64; rank++)
            {
                var brick = TreeCoordinates.ChildMin(min, rank, 7);
                if (rank == 63)
                    world.SetNonresident(brick);
                else
                    world.SetBrick(brick, new(1));
                if (rank == 17)
                {
                    world.SetBrick(brick with { Y = brick.Y + 2 }, new(3));
                    world.SetBrick(brick with { Y = brick.Y + 3 }, new(ulong.MaxValue));
                }
            }

            var initial = world.Publish();
            var columns = GetColumns(initial);
            Check.Equal(64, columns.Presence.Length);
            Check.Equal(64, columns.Full.Length);
            Check.Equal(0, columns.CountPreparedMasks(true) - 64);
            for (int rank = 0; rank < 64; rank++)
            {
                Check.Equal(1UL, columns.Presence[rank]);
                Check.Equal(0UL, columns.Full[rank]);
                Check.Equal(true, columns.TryReadPath(rank, out var slot));
                var prefix = PathPrefix.Decode(slot);
                int length = rank == 17 ? 4 : 7;
                if (prefix.Length != length)
                    throw new InvalidOperationException($"Rank {rank} has prefix length {prefix.Length}, expected {length}.");
                if (rank == 17)
                {
                    var endpoint = (ParentColumns)slot.Children;
                    Check.Equal(1, endpoint.Count);
                    Check.Equal(2, System.Numerics.BitOperations.PopCount(endpoint.Presence[0]));
                }
                else
                    Check.Equal(singleton && rank != 63, slot.Children is SingleResidentTerminal);
                var brick = TreeCoordinates.ChildMin(min, rank, 7);
                var expected = rank == 63 ? PointOccupancy.Nonresident : PointOccupancy.Occupied;
                Check.Equal(expected, initial.GetCell(new(brick.X * 4, brick.Y * 4, brick.Z * 4)));
                Check.Equal(PointOccupancy.Empty, initial.GetCell(new(brick.X * 4 + 16, brick.Y * 4, brick.Z * 4)));
            }
            Check.Throws<ArgumentOutOfRangeException>(() => columns.TryReadPath(-1, out _));
            Check.Throws<ArgumentOutOfRangeException>(() => columns.TryReadPath(64, out _));
            Check.Throws<InvalidCastException>(() => new ColumnPathCursor(columns).Terminal(0));

            var first = TreeCoordinates.ChildMin(min, 0, 7);
            columns.TryReadPath(0, out var before);
            var divergent = first with { X = first.X + 64 };
            world.SetBrick(divergent, new(1));
            var split = world.Publish();
            var splitColumns = GetColumns(split);
            Check.Equal(false, splitColumns.TryReadPath(0, out _));
            var fork = (PathColumns)splitColumns.Children[0];
            Check.Equal(true, fork.TryReadPath(0, out var untouched));
            Check.Equal(true, ReferenceEquals(before.Children, untouched.Children));
            Check.Equal(1, split.Publication.Incremental.PathSplits);
            Check.Equal(PointOccupancy.Empty, initial.GetCell(new(divergent.X * 4, divergent.Y * 4, divergent.Z * 4)));
            AssertAccounting(split);

            world.SetBrick(divergent, default);
            var merged = world.Publish();
            GetColumns(merged).TryReadPath(0, out var restored);
            Check.Equal(before, restored);
            Check.Equal(initial.Memory, merged.Memory);
            AssertAccounting(initial);
            AssertAccounting(merged);
            world.SetBrick(first, new(5));
            world.SetBrick(first, new(1));
            var canceled = world.Publish();
            Check.Equal(true, ReferenceEquals(GetColumns(merged), GetColumns(canceled)));
            Check.Equal(0, canceled.Publication.Incremental.BranchGroupsWritten);
            world.SetBrick(first, default);
            var relocated = world.Publish();
            Check.Equal(true, GetColumns(relocated).TryReadPath(16, out var movedRank));
            Check.Equal(4, PathPrefix.Decode(movedRank).Length);
            Check.Equal(true, columns.TryReadPath(17, out _));
            AssertAccounting(relocated);

            PathColumns GetColumns(TreeSnapshot view)
            {
                Check.Equal(true, view.TryGetSibling(key, out var root));
                return (PathColumns)root.Cursor.Branch(0).Children;
            }
        }
    }

    public static void ProofsAndLifetime()
    {
        var lattice = new DomainLattice(19, 19, 19, 19);
        long width = 1L << lattice.MaxDepth;
        var oracle = new LabReference();
        var packed = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentPackedPoints);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentCompressedSingle,
            directory: RootDirectoryMode.Hash256, acceleration: RootAccelerationMode.SpatialMidpoint);
        var unavailable = new GridPoint(-width + 4, 0, 0);
        var target = new GridPoint(3, 0, 0);
        var later = new GridPoint(width + 1, 0, 0);
        oracle.Apply([new(LabEditKind.NonresidentBrick, BrickCoordinates.OfCell(unavailable)),
            new(LabEditKind.Occupy, target), new(LabEditKind.Occupy, later)]);
        foreach (var grid in new[] { writer, packed })
        {
            grid.SetNonresident(BrickCoordinates.OfCell(unavailable));
            grid.SetCell(target, true);
            grid.SetCell(later, true);
            grid.Publish();
        }
        var held = writer.Published;
        var control = packed.Published;
        // Bypass root routing for budget comparisons while keeping the partitioned cursor.
        var sameRoute = new TreeSnapshot(lattice, TreeLayout.Wide64, held.PartitionedSiblings!, held.Revision,
            held.Publication, 0, held.Pages);
        VoxelRay[] rays =
        [
            new(new(-width - .5, .5, .5), new(1, 0, 0), 2 * width + 8),
            new(new(8, .5, .5), new(-1, 0, 0), width + 8),
            new(new(-.5, -.5, .5), new(1, 1, 0), 12),
            new(new(-.5, 4, 0), new(1, 0, 0), 12)
        ];
        var trace = new TreeRayTrace(32, 64, expandUniformAny: false);
        var expectedTrace = new TreeRayTrace(0, 0, expandUniformAny: false);
        foreach (var ray in rays)
        foreach (var query in Enum.GetValues<RayQuery>())
        {
            var exact = oracle.Query(ray, query);
            Check.Equal(exact, TreeRayTraversal.Query(held, ray, query));
            foreach (int cap in Enumerable.Range(0, lattice.MaxDepth + 1))
            foreach (int budget in Enumerable.Range(0, 25).Append(int.MaxValue))
            {
                Check.Equal(TreeRayTraversal.Query(control, ray, query, cap, budget, expectedTrace),
                    TreeRayTraversal.Query(sameRoute, ray, query, cap, budget, trace));
                Check.Equal(expectedTrace.ChildTests, trace.ChildTests);
                Check.Equal(expectedTrace.RootTests, trace.RootTests);
            }
        }

        var regions = new SpatialRegion[64];
        var report = held.Inspect(new GridBounds(new(-width, 0, 0), new(5, 4, 4)), lattice.MaxDepth, false, false, regions, true);
        Check.Equal(false, report.Truncated);
        Check.Equal(2, regions[..report.Count].Count(r => r.Kind == SpatialRegionKind.CompressedPath));
        Check.Equal(1, regions[..report.Count].Count(r => r.Kind == SpatialRegionKind.Nonresident));
        Check.Equal(control.Chains().UnarySteps, held.Chains().UnarySteps);
        Check.Equal(held.Memory.Nodes, held.Chains().PhysicalDescriptors);
        AssertAccounting(held);

        using var start = new Barrier(5);
        var observers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 256; i++)
            {
                Check.Equal(PointOccupancy.Occupied, held.GetCell(target));
                Check.Equal(RayProof.Unresolved, TreeRayTraversal.Query(held, rays[0], RayQuery.Closest).Proof);
            }
        })).ToArray();
        start.SignalAndWait();
        for (int i = 0; i < 32; i++)
        {
            writer.SetCell(target, i % 2 == 1);
            writer.Publish();
        }
        Task.WaitAll(observers);

        var (retiredWorld, endpoint) = Retire(lattice);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check.Equal(false, endpoint.IsAlive);
        Check.Equal(1, retiredWorld.Published.Memory.Roots);
        GC.KeepAlive(retiredWorld);
        Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Octree, pages: TreePageMode.ParentCompressed));
        Check.Throws<ArgumentException>(() => new AggregateView(held));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid, WeakReference) Retire(DomainLattice lattice)
    {
        var world = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentCompressedSingle);
        world.SetCell(default, true);
        var held = world.Publish();
        held.TryGetSibling(default, out var root);
        var endpoint = new WeakReference(root.Cursor.Branch(0).Children);
        world.SetCell(default, false);
        Check.Equal(0, world.Publish().Memory.Roots);
        world.SetCell(default, true);
        world.Publish();
        Check.Equal(PointOccupancy.Occupied, held.GetCell(default));
        return (world, endpoint);
    }

    private static void AssertAccounting(TreeSnapshot snapshot)
    {
        var backing = new SnapshotAccounting();
        snapshot.Account(backing);
        Check.Equal(snapshot.Memory.NodeBytes, backing.NodeBytes);
        Check.Equal(snapshot.Memory.TerminalBytes, backing.TerminalBytes);
    }
}
