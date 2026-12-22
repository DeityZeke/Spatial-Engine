# Spatial.Core.Next

For source packaging include [CellRayStepper.cs](../Shared/CellRayStepper.cs) at the sibling path used in the project. The project links that one source file and defines `SPATIAL_NEXT_STEPPER` to select Next's own types. A custom source build needs both settings. A binary client still needs only Spatial.Core.Next.dll. Run [PrivateMath](../../tests/PrivateMath/) and both occupancy suites after editing the shared file.

[Current ordinary spatial occupancy](../../docs/SPATIAL_FOUNDATION.md) for .NET 11. Reference Spatial.Core.Next.csproj or its compiled DLL. No initialization service or dependency on the compatibility Core. [Executable binary client](../../examples/Next.Sample/Program.cs) · [Compatibility](../../docs/Consolidation.2A-Compatibility.md)

```csharp
using Spatial.Next;
using static Spatial.Next.PointOccupancy;

var world = new OccupancyWorld();
world.Replace(new(0, 0, 0), 8, Occupied);
world.Set(new(-1, 0, 0), Nonresident);
var wall = world.Publish();
var local = wall.Resolve(default);
world.Set(default, Empty);
var previous = world.Acquire(); // still wall
var current = world.Publish();

var region = current.Classify(default, 8);
var (count, gap) = current.Count(default);
var (solid, unknown) = current.Mask(default);
var beforeEdit = local.GetCell(default);
var bounds = new GridBounds(new(-16, -16, -16), new(16, 16, 16));
var ray = new VoxelRay(new(-2, .5, .5), new(1, 0, 0), 12);
var result = current.Cast(bounds, ray, RayQuery.Closest);
```

* Positions address integer cells in [−2^51, 2^51) per axis. Choose cell units and origin in the caller. Floor continuous positions. The upper face belongs to the next cell. Missing entries mean known empty. Use Nonresident explicitly for unavailable support. Replace overwrites **all** values, including gaps, within a cube of edge 4, 8 or 16. Arbitrary origins work. SetCells accepts a read-only span of positions sharing one state. Keep that input stable during both validation and staging. Consecutive positions in one region reuse a patch. Aligned writes replace whole words.
* Serialize all writes, Discard and Publish on one owner. Last assignment wins. Discard abandons the pending batch. Acquire reads the latest immutable reference from any thread. No changes, including cancellation, preserve object identity. Key caches by the observation or by world identity and revision together. Release historical data by dropping all references, including local readers.
* GetCell returns one of three states. Resolve once for repeated reads in one aligned 16-cell region. Check Contains before moving to another region. The handle always reads the old contents. Classify, Presence, Count and Copy require aligned 4, 8 or 16 cubes. Count includes only known occupied cells. Gap prevents an exact total. Presence can prove a positive despite a gap. Copy emits x-fast, then y, then z. Check Stop and SawUnavailable before treating a prefix as complete. It checks gaps through the whole last examined row.
* Mask starts at any valid origin and covers 4³ cells. Bit x + 4y + 16z in solid or unknown describes one cell. A material consumer can store solid directly only after checking unknown or explicitly handling unavailable cells. Attach fine readings separately under a coherent observation. Base bits do not certify a refined cell.
* Cast uses a half-open, 16-aligned finite box and the interval [0, MaxParameter). A hit after a gap is a candidate with unresolved closest proof in the example. Any can prove existence without returning a witness. Inspection depth below 4 stops at a resident region. Work limits count tested traversal intervals, so different traversal policies can stop at different points. A miss applies only inside the requested box. Use ordinary representable double coordinates with distinct boundary times for ray work. Extreme precision is unqualified.
* Direct is the default. Travel.Clip bounds traversal by resident support. Travel.Coarse adds a membership summary for long sparse gaps. Both incur maintenance on membership changes. Measure and Describe are diagnostics, excluded from ordinary queries.
