# EF.2F · Adaptive observation preparation

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Interactive replay and 16 plots](evidence/ef.2f/visual.html) · [Frozen contracts and policy selection](EF.2F-plan.md) · [Reproduction and data dictionary](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Observations/README.md) · [Raw workers and summaries](evidence/ef.2f/)

**Prefer direct access when the consumer already has a suitable source. Offer explicit preparation and reusable immutable pages for known demand.** In two changing wind workloads, a small batch estimator beat the tested caller hints in median time. It did not consistently beat simple lazy page preparation. Consumer demand can change the cost of supplying information substantially without changing the simulation.

The largest failure came from caching with insufficient room. The 16-page control built 48,032 pages and cost 74.87 ms versus 11.86 ms with the same path bypassing caching. The largest accuracy warning came from a small calm area. Ordinary probes missed it entirely. A targeted 1 m sample reported 1.06 m/s there. Both results argue for keeping a direct fallback and checking the actual support of a request.

## Scope and integrity

The [design principles](../SpatialLab-Design-Principles.pdf) and [reference 1.21 §6.2.11](../SPATIALLAB_DESIGN_REFERENCE.md#6211-authority-and-prepared-observations) now distinguish ownership, exact compression, observation caching, materialization, observation aggregation and retirement from physical aggregation, physical condensation and reconstruction. The latter three remain outside this experiment. No provider API or backend was installed.

Started clean at 96748c271d371e70710ecb1c805e1fa4d3090c26 matching origin/main. EF.2E verified and accepted. Its [simulation medians](evidence/ef.2e/cost-summary.csv) for Tuned, Floor, Layers, Feature and Hybrid were 341.37, 0.19, 4.86, 4.46 and 244.43 ms over 180 s with 493,824, 64, 640, 640 and 223,360 numerical array bytes. Preserve its <0.21 K Feature mean errors, early smoke, 10.41 K scalar reconstruction error and stopped fine-grid trial. The [earlier](EF.2E.md) 100k cache knew the 2,048-position cycle. That control is different from hashing arbitrary requests.

Five families supply the evidence. Ambient is a uniform scalar. Wind uses existing AHFF factorized x/y variation plus additive and absolute operations down to 0.25 m in the edited fixture. Feature and Tuned use the unchanged EF.2E simulation and immutable views. Knots is an observation of Feature. The fifth family is discrete classification. All model changes in the replay come from deterministic input events. No controller feeds the solver or deletes its history.

* Finite world points are translated into half-open supports including negative coordinates. Discovery validates support. Prepared batches assume validated membership. Identity, mode, channel and lifetime are bound by the immutable owner and reader instance. Exact repeated keys are local float triples with equality checks. The 256-slot map replaces on collision. The dictionary clears on reaching 256 and then missing. Neither can satisfy a new epoch by accident.
* Native continuous, exact repeated, virtual trilinear knots, containing-cell centre and regional summary have separate meanings. Direct centre calls are the controls for page and dense tables. Interpolation is clamped separately in each room. Sparse nearest-centre samples need no halo duplication. Interpolated sparse halos were not implemented. EF.2E's regional measurements retain their own volume contract. No relaxed age is accepted.
* A current query requires current published data. Deliberately held views still return their old data. A physically newer state between publications is outside that promise. No unknown provider, wrong channel or uncovered position supplies a default zero. Broad or uncertain edits invalidate conservatively. Nothing assumes that the source footprint alone bounds propagated effects.
* Every static result is compared with the appropriate direct call before timing. Timed consumers accumulate all components. Dynamic audits compare every vector and the timed checksum by batch. The final Tuned hash remains 03E41BE7C5C4E807. All measured dynamic strategies produced the same observations, including at edits, teleport and return.

## How to read the measurements

Windows, Ryzen 7 7800X3D, .NET 11.0.1 workstation GC. Main results are per-column medians of three independent default Release processes with rotated order. Worker 3 disables tiered compilation and PGO. See [worker 0](evidence/ef.2f/default0/dynamic.csv), [1](evidence/ef.2f/default1/dynamic.csv), [2](evidence/ef.2f/default2/dynamic.csv) and [confirmation](evidence/ef.2f/pinned/dynamic.csv). A firm advantage requires at least 5% in all four. The runtime had large warmup effects. No subtraction of independent medians to infer a measured phase. Reported times are unpaced single-thread elapsed service including timed bookkeeping. There is no sleep, global timer request, Godot frame pacing or parallel speed claim. The concurrency check runs separately.

[Access screens](evidence/ef.2f/static.csv) time a fresh reader through the complete batch, using the mean of 3–21 repetitions per worker. Lazy fill is inside reads. Zero requests skip reader construction. The [provider setup](evidence/ef.2f/default0/providers.csv) through 50 s includes cold execution and remains separate. The [advancing workload](evidence/ef.2f/complete.csv) and [replays](evidence/ef.2f/dynamic.csv) charge actual updates and publication. Input generation, independent truth, CSV, verification, visualization and full per-point diagnostic masks are outside timing. Raw measurements include setup, allocation, operation counts, worker variation and tails. Working memory estimates are array or logical payloads. Managed allocations include headers, directory growth and transient objects. They are not retained-size measurements.

## Provider and observation economics

The first four numeric access columns use 100k translated moving reads, in ns/read, including batch setup. Find performs spatial discovery for every point. Prepared acquires the site once. The hit column uses the 10k stationary map workload including its first miss. Table values are for a quarter-metre snapped request except Knots, which preserves the same interpolation as virtual evaluation. Preparation is the median table setup in that 100k row. A crossover refers to the matched direct call and complete batch.

| Provider | Native | Find | Prepared | Map hit workload | Table | Setup µs | Observed median bracket in reads |
|---|---:|---:|---:|---:|---:|---:|---|
| Ambient | 16.5 | 26.1 | 16.4 | — | 9.9 | 14.3 | 1k–10k in wrapper only, inconsistent |
| AHFF wind | 49.8 | 54.4 | 49.6 | 7.8 | 11.1 | 139.6 | 10k–100k, variable at 10k |
| Feature | 43.1 | 58.7 | 41.4 | 8.7 | 10.4 | 101.8 | 1k–10k, variable at 10k |
| Tuned | 56.3 | 70.7 | 58.1 | — | 10.4 | 93.1 | 1k–10k, snapped only |
| Feature knots | 385.7 | — | — | 7.8 | 55.8 | 99.1 | 100–1k |

At 1k queries the matched centre evaluations for Feature, Tuned and Wind took 148, 442 and 347 µs versus table totals of 261, 864 and 1,230 µs. All three tables cleared the four-worker speed gate at 100k. At a million independent positions Feature native cost 59.38 ms and its map 65.63 ms with zero hits. Snapped direct cost 72.02 ms and snapped dense 9.67 ms with identical snapped answers. A fast approximate observation cannot satisfy a continuous request by default.

**Bypass matters.** A supplementary [concrete caller](evidence/ef.2f/concrete.csv) skipped the wrapper. An already known constant accumulated in 69.1 µs per 100k, about 0.69 ns/read. No spatial structure is warranted there. Direct concrete Tuned took 2.59 ms, Feature 3.21 ms and Wind 2.26 ms. These are single-process diagnostics. Wrapped Wind varied from 30.7 to 3.08 ms across alternating passes. The table above quantifies the experiment interface, not a minimum cost of arithmetic. A second full continuous table on top of Tuned would duplicate its immutable publication.

**Changing authority.** At 10 Hz over 40–50 s, 1 Hz observations, ten fresh publications for positive demand, the [complete knot runs](evidence/ef.2f/complete.csv) reproduced the earlier bracket with a changed point stream.

| Reads per publication | Virtual total ms | Baked total ms | Confirmation virtual / baked ms |
|---|---:|---:|---:|
| 0 | 0.274 | 0.282 | 0.063 / 0.063 |
| 10 | 0.460 | 2.77 | 0.105 / 0.925 |
| 100 | 2.40 | 3.22 | 0.463 / 0.985 |
| 1,000 | 19.01 | 9.27 | 4.132 / 1.409 |
| 10,000 | 175 | 53.3 | 38.9 / 5.96 |
| 100,000 | 433 | 39.2 | 389 / 50.5 |

At 1k, the confirmation built ten tables in 838.3 µs, saving (4,066.7 − 507.1) µs across 10,000 observations. The **calculated** break-even is about 236 reads per publication. Only the 100–1,000 interval was observed. The baked path allocated 391,360 versus 5,920 B over ten publications. The default nonmonotonicity between 10k and 100k disappeared in confirmation. At one read, cold code reversed a comparison in confirmation. Avoid single-number thresholds.

At 10k per publication, Feature native / retained / rediscovered totals were 4.32 / 4.41 / 5.98 ms including about 0.053 ms advancement. Tuned was 21.9 / 22.0 / 24.9 ms including about 17.4 ms advancement. Reuse beats repeated routing most convincingly at sustained demand. At 1k, preparation bought little over already-native access. All paths retained the same model mass and pressure iteration counts per source.

## Repetition, coherence and region size

[Pattern and utilization data](evidence/ef.2f/static.csv). At 10k Wind requests the exact map hit 9,999 stationary probes, 9,992 of the eight-location set, four sequential, 1,028 shuffled, eight moving and zero clustered, random, boundary or hotspot probes. The shuffled ordering reused exactly the sequential multiset. Mean gaps between revisits were 2,048 vs 1,693 requests. The eight-point map took 77 µs versus 491 µs native. Stationary map / dictionary / native took 78 / 124 / 487 µs. Clustered map took 726 µs versus 626 native. A count alone cannot distinguish these workloads. At 100k moving knot requests the 256-slot cache lost to virtual evaluation (39.78 vs 38.57 ms). The EF.2E cyclic cache remains a specialist.

| Wind 10k in 4 m cube | Direct µs | Sparse µs | Full µs | Cells built by pages / used |
|---|---:|---:|---:|---:|
| Cluster | 626 | 162 | 274 | 64 / 8 |
| Two hotspots | 541 | 170 | 204 | 128 / 16 |
| Cross boundary | 477 | 169 | 204 | 384 / 18 |
| Sequential | 489 | 279 | 206 | 4,096 / 2,048 |
| Shuffled | 496 | 307 | 209 | 4,096 / 2,048 |
| Random | 488 | 293 | 209 | 4,096 / 3,721 |

The aligned 0.25 m wind lookup agrees with native samples here. A full table always builds 4,096. Page sharing wins when preparation is localized. Once all pages are touched the directory and indexing add work. No adaptive subdivision beyond separately tested fixed page widths was needed.

In the 16 m AHFF support, two separated hotspots used 189 distinct quarter-metre cells. Widths 1 / 2 / 4 m built 1,024 / 4,608 / 8,192 samples at about 300 / 326 / 394 µs versus about 551–563 µs direct snapped. At 1 m page width the full build took 8.60 ms. Sparse amplification was 5.42× versus 1,387× full, leaving 835 vs 261,955 unused. Logical five-float storage was 20,480 vs 5,242,880 B. Full arrays cross the large-object threshold. Sparse fill has small arrays and extra dictionary capacity. With four samples per page edge and 1 / 0.5 / 0.25 m spacing, sparse built 128 / 576 / 1,024 vs dense 4,096 / 32,768 / 262,144. Physical page size changes in this last comparison. The separate fixed-resolution sweep isolates page width.

## Compact discrete observations

[Palette data](evidence/ef.2f/palette.csv). One 16³ block with ushort ids. Logical storage includes a common 24 B header, actual palette, ulong-rounded bitstream or sorted exception keys and values. Allocation columns record managed construction separately. Sequential and random timings are per 4,096 reads. Replacement rebuilds one immutable block from its old view. Old readers are validated. Expansion inserts an unseen id.

| Distinct | Packed B | Sparse B | Direct B | Packed build µs | Packed sequential / random µs | Packed replacement / expand µs | Expanded B |
|---|---:|---:|---:|---:|---:|---:|---:|
| 1 | 538 | 24 | 8,216 | 275 | 8 / 8 | 191 / 175 | 540 |
| 2 | 540 | 8,216 | 8,216 | 155 | 25 / 25 | 182 / 183 | 1,054 |
| 4 | 1,056 | 12,312 | 8,216 | 153 | 25 / 25 | 181 / 180 | 1,570 |
| 16 | 2,104 | 15,384 | 8,216 | 154 | 25 / 25 | 180 / 183 | 2,618 |
| 64 | 3,224 | 16,152 | 8,216 | 158 | 25 / 27 | 185 / 185 | 3,738 |
| 256 | 4,632 | 16,344 | 8,216 | 167 | 25 / 25 | 198 / 198 | 5,146 |
| 4,096 | 14,360 | 16,404 | 8,216 | 298 | 26 / 28 | 284 / 283 | 14,360 |

Uniform alone uses 26 B, builds in 46.6 µs, scans in 7.9 µs and promotes to 540 B in 166 µs. Sparse uses an implicit zero background. Four values with just 24 exceptions need 120 B sparse vs 1,056 packed. Sparse random traversal took 203 µs there. Balanced four-value direct built in 1.9 µs, scanned in about 9 µs and expanded in 12.8 µs. At 4,096 values palette construction allocated 337,088 B. Retain packed as a memory specialist for stable low diversity. Direct is the speed control. These logical counts cannot predict the installed occupancy backend's memory. Value diversity, occupancy, update activity and demand are independent.

## Change, dependency scope and history

[Lifecycle comparison](evidence/ef.2f/life.csv). A source produces 48 opportunity ticks with 512 reads in each sampled tick. Consumer support is two known pages. Native evaluates from the published immutable authority. Rebuild replaces all pages, Reuse keeps unchanged epochs, Dirty replaces only affected pages and Lazy prepares only requested support at publication. Revisions advance independently of page changes. All five agree per trace.

| Trace | Publications | Full rebuilds in pages | Reuse pages built | Dirty pages built | Lazy pages built | Dirty / lazy elapsed µs |
|---|---:|---:|---:|---:|---:|---:|
| Static | 1 | 64 | 64 | 64 | 2 | 1,370 / 173 |
| Unchanged published | 48 | 3,072 | 64 | 64 | 2 | 1,350 / 190 |
| Local every eighth tick | 48 | 3,072 | 384 | 69 | 7 | 1,470 / 330 |
| Local every tick | 48 | 3,072 | 3,072 | 111 | 49 | 604 / 395 |
| Local with ¼ publication rate | 12 | 768 | 768 | 75 | 13 | 346 / 219 |
| Local with ¼ simulation rate | 48 | 3,072 | 768 | 75 | 13 | 289 / 178 |
| Local with ¼ read rate | 48 | 3,072 | 3,072 | 111 | 13 | 334 / 146 |
| Broad every tick | 48 | 3,072 | 3,072 | 3,072 | 96 | 6,060 / 575 |

A local update touched one page. A boundary pair and moving override invalidated both supports. A connection revision is modeled conservatively as full replacement, without computing new physics. Broad changes left no safe whole-table reuse. Local Dirty vs Lazy maintenance including immutable publication took medians of 350 vs 200 µs. Local Dirty total varied from 583 to 2,500 µs, so the cheap slow/fast ordering is unreliable. Confirmation measured 514.9 vs 258.4 µs of refresh for the same pair. Global Dirty cost 11.90 ms in confirmation vs 1.78 ms native. Immediate global rematerialization lost at the measured demand.

On a mixed revision trace, retaining current plus 0 / 1 / 8 / 32 historical snapshots held 64 / 128 / 576 / 2,112 distinct rebuilt pages, 64 / 64 / 261 / 793 Dirty pages and 2 / 2 / 12 / 44 Lazy pages. At 768 B per velocity page, the 32-history payloads are 1,622,016 / 609,024 / 33,792 B. These exclude directories and old authoritative objects. Retaining just those owners supports historical re-evaluation with zero derived pages and higher read work. Lazy historical misses read their own immutable owner. Never infer that an external source can reconstruct a revision it did not retain.

## Dynamic demand and selection

[Replay totals](evidence/ef.2f/dynamic.csv) · [Per-batch work, revisions and page masks](evidence/ef.2f/frames.csv). A 78-batch main trace and a distinct 78-batch held-out trace include entry, dense shared observations, edits, crossing, fluctuating demand, teleport, retirement, return and departure. Two 4 m volumes separated by 512 m remain authoritative. Both use 64 possible 1 m pages, each with 64 Vector3 samples. Source changes publish through the current registry. The active prepared association is acquired once per nonempty batch except Direct, which rediscovers every point. All entry versions and final outputs matched. The alternate trace changes durations, demand, spread and global edits. No thresholds were adjusted from either replay.

* **Caller** uses declared pattern and current batch size. It does no sample-based tracking. **Threshold** uses the previous batch count per site with a 4,096 entry threshold. **Hysteresis** remains active until three below 2,048. A separate three-batch timeout governs actual page retirement. Counters advance when that site is selected.
* **Estimate** inspects up to 32 positions and uses 96 reads per estimated distinct page, preparing sparse pages for at most eight estimated pages, otherwise full. It can overestimate reuse when later samples spread out. A label on an empty batch does no preparation.
* **Offline** knows future per-page use through expiry or invalidation, using the same 96-read rule. Its lookahead is free and unavailable online. This is a heuristic oracle, not an optimum. For a second hindsight control, the best measured fixed full or lazy policy by default median cost 5.15 ms main and 2.70 ms held. Neither is an online selector.

| Policy | Main total ms (range) | Confirmation ms | Main p95 / max µs | Peak KiB | Builds / retirements | Unused cells | Held total ms | Held max µs |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Direct discovery | 50.43 (23.83–82.52) | 37.68 | 2,311 / 2,338 | 0 | 0 / 0 | 0 | 14.80 | 1,032 |
| Prepared native | 12.32 (12.17–12.76) | 25.87 | 505 / 555 | 0 | 0 / 0 | 0 | 7.43 | 560 |
| Full active region | 5.15 (4.06–10.05) | 3.91 | 201 / 231 | 96 | 200 / 200 | 6,442 | 3.25 | 206 |
| Lazy pages | 5.26 (3.95–9.87) | 3.66 | 213 / 231 | 48.75 | 145 / 145 | 2,906 | 2.70 | 147 |
| Caller | 4.11 (3.89–5.10) | 4.29 | 154 / 189 | 48.75 | 137 / 137 | 2,529 | 3.44 | 152 |
| Threshold | 4.73 (4.66–5.69) | 5.98 | 170 / 290 | 48 | 200 / 200 | 6,721 | 5.08 | 224 |
| Hysteresis | 4.45 (4.29–5.41) | 5.17 | 178 / 313 | 96 | 200 / 200 | 6,442 | 3.31 | 184 |
| Estimate | 3.83 (3.68–4.85) | 3.71 | 151 / 189 | 48.75 | 137 / 137 | 2,410 | 2.81 | 157 |
| Offline | 4.30 (4.23–4.37) | 5.48 | 166 / 199 | 48.75 | 141 / 141 | 2,682 | 3.26 | 169 |

All have **zero additional vector error** for this support. Each maximum is the median worker maximum. p99 is the maximum at this trace length. This is an interactive-style service replay, without a paced runtime deadline.

* On 379,944 requests Estimate cost 10.1 ns/read end to end vs 32.4 prepared native. Decisions and batch bookkeeping took 19.2 µs total versus 1.6 for Caller. Main Estimate built 8,768 samples including 2,410 never consumed, avoided about 371k source calls and served 379,113 points from already present pages. It spent 198 µs filling, with 89.8 µs peak preparation. The first dense batch after return cost 188.8 µs vs 76.6 µs for the clustered teleport. During local edits it held two pages. Sixty-four original pages retired at batch 50 after teleport at 48, and the returned set retired at 74 after departure at 72.
* Estimate's 6.7% main median advantage over Caller narrowly missed the every-worker gate. On 243,921 held-out requests Estimate beat Caller in all workers but lazy pages were cheaper by median. There is no general case for mandatory tracking. Hysteresis cut switching 10 → 4 on the primary trace yet kept 200 builds and doubled peak payload against Threshold. On held-out demand it reduced switches 30 → 4 and builds 513 → 388. The separate timeout already prevented many rebuilds.
* The constrained lazy path evicts the least recently touched batch, breaking ties by slot. With budgets 0 / 2 / 16 / 128 pages the main elapsed medians were 11.86 / 134.18 / 74.87 / 5.26 ms. Zero bypasses the cache. Builds were 0 / 88,029 / 48,032 / 145. The 16-page case spent 67.63 ms on filling, evicted 47,984 times, allocated 38.06 MB and had a 7.46 ms median maximum. The 2-page case allocated 69.73 MB. Prefer bypass over blind admission when the working set cannot fit.
* The full-capacity lazy case allocated 128,584 B over the trace. All policies finished with zero live pages. Fixed directory capacity remains until caller release. No reuse pool or large dynamic page arrays. The 16-page median had one gen0, zero gen1/2 and 94 µs total pause. Its estimated heap went from 28.0 to 15.9 MB while working set was about 94 MB. Heap estimates include unrelated harness state. Logical expiry, eligibility for collection, collection timing and process reservation are distinct. No forced collection in any timing worker.

## Discovery, history and readers

[World check](evidence/ef.2f/world.csv), five warm repetitions after a preserved initial pass. At 64, 128 and 1,048,576 m with one active source, matched 8,192 discoveries cost 1.917 / 1.928 / 1.908 ms and prepared evaluations 2.463 / 2.442 / 2.455 ms. Cached reads took 42.5 / 43.0 / 42.6 µs after building 64 pages. The 10% extent screen passed. The same checksum survived 1, 100, 1,000 and 10,000 registrations. Inactive entries share one immutable source. At 10,000 the registry allocated 3,995,712 B during construction in 1.63 ms. Local discovery cost 1.96 ms. Remote acquisition and one page took 25.9 µs with no progressive traversal.

The bounded directory buckets supports within a single 8 m key. Highest priority wins per channel, then lower id. Registration, removal and overlap checks validate the underlying provider's return, rejection of wrong channels, address recycling with changed identity and a missing final entry. Current access must reacquire on directory change. No generalized subscription system. Local registration plus selection and removal plus fallback are separate sub-microsecond-scale diagnostic columns near timer resolution.

[Reader check](evidence/ef.2f/readers.csv) used one publisher and three readers over 64 epochs. Each accounting variant checked 196,608 current/held pairs. Immutable pages were completed before atomic root publication. No mixed observations. Local and shared atomic counters took 59.0 and 55.7 ms in one barrier-heavy diagnostic. Contention cost is inconclusive. In a separate untimed forced-collection check, an unreferenced changed page became unreachable while a shared page remained readable. No production concurrency framework follows.

## Accuracy and limitations

[Accuracy decomposition](evidence/ef.2f/accuracy.csv), 322 points at 1 Hz for 180 s including 64 near the dividing plane, plus [targeted exceptions](evidence/ef.2f/support.csv). Disagreement means either the 2 K object or 0.1 concentration threshold changed classification. Angular error excludes reference speeds ≤0.01 m/s. Integrated exposure uses the original object position at 1 Hz.

| Comparison | Mean / max K | Mean vector error m/s | Mean angle | Near seam K | Disagreements |
|---|---:|---:|---:|---:|---:|
| Feature vs detailed | 0.447 / 8.28 | 0.0824 | 31.9° | 0.504 | 12,268 |
| Feature knots vs Feature | 0.043 / 1.14 | 0.0117 | 4.2° | 0.036 | 1,338 |
| Knots vs detailed | 0.450 / 8.28 | 0.0746 | 29.8° | 0.502 | 13,073 |
| 0.25 m centre vs Feature | 0.023 / 1.52 | 0.0167 | 5.6° | 0.008 | 1,006 |
| Same centre vs detailed | 0.453 / 8.28 | 0.0815 | 31.2° | 0.509 | 13,127 |
| 0.25 m centre vs Tuned own continuous | 0.080 / 2.81 | 0.0073 | 6.4° | 0.096 | 2,040 |

Feature's object dose error was −105.67 K·s with zero additional dose error there from knot preparation. Snapping Tuned to 0.25 m added 3.04 K·s. At 1 m it added −27.46 K·s and maximum discrepancy reached 9.46 K. None of the room approximations qualified under the predeclared relaxed screen. Matched snapping and exact repeat results remain valid within their own contracts. Random wind probes missed the 0.5 m calm override. A targeted 1 m observation there returned 1.058 m/s. After a boundary edit 0.5 m missed a 0.224 m/s change. All targeted 0.25 m reads agreed. Always check exceptional support before claiming equivalence.

## Decision and stopping point

| Approach | Low demand | Repetition | Dense demand | Frequent changes | Sparse demand | Historical access | Disposition |
|---|---|---|---|---|---|---|---|
| Direct concrete | Prefer | Cheap providers | Native tables | Prefer | Good | Held owner | Recommended baseline |
| Prepared association | One acquisition | Good | Good | Revalidate | Good | Bind immutable version | Recommended explicit |
| Exact position cache | Overhead | Tiny sets | Poor for unique | Reset | Repeats only | Separate owner | Specialist |
| Centre or lazy pages | Avoid speculative build | Good with support | Check coverage | Dependency masks | Strong | Share immutable pages | Explicit specialist |
| Dense or baked | Avoid | Amortize | Prefer when verified | Charge rebuild | Wasteful | Retain or rebuild | Explicit specialist |
| Adaptive | Batch only | Count misses locality | Estimate competitive | Check invalidation | Estimate or lazy | Separate lifetime | Experimental |
| Palette | Uniform first | Read-mostly | Memory trade-off | Slow replacement | Sparse if few exceptions | Immutable block | Memory specialist |

Shared spatial identity, coverage, channel and revision contracts, prepared acquisition and immutable ownership are justified across consumers. Keep numerical dependencies, exact composition, projection, storage choices, cache admission and eviction local. No universal registry, mandatory dispatch, per-read counter or production change. Shared mechanisms should be reconsidered with another independently implemented consumer and measured equivalent workloads.

**Next proposed EF.2G** would keep the original exchange budget and test delayed material availability against immediate delivery on the existing pair, accounting for in-transit inventory through closure and reversal. Compare with the opening-profile explanation before attributing early arrival to transit. [EF.2H and other independent proposals](../PROJECT_MEMORY/FUTURE_RESEARCH.md#environmentalfoundation) remain separate. No subsequent checkpoint started.

Plan and permanent clarification de57f16, explicit and lifecycle code 4d0f2a3, policy freeze 358eee2, replay 7d495da, archived evidence and diagnostic checks 16b6866. EF.2E evidence, Release solution and experiment builds, ordinary 176/176 groups, public profiles, Next proofs, concurrency and examples passed. EF.2F verification checks 475 access, 32 advancing, 60 lifetime, 25 palette and 21 dynamic cases per worker plus structural and historical controls. Dashboard rendered locally in Edge. Local commits only.
