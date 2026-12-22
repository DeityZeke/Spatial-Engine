# 3B.4B · Maintaining exact resident bounds

22 December 2026 · Experimental results for independent review. Clean local main 061d091. [Frozen plan](Architecture-Review.1D.3B.4B-plan.md) · [Inspector](evidence/architecture.1d.3b.4b/index.html) · [Comparisons](evidence/architecture.1d.3b.4b/summary.csv) · [Tail distributions](evidence/architecture.1d.3b.4b/tails.csv) · [Raw data](evidence/architecture.1d.3b.4b/raw.zip) · [Source and replay](../scripts/Architecture1D3B4B/README.md)

**Carry six face counts on the serialized writer into combined qualification.** With the experimental S64 directory, 65,536 roots and Clip, a central edit through first read fell from 321.74 to 0.308 µs per operation, averaging removal and restoration. The directory copied 16 rows on removal and the envelope scanned zero. A sparse coordinate index also met the target at 0.331 µs. Its advantage appears when the last support actually disappears. A single tower above that sheet cost 89.08 µs with counts and 0.284 µs with the index. Keep the index as a workload-specific alternative. Retain direct iteration as a simple reconstruction control.

Keep supported Next unchanged. The evidence does not clear every selection gate. In particular the 4,096-root center and construction results were unstable, and continuous boundary loss can still force linear work with counts. No new runtime dependency, ordinary export input, consumer API or game change. No 4C implementation.

## Contract and failure boundary

A signed 16³ root is present when its frozen block contains any occupancy or any unavailable coverage. An explicit gap alone supports every applicable face. Empty known space has no entry. Valid cells are in [−2⁵¹, 2⁵¹) per axis. Arithmetic shift by four gives root keys in [−2⁴⁷, 2⁴⁷). In Clip and Coarse the envelope is null exactly when empty. Otherwise the component minima times 16 are inclusive and one past the component maxima times 16 are exclusive. Direct has no envelope. Query bounds remain separate.

The [writer](../src/Spatial.Core.Next/OccupancyWorld.cs) validates, stages, finds prior content and freezes per key. Discard, semantic equality and cancellation preserve the observation. Occupied to gap-only or a density change may advance revision without changing presence. Each addition expands the provisional envelope. Any removal touching any previous face requests one complete rebuild after merging final rows. The original also copies and adjusts the Coarse group dictionary on presence changes. Acquire reads the released reference. Held views keep their own bounds, rows and summary.

The [experimental writer](../scripts/Architecture1D3B4B/Maintenance.cs) consumes the final effective changes after merge. It removes prior memberships before adding new ones, independently counting both sides of a singleton axis. If a face loses its last support, an equal or more extreme addition can establish it again. Otherwise one direct scan rebuilds all six supports, or Index enumerates only affected coordinate maps. Empty resets the state. Thus replacement of the tallest root at the same height and complete disjoint replacement can finish without a scan. A surviving inner coordinate can still require discovery even when stronger inference would be possible. No reader performs maintenance.

Six stages a value copy and commits after normal preparation and cleanup. Index mutates private maps after merge, discarding and rebuilding from the still-current view on an exception. A failed repair leaves the index absent so a later operation can reconstruct it. This trades exceptional O(N) repair for avoiding ordinary whole-map copies or an undo log proportional to changed coordinates. Histories never reference these maps. A future writer restored from a view should enumerate its entries once and build fresh private state before accepting edits. No restoration API was added. Injected failures precede pending cleanup. Real resource exhaustion during dictionary trimming, unrecoverable allocation failure, process interruption and populations beyond signed count capacity remain outside the retry proof.

### Traversal constrains publication

The [reader](../src/Spatial.Core.Next/Traversal.cs) intersects the ray with the aligned query world, then the accelerated envelope when applicable. Empty intersections finish before charging probes. Coarse charges each 1,024-cell group before checking presence. Scanning charges every visited root and inspected cell. A present root can stop at insufficient inspection depth. Any can prove existence beyond a gap. Closest can return an unresolved result with a later candidate. Budget exhaustion may retain earlier unavailable evidence. Comparisons therefore use the same travel mode and the identical private stepper.

A concrete counterexample retires root −4, leaving root zero. A +X ray from (−79.5, 0.5, 0.5) enters the exact envelope at zero. Two probes prove a hit. Keeping the old minimum −64 saves one row of reconstruction but adds four empty root probes over 64 cells. At budget two the stale view exhausts work. It recovers at six. In the gap variant, budget two loses earlier gap evidence and budget three loses the candidate at X=1 until seven probes. A miss at budget 17 becomes unresolved. Unlimited answers agreed in these fixtures. Held original observations still see the retired root. See `Next/lazy.csv`. Reject stale clipping for this contract.

## Prediction and structural results

For X × Y × Z roots, the fraction on any face is 1 minus the product of the three interior widths divided by XYZ, with negative interior widths clamped to zero. The [screen](evidence/architecture.1d.3b.4b/screen.csv) matched 4,096 of 4,096 exposed on both shallow shapes and 1,352 of 4,096 in the cube. No single deletion changes bounds on any of these three filled shapes. A 256² sheet starts with 256, 256, 65,536, 65,536, 256, 256 supports in X, Y, Z order. The two vertical counts each fall by one on a central deletion.

The original [3B.1](Architecture-Review.1D.3B.1-performance.md) work and layout records reproduced line for line. `matched.csv` reuses those ten signed shapes for 180 actions per build. Central removal in Clip gave the following measured work. Fast always visits the same rows as Next.

| Roots | Faces at risk → changed | Next rows | Six rows | Index keys | Next rows copied |
|---|---:|---:|---:|---:|---:|
| 64 × 1 × 64 | 2 → 0 | 4,095 | 0 | 0 | 21 |
| 64 × 2 × 32 | 1 → 0 | 4,095 | 0 | 0 | 17 |
| 16³ | 0 → 0 | 0 | 0 | 0 | 23 |
| 256 × 1 × 256 | 2 → 0 | 65,535 | 0 | 0 | 259 |
| 4,096 in line | 4 → 0 | 4,095 | 0 | 0 | 15 |
| 4,096 in one original bin, endpoint | 5 → 1 | 4,095 | 4,095 | 4,095 | 4,095 |

The final case is adversarial for all three. Index has zero directory rescans yet still enumerates a line of unique coordinates. A 16-root diagonal endpoint loss examined 45 coordinate entries for 15 survivors. A one-root tower needs one replacement height. Coordinate visits count live entries. Hash enumeration may also pass unused slots. Expected update cost depends on occupancy, collision and retained capacity. The current implementation does two passes over all effective changes, including content-only edits, and checks table trimming once per effective publication. Counts use constant writer space and O(k) work for k transitions plus fallback frequency times O(N + directory traversal). Index uses O(U) space for U distinct axis coordinates and expected O(k) update work plus lost-axis search and occasional table growth or shrinkage.

### Screened alternatives and ownership

The ordered persistent prototype and three hash-group widths passed the independent resident-set oracle on 17 shapes. [Motion](evidence/architecture.1d.3b.4b/motion.csv) tracked 4,096 moving generations with a bounded 128-root population. At steady state the three unordered maps held 384 keys in 591 slots. The immutable ordered maps allocated 588,672 bytes per 256 moving steps. Retaining 32 additional versions during growth added roughly 48 KB live. Copying the inline Six payload into 32 versions would add 2,560 bytes before any object overhead. Both have zero historical maintenance bytes when writer-owned. Ordered insertion offers logarithmic updates but path copying and ordered enumeration add costs. Keep as historical evidence for very high cardinality and frequent replacement. No heap with stale deletion entries was needed.

Local hash-group rebuilding, local support counts, full and two-level combination were tested against the same bounds. At 256 groups the sheet deletion leaves 12 local rows and requires 256 summaries or a modeled 32 affected two-level slots. At 4,096 groups, leaf counts alone take 327,704 bytes and two levels touch 128 summaries. Full verification built both reductions independently. These are structural work estimates for incremental combination. A 256-group array costs 20,504 bytes, crossed at roughly 732 total dictionary slots at 28 backing bytes per slot before fixed costs. Index is cheaper on the 4,096 sheet and more expensive on the diagonal. Hash bins can straddle huge gaps. Preserve the group prototype for reconsideration if sparse high-cardinality streaming dominates. Its utility for empty-space skipping is unknown. Retain the original iterator and Fast as permanent controls. Generated intermediate projects are disposable.

## Measured complete workloads

[Inputs](evidence/architecture.1d.3b.4b/freeze.txt) and [order](evidence/architecture.1d.3b.4b/check.plan) frozen at bcdb951, after dbed6a4 and d5dc1f1. Three default Release processes and one tiering/PGO-off confirmation on [one Ryzen 7 7800X3D](evidence/architecture.1d.3b.4b/host.txt), .NET 11.0.1 workstation GC. Each ran 72 cases, 2,050 slots, balanced rotations and reverses, ≥40 ms warmup per delegate and ≥20 ms per slot. Four schedules and all work checksums reconciled. 240.51 s total. No timing rerun. Editor CPU readings at worker boundaries stayed constant. No observed parallel repository changes or known competing build. Background scheduling and GC remain possible.

Values are medians of the three ordinary within-worker medians, in **µs per operation**. Alternating changes include both removal and reinsertion through acquisition and a point read. Construction covers creation through first access from prepared points. Streaming times are per move. An asterisk denotes an unstable comparison with the first column under the strict drift test. No star implies stability only. See the comparison CSV for gates, individual workers, paired differences, bytes and direction.

| Clip operation | Next | Fast | Six | Index |
|---|---:|---:|---:|---:|
| Central, 16 | 0.333 | 0.277 | 0.189 | 0.210 |
| Central, 4,096 | 24.066 | 2.156* | 0.322* | 0.313* |
| Corner, 4,096 | 20.256 | 2.061 | 0.231 | 0.250 |
| Tower, 4,096 + 1 | 20.284 | 2.074 | 4.720* | 0.314* |
| Replace tallest, 4,096 + 1 | 40.443 | 4.084 | 0.384* | 0.437 |
| Interior 16 × 16 excavation, 4,096 | 66.718 | 42.113 | 40.092 | 43.975 |
| Central, 65,536 | 318.370 | 29.919 | 1.015* | 1.063 |
| Tower, 65,536 + 1 | 318.679 | 29.712 | 70.795* | 0.833 |
| Content, 65,536 | 1.002 | 0.987 | 0.985 | 1.000 |
| Build, 65,536 | 31,445 | 21,697* | 26,742* | 22,066* |
| One-axis tick, 65,536 | 1,033 | 439 | 505 | 459* |
| Diagonal tick, 65,536 | 1,298 | 625 | 739* | 576* |

Fast cut central edit time by about 91% at 65,536 while still scanning all 65,535 surviving rows. Its timing target alone is insufficient. Six and Index removed 100% of shallow rescans. Next/Six missed the strict stability screen there (17.78% maximum drift) whereas Next/Index passed. Both S64 variants passed the same comparison including pinned confirmation. For S64/Six, ordinary medians were 310, 308 and 302 ns versus 396 pinned. First-to-last drift stayed within 5.56%, yet pinned ratio range reached 84% of its median. This is evidence for a large difference and weak evidence for an exact ratio.

| Clip case | S64 | S64Six | S64Index |
|---|---:|---:|---:|
| Center, 4,096 | 36.64 | 1.085* | 1.016* |
| Center, 65,536 | 321.74 | 0.308 | 0.331 |
| Tower, 65,536 + 1 | 324.72 | 89.08 | 0.284 |
| Content, 65,536 | 0.331 | 0.342 | 0.343 |
| Diagonal tick, 65,536 | 1,045 | 613* | 418* |
| Build, 65,536 | 21,435 | 24,501* | 22,789* |

At 4,096 the Next build medians were 0.974, 2.396, 2.210 and 0.870 ms respectively. All unstable. Do not infer faster construction from unrelated 65,536-root medians. S256/Six at 65,536 gave 1,848 → 1.21 µs central, 458 → 222 µs tower and 0.343 → 0.349 µs content, all unstable. Preserve S256 as specialized evidence only.

For each worker take median paired differences and ratios, then require every worker including pinned beyond both [gates](Architecture-Review.1D.3B.4B-plan.md). Strict sensitivity flags any first-to-last absolute change above 15% for baseline, candidate or paired ratio. Group-median trend flagged 67/227 comparisons, strict flagged 115. Strict left 10 timing targets, 63 gains, 33 inconclusive and six losses. All six losses compared original Clip to Direct. This does not demonstrate equivalence on unaffected workloads. The 4,096 center Six result alone had almost 90% maximum drift. `paired.csv` keeps spread, base and candidate drift and paired change. No outliers discarded.

### Where the time went

In marked baseline intervals at 65,536, mean Clip removal took 666.5 µs including 662.4 rebuilding and 3.11 merging. Mean staging was 234 ns, scratch plus lookup 83 ns, freeze 27 ns, equality plus view and change recording 526 ns, membership check and invalidation 27 ns, commit and acquire 127 ns. Timer resolution and instrumentation limit small intervals. On restoration expansion and membership took 34 ns, with no rebuild. Coarse removal averaged 460 ns in summary work and 657 µs rebuilding. Copying its summary added 880 allocated bytes here. These exclusive intervals already belong to the total. The marked attribution and separate tail builds are diagnostic.

At 65,536 in the scale probe, enumerating and summing X took 200 µs via the iterator and 39 µs via direct iteration on Next, 286 and 50 µs on S64. Fast also avoids repeated nullable bounds assembly. Neither isolated digest measures the full min/max operation. Scale uses the historical 256-wide arrangement except at 4,096, with its own midpoint target. At 2,097,152 single-cell roots the current Next array union was 100,671,512 bytes. A complete point sweep was 121 ms versus 176 ms on S64Six. These are single structural runs beyond the nominal 96 MiB cache once point inputs are included. Next built in 1.22 s with 1.67 GB allocated and retired in 1.14 s. High-water process working set reached about 1.85 GB. Next rescanned 2,097,151 rows on deletion and copied 8,191. Six and Index scanned none. S64Six copied 491. The cap was 4 GiB managed per job. No extrapolation to larger populations.

### Streaming and expanded space

The 16-tick schedule advances eight positions and reverses, with changes computed outside timing. For 4,096 roots a diagonal tick changes 254 memberships. Publishing per transition, per paired strip and per complete tick took 5,205*, 139.7 and 98.6 µs on Next (star refers to the comparisons for that row), 104.9*, 83.1 and 70.2 on Six, 83.8*, 61.5 and 59.9 on Index. Intermediate states and atomicity differ. The following-ray case took 100.3, 69.0 and 60.7 µs respectively. Repeated shrinkage on a line gave 20.26, 5.32 and 2.97* µs. Removing and restoring the second settlement gave 1.74, 1.58* and 1.48* ms. Treat uncertain orderings as open.

In a separate 128-step one-way sweep through zero, the first strip changed 128 roots and moved two faces. Six rebuilt 4,096 rows including 4,032 unaffected. Index inspected 64 X entries. The writer still copied 1,616 rows across 99 bins. Two separated windows with periodic relocation tested 2,048 fixed residents, direction changes and jumps. At step 64, 2,174 changes moved four faces, Index visited 96 coordinates and all 2,048 rows were copied. At 65,536 a one-axis tick allocated 3.10 MB even with incremental maintenance. Streaming still pays to stage, freeze, sort and merge.

Holding the local workload fixed while moving a remote population 128, 2²⁰ or ±2³⁸ roots away did not allocate the intervening space. Retiring 4,096 remote roots took 65 coordinate visits and 3,504,592 allocated bytes in each Index sample. In the separate extent replay at offsets 0 and ±2⁴² cells, query half widths 8,192 and 2⁴⁸ used identical capacities at matched populations. Moving from one remote marker to a line changes distinct coordinate demand. At 4,096 remote roots the map had 8,511 slots. Local edit allocation averaged 4,560 or 4,848 bytes depending on translation and routing. These samples support storage independence from empty distance. They do not bound work for rays traversing gaps inside a wide occupied envelope.

## Read demand and break-even

At 65,536, a short interior hit took 62.9 ns Direct and 66.6 ns Clip. A hit after 4,096 exterior cells took 4,767 and 69 ns. Exterior misses were 9,419 and 30 ns with drift. The late-hit saving of about 4.70 µs suggests **68** such queries per alternating center edit for existing Clip to repay its roughly 321 µs maintenance premium. This estimate assumes additive costs and the same demand. Observed Direct vs Clip totals were 49.3 vs 320.1 µs at ten and 483.2 vs 325.7 µs at 100. The measured crossover is bracketed between ten and 100. At 4,096 it fell between one and ten by median, with instability at ten.

With Six on 65,536 the same ten-query operation took 1.76 µs and 100 took 8.01 µs, both stable gains over Direct. One query favored Six by median with drift. A 4,096 tower edit plus one query still cost 4.97 µs versus Direct 3.00, both sides of that comparison uncertain. At ten, Six took 5.55 versus 26.83 µs. A mixed 40-request operation (ten exterior and 30 local) took 52.64 µs Direct, 328.15 original Clip, 2.86 Six and 2.87 Index. No general break-even follows for static interiors, different distances or fixed physical budgets.

The preserved repeated 4,096-request permutation on 65,536 took 37.1 ns per Next point with drift in comparisons. Advancing accesses, moving hotspots, full ordered and independently shuffled sweeps took 50.8, 36.3, 49.9 and 79.3 ns respectively. The last four had no confirmed material candidate change. Mask demand plus editing fell from 326 to about 3.2 µs for the incremental paths with drift. The editable tunnel uses Direct. Its 75, 118, 109 and 84 µs medians all had unstable comparisons. No claim about gameplay speed.

### Historical controls

[4A](Architecture-Review.1D.3B.4A.md) used a different campaign and had 19 drift flags per candidate. Its unchanged retirement loop is linked here. At 65,536 the historical Next/S64 medians were 0.736/0.243 µs Direct, 326.77/327.92 Clip and 331.18/326.92 Coarse. Rebuilt values here were 0.626/0.225, 320.47/322.17 and 321.28/323.74. S64Six gave 0.236*, 0.238 and 0.322* µs respectively. The historical 48.6 ns random point and 163 µs tunnel used different surrounding workloads and the point control used Direct. These historical values support scale and mechanism checks only. S256 used the bounded center, tower and content subset. Earlier [3A](Architecture-Review.1D.3A-performance.md) and [R1.7B2](R1.7B2.md) workloads have different representations or ownership. No speedup is transferred from those measurements.

## Memory, publication and tails

Next empty writer construction including initial view and containers allocated 2,568 B, Six 2,648 and Index 2,664 before maps. Even Direct pays these inline candidate bytes. No map is allocated there. The observation itself stayed 104 B across all variants. A 65,536-root central edit averaged 15,364 B Next, 15,312 with any alternative, 2,708 S64 and 2,648 S64Six or S64Index. Most remaining allocation is common block staging, change scratch, view and directory arrays. The original iterator costs 104 B on removal in this Next sample. Content-only edits were 15,352 B across Next alternatives. Index construction used about 44.9 KB more allocation on that sheet.

After 160 removals on the 4,096 sheet, Next current arrays occupied 197,144 B and the union including 32 historical views occupied 290,232 B. Repeated shared references represented 6,240,864 B of duplicate visits, excluded from that union. S64 occupied 285,064 and 322,920 B. Each matched writer alternative had the same arrays. This includes aligned array headers and directory slots by identity. Add view objects separately. Held storage still depends on layout.

Initial `life.csv` release and `scale.csv` idle heap readings were contaminated by diagnostic locals or temporary inputs, including negative deltas. They remain in the archive. A separate no-inline `pressure.csv` isolates ownership with forced collections outside timing. Relative to the allocated empty writer, source array and ring, Index added 5,504 B over Six at 4,096 sheet roots, 24,656 B at 65,536 and 6,336,640 B at 65,536 diagonal roots after 96 removals with 32 views held. The diagonal occupied 226,293 slots across three dictionaries, including spare capacity. After contraction to one survivor the maps held nine slots, then zero at retirement. In that diagonal run the retained delta went from 9,947,080 to 3,597,384 B empty and 208 B after release. Weak references cleared in all probes. These are managed deltas and process samples, without exact instantaneous peak attribution.

**Publish only, µs** for removals, 2,048 observations per row after warmup. Additions, staging, acquisition, first and repeated reads, visibility and allocation are in the [tails table](evidence/architecture.1d.3b.4b/tails.csv). Compilation history, additional marks on Next and timer overhead limit direct comparison with canonical timings.

| 4,096 base | Median | p95 | p99 | Maximum |
|---|---:|---:|---:|---:|
| Next sheet | 40.1 | 45.4 | 55.8 | 302.4 |
| Six sheet | 1.2 | 4.2 | 5.9 | 8.5 |
| Index sheet | 0.7 | 1.2 | 1.5 | 1.9 |
| Next tower | 40.2 | 43.6 | 52.7 | 140.0 |
| Six tower | 26.4 | 27.4 | 31.4 | 50.8 |
| Index tower | 0.8 | 3.2 | 4.5 | 7.4 |

Every Six tower removal required fallback. Each Index removal inspected one height. No collections occurred inside those removal samples. One S256 tower publication reached 4.972 ms in a window with all three collection counters advancing. Coincidence does not establish GC pause duration. No ordered tree ran in these samples.

## Verification and disposition

Each of nine builds passed all 4,096 directed transitions on six keys per mode and 100,000 randomized Clip batches with exact key, support, coordinate, coverage, identity and held-view checks. The unchanged proof body passed 2,847 aligned groups, 3,000 independent rays and 9,216 offset masks per build. For each mode 206,640 targeted results per build matched the control transcript including candidate presence, coordinates and exact binary interval endpoints, stops and earlier gaps. Budgets 0–80 and unlimited, both query kinds, three depths, signed extremes, neighboring representable values, stationary signs, deleted space and disconnected coverage were exercised. This tests the same reader under different publications. The independent geometric and strict PrivateMath controls remain essential.

Four-reader stress covered 6,000 revisions with retained resolved access. Additional barriers held observations through retirement and rebuild. Tests included invalid preflight, revision exhaustion and retry, checked population, face and map limits on isolated state, staged failure and retry in all five maintained variants, plus 426 diagnostic steps per build. No correctness discrepancy observed. A validator initially expected an unplanned S256Six pressure file. Restricting that check to the five collected ownership probes resolved the tooling error. The verified archive regenerates both reduction tables. The offline inspector matched 51 edit frames across four writers, with projections and navigation checked in headless Edge.

The isolated 061d091 snapshot passed ordinary 190/190 groups, full verification including strict PrivateMath (118,212 rays and 806,400 query results), supported, compatibility, research, independent distributions and binary clients, voxel and panels, archive rollback and rejection controls. Windward Debug and the isolated headless Windward.Replay client passed. No interactive playtest. No changes to supported sources, assembly identities or public contracts.

**Next decision.** The simple writer state has a small fixed storage cost and straightforward failure handling. It suits repeated supported-face removals. Preserve Index when loss is frequent and coordinates repeat. Favor direct reconstruction as a control for high cardinality or memory pressure. Carry the staged transition list and writer/reader distinction into later qualified experiments. In Coarse, group presence actually serves queries and must remain observable. Candidate local counts, active region tracking or hierarchy metadata need independent cost and lifetime tests. A distant settlement or independent environmental domain can have different activation and retirement needs. Hash bounds alone establish neither spatial coherence nor simulation demand. Keep spatial grouping, OpenVDB/NanoVDB comparisons and content-driven bounds as future work under the [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence). Stop here for review.
