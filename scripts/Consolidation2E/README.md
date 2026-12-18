# Consolidation.2E · Reproduce and inspect

From the project root on Windows, using .NET SDK 11.0.101, Windows PowerShell and the installed 4.7.2 Mono viewer. Keep git object 0d52f51 available to build the frozen Activity comparison. Preserve [original evidence](../../docs/evidence/consolidation.2e). The [plan](../../docs/Consolidation.2E-plan.md) sets the gates.

## Inspect without timing

Open [index.html](../../docs/evidence/consolidation.2e/index.html) locally. No server, telemetry or downloads. Select a family and filter scenes, operations or models. Workloads use ns per declared operation. Changes uses paired percentages. A green row concerns timing only. Read the [service boundaries](../../docs/Consolidation.2E-Selection.md) before comparing. Use the circulation time selector for the first 120 s, through shutdown or the entire cooldown. For the raw per-tick data see the compressed traces under room and reference. The memory columns differ across families. See [ownership definitions](../../docs/Consolidation.2E-Memory.md).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2E/Report.ps1 -Dest artifacts/2E-rebuilt -Verify
```

This regenerates tables and plots offline and verifies all nine files against the saved results using repository line endings. Family prefixes disambiguate source harnesses. The [report](Report/Analysis.txt) uses the original 1B parsers and per-worker windows. Its generated source stays under obj. The archived runs include the original absolute launch paths for provenance. Reproduction uses the current working directory.

## Interactive viewers

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
$engine='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe'
& $engine --path tools/Spatial.Viewer res://ConsolidationLab.tscn
& $engine --path tools/Spatial.Viewer res://ActivityLab.tscn -- --consolidation
& $engine --path experiments/HeatRoom/Player -- "--replay=$((Resolve-Path docs/evidence/consolidation.2e/reference/replay.json.gz).Path)"
```

The ordinary lab compares held and current geometry and storage. In the [Activity Lab](../Consolidation2D/README.md), use brackets and M for acquisition, contact storage, repairs, active and inherited positions, native condensation and publication. O toggles the roof opening. F2 returns to the previous comparisons. The restored C3 probe and live fine simulation have different clocks. For historical open-room ventilation see [Smoke quick-start](../../docs/Smoke-QuickStart.md). In [HeatRoom](../../experiments/HeatRoom/README.md), pause with Space, seek on the timeline, adjust speed with Up/Down and toggle arrows with V. Compare 12–30 simulated seconds with the hold at 1100 s. The section, ceiling and arrows interpolate recorded data.

## Fresh collection

Use an empty path. This launches the entire bounded campaign and is unnecessary for report regeneration. No runs in parallel. The order below follows the collected run.

```powershell
$dest='artifacts/2E-repeat'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2E/Verify.ps1 -Output $dest
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2E/Run.ps1 -Output $dest -Groups check,memory,core,travel,detail,terrain,reference,air,smoke,transfer,mix,legacy,thermal,extra,visual,ordinary,player
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2E/Run.ps1 -Output $dest -Groups ownership,dense,room,options,objects,fire
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2E/Report.ps1 -Source $dest -Dest $dest
```

Review exit codes, [launches](../../docs/evidence/consolidation.2e/launches.csv) and per-job logs. Resolve failures before comparing. Run.ps1 supports a single group and -First/-Last. The room and player groups require reference output. Each batch uses independent loading contexts inside the same process. Runtime, process peaks and cumulative totals are shared. The client script stages DLLs under a fresh artifacts directory. No production assemblies reference the harness.
