# 2E · Ordinary occupancy and traversal

[Overview](Consolidation.2E.md) · [Timing windows](evidence/consolidation.2e/core/) · [Summary](evidence/consolidation.2e/summary.csv) · [Regression screens](evidence/consolidation.2e/pairs.csv)

## Ordinary intersection

The 2A [owners](../scripts/Consolidation2A/Owners.cs) wrap installed Compact (F0), the experimental sorted writer (F2), conventional fixed writable chunks (F3), Next and selected additional controls. Next owns its own observations. A converted call pays for address or result translation. Legacy unavailable edits require aligned whole bricks here. The signed 4³ masks return both occupancy and gaps. A resolved local read requires revalidation when changing root or publication. Native replacement of an aligned region does less work than 4,096 staged cell writes. Apply that difference only when the caller knows the intended region.

Median ns per operation, three workers. Starred entries failed stability. A fast primitive does not establish a complete workload gain.

| Operation | Compact | F2 | Fixed | Next |
|---|---:|---:|---:|---:|
| 4,096 sites, random native point | 57.6 | 27.8 | 39.7* | 19.3 |
| Classify checker region | 488.2 | 48.0 | 71.7 | 40.8 |
| Aligned word | 2,391 | 45.7 | 58.1 | 35.2 |
| Word crossing negative seams | 1,835 | 285 | 912 | 228 |
| Exact count | 221 | 67.8 | 49.7 | 54.0 |
| Copy 256 occupied cells | 654 | 543 | 301 | 515 |
| One changed cell through publication | 1,319 | 407* | 757 | 417 |
| 256 scattered changes through publication | 130,057 | 64,000 | 44,298 | 57,641 |
| Unchanged publication | 41.3 | 39.5 | 45.4 | 40.9 |

The mask comparison charges the caller's extraction path where a direct word is unavailable. The Next adapter raised point reads to 25.3 ns and copy to 920 ns. Fixed chunks won bounded enumeration and large edit batches. Compared with fixed, Next takes about 71% longer to copy and 30% longer for the 256 edits. Keep the conventional option as a live control. Lean point reads took 29.1 ns, while its checker classification took 19.2 µs. Its attractive construction traffic on isolated sites merits a separate cost column. Native Next staged aligned 16³ fills took 81.0 µs versus F2's 47.1. Direct aligned replacement had a sub-microsecond median but was unstable. On offset 16³ the direct path took 35.4 µs versus 83.0 for staged Next. See [edit definitions](../scripts/Consolidation2A/Edits.cs). No automatic rewriting of caller edits.

[Coherent sweeps](evidence/consolidation.2e/extra/) retain an old observation through replacement. For 256 consecutive positions Next took 4.94 µs with direct reads, 1.90 with local handles and 1.65 with word reuse. Random roots reversed the result at 4.94, 6.53 and 6.17 µs respectively. Both local options lose more than 20% on this distribution. The word shortcut relies on fixed y and z, and must preserve unavailable bits. The cost of guessing locality can exceed the cost of the original read.

## The empty gap matters

[Ray inputs](../scripts/Consolidation2A/Travel.cs) share bounds and check candidate, proof and stop. Distinguish a distant first occupied root from an internal void within occupied extents. Times below are closest-hit ns.

| Ray | Compact | F2 | Fixed | Next direct | Next Clip | Next Coarse |
|---|---:|---:|---:|---:|---:|---:|
| Oblique 16 m | 358 | 337* | 393 | 349 | 358* | 397 |
| Empty approach 4096 m | 217 | 3,825 | 1,625 | 2,692 | 142 | 173 |
| Internal gap 4096 m | 3,855 | 3,939 | 1,816 | 2,877 | 2,885 | 1,068 |

At 65,536 m the exterior approach reaches 40,729 ns direct Next against 215 ns Compact, 143 Clip and 173 Coarse. Direct Next already loses at 256 m (320 vs 216 ns). Clip wins there but contributes little inside a gap. Direct Next took 161 ns against Compact 217 on the 16 m approach and 313 vs 386 on the unavailable case. The [million-meter diagnostic](evidence/consolidation.2e/memory/2Aextent1.jsonl) averaged about 632 µs direct, 646 µs clipped and 8.55 µs coarse for 16 casts each. Increasing logical half-width from 2²¹ to 2³⁵ barely changed these values. These isolated figures have no duplicate timing gate.

For 4,096 existing roots the exterior membership edit rose from 351 ns direct to 21,020 ns Clip or 21,126 ns Coarse. Dividing incremental cost by observed query savings suggests 9 long approaches per changed exterior membership for Clip or 12 internal gap rays for Coarse. This is an estimate across separate fixtures. It excludes initial construction, cache transitions and different edit distributions. Unchanged membership can avoid rescans. Never apply that estimate to short rays.

The [1G control](../scripts/Consolidation1G/Travel.cs) again lost time when an off-axis detail exception lay halfway along an otherwise empty 4096 m ray. Mixed took 59.0 µs vs 3.73 µs G0. Preserve the restricted independent Path C and mixed traversal separately. Dyadic-only comparisons cannot validate arbitrary oblique fine results. Retain exact isolated detail, grouped exceptions and word-page controls. Native Next remains an ordinary signed grid with direct occupancy and optional traversal summaries. It has no arbitrary mixed-precision authority, native inherited large uniform overlay, general nearest engine or independent directional solver. Signed anisotropic flow is a consumer capability. See [detail limits](Consolidation.1G-Decision.md) and [Next contracts](Consolidation.2A-Compatibility.md).

## Application transfer

The [16-step static case](../scripts/Consolidation2A/Play.cs) combines 3,072 point reads, history checks, rays, classifications and two commits. Next took 85.1 µs, F2 113.2 and fixed 145.1. Compact's 175.6 was unstable. The burst case favored fixed over F2, 99.4 vs 118.4 µs, with Next unstable. In the [ordinary and expanded door harness](../scripts/Consolidation2A/Terrain.cs) face sequences were checked before timing. Initial ordinary CPU mesh medians were 1.91 ms Compact and 1.38 ms Next, door replay 145 vs 89 µs. Both pairs were unstable. The unrelated resident case likewise lacked stable evidence. Preserve the raw failures to meet timing gates. Do not infer a Godot upload or frame-rate gain.

## Optional summary and object costs

[Dedicated option tape](../scripts/Consolidation2E/Cases/Options.cs) with 4,096 posts away from the ray. Direct, Clip and Coarse builds took 1.036, 1.077 and 1.129 ms. Build and long-ray windows were unstable. Do not estimate construction amortization from them. Settled owners took 205,304, 205,304 and 209,352 B respectively. Coarse carries 89 summary slots. Switching one root and publishing through the first read took 383 ns direct vs 20.16 and 20.38 µs. Repeated historical reads took about 38 ns. Near the hit, Coarse lost at 245 ns vs 160 direct. Summaries must be optional.

[Objects](../src/Spatial.Objects/ObjectIndex.cs) publishes sorted entries and performs a linear half-open AABB scan. The [benchmark](../scripts/Consolidation2E/Cases/Objects.cs) compares exact output IDs against an array and a simple X bucket lookup for fixed-width boxes. Medians in ns per query.

| Population | Hits | Array | Objects | Lookup |
|---|---:|---:|---:|---:|
| Sparse 8 | 1 | 24.4 | 25.7 | 46.1 |
| Sparse 128 | 1 | 222 | 155 | 63 |
| Sparse 2,048 | 1 | 4,149 | 2,578 | 588 |
| Packed 128 | 19 | 240 | 165 | 667 |
| Packed 2,048 | 346 | 4,717 | 3,147 | 12,049 |

The sparse query crossover is between 8 and 128 here. At 2,048 the lookup builds in 25.0 µs against 341.5 µs for registering through Objects. It assumes dense integer IDs, fixed width, pre-existing boxes and immutability. It has no general registration service. Rebuilding both lookup versions plus one sparse query costs 52.8 µs. Objects includes writing moves, publication, query and restoring registration. Its matching batch was unstable. Cross-boundary and remove/restore cycles cost 43.2 and 42.0 µs. Retained original answers passed. No validated universal update crossover.

Historical [1,024-item queries](evidence/consolidation.2e/terrain/1Bobjects1.jsonl) verify radius, frustum and nearest-eight against independent filtering and ordering, with hash, loose and two association controls. Historical AABB medians ranged 2.11–4.64 µs but most lanes failed stability. There is no equivalent rich public Objects API. Keep the scan as the minimal general owner. Preserve lookup as a workload-specific falsifier.
