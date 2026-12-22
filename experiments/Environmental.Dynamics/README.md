# Environmental Dynamics

[Supported contracts and external examples](../../docs/ENVIRONMENTAL_DYNAMICS.md) · Prescribed velocity and independent two-capacity heat. This directory also hosts private numerical research.

## Experimental clients

[Current interval and conservation contract](../../docs/ED.1B.3C.1.md) · [Engine capability map](../../docs/ED.1B.3C.1-capabilities.md). For fixed steps call `owner.Advance(StepInterval.Fixed(index, seconds), movement)` from index zero. For explicit schedules use exact accepted start and the next external deadline in seconds. Split at movement changes. A physical load resets the reporting interval.

Develop environmental numerics here. This assembly is independent of occupancy, the five supported environmental libraries, Godot and the original experiments. See the [architecture and capability map](../../PROJECT_MEMORY/ENVIRONMENTAL_ARCHITECTURE.md), [checkpoint evidence](../../docs/ED.1B.3B.md), [restart and observation corrections](../../docs/ED.1B.3B.1.md) and [historical recovery index](../../archive/Environmental.3A/README.md). Only the four types in the supported guide are public.

## Current development

[Independent inventory example](../../examples/Environmental.Dynamics.Sample/InventoryDemo.cs) · [3C decisions and reproduction](../../docs/ED.1B.3C.md) · [Offline replay](../../docs/evidence/ed.1b.3c/replay.html). Call Advance with one motion per accepted interval. Use Publish for held observations and Load with the same plan for physical rollback. Preserve the caller-owned future movement schedule. No inventory is required by bare Scalar.

Use Windows PowerShell and SDK 11.0.101 at the repository root. Choose fresh disposable output folders.

~~~powershell
dotnet build experiments/Environmental.Dynamics -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Dynamics/Verify.ps1 -Output artifacts/ed-quick
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Dynamics/Verify.ps1 -CleanExport -Output artifacts/ed-clean
~~~

Both checks exercise the [independent client](../../examples/Environmental.Dynamics.Sample/Program.cs), deployment references, scalar, pressure, exchange, restart, rollback and all 126 manufactured records. CleanExport uses committed HEAD. No recovery, browser or game host required. Current test definitions are maintained in Dynamics.Tests/Reference. The implementation never imports them. Build the optional Next adapter separately with `dotnet build experiments/Environmental.Dynamics.Next -c Release`.

## Historical and performance checks

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Dynamics/Verify.ps1 -History -Output artifacts/ed13b
~~~

This separately recovers both layers, runs the historical clients, builds the comparison host and compares the two generations against immutable evidence. It requires fresh output. For a different folder, pass its absolute baseline/experiments path to MSBuild as HistoryRoot on subsequent comparison builds. Never place recovered source under an active project. The full comparison takes several minutes. Run timing alone after correctness and other expensive campaigns have finished.

~~~powershell
$check='experiments/Environmental.Dynamics.Check'
$out='artifacts/ed13b/timing'
powershell -NoProfile -ExecutionPolicy Bypass -File "$check/Timing.ps1" -OutDir $out
if ($LASTEXITCODE) {throw 'timing'}
dotnet "$check/bin/Release/net11.0/Comparison.dll" analyze $out
if ($LASTEXITCODE) {throw 'analysis'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$check/Inspector.ps1" -Dir $out
~~~

The comparison host alone needs the recovered reference assemblies. The Frozen timing lane now uses ED.1B.3A, except OpConstant and OpWaves which use archived Spatial.Wind. Numerical parity still targets the separate ED.1A and ED.1B.1–3 sources. Witness logs and stored hashes remain independent. The former 3A instructions are preserved in the overlay. Run Workspace.ps1 in Dynamics.Check from the current revision to reproduce the scoped workspace counts against f9c155b. It needs the verified baseline for pre-retirement source line counts. For the delivered snapshot pass the recorded evidence revision explicitly.
