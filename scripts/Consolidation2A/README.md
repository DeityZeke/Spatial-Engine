# Consolidation lab and reproducible measurements

[Findings](../../docs/Consolidation.2A.md) · [Standalone API](../../src/Spatial.Core.Next/README.md) · [Offline dashboard](../../docs/evidence/consolidation.2a/index.html)

## Interactive comparison

From the project root with .NET SDK 11 and Godot 4.7.2 Mono

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://ConsolidationLab.tscn
```

Select a preset. Step the doorway or play it at 1–4×. Pick Next, F2, Fixed or Compact to inspect the same edits. The left slice holds history, the right slice is current. Left click the current grid to toggle a cell. Right click to select. The top-right step button moves z. Use Fill, Clear and Unavailable on an aligned 4³ brick. Restore pink support with Fill or Clear before editing individual cells. Compact and Next use direct replacement. F2 and Fixed expand this input for comparison. Selecting a new preset or population resets history. Retain and Back control the ring. Ray selects local, diagonal or 65 km. Clean view hides counters.

The lower panels show two sorted directories, storage estimates, touched buckets and copied rows. The current 8³ count is known occupied only. A zero solid mask cannot certify empty pink support. Timings cover publication on the viewer thread, excluding staging. They include runtime and instrumentation noise. The viewer reuses the earlier ordinary slice design and the benchmark's comparison boundary. [Captured gap](../../docs/evidence/consolidation.2a/visual/scene-8.png) · [Doorway](../../docs/evidence/consolidation.2a/visual/scene-10.png)

## Standalone use

```powershell
dotnet build src/Spatial.Core.Next -c Release
dotnet run --project examples/Next.Sample -c Release
dotnet run --project tests/Next.Tests -c Release
dotnet run --project tests/Next.Tests -c Release -- concurrent
```

The first command supplies the binary to the independent sample. The test project references the candidate directly. These commands are for an independent check. The archived Quick tier already includes the client, proof and both stress launches.

## Offline regeneration

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2A/Report.ps1 -Source docs/evidence/consolidation.2a -Dest artifacts/report2a
```

Open index.html locally. Baseline JSON embeds raw diagnostics and summarized timings. Select a reference in Compare. Use screens.csv for stricter matched gates, including the complete-workload floor. The script verifies headless/rendered identity and frozen environmental data when present, and verifies or adds derived JSONL sidecars for the text-only proof, concurrency and binary client logs. Stopwatch tick displays assume the recorded Windows 10 MHz clock. To reproduce the source and Release metadata inventory build the solution and run `dotnet run --file scripts/Consolidation2AReport/Count.cs -c Release` from this directory's repository root.

## Independent rerun

Use separate empty directories. The archive used successive revisions recorded in each launches.csv. The full corrected sequence runs all families at the checkout revision. Routine regression tests and offline generation are separate.

```powershell
$root='artifacts/next-replication'
foreach($tier in 'Quick','Standard','Extended','Research','Visual'){
    powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2A/Run.ps1 -Tier $tier -Output "$root/$tier"
    if($LASTEXITCODE){throw $tier}
}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Tier Quick -Output "$root/verify"
if($LASTEXITCODE){throw 'regression'}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation1B/Run.ps1 -Family controls -Output "$root/controls"
if($LASTEXITCODE){throw 'controls'}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Consolidation2A/Report.ps1 -Source $root -Dest artifacts/next-replication-report
```

Use -Family for one group and -Godot for another installation. Preserve failures. The research harness uses frozen comparison projects, linked fixtures, the existing timing loop, and adapted terrain and thermal sources. The standalone DLL requires none of them.
