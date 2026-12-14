# Sandbox.1A — Camera-local render preparation

## Render policy

The camera requests its containing 8 m region plus seven regions on either side in X/Z and four in Y. This bounds terrain work to 15 × 9 × 15 regions (2,025). The vertical margin covers the 32 m selection reach. The horizontal margin keeps the default Sandbox.0 replay and its shadows fully covered. Floor camera coordinates before masking to an 8 m origin. Use widened integer offsets and clip the half-open box to aligned world bounds. A point exactly on a boundary belongs to the positive-side region. Orientation and the 240 m camera far plane are independent of this local terrain limit. Outer strips can enter and leave abruptly in wider scenes. [Demand calculation](../tools/Spatial.Viewer/SandboxDemand.cs)

Free flight and scripted viewpoints check the clipped box on position changes. A stationary frame has no render discovery pass. An unchanged box skips reconciliation unless an edit is pending. For a transition, compare the old and new boxes directly. Enumerate each box once, probe the mesh dictionary for outgoing keys and prepare only incoming keys plus dirty keys in the overlap. Empty and fully enclosed regions need only the implicit box. Teleports use the same operation. The reusable lists are bounded by one box each. The overlay walks prepared keys. Mesh replacement releases the previous resource. Retirement clears the mesh, releases its wrapper, detaches the node and schedules its deletion. The scene tree owns remaining nodes at shutdown. [Terrain](../tools/Spatial.Viewer/SandboxTerrain.cs) · [Camera and HUD](../tools/Spatial.Viewer/SandboxLab.cs)

Each edit publishes occupancy and immediately processes the existing distinct dirty set. Interior edits touch one key. A boundary adds one neighbor per crossed axis, including a demanded neighbor of an off-demand edit. Edges and corners need no diagonals. Off-demand records clear after refresh. Reentry reads the latest view. The mesher still queries the authoritative halo outside the box and treats unavailable neighbors as unresolved coverage. No renderer-owned history or simulation activation policy is involved. The historical WSVT benchmark explicitly visits its initial reference regions to preserve its original full-scene workload.

## Starting point and plan

Started on clean main at `e5055907f1c467d2e3708348adfe36b49d0b1d4d`, with Sandbox.0-D accepted. The default Sandbox.0 world measures 64 × 32 × 64 one-metre cells, centered on X/Z with Y starting at −8. The finite scene generator visits its configured cells once. It publishes Compact occupancy with 16³ roots, then previously added every aligned 8³ region origin to the dirty set. Terrain refresh classified every such region at depth 1, copied mixed occupancy, read face neighbors, built exposed surfaces and replaced or removed mesh nodes. The overlay enumerated all potential keys again. Camera motion only changed the view and selection. Each frame handled navigation, picking, independent simulation clocks and presentation. Occupancy edits published synchronously, rebound wind, then refreshed the edited region and face neighbors across seams. Flow publication had no terrain dependency. [Sandbox.0](Sandbox.0.md) · [Sandbox.0-D](Sandbox.0-D.md)

The initial dirty set and overlay are the extent-dependent render paths. Compact classification uses a root key. Each aligned 8³ copy lies in one root, below the adaptive reader's minimum resident-scan threshold of eight roots. No additional directory is needed. Separate the fixed seed footprint from addressable bounds in structural fixtures. Preserve the original interactive scene generator and size limits. [Compact classification](../src/Spatial.Core/TreeSnapshot.cs) · [Region reader](../src/Spatial.Core/TreeRegionReader.cs) · [Scan selection](../src/Spatial.Core/RegionTraversal.cs)

Measure two clean ordinary replays, one clean scoped 1 ms timer comparison, one ordinary GC diagnostic and one repeated-movement run, each with five seconds warm-up, 45 seconds steady and twelve seconds after source retirement. Enable the GC listener and per-region face timing in the last two runs. Use the existing 60 FPS cap, VSync off, 1440 × 930 Compatibility renderer, optimized managed Debug build and default tiering. Count slow intervals at ≥20 ms frame, ≥5 ms mutation to post-draw, ≥2 ms total terrain refresh, ≥1 ms individual face loop and ≥2 ms individual update or publication. Intersect timestamped spans with traced pauses, combining ranges before summing within each category. Keep categories separate. Use nearest-rank quantiles and report initial preparation separately. Timings are diagnostic observations on one machine.

## Correctness and structural checks

The Release solution and both managed viewer configurations built without warnings. All 146 groups passed, including four new demand groups. The independent reference filters every region of a small world by camera coordinates and derives exact (cell, side) sets from published point reads. It checks key differences, duplicate ownership, signed boundaries, reversals, disjoint jumps, remote edits, edge and corner dependencies, simultaneous edits and transitions, empty/repopulated regions, enclosure and unavailable coverage. The Godot checks also compare mesh face counts by region, confirm old mesh invalidation, count scene children, retain pre-edit publications and evolve active sources while no terrain is demanded. [Tests](../tests/Spatial.Tests/SandboxDemandTests.cs) · [Release groups](evidence/sandbox.1a/release-tests.txt)

Godot passed 27 checks per size at 48 × 32 × 48, 64 × 32 × 64 and 128 × 64 × 128. All 31 rendered checks passed through the laboratory entry, including real input events, editing, retirement, reacquisition and switching back. Independent occupancy, integrated wind and active flow consumers, laboratory scenes and AHFF viewer checks passed. The processes shut down cleanly. [Verification](evidence/sandbox.1a/verification.txt) · [Rendered checks](evidence/sandbox.1a/rendered.json) · [Original](evidence/sandbox.1a/01-world.png) · [Movement](evidence/sandbox.1a/05-moving.png) · [Empty demand](evidence/sandbox.1a/06-empty.png) · [Edited return](evidence/sandbox.1a/07-return.png)

The structural checks used Compact and the same two adjacent occupied cells across an X seam. Only the addressable box changes in the first three rows. Width and depth are centered, Y starts at −8 m, and all dimensions are multiples of 8 m. The camera at Y = 0 clips the lower three layers of the policy box. The original scene clips every axis further. Potential region count is analytical. The headless worker uses the production demand plan and surface extractor, with a set of exposed keys representing prepared ownership. [Counters](evidence/sandbox.1a/structure.json)

| Addressable dimensions in m | Potential regions | Remote regions | Candidates / extract calls | Classifications | Occupied copies / point reads | Prepared / faces |
|---|---:|---:|---:|---:|---:|---:|
| 64 × 32 × 64 | 256 | 0 | 256 | 268 | 2 / 128 | 2 / 10 |
| 1,024 × 512 × 1,024 | 1,048,576 | 0 | 1,350 | 1,362 | 2 / 128 | 2 / 10 |
| 64,000 × 32,000 × 64,000 | 256,000,000,000 | 0 | 1,350 | 1,362 | 2 / 128 | 2 / 10 |
| Same largest box | 256,000,000,000 | 16 or 256 | 1,350 | 1,362 | 2 / 128 | 2 / 10 |

The two teleport checks held the same three sparse sites in one layout. Jumps of 160 m and 24,000 m each checked 1,350 outgoing keys, retired two exposed keys and entered 1,350 candidates with the same query counts as the largest box above. Every stationary repeat had zero preparation calls. The 256 disjoint visits away from the floor reached the full 2,025-key bound with final scratch capacities of 2,048 each. Each cell was measured once. The consumer never requests unrelated remote regions. Internal hash probes and remote record visits are inferred from source inspection, with no direct backend instrumentation. Directory costs and traversal work may still vary. This screen isolates discovery from the finite interactive seed loop and makes no expanded-world latency claim.

## Ordinary replay and movement

The host ran Windows 10 build 19045, .NET 11.0.1 with SDK 11.0.101, Godot 4.7.2 Mono, AMD Ryzen 7 7800X3D and RTX 4070 Ti SUPER. Canonical construction took 39.56 ms and first terrain preparation took 46.29 ms. All 256 default regions fit in the clipped box at startup and along the ordinary camera path. The scene matched Sandbox.0's 136 meshes, 54,456 vertices and 27,228 triangles. Navigation rebuilt zero regions. The clean worker completed 900 updates, 540 publication calls, 126 changed publications, 2,745 selection rays, 432,000 wind and 259,200 flow samples.

Times below are milliseconds in median / p95 / p99 / maximum order. Each steady window contains 2,700 frames in approximately 45 s. CPU seconds include all process threads. The ordinary cases recorded 60 edits each. The historical ordinary observation was 16.69 ms frame p99 and 3.75 ms edit-to-post-draw p95. The matched workload shows comparable frame cadence and no observed latency regression. Differences across recording dates, listeners and host load limit speedup claims. [Historical comparison](Sandbox.0.md#complete-workload-results) · [Distributions](evidence/sandbox.1a/summary.json)

| Run | Frame | Edit to post-draw | CPU s | Allocated MiB/s |
|---|---|---|---:|---:|
| Clean default | 16.666 / 16.671 / 16.675 / 16.786 | 0.874 / 3.018 / 5.817 / 5.817 | 3.64 | 0.070 |
| Clean scoped 1 ms | 16.666 / 16.671 / 16.676 / 16.715 | 0.882 / 3.279 / 5.490 / 5.490 | 3.98 | 0.070 |
| Movement with GC listener | 16.666 / 16.672 / 16.678 / 26.107 | No edits | 4.22 | 1.155 |

The scoped worker ran one fewer update and consumer batch at the measurement boundary. The system timer query reported 0.9983 ms before, during and after the request. The additional request produced little frame difference. The host's own timer requests and effective per-thread resolution are unknown. Both clean runs reported zero collections. The timer scope ends at replay completion and has an exit-tree cleanup path.

Each clean edit stage comprised 15 actions. Every interior and environmental edit rebuilt one region. Each seam and grouped doorway edit rebuilt two. Local draw latency was 0.820 / 3.944 / 3.944 / 3.944 ms and seam latency was 0.874 / 5.037 / 5.037 / 5.037 ms. Across all 60 edits, refresh took 0.195 / 1.798 / 4.858 / 4.858 ms. Median box discovery, reconciliation, spatial reads, face extraction, array generation and Godot submission took 0.1, 1.9, 29.3, 6.7, 48.9 and 93.0 µs. The report script retains individual phase distributions. Refresh includes the phases and other bookkeeping. Draw spans start at mutation and end at the Godot notification. They include refresh.

The movement worker cycled 15 times through six positions at half-second intervals. The first position left demand unchanged, two crossed boundaries, then the camera jumped across the world, beyond it, and home. The 30 boundary refreshes took 0.291 / 0.387 / 1.058 / 1.058 ms. The 45 teleport refreshes took 2.826 / 8.377 / 24.412 / 24.412 ms. The 15 full reentries alone took 7.717 / 24.412 / 24.412 / 24.412 ms. The first reentry exceeded a 60 Hz frame period, with a corresponding 26.107 ms frame. The run created and retired 2,760 meshes each, peaked and finished at 136, and reached zero on every exit. Movement allocates more because meshes are regenerated synchronously. Managed estimates grew from 7.4 to 14.8 MiB and working set from 246 to 311 MiB. These include the host, managed garbage, replay samples and graphics resources. The run establishes bounded active ownership. Long-term native residency and reclaim timing remain open.

## GC overlap and measurement limits

PowerShell expanded scalar option strings into individual characters in the initial launcher. Two intended clean runs and one intended face trace used the original Sandbox.0 listener settings instead. They are archived as standard-1 through standard-3 in execution order, with frame p99 of 16.675, 16.674 and 16.676 ms, draw p95 of 2.856, 2.898 and 2.838 ms and process CPU of 4.33, 4.31 and 3.77 s. One corrected clean worker and one corrected face trace supplied the missing conditions. The scoped run had received both flags correctly. The single movement replay retained pause and refresh spans, with individual face timing unavailable. The seven workers include all original results. There is only one fully clean pair for the timer comparison.

The corrected diagnostic recorded 90 face intervals, 60 edits, 60 refreshes and 2,700 frames in 45.014 s, using 4.00 CPU seconds and 0.071 MiB/s managed allocation. Frame p99 was 16.676 ms and draw p95 was 3.065 ms. All ordinary workers reported zero collections. Movement recorded one gen0 collection and zero gen1 or gen2 collections. No traced pauses were dropped or left unpaired. Frame timing uses consecutive process callbacks. Writer timing uses the recorded end offset minus service duration. Trace timestamps use UTC aligned to the replay stopwatch at entry. Categories overlap each other, so their durations must be read independently. [Face trace](evidence/sandbox.1a/faces.json.gz) · [Movement trace](evidence/sandbox.1a/movement.json.gz)

| Worker and interval | Slow | Intersecting GC | Slow interval union, ms | Intersected pause, ms |
|---|---:|---:|---:|---:|
| Face diagnostic, frames and writer calls | 0 | 0 | 0 | 0 |
| Face diagnostic, edits | 2 | 0 | 10.873 | 0 |
| Face diagnostic, refresh | 3 | 0 | 11.671 | 0 |
| Face diagnostic, individual extraction | 2 | 0 | 8.762 | 0 |
| Movement, frames | 1 | 0 | 26.107 | 0 |
| Movement, refresh | 30 | 1 | 182.790 | 5.789 |
| Movement, writer calls | 0 | 0 | 0 | 0 |

The movement pause intersected a later reentry. The first slow return and 29 of 30 slow refreshes occurred without pause overlap. The attribution of individual CPU, JIT and host costs remains open. Timing samples from the diagnostic and correctness captures are separate from clean performance data.

## Disposition

Sandbox.1A meets its correctness and structural gates and is ready for acceptance review. The main follow-up is to carry the measured first-return cost into the proposed Sandbox.1B comparison. Start with an unchanged local workload as each axis grows roughly 1,000×. Compare Compact with a competent sparse dense-chunk dictionary, distinguishing a current-state floor from matched semantics and historical ownership. Flat results are plausible for both. Reserve long empty traversal and distributed residency for targeted follow-up under separate authorization. [Roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#immediate-sequence)

## Reproduction

Run from the repository root. Use a fresh evidence directory. The structure file is optional during normal test runs. The report script accepts raw JSON or the archived gzip files. [Archive](evidence/sandbox.1a/) · [Analysis script](../scripts/Report-Sandbox1A.ps1)

```powershell
$godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
$out = (New-Item -ItemType Directory -Force 'artifacts/sandbox.1a').FullName
dotnet build SpatialLab.slnx -c Release
$env:SPATIALLAB_SANDBOX_STRUCTURE = "$out/structure.json"
dotnet run --project tests/Spatial.Tests -c Release --no-build
Remove-Item Env:SPATIALLAB_SANDBOX_STRUCTURE
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Release
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true
foreach ($size in '48x32x48','64x32x64','128x64x128') {
    & $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox "--sandbox-size=$size" "--sandbox-output=$out/headless-$size.json"
}
& $godot --path tools/Spatial.Viewer --resolution 1440x930 -- --sandbox --verify-sandbox-rendered "--sandbox-output=$out/rendered.json" "--sandbox-captures=$out/captures"
& $godot --headless --path tools/Spatial.Viewer -- --verify
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF3AViewer.ps1 -SkipCaptures
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-R18Integration.ps1 -Output "$out/R18"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-R24Integration.ps1 -Output "$out/R24"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF0Integration.ps1 -Output "$out/AHFF0" -Guide docs/AHFF-Active-QuickStart.md -GuideChecks 6 -RequiredOutput 'PASS independent active flow*'
foreach ($name in 'clean','timer1','faces','movement','standard-1','standard-2','standard-3') {
    $mode = if ($name -eq 'movement') { 'movement' } else { 'ordinary' }
    $flags = @()
    if ($name -in 'clean','timer1') { $flags += '--sandbox-clean' }
    if ($name -eq 'timer1') { $flags += '--sandbox-timer1' }
    if ($name -eq 'faces') { $flags += '--sandbox-overlap' }
    & $godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- "--sandbox-run=$mode" --sandbox-seconds=45 "--sandbox-output=$out/$name.json" @flags
}
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox1A.ps1 -Directory $out
```
