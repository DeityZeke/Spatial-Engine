# SpatialLab

SpatialLab is a headless spatial-kernel experiment with a separate Godot viewer. R1.4 compares the brick grid, compact octree and 64-tree using the same terminal occupancy and the same editable door corridor. See the [current proposal](SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md), [R1.4 review](docs/R1.4.md) and [project memory](PROJECT_MEMORY/README.md).

## Build and test

Run from the repository root with .NET SDK 11.0.101.

```powershell
dotnet build SpatialLab.slnx -c Release
dotnet run --project tests/Spatial.Tests/Spatial.Tests.csproj -c Release --no-build
```

The test executable reports grouped checks and exits nonzero on failure. The headless solution contains the core, tests and benchmarks. All three build with the base .NET SDK.

## Benchmark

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

This writes `artifacts/r1.4-benchmark.json`. The script records hardware and SDK metadata and disables tiered compilation for R1.2 and later runs.

## Viewer

Use Godot 4.7.2 .NET. Set `$godotDir` to the extracted Godot directory. The [local setup note](PROJECT_MEMORY/HANDOFF.md#local-setup) records the verified installation.

```powershell
$godot = Join-Path $godotDir 'Godot_v4.7.2-stable_mono_win64_console.exe'
$godotFeed = Join-Path $godotDir 'GodotSharp/Tools/nupkgs'
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj "-p:RestoreSources=$godotFeed" -p:NuGetAudit=false
& $godot --path tools/Spatial.Viewer
```

The viewer opens on **Door corridor**. Select **Brick grid**, **Compact octree** or **64-tree** to replay the same ray and published scene. Use **Stage open** and **Publish edit** to change all three snapshots. The index and voxel sliders step through actual traversal, and the limits control work and permitted voxel evidence. The hierarchy inspector displays logical depth, the child presence and full masks, or the terminal occupancy word. Hierarchy work counts root probes and child-region tests. Grid work counts directory probes. Use the wheel to zoom, middle drag to pan and **Orbit 90°** to rotate.

On the **Single block** tab, choose a local Y slice, select a voxel, and change logical depth to inspect its containing cell. The occupancy panel shows the finest-cell sample while the inspector derives bounds for the requested level. Use Toggle selected, Fill, Clear and Reset to edit the block. The ray controls change the local origin, direction and parameter limit. The replay slider steps through real DDA visits, and the result is checked against the dense reference. Open `tools/Spatial.Viewer/project.godot` in Godot 4.7.2 .NET and press F5 to build and run it. The viewer declares `net11.0` in its project file so Godot's project migration uses the same framework as the core.

```powershell
& $godot --headless --path tools/Spatial.Viewer --quit-after 60 -- --verify
```

The headless smoke run exercises both labs, including door publication, capped results, and replay. The following commands capture the open door, the second single-block replay step and a selected 64-tree branch.

~~~powershell
$capture = Join-Path (Get-Location).Path 'artifacts/r1.2-replay-step-2.png'
[IO.Directory]::CreateDirectory((Split-Path -Parent $capture)) | Out-Null
$doorCapture = Join-Path (Get-Location).Path 'artifacts/r1.3-door-open.png'
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --door-open "--capture=$doorCapture"
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --replay-step=2 "--capture=$capture"
$treeCapture = Join-Path (Get-Location).Path 'artifacts/r1.4-wide64.png'
& $godot --path tools/Spatial.Viewer --audio-driver Dummy -- --backend=wide64 --brick-step=2 "--capture=$treeCapture"
~~~
