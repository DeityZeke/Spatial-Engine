# Working in SpatialLab

Choose the smallest selection that covers your consumer. Start with [the editor solution](../eng/SpatialLab.Current.slnx), [current examples](../eng/Current.md) and [offline component inspector](evidence/architecture.1d.3b.3/index.html). The [checkpoint report](Architecture-Review.1D.3B.3.md) records measurements. The [design reference](../SPATIALLAB_DESIGN_REFERENCE.md) explains semantics.

## Development and deployment

Run these commands from a checkout with Git, Windows PowerShell and the [pinned SDK](../global.json). Use a fresh output path. Source exports use committed files and exclude historical results. In an exported Current tree run the last two commands directly. Ordinary use requires no game installation.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Export-Spatial.ps1 -Selection Current -Output artifacts/dev
Set-Location artifacts/dev/tree
dotnet build eng/SpatialLab.Current.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Selection Supported
```

For library-only exports replace Current with Occupancy, Objects, Volumes, Observations, Foundation, Dynamics or Supported. Core and Compatibility are separate legacy exports. Build the selected csproj or matching solution in tree. Reference its project for source development or copy the matching net11.0 Release DLLs together for deployment. Consumers supply the .NET runtime. [Spatial examples and coordinate limits](SPATIAL_FOUNDATION.md) · [Numerical examples and units](ENVIRONMENTAL_DYNAMICS.md).

| Selection | What to ship or open | Status and ownership |
|---|---|---|
| Occupancy | Spatial.Core.Next alone | Ordinary signed cell occupancy and immutable readers. Keep exact geometry with its owner |
| Objects, Volumes, Observations | Spatial.Objects alone, add Spatial.Volumes, add Spatial.Observations respectively | Optional identity, associations and prepared access. No occupancy requirement |
| Foundation | All four spatial libraries | Shared ray source compiled into Next. No Core binary |
| Dynamics | Dynamics alone | Prescribed velocity, axes, HeatPair and HeatBalance. Caller owns the state and clock |
| Supported | Foundation plus Dynamics | Five independent or composable libraries |
| Current | Supported plus examples, proof projects and API inspector | Development only. Next.Sample is a separate DLL client run after the build |
| Core, Compatibility | Original Spatial.Core or ten-project SpatialLab.Runtime | [Retained requirements](SPATIAL_COMPATIBILITY.md). Includes original environmental capabilities in the latter selection |
| Full checkout | Root SpatialLab.slnx plus explicitly invoked hosts | Lab, cross-generation checks and historical comparisons. The root solution alone cannot exercise them all |

## Verification

Run `powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Selection Supported` from the checkout. Replace Supported with a selection below. Use a fresh `-Output artifacts/review1` for historical or complete runs.

| Selection | Executed coverage |
|---|---|
| Spatial | Foundation Release, Next proof (point, region, mask, ray), concurrent publication, DLL sample, volume, editable voxel and free-form panel samples |
| Supported | Spatial plus [public Dynamics suite](../eng/Verify-Dynamics.ps1), signature and dependency inspection against [manifest](../eng/Dynamics/Public.txt), independent heat and velocity, composed observation |
| Research | Experimental Dynamics.Next build and [current quick numerical suite and example](../experiments/Environmental.Dynamics/Verify.ps1) |
| Compatibility (also no arguments) | Runtime Release, Spatial.Tests, Next proof and concurrent, original and Next occupancy, volume and Flow observation samples |
| Archive | [Foundation recovery](../archive/Foundation/README.md) plus Dynamics -History including nested atmospheric source recovery, before/current evidence, contracts, prior, islands and sections |
| Complete | Existing `-Full` plus Supported, Research and Archive. Includes the original tests, examples and publication checks via Full. Does not run timing campaigns or launch games |

Use `-Full` alone for [cross-generation verification](../scripts/Consolidation2E/Verify.ps1). It builds the root solution, Viewer (Godot .NET SDK required), Consolidation 1B, 1G, 2A–E tools, HeatRoom, Activity and scaling/draft controls. It runs correctness, publication, Activity and public integration checks. The wrapper adds RoomHeat materials, strict PrivateMath, stored report verification, Detail and the compatibility examples. Keep those script paths and evidence fixtures together. The 3B.2 distribution script now uses the permanent inspector. Reproduce historical script layouts at their original commits. Windward has its own build and [isolated replay](../tests/Windward.Replay), separate from engine verification.

## Implementation dispositions

* **Maintained** · src/Spatial.Core.Next, Objects, Volumes, Observations, shared ray code and experiments/Environmental.Dynamics. Use eng for permanent checks. Current examples demonstrate separate ownership. Preserve the [compatibility register](SPATIAL_COMPATIBILITY.md) and existing API names.
* **Active experimental** · inside that same Dynamics assembly and its sibling Next adapter, Tests and Check projects. Keep the Frozen projects as historical comparison clients. A move would break relative consumers including Windward and distribution recipes. Keep the single owner and six existing friend grants. Do not infer support from availability in a binary.
* **Compatibility and controls** · original libraries, mixed samples, Spatial.Reference, hardware and benchmark controls, Viewer, PrivateMath and RoomHeat. Keep proof, material and independent clients. Viewer and Windward are separate integrations. Windward retains its own paths, game policy and saves.
* **Research references** · unpromoted architecture and layout studies, hybrids, candidate generators and checkpoint scripts. Keep when full checks reach them or independent, complete recovery has yet to be proved. [Previous dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md) and [research index](RESEARCH.md) preserve adverse results.
* **Historical** · [three indexed recovery units](../archive/README.md). EF.0–3C research hosts are archived together. EF.4 identity, ports and observations remain live. Keep the original recorded evidence, visualizations and negative controls. Disposable local outputs belong in ignored artifacts.
* **New work** · use the existing owner for bounded operators and a separate experimental client for competing controls. Record intended lifetime and review it under the [method](../SpatialLab-Experiment-Method.md). Follow the [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence).

### Numerical ownership inside experiments/Environmental.Dynamics

| Files | Responsibility |
|---|---|
| PrescribedVelocity, Velocity, HeatPair | Public movement, basis and thermal path plus private compatibility operations. Only [declared members](../eng/Dynamics/Public.txt) are supported |
| Geometry, SectionGrid, Forcing | Domain, section layout and forcing inputs |
| Inventory, ScalarFlux, Transport, Diffusion | Experimental quantities, transport and diffusion |
| Sections/State, Advance, Continuity, Flux, Measurements, Mixing, Momentum, Pressure | Section state, stepping, conservation, diagnostics, closures and pressure work |
| Island/Atmosphere, Exchange, Lid, Observation, Physics, Restart, Stats, Terrain | Atmospheric evolution, exchange, boundary, observation, persistence, diagnostics and geometry |

Check actual dependencies by project in the inspector. Preserve [operating limits](../PROJECT_MEMORY/ENVIRONMENTAL_DYNAMICS.md). Supported operations require neither the atmospheric experiments' historical sources nor a spatial, scheduling or game dependency.
