# Inspect and reproduce Consolidation.1E

[Decisions](../../docs/Consolidation.1E.md) · [Offline dashboard](../../docs/evidence/consolidation.1e/index.html) · [Evidence](../../docs/evidence/consolidation.1e/)

## Look inside the experiment

From the project root in PowerShell with .NET 11 and Godot 4.7.2 Mono, open the separate scene. MicroLab and the default scene remain available.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://HybridLab.tscn
```

* Choose a preset. The slice samples the near root every quarter metre. Right-click to inspect an ordinary cell. Click to place, Alt clears, Ctrl marks unavailable and Shift edits at 25 cm. Commands edit the latest state. Earlier and Latest select from up to nine immutable observations. Hide data clears diagnostic markings.
* Compare Spread with One brick. Both contain 64 occupied cells. Read the rank mask and count occupied brick slots in physical order. One hole shows inverted inheritance. On 8 m + 4 m, compare the earlier larger assignment and subsequent cut. Try doorway and refinement. Play steps through deterministic mutations at 1–8 steps/s. Reset returns to the preset. The cell and brick views use different scales.
* Intercept and Near miss use a ray at y=4.125, z=0.125 along +X. Switch between original and local to see the uncertainty interval and the corrected closest proof. Shared index edits an existing root, New region alternates insertion and removal. Bulk / idle publishes 1024 singletons, edits the first region and allows a further empty publication. The partition grid shows nonempty buckets with bucket zero highlighted.
* The selector compares original and local C. Compare owners shows per-owner publication probes for the latest edit. The ray probe count is the minimum completing budget, found by replay outside the timer. Its units differ across readers. Ordinary edits are mirrored to L2, sorted nested M4, fixed, Compact and Lean for agreement. Compact and Lean drop out on partial gaps, ordinary controls on refinement. The two C writers retain full logical information. The inspector checks the near root and fine records. Structural estimates exclude headers, hash slack and shared history. Word targets count logical base assignments or the intermediate masks targeted by Direct. The short timing and allocation readouts cover the latest local publish and selected query only. Use the dashboard for canonical runs.

## Repeat locally

Choose fresh destinations for every attempt. No writes to prior evidence. The experiment uses a private scalar build of original C in Tuned and copies specific methods from [L2](../Consolidation1CL/Layouts.cs). The host compiles the historical timing loop, prepares the surface and specializes RoomHeat in obj. See [independent client](../../experiments/Hybrid.Sample/Program.cs). For closest replication use the implementation commits in the main report. Later families added diagnostics, adapters and fields.

```powershell
$j = 'scripts/Consolidation1E'
$r = 'artifacts/hybrid-repeat'
foreach ($tier in 'Quick','Standard','Research','Extended','Visual') {
    & "$j/Run.ps1" -Tier $tier -Output "$r/$tier"
}
& 'scripts/Consolidation1B/Run.ps1' -Tier Quick -Output "$r/verify"
& 'scripts/Consolidation1B/Run.ps1' -Family controls -Output "$r/history"
& "$j/Report.ps1" -Source $r -Dest "$r/report"
```

Use `-Family` to isolate a named group and `-First` / `-Last` for a specific worker. Keep three timing workers per principal group. Do not time competing processes simultaneously. Use `-Godot` to override the executable. Historical client build negatives intentionally check compiler rejection. Compare the six generated files with two reports of the **same input**, since independent timings vary.

Each launch file gives revision, sampled peak and command. Raw JSONL includes host clock, setup facts, individual windows and end records. Convert ticks using Frequency. Worker CPU includes reset work, wall timing excludes it for named isolated phases. Read workers.csv for individual processes, summary.csv for medians and screens.csv for the 1E rules. The inherited pairs.csv uses 1B floors. The dashboard is self-contained. Use Compare to change family, operation, fixture and reference. Graphs show raw magnitudes, including unstable rows. Check Quality before interpretation.
