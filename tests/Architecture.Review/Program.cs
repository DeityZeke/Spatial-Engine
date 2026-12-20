using C = SpatialLab;
using N = Spatial.Next;
using Spatial.Observations;
using Spatial.Objects;

static void Require(bool ok, string question)
{
    if (!ok) throw new InvalidDataException(question);
}

static void Reject<T>(Action op) where T : Exception
{
    try { op(); }
    catch (T) { return; }
    throw new InvalidDataException("Expected " + typeof(T).Name);
}

// Numeric conversions exercised in Consolidation2A/Owners.cs. No layout punning.
static void Shared<A, B>() where A : struct, Enum where B : struct, Enum
{
    foreach (A value in Enum.GetValues<A>())
        Require(Enum.TryParse<B>(value.ToString(), out var other) &&
            Convert.ToInt32(other) == Convert.ToInt32(value), value.ToString());
}
Shared<C.PointOccupancy, N.PointOccupancy>();
Shared<N.PointOccupancy, C.PointOccupancy>();
Shared<C.RayQuery, N.RayQuery>();
Shared<N.RayProof, C.RayProof>();
Shared<N.QueryStop, C.QueryStop>();
Shared<N.RegionOccupancy, C.RegionOccupancy>();
Shared<N.OccupancyRegionStop, C.OccupancyRegionStop>();
foreach (var extra in new[] { C.OccupancyRegionStop.EvidenceSatisfied, C.OccupancyRegionStop.WorkBudget })
    Require(!Enum.IsDefined((N.OccupancyRegionStop)extra), "unsupported reverse stop");
Console.WriteLine("PASS named adapter subset and two unsupported reverse stops");

var grid = new C.DomainLattice(5, 5, 5, 5);
int differences = 0;
for (int i = 0; i < 64; i++)
{
    int x = i % 4, y = i / 4 % 4, z = i / 16;
    int morton = x % 2 + y % 2 * 2 + z % 2 * 4 + (x / 2 + y / 2 * 2 + z / 2 * 4) * 8;
    if (morton != i) differences++;
    Require(C.SpatialBlock64.Index(x, y, z) == morton, "Morton");
    var internalWord = new C.SpatialBlock64(1UL << morton);
    Require(internalWord.Count == 1 && internalWord.IsOccupied(C.SpatialBlock64.Index(x, y, z)), "Core bit");
    foreach (int o in new[] { -16, -17 })
    {
        N.GridPoint start = new(o, o, o), cell = new(o + x, o + y, o + z);
        var next = new N.OccupancyWorld();
        var core = new C.OccupancyWorld(grid, C.OccupancyProfile.Uniform);
        C.GridPoint at = new(cell.X, cell.Y, cell.Z);
        var local = grid.ResolveFinest(at, 5);
        next.Set(cell, N.PointOccupancy.Occupied);
        core.StageCell(at, true);
        var held = next.Publish();
        var before = core.Publish();
        var handle = held.Resolve(cell);
        next.Set(cell, N.PointOccupancy.Nonresident);
        core.StageRegion(local, C.OccupancyAuthority.Unavailable);
        var missing = next.Publish();
        var gap = core.Publish();
        next.Set(cell, N.PointOccupancy.Empty);
        core.StageRegion(local, C.OccupancyAuthority.Empty);
        var cleared = next.Publish();
        var empty = core.Publish();
        Require(held.Mask(start) == (1UL << i, 0UL) && missing.Mask(start) == (0UL, 1UL << i) &&
            cleared.Mask(start) == default && handle.GetCell(cell) == N.PointOccupancy.Occupied, "linear mask or history");
        Require(!before.SharesPublicationWith(empty) && empty.SharesPublicationWith(core.Acquire()) &&
            next.Acquire() == cleared && held != cleared, "view identity");
        for (int j = 0; j < 64; j++)
        {
            N.GridPoint p = new(o + j % 4, o + j / 4 % 4, o + j / 16);
            C.GridPoint q = new(p.X, p.Y, p.Z);
            var value = i == j ? C.PointOccupancy.Occupied : C.PointOccupancy.Empty;
            var absent = i == j ? C.PointOccupancy.Nonresident : C.PointOccupancy.Empty;
            Require(before.GetCell(q) == value && (C.PointOccupancy)held.GetCell(p) == value &&
                gap.GetCell(q) == absent && (C.PointOccupancy)missing.GetCell(p) == absent &&
                empty.GetCell(q) == C.PointOccupancy.Empty && cleared.GetCell(p) == N.PointOccupancy.Empty, "point states");
        }
    }
}
Console.WriteLine($"PASS all 64 positions at -16 and -17, {differences} index differences, gaps and retained views");

foreach (int far in new[] { 64, 1 << 24 })
{
    var next = new N.OccupancyWorld();
    var core = new C.OccupancyWorld(grid);
    next.Set(new(far, 0, 0), N.PointOccupancy.Occupied);
    core.StageCell(new(far, 0, 0), true);
    next.Set(new(-1, 0, 0), N.PointOccupancy.Occupied);
    core.StageCell(new(-1, 0, 0), true);
    var n = next.Publish();
    var c = core.Publish();
    foreach (int width in new[] { 1, 2, 4, 8, 16, 32 })
    {
        var region = grid.ResolveFinest(new(-1, 0, 0), 5 - System.Numerics.BitOperations.Log2((uint)width));
        Require(grid.GetFinestBounds(region).Min.X == -width && c.CountOccupied(region).KnownOccupied == 1 &&
            c.Classify(region).Occupancy == (width == 1 ? C.RegionOccupancy.Full : C.RegionOccupancy.Mixed), "Core region");
        N.GridPoint origin = new(-width, 0, 0);
        if (width is 4 or 8 or 16)
        {
            Require(n.Classify(origin, width).Occupancy == N.RegionOccupancy.Mixed &&
                n.Count(origin, width) == (1, false) && n.Copy(origin, [], width).Stop == N.OccupancyRegionStop.OutputCapacity, "Next region");
            Reject<ArgumentException>(() => n.Classify(new(-1, 0, 0), width));
        }
        else Reject<ArgumentException>(() => n.Classify(origin, width));
    }
    next.Replace(new(-2, 0, 0), 4, N.PointOccupancy.Nonresident);
    Require(next.Publish().Mask(new(-2, 0, 0)) == (0UL, ulong.MaxValue), "offset write");
    core.StageRegion(grid.ResolveFinest(new(-4, 0, 0), 3), C.OccupancyAuthority.Unavailable);
    core.StageCell(default, true);
    c = core.Publish();
    next.Replace(new(-2, 0, 0), 4, N.PointOccupancy.Empty);
    next.Replace(new(-4, 0, 0), 4, N.PointOccupancy.Nonresident);
    next.Set(default, N.PointOccupancy.Occupied);
    n = next.Publish();
    N.GridBounds world = new(new(-far, -16, -16), new(far + 16, 16, 16));
    N.VoxelRay ray = new(new(-5, .5, .5), new(1, 0, 0), 8);
    C.VoxelRay probe = new(new(-5, .5, .5), new(1, 0, 0), 8);
    foreach (var query in new[] { C.RayQuery.Any, C.RayQuery.Closest })
    {
        var a = c.Cast(probe, query);
        var b = n.Cast(world, ray, (N.RayQuery)query);
        Require((N.RayProof)a.Proof == b.Proof && (N.QueryStop)a.Stop == b.Stop &&
            (N.QueryStop)a.EarlierGap == b.EarlierGap, "ray conversion");
        if (query == C.RayQuery.Any) Require(b.Proof == N.RayProof.Hit, "positive evidence");
        else Require(b.Proof == N.RayProof.Unresolved && b.Stop == N.QueryStop.Nonresident &&
            b.Candidate is { Cell: (0,0,0), Interval: (5,6) } && a.Candidate is { Cell: (0,0,0), Interval: (5,6) }, "occluded candidate");
    }
    Require(n.Cast(world, ray, budget: 0).Stop == N.QueryStop.WorkBudget &&
        c.Cast(probe, C.RayQuery.Closest, maxWork: 0).Stop == C.QueryStop.WorkBudget, "budget");
    Console.WriteLine($"PASS extent {far}, widths 1/2/4/8/16/32, offset operations and gap proofs");
}

foreach (int exponent in new[] { 4, 3, 2, 0, -1, -2, -3, -4, -10 })
{
    var l = new C.DomainLattice(5, 5 + exponent, 5 + exponent, 5 + exponent);
    double w = Math.ScaleB(1, exponent);
    int ticks = 2048, step = (int)(w * ticks);
    foreach (int i in new[] { -3, -1, 0, 1, 3 })
    {
        var a = l.Resolve(new(i * w, 0, 0), 5);
        Require(l.GetFinestBounds(a).Min.X == i && l.GetCenter(a).X * ticks == i * step + step / 2 &&
            l.GetFinestBounds(l.Resolve(new(Math.BitDecrement(i * w), 0, 0), 5)).Min.X == i - 1, "floor or centre");
    }
    Require((step * 1000 % ticks == 0) == (exponent >= -3) &&
        (step * 500 % ticks == 0) == (exponent >= -2), "mm");
}
var translated = new Box(-125, -1, -1, 0, 1, 1);
Require(new Point(-125, 0, 0).In(translated) && !new Point(0, 0, 0).In(translated) &&
    !new Point(0, 0, 0).Bounds.Overlaps(translated), "half-open");
Reject<OverflowException>(() => _ = new Point(long.MaxValue, 0, 0).Bounds);
Reject<ArgumentOutOfRangeException>(() => new N.OccupancyWorld().Acquire().Mask(new(N.GridPoint.Limit - 3, 0, 0)));
Reject<ArgumentOutOfRangeException>(() => grid.ResolveFinest(new(N.GridPoint.Limit, 0, 0), 5));
Console.WriteLine("PASS dyadic centres, signed edges, integer mm, translated seam and checked limits");
