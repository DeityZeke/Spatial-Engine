using System.Runtime.CompilerServices;
using SpatialLab;

internal static class OccupancyApiTests
{
    public static void Directed()
    {
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var lattice = new DomainLattice(7, 7, 7, 7);
            var world = new OccupancyWorld(lattice, profile);
            GridPoint beforeSeam = new(-5, -5, -5), afterSeam = default;
            world.StageCell(new(-6, -5, -5), true); // Corner touch with no positive interval.
            world.StageCell(beforeSeam, true);
            world.StageCell(afterSeam, true);
            var view = world.Publish();
            var across = new VoxelRay(new(-7.5, -7.5, -7.5), new(1, 1, 1), 9);
            Check.Equal(new WorldVoxelHit(beforeSeam, new(2.5, 3.5)), view.Cast(across, RayQuery.Closest).Candidate);
            var reverse = new VoxelRay(new(1.5, 1.5, 1.5), new(-1, -1, -1), 9);
            Check.Equal(new WorldVoxelHit(afterSeam, new(0.5, 1.5)), view.Cast(reverse, RayQuery.Closest).Candidate);
            Check.Equal(RayProof.Miss, view.Cast(across with { MaxParameter = 2.5 }, RayQuery.Closest).Proof);
            Check.Equal(RayProof.Miss, view.Cast(across with { MaxParameter = 0 }, RayQuery.Any).Proof);

            world.StageRegion(lattice.ResolveFinest(new(-4, -4, -4), 5), OccupancyAuthority.Unavailable);
            view = world.Publish();
            var throughGap = new VoxelRay(new(-3.5, -3.5, -3.5), new(1, 1, 1), 6);
            var result = view.Cast(throughGap, RayQuery.Closest);
            Check.Equal(RayProof.Unresolved, result.Proof);
            Check.Equal(QueryStop.Nonresident, result.Stop);
            Check.Equal(new WorldVoxelHit(afterSeam, new(3.5, 4.5)), result.Candidate);
            Check.Equal(true, Enumerable.Range(1, 128).Any(budget =>
            {
                var limited = view.Cast(throughGap, RayQuery.Closest, maxWork: budget);
                return limited.Stop == QueryStop.WorkBudget && limited.EarlierGap == QueryStop.Nonresident;
            }));
        }
    }

    public static void Publication()
    {
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var world = new OccupancyWorld(new(5, 5, 5, 5), profile);
            var old = CreateAndRelease(world);
            for (int i = 0; i < 5 && old.IsAlive; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
            }
            Check.Equal(false, old.IsAlive);
            Check.Equal(PointOccupancy.Occupied, world.Acquire().GetCell(default));
            GC.KeepAlive(world);
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndRelease(OccupancyWorld world)
    {
        GridPoint point = new(-1, 0, 0);
        var tile = world.Lattice.ResolveFinest(point, 3);
        world.StageRegion(tile, OccupancyAuthority.Occupied);
        world.StageCell(point, false);
        var held = world.Publish();
        var obsolete = new WeakReference(held.Backing);
        Check.Equal(PointOccupancy.Empty, held.GetCell(point));
        Check.Equal(PointOccupancy.Occupied, held.GetCell(new(-2, 0, 0)));

        world.StageCell(point, true);
        world.StageRegion(tile, OccupancyAuthority.Unavailable);
        Check.Equal(PointOccupancy.Nonresident, world.Publish().GetCell(point));
        world.StageRegion(tile, OccupancyAuthority.Empty);
        world.StageCell(default, true);
        var next = world.Publish();
        Check.Equal(PointOccupancy.Empty, next.GetCell(new(-2, 0, 0)));
        Check.Equal(PointOccupancy.Occupied, held.GetCell(new(-2, 0, 0)));

        world.StageCell(point, true);
        world.StageCell(point, false);
        var canceled = world.Publish();
        Check.Equal(PointOccupancy.Empty, canceled.GetCell(point));
        Check.Equal(true, canceled.Revision >= next.Revision);
        if (world.Profile == OccupancyProfile.Uniform)
            Check.Equal(next.Revision, canceled.Revision);
        world.StageCell(point, true);
        world.Discard();
        Check.Equal(canceled.Revision, world.Publish().Revision);
        return obsolete;
    }

    public static void Concurrent()
    {
        foreach (var profile in Enum.GetValues<OccupancyProfile>())
        {
            var world = new OccupancyWorld(new(7, 7, 7, 7), profile);
            GridPoint left = new(-1, 0, 0), right = default;
            world.StageCell(left, true);
            var held = world.Publish();
            using var ready = new CountdownEvent(2);
            using var start = new ManualResetEventSlim();
            var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            {
                ready.Signal();
                start.Wait();
                for (int i = 0; i < 4096; i++)
                {
                    var current = world.Acquire();
                    var expected = current.Revision % 2 == 1 ? left : right;
                    var other = expected == left ? right : left;
                    Check.Equal(PointOccupancy.Occupied, current.GetCell(expected));
                    Check.Equal(PointOccupancy.Empty, current.GetCell(other));
                    Check.Equal(PointOccupancy.Occupied, held.GetCell(left));
                    Check.Equal(PointOccupancy.Empty, held.GetCell(right));
                }
            })).ToArray();
            ready.Wait();
            start.Set();
            for (int i = 0; i < 128; i++)
            {
                world.StageCell(left, i % 2 != 0);
                world.StageCell(right, i % 2 == 0);
                Check.Equal(i + 2L, world.Publish().Revision);
            }
            Task.WaitAll(readers);
        }
    }
}
