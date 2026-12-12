using System.Runtime.CompilerServices;
using SpatialLab;

internal static class ApplicationCompositionTests
{
    public static void RetainedConventional()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var writer = new ConventionalOccupancy.View.Writer(lattice);
        var origin = new GridPoint(-128, 0, 0);
        var hole = new GridPoint(-126, 0, 0);
        var remote = new GridPoint(8192, 0, 0);
        var gap = new GridPoint(0, 0, 0);
        writer.Set(new(origin, 2));
        writer.Set(new(remote, 2));
        writer.Set(new(gap, 2, PointOccupancy.Nonresident));
        var initial = writer.Publish();
        Check.Equal(3, initial.RootCount);
        writer.Set(new(hole, 0, PointOccupancy.Empty));
        writer.Set(new(hole, 0));
        Check.Equal(true, ReferenceEquals(initial, writer.Publish()));
        writer.Set(new(hole, 0, PointOccupancy.Empty));
        var carved = writer.Publish();
        var remoteKey = TreeCoordinates.RootOf(remote, 7);
        Check.Equal(1, carved.TouchedPartitions);
        Check.Equal(true, ReferenceEquals(initial.PartitionIdentity(remoteKey), carved.PartitionIdentity(remoteKey)));
        Check.Equal(PointOccupancy.Occupied, initial.GetCell(hole));
        Check.Equal(PointOccupancy.Empty, carved.GetCell(hole));
        Check.Equal(PointOccupancy.Nonresident, carved.GetCell(gap));
        Check.Equal(RegionOccupancy.Mixed, carved.Classify(lattice.ResolveFinest(hole, 5)));

        var ray = new VoxelRay(new(-2.5, .5, .5), new(1, 0, 0), 9000);
        var closest = carved.Query(ray, RayQuery.Closest);
        Check.Equal(RayProof.Unresolved, closest.Proof);
        Check.Equal(QueryStop.Nonresident, closest.Stop);
        Check.Equal(remote, closest.Candidate!.Value.Cell);
        Check.Equal(RayProof.Hit, carved.Query(ray, RayQuery.Any).Proof);
        writer.Set(new(remote, 2, PointOccupancy.Empty));
        writer.Set(new(gap, 2, PointOccupancy.Empty));
        var retired = writer.Publish();
        Check.Equal(1, retired.RootCount);
        Check.Equal(RayProof.Miss, retired.Query(ray, RayQuery.Closest).Proof);
        Check.Equal(PointOccupancy.Occupied, carved.GetCell(remote));
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        long current = retired.Account(seen);
        long historical = carved.Account(seen);
        Check.Equal(true, current > 0 && historical > 0);
        Check.Equal(0L, retired.Account(seen));

        var (owner, weak) = ReleaseReference();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        Check.Equal(false, weak.IsAlive);
        GC.KeepAlive(owner);
    }

    public static void FixedComposition()
    {
        string[] profiles = ["hashed-pages", "upper-hash", "upper-midpoint", "packed-columns", "native-hash256", "pruned-cow"];
        var lattice = new DomainLattice(7, 7, 7, 7);
        var point = new GridPoint(-1, 0, 0);
        var unavailable = new GridPoint(4, 0, 0);
        VoxelPatch[] initial = [new(new(-4, 0, 0), 2), new(new(128, 0, 0), 2), new(unavailable, 2, PointOccupancy.Nonresident)];
        var box = new GridBounds(new(-5, 0, 0), new(132, 4, 4));
        var ray = new VoxelRay(new(0.5, 0.5, 0.5), new(1, 0, 0), 140);
        var oracle = new LabReference();
        VoxelWorkload.ApplyOracle(oracle, initial);
        foreach (string profile in profiles)
        {
            var world = new VoxelWorkloadWorld(profile, lattice);
            world.Apply(initial);
            world.Publish();
            var held = world.Current;
            Verify(held);
            world.Apply([new(point, 0, PointOccupancy.Empty), new(new(128, 0, 0), 2, PointOccupancy.Empty)]);
            world.Publish();
            Check.Equal(PointOccupancy.Empty, world.Current.GetCell(point));
            Check.Equal(PointOccupancy.Occupied, held.GetCell(point));
            Verify(held);
            Check.Equal(true, world.Account([held]).History > 0);
        }
        return;

        void Verify(VoxelWorkloadView view)
        {
            Check.Equal(oracle.Query(ray, RayQuery.Closest), view.Query(ray, RayQuery.Closest));
            Check.Equal(oracle.Query(ray, RayQuery.Any), view.Query(ray, RayQuery.Any));
            for (int x = -7; x < 135; x++)
                Check.Equal(oracle.GetCell(new(x, 0, 0)), view.GetCell(new(x, 0, 0)));
            if (view.Persistent is not null) return;
            var count = new RegionCount();
            Check.Equal(new RegionReadResult(RegionStop.Complete, true), view.ReadRegion(box, ref count));
            Check.Equal((UInt128)128, count.Cells);
            var output = new GridPoint[4];
            var visitor = new RegionCells(output);
            Check.Equal(RegionStop.OutputCapacity, view.ReadRegion(box, ref visitor).Stop);
            Check.Equal(4, visitor.Written);
            foreach (var cell in output)
                Check.Equal(PointOccupancy.Occupied, oracle.GetCell(cell));
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (ConventionalOccupancy.View.Writer Owner, WeakReference Retired) ReleaseReference()
    {
        var lattice = new DomainLattice(3, 3, 3, 3);
        var writer = new ConventionalOccupancy.View.Writer(lattice);
        writer.Set(new(default, 2));
        var view = writer.Publish();
        var weak = new WeakReference(view.PartitionIdentity(default)!);
        writer.Set(new(default, 2, PointOccupancy.Empty));
        writer.Publish();
        Check.Equal(PointOccupancy.Occupied, view.GetCell(default));
        return (writer, weak);
    }
}
