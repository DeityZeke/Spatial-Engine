# Architecture Review.1D.3B.4A · The cost of a local publication

**Keep Next unchanged. Carry S64 forward for combined testing, with S256 as a large-population comparison.** At 65,536 roots S64 reduced a local edit through its first read from 735 to 253 ns. Retaining 32 earlier versions of that hotspot required 57,088 additional array bytes versus 434,688. S256 bought faster large random lookups, but at 4,096 roots it took four times the resident array space of Next. Small-world trade-offs, initialization, timing drift and shallow terrain prevent a general selection.

[Interactive inspector](evidence/architecture.1d.3b.4a/index.html) · [Frozen model and selection](Architecture-Review.1D.3B.4A-plan.md) · [All 93 comparisons](evidence/architecture.1d.3b.4a/summary.csv) · [Raw runs, graphs and logs](evidence/architecture.1d.3b.4a/raw.zip) · [Reproduce](../scripts/Architecture1D3B4A/README.md)

## Evidence and confidence

Primary checkout clean at fb6f075, 3B.3 accepted. No concurrent source changes observed. A Godot editor remained open. Its CPU counter moved 0.016 s across worker starts. No known overlapping build or Windward campaign. One [Windows host](evidence/architecture.1d.3b.4a/host.txt), Ryzen 7 7800X3D, .NET 11.0.1 workstation GC, three independent default workers and one tiering and PGO disabled worker. Each case used three rotations and their reversals within each process. All 1,116 warmups ≥30 ms and 6,696 measured windows ≥20 ms passed order, operation and checksum checks. Total worker sequence 192.88 seconds. No timing rerun.

Below, times are medians across ordinary worker medians per operation. Percentage gates use within-round paired differences, so percentages can differ from ratios of displayed medians. The [plan](Architecture-Review.1D.3B.4A-plan.md) requires both absolute and relative thresholds in all ordinary workers and the pinned worker. Publication targets require 20% and 200 ns. The guard for ordinary complete operations is 5% and 50 ns. A per-worker median across three implementation endpoint changes greater than 15% in magnitude flags drift. Individual shifts can be worse. See workers.csv in the ZIP. S64 had 30 gains, zero confirmed losses, 44 open comparisons and 19 drift flags. S256 had 36 gains, 21 losses, 17 open and 19 drift flags. These counts include diagnostic workloads. They are not votes for a winner.

| Direct operation | Next | S64 | S256 | Interpretation |
|---|---:|---:|---:|---|
| 4,096 sheet local edit | 250 ns | 211 ns | 320 ns | S64 open, S256 loss |
| 65,536 sheet local edit | 735 ns | 253 ns | 332 ns | −65.7% / −55.4% paired, −59.3% / −49.5% pinned |
| 262,144 with fixed local content | 2,217 ns | 354 ns | 361 ns | Both gains |
| 4,096 concentrated | 21.55 µs | 0.80 µs | 0.39 µs | Both flagged for drift despite large pinned reductions |
| 65,536 shuffled hit | 47 ns | 36 ns | 28 ns | Both gains |
| 65,536 shuffled point | 48.6 ns | 38.4 ns | 30.8 ns | S64 +9.3% pinned, S256 confirmed gain |
| 65,536 shuffled aligned mask | 58.4 ns | 44.7 ns | 34.4 ns | S64 open, S256 gain |
| 65,536 shuffled offset mask | 733 ns | 466 ns | 349 ns | Both gains |
| 65,536 directory enumeration | 534 µs | 576 µs | 807 µs | Drift. Empty slots and indirection cost work |
| 65,536 late hit | 1,349 ns | 990 ns | 496 ns | S64 open, S256 gain |
| 65,536 empty ray | 9.34 µs | 8.69 µs | 7.64 µs | Both open |
| 65,536 build | 22.93 ms | 26.70 ms | 27.45 ms | Drift. Pinned −5.1% / −0.2% |
| Existing voxel tunnel including oracle | 163 µs | 193 µs | 235 µs | Drift over 74% in ordinary workers, pinned +13.3% / +13.7% |

The prefilled sheet uses one occupied cell per root. Local cycles add then clear a second cell at the origin root. Each operation stages, publishes, acquires and reads. Randomized access in timed work is a deterministic odd-stride permutation, with a 4,096-request block. Directory hits, missing entries, masks, local readers, classification, count, copy and rays include common consumer dispatch and checksum costs. The tunnel is the existing example with its dictionary and validation. It does not isolate the engine. Full-volume initial builds include edit creation and freezing. No timing inference for an entire game.

### Mixed application workloads

| 65,536 roots | Next µs | S64 µs | S256 µs |
|---|---:|---:|---:|
| Moving resident strip endpoint | 3.78 | 0.98 | 0.96 |
| Excavate / refill a 4³ patch | 1.62 | 0.79 | 0.81 |
| Repeated opening | 1.43 | 0.72 | 0.73 |
| Adjacent terrain edits | 1.57 | 0.70 | 0.73 |
| Alternating distant sites | 2.15 | 0.76 | 0.69 |
| 32 retained reader slots | 1.45 | 0.69 | 0.71 |
| Geometry acquisition via 64 masks | 5.57 | 3.31 | 2.62 |
| 256 scattered changes in one publication | 321 | 82 | 79 |
| 1,024 scattered changes in one publication | 1,070 | 388 | 316 |

Both gained except the mask consumer, which showed drift. The streaming surrogate alternates one removal and a distant arrival with the inverse. The terrain and excavation gestures visit successive sites within 128-operation blocks. The held-slot timing uses one thread. Separate concurrent readers verify safety. These are bounded surrogates. At 4K S256 lost on terrain, door and 2, 8, 32 and 256 changes. S64's 4K batch of 1,024 was open. Batching amortizes the view and reference paths, with sorting, writer growth and more touched leaves. For example, 65K Next took 1.25 µs per changed root for the 256 batch versus 2.34 µs for the scattered single sequence with ten extra reads. Different observation demand prevents treating that difference as pure batching savings.

**Crossover.** For two implementations divide added publication time by per-read savings when the signs oppose. At 65K the S256 premium over S64 is 79 ns with 7.6 ns less per shuffled point, predicting about ten extra reads. Actual mixed S64/S256 was 660/677 ns at ten, 4,691/3,535 ns at 100. The observed order changed between ten and 100, with drift at ten. Both beat Next even at 4,096 added reads (185/123 versus 264 µs). At 4K, S256's 70 ns premium over Next and 2.9 ns apparent read saving suggest about 24. Ordinary order reversed between ten and 100, but point and 100-read measurements drifted. Pinned S256 lost to Next throughout that smaller sweep. Pinned S64 crossed from winning to losing between one and ten there. At 65K a pinned point-only prediction would have S64 lose after roughly 82 reads. It still led Next at 4,096 in the integrated pinned test. Cache state, access sequence, inlining and loop work differ. No portable cutoff follows.

## Storage mechanism and scaling

The original [writer](../src/Spatial.Core.Next/OccupancyWorld.cs) and [view](../src/Spatial.Core.Next/OccupancyView.cs) match the frozen model. S64 and S256 use the same input mix with 12 and 16 low bits, respectively. High selected bits index the segment, low bits the leaf inside it. Clone the outer references once, each touched segment at most once, then merge signed keys as before. Empty segments are released on the last bucket of the segment. Untouched segments, leaves and block arrays remain shareable. No virtual directory abstraction. [Generator and hashes](../scripts/Architecture1D3B4A/Generate.ps1) · [Inputs](evidence/architecture.1d.3b.4a/input.txt). Only directory storage, routing, enumeration, census and merge access change. Standalone Next library builds were 44,032 / 45,056 / 45,056 B. The timed executables compile those kernel sources alongside identical consumers to permit internal probes. They do not benchmark passing through a public DLL boundary.

**Copied means destination row count.** It includes inserts and replacements, excludes removals, and omits outer and segment clones. Independent array identity, surviving rows, changed rows and old/new cardinalities agreed for every recorded step. At 4K on Next the nested 1,024 change request after the 256 request changed 768 roots. It rewrote 3,160 unchanged and 768 replacement rows, sharing 168 untouched rows. Census counts reference capacity and 48 B rows separately from logical payloads and coverage. It omits object headers and alignment. The ledger adds those and deduplicates arrays by identity. It excludes world and view objects, pending, summary dictionaries and diagnostic collections.

On this runtime a row holds a 24 B signed key and 24 B block. Array allocation was 24 + 48n B. New rows first appeared in Gen2 at 1,771 (85,032 B). A 16,384-reference flat outer array also exceeds that boundary. A 256-way clone costs 2,072 B including header. The separate instrumented Next build recorded 576 B staging a warm one-root edit, 80 B Change scratch, 104 B for the view and 16 B average freeze traffic alternating one and two occupied cells. In the 1,024-root trace scratch rose to 57,368 B with 253 merged partitions and about 3.11 MB of leaf allocations per publication. phases.csv separates lookup, selection, freeze, comparison, view creation, sorting, sizing, merge, bulk copying, cleanup and release. The interval labels include nearby loop bookkeeping. Empty stopwatch marks measured 143 ns in their own calibration. Tiering and interception strongly perturb these samples. Do not sum them with end-to-end timing or interpret a single marked interval as intrinsic volatile-store cost.

| Resident roots, fixed local site | Next weighted / actual | S64 weighted / actual | S256 weighted / actual |
|---|---:|---:|---:|
| 4,096 | 16.92 / 25 | 2.02 / 3 | 1.05 / 1 |
| 65,536 | 257.07 / 279 | 17.03 / 21 | 2.01 / 3 |
| 1,048,576 | 4,097.04 / 4,209 | 257.02 / 230 | 17.01 / 16 |
| 2,097,152 | 8,192.98 / 8,367 | 513 / 484 | 33.01 / 30 |

The independent histogram and traversal through every resident key agreed exactly on Σnᵢ²/N. Uniform prediction at 2²¹ is about 8,193, 513 and 33 rows. Allocation for that single publication excluding staging was 403,928 / 24,544 / 5,824 B. Initial build traffic was about 1.67 GB for each. Resident directory backing was 100.67 / 100.80 / 102.77 MB. These are structural captures. Repeated comparative timings stop at 262,144. All three schemes retain linear expected leaf growth at fixed fanout. Correction to the plan's illustrative units at 2²² roots, 786,480 bytes is approximately 768 KiB.

Moving remote sites from +4,096 to +2³⁸ roots with local content fixed produced 274 → 265 ns Next, 221 → 220 ns S64 and 331 → 322 ns S256. Different hashes change actual bin loads. Widening only the declared ray domain left the short probe around 72–73 ns on Next. Translations ±2⁴² cells, signed edge keys, mixed signs, clusters, line, column and one- and two-root sheets are covered. No dense world volumes were allocated. On the original 4K low-byte concentration fixture, the origin leaf shrank from 4,096 to 222 and 16 rows. A separate low-16-bit adversary kept all 128 keys together on every implementation. Wider addressing alone cannot guarantee a bound.

### History and outliers

| Array ledger | Next B | S64 B | S256 B |
|---|---:|---:|---:|
| 4K sheet | 204,824 | 294,376 | 824,800 |
| 65K sheet | 3,153,944 | 3,278,872 | 4,669,456 |
| Extra 32 old views, one repeatedly replaced root | 434,688 | 57,088 | 135,424 |
| Extra 32 old views, scattered edits with gaps | 463,552 | 61,952 | 136,400 |
| 65K local cycle allocation | 14,344 | 2,544 | 4,992 |

The 32-view hotspot totals were 3.59 / 3.34 / 4.80 MB. At roughly eleven past hotspot versions S64's incremental savings repay its higher base footprint, assuming similar paths. The captures bracket the crossover at eight and 32. S256 still costs more in total at 32. With all 64 growth and shrink generations pinned, managed heap samples reached 101.37 / 46.38 / 42.08 MB. After clearing history all three returned within 3 KB of their respective initial samples. Writer capacity was three. These separate forced-collection diagnostic samples are process observations, not exact peaks or reclamation deadlines.

[Observed tails](evidence/architecture.1d.3b.4a/tails.csv) use 4,096 publications per layout outside canonical timing. On the sheet, publish-only p50/p95/p99/worst in µs were 3.8/9.1/10.9/8,804 Next, 0.6/2.9/4.9/8.6 S64 and 0.5/0.8/1.0/6,590 S256. On concentration the corresponding values were 69.2/83.2/93.3/17,604, 2.9/6.6/10.1/3,049 and 0.6/0.9/1.0/2.0. The concentrated Next run saw 59 Gen2 collections, segmented runs zero. These short, separately instrumented distributions include runtime and scheduling effects. They cannot establish rare-event safety. Clock quantization can yield zeros on acquisition.

Shallow boundary removal still rescanned 65,535 entries. The alternating removal/reinsert consumer cost 0.736 / 0.243 / 0.317 µs in Direct, 327 / 328 / 459 µs with Clip and 331 / 327 / 460 µs with Coarse. Clip drifted. S256's Coarse loss was confirmed. The summary still copies on presence changes. This is the clearest reason to keep envelope and summary work separate.

## Dispositions and historical comparison

* **Permanent controls** · unmodified Next, [3B.1](Architecture-Review.1D.3B.1-performance.md) structural fixtures, independent map and signed proof suites. Replaying the original ten layouts matched both layouts.csv and work.csv line for line, including 16 versus 4,096 line and collision writes. 3A and [Consolidation](Consolidation.1F-Decision.md) remain useful references. Their point and publication numbers use different consumers, residency and execution schedules.
* **Screening controls** · [336 slots](evidence/architecture.1d.3b.4a/screen.csv) in 84 AB/BA groups. F1 and the published dictionary copy whole containers. Mutable lacks historical reads. At 65K hit means were roughly 26 ns mutable, 63 ns F256 and 165 ns ordered. F64 wrote about 50 KB per update, F1024 about 11 KB, F4096 about 34 KB, F16384 about 131 KB. Timing outliers preclude fine ranking. The screening map uses an array splice, a common dispatcher and a validating read. It does not time Next publication.
* **Continuing research** · S64 is the best balanced follow-up. Preserve S256 for large read demand and as a memory and enumeration stress case. S128 remains a recoverable intermediate screen. Adaptive 32-way bitmap pages deserve bounded batch investigation only if necessary. Hysteresis splits at 33 and collapses at 12. Reorganization round two on concentrated keys recorded 42,512 B for the split, 210,504 B under forced identical routing and 15,568 B for forced collapse. The seven-level sparse trie retained 133 nodes at 33 concentrated keys. Both rebuild paths per key and lack batch coalescing. The signed lexicographic immutable sorted tree preserves range and order but lacks demonstrated end-to-end traversal savings. These prototypes remain reproducible research controls. Generated projects and binaries are disposable.
* **Earlier mechanisms** · [R1.7B2](R1.7B2.md) and [H4](R1.7H4.md) motivated local sharing and the flat/64/256 controls. H4's 65K eight-view cycle was 6.59 µs Hash256 versus 7.06 ms flat. Its grouped native authority, reduction, payload and history differ. [Compressed paths](R1.7C.md) localize branch ownership, while [Sandbox.1B-M](Sandbox.1B-M.md) demonstrates partition sensitivity. These are stored comparisons. No old host was imported into Next. A current row splice isolates the mechanism without recreating old delivery semantics.

## Correctness and review boundary

Each finalist and baseline passed 2,847 aligned groups, 3,000 independent rays, 9,216 offset masks, cancellation, coverage, signed seam and transition tests. Four concurrent readers observed 6,000 serialized revisions with held local readers. Additional dictionary histories cover mixed and unavailable cells, no-op identity, invalid-batch rejection, extreme keys and complete shrinkage. The voxel sample reproduced checksum 22,165 at zero and ±2⁴². Full routing collisions use an injected hash in the prototypes. Integrated tests keep the real mixer and force identical selected bits. No reproducible correctness failure was found.

The pinned clean repository gates passed supported and compatibility checks (190/190), strict PrivateMath, full verification, Research, independent source and binary clients, rollback and missing/corrupted archive rejection. Windward built and passed isolated headless replay. No gameplay verification or unrelated historical atmospheric campaign was needed. The production source, clients, solutions and game are unchanged.

**Review boundary.** Hash segmentation provides no spatial ordering for skipping empty space. Ordered keys could support future range preparation but would still need measured spatial summaries. Consider separable per-axis counts, touched-segment parallel preparation, selective summaries, streaming and held observations in the [next research sequence](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence). Keep large uniform and inherited regions, sparse exceptions, different application scales and independent environmental consumers explicit. Preserve starting coarse and refining where required. ESC baselines precede relevant CDST claims. Stop before 3B.4B.
