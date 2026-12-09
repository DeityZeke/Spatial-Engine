# Current state and handoff

Updated 2026-12-08.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.5 was authorized after provisional acceptance of the three-backend comparison.

R1.7B reached its review boundary. The [R1.7B review](../docs/R1.7B.md) records the isolated reader recovery, compact page variants, physical layouts and evidence. Release passed 34 correctness groups, all 168 main workers, both 45-worker reader studies, three template workers and six full-size resident workers. The Godot build and viewer smoke passed.

Passing a separate scalar slot index brought the packed A, B and D medians to within 0.8% of frozen R1.6 in the isolated study. Preserve the original frozen and R1.7A control builds. At 4,194,304 unrelated resident bricks, compact two-level pages used 33.28 MiB live versus 65.53 MiB for packed 64-tree. Peak worker memory rose from 678 to 830 MiB. Point reads, sparse-root memory and 256 local edits still constrain promotion. Packed rebuild is the default, and the Scenarios tab exposes the sibling and page variants.

R1.7B2 requires separate authorization. It targets root-directory copying and global metadata scans, which still dominate Group G at 16,384 roots. Hold local mutation constant, validate deletion of extreme bounds and first/last roots, and compare query overhead and historical memory. The [remaining experiments](IDEAS.md#remaining-r17-experiments) keep this work separate from top-level ray acceleration, demand-driven caching and optional observation consumers.

The [R1.7A baseline](../docs/R1.7A.md) isolates the benefit of localized mutation. Keep the [R1.6 baseline](../docs/R1.6.md) and the original R1.3 2.84 µs sample with its R1.5 reproduction of 1.41–1.45 µs. The [historical discrepancy](../docs/R1.5.md) remains unexplained.

## Kickoff boundary

The initial assignment covers **R1.0–R1.1** and ends at the R1.1 review. The first end-to-end editable door replay is R1.3. See the [kickoff and checkpoints](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md#151-r1--spatial-kernel-laboratory).

1. Set up a fresh, independent project, a headless correctness and benchmark harness, one deterministic smoke fixture, and reproducible commands.
2. Record the runtime, supported platforms, units, accepted coordinate range, root geometry, maximum logical depth, rounding, provisional memory budget and bit order.
3. Implement the local binary lattice, derived cell geometry, parent and child relationships, and the eight-byte occupancy primitive. Cover negative coordinates, boundary ownership, overflow, all 64 bit indices and all eight virtual octants with independent checks.
4. Use a thin viewer to inspect real addresses, bounds and block occupancy. Measure kernel and viewer work separately.
5. Close R1.1 with the review findings, decisions, implementation summary, measured smoke results, memory accounting, visual evidence, reproduction commands and remaining risks. Record Git status and commit where applicable.

The [R1.1 review](../docs/R1.1.md) records the original build, eight tests, benchmark and viewer evidence.

## Local setup

- Workspace: `D:\MEGA\Godot Projects\Spatial Engine`
- Godot .NET editor: `D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64.exe`
- Godot .NET console executable: `D:\Program Files\Godot_v4.7.2-stable_mono_win64\Godot_v4.7.2-stable_mono_win64_console.exe`
- Both executables and the `GodotSharp` directory were verified on disk. Godot 4.7.2 .NET ran both the headless viewer smoke and the rendered capture on 2026-12-08.
- The checkpoint pins .NET SDK 11.0.101. The Godot viewer builds against the packages bundled in the verified editor directory. The headless solution builds independently. The viewer explicitly declares `net11.0` because the Godot editor inserts its `net8.0` default when the framework is inherited only from `Directory.Build.props`.
