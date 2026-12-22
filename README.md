# SpatialLab

**[Start developing](docs/WORKSPACE.md)** · Open [SpatialLab.Current.slnx](eng/SpatialLab.Current.slnx) for the five libraries, examples and checks. [Export a standalone workspace](eng/Current.md) · [Inspect dependencies offline](docs/evidence/architecture.1d.3b.3/index.html) · [Recover historical implementations](archive/README.md) · [Research and evidence](docs/RESEARCH.md)

**[Spatial Core quick start](docs/SPATIAL_FOUNDATION.md)** · Use `Spatial.Core.Next` for ordinary occupancy. Objects, Volumes and Observations are optional. [Compatibility register](docs/SPATIAL_COMPATIBILITY.md) · [Engine direction](PROJECT_MEMORY/ENGINE_DIRECTION.md)

**[Environmental Dynamics quick start](docs/ENVIRONMENTAL_DYNAMICS.md)** · Sample prescribed velocity or advance two thermal capacities independently. [Offline demonstration](docs/evidence/architecture.1d.3b.2/index.html) · [Qualification](docs/Architecture-Review.1D.3B.2.md) · [Experimental capabilities](PROJECT_MEMORY/ENVIRONMENTAL_ARCHITECTURE.md)

**[Windward on Next and Dynamics](docs/PWED.0A.md)** · Check the courtyard vane, light the stove with E and change the outside temperature in Survey (I, F7, Temperature). See [controls and separate saves](games/Spatial.PlayableWorld/README.md).

**[Play Windward](games/Spatial.PlayableWorld/README.md)** · Explore the island on foot in the standalone Godot .NET application. Launch from the repository root with `powershell -NoProfile -ExecutionPolicy Bypass -File .\games\Spatial.PlayableWorld\Play.ps1`. [Gameplay video](docs/evidence/pw.0a/trail.mp4) · [Screenshots](docs/evidence/pw.0a)

SpatialLab is a C# spatial engine for locating, sampling, storing, publishing and communicating spatial information across independently implemented systems. Applications can publish immutable occupancy observations and query signed cells, regions and rays. A game or simulation can use continuous geometry, functions, graphs, grids or its own external storage. [Representation independence](SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) applies throughout. Environmental research is one consumer track. Godot is optional.

## Build and verify

Use [.NET SDK 11.0.101](global.json) from the repository root.

```powershell
dotnet build eng/SpatialLab.Foundation.slnx -c Release
# Include independent environmental operations
dotnet build eng/SpatialLab.Supported.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Selection Supported
dotnet run -c Release --project examples/Spatial.Voxel.Sample
dotnet run -c Release --project examples/Spatial.Panels.Sample
```

[Export source](eng/Export-Spatial.ps1) · [Publication inspector](docs/evidence/architecture.1d.3b.1/index.html) · [Qualification report](docs/Architecture-Review.1D.3B.1.md)

For the ten-library compatibility build use `dotnet build eng/SpatialLab.Runtime.slnx -c Release`. [Original occupancy quick start](docs/SpatialKernel-QuickStart.md). Run `powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1` for compatibility and cross-generation verification. Add `-Full` for research controls, isolated binary clients and viewer verification.

## Where to go

| Need | Maintained entry point |
|---|---|
| Architecture | [Current foundation](docs/SPATIAL_FOUNDATION.md) · [Historical ownership survey](docs/Architecture-Review.1A.md) · [Core and Next contract differences](docs/Architecture-Review.1A-contracts.md) |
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
