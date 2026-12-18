# Ordinary architecture laboratory

[Review](../../docs/Consolidation.1F.md) · [Decision](../../docs/Consolidation.1F-Decision.md) · [Measurements](../../docs/Consolidation.1F-Performance.md) · [Open the offline dashboard](../../docs/evidence/consolidation.1f/index.html)

## Inspect a block

Open `tools/Spatial.Viewer/project.godot` with Godot 4.7.2 Mono and the .NET 11 SDK. Build the C# project, open `OrdinaryLab.tscn` and run the current scene. The normal start scene and previous labs remain available. From the repository root in PowerShell you can also run

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer res://OrdinaryLab.tscn
```

- Start at [Doorway](../../docs/evidence/consolidation.1f/visual/scene-10.png). The selected reader shows XY sections at the indicated Z. Blue cells are occupied. Gold outlines mark differences from the held publication. The fine gold line sketches the requested ray in the slice plane. Read the proof and first hit separately, particularly for the distant probe which can leave the slice.
- Choose one of six synchronized readers. Left-click in the right grid to toggle one block, right-click to move the inspector. The step / Z button changes slice. Step advances the preset, Play repeats it. Speed cycles independently. Clean view enlarges both grids.
- Inspect the two adaptive summaries after a single edit. Read local form and payload before and after, the partition at the cursor, changed partition count and copied entries. Totals exclude object overhead and older views. The six rows show the last publication only. Use the dashboard for retained bytes and steady latency.
- Sites resets the size of the resident strip. The distribution control cycles preset, scattered and checker content. Edits controls the number of adjacent writes on ordinary steps. Doorway always operates the whole door. Retain cycles 0/1/2/4/8, Back chooses a previous available publication. Ray switches local, diagonal or long +X. Reset restores the current controls. Selecting a preset restores its defaults.
- Try [bulk](../../docs/evidence/consolidation.1f/visual/scene-4.png), held history, insertion and removal, repeated assignments and the 65 km corridor. Thermal mask shows the aligned XYZ material word shared by all six providers. Discovery uses camera demand plus a cursor dirty key. This is an inspection tool with diagnostic scans, no frame or solver timing claims.

## Reproduce

Run from the repository root. The script refuses occupied destinations. Each family runs serially with host settings and exact revision recorded. Preserve errors. Do not concatenate the same successful worker twice. The plan limits apply to the recorded campaign. These commands describe an independent reproduction.

```powershell
$lab = 'scripts/Consolidation1F'
$dest = 'artifacts/review1f'
foreach ($tier in 'Quick','Standard','Extended','Research','Visual') {
    powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Run.ps1" -Tier $tier -Output "$dest/$tier"
    if ($LASTEXITCODE) { throw $tier }
}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Quick -Output "$dest/verify"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Family controls -Output "$dest/controls"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Report.ps1" -Source $dest -Dest "$dest/report"
```

For one family use `-Family steady` or `-Family visual` and a fresh directory. For the recorded revision of a given family consult its machine.json and launches.csv. The extra native and original lanes are separately labeled. The original failed check and superseded growth readings remain in the evidence. No rerun is needed to regenerate all six products from the archive.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1F/Report.ps1 -Source docs/evidence/consolidation.1f -Dest artifacts/review1f-offline
```

Open index.html locally. Compare a single operation and fixture before inspecting the scaling or history tabs. Paired screens in screens.csv apply the extra absolute floors for complete work. Baseline 1B pairs.csv is a lower-level diagnostic. JSONL timing rows include the pilot (w = −1), five counted windows, counter deltas, slot order and raw stopwatch ticks. Initial and steady runs have separate meanings. A rendered replay stores twelve PNGs and the same untimed states as headless. Use `Get-FileHash` on both JSON files if running only the visual family.
