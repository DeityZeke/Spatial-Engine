# Consolidation.1C | Run the lab and repeat comparisons

[Review](../../docs/Consolidation.1C.md) · [Offline dashboard](../../docs/evidence/consolidation.1c/index.html) · [Plan](../../docs/Consolidation.1C-plan.md)

### Inspect a publication

Open tools/Spatial.Viewer in Godot 4.7.2 Mono, build, open ChunkLab.tscn and press F6. The existing project entry scene stays unchanged. From repository root in Windows PowerShell with .NET 11 installed you can also run

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer res://ChunkLab.tscn
```

* Use **Islands** and compare **T0**, **T1** and **T2**. The +X ray begins at (.5, 7.5, 7.5). A cell off the ray holds the near boundary in place. Select **Toggle mid blocker** to insert or retire the x=4,104 obstruction. Compare the candidate and prior candidate. **Approach** removes the near anchor. **Unknown** places a 4³ unavailable brick ahead of the distant target.
* Click the horizontal strip or a location shortcut to select one 16³ chunk. Click the XY grid to place or remove a cell. Scroll to change Z. Unavailable cells are protected. Compare the previous and current view using the toggle over the slice. Gold outlines mark changed cells. The counters and traversal show current state.
* In **Threshold** click the top-right cell at Z 7 to switch between 255 and 256 occupied cells. Repeat on **Full** to see a hole. **Cluster** and **Scatter** use the same population. Plus and minus double and halve it. Model and traversal switches rebuild the same current geometry and reset history. Preset changes reset edits.
* C0–C2 show their actual payload kind. Existing models use native traversal. A dash marks hidden counters. The strip aggregates chunk visits and skipped regions. A3 exposes counts only, and the native profiles expose the answer here. Query and edit times are illustrative individual calls excluding drawing. Use the separate timing host for comparisons.

### Repeat experiments

Run from repository root. Use fresh destinations. Quick runs differential checks and registers the workloads without timing windows. Standard runs the seven timing families, Extended runs ownership, ray diagnostics and the supplementary sparseMix timings. Visual runs headless and rendered. Do not run competing timing processes together.

```powershell
$runner='scripts/Consolidation1C/Run.ps1'
powershell -NoProfile -ExecutionPolicy Bypass -File $runner -Tier Quick -Output artifacts/chunkRun/checks
powershell -NoProfile -ExecutionPolicy Bypass -File $runner -Tier Standard -Output artifacts/chunkRun/timings
powershell -NoProfile -ExecutionPolicy Bypass -File $runner -Tier Extended -Output artifacts/chunkRun/ownership
powershell -NoProfile -ExecutionPolicy Bypass -File $runner -Tier Visual -Output artifacts/chunkRun/visual
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1C/Report.ps1 -Source artifacts/chunkRun -Dest artifacts/current
```

Alternatively run one family with `-Family distance` or `-Family mixed`, or use `-Tier All` in a single new folder. Keep separate repeats outside an analysis tree to avoid duplicate worker IDs. Prepare.ps1 imports the accepted 1B timing loop and input shapes into obj, substituting the observation argument type in the current SandboxSurface extraction source. Like the 1B host, this isolated executable uses the existing benchmark friend name. It never installs into another project.

### Regenerate without experiments

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1C/Report.ps1 -Dest artifacts/regenerated
```

Open index.html locally. The [1B formats](../Consolidation1B/README.md) remain available for future same-case revision comparisons. Additional screens.csv includes the ±10% band, repeatable regression investigation, comparison between mask methods and a 1 µs floor for complete consumer work. Use those stricter decisions when interpreting pairs.csv. Verify per-worker direction, peak duplicate noise and contract before drawing conclusions. The confidence screen is a decision rule on three processes. No statistical significance or host deadlines follow from it.
