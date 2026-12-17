# Consolidation.1B | Spatial operations and consumers

[Report](Consolidation.1B.md) · [Dashboard](evidence/consolidation.1b/index.html) · [Paired screens](evidence/consolidation.1b/pairs.csv) · [Worker medians](evidence/consolidation.1b/workers.csv)

Costs below are observed medians of process medians. Paired percentages use the median of three within-process changes. Only explicit screened statements claim separation. A low descriptive number without a matching noise control is a candidate for a repeat. Units include the harness loop and result use. Clock and compiler effects matter at these scales.

## Arithmetic and storage

[Spatial cases](../scripts/Consolidation1B/Spatial.cs) generated 1,024 requests per batch. Domain exponents 4/3/5 at maximum depth four exercise unequal axes. Random spans signed X from −65,536 to 65,535. Far alternates around ±2⁴². The suite also covers rejected boundaries, odd levels and maximum depth. These operations need no backing store. The neighbor case resolves the next X cell from the exclusive upper face. Overlap uses integer bounds with a neighbor's parent.

| ns per request | Random depth 3 | Sequential depth 4 | Far depth 4 |
|---|---:|---:|---:|
| Resolve | 15.24 | 15.20 | 15.37 |
| Bounds | 30.99 | 31.88 | 31.79 |
| Resolve then center | 27.15 | 27.17 | 27.16 |
| Direct quantization | 18.82 | 18.86 | 19.00 |
| Prepared | 12.63 | 12.61 | 12.64 |
| Parent then child | 26.42 | 26.60 | 26.86 |
| Neighbor | 14.30 | 14.35 | 14.31 |
| Mixed overlap | 38.13 | 38.30 | 37.98 |

No measured reason here to narrow the general signed representation. Prepared reuse remains credible. The coherent depth-three quantization lanes and random depth-four resolve and neighbor were unstable. These samples do not isolate value-copy cost or a complete neighborhood enumeration.

## Fixed information sweep

One 16³ root, known empty background unless deliberately unavailable, 4³ brick operations and aligned 8³ regional queries. [Raw core](evidence/consolidation.1b/coreAccepted/) checks all 4,096 points per case against independent arrays, region classifications and supported counts. Positive enumeration checks total written, with detailed ordering and incomplete proof covered by [existing regressions](evidence/consolidation.1b/verify/tests.log). “published” means corrected fixed-plane chunks. Binary is the incremental flat-directory octree. W1 and W2 are contiguous and paged WSVT with summaries. Lean uses the conventional sparse brick path. These do not have identical complete contracts.

| Checker ns | Compact | Lean | Uniform | Published | Binary | W1 | W2 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Random point | 37.56 | 23.40 | 23.13 | 15.94 | 29.24 | 30.94 | 31.51 |
| Sequential point including position generation | 36.33 | 23.49 | 23.70 | 23.06 | 28.06 | 31.19 | 31.95 |
| Mixed classification | 468 | 548 | 238 | 59 | 227 | 145 | 147 |
| Presence | 111 | — | 109 | — | 106 | 84 | 85 |
| Exact count | 211 | — | 196 | — | 162 | 144 | 146 |
| Copy into 32 slots | 180 | — | 175 | — | 169 | 132 | 132 |
| Short axis closest | 222 | 98 | 371 | 124 | 262 | 195 | 195 |
| Short any | 225 | 96 | 369 | — | 260 | 194 | 189 |
| Diagonal closest | 234 | 106 | 377 | 141 | 280 | 219 | 218 |
| Long approach | 222 | 97 | 372 | 1,634 | 260 | 201 | 197 |

A dash means no equivalent timed operation in the adapter. The 32-slot copy is deliberately capacity limited. The single Uniform nearest query took 777 ns on checker. Exact ordered k for moving items is separate. The closest controls verify candidate coordinates including the diagonal and face boundary. Earlier gaps, exhausted budgets and unavailable proofs are tested in the suite. The timed any-hit case consumes proof and the closest case consumes candidate X.

**The published point control separated from Compact** by 21.62 ns on checker, 58.0% paired with maximum duplicate difference 3.85%. This resolves the preregistered escalation question. Same lookup on empty content cost 5.36 vs 12.50 ns. Full cost 14.67 vs 36.35, unknown 14.98 vs 35.15. Uniform full 13.82, inherited full 13.88, one hole 16.80 and checker 23.13 illustrate how meaningful detail can change the work at fixed volume. The [summary](evidence/consolidation.1b/summary.csv) also covers isolated and clustered exceptions, single and distributed detail, horizontal bands, columns, a plane and random densities. These are discrete examples, not an entropy law.

**The long-ray reversal depends on bounds.** The same −4,096 approach crossed explicit empty dictionary space in a fixed ±8,192 box. Other readers could clip to resident bounds. Even a completely empty dictionary took 1,592 ns against 39 ns for Compact. This measures available clipping plus traversal. It does not isolate traversal on equal resident envelopes or show what a conventional directory with summaries would cost. Preserve that competitor for later work.

## Edits and retained readers

[Ownership adapters](../scripts/Consolidation1B/Ownership.cs) start with one cell in each of 256 roots, with separate writers for complete cycle lanes. The single toggle includes staging, publication and revision use. With a retained ring it also acquires an old observation. Zero extra readers still publishes. Current-only mutable chunks cannot stand in for that contract.

| Median | Compact | Lean | Uniform | Published |
|---|---:|---:|---:|---:|
| Construct 256 roots µs | 90.04 | 15.48 | 215.41* | 21.37* |
| Acquire through adapter ns | 30.4 | 31.2 | 30.8 | 18.4 |
| Single cycle ns | 779 | 970 | 981 | 267 |
| Single with eight readers ns | 781 | 974 | 1,036 | 283* |
| 64 writes to one 4³ brick µs | 4.54 | 3.15 | 4.90 | 1.96 |
| Repeated same position µs | 3.66 | 3.26 | 4.22 | 1.96 |
| Cancelled batch µs | 3.13 | 3.24 | 3.64 | 1.95 |
| Within one root µs | 8.77 | 7.69 | 8.79 | 1.93 |
| One per 64 roots µs | 28.35 | 8.26 | 45.25 | 7.94* |
| Random distributed µs | 29.29 | 7.25 | 43.06* | 7.72 |
| Alternating 1,024-root creation/destruction µs | 329 | 57 | 1,081* | 111 |

Asterisks flag drift or duplicate instability. At zero additional readers the published control was 512 ns cheaper than Compact, 65.85% paired, 2.89% maximum duplicate difference. Mutable chunks took 47 ns without retained semantics. The incremental flat octree took 4.40 µs. See [history](Consolidation.1B-Memory.md) for the associated costs.

Stage-only Compact cost 100 ns and allocated 288 B. Uniform stage-only cost 129 ns and allocated zero. Publication-only Compact drifted 126%. Full root Uniform replacement drifted over 2,000%. The isolated phase lanes share a writer across phases, including region replacements. Previous operations, pending edits and resulting no-ops can affect them. Never reconstruct a cycle by adding these medians. Aligned 4³ replacement was 1.41/1.03/1.25 µs Compact/Lean/Uniform. Retain the supported root contract, withhold a whole-root timing claim and use independent owners per isolated phase next time.

## Object membership and discovery

1,024 overlapping IDs of half extents 1–6. Exact narrow phase follows a conservatively expanded query. Checks compare the returned sets and nearest order to exhaustive candidates. Movement includes the return trip and two finishes. Hash and associations can move directly. Loose ownership requires remove and add. The single query location and bounded random distribution limit generalization.

| µs | Hash | Coordinates | Terminals | Loose |
|---|---:|---:|---:|---:|
| Build all | 43.10 | 136.54 | 111.79 | 185.24 |
| One remove and reinsert | .050 | .052 | .098 | .194 |
| Same bin | .028 | .031 | .031 | .354 |
| Across bin | .084 | 1.93 | 2.26 | .356 |
| Group of 32 | 2.06 | 26.46 | 30.60 | 11.32 |
| Teleport | .083 | 1.76 | 1.98 | .305 |
| AABB | 2.84 | 2.02 | 2.34 | 4.73* |
| Radius | 2.86 | 2.03 | 2.34 | 4.82 |
| Frustum | 6.26 | 3.68 | 4.57 | 4.94 |
| Nearest eight | 9.13 | 5.83 | 6.19 | 5.04 |

Coordinate association reduced AABB time by .82 µs relative to hash, 28.9% paired. Its cross-bin round trip cost roughly 1.84 µs more. Three such AABB calls would offset that difference by simple arithmetic on medians. This is an estimate requiring a real combined trace. Keep moving domains and a dynamic bounding-box tree as future independent controls.

## Integrated terrain

The original 64 × 32 × 64 seed had 41,305 occupied cells. Expanded near and far seeds had 90,974 each. Each replay opens and closes the workshop and extracts four fixed mesh regions at both positions, checking 1,086 total faces. It does not walk the original camera tape or price GPU upload. The terrain direct WSVT selection affects ray casting, absent from this mesh replay.

| Door and mesh pair µs | Ordinary | Near | Far | Far plus 4,096 remote sites |
|---|---:|---:|---:|---:|
| Compact | 136.97 | 137.08* | 137.93 | 137.78 |
| Published | — | 107.04 | 107.29* | 106.49 |
| Mutable | — | 95.39 | 95.39 | 96.21 |

Changing the logical extent by 1,000 per axis with fixed content had small central shifts. Unstable lanes prevent a blanket equivalence claim. Remote residency increased Compact build plus replay from 5.35 to 13.62 ms. Published chunks reduced resident door and mesh time by 31.30 µs vs Compact, 22.26% paired. W1 direct, W2 direct and W2 summary configurations measured 126.16, 129.76 and 129.16 µs there. The near and far results support separating local output work from initial residency. Edits still copy more directory entries as resident content grows.
