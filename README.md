# SpatialLab

SpatialLab is a headless spatial-kernel experiment with a separate Godot viewer. The R1.1 prototype implements a binary lattice and a compact voxel occupancy block. See the [current proposal](SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md), [R1.1 review](docs/R1.1.md) and [project memory](PROJECT_MEMORY/README.md).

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

This writes `artifacts/r1.1-benchmark.json`. To run through the .NET CLI directly, use `dotnet run --project benchmarks/Spatial.Benchmarks/Spatial.Benchmarks.csproj -c Release`. The script includes the Windows CPU model and SDK version in the report.

## Viewer

Use Godot 4.7.2 .NET. Set `$godotDir` to the extracted Godot directory. The [local setup note](PROJECT_MEMORY/HANDOFF.md#local-setup) records the verified installation.

```powershell
$godot = Join-Path $godotDir 'Godot_v4.7.2-stable_mono_win64_console.exe'
$godotFeed = Join-Path $godotDir 'GodotSharp/Tools/nupkgs'
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj "-p:RestoreSources=$godotFeed" -p:NuGetAudit=false
& $godot --path tools/Spatial.Viewer
```

Choose a local Y slice, select a voxel, and change logical depth to inspect its containing cell. The occupancy panel shows the finest-cell sample while the inspector derives bounds for the requested level. Open `tools/Spatial.Viewer/project.godot` in Godot 4.7.2 .NET and press F5 to build and run it. The viewer declares `net11.0` in its project file so Godot's project migration uses the same framework as the core.

```powershell
& $godot --headless --path tools/Spatial.Viewer --quit-after 60 -- --verify
```

The headless smoke run exercises the same signals as the interactive controls and checks the displayed values against the deterministic fixture.
