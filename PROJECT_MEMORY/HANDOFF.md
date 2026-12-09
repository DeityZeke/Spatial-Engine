# Current state and handoff

Updated 2026-12-08.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.5 was authorized after provisional acceptance of the three-backend comparison.

R1.6 has reached its review boundary. The [R1.6 review](../docs/R1.6.md) records the six-group campaign, exact and capped proof coverage, mutation phase timings, memory accounting and the prioritized R1.7 experiments. The first 54 workers and the final 18 E/F workers passed. The Scenarios tab shows calculated backing slots for the selected published snapshot. Kernel correctness passed 28 groups, and the Godot editor and viewer smoke passed.

The grid scales with empty brick probes. Both trees reduce that work substantially and still probe each empty root on the ray. Fixed local ray time stayed close across 1,024 to 4,194,304 unrelated bricks. The octree and 64-tree rebuild about 514 bricks for an unchanged mixed-parent toggle in the populated root. On the long mixed trace with 16-edit batches the crossover lies between 1 and 16 queries per edit. The short trace favors the grid throughout its measured range.

The next review gate is R1.7 authorization. Start with isolated incremental maintenance and dirty-path experiments if authorized, using all three R1.6 baselines and keeping proof and historical-snapshot parity. Keep the R1.3 2.84 µs sample and R1.5 reproduction at 1.41–1.45 µs in the [R1.5 reconciliation](../docs/R1.5.md). The discrepancy remains unexplained.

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
