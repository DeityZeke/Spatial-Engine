# Consolidation.1C | Writable adaptive chunks and matched spatial traversal

17 December 2026 · Ready for independent review · [Plan](Consolidation.1C-plan.md) · [Supplement](Consolidation.1C-supplement.md) · [Dashboard](evidence/consolidation.1c/index.html) · [Godot and reproduction guide](../scripts/Consolidation1C/README.md)

**Keep the conventional adaptive writer as an experimental control.** It removes about three quarters of fixed-plane live ownership on isolated data and preserves favorable history costs. It also exposes a costly regional read path. Keep the existing profiles, the fixed-plane implementation and optional acceleration as separate competitors. No replacement or production change is recommended.

[Storage, transitions, publication and masks](Consolidation.1C-Storage.md) · [Matched rays and amortization](Consolidation.1C-Traversal.md) · [Machine baseline](evidence/consolidation.1c/baseline.json) · [Summary](evidence/consolidation.1c/summary.csv) · [Workers](evidence/consolidation.1c/workers.csv) · [Paired differences](evidence/consolidation.1c/pairs.csv) · [Decision screens](evidence/consolidation.1c/screens.csv)

## Decisions by workload

| Need | Evidence-supported choice to preserve | Qualification |
|---|---|---|
| Smallest sparse writable ownership | A1 Lean, 311,592 B at 4,096 sites | Restricted region contract. C1/C2 use 775,184 B with 8³ copy. |
| Checker points and 8³ reads | A3 fixed planes, 15.70 and 43.96 ns | Mutable A4 costs less without publication. A1 leads some clustered point cases. |
| Sparse data with history | C1 or C2, 27,344 B reclaimed for eight readers | A3 still leads single publication cycles. |
| Full with occasional holes | C2 inline hole | Value depends on prevalence and regional demand. |
| Long outside approach | Maintained clipping or native Lean | A3 with externally supplied bounds took 112 ns at 4,096 m. Charge maintenance independently. |
| Long internal gaps | T2 with empty coarse regions | Extra work for short queries, populated summaries or frequent boundary retirement. |
| Material masks | Direct mask and existing copy as controls | Full consumer behavior still requires availability handling. |
| Door and surface work | A3, keep A2 and A0 in competition | Resident medians include unstable comparisons. |
| Expanded discovery | A3 on the published subset | The new per-row classification costs more. |

## Integrated experiments

[Adapter](../scripts/Consolidation1C/Integration.cs) · [Consumer output](evidence/consolidation.1c/timed/integration1.jsonl)

The same [SandboxSurface](../tools/Spatial.Viewer/SandboxSurface.cs) extraction loop compiles against a local observation adapter. Ordinary seed held 41,305 occupied cells, expanded resident seed 227,166 including 4,096 remote sites. Opening and closing six door cells and extracting four keys per state produced identical ordered faces, 1,086 total in every lane. Tests check line of sight and held door state. These loops publish staged edits directly. Historical numerical comparisons with the original SandboxWorld dirty bookkeeping are inappropriate.

| Median µs | Compact | Uniform | A3 | Mutable | C0 | C1 | C2 | T2 | W2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Ordinary door + surfaces | 137.59* | 105.12* | 104.19 | 88.36 | 127.40 | 129.13 | 128.73 | 128.67 | 123.51 |
| Resident door + surfaces | 137.12 | 104.97 | 105.20* | 94.66 | 128.02 | 130.58 | 131.30* | 131.69 | 127.16 |
| Expanded discovery and edits | 237.46 | 226.12* | 193.00 | 147.21 | 315.21 | 328.81 | 328.57 | 327.08 | 295.05 |
| Ordinary 256 material masks | 298.95 | 202.35 | 312.17 | 268.14 | 151.41 | 150.55 | 150.22 | 152.11 | 245.63 |
| Resident 256 material masks | 307.19 | 204.45* | 311.49 | 274.72 | 154.26 | 154.02 | 154.43 | 152.45 | 253.96 |

Asterisks flag instability. C2 vs C0 met the equivalence rule on ordinary door, expanded discovery and both material workloads. C2 vs A3 cost 23.6% more on ordinary door and 62.7% more on discovery. Initial population plus resident mesh took 6.79 ms A3, 6.86 C2 and 14.37 Compact, all unstable. No build winner. Discovery uses a separate expanded seed including the distant island, the existing 24 directional lanes, two disjoint demand windows 448,000 m apart, local, seam and render-seam edits and a short door ray. Directional checks run outside timing. A full window change already forces preparation. This does not test same-window dirty queues or GPU upload.

Material acquisition follows [RoomHeat.MaterialMask](../src/Spatial.Thermal/RoomHeat.cs) on aligned 4³ roots with independent seed membership checking. The adapter classifies then falls back to point reads for mixed support. Fixed planes have only 8³ classification and use 64 reads here. Each workload reconstructs 256 masks, with no thermal solve. C2 saved 49.0% and 49.7% paired vs Compact. The optional direct-mask diagnostic was separate. No production consumer bindings changed.

## Twenty findings for review

1. **Conventional baseline.** C0 is credible at 327 ns per single cycle vs 810 Compact. A3 remains faster at 297 ns. Full-descriptor support alone does little for isolated sites.
2. **Crossover.** Raw tie at 256 exceptions. Last measured live saving at 252. Random sparse arrays already lag dense at two exceptions. There is no single threshold optimizing all objectives.
3. **Polarity.** A single hole saves 536 managed bytes per chunk in the 128-chunk control. A 255-hole array saves no live bytes and searches more slowly. Keep polarity optional.
4. **Recovery.** C1/C2 recover 2,260,928 B at 4,096 isolated sites vs A3 and 3,831,648 B on the remote mix. Both workers pass the 25% gate.
5. **Lean.** The remaining isolated gap is 463,592 B. About 371 kB separates the adaptive writer plus reader from its reader alone.
6. **Compact obligations.** This subset needs 1,085,944 fewer live bytes with C2 than Compact. No defensible minimum cost for Compact's wider features follows from this difference.
7. **Points.** Keep A3 for dense published point demand and Lean for clustered sparse reads. Unpublished mutable access establishes a different floor.
8. **Regions.** A3 leads the matched checker classification. Uniform full and Compact clustered classifications outperform C2. No ranking for unmatched query contracts.
9. **Mutation.** A3 leads the single and spread examples. C0 is competitive on local batches. Lean built the 256-site published owner fastest by observed median.
10. **History.** C1/C2 reclaimed least at eight held observations in this sweep. Releasing history did not remove the new current arrays.
11. **Clipping.** Supplying the same tight interval removed 93.37% paired from A3's fresh approach. It accounts for the reversal against Compact.
12. **Internal gaps.** All tested native and direct paths still grew with distance. T2 visited 65 chunks and 1,025 summary cells instead of 65,537 chunk probes at the longest anchored gap.
13. **Maintenance.** T2 adds little live memory for the aligned sweep. Removal can trigger global bound repair. Coarse occupancy determines whether traversal repays it.
14. **Ratios.** No T2 crossover through 4,096 rays with adjacent distractors. With remote distractors the first screened wins vs T0 were one long ray per local edit and eight per edge edit. Short-only failed both.
15. **Bulk masks.** Worth a bounded consumer test. C2 checker saved 88.5% paired vs points. Compare existing enumeration and uniform classification before expanding the API.
16. **Integration.** The material advantage survived. The same writer lost ground on meshing and discovery. Do not extrapolate a point benchmark.
17. **Hierarchy.** No explicit tree was required for this finite subset. General mixed-depth inheritance, arbitrary adaptive evidence and nearest traversal remain outside it. Direct storage with a secondary index is viable without proving those features unnecessary.
18. **Arithmetic.** Signed shifts, local indices, row masks and derived endpoints suffice for these cells. Empty defaults and inline exceptions remove allocations. A full octant word may avoid repeated row searches.
19. **What to borrow.** Preserve publication isolation, cheap defaults, compact singleton evidence and optional query-specific indexes. Keep native block-friendly masks and account for staging and unknown support from the start.
20. **Smallest proposed next step.** Compare only C2's regional read loop with an octant-packed or exception-range reader under identical ownership. Repeat checker, concentrated, dispersed, full and door/discovery measurements. Reject changed availability, old-reader answers, membership or a gain erased by conversion and mutation. No follow-on work started.

## Complexity and boundaries

The [writer and reader](../scripts/Consolidation1C/Chunks.cs) and [traversal](../scripts/Consolidation1C/Travel.cs) occupy 374 physical lines together. They rely on existing lattice types, hashing, validated ray intervals and regular DDA. A3 already provides simple fixed planes. C adds full and inline states, sparse dispatch, polarity, conversion policy, independent gaps and optional index lifetime. Mutation uses one scratch path, and indexed membership changes also maintain bounds and summary counts. Private internal tables are trusted within the experiment. No public adapter or independent concurrent writer API was introduced. Counting fewer source lines would miss these obligations.

Promising small controls include one 8³ mask pass before 64 row searches, full/empty metadata before decode, compact pending storage after bulk builds, a local bounded array against hashing, and a Lean-style packed key comparison on sparse islands. Test each in isolation against negative seams, unknown evidence, edits and held observations. Try A3-style grouping on Compact only if the reader and proof contract stays intact. Explicit range failures and checked coordinates remain mandatory. The experiment covers the signed lattice within declared aligned envelopes, not arbitrary out-of-domain point reads or all historical permutations.

## Provenance and verification

* Accepted 1B at clean `c5de52e374df141dc7468e8b265ef7d0dd70357c`. Plan 01f6be2. Principal timings, structure and primary memory used `6ac541e369606608f0755b8f872f6da03da2f191`. Visual run 9f2b916. Additional memory 1d78786. Supplement c5e115e, measured `ece192feb78a5829c06bc854aa9f28c183db2f2c`. Core implementation identical throughout. Evidence 9fd538e.
* [Host](evidence/consolidation.1c/timed/machine.json) Ryzen 7 7800X3D, Windows 10 Pro 19045, SDK 11.0.101 and runtime 11.0.1, 10 MHz clock, Release scalar, concurrent workstation GC, tiering and PGO off. Three isolated processes per timing family, rotated order and reversed windows. The 1B clock loop records first case invocation, pilot and five steady windows. First use may follow validation. Capture overhead, reset CPU, timer resolution and one-machine variability limit interpretation. No tick target or latency guarantees.
* 1,875 groups, 5,625 worker medians and 97 unstable groups. Use the [decision screens](evidence/consolidation.1c/screens.csv) for absolute floors and same-path duplicates. Stable means no >20% window drift or failed process count. Require consistent direction, >10% and twice maximum duplicate variation, plus two timer ticks per batch and 1 ns per primitive or 1 µs per replay. A repeatable >5% regression above noise deserves review. Equivalence requires all three within ±10% with ≤5% duplicate variation. Unsupported, unstable or uncontrolled minima remain descriptive.
* [Verification](evidence/consolidation.1c/verify/) passed solution and separate Fire Release builds, optimized Viewer Debug, 176/176 groups and 11 independent trials including two internal probes. Expected CS0122 confirms private visibility. [6C](evidence/consolidation.1c/history/controls.json) reproduced all 38 control payloads excluding host telemetry. [Differential checks](evidence/consolidation.1c/preflight2/checks1.jsonl) exercised 12 policy/mode combinations, 9,600 randomized rays with previous observations, signed edits and thresholds. [Godot](evidence/consolidation.1c/visual/) produced nine captures and byte-identical headless/rendered state JSON. Replay state agreement does not establish pixel identity or interactive frame performance.
* 36 charged launches, 34 passed. Scalar 9/15, long traversal 9/9, mutation 3/6, memory 4/6, large diagnostics 1/4, consumers 3/6, diagnostics including historical 5/8, Godot 2/4 and escalation 0/4. Routine builds and binary verification are separate. No cap exceeded. An early build failed on imports. The [first differential attempt](evidence/consolidation.1c/checkB/checks1.err) assumed clipping to the first unknown cell instead of its chunk. The [registration attempt](evidence/consolidation.1c/preflight/checks1.err) hit conflicting JSON names. Corrected the test allowance and telemetry field, preserved failures and excluded both. No timing retries. Build and verification text normalized to UTF-8. All six generated outputs reproduced byte for byte.
* C3 deferred on the registered ownership condition. Bounded limits include no forest application, full precision sweep, general mixed-depth parity, long retention churn across changing summaries or environmental solver timings. Keep [1B](Consolidation.1B.md) frozen. No change to production defaults, field laws, historical evidence or the subsequent checkpoint.
