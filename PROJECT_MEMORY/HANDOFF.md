# Current state and handoff

Updated 2026-12-09.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.5 was authorized after provisional acceptance of the three-backend comparison.

R1.7C reached its review boundary. The [R1.7C review](../docs/R1.7C.md) records 40 passing correctness groups, 186 passing workers across the main, Hash256 and full-resident campaigns, and the Godot editor/viewer smoke. Immutable sibling arrays now offer opt-in path compression in both tree layouts. The 24-byte descriptor stores up to 84 address bits, derives bounds from the parent and shares an immutable endpoint. The logical cap, budget, proof and candidate rules agree with the existing single-child clipping reader. The Scenarios tab can independently display implicit path prefixes.

In the depth-30 64-tree chain, exact ray time fell from 920 to 226 ns and allocated visits and clips each fell from 14 to one while the reader charged 14 logical tests. At 16,384 one-brick roots, flat-directory live storage fell from 7.92 to 4.92 MiB. At 4.19 million unrelated resident bricks it stayed at 67.06 MiB, with coherent points increasing from 40.31 to 65.50 ns. The 256-local-edit and scattered split latency regressions persist. Retain compressed siblings for sparse opt-in workloads and packed rebuild as the default.

The accepted [R1.7B2 review](../docs/R1.7B2.md) records 37 passing correctness groups, 168 main workers, 24 frozen R1.7B workers, 36 supplemental workers and the Godot editor/viewer smoke. The Scenarios tab includes a partitioned page mode with directory publication counters and exact global bounds.

For the fixed balanced edit, hash 256 at 16,384 roots reduced page-writer edit-to-visible time from 301.71 to 1.81 µs. At 65,536 roots it reduced 1,440.73 to 4.28 µs and transferred 275 instead of 65,536 root entries. Eight held versions at 16,384 roots added 43.6 instead of 6,024 KiB of shared-aware backing. Forced hash collisions raised the same candidate to 208.63 µs at 16,384 roots. Partition lookup adds cost, especially to missing-root points. Keep hash 256 opt-in, preserve hash 64 and spatial 256 as controls, and retain the flat default.

R1.7D is the next proposed checkpoint and requires separate authorization. Compare an independent top-level ray accelerator with empty-root DDA over otherwise matched root snapshots. Sweep root gaps and clustering while checking signed seams, exact and capped proof and candidate parity, unavailable roots, local-read overhead, edit-to-visible cost and retention. Demand-driven caching and optional observation consumers remain separate experiments.

Keep the [R1.7B](../docs/R1.7B.md) reader and compact page controls. Compact two-level pages lowered full-size live memory and raised the worker peak from 678 to 830 MiB. The 256-local-edit latency regression persists even with small actual page writes. The [R1.7A](../docs/R1.7A.md) baseline isolates local maintenance and the [R1.6](../docs/R1.6.md) baseline records wider resident and query behavior. Retain the R1.3 2.84 µs sample and R1.5 reproduction at 1.41–1.45 µs in the [historical reconciliation](../docs/R1.5.md).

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
- Both executables and the `GodotSharp` directory were verified on disk. Godot 4.7.2 .NET ran both the headless viewer smoke and the rendered capture on 2026-12-09.
- The checkpoint pins .NET SDK 11.0.101. The Godot viewer builds against the packages bundled in the verified editor directory. The headless solution builds independently. The viewer explicitly declares `net11.0` because the Godot editor inserts its `net8.0` default when the framework is inherited only from `Directory.Build.props`.
