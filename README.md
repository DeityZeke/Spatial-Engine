# SpatialLab

[Engine direction](PROJECT_MEMORY/ENGINE_DIRECTION.md) · The long-term goal is one ordinary spatial foundation with optional environmental capabilities. Core remains installed and Next is the leading successor candidate. Both can be deployed independently.

**[Environmental Dynamics](experiments/Environmental.Dynamics/README.md)** · Current standalone numerical research, [implementation map](PROJECT_MEMORY/ENVIRONMENTAL_ARCHITECTURE.md) and [ED.1B.3B results](docs/ED.1B.3B.md).

**[Heat Windward's workshop](docs/Bridge.0A.md)** · [Actual game replay](docs/evidence/bridge.0a/workshop.mp4) · Light the stove with E and inspect the two air layers with Survey (I, F7, Temperature). See [controls and save compatibility](games/Spatial.PlayableWorld/README.md).

**[Play Windward](games/Spatial.PlayableWorld/README.md)** · Explore the island on foot in the standalone Godot .NET application. Launch from the repository root with `powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Play.ps1`. [Gameplay video](docs/evidence/pw.0a/trail.mp4) · [Screenshots](docs/evidence/pw.0a)

SpatialLab is a C# spatial engine for locating, sampling, storing, publishing and communicating spatial information across independently implemented systems. Applications can publish immutable occupancy observations and query signed cells, regions and rays. A game or simulation can use continuous geometry, functions, graphs, grids or its own external storage. [Representation independence](SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) applies throughout. Environmental research is one consumer track. Godot is optional.

**Start with Compact** for the installed API. For a new bounded occupancy consumer, compare [Next](examples/Next.Sample/Program.cs) if its coverage and traversal contracts fit. It is a migration candidate. No default has changed.

## Build and verify

From the repository root with [SDK 11.0.101](global.json). The console projects target .NET 11.

```powershell
dotnet build eng/SpatialLab.Runtime.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1
dotnet run -c Release --project examples/Spatial.Occupancy.Sample -- --quick-start
```

The runtime solution builds ten libraries. To depend on occupancy alone, reference [Spatial.Core](src/Spatial.Core/Spatial.Core.csproj). Verification adds the 190-group suite, Next differential and concurrent checks, both occupancy samples, the [independent volume client](examples/Spatial.Volumes.Sample/Program.cs) and the [observation workshop](docs/EF.4C.md). The first occupancy sample prints an unresolved ray, a known candidate and different held and current states. [Full verification](docs/Consolidation.2F-Verification.md) adds research controls, isolated binary clients and the viewer build. The [1B maintenance correction](docs/Architecture-Review.1B.md#baseline-correction-and-reproduction) restored stock full verification without a compiler alias.

## A door with a held observation

```csharp
using SpatialLab;

var lattice = new DomainLattice(5, 5, 5, 5);
var world = new OccupancyWorld(lattice);
GridPoint door = new(0, 1, 1);
world.StageCell(door, true);
var closed = world.Publish();
var region = lattice.ResolveFinest(door, 0);
var count = closed.CountOccupied(region);
var ray = new VoxelRay(new(-10.5, 1.5, 1.5), new(1, 0, 0), 17);
var hit = closed.Cast(ray, RayQuery.Closest);
world.StageCell(door, false);
world.Publish();
var open = world.Acquire();
System.Console.WriteLine($"{closed.GetCell(door)} -> {open.GetCell(door)}");
System.Console.WriteLine($"{count.KnownOccupied} exact={count.IsExact} proof={hit.Proof}");
```

Serialize edits on the writer. Readers keep the view they acquired until they deliberately refresh it. A candidate behind unavailable space may lack proof of being closest. Check coverage and proof before acting. See the [runnable example](examples/Spatial.Occupancy.Sample/QuickStart.cs) and [regional contracts](docs/SpatialKernel-QuickStart.md).

For the independent candidate run `dotnet run -c Release --project examples/Next.Sample`. Its [eight assertions](examples/Next.Sample/Program.cs) cover aligned replacement, a gap, mask, history, closest versus any-hit, attachment and assembly independence.

## Where to go

| Need | Maintained entry point |
|---|---|
| Architecture | [Ownership, dependencies and actual consumers](docs/Architecture-Review.1A.md) · [Core and Next contract differences](docs/Architecture-Review.1A-contracts.md) |
| Volumes and channels | [Register, discover and restore overlapping volumes](docs/EF.4A.md) with the optional [Spatial.Volumes](src/Spatial.Volumes/Spatial.Volumes.csproj) library |
| Observations | [Resolve external providers and prepare typed observations](docs/EF.4C.md) · [Interactive workshop](docs/evidence/ef.4c/workshop.html) |
| Application developer | [Public contracts, ownership and glossary](docs/Consolidation.2F-Dependencies.md) · [Implementation matrix](docs/Consolidation.2F-Inventory.md) |
| Visual demonstration | [Godot launch and controls](docs/LABS.md) · [Independent HeatRoom](experiments/HeatRoom/README.md) |
| Architecture | [Principles PDF](SpatialLab-Design-Principles.pdf) · [Design reference](SPATIALLAB_DESIGN_REFERENCE.md) |
| Costs and limits | [Performance reference](docs/PERFORMANCE.md) · [Offline dashboard](docs/evidence/consolidation.2e/index.html) |
| Reproduction | [Historical archive](docs/Consolidation.2F-Archival.md) · [Method](SpatialLab-Experiment-Method.md) · [Earlier commands](README-HISTORY.md) |
| Research | [Future questions](docs/RESEARCH.md) · [Consolidation outcome](docs/Consolidation.2F.md) |
| Resuming development | [Short handoff](PROJECT_MEMORY/HANDOFF.md) |

The numbered reports describe particular experiments. Proposals are possible future work. Neither changes the installed API.
