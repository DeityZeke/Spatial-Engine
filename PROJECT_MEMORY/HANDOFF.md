# Current state and handoff

Updated 2026-12-08.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.5 was authorized after provisional acceptance of the three-backend comparison.

R1.7A reached its review boundary. [R1.7A](../docs/R1.7A.md) adds opt-in sibling-range path copying with immutable readers and eager traversal summaries. The Release build passed 32 test groups. The 105 campaign workers, 27 frozen R1.6 control workers and the Godot editor and viewer smoke passed. The viewer can compare both publication modes at the same scenario revision.

One mixed-parent edit took 82.03 → 0.54 µs on the octree and 61.42 → 0.41 µs on the 64-tree. The incremental variants had higher cost for the 256-edit local batch, larger live memory for sparse roots, and similar reader cost to current rebuilds. The current shared traversal was 3–7% slower against frozen R1.6 group medians. At 16,384 roots, directory copying and global bounds/count scanning dominate. Both incremental trees overtake the grid on the long-ray mixed trace at one query per edit, the lowest sampled rate.

R1.7B requires separate authorization. Use packed rebuild and sibling path copying as baselines for independent SoA/AoSoA, page-granularity, compact-reference and arithmetic-versus-table trials. Keep demand-driven aggregates separate from the eager baseline. [Ideas](IDEAS.md) preserves the supplementary compact-publication, cache and future Spatial Observation and Publication module scope.

The accepted [R1.6 baseline](../docs/R1.6.md) covers the wider resident sweep and spatial proofs. Keep the original R1.3 2.84 µs sample and the R1.5 reproduction at 1.41–1.45 µs in the [R1.5 reconciliation](../docs/R1.5.md). The discrepancy remains unexplained.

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
