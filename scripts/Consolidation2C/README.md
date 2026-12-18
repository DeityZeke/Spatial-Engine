# Environmental Activity Lab

Run from the repository root on the recorded Windows host. Open `tools/Spatial.Viewer/ActivityLab.tscn` in Godot Mono and run the current scene, or launch directly.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe' --path tools/Spatial.Viewer res://ActivityLab.tscn
```

Left and right advance sparse and virtual layered owners together. The free camera traverses a 10 × 13 × 10 m crop ray-marched from their scalar volumes. The bounded texture is display work only. Interpolation, opacity and colors are presentation choices. The rest of the selected domain remains queryable by the owner. Neighbor rooms are off-crop.

* Brackets cycle all fifteen presets, starting on 03. Space pauses, period steps, F cycles 1×/2×/4× requested playback. R resets. Tab swaps the inspected owner. Right drag looks, WASD and Q/E fly, C restores the camera.
* Click the floor to move source one. Shift-click places the second. 1 and 2 toggle them. Minus and equals change emission per source. J/K raise/lower decay. G adds prescribed drift, T increases prescribed rise. O toggles the hatch and I toggles windows in rooms. Automatic schedules can move a source or change the hatch.
* U changes extent and Y cycles 0.25, 0.5 and 1 m pitch. Both restart the preset. Quarter-meter geometry queries resolve to immutable meter solids. L explicitly toggles a **lossy** per-cell mass cutoff below 1e−6. Only preset 08 starts with this enabled. Exact preview pauses above 100,000 active cells. Reset or enable charged removal to continue. Playback can slow under high load.
* M and Shift-M cycle volume, lattice, physical blocks, inherited space, inactive history, active cells, receiving cells, transfer donors, compressed blocks, removed blocks, new blocks, exterior, published blocks and geometry. X cuts the volume. Events show the most recent step and are suppressed on history. Block colors mark support, including subvisual tails. Donors are cells participating in real transfers, without vector magnitude. The historical overlay displays frozen inventory. No occupied block sleeps in the active solver.
* B saves a pair of views. H toggles live and held displays. The right column stays live and reports held age, event totals, array payloads and last-step timings including diagnostics. Held and current scalar bytes can alias on reuse. Shared provider counters are illustrative. Do not compare display timings with canonical workers.

## Suggested sequence

Pause 02 after a few steps. Use storage, bookmark, then advance and switch to receiving cells. Toggle history. In 07 watch the hatch close on step 18, inspect exterior, then try 08 for charged loss and reopening at 106. Compare 05 restored deep mass against 14 uniform slabs. In 15 compare rays and suffixes in the geometry view. Presets in order are empty, corner, free plume, ceiling, deep, dry roof, wet closure, removal and restart, moving, twin, neighbors, large, crosswind, slab and shelter.

[Rendered example](../../docs/evidence/consolidation.2c/Visual/scene-9.png) · [Report](../../docs/Consolidation.2C.md)

## Reproduction

Use a new output path per launch group. The archived failed shader compilation is kept separately and should not recur. Quick runs numerical checks. Standard includes the supplementary support family. Research includes steady tails, memory and pacing. The independent confirmation is a separate family. The historical groups and builds are outside the experimental budget.

```powershell
$base='artifacts/recheck2c'
foreach($tier in 'Quick','Standard','Extended','Research','Visual'){
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2C/Run.ps1 -Tier $tier -Output "$base/$tier"
}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2C/Run.ps1 -Family confirm -Output "$base/Repeat"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2C/Report.ps1 -Source $base -Dest "$base/report"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2C/Report.ps1 -Source docs/evidence/consolidation.2c -Dest artifacts/2c-report
```

Last command rebuilds the archived report only. For regression use `scripts/Consolidation1B/Run.ps1` with Quick and Historical separately, `scripts/Consolidation2B/Run.ps1` Quick, and Release Next.Tests with proof and concurrent arguments. The dashboard is self-contained and reads no external services.
