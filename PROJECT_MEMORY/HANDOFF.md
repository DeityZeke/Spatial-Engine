# Current state and handoff

Updated 2026-12-08.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.2 was authorized after the R1.1 review.

R1.2 has reached its review boundary. The independent dense oracle, scalar block DDA, primitive benchmark and editable 3D traversal replay are implemented. Retain the XZ bit inspector for future 3D block selection. See the [R1.2 review](../docs/R1.2.md) for parity counts, measurements and viewer evidence.

The next gate is R1.3, a sparse brick grid with two-stage DDA and the initial multi-chunk door trace. The compact octree, 64-tree and future consumers remain in later gates. UltraSim remains separate.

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
