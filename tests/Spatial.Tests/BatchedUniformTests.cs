using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal static class BatchedUniformTests
{
    public static void ChronologicalOracle()
    {
        var lattice = new DomainLattice(4, 4, 4, 4);
        foreach (var layout in Enum.GetValues<UniformLayout>())
        {
            var eager = new UniformBrickGrid(lattice, layout);
            var run = new UniformTerminalRuns(lattice, layout);
            var grouped = new BatchedUniformBrickGrid(lattice, layout);
            var cold = new BatchedUniformBrickGrid(lattice, layout, reuseScratch: false, maskSummaries: true);
            var random = new Random(17_720);
            var cells = new CoverageKind[32, 16, 16];
            var history = new List<(UniformSnapshot Eager, UniformSnapshot Run, UniformSnapshot Group, UniformSnapshot Cold, CoverageKind[,,] Cells)>();
            for (int version = 0; version < 22; version++)
            {
                int count = version % 4 == 0 ? 1 : 30;
                var resident = grouped.Published;
                var tile = new GridPoint(-1, 0, 1);
                for (int i = 0; i < count; i++)
                {
                    var cell = i < 4 ? tile : new GridPoint(random.Next(-16, 16), random.Next(0, 16), random.Next(0, 16));
                    int depth = random.Next(5);
                    var kind = (CoverageKind)random.Next(3);
                    if (i % 5 == 0)
                    {
                        var brick = new GridPoint(cell.X >> 2, cell.Y >> 2, cell.Z >> 2);
                        ulong mask = unchecked((ulong)random.NextInt64() * 3);
                        eager.SetBrick(brick, new(mask));
                        run.SetBrick(brick, new(mask));
                        grouped.SetBrick(brick, new(mask));
                        cold.SetBrick(brick, new(mask));
                        for (int x = 0; x < 4; x++)
                        for (int y = 0; y < 4; y++)
                        for (int z = 0; z < 4; z++)
                        {
                            int bit = x % 2 + 2 * (y % 2) + 4 * (z % 2) + 8 * (x / 2) + 16 * (y / 2) + 32 * (z / 2);
                            cells[(int)brick.X * 4 + 16 + x, (int)brick.Y * 4 + y, (int)brick.Z * 4 + z] =
                                (mask & (1UL << bit)) != 0 ? CoverageKind.Full : CoverageKind.Empty;
                        }
                    }
                    else if (i % 5 == 1)
                    {
                        bool solid = kind == CoverageKind.Full;
                        if (At(cells, cell) == CoverageKind.Unavailable)
                        {
                            int authored = (int)grouped.Pending.Authored;
                            Check.Throws<InvalidOperationException>(() => eager.SetCell(cell, solid));
                            Check.Throws<InvalidOperationException>(() => run.SetCell(cell, solid));
                            Check.Throws<InvalidOperationException>(() => grouped.SetCell(cell, solid));
                            Check.Throws<InvalidOperationException>(() => cold.SetCell(cell, solid));
                            Check.Equal(authored, (int)grouped.Pending.Authored);
                        }
                        else
                        {
                            eager.SetCell(cell, solid);
                            run.SetCell(cell, solid);
                            grouped.SetCell(cell, solid);
                            cold.SetCell(cell, solid);
                            cells[(int)cell.X + 16, (int)cell.Y, (int)cell.Z] = solid ? CoverageKind.Full : CoverageKind.Empty;
                        }
                    }
                    else
                    {
                        var address = lattice.ResolveFinest(cell, depth);
                        eager.SetRegion(address, kind);
                        run.SetRegion(address, kind);
                        grouped.SetRegion(address, kind);
                        cold.SetRegion(address, kind);
                        var bounds = lattice.GetFinestBounds(address);
                        for (int x = (int)bounds.Min.X; x < bounds.Max.X; x++)
                        for (int y = (int)bounds.Min.Y; y < bounds.Max.Y; y++)
                        for (int z = (int)bounds.Min.Z; z < bounds.Max.Z; z++)
                            cells[x + 16, y, z] = kind;
                    }
                    Check.Equal(Point(At(cells, cell)), grouped.GetStagedCell(cell));
                    Check.Equal(Point(At(cells, cell)), run.GetStagedCell(cell));
                    Check.Equal(resident, grouped.Published);
                }
                history.Add((eager.Publish(), run.Publish(), grouped.Publish(), cold.Publish(), (CoverageKind[,,])cells.Clone()));
                if (history.Count > (version < 8 ? 2 : 8))
                    history.RemoveAt(0);
                foreach (var frame in history)
                {
                    var (published, runs, batch, transient, oracle) = frame;
                    BigInteger occupied = 0, unknown = 0;
                    var bounds = BrickCoordinates.EmptyBounds;
                    for (int x = -16; x < 16; x++)
                    for (int y = 0; y < 16; y++)
                    for (int z = 0; z < 16; z++)
                    {
                        var cell = new GridPoint(x, y, z);
                        var state = At(oracle, cell);
                        if (state != CoverageKind.Empty)
                            bounds = BrickCoordinates.Union(bounds, TreeCoordinates.Box(cell, 1));
                        occupied += state == CoverageKind.Full ? 1 : 0;
                        unknown += state == CoverageKind.Unavailable ? 1 : 0;
                        Check.Equal(Point(state), batch.GetCell(cell));
                        Check.Equal(Point(state), runs.GetCell(cell));
                        Check.Equal(Point(state), transient.GetCell(cell));
                    }
                    foreach (var snapshot in new[] { published, runs, batch, transient })
                    {
                        Check.Equal(occupied, snapshot.OccupiedCells);
                        Check.Equal(unknown, snapshot.UnavailableCells);
                        Check.Equal(bounds, snapshot.Bounds);
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        int y = random.Next(16), z = random.Next(16);
                        var address = lattice.ResolveFinest(new GridPoint(random.Next(-16, 16), y, z), i % 5);
                        var ray = new VoxelRay(new(-17, y + .5, z + .5), new(1, 0, 0), 34);
                        foreach (var snapshot in new[] { runs, batch, transient })
                        {
                            Check.Equal(OracleRegion(oracle, lattice.GetFinestBounds(address)), snapshot.Classify(address));
                            Check.Equal(OracleRay(oracle, y, z, RayQuery.Closest), snapshot.Query(ray, RayQuery.Closest));
                            Check.Equal(OracleRay(oracle, y, z, RayQuery.Any), snapshot.Query(ray, RayQuery.Any));
                            foreach (int budget in new[] { 0, 3, 20, int.MaxValue })
                            {
                                Check.Equal(published.Classify(address, i % 5, budget), snapshot.Classify(address, i % 5, budget));
                                Check.Equal(published.Query(ray, RayQuery.Closest, i % 5, budget), snapshot.Query(ray, RayQuery.Closest, i % 5, budget));
                                Check.Equal(published.Query(ray, RayQuery.Any, i % 5, budget), snapshot.Query(ray, RayQuery.Any, i % 5, budget));
                            }
                        }
                    }
                }
            }
        }
    }

    public static void LocalReconstruction()
    {
        var random = new Random(17_721);
        for (int i = 0; i < 1280; i++)
        {
            ulong occupied = i < 64 ? 1UL << i : unchecked((ulong)random.NextInt64() * 3);
            ulong unavailable = i < 64 ? 0 : unchecked((ulong)random.NextInt64() * 5) & ~occupied;
            var terminal = new UniformTerminal(occupied, unavailable);
            Check.Equal(terminal.Summarize(), BatchedUniformBrickGrid.MaskSummary(terminal));
        }
        var lattice = new DomainLattice(7, 7, 7, 7);
        var root = new CellAddress(default, default, 0);
        foreach (var layout in Enum.GetValues<UniformLayout>())
        {
            var eager = new UniformBrickGrid(lattice, layout);
            var runs = new UniformTerminalRuns(lattice, layout);
            var group = new BatchedUniformBrickGrid(lattice, layout);
            var explicitTree = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, incremental: true);
            eager.SetRegion(root, CoverageKind.Full);
            group.SetRegion(root, CoverageKind.Full);
            runs.SetRegion(root, CoverageKind.Full);
            eager.Publish();
            group.Publish();
            runs.Publish();
            for (int z = 0; z < 32; z++)
            for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                explicitTree.SetBrick(new GridPoint(x, y, z), new(ulong.MaxValue));
            explicitTree.Publish();
            for (int x = 0; x < 64; x++)
            {
                var cell = new GridPoint(x, 0, 0);
                group.SetCell(cell, false);
                runs.SetCell(cell, false);
                eager.SetCell(cell, false);
                explicitTree.SetCell(cell, false);
            }
            var snapshot = group.Publish();
            var original = eager.Publish();
            var ablation = runs.Publish();
            var replay = explicitTree.Publish();
            var ray = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 130);
            Check.Equal(TreeRayTraversal.Query(replay, ray, RayQuery.Closest), snapshot.Query(ray, RayQuery.Closest));
            Check.Equal(original.Query(ray, RayQuery.Closest), ablation.Query(ray, RayQuery.Closest));
            Check.Equal(64L, group.LastBatch.Authored);
            Check.Equal(16L, group.LastBatch.DirtyTerminals);
            Check.Equal(16L, runs.LastBatch.Writes);
            Check.Equal(true, original.Publication.BranchesWritten > ablation.Publication.BranchesWritten);
            Check.Equal(true, ablation.Publication.BranchesWritten > snapshot.Publication.BranchesWritten);
            Check.Equal(group.LastBatch.DirtyBranches, snapshot.Publication.BranchesWritten);
            var account = new UniformAccounting();
            snapshot.Account(account);
            var old = new UniformAccounting();
            original.Account(old);
            Check.Equal(old.AccountedBytes, account.AccountedBytes);
            var half = ((UniformBranch)snapshot.Root(default).Data!).Child(0);
            var child = ((UniformBranch)half.Data!).Child(1);
            Check.Equal(true, child.Data is not null);
            group.SetCell(new GridPoint(0, 0, 0), true);
            var localized = group.Publish();
            var updatedHalf = ((UniformBranch)localized.Root(default).Data!).Child(0);
            Check.Equal(child, ((UniformBranch)updatedHalf.Data!).Child(1));
            Check.Equal(PointOccupancy.Empty, snapshot.GetCell(default));
            Check.Equal(PointOccupancy.Occupied, localized.GetCell(default));
        }

        var a = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay);
        var b = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay);
        ulong checker = 0;
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            if ((x + y + z) % 2 == 0)
                checker |= 1UL << SpatialBlock64.Index(x, y, z);
        for (int z = 0; z < 16; z++)
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
            if ((x + y + z) % 2 == 0)
                a.SetCell(new GridPoint(x, y, z), true);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            b.SetBrick(new GridPoint(x, y, z), new(checker));
        Check.Equal(a.Publish().OccupiedCells, b.Publish().OccupiedCells);
        Check.Equal(64L, a.LastBatch.Writes.TerminalsWritten);
        Check.Equal(a.LastBatch.Writes, b.LastBatch.Writes);
    }

    public static void WideIdentityAndLifetime()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay);
        var root = new CellAddress(new GridPoint(-1, 0, 0), default, 0);
        var point = new GridPoint(-1, 0, 0);
        writer.SetRegion(root, CoverageKind.Full);
        var solid = writer.Publish();
        Check.Equal(BigInteger.One << 90, solid.OccupiedCells);
        writer.SetCell(point, false);
        var carved = writer.Publish();
        Check.Equal((BigInteger.One << 90) - 1, carved.OccupiedCells);
        Check.Equal(28L, writer.LastBatch.Writes.BranchesWritten);
        writer.SetCell(point, true);
        writer.SetCell(point, false);
        Check.Equal(carved, writer.Publish());
        Check.Equal(1L, writer.LastBatch.RestoredTerminals);
        Check.Equal(0, writer.LastBatch.RootsChanged);
        Check.Equal(0L, writer.LastBatch.Writes.BranchesWritten);
        writer.SetRegion(root, CoverageKind.Full);
        writer.SetCell(point, false);
        Check.Equal(carved, writer.Publish());
        Check.Equal(PointOccupancy.Occupied, solid.GetCell(point));
        writer.SetRegion(root, CoverageKind.Unavailable);
        Check.Throws<InvalidOperationException>(() => writer.SetCell(point, true));
        Check.Throws<ArgumentOutOfRangeException>(() => writer.SetRegion(root with { Depth = 31 }, CoverageKind.Empty));
        Check.Equal(PointOccupancy.Nonresident, writer.GetStagedCell(point));
        writer.SetRegion(lattice.ResolveFinest(point, 29), CoverageKind.Full);
        var partial = writer.Publish();
        Check.Equal((BigInteger.One << 90) - 8, partial.UnavailableCells);
        Check.Equal(new BigInteger(8), partial.OccupiedCells);
        writer.SetRegion(root, CoverageKind.Empty);
        var empty = writer.Publish();
        Check.Equal(0, empty.RootCount);
        Check.Equal(empty, writer.Publish());
        Check.Equal(0L, writer.LastBatch.Authored);
        writer.SetRegion(root, CoverageKind.Full);
        Check.Equal(solid.OccupiedCells, writer.Publish().OccupiedCells);

        var (owner, retired) = RetiredBacking();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check.Equal(false, retired.IsAlive);
        Check.Equal(true, owner.ScratchBytes > 0);
        GC.KeepAlive(owner);
        var oversized = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay);
        for (int i = 0; i < 512; i++)
            oversized.SetCell(new GridPoint((long)i << 30, 0, 0), true);
        oversized.Publish();
        Check.Equal(0L, oversized.ScratchBytes);
        Check.Equal(true, oversized.LastBatch.PeakScratchBytes > 1024 * 80);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (BatchedUniformBrickGrid Owner, WeakReference Retired) RetiredBacking()
    {
        var writer = new BatchedUniformBrickGrid(new DomainLattice(6, 6, 6, 6), UniformLayout.Overlay);
        writer.SetCell(default, true);
        var first = writer.Publish();
        var weak = new WeakReference(first.Root(default).Data!);
        writer.SetRegion(new CellAddress(default, default, 0), CoverageKind.Empty);
        writer.Publish();
        return (writer, weak);
    }

    public static void OptionalAggregates()
    {
        var lattice = new DomainLattice(6, 6, 6, 6);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay);
        Check.Throws<ArgumentException>(() => new AggregateMaintenance(writer, AggregatePolicy.Eager, AggregateIdentity.Backing, 1024));
        var session = new AggregateMaintenance(writer, AggregatePolicy.Batched, AggregateIdentity.Backing, 1024);
        var root = new CellAddress(default, default, 0);
        var first = lattice.ResolveFinest(default, 6);
        session.SetRegion(root, CoverageKind.Full);
        session.SetRegion(first, CoverageKind.Empty);
        var held = session.Publish(out var stage, out var publish);
        Check.Equal(1L, stage.DirtyWrites);
        Check.Equal(true, publish.Computations > 0);
        var expected = session.Reader.Read(held, root, AggregateKind.Moments, out _);
        session.SetRegion(first, CoverageKind.Full);
        session.SetRegion(first, CoverageKind.Empty);
        var later = session.Publish(out stage, out publish);
        Check.Equal(held, later);
        Check.Equal(default, publish);
        Check.Equal(expected, session.Reader.Read(later, root, AggregateKind.Moments, out var read));
        Check.Equal(1L, read.Hits);
        session.SetRegion(first, CoverageKind.Unavailable);
        var updated = session.Publish(out _, out _);
        Check.Equal(UInt128.One, session.Reader.Read(updated, root, AggregateKind.Moments, out _).Unavailable);
        Check.Equal(expected, session.Reader.Read(held, root, AggregateKind.Moments, out _));
    }

    private static CoverageKind At(CoverageKind[,,] cells, GridPoint cell) => cells[(int)cell.X + 16, (int)cell.Y, (int)cell.Z];

    private static PointOccupancy Point(CoverageKind kind) => kind switch
    {
        CoverageKind.Full => PointOccupancy.Occupied,
        CoverageKind.Unavailable => PointOccupancy.Nonresident,
        _ => PointOccupancy.Empty
    };

    private static RegionResult OracleRegion(CoverageKind[,,] cells, GridBounds bounds)
    {
        bool full = false, empty = false;
        for (long x = bounds.Min.X; x < bounds.Max.X; x++)
        for (long y = bounds.Min.Y; y < bounds.Max.Y; y++)
        for (long z = bounds.Min.Z; z < bounds.Max.Z; z++)
        {
            var state = At(cells, new GridPoint(x, y, z));
            if (state == CoverageKind.Unavailable)
                return new(RegionOccupancy.Unresolved, QueryStop.Nonresident);
            full |= state == CoverageKind.Full;
            empty |= state == CoverageKind.Empty;
        }
        return new(full ? empty ? RegionOccupancy.Mixed : RegionOccupancy.Full : RegionOccupancy.Empty, QueryStop.Complete);
    }

    private static BrickRayResult OracleRay(CoverageKind[,,] cells, int y, int z, RayQuery query)
    {
        bool unknown = false;
        for (int x = -16; x < 16; x++)
        {
            var cell = new GridPoint(x, y, z);
            var state = At(cells, cell);
            unknown |= state == CoverageKind.Unavailable;
            if (state != CoverageKind.Full)
                continue;
            if (query == RayQuery.Any)
                return new(RayProof.Hit, QueryStop.Complete);
            return new(unknown ? RayProof.Unresolved : RayProof.Hit, unknown ? QueryStop.Nonresident : QueryStop.Complete,
                new WorldVoxelHit(cell, new RayInterval(x + 17, x + 18)));
        }
        return unknown ? new(RayProof.Unresolved, QueryStop.Nonresident) : new(RayProof.Miss, QueryStop.Complete);
    }
}
