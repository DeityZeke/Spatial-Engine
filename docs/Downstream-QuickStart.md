# Downstream wind quick start

Open **Downstream wind** on the SpatialLab home screen or launch the viewer with `-- --downstream`. The first control cycles A3, early redistribution at 1–4 cells and two-cell directional blending. Compare 7.9 s (open), 8.1 s (closed) and 12.1 s (reopened). **Close gap** or **Open gap** switches to manual edits. **Replay** restarts the automatic schedule. **Pause** and **Step 0.1 s** help inspect the turn. The left panel shows the last turning layer. The right panel shows the center slice. Counts include all releases, including off-slice ones. Smoke changes presentation only. Raw cells and interpolation restart the same deterministic releases.

The approved upstream comparison is the freestanding wall at fixed inflow. The viewer's other settings are exploratory. A stationary point in front of a wall can represent opposite routes that cancel. Particles carry no mass and the constant-speed jet does not model recovery.

## Independent C# caller

Reference Spatial.Flow and Spatial.Core. This example uses an empty metre grid and uniform +Z input. Use the [sample project](../examples/Spatial.Downstream.Sample/Program.cs) for a full wall example and verification. The [scene](../fixtures/Downstream/WindScene.cs) and [tracks](../fixtures/Downstream/WindTracks.cs) compile outside the solver.

```csharp
using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

var grid = new DomainLattice(6, 6, 6, 6);
var solids = new OccupancyWorld(grid);
var source = FlowSource.Uniform(grid, Vector3.UnitZ);
var active = new ActiveLocalFlow(new LocalFlowField(new FlowField(source, 0, 4, 4)));
var wind = new DownstreamWind();
var bounds = new WindBox(-5, -5, 11, 11, 17);
var options = new SweepOptions();
var before = wind.Bind(solids.Acquire(), active.Acquire(), bounds, options, out _);
var point = new Vector3(.5f, .5f, 8.5f);
solids.StageCell(new GridPoint(0, 0, 8), true);
var after = wind.Bind(solids.Publish(), active.Acquire(), bounds, options, out _);
if (before.Sample(point).State != AirState.Exposed ||
    after.Sample(point).State != AirState.Solid) throw new InvalidOperationException();
```

The single writer owns geometry publication and rebinds immediately on change. Acquire the returned view once per consumer batch. `SamplePositions` fills caller storage. Check the state before using velocity. A solid is excluded, still air is resolved and an unresolved answer requires new evidence. Old views remain valid only for their own input pair. No automatic tracking of mutations across independent writers is provided.

The bounded experiment expects 1 m cells, a 6-level or deeper lattice, at most 64 × 32 × 64 cells, no local sources and an axis-aligned uniform input matching the box. Use `new SweepOptions()` for A3 with merging. A default-initialized struct has zero-valued options, including the proof budget. The diagnostic upstream option requires fine layout. See the [frozen protocol](Sandbox.4A-plan.md) before interpreting output.
