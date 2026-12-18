# 2D · Run the paired Activity Lab

From the repository root on Windows with .NET 11 and Godot Mono.

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64.exe' --path tools/Spatial.Viewer res://ActivityLab.tscn -- --consolidation
```

Alternatively open ActivityLab.tscn, press F6 and then F2 to switch from the [2C lab](../Consolidation2C/README.md). F2 resets the pair. Brackets select presets, Space toggles playback, period steps and R resets. Cycle overlays using M or Shift-M. Tab changes the inspected side. Right drag and WASD move the camera. C restores it and X sections the volume.

1. Start with 03. Left uses point reads and full application. Right uses selective application. V cycles its reader and restarts. N changes unrelated shells through 0, 1, 16 and 256. Watch directory accesses, masks and reuse.
2. In 06 choose Reconstruction or Contact storage. O toggles the hatch. Compare the separate restored 1,024-second C3 room with Patch or Hybrid. Each bind starts from the same checkpoint. C3 counters describe this probe, separate from the evolving sparse plume. I toggles plume windows.
3. In 11 inspect combined prescribed inputs. In 14 inspect native layers without transport. Compare Changed, Dissipating and Endpoints. B bookmarks both observations and H toggles history. P alternates publication every tick and every fourth tick. Live counters can lead the displayed observation.
4. Follow the [original controls](../Consolidation2C/README.md) for source edits and camera options. L enables deliberately lossy retirement. The preview guard pauses large exact populations. The 10 × 13 × 10 m display crop, overlay work and counters are diagnostic. Use the [dashboard](../../docs/evidence/consolidation.2d/index.html) for timing.

## Reproduce independently

```powershell
dotnet build experiments/Spatial.Activity -c Release
dotnet run -c Release --project examples/Activity.Sample
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2D/Report.ps1 -Source docs/evidence/consolidation.2d -Dest artifacts/2Dregen
```

The report reuses committed data offline. For a separate authorized replay use a fresh output path for each invocation.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2D/Run.ps1 -Tier Quick -Output artifacts/2Dproof
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2D/Run.ps1 -Tier Visual -Output artifacts/2Dvisual
```

[Run.ps1](Run.ps1) maps Standard to acquisition, contact and execution, Extended to publication, workshop and density, Research to memory, significance, secondary and paced observations. Use -Family review or -Family clear for the correction strata. The frozen S3 comparison needs git revision 0d52f51 available locally. A replay at current HEAD uses the final implementation. For historical matching use each original machine.json revision and launches.csv in the [archive](../../docs/evidence/consolidation.2d). Keep regenerated trials separate.
