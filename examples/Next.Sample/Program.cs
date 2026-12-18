using Spatial.Next;
using static Spatial.Next.PointOccupancy;

static void Require(bool valid, string role)
{
    if (!valid) throw new InvalidDataException(role);
    Console.WriteLine($"PASS {role}");
}

var world = new OccupancyWorld();
world.Set(new(-1, 0, 0), Nonresident);
world.Replace(default, 4, Occupied);
var wall = world.Publish();
Require(wall.Classify(default, 4).Occupancy == RegionOccupancy.Full &&
        wall.GetCell(new(-1, 0, 0)) == Nonresident, "basic");
var region = wall.Resolve(default);
for (int x = 0; x < 4; x++) world.Set(new(x, 0, 0), Empty);
Require(world.Acquire() == wall && wall.Count(default, 4).Count == 64, "editor");
var doorway = world.Publish();
Require(doorway.Revision == wall.Revision + 1 && region.GetCell(default) == Occupied &&
        doorway.GetCell(default) == Empty, "history");
var bounds = new GridBounds(new(-16, -16, -16), new(16, 16, 16));
var ray = new VoxelRay(new(-2, .5, .5), new(1, 0, 0), 8);
Require(wall.Cast(bounds, ray).Candidate?.Cell == default(GridPoint) &&
        wall.Cast(bounds, ray).Proof == RayProof.Unresolved &&
        wall.Cast(bounds, ray, RayQuery.Any).Proof == RayProof.Hit &&
        doorway.Cast(bounds, ray).Stop == QueryStop.Nonresident, "traversal");
Require(Material(doorway, default) == ~15UL, "material");

// Independent composite. Only an explicitly supplied fine mask can answer a refined metre.
var refined = new QuarterCells(doorway, default, 1);
world.Set(default, Occupied);
world.Publish();
Require(refined.Base.GetCell(default) == Empty && refined.Exact(default) == 1, "attachment");
Require(typeof(OccupancyWorld).Assembly.GetReferencedAssemblies()
    .All(a => a.Name!.StartsWith("System", StringComparison.Ordinal)), "independent binary");

static ulong Material(OccupancyView view, GridPoint p)
{
    var (bits, gaps) = view.Mask(p);
    return gaps == 0 ? bits : throw new InvalidDataException("Resolve coverage first");
}

sealed record QuarterCells(OccupancyView Base, GridPoint Cell, ulong Solid)
{
    public ulong? Exact(GridPoint p) => p == Cell ? Solid : Base.GetCell(p) switch
    {
        PointOccupancy.Empty => 0UL,
        PointOccupancy.Occupied => ulong.MaxValue,
        _ => null
    };
}
