# SpatialLab occupancy quick start

Reference `src/Spatial.Core/Spatial.Core.csproj` from a .NET 11 project and import `SpatialLab`. See the [independent project](../examples/Spatial.Occupancy.Sample/Spatial.Occupancy.Sample.csproj). It uses the same public surface with a project reference or a compiled `Spatial.Core.dll`.

```csharp
using SpatialLab;

var lattice = new DomainLattice(5, 5, 5, 5);
var world = new OccupancyWorld(lattice, OccupancyProfile.Compact);
GridPoint door = new(0, 1, 1);
CellAddress unavailable = lattice.ResolveFinest(new(-8, 0, 0), 3);

world.StageCell(door, true);
world.StageRegion(unavailable, OccupancyAuthority.Unavailable);
OccupancyView closed = world.Publish();

var ray = new VoxelRay(new(-10.5, 1.5, 1.5), new(1, 0, 0), 17);
OccupancyRayResult proof = closed.Cast(ray, RayQuery.Closest);
Console.WriteLine($"{closed.GetCell(door)}, {proof.Proof} ({proof.Stop})");
if (proof.Proof == RayProof.Unresolved && proof.Candidate is { } hit)
    Console.WriteLine($"Verified occupied cell {hit.Cell}. Earlier coverage is unresolved.");

CellAddress root = lattice.ResolveFinest(door, 0);
if (closed.SupportsRegionalCells)
{
    OccupiedCount count = closed.CountOccupied(root);
    Span<GridPoint> cells = stackalloc GridPoint[8];
    OccupiedCells copied = closed.CopyOccupied(root, cells);
    Console.WriteLine($"Known occupied: {count.KnownOccupied}, exact: {count.IsExact}. Written: {copied.Written}.");
}

world.StageCell(door, false);
world.Publish();
OccupancyView opened = world.Acquire();
Console.WriteLine($"New {opened.GetCell(door)}, held {closed.GetCell(door)}");
closed = default;
```

`DomainLattice` places roots in a zero-origin domain frame. The example uses 32 finest cells per root axis and a finest cell edge of one domain unit. Stage and ray inputs here are in finest-grid units. A ray starts at `Origin` and evaluates `Origin + Direction * t` for `0 <= t < MaxParameter`. `t` is a parameter, so a direction of `(2, 0, 0)` travels two grid units at `t = 1`. The same gap query with `RayQuery.Any` can return a definite hit when it reaches the occupied door. Check `Proof` and `Stop` before using a candidate as the closest obstruction.

`Compact` is the default and supports count, bounded copying and presence queries. `Lean` supports directed queries and regional classification. `Uniform` also allows replacing authority at every logical depth, including partial unavailable coverage and analytical coarse fills. Use `world.SupportsRegionEdit(depth, authority)` before issuing a profile-dependent replacement. `StageCell` assigns a known state in available coverage. `Discard` clears staged changes.

Own staging on one writer or serialize writer calls. Readers can independently `Acquire()` during staging or publication. Copying a view retains its managed snapshot. Drop all copies when finished, as in `closed = default` or when a reference goes out of scope. The GC can then reclaim unshared backing. `default(OccupancyView)` cannot be queried. For bounded regional output read only `output[..copied.Written]` and use `IsExact`, `Stop` and `SawUnavailable` to interpret the result.

Run the compiled walkthrough and the separate authored integration replay.

```powershell
dotnet run --project examples/Spatial.Occupancy.Sample -c Release -- --quick-start
dotnet run --project examples/Spatial.Occupancy.Sample -c Release
```

[Compiled walkthrough](../examples/Spatial.Occupancy.Sample/QuickStart.cs) · [Complete provisional contracts](R1.8.md)
