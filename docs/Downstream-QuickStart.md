# Downstream wind quick start

## Sandbox.4B-D

Launch the viewer with `-- --continuity --local-wind` and look for **4B-D LOCAL**. Compare Blend 2 at 16 m versus spread off and switch between raw cells and interpolation. Omit `--local-wind` for the frozen control. Early 1 and Early 2 retain their original plane algorithm. The workshop viewer still shows the bounded slice with exterior supply disabled. For outdoor evidence from the full signed world see the [activity map](evidence/sandbox.4b-d/terrain.svg) and [report](Sandbox.4B-D.md). Optional `--batch-trails` changes streakline submission only.

For an explicitly open top use `new SweepOptions(Upstream: 2, BlendOnly: true, Spread: 16, Exterior: true) { Local = true }`. A roof blocks local external supply. Set `Exterior: false` for an unsupplied duct or if open-top exposure cannot be assumed.

## Sandbox.4B

Open **Wind recovery** from the home screen, select **4B Wind recovery** from the original lab, or pass `-- --continuity` to Godot. The view starts with three posts and a horizontal slice. The camera stays fixed in world space when wind reverses. Arrows are raw cell velocities. Brighter warm cells mark faster streams. A gray cell is solid. The thin amber marks are diagnostic tracks.

1. Pause at about 7 s. The first button cycles the posts, workshop, free wall and duct. The next cycles A3, Early 1, Early 2 and Blend 2. Choose A3 with **Spread off** to see the earlier reference. Cycle the spread control through off, 8 m and 16 m. Changing these options restarts the same release sequence.
2. Compare **Raw cells** and **Interpolated**. The velocity grid stays authoritative. The colored paths can differ. Switch **Streaklines** to **Smoke** to change drawing alone. Counters include particles outside the displayed slice.
3. **Close gap** and **Reopen** act on the current geometry, including one post gap. In the workshop use **Block jamb** to close one of six doorway cells. Manual geometry and direction edits keep existing particles and suspend automatic actions. **Restart** restores automatic timing. Step advances 0.1 simulated seconds. The speed button cycles 0.5, 1 and 2 m/s.
4. During automatic playback the opening closes at 8 s and reopens at 12 s. In the workshop it partially closes at 16 s, reopens at 20 s and the wind reverses at 24 s. The laboratory uses a checked 32 × 9 × 22 m slice of the real workshop in a separate sandbox instance. Sandbox.2 remains independently usable.

For the C# example below, choose `new SweepOptions(BeamLayout.Merge, Upstream: 2, BlendOnly: true, Spread: 16, Exterior: true)` only for an exterior reservoir. Use `Exterior: false` for a duct or room. A span specifies metres at this fixture's 1 m resolution. Material exchange uses the frozen incoming plane, followed by a separately accounted background adjustment. Early transfer requires fine layout. Blending and downstream exchange support all three layouts.

[4B findings](Sandbox.4B.md) · [Matched captures](evidence/sandbox.4b/) · [4A reference](Sandbox.4A.md)

## Sandbox.4A controls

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

The bounded experiment expects 1 m cells, a 6-level or deeper lattice, at most 64 × 32 × 64 cells, no local sources and an axis-aligned uniform input matching the box. Use `new SweepOptions()` for A3 with merging. A default-initialized struct has zero-valued options, including the proof budget. Actual early transfer requires fine layout. See the [frozen protocol](Sandbox.4A-plan.md) before interpreting output.
