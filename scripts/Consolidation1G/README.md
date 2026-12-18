# Fine Detail lab and reproduction

From the repository root in PowerShell with .NET 11 and Godot 4.7.2 Mono installed, run

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://DetailLab.tscn
```

The [aperture](../../docs/evidence/consolidation.1g/visual/scene-4.png) starts with four quarter-metre holes through an occupied metre. Press N to wrap the completed trace back to step zero. Press N again for each interval or R to animate. Try scene 12 for a 65 km crossing. Long empty runs fast-forward in automatic playback. The display shows local geometry around the origin and a clipped path. The far hit is in the counters. Probe totals and proof refer to the complete query while the line and step label follow playback.

| Input | Effect |
| --- | --- |
| Left / right, Home | Switch presets or reset. Scenes 1–4 cover ordinary, mm, scattered and clustered cells. 5–10 show aperture, tunnel, slab, column, checkerboard and nesting. 11–12 cover buildup and sparse travel. |
| WASD, Q/E, Shift, right drag | Fly, descend/ascend, accelerate, look. Scene 2 has a short clipping distance and millimetre controls. |
| Left click, F | Place cursor just inside a candidate or 3 m away on miss. Fire a new probe along the camera axis with F. |
| [ / ], minus / equals | Change edit and display depth independently between 4 and 14. |
| 1 / 2 / 3 / 4 | Replace selected support with solid, empty, unavailable, or restore inheritance below metre scale. |
| 5 / 6 | Fill or clear the containing metre, retiring its overrides. |
| B, Space | Step or loop the quarter-cell construction sequence. Start on scene 11, press B to see promotion at five, continue through folding and removal. |
| H, Tab | Cycle current and up to eight historical observations. Number keys edit current only. Build advances the live writer. Tab rebuilds the edit sequence under another policy and resets history. |
| G, P, C | Toggle logical siblings, physical support and clean mode. White cursor, coral records, gold page outlines, violet history, pink unknown. |

Adaptive is the demonstration policy to expose transitions. Gold outlines indicate addressed pages, including unassigned slots. The inherited count concerns explicit slots at the selected depth. Virtual levels describe logical separation, not a count of avoided heap objects. Promotion, demotion and fold show the writer's latest publication even during history inspection. Use the [dashboard](../../docs/evidence/consolidation.1g/index.html) for measured ownership. The live HUD reports payload only. The inspection mesh and replayable edit list are diagnostic and suited to small local edits.

## Reproduction

[Plan](../../docs/Consolidation.1G-plan.md) · [Findings and launch ledger](../../docs/Consolidation.1G.md). Regenerate from frozen evidence without any timing workers

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1G/Report.ps1 -Source docs/evidence/consolidation.1g -Dest artifacts/report1g
```

Open index.html locally. Summary and workers include duplicate rows. Use screens.csv for the stricter decisions, especially complete workloads. Compare SHA256 of index.html, baseline.json, workers.csv, summary.csv, pairs.csv and screens.csv on the same toolchain. The report checks matching visual observations and the frozen environmental control data when present.

For a future independent replication use unused directories. These commands are separate from archived measurements. The complete corrected sequence uses 46 campaign launches plus routine build and regression verification. Use -Family for one group or -First and -Last to narrow the process range. Change -Godot for a different installation. Retain stopped directories.

```powershell
$root='artifacts/new-detail'
foreach($tier in 'Quick','Standard','Extended','Research','Visual'){
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1G/Run.ps1 -Tier $tier -Output "$root/$tier"
    if($LASTEXITCODE){throw $tier}
}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Quick -Output "$root/verify"
if($LASTEXITCODE){throw 'verification'}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Family controls -Output "$root/controls"
if($LASTEXITCODE){throw 'controls'}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1G/Report.ps1 -Source $root -Dest artifacts/new-detail-report
```

Run on Windows, with 10 MHz Stopwatch frequency for the displayed diagnostic tick conversions. Preserve machine.json and launches.csv per directory. The runner pins the scalar console settings. Visual runs are separate. Older revisions, failed attempts and launch order are identified in the ledger. The archived sequence used individual family directories and UTF-8 normalization of text logs.
