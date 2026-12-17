# Local occupancy layout lab

[Plan](../../docs/Consolidation.1C-L-plan.md) · [Findings](../../docs/Consolidation.1C-L.md) · [Offline dashboard](../../docs/evidence/consolidation.1c-l/index.html) · [Nested layout capture](../../docs/evidence/consolidation.1c-l/visual/layout-3.png)

Run from the repository root in PowerShell with the .NET 11 SDK and Godot 4.7.2 Mono. Open the dashboard directly from disk. Select a family, operation, fixture and reference in Compare. The other tabs summarize selected workloads. See screens.csv for decision gates.

## ChunkLab

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://ChunkLab.tscn
```

Start in Traversal. Try Scatter and adjust density. Switch to Memory inspector, choose Origin, 8³ and click the left XY slice. The mouse wheel changes Z. Compare L0, metadata, octants, nested and Morton on the same cells. The heavy dividing lines delimit octants and thinner ones mark bricks. The middle panel groups the 4,096 bits into 64 physical words. Each word reads left to right then down. Sparse words are reconstructed for inspection. Blue shows the requested footprint, gold marks word reads and white marks the selection. Sparse index probes are counted separately. The right panel shows the selected physical word and known coverage in hex, with an exception preview. The bottom rows compare work, with no timing equivalence implied between operations.

Use Play or ±1 to follow physical index order. Click the speed to cycle rates. Right click the slice or use Edit selected. Inspect Previous before switching layouts or presets, which rebuild the views. Switch to Traversal for the original overview, retained observation, geometry edits, blocker, density and ray controls. Navigation uses slice depth, chunk focus and the traversal strip. No free-flight 3D camera is built into this standalone scene. All UI timings include diagnostic overhead.

## Reproduce

```powershell
$l = 'scripts/Consolidation1CL'
$u = 'docs/evidence/consolidation.1c-l'
# Offline regeneration only, using the retained launch directories
& "$l/Report.ps1" -Source $u -Dest artifacts/layout-report

# Independent fresh campaign. Choose empty output directories.
$r = 'artifacts/layout-repeat'
& "$l/Run.ps1" -Tier Quick -Output "$r/checks"
& "$l/Run.ps1" -Tier Standard -Output "$r/timed"
& "$l/Run.ps1" -Tier Extended -Output "$r/memory"
& "$l/Run.ps1" -Tier Visual -Output "$r/visual"
& 'scripts/Consolidation1B/Run.ps1' -Tier Quick -Output "$r/verify"
& 'scripts/Consolidation1B/Run.ps1' -Family controls -Output "$r/history"
& "$l/Report.ps1" -Source $r -Dest "$r/report"
```

Use Windows PowerShell with a process execution policy allowing local scripts. Supply `-Godot` if installed elsewhere. Run serially on an idle host. Standard times points, regions, masks, edits, rays, consumers and reuse. Use `-Family regions` etc. for individual runs. Quick performs differential checks and fixture preflight. Extended isolates ownership. Visual runs both replays. Keep visual and history folder names for the report checks. The launcher refuses nonempty output folders. The 1B host and Viewer surface loop are imported at build time via [Prepare.ps1](Prepare.ps1).

Principal timings used 6904ded. For an exact historical job list use that revision for Standard, then 79f0bce for `-Family reuse` in a separate folder. Later runs replace the invalid shared-writer unchanged job with cacheHit and will have a different scheduling order. Never interpret historical unchanged rows as cache hits. The retained raw data includes them. Reporting excludes them from screens and dashboard. Worker timing can vary. Regenerating the tables from frozen inputs should be deterministic.
