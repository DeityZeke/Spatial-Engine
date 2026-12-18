# SpatialLab · earlier development instructions

Historical guide retained through 2E. Start with the [maintained guide](README.md).

SpatialLab is an exploratory engineering project for efficient access to spatial information in an implicit lattice. It studies storage, traversal, filtering, retrieval and processing through spatial mechanisms, working consumers and measured comparisons. The headless kernel provides signed addressing, staged occupancy, immutable acquired views, bounded region and ray proofs, and optional aggregate observations. Independent wind and flow components can sample the same lattice. Godot hosts the individual laboratories. [Occupancy quick start](docs/SpatialKernel-QuickStart.md) · [Wind integration](docs/Wind-Integration.md)

The Design Reference describes the project's enduring direction. The Adaptive Operating Band describes proposed research. Project memory tracks implementation and decisions, and checkpoint reports link to the measured evidence. [Design Reference](SPATIALLAB_DESIGN_REFERENCE.md) · [Adaptive Operating Band](docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [Project memory](PROJECT_MEMORY/README.md)

Open **Interactive sandbox** in Godot to navigate and edit the world. **Sandbox.1A** prepares terrain around the camera and reports current demand and mesh ownership in the sidebar. Choose **New expanded world** for [Sandbox.1B destinations and comparisons](docs/Sandbox.1B.md). Switching fixtures resets edits. Compact remains the Sandbox default. Lean, Compact and Uniform remain the supported profiles. [Controls](docs/Sandbox.0.md) · [Terrain policy, evidence and verification](docs/Sandbox.1A.md) · [Runtime diagnostics](docs/Sandbox.0-D.md) · [WSVT.0 results](docs/WSVT.0.md)

Enable **Shelter active flow** to compare amber tracers before and after opening the workshop with B. The two doorway probes show how separate paths respond to a partial opening. [Sandbox.2 experiment](docs/Sandbox.2.md) · [Independent sampling example](docs/Responsive-QuickStart.md)

Choose **Open thermal lab** for the [Sandbox.3A thermal experiment](docs/Sandbox.3A.md). Press **Run**, click the slice and move or remove a heater. The insulated field retains deposited heat. [Independent thermal reader](docs/Thermal-QuickStart.md) Select **Load partition** for [Sandbox.3B](docs/Sandbox.3B.md). Open the door, close it, remove the heater and replace the material under the probe.

Select **Local detail** for [Sandbox.3C](docs/Sandbox.3C.md). Add a 1 m wall, run, open the gap and watch the east probe. Close the gap, remove the heater and wall, and watch the fine patches merge as temperature differences diminish.

## Build and test

See [Sandbox.1B-M](docs/Sandbox.1B-M.md) for the corrected dictionary partition comparison, sparse and terrain memory results and commands for regenerating the evidence.

Run from the repository root with .NET SDK 11.0.101.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests/Spatial.Tests.csproj -c Release --no-build
```

The test executable reports grouped checks and exits nonzero on failure. The headless solution builds the core, independent reference, tests and benchmarks with the base .NET SDK. The Godot viewer is a separate build.

The optional headless `Spatial.Flow` project provides immutable prevailing flow and exact sparse local velocity operations over the shared lattice. The Godot **AHFF** tab exposes prevailing encodings and owner-local editing. AHFF.2B compares exact direct records, owner-local depth masks and compact bounded storage. [Prevailing quick start](docs/AHFF-QuickStart.md) · [Local flow quick start](docs/AHFF-Residuals-QuickStart.md) · [AHFF.2B report](docs/AHFF.2B.md)

AHFF.3A adds an experimental active component with localized disturbances, separately stepped simulation and immutable publication. See **AHFF → Active Flow** in the laboratory for current and retained tracer views. [Active flow quick start](docs/AHFF-Active-QuickStart.md) · [AHFF.3A report](docs/AHFF.3A.md)

## Benchmark

The [G3 campaign](docs/R1.7G3.md#reproduction) covers sparse and dense readers, native mutation and observation, complete workloads, and frozen comparisons. The [historical reports](PROJECT_MEMORY/HANDOFF.md) link to each checkpoint and its evidence.

```powershell
git worktree add --detach artifacts/frozen-r17g2b 987545c12766874cf4afe3171af49c2c72694dbd
git worktree add --detach artifacts/frozen-r17g2c 1c1acb39199421efb5d0ec5f789c8bce96f4327d
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R17G3.ps1
```

The runner also accepts the `Explicit`, `Native` and `Frozen` suites individually.

The R1.7H campaign compares the kernel and its benchmark adapters with project-authored conventional occupancy and loose object octrees. Other historical campaigns compare earlier SpatialLab configurations. A narrow comparison against an independently developed implementation remains planned. Run `scripts/Run-R17H.ps1 -Suite Screen -Runs 1` for the bounded screen or follow the report to reproduce the full matrix. [R1.7H application campaign](docs/R1.7H.md) · [Comparison principles](SPATIALLAB_DESIGN_REFERENCE.md#132-comparative-evidence)

The [R1.7H1 retained-region campaign](docs/R1.7H1.md) replays those jobs with typed region traversal, caller-owned output and retained native authority.

The [R1.7H2 distance-ordered campaign](docs/R1.7H2.md) compares exact nearest queries, sparse-root discovery and mixed operation costs across one million surface points and the existing object fixtures.

### Historical benchmark commands

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1
```

This writes `artifacts/r1.1-benchmark.json`. Run the expanded R1.2 measurements with this command.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1 -Checkpoint R1.2
```

This writes `artifacts/r1.2-benchmark.json`. To measure the sparse brick directory, world rays, publication and spacing workloads, run the R1.3 command.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1 -Checkpoint R1.3
~~~

This writes `artifacts/r1.3-benchmark.json`. To compare all three backends, run the R1.4 command.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1 -Checkpoint R1.4
~~~

This writes `artifacts/r1.4-benchmark.json`. The script records hardware and SDK metadata and disables tiered compilation for R1.2 and later runs. Use the following commands for bounded scenario screening, configurable headless replay and the historical timing reconciliation.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Benchmark.ps1 -Checkpoint R1.5
dotnet run --project benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release -- replay --scene=Sparse --spacing=48 --resident=8 --seed=0x5A152026
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/ReconcileSpacing.ps1
~~~

Replay accepts `--scene`, `--width`, `--height`, `--finest`, `--density`, `--spacing`, `--resident`, `--detail` and `--seed`. It emits JSON for the initial state and each staged and published edit, checked against an independent oracle. The reconciliation script accepts `-GitPath` if Git is outside PATH and writes `artifacts/r1.5-reconciliation.json`.

### R1.6 campaign

Run the six-group campaign and generate plots and a summary CSV from its raw evidence.

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1
~~~

The full campaign took about ten minutes on the recorded machine. For a short check, set one group and one run. For example, use `-Groups D -Runs 1` for proof limits. The [campaign review](docs/R1.6.md) records the tested limits, archived measurements and instructions for regenerating the checked-in plots.

### R1.7A publication experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17A
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7a-campaign.json
~~~

The [R1.7A review](docs/R1.7A.md) compares the packed rebuild writers with opt-in immutable sibling-range updates across the R1.6 query controls, edit batches and root-size sweeps. The incremental tree choices in the Scenarios tab display publication work at the same scenario revision.

### R1.7B physical storage experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17B
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7b-campaign.json
~~~

The [R1.7B review](docs/R1.7B.md) includes the isolated reader comparison, page layouts, resident scaling and bounded table screening. The Godot Scenarios tab shows page counts, compact terminal counts, copied bytes and shared page arrays.

### R1.7B2 directory experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17B2
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7b2-campaign.json
~~~

The [R1.7B2 review](docs/R1.7B2.md) compares the flat directory with independently published hash partitions and a spatially grouped control. Group G extends the root-count sweep. Groups J and K exercise membership changes, partition collisions and cross-root reads. The Scenarios tab includes a partitioned page mode with copied entries, bounds scan scope and global bounds.

### R1.7C path compression experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17C
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7c-campaign.json
~~~

The [R1.7C review](docs/R1.7C.md) compares opt-in compressed siblings with the existing one-child shortcut. In **Scenarios**, select a **Compressed paths** backend and toggle **Path prefixes** to display the intermediate logical bounds. The inspector and replay show allocated descriptors and logical tests separately.

### R1.7D top-level ray experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17D
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7d-campaign.json
~~~

The [R1.7D review](docs/R1.7D.md) compares optional root indexes with the default root stepper. In **Scenarios**, choose **Root spacing** and **64-tree · Root index**. Toggle **Root index** to see candidate order and skipped spans. Toggle **Coverage** to see each root's tighter published bounds.

### R1.7E uniform-region experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17E
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7e-campaign.json
~~~

The [R1.7E review](docs/R1.7E.md) compares explicit occupancy, split uniform coverage and inherited overrides. Open **Uniform regions** for the 1,024³ lab or select **Native excavation** from the existing Excavation scenario. The inspector reports represented cells and physical storage independently.

### R1.7F traversal experiment

~~~powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-R16.ps1 -R17F
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-R16.ps1 -InputPath artifacts/r1.7f-campaign.json
~~~

The [R1.7F review](docs/R1.7F.md) compares prepared signs, moving Morton indices, axis rows, virtual-octant rejection and compact child tables on matched layouts. In **Single block**, choose a traversal strategy and enable **Candidate mask** to inspect the shortcut and its actual fine traversal.

## Viewer

Use Godot 4.7.2 .NET. Set `$godotDir` to the extracted Godot directory. The [local setup note](PROJECT_MEMORY/HANDOFF.md#local-setup) records the verified installation.

```powershell
$godot = Join-Path $godotDir 'Godot_v4.7.2-stable_mono_win64_console.exe'
$godotFeed = Join-Path $godotDir 'GodotSharp/Tools/nupkgs'
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj "-p:RestoreSources=$godotFeed" -p:NuGetAudit=false
& $godot --path tools/Spatial.Viewer
```

The viewer opens on **Door corridor**. Select **Brick grid**, **Compact octree** or **64-tree** to replay the same ray and published scene. Use **Stage open** and **Publish edit** to change all three snapshots. The index and voxel sliders step through actual traversal, and the limits control work and permitted voxel evidence. The hierarchy inspector displays logical depth, the child presence and full masks, or the terminal occupancy word. Hierarchy work counts root probes and child-region tests. Grid work counts directory probes. Use the wheel to zoom, middle drag to pan and **Orbit 90°** to rotate.

On **Scenarios**, choose Building, Sparse regions, Excavation or Fragmented, adjust the active generation controls and press **Generate**. The backend selector keeps the published scenario, camera and ray. The status shows calculated reserved backing slots for the selected backend. **Display L** limits the hierarchy overlay. **Footprint L** selects the queried region, and **Cap query** enables the independent inspection and work limits. **Region index** selects an actual or virtual region, and **Ray replay** shows recorded index and fine traversal. The camera uses wheel zoom, middle drag and quarter-turn orbit.

On the **Single block** tab, choose a local Y slice, select a voxel, and change logical depth to inspect its containing cell. The occupancy panel shows the finest-cell sample while the inspector derives bounds for the requested level. Use Toggle selected, Fill, Clear and Reset to edit the block. The ray controls change the local origin, direction and parameter limit. The replay slider steps through real DDA visits, and the result is checked against the dense reference. Open `tools/Spatial.Viewer/project.godot` in Godot 4.7.2 .NET and press F5 to build and run it. The viewer declares `net11.0` in its project file so Godot's project migration uses the same framework as the core.

```powershell
& $godot --headless --path tools/Spatial.Viewer --quit-after 60 -- --verify
```

The headless smoke run exercises door publication, local traversal, representation changes, native mutation, aggregate observations and prepared records. **Uniform regions** shows inherited authority, staged edits and historical publications. **Aggregates** compares observation policies and semantic dependencies. **Parent records** shows packed ranks, native words, and prepared column refresh. G3 adds the direct-point candidate presets `--direct-column-roots` and `--native-direct-points`. The following commands capture earlier fixtures.

~~~powershell
$capture = Join-Path (Get-Location).Path 'artifacts/r1.2-replay-step-2.png'
[IO.Directory]::CreateDirectory((Split-Path -Parent $capture)) | Out-Null
$doorCapture = Join-Path (Get-Location).Path 'artifacts/r1.3-door-open.png'
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --door-open "--capture=$doorCapture"
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --replay-step=2 "--capture=$capture"
$treeCapture = Join-Path (Get-Location).Path 'artifacts/r1.4-wide64.png'
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --backend=wide64 --brick-step=2 "--capture=$treeCapture"
$scenarioCapture = Join-Path (Get-Location).Path 'artifacts/r1.5-sparse.png'
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --scenario=sparse --backend=wide64 --scenario-edit --virtual "--capture=$scenarioCapture"
~~~
