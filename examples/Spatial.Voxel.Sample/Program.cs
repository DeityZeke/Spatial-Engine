using Spatial.Next;
using static Spatial.Next.PointOccupancy;

var world = new OccupancyWorld();
var bounds = new GridBounds(new(-32,-16,-16), new(32,16,16));
var ray = new VoxelRay(new(-18,.5,.5), new(1,0,0), 24);
world.Set(new(-17,0,0), Nonresident);
world.Set(new(-16,0,0), Empty);
world.Replace(default, 4, Occupied);
var wall = world.Publish();
var word = wall.Mask(new(-17,0,0));
Require(word.bits == 0 && word.gaps == 1 && wall.GetCell(new(-16,0,0)) == Empty);
Require(wall.Classify(default,4).Occupancy == RegionOccupancy.Full);
Require(wall.Cast(bounds,ray).Proof == RayProof.Unresolved);
Require(wall.Cast(bounds,ray,RayQuery.Any).Proof == RayProof.Hit);
Require(wall.Cast(bounds,ray,budget:0).Stop == QueryStop.WorkBudget);

world.Set(new(-17,0,0), Empty);
Require(world.Acquire() == wall);
var known = world.Publish();
Require(known.Cast(bounds,ray).Candidate?.Cell == default(GridPoint));
world.Replace(default,4,Empty);
world.Discard();
Require(world.Publish() == known);
world.Replace(default,4,Occupied);
Require(world.Publish() == known);
world.Replace(default,4,Empty);
Require(world.Publish().Cast(bounds,ray).Proof == RayProof.Miss);
Require(wall.GetCell(new(-17,0,0)) == Nonresident);
Console.WriteLine("PASS signed edits, unknown evidence, budget, replacement, discard and history");

foreach (long offset in new long[] { 0, 1L << 42, -(1L << 42) })
    Console.WriteLine($"PASS tunnel {offset} checksum {Tunnel.Run(offset, Console.WriteLine)}");

static void Require(bool ok)
{
    if (!ok) throw new InvalidDataException();
}
