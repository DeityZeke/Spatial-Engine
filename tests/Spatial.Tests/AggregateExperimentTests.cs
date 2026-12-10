using System.Runtime.CompilerServices;

namespace SpatialLab;

internal static class AggregateExperimentTests
{
    public static void RandomizedPolicies()
    {
        foreach (bool native in new[] { false, true })
        foreach (AggregatePolicy policy in Enum.GetValues<AggregatePolicy>())
        foreach (AggregateIdentity identity in Enum.GetValues<AggregateIdentity>())
        {
            const int depth = 4;
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var session = native ? new AggregateMaintenance(new UniformBrickGrid(lattice, UniformLayout.Overlay), policy, identity, 256)
                : new AggregateMaintenance(new HierarchicalBrickGrid(lattice, TreeLayout.Octree, incremental: true), policy, identity, 256);
            var oracle = new Dictionary<GridPoint, PointOccupancy>();
            var held = new Queue<(AggregateView View, Dictionary<GridPoint, PointOccupancy> Cells)>();
            var random = new Random(291183);
            var repeated = new GridPoint(-1, 0, 0);
            for (int batch = 0; batch < 18; batch++)
            {
                int edits = batch % 2 == 0 ? 1 : 9;
                for (int e = 0; e < edits; e++)
                {
                    var brick = e < 3 ? repeated : new GridPoint(random.Next(-4, 4), random.Next(0, 4), random.Next(0, 4));
                    bool unknown = random.Next(5) == 0;
                    ulong mask = (batch % 3) switch { 0 => 0UL, 1 => ulong.MaxValue, _ => (ulong)random.NextInt64() };
                    if (unknown)
                        session.SetUnavailableBrick(brick);
                    else
                        session.SetBrick(brick, new SpatialBlock64(mask));
                    for (int x = 0; x < 4; x++)
                    for (int y = 0; y < 4; y++)
                    for (int z = 0; z < 4; z++)
                    {
                        int bit = (x % 2) + 2 * (y % 2) + 4 * (z % 2) + 8 * (x / 2) + 16 * (y / 2) + 32 * (z / 2);
                        var cell = new GridPoint(4 * brick.X + x, 4 * brick.Y + y, 4 * brick.Z + z);
                        oracle[cell] = unknown ? PointOccupancy.Nonresident
                            : (mask & (1UL << bit)) == 0 ? PointOccupancy.Empty : PointOccupancy.Occupied;
                    }
                }

                var view = session.Publish(out var stage, out _);
                if (policy is AggregatePolicy.OnDemand or AggregatePolicy.Cached)
                    Check.Equal(default, stage);
                held.Enqueue((view, new Dictionary<GridPoint, PointOccupancy>(oracle)));
                if (held.Count > (batch < 9 ? 2 : 8))
                    held.Dequeue();

                var root = new GridPoint(batch % 2 - 1, 0, 0);
                var origin = new GridPoint(root.X * 16, 0, 0);
                var sub = new GridPoint(origin.X + random.Next(16), random.Next(16), random.Next(16));
                foreach (var (read, expected) in held)
                foreach (var address in new[] { new CellAddress(root, default, 0), lattice.ResolveFinest(sub, 1 + batch % depth) })
                {
                    var bounds = lattice.GetFinestBounds(address);
                    var reference = Scan(bounds, expected);
                    Check.Equal(reference, session.Reader.Read(read, address, AggregateKind.Moments, out _));
                    Check.Equal(reference with { X = 0, Y = 0, Z = 0 }, session.Reader.Read(read, address, AggregateKind.Coverage, out _));
                }
                Check.Equal(oracle.GetValueOrDefault(sub), view.Native?.GetCell(sub) ?? view.Explicit!.GetCell(sub));
            }
        }
    }

    public static void WideCoverage()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var writer = new UniformBrickGrid(lattice, UniformLayout.Overlay);
        var session = new AggregateMaintenance(writer, AggregatePolicy.Eager, AggregateIdentity.Backing, 1024);
        var root = new CellAddress(new GridPoint(-1, 0, 0), default, 0);
        session.SetRegion(root, CoverageKind.Full);
        var solid = session.Publish(out _, out _);
        UInt128 count = UInt128.One << 90;
        UInt128 moment = ((UInt128.One << 30) - 1) * count / 2;
        var expected = new RegionAggregate(count, 0, 0, moment, moment, moment);
        Check.Equal(expected, session.Reader.Read(solid, root, AggregateKind.Moments, out _));
        var corner = new GridPoint(-(1L << 30), 0, 0);
        var odd = lattice.ResolveFinest(corner, 29);
        session.SetRegion(odd, CoverageKind.Unavailable);
        var excavated = session.Publish(out _, out _);
        Check.Equal(new RegionAggregate(0, 8, 0, 0, 0, 0), session.Reader.Read(excavated, odd, AggregateKind.Moments, out _));
        Check.Equal(expected with { Occupied = count - 8, Unavailable = 8, X = moment - 4, Y = moment - 4, Z = moment - 4 },
            session.Reader.Read(excavated, root, AggregateKind.Moments, out _));
        Check.Equal(count - 8, (UInt128)excavated.Native!.OccupiedCells);
        session.SetRegion(odd, CoverageKind.Empty);
        session.SetRegion(odd, CoverageKind.Full);
        var collapsed = session.Publish(out _, out _);
        Check.Equal(expected, session.Reader.Read(collapsed, root, AggregateKind.Moments, out _));
        session.SetRegion(root, CoverageKind.Empty);
        var retired = session.Publish(out _, out _);
        Check.Equal(0, retired.Native!.RootCount);
        Check.Equal(default, session.Reader.Read(retired, root, AggregateKind.Moments, out _));
        Check.Equal(expected, session.Reader.Read(solid, root, AggregateKind.Moments, out _));
        Check.Equal(0L, new AggregateReader(AggregateIdentity.Backing, 0).Storage.Bytes);
    }

    public static void Dependencies()
    {
        var lattice = new DomainLattice(6, 6, 6, 6);
        var writer = new UniformBrickGrid(lattice, UniformLayout.Overlay);
        var root = new CellAddress(default, default, 0);
        var reader = new AggregateReader(AggregateIdentity.Backing, 4096);
        var snapshotReader = new AggregateReader(AggregateIdentity.Snapshot, 4096);
        writer.SetBrick(default, new(1));
        writer.SetBrick(new(12, 0, 0), new(1));
        var first = new AggregateView(writer.Publish());
        reader.Read(first, root, AggregateKind.Moments, out _);
        snapshotReader.Read(first, root, AggregateKind.Moments, out _);
        writer.SetBrick(new(16, 0, 0), new(3));
        var unrelated = new AggregateView(writer.Publish());
        reader.Read(unrelated, root, AggregateKind.Moments, out var work);
        Check.Equal(1L, work.Hits);
        snapshotReader.Read(unrelated, root, AggregateKind.Moments, out work);
        Check.Equal(0L, work.Hits);
        writer.SetBrick(default, new(7));
        var changed = new AggregateView(writer.Publish());
        Check.Equal((UInt128)4, reader.Read(changed, root, AggregateKind.Moments, out work).Occupied);
        Check.Equal(true, work.ChildHits > 0);

        var frame = new ComponentFrame(10, AggregateProvider.Create(3));
        Check.Equal(new ComponentAggregate(4, 0, 52), reader.ReadComponent(changed, default, frame, out work));
        var shifted = frame with { Base = 20, Provider = frame.Provider.ChangeUnrelated() };
        Check.Equal(new ComponentAggregate(4, 0, 92), reader.ReadComponent(changed, default, shifted, out work));
        Check.Equal(0L, work.ComponentComputations);
        Check.Equal(1L, work.RelativeReads);
        var compensated = frame with { Base = 20, Provider = frame.Provider.SetDelta(-7) };
        Check.Equal(new ComponentAggregate(4, 0, 52), reader.ReadComponent(changed, default, compensated, out work));
        Check.Equal(1L, work.ComponentComputations);
        var absolute = frame with { AbsoluteChild = 0, Absolute = -2 };
        Check.Equal(new ComponentAggregate(4, 0, 7), reader.ReadComponent(changed, default, absolute, out _));
        Check.Equal(new ComponentAggregate(4, 0, 17), reader.ReadComponent(changed, default, absolute with { Base = 20 }, out work));
        Check.Equal(1L, work.ComponentComputations);
        Check.Equal(new ComponentAggregate(4, 0, 14), reader.ReadComponent(changed, default, absolute with { Scale = 2 }, out _));
        Check.Equal(new ComponentAggregate(4, 0, 56), reader.ReadComponent(changed, default,
            frame with { Provider = AggregateProvider.Create(4) }, out _));
        Check.Equal(new ComponentAggregate(2, 0, 26), reader.ReadComponent(first, default, frame, out _));

        var tiny = new AggregateReader(AggregateIdentity.Backing, 1);
        var expected = tiny.Read(first, root, AggregateKind.Moments, out _);
        tiny.Read(changed, root, AggregateKind.Moments, out work);
        Check.Equal(true, work.Evictions > 0);
        Check.Equal(expected, tiny.Read(first, root, AggregateKind.Moments, out work));
        Check.Equal(true, work.Computations > 0);
    }

    public static void ConcurrencyAndReclamation()
    {
        var writer = new HierarchicalBrickGrid(new DomainLattice(4, 4, 4, 4), TreeLayout.Octree, incremental: true);
        writer.SetBrick(default, new(5));
        writer.SetNonresident(new(4, 0, 0));
        var view = new AggregateView(writer.Publish());
        var reader = new AggregateReader(AggregateIdentity.Backing, 1024);
        var same = new long[8];
        using var start = new Barrier(same.Length);
        var readers = Enumerable.Range(0, same.Length).Select(i => Task.Factory.StartNew(() =>
        {
            if (!start.SignalAndWait(TimeSpan.FromSeconds(10)))
                throw new InvalidOperationException("Concurrent readers missed the start barrier.");
            Check.Equal((UInt128)2, reader.Read(view, new CellAddress(default, default, 0), AggregateKind.Moments, out var work).Occupied);
            same[i] = work.Computations;
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        Task.WaitAll(readers);
        Check.Equal(1, same.Count(c => c > 0));
        Parallel.For(0, same.Length, i =>
        {
            var root = new GridPoint(i % 2, 0, 0);
            var result = reader.Read(view, new CellAddress(root, default, 0), AggregateKind.Moments, out _);
            Check.Equal(i % 2 == 0 ? (UInt128)2 : 0, result.Occupied);
            Check.Equal(i % 2 == 1 ? (UInt128)64 : 0, result.Unavailable);
        });
        foreach (var identity in Enum.GetValues<AggregateIdentity>())
        {
            var cache = new AggregateReader(identity, 32);
            var (snapshot, backing) = ObserveRetired(cache);
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            Check.Equal(false, snapshot.IsAlive);
            Check.Equal(false, backing.IsAlive);
            GC.KeepAlive(cache);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference Snapshot, WeakReference Backing) ObserveRetired(AggregateReader cache)
    {
        var writer = new UniformBrickGrid(new DomainLattice(4, 4, 4, 4), UniformLayout.Overlay);
        writer.SetBrick(default, new(1));
        var view = new AggregateView(writer.Publish());
        cache.Read(view, new CellAddress(default, default, 0), AggregateKind.Moments, out _);
        writer.SetBrick(default, default);
        writer.Publish();
        return (new WeakReference(view.Snapshot), new WeakReference(view.RootIdentity(default)));
    }

    private static RegionAggregate Scan(GridBounds bounds, Dictionary<GridPoint, PointOccupancy> cells)
    {
        UInt128 occupied = 0, unavailable = 0, x = 0, y = 0, z = 0;
        var tiles = new Dictionary<GridPoint, byte>();
        for (long ix = bounds.Min.X; ix < bounds.Max.X; ix++)
        for (long iy = bounds.Min.Y; iy < bounds.Max.Y; iy++)
        for (long iz = bounds.Min.Z; iz < bounds.Max.Z; iz++)
        {
            var state = cells.GetValueOrDefault(new GridPoint(ix, iy, iz));
            var tile = new GridPoint(ix >> 2, iy >> 2, iz >> 2);
            switch (state)
            {
                case PointOccupancy.Occupied:
                    occupied++;
                    x += (UInt128)(ix - bounds.Min.X);
                    y += (UInt128)(iy - bounds.Min.Y);
                    z += (UInt128)(iz - bounds.Min.Z);
                    tiles[tile] = (byte)(tiles.GetValueOrDefault(tile) | 1);
                    break;
                case PointOccupancy.Empty:
                    tiles[tile] = (byte)(tiles.GetValueOrDefault(tile) | 2);
                    break;
                default:
                    unavailable++;
                    break;
            }
        }
        return new(occupied, unavailable, (uint)tiles.Values.Count(k => k == 3), x, y, z);
    }
}
