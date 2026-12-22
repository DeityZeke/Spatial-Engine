# Spatial Core · current developer guide

For optional [Environmental Dynamics](ENVIRONMENTAL_DYNAMICS.md), use the independent Dynamics export or the Supported selection and eng/SpatialLab.Supported.slnx. Foundation stays spatial-only. Neither owner references the other.

Choose [Spatial.Core.Next](../src/Spatial.Core.Next/Spatial.Core.Next.csproj) for ordinary occupancy. Its namespace is `Spatial.Next`. Use [Spatial.Core](SPATIAL_COMPATIBILITY.md) when you need its lattice, inherited regions or specialized proofs. Both are supported.

## Build and run

Use the exact [.NET 11 SDK](../global.json) 11.0.101. From the repository root run

```powershell
dotnet build eng/SpatialLab.Foundation.slnx -c Release
dotnet run -c Release --project examples/Spatial.Voxel.Sample
dotnet run -c Release --project examples/Spatial.Panels.Sample
```

The first example needs occupancy alone. The second composes all four projects. No Godot, numerical simulation, archive, generated research input or external package is needed. An ordinary .NET 11 console program with implicit usings enabled and a project reference to Spatial.Core.Next.csproj can use this complete program.

```csharp
using Spatial.Next;
using static Spatial.Next.PointOccupancy;

var world = new OccupancyWorld();
GridPoint door = new(-1, 0, 0);
world.Set(door, Occupied);
var closed = world.Publish();
world.Set(door, Empty);
var open = world.Publish();
var box = new GridBounds(new(-16,-16,-16), new(16,16,16));
var ray = new VoxelRay(new(-4,.5,.5), new(1,0,0), 8);
Console.WriteLine($"{closed.Cast(box,ray).Proof} then {open.Cast(box,ray).Proof}");
```

Expected output is `Hit then Miss`. See the [full signed example](../examples/Spatial.Voxel.Sample/Program.cs), [editable tunnel](../examples/Spatial.Voxel.Sample/Tunnel.cs), [panel example](../examples/Spatial.Panels.Sample/Program.cs) and [offline replay](evidence/architecture.1d.3b.1/index.html).

## Copy only what you need

From a Git checkout export a committed revision to a fresh output. The zip and extracted tree contain the same files. Keep the relative paths, including src/Shared where selected.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Export-Spatial.ps1 -Selection Occupancy -Output artifacts/my-export
Set-Location artifacts/my-export/tree
dotnet build src/Spatial.Core.Next -c Release
```

For DLL distribution take the required assemblies from each project's `bin/Release/net11.0`. Add ordinary compiler references with HintPath and copy-local enabled. Deploy those DLLs beside your executable. No runtime sources or friend privileges are needed. The runtime is .NET 11. Use the same assembly versions together.

| Selection | Build target in tree | Copy these DLLs, names prefixed Spatial. |
|---|---|---|
| Occupancy | src/Spatial.Core.Next | Core.Next |
| Objects | src/Spatial.Objects | Objects |
| Volumes | src/Spatial.Volumes | Volumes, Objects |
| Observations | src/Spatial.Observations | Observations, Volumes, Objects |
| Foundation | eng/SpatialLab.Foundation.slnx | Core.Next and the three options for an all-capabilities app |
| Core | src/Spatial.Core | Core for legacy occupancy |
| Compatibility | eng/SpatialLab.Runtime.slnx | Ten-library selection. Deploy only the applicable [closure](SPATIAL_COMPATIBILITY.md). |

The original project directory alone omits a private file. Use the bundle. Build the wider research solution with `dotnet build SpatialLab.slnx -c Release` in the full checkout. See [verification](Architecture-Review.1D.3B.1.md).

## Query and edit contracts

* Serialize one writer. Set, SetCells and Replace stage changes. Keep input spans stable. Discard cancels pending edits. Publish releases one immutable view. A semantic no-op can return the same instance. Concurrent readers acquire once per consistent read phase. Hold a view for history, release references to permit reclamation. Revalidate resolved local blocks when either root or required publication changes. Revisions alone do not identify a world.
* Signed integer components span [−2⁵¹, 2⁵¹). A cell includes its lower planes and excludes its upper planes. Units and frame are application-defined. Convert ray origin and direction together. A 16³ root uses floor division even below zero.
* Absent roots are known empty. Set Nonresident to mark unavailable support. Classify, Count, Presence and Copy take aligned 4, 8 or 16 cell cubes. Replace permits offsets. Check classification, Count.Gap and Copy.IsExact before claiming a complete answer. Copy orders X fastest, then Y, then Z.
* Mask accepts any valid 4³ minimum. Bit x+4y+16z indexes relative coordinates. Test gaps separately from occupancy. Never read an unknown zero as air. Split larger boxes explicitly where semantics permit.
* Cast clips to a finite half-open box with 16-aligned planes and parameter [0, MaxParameter). A candidate behind a gap may lack closest proof. Any may establish existence alone. Check Proof, Stop and EarlierGap. Budget counts physical traversal work and depends on policy. Inspection depth below four can stop before resolving occupancy. A miss only covers the requested support.
* Direct is the default. Clip and Coarse help some long rays. Removing any extremal root can rescan all survivors, even at the centre of shallow terrain. One edit copies its affected directory partition. See [measured limits](Architecture-Review.1D.3B.1-performance.md).
* Register overlapping boxes and paths independently of occupancy. [Volumes](../examples/Spatial.Volumes.Sample/QuickStart.cs) associates identities and channel permissions. [Observations](../examples/Spatial.Observations.Sample/QuickStart.cs) checks age, geometry and provider identity. Keep exact pieces and connectivity authoritative in their respective owners. A coarse occupied tile may contain a perfectly open narrow bore.
