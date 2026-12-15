# Sandbox.0 — Interactive spatial world foundation

Open **Interactive sandbox** in the SpatialLab Godot laboratory. The world has two buildings, open terraces, a courtyard and a basement reached by the stair south of the workshop. Returning to the laboratories preserves the scene and its edits for the session. **Reset** rebuilds the initial fixture. [World capture](evidence/sandbox.0/01-world.png) · [Basement capture](evidence/sandbox.0/04-basement.png)

| Control | Action |
|---|---|
| Click the world, then use the mouse | Capture the pointer and look around |
| WASD, Space, Ctrl, Shift | Fly, rise, descend and boost |
| Left click, right click | Remove the amber outlined block or place at the cyan outline |
| Escape | Release the pointer for the sidebar |
| B or **Open doorway** | Toggle the six workshop doorway cells in one publication |
| F, G, X | Introduce, move or remove the user's transient disturbance at the aimed placement cell |
| **Pause**, **Step**, **Publish** | Pause updates and consumption, advance and publish one step, or publish pending changes |
| **Wind**, **Active flow**, **Region bounds** | Toggle the cyan wind tracers, amber flow tracers and source bounds, or visible render-region bounds |

The workshop's upstream doorway probe shows the current shelter multiplier. Cyan tracers use prevailing wind, upstream shelter and directional steering. Amber tracers sample authored flow plus transient contributions. The amber source bounds show where a displayed disturbance applies. Tracer positions are advected and wrapped through a bounded box. They can pass through geometry, and original active flow has no obstacle response. [Sandbox.2](Sandbox.2.md) adds the optional **Shelter active flow** comparison. The rates control active updates and publication independently. Particle sampling runs at 30 Hz and presentation follows Godot's frame cadence. [Opened doorway](evidence/sandbox.0/02-open-door.png) · [Flow and diagnostics](evidence/sandbox.0/03-flow-diagnostics.png)

## Authority, coordinates and meshing

The default is 64 × 32 × 64 at 1 m per cell, with signed X/Z coordinates and a bottom at Y = −8. Choose width and depth independently in multiples of 16 from 48 to 128 and height in multiples of 8 from 32 to 64. Occupancy uses the public Compact profile, with 16 m roots and an 8³ render region. Compact supports the point edits, exact retained closest-hit queries, region classification and occupied enumeration used here. The sandbox uses the existing public occupancy, wind and flow APIs. [Occupancy contract](SpatialKernel-QuickStart.md) · [Wind integration](Wind-Integration.md) · [Active flow integration](AHFF-Active-QuickStart.md)

A proved closest hit selects the block. Placement requires a known-empty, in-bounds neighbor on the entry face. Starts inside occupied space support removal. An earlier unavailable interval prevents an edit from the candidate behind it. The world publishes grouped edits, then the renderer derives exposed faces from the same view. It classifies 8³ regions, skips known-empty regions, and resolves a one-cell halo using neighbor classifications and point reads only for mixed faces. Unavailable neighbors provide no evidence of an exposed face. A staged edit dirties its own render region and each face neighbor touched at a seam. Unchanged `ArrayMesh` resources stay alive across edits.

Face extraction emits four vertices and two triangles per face. Initial region discovery scans the configured bounded world once. A rebuild reads the entire affected region even when one block changed, and can issue up to 64 halo point reads per mixed neighbor. Mesh payload creation and Godot CPU submission are measured separately. The `FramePostDraw` interval measures mutation through the frame's draw notification. It omits physical display scanout and GPU execution attribution.

## Verification and reproduction

The replay checks stationary mesh reuse, a one-region edit, two-region edits across a render seam within a root and across a signed root seam, bounded placement and unavailable coverage, opening geometry and verified wind response, and active introduction, movement, decay and retirement. The graphical replay dispatches Godot mouse and keyboard events, verifies edit submission through `FramePostDraw`, and checks the laboratory switch. The staged doorway opens to a proved miss and the multiplier changes from 25% to 100%. Closing restores the original proof and geometry. An earlier acquired view continues to produce the closed-door result. [Evidence directory](evidence/sandbox.0/)

The Release solution and viewer builds passed, with all 138 Release test groups. Headless Godot passed 24 checks each at 48 × 32 × 48, 64 × 32 × 64 and 128 × 64 × 128. The 27 graphical checks include actual rendered input and capture. Existing Godot laboratory checks and the independent occupancy, wind and active-flow project, binary and guide integrations passed. The bounded campaign matched 34 distinct proof and operation-count cases across 18 frozen and current workers from starting commit `77d8263183836132c53f332a10286e91a26cd1f4`. [Headless replay](evidence/sandbox.0/headless-64x32x64.json) · [Rendered replay](evidence/sandbox.0/sandbox-rendered.json) · [Frozen manifest](../benchmarks/sandbox.0-frozen.json) · [Frozen results](evidence/sandbox.0/frozen-controls.json.gz)

Run these from the repository root. The absolute output path makes the evidence available outside Godot's asset import tree.

```powershell
$godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe'
$out = Join-Path (Get-Location).Path 'artifacts/sandbox0'
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true
& $godot --path tools/Spatial.Viewer -- --sandbox
& $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox --sandbox-size=64x32x64 "--sandbox-output=$out/headless.json"
& $godot --path tools/Spatial.Viewer --resolution 1440x930 -- --sandbox --verify-sandbox-rendered "--sandbox-output=$out/rendered.json" "--sandbox-captures=$out/captures"
foreach ($mode in 'ordinary','stress-current','stress-held') {
    $seconds = if ($mode -eq 'ordinary') { 45 } else { 60 }
    & $godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- "--sandbox-run=$mode" "--sandbox-seconds=$seconds" "--sandbox-output=$out/$mode.json"
}
```

To repeat the frozen comparison, build the headless solution in Release, then build the frozen benchmark from the starting revision.

```powershell
git worktree add --detach artifacts/frozen-sandbox0 77d8263183836132c53f332a10286e91a26cd1f4
dotnet build SpatialLab.slnx -c Release
dotnet build artifacts/frozen-sandbox0/benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R17H.ps1 -Manifest benchmarks/sandbox.0-frozen.json -Suite Application -Runs 3 -ReportPath artifacts/sandbox-frozen.json -FrozenCheckout artifacts/frozen-sandbox0 -NoBuild
```

## Sustained host workloads

The ordinary replay allocates 9 seconds each to navigation, local edits, boundary edits, doorway toggles and combined environmental consumption. Stress evolves 1,024 sources in 16 owners toward a 60 Hz update and publication cadence while sampling both fields and editing one block every two seconds. The held case retains the eight immediately preceding published flow observations. The current-only caller acquires for the duration of a particle sample batch. Each run warms for five seconds, then observes twelve seconds after retiring stress sources and releasing the retained observations. Collections run at runtime discretion.

The fixture targets 60 presented frames per second with a frame p95 of 20 ms, frame p99 of 33.3 ms and edit-to-`FramePostDraw` p95 of 33.3 ms. The stress case carries forward a 1.67 ms writer p99 screen at 60 Hz and a 2 ms blocking GC pause screen. Compare observed managed memory and process residency during the steady and retirement intervals, including generation counts. A short retirement sample can establish that represented authority disappears and can leave memory recovery unresolved.

### Complete workload results

The tables show the final graphical runs on a Ryzen 7 7800X3D and RTX 4070 Ti SUPER, Windows, Godot 4.7.2 Mono in OpenGL Compatibility at 1440 × 930. The host ran .NET 11.0.1, optimized managed assemblies in Godot's Debug output, workstation GC in Interactive mode, default runtime tiering and GC settings, a 60 FPS cap and VSync disabled. Frame intervals and service durations are elapsed wall time. Process CPU is the accumulated CPU time across threads and includes host work. [Ordinary trace](evidence/sandbox.0/ordinary.json.gz) · [Current-only stress trace](evidence/sandbox.0/stress-current.json.gz) · [Retained stress trace](evidence/sandbox.0/stress-held.json.gz)

| Workload | Frames | Frame median / p95 / p99 / max, ms | Edits | Edit-to-draw median / p95 / max, ms | Process CPU |
|---|---:|---:|---:|---:|---:|
| Ordinary, 45 s | 2,700 | 16.67 / 16.68 / 16.69 / 19.75 | 60 | 0.95 / 3.75 / 15.98 | 4.20 s |
| 1,024 active, current only, 60 s | 3,600 | 16.67 / 16.68 / 16.69 / 17.33 | 29 | 1.47 / 6.91 / 12.79 | 9.39 s |
| 1,024 active, eight predecessors, 60 s | 3,600 | 16.67 / 16.68 / 16.68 / 24.09 | 29 | 1.54 / 6.94 / 13.03 | 8.83 s |

| Workload | Update median / p95 / p99 / max, ms | Publish median / p95 / p99 / max, ms | Update + publish per frame p99, ms | Allocated MiB/s |
|---|---:|---:|---:|---:|
| Ordinary | 0.0003 / 0.0056 / 0.0108 / 0.628 | 0.0003 / 0.0074 / 0.0118 / 0.138 | 0.011 | 0.071 |
| Current only | 0.465 / 0.905 / 1.220 / 1.708 | 0.159 / 0.207 / 0.865 / 1.614 | 1.494 | 97.665 |
| Eight predecessors | 0.475 / 0.934 / 2.697 / 4.635 | 0.161 / 0.274 / 1.950 / 3.286 | 3.245 | 97.678 |

The ordinary case attempted 900 updates and 540 publications, of which 126 changed the published flow. It cast 2,745 aim rays in 5.48 ms, performed 432,000 wind samples and 1.95 million wind rays in 583 ms, and sampled and advected 259,200 active-flow tracers in 4.69 ms. Combined consumer work, including updating the particle instances, took 837 ms over 45 s. HUD refreshes took 3.77 ms total. The update and publish medians include idle calls after disturbances decay. Both stress runs completed 3,600 updates evolving all 1,024 sources and 3,600 changed publications. Each performed 576,000 wind samples and 345,600 flow samples. The current-only consumer holds its flow observation through one 192-position sample batch. In the retained case the oldest of the eight predecessors was held for about 137 ms on average.

### Geometry and interaction

The ordinary run staged and published 41,305 initial occupied cells in 42.46 ms. Processing all 256 render regions produced geometry in 136 of them, with 54,456 vertices and 27,228 triangles. The initial mesh took 53.05 ms across occupancy reads (14.03 ms), exposed-face extraction (14.09 ms), array generation (11.59 ms) and CPU submission (13.34 ms). The 540 static navigation frames rebuilt zero regions. The following phase medians are exclusive and can come from different samples.

| Ordinary stage | Edits × rebuilt regions | Occupancy mutation, ms | Mesh read, ms | Face extraction, ms | Arrays, ms | Submission, ms | Edit-to-draw median / max, ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| B local | 15 × 1 | 0.041 | 0.029 | 0.008 | 0.051 | 0.077 | 0.85 / 12.14 |
| C seams | 15 × 2 | 0.039 | 0.037 | 0.010 | 0.088 | 0.115 | 0.95 / 1.28 |
| D doorway | 15 × 2 | 0.033 | 0.039 | 0.017 | 0.194 | 0.171 | 1.30 / 15.98 |
| E environment | 15 × 1 | 0.025 | 0.022 | 0.008 | 0.046 | 0.068 | 0.89 / 15.21 |

The 15.98 ms doorway sample spent 14.70 ms of elapsed time in face extraction. Similar isolated spikes occurred with one-region edits. There were zero collections in the ordinary run. The phase clocks measure elapsed spans, including any time spent off CPU or compiling. Frame cap and rendering overhead can obscure differences in individual operations.

### GC and retirement

| Workload | Gen0 / Gen1 / Gen2 counts in the measured window | Total GC pause, ms | Timed suspensions / max, ms | Managed early → steady end → retirement, MiB | Working set early → steady end → retirement, MiB |
|---|---:|---:|---:|---:|---:|
| Ordinary | 0 / 0 / 0 | 0 | 0 / unavailable | 7.35 → 10.56 → 10.68 | 247.49 → 257.41 → 257.64 |
| Current only | 540 / 450 / 450 | 239.84 | 990 / 1.39 | 17.85 → 17.81 → 13.44 | 287.92 → 275.35 → 276.65 |
| Eight predecessors | 546 / 455 / 455 | 346.57 | 997 / 3.23 | 7.22 → 5.51 → 8.60 | 265.46 → 258.04 → 260.39 |

Totals use `GC.GetTotalPauseDuration()`. Per-event evidence pairs runtime GC suspension and restart events for GC-related reasons. The listener reported zero drops and unpaired events. Both stress cases reached zero active sources, represented cells, published dynamic owners and held views after retirement. Current-only observed one more collection in each generation, with managed memory dropping by 4.37 MiB. The retained case had zero further collections and managed memory rose by 3.10 MiB. Both working sets grew by 1–3 MiB during retirement. These process samples include Godot and native resources. The managed estimates describe twelve-second trajectories sensitive to collection timing. Long-term memory recovery remains open.

The retained case exceeded both stress screens while meeting the frame and edit targets. The preflight series ran the same replay before the final doorway-status and argument validation changes. It showed a similar 3.47 ms retained writer p99 and 3.73 ms maximum pause, compared with 1.43 ms and 1.14 ms in the current-only run. Its retained case observed one more collection in each generation after retirement and a 1.31 MiB decrease in managed memory. Both series used the same case order and one machine. [Preflight ordinary](evidence/sandbox.0/preflight-ordinary.json.gz) · [Preflight current only](evidence/sandbox.0/preflight-stress-current.json.gz) · [Preflight retained](evidence/sandbox.0/preflight-stress-held.json.gz)

AHFF.3A-E measured a 15.88–16.23 ms retained-writer p99 in its console fixture. The 3.25–3.47 ms paired p99 in Godot describes a different application workload and schedule. Attribution to staging, validation, partitioning or GC remains unresolved. [AHFF.3A-E runtime evidence](AHFF.3A-E.md#sustained-writer-and-reader-results)

## Follow-up

Use a paired host CPU and allocation trace on the 1,024-source cases before choosing a writer optimization. Repeat the runs with and without pause-event tracing, and identify which allocations grow with activity and which are required by retained authority. For meshing, profile the occasional phase spikes before pursuing a bulk halo read or a more complex extractor. Compare direct wind and the existing prepared path at matched tracer fidelity if a consumer needs materially more than 320 wind samples per sampling tick.

R1-Wide is a deferred comparison candidate for shallow indexed occupancy and optional virtual 4³ ray subdivisions. This checkpoint supplies practical meshing, edit and closest-hit comparison fixtures. [R1-Wide research note](../PROJECT_MEMORY/FUTURE_RESEARCH.md#r1-wide)
