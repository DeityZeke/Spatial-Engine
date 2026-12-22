# Performance evidence and limits · 1D.3A

[Assessment](Architecture-Review.1D.3A.md) · [Plan](Architecture-Review.1D.3A-plan.md) · [Precision](Architecture-Review.1D.3A-environmental.md) · [Method](../SpatialLab-Experiment-Method.md)

## New evidence is structural

Two characterizations plus the requested precision case. [Source](../scripts/Architecture1D3A/Directory.cs) and [72 rows](evidence/architecture.1d.3a/Directory.csv) cover four populations × three layouts × three modes × edit/removal. Same demand at root zero, one occupied cell per resident root before edit. Keep prior and edited views alive. Add one adjacent cell, then empty the origin root. Translation moves only unrelated keys by 2⁴⁴ root units. Concentration deliberately chooses the same partition, verified by census.

| Roots | Consecutive copied on edit | Concentrated copied | Direct rescan on removal | Clip or Coarse rescan on removal | Initial directory B |
|---:|---:|---:|---:|---:|---:|
| 1 | 1 | 1 | 0 | 0 | 2,096 |
| 64 | 2 | 64 | 0 | 63 | 5,120 |
| 1,024 | 7 | 1,024 | 0 | 1,023 | 51,200 |
| 4,096 | 16 | 4,096 | 0 | 4,095 | 198,656 |

At 4,096 distant roots the translated edit copied 18 rows. One dirty root and one dirty partition in every row. Removing the exterior root copied one fewer entry than editing. The direct mode avoided rescanning, even for concentrated keys. Coarse also maintains a summary dictionary on presence changes. Census capacity 89 versus 4,049 slots for line versus concentrated at 4,096 is neither live entries nor copied rows. Directory B excludes historical and working memory. The census fits 2,048 + 48 per resident on this build. A held view retains the replaced bucket as well as its old payload. Releasing history and GC are separate costs.

Reject fixed local publication work. This is a feasible bad distribution, no estimate of its frequency. Translating keys affects hash placement, while adding empty coordinate distance requires no dense allocation. A directory redesign needs real concentrated edit demand, time and retained-byte evidence. [Source isolation](evidence/architecture.1d.3a/isolation.txt) and [precision](evidence/architecture.1d.3a/precision.txt) answer packaging and validity questions. No timing campaign, [bounded run log](evidence/architecture.1d.3a/probes.txt), 2 GiB managed limit, far below 1,800 worker seconds. An initial probe launch used the wrong Git working directory and was corrected before valid collection.

## Stored matched evidence

All timings below are historical host observations, including comparisons rebuilt by those studies. No new before/after executable exists at 1D.3A. Compare within rows using original controls. Revisit changed ray semantics before using old numbers as a regression baseline.

| Operation, ns | Compact | Next | Conventional fixed |
|---|---:|---:|---:|
| Random native point at 4,096 sites | 57.6 | 19.3 | 39.7 unstable |
| Checker classification | 488.2 | 40.8 | 71.7 |
| Aligned word including extraction | 2,391 | 35.2 | 58.1 |
| Negative seam word | 1,835 | 228 | 912 |
| Exact count | 221 | 54.0 | 49.7 |
| Copy 256 | 654 | 515 | 301 |
| One edit and publish | 1,319 | 417 | 757 |
| 256 scattered and publish | 130,057 | 57,641 | 44,298 |
| No change | 41.3 | 40.9 | 45.4 |

[2E](Consolidation.2E-Core.md) also reports a converted Next point at 25.3 ns and copy at 920. [Live storage](Consolidation.2E-Memory.md) for 65,536 isolated sites was 26,597,416 / 3,154,448 / 45,958,640 B respectively, with Next reader 3,154,048 B. These figures overlap. Lean points at 29.1 ns coexist with 19.2 µs checker classification. For a 4,096 m approach Compact took 217 ns, Next Direct/Clip/Coarse 2,692/142/173. Through an internal gap Next took 2,877/2,885/1,068. Exterior removal at 4,096 roots cost 351/21,020/21,126 ns. Calculated break-even around nine long approaches or twelve internal gap rays per such edit excludes setup. No general acceleration mandate. [Corrected ray timings](Architecture-Review.1D.2A-performance.md) remain largely inconclusive.

| Evidence | Observed cost and decision |
|---|---|
| [Assembly and access](Architecture-Review.1B-performance.md) | Aligned Next 17.37 versus 17.35 ns stock/combined. Scan 2.03 ns after 3,512 ns preparation, calculated `229 reuses excluding invalidation. Assembly merger buys little here. |
| [RoomHeat](Architecture-Review.1D.1.md) | Complete editable workshop 1,916.38 → 1,609.67 µs using supported mixed enumeration. Further private-word saving 2.39% below incremental gate. Recover acquisition pattern before exposing storage. |
| [Objects](Consolidation.2E-Core.md) and [volumes](EF.4B-performance.md) | Sparse 2,048 objects 2,578 ns scan vs 588 lookup, packed 3,147 vs 12,049. At 10,000 boxes volume scan 16,250 ns. In a 16,384-node chain two IDs cost 21 ns, door plus publish 403 µs and 1.97 MB. Prefer batching, then split high-churn data if repeated. |
| [Observation](EF.4C-performance.md) | Native/public/discover/ready page 14.32/14.31/48.50/4.49 ns per point. 64 linear tiles 41.11 ns, exact page 14.71 µs and 16,504 B. 1,024 reads 13.21 µs direct vs 19.38 including preparation. |
| [Wind](Consolidation.2E-Environment.md), [AHFF](AHFF.3A-E.md) | Procedural 49.2 vs prepared 17.3 ns, setup 9.21 µs, estimated 289 reads. Three moving sources × 512 queries per step over eight steps including build took 2.38/3.32/2.71 ms flat/bucket/compressed. |
| [Preparation](EF.2F.md) | Sixteen-page thrash 48,032 builds and 74.87 ms vs bypass 11.86. Preserve direct fallback and targeted calm probes. |
| [Projection](EF.2D.md), [movement](EF.3C.md) | Fine 0.125 m, 12 s simulation, warm multigrid 580.86 → 395.98 ms total and nested pressure 444.89 → 258.50. Coarser runs favoured tuned SOR. Passive 32 rooms 180–191 → 43–44 → 38–40 ms with guarded reuse then prepared weights. Frequent change removes this advantage. |
| [Smoke](Regression.1-Decision.md) | R4 versus rebuilt history −0.29% on principal workload with cold-start caveat. Retain opening-specific Patch control and Full ordinary. |
| [Windward](PWED.0A-performance.md) | Before/after first paced replay medians 16.650/16.652 ms, maxima 92.16/101.40. Frame cap, save activity and different sample counts prevent inferring engine parity from medians. |

### Numerical costs

[3C.2](ED.1B.3C.2.md) rebuilt C, C1 and C2 with balanced order. For 160 steps fixed1 totals were 4.108/4.140/4.177 ms and dense 6.808/7.675/7.760. Dense C→C2 +0.952 ms (+14%, pinned +12.89%), C1→C2 unstable. T0 64² C1→C2 2.9104→3.2136 ms, about 1.90 µs extra per advance, mainly audit. Bare C2 fixed1/2/4/8 took 3.960/8.036/16.156/33.156 ms without endpoint work. Swap1 5.521/5.859/5.321 ms is inconclusive for movement replacement. Dense 128 loads at 2,048 endpoints rose 0.2748→0.7695 ms C1→C2. Test frequent restoration independently. Dense and fixed1 hot allocations zero in this tape. Full allocation and retention still matter.

Per N cells and E endpoints, shared motion arrays 16N B. Inventory physical payload 8N+16E, diagnostics 16E+56, scratch 16N+32E plus 32N on T2, excluding plans, headers and shared data. Count history by live copies. Reducing the cost of a sum cannot justify losing an authoritative withdrawal. No evidence for unrestricted mass scale, regional hurricane cost or inactive-world scheduling.

## Proposed permanent comparison rule

Before timing, freeze endpoints, equivalent work, clocks, support, quality, release flags, tiering/PGO, GC, warmup, rejection criteria, controls and caps. Compare the stored result, a matched historical rebuild and candidate separately. Include a competitive simple control. Rotate **and reverse** offsets per independent worker. Audit every position and pairwise precedence before launch and from actual execution afterwards. A first-slot balance once left fixed1 at 9/12 in one order. Split expensive jobs into matched blocks if needed, report missing pairs and previous-job carryover. Keep cold and warmed evidence separate. Preserve per-worker data, instability and failed controls. Do not pool workers or add overlapping stage medians.

Report latency distributions, absolute change, throughput, CPU separately from wall time, allocations, GC events, live and peak bytes, retained readers and teardown. Compare total owner and consumer work including construction, invalidation, edits, load and publication. Independently vary coordinate span, resident distribution, active count and actual requests. Match physical outputs and chronology before comparing time. Distinguish predicted from measured crossover. No production decision from a single host, CPU timer zeros, a noisy small difference or a missing correctness control.
