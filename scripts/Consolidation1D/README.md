# MicroLab and the independent Path C experiment

[Results](../../docs/Consolidation.1D.md) · [Offline dashboard](../../docs/evidence/consolidation.1d/index.html) · [Raw files](../../docs/evidence/consolidation.1d/) · [Architecture](../../docs/Consolidation.1D-Architecture.md)

## Open MicroLab

Use PowerShell at the repository root, .NET 11 and Godot 4.7.2 Mono. Leave the normal project entry scene unchanged.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://MicroLab.tscn
```

* Choose Doorway. Middle drag orbits, right drag looks around, WASD flies, Q/E move down/up, wheel zooms. Home restores the overview. Click a block to probe it or Shift-click the horizontal plane at selection height. Use XYZ buttons for exact moves and Focus for small detail. The editable volume is the near 16 m root.
* Toggle Door. Compare Logical, Records and Payload. Records draws the resident outline and boxes for brick ranges backed by bytes or unknown coverage. Sparse cell lists have a range for each nonempty brick, without allocating one physical array per box. Payload expands explicit cells and shows inverse exceptions in gold. Inherited displays default sites. Depth exposes the base with smaller markers and overlays fine records. Base cells can occlude fine markers. Focus and orbit to inspect. Gaps shows unknown in violet.
* Compare Cluster and Scatter at 64 sites. Inspect the local word, byte offset and L2 payload reference. An offset is relative to the payload array excluding its header. L2 is reconstructed from the identical near base only. Excludes overlays and distant residents.
* Branch starts at 0.25 m. Use Finer + and Remove to cut a smaller hole. Focus on it, then Place to restore it. Choose Coarser and replace an enclosing volume to clear inherited detail. Fill region and Clear root apply to the whole selected root. Single, Hole and Dense isolate other encodings. Each preset resets history. Older and Newer select up to nine views. The revision button returns to latest. Editing always affects latest. Changes highlights changed base bricks against the previous view. Fine records are drawn separately. Writer and change counters refer to latest publication.
* Long ray compresses 1,048,576 m into a strip, with one marker per visited coarse region. Step or Play enters Query mode. Speed cycles through rates. Short rays sample the selected row along +X and stop unresolved on fine regions. Fields combines 4 m integer values and 0.25 m occupancy. Axis + cycles all eight XYZ masks. Scalar color indicates the exact stored value mapped onto a blue-to-gold ramp.
* The panel reports tracked value and coverage bytes, structural estimates and staging capacity. Old structural sums double-count shared arrays and exclude runtime overhead. Use the dashboard for measured ownership. Ray and visual counters are diagnostics. The displayed 3D scene is an inspection aid, including literal base words and markers for edits. It does not mesh the exact subtracted fine geometry.

## Reproduce

```powershell
$h = 'scripts/Consolidation1D'
$r = 'artifacts/micro-repeat'
& "$h/Run.ps1" -Tier Quick -Output "$r/quick"
& "$h/Run.ps1" -Tier Extended -Output "$r/memory"
& "$h/Run.ps1" -Tier Standard -Output "$r/timed"
& "$h/Run.ps1" -Tier Research -Output "$r/audit"
& "$h/Run.ps1" -Tier Visual -Output "$r/visual"
& 'scripts/Consolidation1B/Run.ps1' -Tier Quick -Output "$r/verify"
& 'scripts/Consolidation1B/Run.ps1' -Family controls -Output "$r/history"
& "$h/Report.ps1" -Source $r -Dest "$r/report"

# Offline only, reproduce the six committed report outputs
& "$h/Report.ps1" -Source docs/evidence/consolidation.1d -Dest artifacts/micro-offline
```

Choose fresh output folders. Use an execution policy allowing local scripts and pass `-Godot` for another executable path. Keep the visual and history directories as named to compare replays and historical data. Quick runs exhaustive checks, fixture preflight and [public client](../../experiments/Micro.Sample/Program.cs). Standard uses three separate timing processes per family. To select one, use `-Family queries`, masks, changes, scale, detail, rays or consumers. Extended runs two memory workers. Research runs replicated scalar ownership and separate instrumented latency diagnostics. Visual runs headless then rendered. All combines the new lanes. Run serially on an idle host. No simulation or external profiling is needed.

The dashboard runs from disk. Compare lets you change workload, operation, case and reference. The plotted values include descriptive and unstable results. Check Quality and screens.csv before drawing conclusions. C is Path C. Cells disables its ranked words. A0/A1/A2 are Compact/Lean/Uniform, A3 fixed published chunks. In rays only, L20–L22 and C0–C2 use suffixes for direct, clipped and coarse modes. Trim is the controlled L2 staging diagnostic. The original scalar live deltas in memory workers are invalid. Use fields in audit workers instead. [Frozen plan](../../docs/Consolidation.1D-plan.md) covers stop conditions and limits.
