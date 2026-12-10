# Current state and handoff

Updated 2026-12-10.

## Last completed work

The current proposal is [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md). It carries forward the v0.4 kernel and consumer decisions and clarifies module dependencies, activation states, shared viewer extensions, diagnostic lifetimes and isolated versus combined benchmarks. R1.5 was authorized after provisional acceptance of the three-backend comparison.

R1.7B3 reached its review boundary. The [review and evidence](../docs/R1.7B3.md) record 59 correctness groups, 209 workers, 627 matching frozen checksums and Godot editor/viewer smoke. Recursive separate and packed SoA, tiled AoSoA and a sparse hybrid are opt-in for explicit occupancy. They use compact parent-owned terminal words and share unchanged numeric arrays, with native columnar composition and compressed columnar paths outside the prototype.

The 64-child mask scan falls from 143.32 to 24.13 ns with packed columns, while a random terminal probe rises from 49.19 to 57.64 ns. At 4.19 million unrelated bricks, recursive packed SoA uses 35.63 MiB live versus 67.06 MiB for siblings and 33.28 MiB for two-level pages. Compact pages lead shuffled reads on this fixture. The sparse hybrid preserves sibling backing size on the one-brick-root control. The selected-column synthetic buffer refreshes 256 B after one changed block in a 1,024-block working set. A packed deletion can move 1,023 blocks, while stable slots preserve unaffected destinations. The Parent records tab visualizes these controls and retained relative data.

R1.7E2 reached its review boundary. The [R1.7E2 review](../docs/R1.7E2.md) records 57 correctness groups, 98 workers across the primary, aggregate and frozen comparisons, 1,172 matched frozen checksums and a Godot editor/viewer smoke. The opt-in controls include a single active terminal run, grouped trie reconstruction for split and overlay, and independent overlay ablations for scratch retention and exact mask bounds. The Uniform regions tab compares staged authority, reconstructed groups and held publications.

For the 64-cell tunnel, the immediate overlay takes 126.34 µs edit-to-visible, the grouped overlay 10.56 µs, and grouped with mask bounds 6.90 µs. The explicit control takes 7.80 µs. Native overlay backing stays at 3,188 B. At 128 rays the complete trace remains slower than explicit, at 98.34 versus 81.37 µs. The aligned cavity retains its native advantage. Terminal runs win the single-tile and repeat-one-cell controls. Grouping loses on 128 independent roots and retains 95,876 B of scratch on that trace. A fully canceled mixed root can preserve snapshot identity and valid optional aggregate results. Per-edit eager aggregation requires the immediate writer.

R1.7F2 reached its review boundary. The [review and evidence](../docs/R1.7F2.md) record 53 passing correctness groups, 84 aggregate workers, 48 frozen/current scalar and native workers, 966 matched frozen case checksums and the Godot smoke. The optional sidecar compares per-edit eager, batched eager, uncached demand, snapshot cache, backing cache and hybrid policies on the explicit incremental octree and native overlay. Existing authoritative summaries stay in the spatial kernel. Optional results distinguish known occupied, known empty and unavailable coverage. A synthetic signed component tests relative, absolute and provider-dependent authority.

Carry both cache identities. Backing reuse helps with unrelated edits and adequate capacity. Snapshot keys can win when the observed root changes often. Uncached demand avoids cold-fill and eviction costs, and handles analytical uniform regions cheaply. Preserve the cache-pressure and concurrent-miss regressions alongside the wins. The Aggregates tab shows staged and published changes, cold/warm requests, dependency updates and held revisions.

R1.7F reached its review boundary. The [R1.7F review](../docs/R1.7F.md) records 49 passing correctness groups, 108 final benchmark workers, 339 scalar case checksums matched to frozen R1.7E, and the Godot editor/viewer smoke. The independent query switches are prepared signs, moving Morton, axis rows, octant rejection and child tables. A separate combined option uses signs, moving Morton, rows and child tables. Scalar remains the default and is specialized at query entry. Division remains canonical for all installed traversal paths because reciprocal and incremental arithmetic changed rounded crossings in the numerical screen.

Axis rows reduce the isolated row miss from 29.81 to 18.62 ns and the 64-tree 256-terminal miss from 21.880 to 19.556 µs. The combination brings that world ray to 19.047 µs while preserving root and child work. It increases the long scattered trace at 1,024 rays/edit from 29.409 to 29.945 ms. Octant rejection helps a narrow virtual miss fixture and costs extra when fine walking still follows. Keep the switches for matched ablations. The Single block viewer shows candidate masks, actually rejected octants and a separate scalar replay count.

The accepted [R1.7E review](../docs/R1.7E.md) records 46 passing correctness groups, 24 benchmark workers and the Godot editor/viewer smoke. Both native occupancy layouts are opt-in. They publish immutable uniform authority and mixed terminals, use wide logical counts, and share terminal and branch backing across revisions. A depth-30 solid root carries 2⁹⁰ occupied cells in one 16-byte root slot with zero terminals. One excavation produces 29 descriptor slots on overlay versus 225 on split, and refill returns both to one slot.

At width 128, tracked solid storage fell from 749,132 to 156 bytes and exact closest-ray latency from 390.9 to 133.9 ns with overlay. The aligned cavity workload at 128 rays per publication improved from 48.46 to 27.26 µs. The fine tunnel at the same ratio rose from 80.88 to 201.74 µs because staged writes repeat mixed ancestor updates. Carry both workloads, the point-painted and brick-fed checkerboards, and the two- and eight-version history cases into later composition work. The new Uniform regions tab also provides bounded native excavation and a 1,024³ coarse lab.

The accepted [R1.7D review](../docs/R1.7D.md) records 43 passing correctness groups, 90 passing benchmark workers and the Godot editor/viewer smoke. Optional immutable nominal-root indexes skip empty spans on axis-aligned rays and charge the original finite work budget. Both candidates share backing across stable-membership revisions. The midpoint index is the leading sparse opt-in choice. Keep the median BVH as a comparison and root-coordinate DDA as the default and fallback.

At 262,144 root widths the late hit fell from 3.909 ms to 1.125 µs, with actual probes dropping from 262,145 to three and logical root tests staying at 262,145. At 8,192 densely intersected roots it rose from 2.666 ms to 2.901 ms. At 4,096 background roots one membership change rose from 91.34 to 416.19 µs on a flat directory. With Hash256 fixed, a stable-root edit was 1.069 versus 1.081 µs, while a membership change was 3.125 versus 359.600 µs. Scenarios now show allocated root-index nodes, nominal candidates, rejected nodes, skipped spans, probe counts, optional tighter coverage and the index revision before and after removal.

The accepted [R1.7C review](../docs/R1.7C.md) records 40 passing correctness groups, 186 passing workers across the main, Hash256 and full-resident campaigns, and the Godot editor/viewer smoke. Immutable sibling arrays offer opt-in path compression in both tree layouts. The 24-byte descriptor stores up to 84 address bits, derives bounds from the parent and shares an immutable endpoint. The logical cap, budget, proof and candidate rules agree with the existing single-child clipping reader. The Scenarios tab independently displays implicit path prefixes.

In the depth-30 64-tree chain, exact ray time fell from 920 to 226 ns and allocated visits and clips each fell from 14 to one while the reader charged 14 logical tests. At 16,384 one-brick roots, flat-directory live storage fell from 7.92 to 4.92 MiB. At 4.19 million unrelated resident bricks it stayed at 67.06 MiB, with coherent points increasing from 40.31 to 65.50 ns. The 256-local-edit and scattered split latency regressions persist. Retain compressed siblings for sparse opt-in workloads and packed rebuild as the default.

The accepted [R1.7B2 review](../docs/R1.7B2.md) records 37 passing correctness groups, 168 main workers, 24 frozen R1.7B workers, 36 supplemental workers and the Godot editor/viewer smoke. The Scenarios tab includes a partitioned page mode with directory publication counters and exact global bounds.

For the fixed balanced edit, hash 256 at 16,384 roots reduced page-writer edit-to-visible time from 301.71 to 1.81 µs. At 65,536 roots it reduced 1,440.73 to 4.28 µs and transferred 275 instead of 65,536 root entries. Eight held versions at 16,384 roots added 43.6 instead of 6,024 KiB of shared-aware backing. Forced hash collisions raised the same candidate to 208.63 µs at 16,384 roots. Partition lookup adds cost, especially to missing-root points. Keep hash 256 opt-in, preserve hash 64 and spatial 256 as controls, and retain the flat default.

R1.7G composition assurance is the proposed subsequent checkpoint and requires separate authorization. Preserve the matched writer and traversal controls, optional aggregate states, fine tunnel, aligned cavity, independent roots and retained-reader cases. Persistent root indexing and optional consumers remain separate experiments.

The [R1.7G evaluation amendment](R1.7G_EVALUATION.md) governs absolute cost accounting, measured crossovers and composition evidence when that campaign is reached. The [future research agenda](FUTURE_RESEARCH.md) records moving-domain composition, adaptive structural physics and query-driven spatial computing and rendering. The [component composition addenda](COMPONENT_COMPOSITION.md) preserve independent resolutions, reversible condensation, relative deltas and aggregate dependencies for R2/R3, with cache cases linked from R1.7F2.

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
