# Laboratory catalog

Build the C# viewer with Godot 4.7.2 Mono and the pinned .NET SDK. Open the viewer project or launch a scene directly. The default home retains the original tabs. Buttons across the top open simulations, grouped comparisons and the independent HeatRoom recording. Standalone scene choices start a separate process. Close that window to return to the original one.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
$godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe'
& $godot --path tools/Spatial.Viewer
& $godot --path tools/Spatial.Viewer res://ConsolidationLab.tscn
& $godot --path experiments/HeatRoom/Player
```

![SpatialLab home, door corridor and grouped navigation](evidence/consolidation.2f/labs/capture/rendered/home.png)

For a named scene use the same command as ConsolidationLab with the indicated name. For a switch use the default project command followed by `--` and the switch. Simulations and diagnostic stepping below execute locally unless explicitly labeled recorded.

| Route | Owner and purpose | What to try and what to expect |
|---|---|---|
| Main · Door corridor and Single block | Core and dense reference, early occupancy diagnostics | Stage a door then publish. Compare trace and held state. Toggle a slice cell. This is a small fixture. |
| Main · Scenarios through Occupancy API | R1 historical storage, aggregates, layouts, proof and publication | Select tabs using the scroll arrows. Inspect counters, unavailable evidence and representations. Diagnostic cost includes display work. |
| Engine · Ordinary occupancy · ConsolidationLab | 2A ordinary comparisons | Pause and Step through the doorway or held reads, then Reset. Compare physical bytes and answers. Display counters do not replace timing tapes. |
| Engine · Independent modules · ModuleLab | 2B public consumers | Choose wind and temperature inputs, switch diagnostics and step. Missing and zero inputs have distinct semantics. |
| Engine · Smoke activity · ActivityLab | 2C and 2D sparse Activity | F2 toggles comparison. Brackets change scene, M changes mode, O changes roof. Compare local work and held views. Restored C3 and live fine states have distinct clocks. |
| Sandbox · --sandbox | Sandbox.0–2 live camera, terrain and particles | Navigate and edit geometry. Review shelter in the [responsive guide](Responsive-QuickStart.md). Tracers do not certify mass conservation. |
| Thermal · --thermal | Sandbox.3 heat | Inspect heater and material response using the [thermal guide](Thermal-QuickStart.md). Conduction alone cannot demonstrate a circulation loop. |
| Smoke · --smoke | Sandbox.6 accumulation and ventilation | Follow the [smoke controls](Smoke-QuickStart.md). Restored layers supply repeatable hatch starts. |
| Main · Wind, shelter and AHFF tabs | R2 and AHFF controls | Compare direction, shelter and [active fields](AHFF-Active-QuickStart.md). Velocity is independent of compatible transport. |
| Specialists · Fine detail · DetailLab | 1G mixed storage | Change build and detail state. Compare the fine aperture and ordinary mask. A remote exception may slow traversal. |
| Specialists · Microvoxels · MicroLab | 1D Path C | Move with WASD and inspect individual exceptions and virtual detail. Restricted directional proof. |
| Specialists · Adaptive chunks · ChunkLab | 1C and 1C-L | Inspect chunk selection, local storage and ray visits. Historical code is linked into this viewer. |
| Research · --advection | Sandbox.5 conservative transfer | Compare contact and opening outcomes against the [advection reference](Sandbox.5A.md). Bounded fixtures only. |
| Research · --downstream, --continuity | Sandbox.4 behavior | Inspect passage and wake recovery with [downstream controls](Downstream-QuickStart.md). E3 and E16 differ. |
| Research · --refinement, --scaling | Sandbox.4B structural diagnostics | Follow [refinement](Refinement-QuickStart.md) and [scaling](Scaling-QuickStart.md). Structural counters alone do not measure complete field cost. |
| Research · --wind-web | G0 diagnostics | Inspect graph edges using the [web guide](WindWeb-QuickStart.md). Runtime value remains open. |
| History · HybridLab and OrdinaryLab | 1E and 1F comparisons | Select alternatives and inspect ownership, held data and application steps. These predate Next. |
| HeatRoom replay · independent Player | Recorded heater and circulation | Space pauses, seek on the timeline, Up/Down changes speed, V toggles arrows. Compare the ceiling and section at 12–30 s, 1100 s and cooldown. Interpolated playback runs no solver. |

HeatRoom appears only when its project and recording are available. The [independent experiment](../experiments/HeatRoom/README.md) can regenerate the recording. [Verified captures and logs](evidence/consolidation.2f/labs/) · [2E plots](evidence/consolidation.2e/index.html) · [Earlier launch switches](../README-HISTORY.md).
