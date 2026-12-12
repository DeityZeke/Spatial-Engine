using SpatialLab;

internal static class QuickStart
{
    public static void Run()
    {
        var lattice = new DomainLattice(5, 5, 5, 5);
        var world = new OccupancyWorld(lattice, OccupancyProfile.Compact);
        GridPoint door = new(0, 1, 1);
        var gap = lattice.ResolveFinest(new(-8, 0, 0), 3);
        world.StageCell(door, true);
        world.StageRegion(gap, OccupancyAuthority.Unavailable);
        OccupancyView closed = world.Publish();

        var ray = new VoxelRay(new(-10.5, 1.5, 1.5), new(1, 0, 0), 17);
        var result = closed.Cast(ray, RayQuery.Closest);
        Console.WriteLine($"Revision {closed.Revision}: {closed.GetCell(door)}, {result.Proof} ({result.Stop})");
        if (result.Proof == RayProof.Unresolved && result.Candidate is { } hit)
            Console.WriteLine($"Verified occupied cell {hit.Cell}. Earlier coverage is unresolved.");

        var root = lattice.ResolveFinest(door, 0);
        if (closed.SupportsRegionalCells)
        {
            var count = closed.CountOccupied(root);
            Span<GridPoint> cells = stackalloc GridPoint[8];
            var copied = closed.CopyOccupied(root, cells);
            Console.WriteLine($"Known occupied: {count.KnownOccupied}, exact: {count.IsExact}. Written: {copied.Written}.");
        }

        world.StageCell(door, false);
        world.Publish();
        OccupancyView opened = world.Acquire();
        Console.WriteLine($"Revision {opened.Revision}: {opened.GetCell(door)}, held revision {closed.Revision}: {closed.GetCell(door)}");
        closed = default;
    }
}
