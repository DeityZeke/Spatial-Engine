using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab;

internal static class NativePartitionTests
{
    public static void Publication()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        Check.Throws<ArgumentOutOfRangeException>(() => new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, directory: RootDirectoryMode.Spatial256));
        foreach (var mode in new[] { RootDirectoryMode.Hash64, RootDirectoryMode.Hash256 })
        {
            var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true,
                backing: UniformBacking.PackedTerminals, directPoints: true, directory: mode);
            var empty = writer.Published;
            Check.Equal(0, empty.RootCount);
            Check.Equal(0, empty.PartitionedRoots!.Nonempty);
            Check.Equal(BrickCoordinates.EmptyBounds, empty.Bounds);

            GridPoint main = new(-2, 0, 0);
            int partition = RootPartitioning.Index(main, mode);
            var other = Enumerable.Range(1, 4096).Select(x => new GridPoint(x, 0, 0)).First(key => RootPartitioning.Index(key, mode) == partition);
            var separate = new GridPoint(20, 3, 1);
            while (RootPartitioning.Index(separate, mode) == partition) separate = separate with { X = separate.X + 1 };
            var a = new CellAddress(main, default, 0);
            var b = new CellAddress(other, default, 0);
            var c = new CellAddress(separate, default, 0);
            var corner = TreeCoordinates.RootMin(main, 7);
            var hole = corner with { X = corner.X + 1 };
            var stable = TreeCoordinates.RootMin(other, 7);
            writer.SetRegion(a, CoverageKind.Full);
            writer.SetCell(stable, true);
            writer.SetRegion(c, CoverageKind.Unavailable);
            var initial = writer.Publish();
            Check.Equal(3, initial.RootCount);
            Check.Equal(2, initial.PartitionedRoots!.Nonempty);
            Check.Equal(2, initial.Publication.Directory.PartitionsChanged);
            var localIdentity = initial.PartitionedRoots.PartitionIdentity(main);
            var separateIdentity = initial.PartitionedRoots.PartitionIdentity(separate);
            Check.Equal(true, ReferenceEquals(localIdentity, initial.PartitionedRoots.PartitionIdentity(other)));

            var cache = new AggregateReader(AggregateIdentity.Backing, 1024);
            var absolute = new AggregateReader(AggregateIdentity.Snapshot, 1024);
            var known = cache.Read(new(initial), b, AggregateKind.Moments, out _);
            absolute.Read(new(initial), b, AggregateKind.Moments, out _);
            writer.SetRegion(a, CoverageKind.Empty);
            writer.SetRegion(a, CoverageKind.Full);
            Check.Equal(true, ReferenceEquals(initial, writer.Publish()));

            writer.SetCell(hole, false);
            var carved = writer.Publish();
            Check.Equal(PointOccupancy.Occupied, initial.GetCell(hole));
            Check.Equal(PointOccupancy.Empty, carved.GetCell(hole));
            Check.Equal(false, ReferenceEquals(localIdentity, carved.PartitionedRoots!.PartitionIdentity(main)));
            Check.Equal(true, ReferenceEquals(separateIdentity, carved.PartitionedRoots.PartitionIdentity(separate)));
            Check.Equal(true, ReferenceEquals(initial.Root(other).Data, carved.Root(other).Data));
            Check.Equal(1, carved.Publication.Directory.PartitionsChanged);
            Check.Equal(1, carved.Publication.Directory.PartitionsShared);
            Check.Equal(2, carved.Publication.DirectoryEntriesCopied);
            Check.Equal(0, carved.Publication.Directory.PartitionRootsScanned);
            Check.Equal(known, cache.Read(new(carved), b, AggregateKind.Moments, out var reused));
            Check.Equal(1L, reused.Hits);
            Check.Equal(known, absolute.Read(new(carved), b, AggregateKind.Moments, out var refreshed));
            Check.Equal(1L, refreshed.Misses);

            writer.SetRegion(a, CoverageKind.Empty);
            writer.SetRegion(b, CoverageKind.Empty);
            var retired = writer.Publish();
            Check.Equal(2, retired.Publication.RootsRetired);
            Check.Equal(1, retired.Publication.Directory.PartitionsChanged);
            Check.Equal<object?>(null, retired.PartitionedRoots!.PartitionIdentity(main));
            Check.Equal(1, retired.PartitionedRoots.Nonempty);
            Check.Equal(0, retired.Publication.Directory.PartitionRootsScanned);
            Check.Equal(TreeCoordinates.Box(TreeCoordinates.RootMin(separate, 7), 128), retired.Bounds);
            Check.Equal(new BigInteger(128 * 128 * 128), retired.UnavailableCells);
            writer.SetRegion(b, CoverageKind.Full);
            writer.SetRegion(b, CoverageKind.Empty);
            Check.Equal(true, ReferenceEquals(retired, writer.Publish()));
            writer.SetRegion(b, CoverageKind.Full);
            var reinserted = writer.Publish();
            Check.Equal(1, reinserted.Publication.RootsInserted);
            Check.Equal(PointOccupancy.Occupied, reinserted.GetCell(stable));
            Check.Equal(PointOccupancy.Empty, retired.GetCell(stable));

            var account = new UniformAccounting();
            carved.Account(account);
            long current = account.AccountedBytes;
            initial.Account(account);
            Check.Equal(true, account.AccountedBytes > current);
            long retained = account.AccountedBytes;
            initial.Account(account);
            Check.Equal(retained, account.AccountedBytes);
        }
    }

    public static void Readers()
    {
        var lattice = new DomainLattice(3, 3, 3, 3);
        var controls = new[] { new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true),
            new BatchedUniformBrickGrid(lattice, UniformLayout.Split, directory: RootDirectoryMode.Hash64),
            new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true,
                backing: UniformBacking.PackedTerminals, directPoints: true, directory: RootDirectoryMode.Hash256),
            new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, backing: UniformBacking.CompactBranches, directory: RootDirectoryMode.Hash64) };
        var world = new GridBounds(new(-8, -8, -8), new(8, 8, 8));
        var dense = new PointOccupancy[16, 16, 16];
        var history = new Queue<(UniformSnapshot[] Views, PointOccupancy[,,] Oracle)>();
        var random = new Random(1142026);
        for (int frame = 0; frame < 32; frame++)
        {
            for (int i = 0; i < 31; i++)
            {
                GridPoint point = new(random.Next(-8, 8), random.Next(-8, 8), random.Next(-8, 8));
                var address = lattice.ResolveFinest(point, i % 4);
                var state = (CoverageKind)random.Next(3);
                foreach (var writer in controls)
                    writer.SetRegion(address, state);
                var value = state == CoverageKind.Empty ? PointOccupancy.Empty
                    : state == CoverageKind.Full ? PointOccupancy.Occupied : PointOccupancy.Nonresident;
                foreach (var cell in Cells(lattice.GetFinestBounds(address)))
                    dense[(int)cell.X + 8, (int)cell.Y + 8, (int)cell.Z + 8] = value;
            }

            var views = controls.Select(writer => writer.Publish()).ToArray();
            history.Enqueue((views, (PointOccupancy[,,])dense.Clone()));
            var old = history.Peek();
            Verify(views, dense, frame);
            if (frame >= 8) Verify(old.Views, old.Oracle, frame + 2);
            if (history.Count > 16) history.Dequeue();
        }

        void Verify(UniformSnapshot[] views, PointOccupancy[,,] oracle, int frame)
        {
            var solid = Cells(world).Where(cell => At(cell) == PointOccupancy.Occupied).ToArray();
            var unknown = Cells(world).Where(cell => At(cell) == PointOccupancy.Nonresident).ToArray();
            var actualBounds = BrickCoordinates.EmptyBounds;
            foreach (var cell in solid.Concat(unknown))
                actualBounds = BrickCoordinates.Union(actualBounds, TreeCoordinates.Box(cell, 1));
            var query = new GridPoint(frame % 9 - 4, frame % 7 - 3, frame % 5 - 2);
            var best = solid.OrderBy(p => Distance(p, query)).ThenBy(p => p.X).ThenBy(p => p.Y).ThenBy(p => p.Z).FirstOrDefault();
            bool relevant = unknown.Any(p => solid.Length == 0 || Distance(p, query) <= Distance(best, query));
            var ray = new VoxelRay(new(-9, query.Y + .5, query.Z + .5), new(1, 0, 0), 18);
            var rayStates = Enumerable.Range(-8, 16).Select(x => At(new(x, query.Y, query.Z))).ToArray();
            int firstHit = Array.IndexOf(rayStates, PointOccupancy.Occupied);
            int firstUnknown = Array.IndexOf(rayStates, PointOccupancy.Nonresident);
            var scope = lattice.ResolveFinest(query, 2);
            foreach (var snapshot in views)
            {
                Check.Equal(actualBounds, snapshot.Bounds);
                Check.Equal(new BigInteger(solid.Length), snapshot.OccupiedCells);
                Check.Equal(new BigInteger(unknown.Length), snapshot.UnavailableCells);
                foreach (var cell in Cells(world))
                    Check.Equal(At(cell), snapshot.GetCell(cell));

                var closest = snapshot.Query(ray, RayQuery.Closest);
                if (firstUnknown >= 0 && (firstHit < 0 || firstUnknown < firstHit))
                    Check.Equal(RayProof.Unresolved, closest.Proof);
                else if (firstHit >= 0)
                {
                    Check.Equal(RayProof.Hit, closest.Proof);
                    Check.Equal(new GridPoint(firstHit - 8, query.Y, query.Z), closest.Candidate!.Value.Cell);
                }
                else Check.Equal(RayProof.Miss, closest.Proof);
                foreach (int cap in new[] { 0, 2, 3 })
                foreach (int work in new[] { 0, 3, int.MaxValue })
                {
                    Check.Equal(views[0].Classify(scope, cap, work), snapshot.Classify(scope, cap, work));
                    Check.Equal(views[0].Query(ray, RayQuery.Closest, cap, work), snapshot.Query(ray, RayQuery.Closest, cap, work));
                    Check.Equal(views[0].Query(ray, RayQuery.Any, cap, work), snapshot.Query(ray, RayQuery.Any, cap, work));
                }

                foreach (var rootStrategy in Enum.GetValues<RegionRoots>())
                {
                    var buffer = new GridPoint[solid.Length];
                    var visitor = new RegionCells(buffer);
                    var region = snapshot.ReadRegion(world, ref visitor, default(RegionBox), roots: rootStrategy);
                    Check.Equal(new RegionReadResult(RegionStop.Complete, unknown.Length != 0), region);
                    Check.Equal(solid.Length, visitor.Written);
                    Check.Equal(true, solid.ToHashSet().SetEquals(buffer));
                }
                if (solid.Length >= 2)
                {
                    Span<GridPoint> output = new GridPoint[1];
                    var bounded = new RegionCells(output);
                    Check.Equal(RegionStop.OutputCapacity, snapshot.ReadRegion(world, ref bounded, default(RegionBox)).Stop);
                    var any = new RegionAny();
                    Check.Equal(RegionStop.CallerStopped, snapshot.ReadRegion(world, ref any, default(RegionBox)).Stop);
                }
                var proof = snapshot.FindNearestOccupied(query, out var nearest);
                Check.Equal(new DistanceReadResult(DistanceStop.Complete, relevant), proof);
                Check.Equal<GridPoint?>(solid.Length == 0 ? null : best, nearest.Cell);
                if (snapshot.RootCount > 0)
                    Check.Equal(DistanceStop.WorkBudget, snapshot.FindNearestOccupied(query, out _, maxWork: 0).Stop);
            }

            PointOccupancy At(GridPoint cell) => oracle[(int)cell.X + 8, (int)cell.Y + 8, (int)cell.Z + 8];
        }
    }

    public static void WideAndConcurrent()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, maskSummaries: true,
            backing: UniformBacking.PackedTerminals, directPoints: true, directory: RootDirectoryMode.Hash256);
        var root = new CellAddress(default, default, 0);
        var neighbor = new CellAddress(new(-1, 0, 0), default, 0);
        var unavailable = new CellAddress(new(1, 0, 0), default, 0);
        var near = new GridPoint(61, 61, 61);
        var box = TreeCoordinates.Box(new(60, 60, 60), 4);
        var ray = new VoxelRay(new(61.5, 61.5, 61.5), new(1, 0, 0), 3);
        writer.SetRegion(root, CoverageKind.Full);
        writer.SetRegion(neighbor, CoverageKind.Full);
        writer.SetRegion(unavailable, CoverageKind.Unavailable);
        var initial = writer.Publish();
        var volume = BigInteger.One << 90;
        Check.Equal(volume * 2, initial.OccupiedCells);
        Check.Equal(volume, initial.UnavailableCells);
        Check.Equal(volume * 3, initial.RepresentedCells);

        const int readers = 3;
        using var barrier = new Barrier(readers + 1);
        var threads = Enumerable.Range(0, readers).Select(_ => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait();
            var history = new Queue<UniformSnapshot>();
            for (int i = 0; i < 480; i++)
            {
                var view = writer.Published;
                Verify(view);
                history.Enqueue(view);
                if (history.Count > 8) Verify(history.Dequeue());
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
        barrier.SignalAndWait();
        for (int i = 0; i < 160; i++)
        {
            bool restore = (i & 1) != 0;
            writer.SetCell(near, restore);
            writer.SetRegion(unavailable, restore ? CoverageKind.Unavailable : CoverageKind.Empty);
            var view = writer.Publish();
            Check.Equal(initial.Revision + i + 1, view.Revision);
        }
        Task.WaitAll(threads);
        Verify(initial);
        var (owner, cache, weak) = Release();
        Collect();
        Check.Equal(true, weak.All(item => !item.IsAlive));
        GC.KeepAlive(owner);
        GC.KeepAlive(cache);
        return;

        void Verify(UniformSnapshot view)
        {
            bool full = ((view.Revision - initial.Revision) & 1) == 0;
            Check.Equal(full ? PointOccupancy.Occupied : PointOccupancy.Empty, view.GetCell(near));
            Check.Equal(full ? volume : BigInteger.Zero, view.UnavailableCells);
            Check.Equal(volume * 2 - (full ? 0 : 1), view.OccupiedCells);
            Check.Equal(full ? 3 : 2, view.RootCount);
            var region = new RegionCount();
            Check.Equal(true, view.ReadRegion(box, ref region, default(RegionBox)).IsExact);
            Check.Equal((UInt128)(full ? 64 : 63), region.Cells);
            Check.Equal(near with { X = full ? 61 : 62 }, view.Query(ray, RayQuery.Closest).Candidate!.Value.Cell);
            Check.Equal(true, view.FindNearestOccupied(near, out var closest).IsExact);
            Check.Equal(full ? near : near with { X = 60 }, closest.Cell);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (BatchedUniformBrickGrid, AggregateReader, WeakReference[]) Release()
    {
        var lattice = new DomainLattice(5, 5, 5, 5);
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, directory: RootDirectoryMode.Hash64);
        writer.SetCell(new(0, 0, 0), true);
        var old = writer.Publish();
        var root = old.Root(default);
        var branch = (UniformBranch)root.Data!;
        while (branch.Child(0).Data is UniformBranch next) branch = next;
        var parts = old.PartitionedRoots!;
        var cache = new AggregateReader(AggregateIdentity.Backing, 16);
        cache.Read(new(old), new(default, default, 0), AggregateKind.Moments, out _);
        WeakReference[] weak = [new(old), new(parts), new(parts.TableIdentity), new(parts.PartitionIdentity(default)!),
            new(root.Data!), new(branch), new(branch.Child(0).Data!)];
        writer.SetRegion(new(default, default, 0), CoverageKind.Empty);
        writer.Publish();
        Collect();
        Check.Equal(true, weak.All(item => item.IsAlive));
        GC.KeepAlive(old);
        GC.KeepAlive(cache);
        return (writer, cache, weak);
    }

    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    private static long Distance(GridPoint a, GridPoint b)
    {
        long x = a.X - b.X, y = a.Y - b.Y, z = a.Z - b.Z;
        return x * x + y * y + z * z;
    }

    private static IEnumerable<GridPoint> Cells(GridBounds box)
    {
        for (long z = box.Min.Z; z < box.Max.Z; z++)
        for (long y = box.Min.Y; y < box.Max.Y; y++)
        for (long x = box.Min.X; x < box.Max.X; x++)
            yield return new(x, y, z);
    }
}
