# Architecture Review.1D.3B.4C · Publishing coarse spatial presence

22 December 2026 · Experimental, ready for independent review. [Offline inspector](evidence/architecture.1d.3b.4c/index.html) · [Comparisons](evidence/architecture.1d.3b.4c/summary.csv) · [Tails](evidence/architecture.1d.3b.4c/tails.csv) · [Raw archive](evidence/architecture.1d.3b.4c/raw.zip) · [Sources and replay](../scripts/Architecture1D3B4C/README.md) · [Plan](Architecture-Review.1D.3B.4C-plan.md) · [Timing freeze](Architecture-Review.1D.3B.4C-freeze.md)

**Keep supported Next unchanged.** Carry Mask at the original 64-root width into combined qualification, alongside Key for dispersed parents and Count as a lower-memory alternative. A writer can keep exact populations and publish only membership. This removed all summary allocation on unchanged membership in the tested separated designs. It does not guarantee cheaper reads, smaller current storage or faster streaming. Keep the original dictionary as a serious read and small-world control. Treat changed traversal as a separate contract.

The clearest measured application gain was an interior edit followed by ten late rays. Clip took 34.34 µs and Mask 5.86 µs per cycle. In a different workload the same Mask implementation spent 16.7 ns on one membership lookup against 9.6 ns with a dictionary. Even very large apparent publication wins often failed the drift test.

## What is visible to a reader

[The supported writer](../src/Spatial.Core.Next/OccupancyWorld.cs) stages per-root block edits, performs validation and freeze, skips semantic equality and produces a new view only for a real change. A resident 16³ root has occupancy, unavailable coverage or both. A missing root is known air. A group is relevant if at least one such root remains. A positive summary is a reason to inspect finer data. It cannot confirm occupied cells, distinguish gaps or prove correlated attributes.

A signed arithmetic shift by four converts cells to roots. Shifting by six again maps half-open 1,024³-cell groups to [−2⁴¹,2⁴¹) on each axis. −1 belongs to group −1 and 0 to 0. The maximum population per group is 64³ = 262,144. On the first effective presence transition the original writer clones its count dictionary or creates an empty one. Subsequent transitions adjust it privately. A zero count removes its entry. After retirement the dictionary may retain capacity. The released view has an empty envelope. Views with only content changes share their dictionary.

The [reader](../src/Spatial.Core.Next/Traversal.cs) clips the parameter interval to the aligned query world, then the exact resident envelope for accelerated modes. No intersection completes without a probe. Coarse charges each group before checking membership. Present groups incur root probes, then cell probes in nonempty roots at full depth. An earlier gap can accompany a budget or depth stop. Closest can return a later candidate with an unresolved proof. Any can prove existence beyond the gap. All candidates keep the signed [stepper](../src/Shared/CellRayStepper.cs), including its floor-before-shift stationary rule. A stale larger envelope still changes a two-probe hit into exhaustion in the retained [4B witness](Architecture-Review.1D.3B.4B.md).

### Implementation and ownership

* Next is the original 256-bin writer and dictionary. S64Six is [4A](Architecture-Review.1D.3B.4A.md) segmentation with [4B](Architecture-Review.1D.3B.4B.md) writer-owned envelope counts and the original dictionary. Compare summary changes primarily against S64Six. Keep both controls.
* [Update](../scripts/Architecture1D3B4C/Update.cs) uses the same effective change records as the primary merge. It groups only presence transitions, with 16 stack entries before sparse dictionary spill. The writer applies one signed net change per group, covering opposing changes and temporary absence. Content still publishes independently. The same-group sole-root swap has K=P=2, T=1, D=0. Changing occupied to unavailable has P=0. A removal from 1,000 to 999 changes the count only. No additional observation is released for complete cancellation.
* Count uses sorted 32-byte records in immutable pages for counts and presence together. Set stores private counts plus a replacement hash set on any final flip. Key stores the same private counts plus paged 24-byte keys. Mask stores private counts plus paged 32-byte records, each keyed by the arithmetic parent g >> 2. One bit at (x & 3) + 4(y & 3) + 16(z & 3) describes a group, matching the orientation of a 4³ occupancy word at a different scale. XOR is valid because there is exactly one change per flipped group. Empty masks, leaves and segments disappear. The [page merger](../scripts/Architecture1D3B4C/Pages.cs) sorts by hash bin and full signed key, clones 64 outer references, then 32 references per touched page and rewrites touched leaves once. Routing never establishes identity.
* Category A retains original clipping, traversal order and charging. Storage diagnostics such as Census.SummarySlots reflect the candidate's backing capacity, or occupied records in exact-size pages, counting mask parents where applicable. They are representation metrics. No API or deployed assembly changed. Category B uses a separate Policy assembly with width fixed on the initial unpublished world, copied with every view. Parent checks existing mask records over 4³ original groups and restarts the original child stepper only where warranted. Logical looks up the parent, bypasses empty spans for unlimited rays and enumerates original child intervals for finite budgets, charging child visits and leaving parent work uncharged. It avoids empty-parent lookups at the child level but still steps them on a finite budget. No second resident tree.
* A writer with private counts stages immutable publication after the root merge and before the single volatile release. On a preparation exception it invalidates the mutable map and reconstructs it from the still-current immutable entries. Six commits at the end of preparation. Count needs no separate mutable map or rollback. A bounded undo log would trade O(T) extra scratch for potentially faster failures. A writer restored from a snapshot could derive counts and supports in one O(N) enumeration before accepting edits. Neither restoration nor a public transaction API was added. No claim covers unrecoverable allocation failure, failure inside pending cleanup or asynchronous interruption.

### Verification scope

Seven compiled variants each passed the original Next proofs (2,847 aligned groups, 9,216 offset masks and 3,000 independent rays), 4B envelope suite, and additional Coarse checks. These include all 4,096 directed transitions on six keys, 100,000 seeded batches, translated and extreme coordinates, independent mathematical floor and count reconstruction, exact mask bits, collision concentration, reverse insertion, a fully populated 262,144-root group, replacement with unavailable coverage, retirement and rebuild. The serialized writer passed concurrent reader stress over 6,000 revisions, old resolved access, rolling history and explicit barriers through group retirement. Controlled tests covered rejected validation, checked overflow, revision exhaustion, injected staged and allocation-like failures, immutable current state and successful retry. The controlled out-of-memory exceptions test ordering without provoking host exhaustion.

Per mode 206,640 complete 4B results matched the original, including binary interval endpoints. An additional 216,720 Coarse results per variant matched, including Logical on those inputs. Both query kinds, depths 0/3/4, budgets 0–600 and unlimited, unknown-only groups, exact planes, signed zero, tiny negative stationary origins, adjacent values, corners, disconnected support, translations and historical views are covered. The independent category B checks per policy used 1,300 axis queries against unit-cell intersections and 640 oblique comparisons against Clip. All 1,940 matched at unlimited work. Of 14,300 finite comparisons per policy, widths 4/8/16/32/64/128/256 differed in 660/520/580/420/0/360/640 cases. Parent differed in 100, Logical in zero. Finite agreement on these fixtures alone cannot qualify a changed traversal algorithm for general use.

## Evidence and uncertainty

Started on clean local main 8d61ad7. Plan dddd856, storage screen 18cdca0, verified generation and timing freeze 734d0a2, measurements and inspector d14626c. [Host](evidence/architecture.1d.3b.4c/host.txt) was Windows 10, Ryzen 7 7800X3D, SDK 11.0.101, 4 GiB managed limit. No concurrent checkout changes observed. The existing Godot process showed 0.828125 CPU seconds at all four starts. Other scheduling effects remain possible.

One pilot, then one sequential campaign of 530.70 s. Three fresh default Release workers and a fourth with tiering and PGO disabled each completed 3,042 balanced windows across 68 cases. Actual measured durations ranged from 20 to 79.66 ms. In order a/b/c/pinned they covered 275,373,993 / 272,239,974 / 273,080,199 / 206,781,077 units of varying kinds. Each worker had five ≥450 ms exposures per assembly and two ≥80 ms warmups per case and implementation. The raw CSVs retain calls, units, checksums, GC and elapsed windows. The [order](evidence/architecture.1d.3b.4c/check.plan) and sums reconciled. No additional timing campaign.

Tables below use the median of the three ordinary worker medians. Paired percentages and paired differences are reduced separately. The archive's paired.csv records worker-specific spread, individual and ratio drift. All four workers must exceed both frozen floors. Of 603 pair comparisons, 283 agreed on faster direction, 124 on slower and 196 split. The group trend rule flags 61. The binding individual or ratio drift rule flags **224**. The remaining rows have 106 gains, two publication timing targets, 51 losses and 220 inconclusive results. These pairs share samples. Consistent direction or a large descriptive difference cannot override instability.

### Publication through first read

Times in ns per complete unit, including staging, publish, acquisition and point read. The single-root tests alternate removal and restoration except content, coverage and cancellation. A swap moves one root within a group. Blank entries were screened out of that comparison.

|Workload|S64Six|Set|Count|Key|Mask|
|---|---:|---:|---:|---:|---:|
|16 shared|238| |374|271|266|
|256 shared|556| |344|238|234|
|1,024 shared|1,571| |342|234|230|
|4,096 shared|8,369|244|354|237|244|
|4,096 singleton groups|14,478|7,359|363|358|352|
|4,096 swaps|20,239|419|397|393|403|
|4,096 packed|232|229|334|229|229|
|4,096 coverage|315|321|311|256|334|
|4,096 cancelled|89|89|90|93|90|
|65,536 singleton groups|334,931| |572|499|474|
|65,536 shared|158,576| |478|329|325|
|65,536 remote|363,021| |462|276|282|
|65,536 content|320| |326|327|319|
|1,024 removals or adds in 4,096|1,085,294| |343,114|327,707|286,099|

At 1,024 shared, Key saved a paired 1,343 ns (85.3%, pinned 81.4%) and reduced allocation from 24,924 to 1,868 B. Count also passed the timing target but rewrote counts when membership stayed unchanged. Mask was unstable there. At 256 all three gained. At 16 and packed, Count lost. No material content-only advantage. All listed 4,096 shared, singleton, swap, large burst and 65,536 presence comparisons against S64Six were unstable. For example Mask at 65,536 shared saved 99.78% in paired medians, 1,602,865 to 3,080 B, yet reached 354% maximum absolute drift. The structural benefit stands independently.

[Predictions](Architecture-Review.1D.3B.4C-plan.md) held in direction. At fixed N=4,096 the aligned sheet touched one group, shifting it by −1 on both horizontal axes touched four, the column touched 64 and the seeded scatter touched 4,077. With K effective edits, P root transitions, T touched groups and D final group flips, dense support reduces D without eliminating P. The original clone scales with occupied groups and capacity. A net-count shortcut handles swaps but still clones for 2→1. A flat sorted array still copies 98,328 B for 4,096 groups, Set 175,112 and dictionary 214,016. Keep Set as a separation control only. Retire the two flat shortcuts from further integration.

The segmented designs add O(P) expected aggregation, sorting of emitted records, touched references and full touched leaf merges. Private counts may grow on insert. The 4,096-key concentrated hash case took 15.14 µs in S64Six, 12.97 Count, 8.00 Key and 0.502 Mask. The screen found a 99,152 B Key replacement there. Regrouping dispersed those particular keys. Parent hash concentration can recreate the problem. No constant worst-case guarantee. At 65,536 dispersed parents the modeled published page sizes were 1,640,504 B Key and 2,164,792 B Mask. At 1,210 parents Mask used 79,240 B. The 4/3 groups-per-parent payload estimate omits sparse page overhead.

Separate instrumented phases attributed 102,784 B of 104,712 B and 17.85 of 19.20 µs to the original shared clone at 4,096. Mask's matching summary allocation was zero, total 1,928 B. Its isolated edit used 904 B for replacement. With 1,024 neighboring changes, Mask spent about 22 µs aggregating, 28 deciding and 241 replacing within 504 µs total. Scratch, count-stage and summary allocations were 160,312 / 65,584 / 44,552 B within 1,188,896 B. Phase timers perturb execution. They include timer overhead, may include collections and are excluded from the canonical tables.

### Streaming and tails

Percentages are per published tick, counting any D>0 once. Presence reuse is by reference. Each of Set, Key and Mask reused exactly on D=0. Counts can also change without presence changes.

|Sequence|Ticks|P summed|D summed|Ticks changing presence|Presence reused|Count reused|
|---|---:|---:|---:|---:|---:|---:|
|Shared removal and restore|4,096|4,096|0|0%|100%|0%|
|Same-group replacement|4,096|8,192|0|0%|100%|100%|
|Singleton churn|4,096|4,096|4,096|100%|0%|0%|
|Strip out and back|2,048|131,072|65|3.17%|96.83%|49.95%|
|Diagonal out and back|2,048|258,048|195|3.17%|96.83%|49.95%|
|Within group|256|18,912|0|0%|100%|100%|
|Two windows|256|19,744|30|7.81%|92.19%|48.44%|
|Sparse jump|256|65,536|65,536|100%|0%|0%|
|Grow and shrink|256|1,024|256|100%|0%|0%|

Both original dictionaries replaced every time in these sequences. Reuse leaves directory work and envelope reconstruction intact. Strip and diagonal each rescanned 2,097,152 primary rows. In the canonical 4,096-root moving workload S64Six → Mask took 45.80 → 45.23 µs per axial tick, 104.95 → 104.63 per strip-published tick, 83.95 → 82.62 with following query, all inconclusive. Diagonal 83.15 → 81.46 was unstable. Publishing per root hurt Count at 153.76 against 129.02 µs. The sparse jump diagnostic went from 42.0 to 55.75 µs median and 246,010 to 305,936 B per tick with Mask.

Separate single-event diagnostic median / p95 / p99 / worst in µs through first read, with collection counts during those timed events.

|Sequence|S64Six|Mask|Gen 0/1/2 control → Mask|
|---|---|---|---|
|Shared|5.1 / 5.8 / 201.4 / 246.2|0.4 / 0.8 / 1.0 / 2.8|128/128/128 → 0/0/0|
|Singleton|10.2 / 53.7 / 88.1 / 483.2|1.0 / 1.8 / 3.7 / 88.2|218/216/216 → 1/0/0|
|Strip|31.6 / 67.8 / 81.6 / 863.6|32.5 / 47.7 / 63.0 / 854.8|4/0/0 → 4/1/0|
|Diagonal|46.0 / 50.8 / 63.0 / 850.5|37.75 / 59.2 / 79.1 / 2,154|6/1/0 → 7/3/1|

Mask growth had six capacity transitions in 256 ticks, worst 158.8 µs against an overall 1.45 µs median. Strip flips had a 34.9 µs median. These samples include early transitions and timer quantization. Counts do not attribute an individual stall to GC. [Full distributions](evidence/architecture.1d.3b.4c/tails.csv) include publish-only columns and overlapping subsets.

### Storage across the lifecycle

The isolated layout has one root per group and four consecutive groups per parent. Held views span alternating removal and restoration of the same root. Bytes below at N=65,536 include modeled summary backing deduplicated by identity. Private storage includes the extra writer reference where present. The last columns are separate measured managed heap deltas from the empty writer after collection, including primary and retained observations.

|Design|Writer|Published now|Published union with 32 old views|Live now|Live with 32|
|---|---:|---:|---:|---:|---:|
|Next|0|3,319,096|109,530,168|6,471,152|113,125,104|
|S64Six|0|3,319,096|109,530,168|6,597,616|112,870,896|
|Set|3,319,104|2,715,632|89,615,856|9,313,248|96,275,680|
|Count|0|2,164,792|2,230,072|5,443,312|5,570,800|
|Key|3,319,104|1,640,504|1,696,440|8,238,120|8,356,264|
|Mask|3,319,104|591,928|632,120|7,189,544|7,291,944|

Zero denotes no separate group map. Six's 80 B per writer is held constant across S64 variants and outside these summary figures. The primary directory there used 3,278,872 B, reaching 3,337,752 unique bytes with 32 historical views. Single-cell blocks in this layout required no separate payload arrays. The shared case included a 512 B coverage array. One private count table occupied 75,431 slots for 65,536 groups, leaving 9,895 unused. A clone of this size incurs large-object allocations. Mask skipped 18,901,504 B of duplicate summary visits during accounting. No additional parent arrays are needed by the hierarchy.

Without history, Mask added 591,928 live bytes versus S64Six. At one old view it used 7,192,720 against 9,918,632 B. Key also crossed by one, Set between one and eight, Count already won at zero. With shared support Mask's published union stayed 328,848 B from zero through 32 old views. Adjacent groups reduced the current Mask to 70,672 B. A single resident instead costs 904 B for a Mask plus 272 B private, against a 264 B dictionary. The private dictionary can keep spare capacity during shrinkage. Complete retirement drops it. After releasing 32 old views, Mask left a 208 B heap delta, S64Six 3,319,304 B with its empty dictionary. All sampled old readers were collectible. Header, alignment and ownership assumptions are in the [ledger notes](../scripts/Architecture1D3B4C/README.md). Post-collection deltas can include runtime noise.

The 65,536-root isolated construction medians were 26.74 / 32.45 / 35.32 / 28.17 ms for S64Six / Count / Key / Mask. At 4,096, Mask reached 4.48 ms against 1.59 ms. All unstable. Scale diagnostics separately built, swept, edited and retired up to 262,144 singleton groups or 2,097,152 packed roots in eight groups for S64Six, Key and Mask. At the singleton limit one removal allocated 11,901,336 / 8,944 / 6,968 B respectively. At the packed limit Mask built in 1.17 s, swept in 287 ms and retired in 1.78 s. Its 100.8 MB live delta followed 1.672 GB cumulative allocation, a 1.553 GB post-build heap sample and 1.746 GB process high water. This sample is not an exact managed peak. These are single diagnostic observations. No evidence for millions of distinct sparse groups.

At offsets 0 and ±2⁴² cells, gaps through 2³⁸ and query half-widths 4,096 through 2⁴⁵, Mask kept one group and one root probe for the fixed local hit. The width sweep held storage fixed. Adding 4,096 remote unknowns increased summary and private storage from 904 + 272 to 70,752 + 370,576 B in the far layout. Huge empty coordinate ranges, extra residents and actual distance travelled are independent variables.

## Traversal and combined demand

Complete casts in ns. The 32-group corridor has an off-ray anchor to keep the intervening space inside the envelope. Dense spans four groups. Exterior approaches from outside the envelope. Miss stays inside its vertical extent.

|Scene|Direct|Clip|S64Six|Key|Mask|Parent|
|---|---:|---:|---:|---:|---:|---:|
|Near|111|114|178|218|144|209|
|Exterior|10,021|72|123|146|84|156|
|Wholly outside|10,184|21|21|31|18|36|
|Late|10,057|10,126|652|884|587|888|
|Miss|10,300|10,318|738|994|722|980|
|Earlier gap|10,701|11,169|1,188|1,726|1,097|1,711|
|Partial|10,404|10,287|4,177|6,909|3,964|7,579|
|Dense|30,914|31,038|43,963|51,749|43,572|40,028|

Near rays penalized every coarse design versus Direct. Clip alone removed the exterior distance. Late and miss benefited strongly from interior rejection. Mask versus S64Six late was inconclusive despite the ordinary medians. Pinned reversed the paired difference from −9.95% to +19.09%. Key lost on near, early, late, exterior, miss and randomized rays against S64Six. Dense differences against Direct were inconclusive, the gap comparisons unstable. At 65,536 groups an isolated positive lookup took 9.6 ns for the dictionary against 19.1 Set, 35.5 Count, 33.7 Key and 16.7 Mask, all losses. Primary point reads bypass the summary. Full sweeps took about 41 ns, shuffled 51, four hotspots 29 and advancing reads 41, without confirmed changes. The largest packed sweep exceeds typical local cache capacity. Small repeating rays do not establish cache independence.

On the 16-group diagnostic miss 15 of 17 group visits rejected space. Partial rejected ten with 385 roots inspected. Dense rejected none and added 17 group probes on top of 1,025 roots and 16,385 cells. At the maximum 16,777,216-cell late hit, Direct and Clip inspected 1,048,577 roots. Coarse rejected 16,383 of 16,385 groups, skipping 16,776,192 cells and leaving 65 roots and one cell. Parent visited 4,097 parents, skipped 4,095 and inspected five children. For a rough cost model weight group visits, root probes, cell visits and parent restarts separately. Clip's late time over 32 groups gives roughly 5 ns per root including overhead. Extrapolating the 16.7 ns dispersed lookup across 33 axial groups plus 65 roots overpredicts Mask's 587 ns. Locality, negative lookups and loop overhead differ.

### Changed policies

Widths below in roots. Medians in µs over identical physical geometry for each row.

|Scene|4|8|16|32|64|128|256|
|---|---:|---:|---:|---:|---:|---:|---:|
|Late 64|13.23|6.76|3.52|1.95|1.29|1.18|1.58|
|Partial 64|14.65|8.38|5.96|5.98|8.44|14.59|20.20|
|Dense 4|31.89|30.71|30.26|29.84|29.65|29.56|29.51|

The lowest observed times were W128 for the late ray, W16 close to W32 for partial, and W256 by a narrow margin for dense. Wider groups admit more irrelevant roots. On the seeded sparse layout W4 / W64 / W256 needed 4,096 / 4,077 / 2,999 groups, 192,208 / 152,280 / 28,584 B published and 256 / 256 / 122 flips per 256 edits. The 32-view unions were 222,168 / 182,040 / 48,664 B. These optima are workload-specific and finite budgets differ.

For late rays Mask → Parent took 443 → 855 ns at four groups, 1,771 → 1,155 at 256 and 21,888 → 5,804 at 4,096. Both long comparisons passed the hierarchy gate, the last saving 73.57% paired. Logical took 5,877 ns there with unstable timing. At length 16 and budget 82 Parent hits after 76 probes while W64 and Logical exhaust work. Both need 83 to hit. Logical paid for 17 original visits plus five uncharged parent checks at the finite limit. Parent use therefore requires separate authorization and a precise public work policy. Logical needs further verification of restarted intervals and finite cost.

### Measured read/write trade-offs

A cycle changes one root among 4,096 off-axis residents and acquires a view, reads the edited cell and executes the indicated number of rays across eight groups. Mixed flips membership. Stable retains a neighbor. Variable rotates four origins and outcomes. Times in µs.

|Mixed queries|Clip|S64Six|Key|Mask|Parent|
|---|---:|---:|---:|---:|---:|
|0|0.214|17.61|0.380|0.376|0.368|
|1|3.76|22.44|1.29|1.07|1.41|
|10|34.34|27.61|8.73|5.86|9.80|
|100| |71.55|83.46|51.94|94.59|
|1,000| |581.24|826.16|514.84|921.15|

Using the 0→10 slopes, Mask's additional 0.162 µs versus Clip divided by about 2.87 µs saved per query predicts 0.056 queries per edit. S64Six projects about 7.2. Observed ordering changes between zero and one for Mask and between one and ten for S64Six. Short endpoints were unstable. Ten queries gave Mask a confirmed 83.08% paired gain versus Clip, about 171,000 cycles/s against 29,100. Against S64Six it passed at 100 mixed (27.74%, pinned 6.89%) and variable (61.61 → 41.84 µs, 32.55%, pinned 11.78%). At 1,000 its advantage was inconclusive. Key reversed against S64Six between ten and 100 on the medians and lost at 1,000 on both stable and mixed. Stable at ten gave 34.29 / 23.46 / 8.58 / 5.58 / 9.49 µs in table order. Parent did not establish a complete workload advantage over Mask. The existing voxel tunnel exercise took 69.19 µs Next, 72.48 S64Six and 73.68 Key, inconclusive or unstable. Bursts, edits, moving windows and visibility are controlled workload proxies. They do not measure a full construction game or an arbitrary mix of consumers.

## Relation to existing evidence

The same 65,536-root Coarse retirement loop took 331.18 / 326.92 µs for Next / S64 in 4A. In 4B it took 321.28 / 323.74 µs, with S64Six at 0.322 µs flagged unstable. Here Next / S64Six / Count / Key / Mask took 320.225 / 0.314 / 0.380 / 0.268 / 0.269 µs. Most of the gain over Next came from envelope maintenance. With many groups in the 4,096-root sparse case, Next and S64Six instead took 14.83 and 14.85 µs against 0.394 / 0.384 / 0.402 for Count / Key / Mask, all comparisons to Next unstable. These alternating loops include restoration and first read.

Across canonical near, late, miss and lookup rows, the new readers required zero bytes per operation and no writer synchronization. Private maps trim when capacity exceeds 64 and integer capacity divided by four exceeds population. A flipped group can still copy unrelated entries in the same leaf and a changing directory still allocates. No reader-visible changes meant 100% less summary copying on shared and swap diagnostics for Set, Key and Mask. This is the structural gate only.

* The [3B.1 structural fixtures](Architecture-Review.1D.3B.1-performance.md) replayed line for line. On the original sparse central removal there were 4,076 groups left, one touched primary bin, 15 rows copied and no envelope scan. Direct and Clip allocated 3,000 bytes. Coarse allocated 217,016. The difference matches an 80-byte dictionary with aligned bucket and entry arrays at 4,861 slots. The [standalone screen](evidence/architecture.1d.3b.4c/screen.csv) independently allocated that amount. Compare this publish-only operation separately from alternating removal and insertion through the first read.
* [3A](Architecture-Review.1D.3A-performance.md) separated signed coordinate distance and adversarial hash concentration. [H4](R1.7H4.md) Hash256 copied 263 entries and allocated 19,000 B per 65,536-root native cycle. Segmentation and full-key verification transfer to this summary. Those native rows and payloads differ. [4A](Architecture-Review.1D.3B.4A.md) and [4B](Architecture-Review.1D.3B.4B.md) timings retain their 19 drift flags per directory candidate and 115/227 unstable envelope comparisons respectively.
* [Spatial midpoint](R1.7D.md) took 1.125 µs versus 3.909 ms for a late hit over 262,144 root widths and had little to offer on its diagonal control. A spatial tree can skip much farther than the bounded parent here. Its root geometry, index construction, ownership and budget accounting differ. [Consolidation](Consolidation.2E-Core.md) measured a 65,536 m exterior approach at 40,729 ns Direct, 215 Compact, 143 Clip and 173 Coarse. [1F](Consolidation.1F-Performance.md) found 65,537 direct region probes over a 1,048,576 m gap. Exterior clipping and skipping empty space inside the envelope solve different problems.
* [WSVT](WSVT.0.md) rejected 22 of 10,965 visited R7 pages. W2 A1 rose from 4,224 B and 3.2 µs without summaries to 4,312 B and 3.5 µs with them. Uniform's inherited homogeneous coverage answers richer questions than coarse presence. Reuse the tested orientation, immutable page and signed interval mechanisms. Neither historical gains nor costs establish a speedup for this representation. No retired runtime dependency was added.

## Reproduction, corrections and disposition

The clean 8d61ad7 export passed supported, compatibility, ordinary (190/190), full, strict PrivateMath (118,212 rays, 806,400 results including 403,200 held), spatial and numerical client distribution checks, current and research builds, archive recovery and corruption tests, voxel and panel examples, Windward build and isolated headless replay. Windward remained an independent compatibility consumer. No interactive gameplay or game save changes. The [offline inspector](evidence/architecture.1d.3b.4c/index.html) was checked from disk in headless Edge across 27 frames with 21 linked measurements. See the [replay instructions](../scripts/Architecture1D3B4C/README.md) for the archived tables, trace format and audit commands.

After timing, the reducer incorrectly applied a single-worker row count to combined inputs. The check now multiplies by four. The first forced-collection audit also held a reader in the calling frame. The archive keeps its log and partial diagnostics. The fixed helper checks the retained reader and clears references before returning to the collector. Repeated only the instrumented audit and analysis. The extracted archive passed independent schedule reconciliation, proof, release, historical fixture and reduction checks. No timed sources changed.

* **Compatible experiments.** Prefer original-width Mask for clustered publication with historical readers. Keep Key for unrelated parent coordinates, Count where memory or mutable recovery dominates, S64Six to isolate the contribution and original Next for actual deployment. Require construction, enumeration, small-world and total current plus historical costs before selection. Targeted correctness does not establish general replacement.
* **Controls and negatives.** Keep Set, flat copies, concentrated leaves, dense rays, lookup regressions, sparse moving windows and drift evidence reproducible in the isolated generator. Do not maintain duplicate runtime forks. Treat width variation, Parent and Logical as experimental policies. Additional mask uses such as conservative region rejection require their own coverage and budget proofs.
* **Next decisions.** [4D research queue](../PROJECT_MEMORY/FUTURE_RESEARCH.md#foundation-sequence) includes Six+, selective axis populations and independent directory sizing. Require application-level confirmation with concurrent retention and changing working sets. Follow with independent acceptance, then [external comparisons](EXTERNAL_SPATIAL_COMPARISON.md) under matched capabilities including unavailable coverage, publication and query budgets. [Content-driven traversal](SPATIALLAB_CONTENT_DRIVEN_SPATIAL_COMPACTION_AND_TRAVERSAL.md) should measure whether new summaries avoid enough downstream work to repay their ownership costs. No supported replacement, parallel Dynamics or Windward changes, or subsequent checkpoint started.
