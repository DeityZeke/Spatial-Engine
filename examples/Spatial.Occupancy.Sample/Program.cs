using SpatialLab;

if (args is ["--quick-start"])
{
    QuickStart.Run();
    return;
}

foreach (var profile in Enum.GetValues<OccupancyProfile>())
{
    Replay(profile);
    Console.WriteLine($"PASS {profile} signed scene, directed evidence, capabilities and retained views");
}
WideAuthority();
Console.WriteLine("PASS uniform wide authority, partial availability and ordered replacements");
Console.WriteLine("Public integration passed on all three profiles.");

static void Replay(OccupancyProfile profile)
{
    var lattice = new DomainLattice(5, 5, 5, 5);
    var world = new OccupancyWorld(lattice, profile);
    var empty = world.Acquire();
    GridPoint door = new(0, 1, 1), interior = new(-1, 1, 1), exterior = new(-40, 1, 1);
    var gap = lattice.ResolveFinest(new(-8, 0, 0), 3);
    var probe = lattice.ResolveFinest(door, 3);
    VoxelRay near = new(new(-3.5, 1.5, 1.5), new(1, 0, 0), 9);
    VoxelRay throughGap = new(new(-10.5, 1.5, 1.5), new(1, 0, 0), 17);
    Check(world.Profile == profile && ReferenceEquals(world.Lattice, lattice) && empty.Revision == 0 &&
        empty.Profile == profile && empty.Lattice == lattice && world.Publish().Revision == 0, "initial view");
    Check(lattice.Resolve(new(-0.01, 0, 0), 5) == new CellAddress(new(-1, 0, 0), new(31, 0, 0), 5) &&
        lattice.ResolveFinest(door, 5).Root == default, "signed half-open ownership");
    Check(lattice.TryGetParent(probe, out var parent) && lattice.GetChild(parent, 0) == probe &&
        lattice.GetFinestBounds(probe) == new GridBounds(default, new(4, 4, 4)), "odd-depth parent geometry");

    HashSet<GridPoint> building = [];
    for (int z = 0; z <= 5; z++)
    for (int y = 0; y <= 4; y++)
    for (int x = -4; x <= 7; x++)
    {
        bool opening = y == 1 && z == 1;
        bool frame = z is 0 or 5 || y is 0 or 4 || (x is -4 or 7 && !opening);
        bool panel = x == 0 && y is 1 or 2 && z is 1 or 2;
        if (!frame && !panel)
            continue;
        var cell = new GridPoint(x, y, z);
        building.Add(cell);
        world.StageCell(cell, true);
    }
    Check(world.SupportsRegionEdit(gap.Depth, OccupancyAuthority.Unavailable), "shared region replacement");
    world.StageRegion(gap, OccupancyAuthority.Unavailable);
    Check(world.Acquire().Revision == 0 && world.Acquire().GetCell(door) == PointOccupancy.Empty, "staging isolation");
    var closed = world.Publish();
    Check(closed.Revision == 1 && closed.GetCell(door) == PointOccupancy.Occupied &&
        closed.GetCell(interior) == PointOccupancy.Empty && closed.GetCell(exterior) == PointOccupancy.Empty &&
        closed.GetCell(new(-8, 1, 1)) == PointOccupancy.Nonresident && empty.GetCell(door) == PointOccupancy.Empty,
        "effective authority and old view");
    Check(closed.Classify(probe) == new RegionResult(RegionOccupancy.Mixed, QueryStop.Complete) &&
        closed.Classify(gap) == new RegionResult(RegionOccupancy.Unresolved, QueryStop.Nonresident), "region classification");
    var closest = closed.Cast(near, RayQuery.Closest);
    Check(closest.Proof == RayProof.Hit && closest.Stop == QueryStop.Complete &&
        closest.Candidate == new WorldVoxelHit(door, new(3.5, 4.5)), "closest door with exact interval");
    var candidate = closed.Cast(throughGap, RayQuery.Closest);
    Check(candidate.Proof == RayProof.Unresolved && candidate.Stop == QueryStop.Nonresident &&
        candidate.Candidate == new WorldVoxelHit(door, new(10.5, 11.5)), "earlier unavailable coverage");
    Check(closed.Cast(throughGap, RayQuery.Any).Proof == RayProof.Hit, "any hit after gap");
    var inside = closed.Cast(new(new(0.5, 1.5, 1.5), new(-2, 0, 0), 1), RayQuery.Closest);
    Check(inside.Candidate == new WorldVoxelHit(door, new(0, 0.25)), "inside occupied, negative direction");
    Check(closed.Cast(new(new(-7.5, 1.5, 1.5), new(1, 0, 0), 1), RayQuery.Any).Stop == QueryStop.Nonresident,
        "inside unavailable");
    Check(closed.Cast(near, RayQuery.Closest, maxWork: 0).Stop == QueryStop.WorkBudget &&
        closed.Cast(near, RayQuery.Closest, maxInspectionDepth: 0).Stop == QueryStop.InspectionDepth, "ray limits");

    if (closed.SupportsRegionalCells)
    {
        var expected = building.Where(p => p.X is >= 0 and < 4 && p.Y is >= 0 and < 4 && p.Z is >= 0 and < 4).ToHashSet();
        Span<GridPoint> all = stackalloc GridPoint[64];
        var copy = closed.CopyOccupied(probe, all);
        Check(copy.IsExact && expected.SetEquals(all[..copy.Written].ToArray()) && expected.Count == copy.Written,
            "exact enumeration oracle");
        var count = closed.CountOccupied(probe);
        Check(count.IsExact && count.KnownOccupied == (uint)expected.Count, "exact count");
        var shortCopy = closed.CopyOccupied(probe, all[..2]);
        Check(shortCopy.Written == 2 && shortCopy.Stop == OccupancyRegionStop.OutputCapacity &&
            all[0] != all[1] && expected.Contains(all[0]) && expected.Contains(all[1]), "bounded prefix");
        Check(closed.CountOccupied(probe, maxWork: 0).Stop == OccupancyRegionStop.WorkBudget &&
            closed.CountOccupied(gap) == new OccupiedCount(0, OccupancyRegionStop.Complete, true) &&
            closed.HasOccupied(probe) == new OccupiedPresence(true, OccupancyRegionStop.EvidenceSatisfied, false) &&
            !closed.HasOccupied(gap).IsExact, "regional work, early evidence and availability");
    }
    else
    {
        Throws<NotSupportedException>(() => closed.CountOccupied(probe));
        Throws<NotSupportedException>(() => closed.CopyOccupied(probe, []));
        Throws<NotSupportedException>(() => closed.HasOccupied(probe));
    }

    Throws<InvalidOperationException>(() => world.StageCell(new(-8, 1, 1), false));
    Throws<ArgumentOutOfRangeException>(() => new OccupancyWorld(lattice, (OccupancyProfile)99));
    Throws<ArgumentOutOfRangeException>(() => new OccupancyWorld(new(1, 1, 1, 1), profile));
    Throws<ArgumentOutOfRangeException>(() => closed.GetCell(new(DomainLattice.MaxFinestCoordinateExclusive, 0, 0)));
    Throws<ArgumentOutOfRangeException>(() => closed.Classify(new(default, new(-1, 0, 0), 4)));
    Throws<ArgumentOutOfRangeException>(() => closed.Cast(new(new(double.NaN, 0, 0), new(1, 0, 0), 1), RayQuery.Any));
    Throws<ArgumentOutOfRangeException>(() => closed.Cast(new(default, default, 1), RayQuery.Any));
    Throws<ArgumentOutOfRangeException>(() => closed.Cast(near, (RayQuery)2));
    Throws<ArgumentOutOfRangeException>(() => closed.Cast(near, RayQuery.Any, maxWork: -1));
    Throws<ArgumentOutOfRangeException>(() => world.StageRegion(probe, (OccupancyAuthority)99));
    Throws<InvalidOperationException>(() => default(OccupancyView).GetCell(door));
    if (!world.SupportsRegionEdit(1, OccupancyAuthority.Occupied))
        Throws<NotSupportedException>(() => world.StageRegion(lattice.ResolveFinest(door, 1), OccupancyAuthority.Occupied));

    world.StageCell(door, false);
    world.Discard();
    Check(world.Publish().Revision == closed.Revision, "discarded edits");
    world.StageCell(door, true);
    Check(world.Publish().Revision == closed.Revision, "equivalent publication");
    world.StageCell(door, false);
    var opened = world.Publish();
    Check(opened.Revision > closed.Revision && world.Acquire().Revision == opened.Revision &&
        opened.Cast(near, RayQuery.Closest).Proof == RayProof.Miss &&
        opened.Cast(throughGap, RayQuery.Closest).Stop == QueryStop.Nonresident &&
        closed.Cast(near, RayQuery.Closest).Candidate?.Cell == door, "historical closed and current open");
    world.StageRegion(gap, OccupancyAuthority.Empty);
    var resolved = world.Publish();
    Check(resolved.Cast(throughGap, RayQuery.Closest).Proof == RayProof.Miss &&
        closed.GetCell(new(-8, 1, 1)) == PointOccupancy.Nonresident, "gap replacement and historical nonresidency");
    closed = default;
    empty = default;
}

static void WideAuthority()
{
    var lattice = new DomainLattice(30, 30, 30, 30);
    var world = new OccupancyWorld(lattice, OccupancyProfile.Uniform);
    GridPoint corner = new(-1, 0, 0);
    var root = lattice.ResolveFinest(corner, 0);
    var fine = lattice.ResolveFinest(corner, 30);
    var odd = lattice.ResolveFinest(corner, 7);
    UInt128 volume = (UInt128)1 << 90;
    world.StageRegion(root, OccupancyAuthority.Occupied);
    var full = world.Publish();
    Check(full.CountOccupied(root) == new OccupiedCount(volume, OccupancyRegionStop.Complete, false), "2^90 exact count");
    world.StageRegion(fine, OccupancyAuthority.Unavailable);
    var partial = world.Publish();
    Check(partial.GetCell(corner) == PointOccupancy.Nonresident && partial.GetCell(new(-2, 0, 0)) == PointOccupancy.Occupied &&
        partial.CountOccupied(root) == new OccupiedCount(volume - 1, OccupancyRegionStop.Complete, true), "partially unavailable terminal");
    world.StageRegion(odd, OccupancyAuthority.Empty);
    world.StageCell(corner, true);
    Check(world.Publish().CountOccupied(odd).KnownOccupied == 1, "coarse then fine override");
    world.StageCell(corner, false);
    world.StageRegion(root, OccupancyAuthority.Occupied);
    Check(world.Publish().CountOccupied(root).KnownOccupied == volume, "fine then coarse replacement");
    world.StageRegion(root, OccupancyAuthority.Empty);
    Check(world.Publish().CountOccupied(root).KnownOccupied == 0 && full.CountOccupied(root).KnownOccupied == volume &&
        partial.GetCell(corner) == PointOccupancy.Nonresident, "retirement and held authority");
    var lower = new GridPoint(DomainLattice.MinFinestCoordinate, 0, 0);
    var upper = new GridPoint(DomainLattice.MaxFinestCoordinateExclusive - 1, 0, 0);
    Check(lattice.GetFinestBounds(lattice.ResolveFinest(lower, 30)).Min == lower &&
        lattice.GetFinestBounds(lattice.ResolveFinest(upper, 30)).Min == upper, "maximum-depth signed endpoints");
}

static void Check(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}

static void Throws<T>(Action action) where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }
    throw new InvalidOperationException($"Expected {typeof(T).Name}.");
}
