using System.Runtime.CompilerServices;
using SpatialLab;

internal static class RootDirectoryTests
{
    public static void SignedExtremesAndSharing()
    {
        var lattice = KickoffFixture.CreateLattice();
        foreach (var mode in Modes())
        {
            var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels, directory: mode);
            long min = DomainLattice.MinFinestCoordinate;
            long max = DomainLattice.MaxFinestCoordinateExclusive;
            var low = new GridPoint(min, -1, -1);
            var sharedMin = new GridPoint(min, 31, 31);
            var high = new GridPoint(max - 1, 4, 4);
            writer.SetCell(low, true);
            writer.SetNonresident(new GridPoint(sharedMin.X / 4, sharedMin.Y / 4, sharedMin.Z / 4));
            writer.SetCell(high, true);
            var first = writer.Publish();
            Check.Equal(min, first.Bounds.Min.X);
            Check.Equal(max, first.Bounds.Max.X);
            Check.Equal(3, first.Memory.Roots);
            Check.Equal(1, first.Memory.NonresidentBricks);
            Check.Equal(PointOccupancy.Nonresident, first.GetCell(sharedMin));

            writer.SetCell(low, false);
            writer.SetCell(high, false);
            var gaps = writer.Publish();
            Check.Equal(min, gaps.Bounds.Min.X);
            Check.Equal(min + 4, gaps.Bounds.Max.X);
            Check.Equal(1, gaps.Memory.Roots);
            Check.Equal(PointOccupancy.Occupied, first.GetCell(high));
            Check.Equal(PointOccupancy.Empty, gaps.GetCell(high));

            writer.SetBrick(new GridPoint(sharedMin.X / 4, sharedMin.Y / 4, sharedMin.Z / 4), default);
            var empty = writer.Publish();
            Check.Equal(BrickCoordinates.EmptyBounds, empty.Bounds);
            Check.Equal(default, empty.Memory);
            Check.Equal(0, empty.DirectoryOccupancy().Nonempty);
            Check.Equal(PointOccupancy.Nonresident, gaps.GetCell(sharedMin));
            Check.Equal(1, gaps.Memory.Roots);
        }

        // Two roots share an exact edge and partition. Remove one, then the remaining edge holder.
        const RootDirectoryMode hash = RootDirectoryMode.Hash64;
        var local = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental: true, directory: hash);
        int colliding = Enumerable.Range(1, 4096).First(y => RootPartitioning.Index(new(0, y, 0), hash) == 0);
        int distinct = Enumerable.Range(1, 4096).First(x => RootPartitioning.Index(new(x, 0, 0), hash) != 0);
        GridPoint second = new(0, colliding * 4096, 0), remote = new(distinct * 4096, 0, 0);
        local.SetCell(default, true);
        local.SetCell(second, true);
        local.SetCell(remote, true);
        var shared = local.Publish();
        local.SetCell(new(1, 0, 0), true);
        var changed = local.Publish();
        Check.Equal(1, changed.Publication.Directory.PartitionsChanged);
        Check.Equal(1, changed.Publication.Directory.PartitionsShared);
        Check.Equal(2, changed.Publication.Directory.EntriesCopied);
        Check.Equal(80L, changed.Publication.Directory.EntrySlotBytesCopied);
        Check.Equal(64, changed.Publication.Directory.ReferencesCopied);
        Check.Equal(0, changed.Publication.Directory.PartitionRootsScanned);
        Check.Equal(0, changed.Publication.Directory.GlobalPartitionSummariesScanned);
        var accounting = new SnapshotAccounting();
        changed.Account(accounting);
        long beforeSharing = accounting.DirectoryLiveBytes;
        shared.Account(accounting);
        Check.Equal(80L, accounting.DirectoryLiveBytes - beforeSharing);

        local.SetBrick(default, default);
        var tied = local.Publish();
        Check.Equal(0L, tied.Bounds.Min.X);
        Check.Equal(1, tied.Publication.Directory.PartitionRootsScanned);
        local.SetCell(second, false);
        var contracted = local.Publish();
        Check.Equal(remote.X, contracted.Bounds.Min.X);
        Check.Equal(1, contracted.Publication.Directory.GlobalPartitionSummariesScanned);
    }

    public static void SeededRecomputation()
    {
        var lattice = KickoffFixture.CreateLattice();
        foreach (var mode in Modes())
        foreach (var (incremental, pages) in new[] { (false, TreePageMode.None), (true, TreePageMode.None), (true, TreePageMode.TwoLevels) })
        {
            var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental, pages, mode);
            var reference = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, incremental, pages);
            var oracle = new LabReference();
            var random = new Random(0x172B2026);
            var bricks = Enumerable.Range(0, 65).Select(i => new GridPoint((i % 13 - 6) * 1024L + i / 13, 0, 0)).ToArray();
            var retained = new Queue<(TreeSnapshot Flat, TreeSnapshot Partitioned)>();
            for (int revision = 0; revision < 24; revision++)
            {
                for (int edit = 0; edit < 12; edit++)
                {
                    var brick = bricks[random.Next(bricks.Length)];
                    if (random.Next(3) == 0)
                    {
                        writer.SetNonresident(brick);
                        reference.SetNonresident(brick);
                        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, brick)]);
                    }
                    else
                    {
                        bool occupied = random.Next(2) != 0;
                        var block = new SpatialBlock64(occupied ? 1UL : 0UL);
                        writer.SetBrick(brick, block);
                        reference.SetBrick(brick, block);
                        oracle.Apply([new LabEdit(LabEditKind.EmptyBrick, brick)]);
                        if (occupied)
                            oracle.Apply([new LabEdit(LabEditKind.Occupy, new GridPoint(brick.X * 4, 0, 0))]);
                    }
                }
                var snapshot = writer.Publish();
                retained.Enqueue((reference.Publish(), snapshot));
                Check.Equal(oracle.OccupiedVoxels, snapshot.Memory.OccupiedVoxels);
                if (retained.Count > 4)
                    retained.Dequeue();
                foreach (var (flat, partitioned) in retained)
                {
                    Check.Equal(flat.Revision, partitioned.Revision);
                    Check.Equal(flat.Memory, partitioned.Memory);
                    Check.Equal(flat.Bounds, partitioned.Bounds);
                    foreach (var brick in bricks)
                        Check.Equal(flat.GetBrick(brick), partitioned.GetBrick(brick));
                    var ray = new VoxelRay(new(-26000, 0.5, 0.5), new(1, 0, 0), 52000);
                    foreach (int cap in new[] { 9, 11, 12 })
                    foreach (var query in Enum.GetValues<RayQuery>())
                    foreach (int budget in new[] { 0, 8, 256, int.MaxValue })
                        Check.Equal(TreeRayTraversal.Query(flat, ray, query, cap, budget),
                            TreeRayTraversal.Query(partitioned, ray, query, cap, budget));
                    var address = lattice.ResolveFinest(new(-4096, 0, 0), 11);
                    Check.Equal(flat.Classify(address), partitioned.Classify(address));
                }
                var probe = new VoxelRay(new(-26000, 0.5, 0.5), new(1, 0, 0), 52000);
                Check.Equal(oracle.Query(probe, RayQuery.Closest), TreeRayTraversal.Query(snapshot, probe, RayQuery.Closest));
            }
        }
    }

    public static void TransactionsAndHistory()
    {
        Check.Throws<OverflowException>(() => RootDirectorySummary.Replace(default(TreeMemory) with { Nodes = int.MaxValue },
            default, default(TreeMemory) with { Nodes = 1 }));

        var (writer, retired) = ReleaseSnapshot();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
        Check.Equal(false, retired.IsAlive);
        var original = writer.Published;
        Check.Equal(2, original.Memory.Roots);
        var far = new GridPoint(8192, 0, 0);
        var ray = new VoxelRay(new(8189, 0.5, 0.5), new(1, 0, 0), 8);
        using var gate = new Barrier(3);
        var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            gate.SignalAndWait();
            for (int i = 0; i < 512; i++)
            {
                Check.Equal(8196L, original.Bounds.Max.X);
                Check.Equal(PointOccupancy.Occupied, original.GetCell(far));
                Check.Equal(RayProof.Hit, TreeRayTraversal.Query(original, ray, RayQuery.Closest).Proof);
                var current = writer.Published;
                bool present = current.GetCell(far) == PointOccupancy.Occupied;
                Check.Equal(present ? 2 : 1, current.Memory.Roots);
                Check.Equal(present ? 8196L : 4L, current.Bounds.Max.X);
            }
        })).ToArray();
        gate.SignalAndWait();
        for (int i = 0; i < 100; i++)
        {
            writer.SetCell(far, (i & 1) != 0);
            writer.Publish();
        }
        Task.WaitAll(readers);

        var stable = writer.Published;
        writer.SetCell(new(1, 0, 0), true);
        writer.SetCell(new(1, 0, 0), false);
        var canceled = writer.Publish();
        Check.Equal(stable.Revision + 1, canceled.Revision);
        Check.Equal(0, canceled.Publication.Directory.PartitionsChanged);
        Check.Equal(stable.PartitionedSiblings, canceled.PartitionedSiblings);
        Check.Throws<ArgumentOutOfRangeException>(() => writer.SetCell(new(long.MaxValue, 0, 0), true));
        Check.Equal(canceled, writer.Publish());

        var edit = new PartitionedRootDirectory<SiblingTreeRoot, SiblingCursor>.Edit(canceled.PartitionedSiblings!, null);
        edit.Complete();
        Check.Throws<InvalidOperationException>(() => edit.Replace(default, null, null));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid Writer, WeakReference Before) ReleaseSnapshot()
    {
        var writer = new HierarchicalBrickGrid(KickoffFixture.CreateLattice(), TreeLayout.Wide64, incremental: true,
            directory: RootDirectoryMode.Hash256);
        writer.SetCell(default, true);
        var first = writer.Publish();
        var weak = new WeakReference(first.PartitionedSiblings);
        writer.SetCell(new(8192, 0, 0), true);
        writer.Publish();
        Check.Equal(1, first.Memory.Roots);
        Check.Equal(4L, first.Bounds.Max.X);
        return (writer, weak);
    }

    private static RootDirectoryMode[] Modes() => [RootDirectoryMode.Hash64, RootDirectoryMode.Hash256, RootDirectoryMode.Spatial256];
}
