# Consolidation.1C | Frozen competition plan

17 December 2026. Start clean at c5de52e374df141dc7468e8b265ef7d0dd70357c. [1B](Consolidation.1B.md) accepted with gaps. Follow the [method](../SpatialLab-Experiment-Method.md), signed logical lattice and [existing protocol](Consolidation.1B-plan.md). No candidate code or timing before this commit. Keep everything experimental and local. No microvoxel work or changes to environmental laws.

## Can the cheaper representation pay its ownership costs?

| ID | Contract under test |
|---|---|
| A0 Compact, A1 Lean, A2 Uniform | Current published point, aligned classification, native ray, edits and history. Omit unsupported Lean enumeration. Preserve wider existing capabilities. |
| A3 published, A4 mutable | Current SandboxChunks planes. A4 current-only. Aligned 8³ classification and copy, closest. A3 already partitions but always owns a plane even for full chunks. |
| A5 | FrozenChunks historical read-only known binary. Compare on its own common StorageFixture. |
| C0 | Same signed keys and mixed Hash256 partitioning as A3. Omit empty known chunks, full descriptor, dense mixed 64 ulong words. Separate optional unavailable plane, including coverage-only chunks. |
| C1 | C0 plus sorted ushort exceptions for 1–255 occupied, inline singleton. |
| C2 | C1 plus symmetric holes for 1–255 empty positions against full. Dense wins the 256 tie. Unknown cells have clear occupied bits and independent authoritative coverage. |
| T3 | Native supported profile readers and paged WSVT summaries. No hierarchy copied into C. |

Use X-fast local indices, immutable descriptors in ordinary dictionary entries, staged writable data, one copied bucket per touched partition plus outer reference vector. Single writer, volatile version handoff. Last edit wins. Explicit discard and empty publish preserve revision. A nonempty staged batch advances once even if self-cancelling, as A3. No payload mutation after publication. No promises of identical internal ordering, universal region APIs, object discovery, continuous fields or arbitrary precision traversal. C3 deferred unless separate ownership overhead exceeds 128 B/chunk after attributable directory, staging and payload in both isolated workers and sufficient budget remains. Dictionary entry descriptors already consolidate singleton storage. Avoid guessing object overhead from a residual.

## Traversal independent of encoding

T0 regular 16³ DDA. T1 clips to exact chunk envelope of occupied **and unavailable** support. Grow on insert, recompute on boundary retirement. T2 adds sparse counts of nonempty chunks in globally aligned 1,024³ regions. Share immutable counts until membership changes. This one shallow secondary index targets long internal gaps, accepts a 64-chunk scan within populated regions and remains distance dependent. T0 and T1 can run without T2. Charge maintenance including bounds, change of membership and removal. Compare A3 world and explicit matched chunk envelope, T0–2 on C2 and native T3 without altering native proof budgets. World for synthetic rays ±2²¹, unit cells, half-open t. Include exact target coordinates, interval, any vs closest, earlier gaps, exhausted physical probe budgets and no false resolution. Diagnostic trace is optional. Count summary, directory, missing, resident and fine work separately. No per-cell dense world.

* R0 empty, R1 outside tight support, R2 early, R3 distant, R4 two anchors, R5 flanking corridor, R6 islands, R7 dense line, R8 bored solid, R9 earlier unknown, R10 off-axis islands, R11 streamed loading, R12 added obstacle, R13 removed early blocker. Time R1/R4/R5/R10 distance series 16, 64, 256, 1024, 4096, 16384, 65536, 262144 and 1048576, cap dense solids to 64 m. Include remaining cases in diagnostics. Add fixed distance with varying off-ray residency. Probe ±axes, two and three tied components, edge/face/corner starts, negative mirrors, shallow, steep, seeded random and long precision. Independent ray vs unit-box slab oracle, positive interval, simultaneous boundary crossing, exact cell and relative parameter tolerance 1e−10. Explicitly bound very long native or direct work if needed.
* Mixed loops at 4096 m with 256 resident chunks, one toggle and 1/8/64/512/4096 short, long or alternating rays. Include existing chunk edits and membership change. Separate boundary, stream and batch tests. Estimate overhead divided by per-query saving separately from first measured passing ratio.

## Common observations

Seed 71623. Use [1B shapes](../scripts/Consolidation1B/Spatial.cs) plus singleton, hollow room and door, 64 concentrated, wall and distributed. Per-shape point and region, edits and ownership on representative subsets. Include 1, 16, 256, 4096, 16384, 65536 isolated chunks, avoid larger populations if full sweep suffices. Measure managed live writer and view, reader-only and staging where separable, estimated table capacity and payload, construction traffic, copied records, released history and process peak separately. Repeat preconditioned 0/1/2/4/8 ring at 4096. Retain owners across full collections outside timing only. Compare 947,152 B hypothetical against actual. Include fixed 8192-site A5 c1 and common binary reads.

* Threshold grid 0,1,2,4,8,16,32,64,128,192,252,255,256,257,384,512,1024,2048,3072,3840,4032,4095,4096 and complements. Compare lookup, encoding bytes and change cost around 255/256. Check sequential, shuffled, removal, oscillation and whole replacement. Include diagnostic hysteresis (promote at 256, demote below 224) if crossing cost exceeds 2× adjacent sparse changes. No policy tuning.
* Independent 256-root phase writers, build, acquisition, stage, publish, single complete with reader ring, repeated, cancelled, brick, dispersed in one chunk, one bucket, spread, create/retire, full replacement and hole. Check against dense truth and retained snapshots through repeated changes. Separate one-way promotion and demotion where possible.
* 4³ masks bit x+4y+16z, separate unknown mask. Compare 64 points, classification then fallback, existing copy when supported, direct word rows and sparse recovery including crossing 16 boundary. Match results independently.
* Use existing SandboxSurface logic through isolated benchmark adapter for original and expanded resident terrain, placement, removal, seam, doorway, LOS, nearby discovery. Match face sequences and edits. Include RoomHeat material-mask acquisition algorithm on aligned geometry with point validation. No solver change. Preserve existing tests and independent consumers. Build interactive Godot comparison with presets, mutation, historical comparison, traversal overlays, counters, deterministic replay and matching headless/rendered checks.

## Decision rules and limits

Exact errors invalidate affected rows. Stop affected family, retain failure, correct and repeat within cap. Use unpaced scalar .NET 11 Release, 1B GC and tier settings, three processes per principal timing family, rotate and reverse order, cold case, two warms and ≥10 ms pilot, five ≥15 ms windows. Use median of worker medians, paired changes, same-case duplicate maximum absolute deviation. Require all workers same direction, ≤20% drift, saving >10%, >2× noise and >1 ns primitive or 1 µs complete replay and two clock ticks per batch. Investigate consistent regressions >5% and noise. Comparable only if all three changes within ±10%, duplicate noise ≤5%, stable and matched. Otherwise descriptive. No statistical retries. Require ≥25% live reduction vs A3 in both isolated and sparse cases in both workers. Report Lean, Compact, history and dense regression separately. Withhold general recommendation on unexplained >10% regressions or correctness gaps.

| Category | Ceiling | Proposed use |
|---|---:|---|
| Scalar | 15 | local, threshold and masks |
| Traversal | 9 | distance and mixed |
| Mutation | 6 | edits |
| Memory | 6 | two reversed independent workers |
| Large diagnostics | 4 | structural ray counts and growth |
| Integrated | 6 | terrain and thermal acquisition |
| Diagnostics | 8 | differential and limited historical regression |
| Godot | 4 | headless and rendered |
| Escalation | 4 | reserve only for failed infrastructure |

Count failed experimental launches. Routine builds, existing correctness suite, binary verification and offline regeneration separate. Top-level 4 GiB and 6 min per algorithm process, 6 GiB and 6 min per Godot launch. Poll externally. Stop on unsafe capacity. No extended campaign. Save raw ledgers, commands, revisions, numerical and visual results, 1B-compatible aggregates and local plots against distance and content. Report missing capabilities, admission failures, simplicity, limits, all decision questions and future controls. Stop for review.
