# Consolidation.1C-L | Local storage layout and regional queries

17 December 2026 · [Frozen plan](Consolidation.1C-L-plan.md) · [Dashboard](evidence/consolidation.1c-l/index.html) · [Run ChunkLab or reproduce](../scripts/Consolidation1CL/README.md) · [Decision screens](evidence/consolidation.1c-l/screens.csv)

**Prefer L2 as the experimental conventional control for aligned region and material work. Retain L0 and fixed A3.** L2 stores a logical XYZ 4³ brick in one word and groups eight words per octant. This recovered 96.6% of the fresh checker classification gap and left ownership unchanged. Offset masks, short ordered prefixes and some sparse transitions still favor simpler controls. No production change. [1C](Consolidation.1C.md) accepted with its qualifications. Stop for independent review.

## Decision matrix

| Workload | Choice for comparison | Reason |
|---|---|---|
| Aligned 8³ class | Fixed A3 and adaptive L1 or L2 | A3 still leads. All grouped candidates pass both checker gates. |
| Aligned 4³, counts and material masks | L2 | One XYZ word per dense brick. No per-set-bit permutation. |
| Whole, full and singleton class | L0M suffices | Metadata avoids row extraction under valid coverage. |
| Random and coherent points | Retain L0 alongside L2 | No robust overall winner. Random duplicate noise limits equivalence. |
| Offset masks, first presence and dense prefixes | L0 | Row splits and earlier ordered exit. |
| Door and terrain work | Keep A3, compare L2 | L2 gains on several L0 workloads. A3 retains the lower central times. |
| Frequent sparse changes and threshold crossings | L0 or L1 controls | L2 has specific repeatable losses despite equal bytes. |
| Short sparse rays | L0, retain L2 for combined work | Some L2 overhead. L3 shows more consistent losses. |
| Full Morton | Diagnostic | Contiguous 2³ intervals, extra encoding and conversion. No measured need for that extra locality. |

## Evidence and limits

Start **1577a063b485a19e2ed248d07335a1f6d70a4e47**. Four previously noted UIDs were already tracked. Plan d9c6f09, implementation and independent checks 167178b, principal measured **6904dede16ad661133e9fe45134fa9c538079712**, viewer and verification 16d5477, isolated reuse correction **79f0bceff4275c973f0d4b9bb635a4a2c4736d8c**, evidence 5892255.

[Machine](evidence/consolidation.1c-l/timed/machine.json) was a Ryzen 7 7800X3D, 8 cores / 16 threads, Windows 10 Pro 10.0.19045, SDK 11.0.101, .NET 11.0.1. Single-threaded scalar Release, workstation concurrent GC, tiering and tiered PGO off, 10 MHz clock. Same [1B host](../scripts/Consolidation1B/Baseline.cs), reversed and rotated jobs, first action, two warm calls, 10 ms pilot and five ≥15 ms windows in each of three fresh workers per timing family. The first call shares fixture and JIT state. It is not a process startup estimate.

Times below are medians of worker medians, ns unless labeled. Percent screens use paired changes, which can differ from ratios of the displayed medians. Require stable, consistent direction, >10%, >2× applicable maximum duplicate variation, >1 ns or 1 µs for complete work and two ticks per batch. Investigate consistent losses above 5% and noise. Band requires stable paired changes within ±10% and duplicate variation ≤5%. Missing paired controls give descriptive results only. No inferred tails, additive phase totals or joint speedup prediction. [Summary](evidence/consolidation.1c-l/summary.csv) includes cold, CPU, allocation, GC and drift. [Workers](evidence/consolidation.1c-l/workers.csv) and [raw windows](evidence/consolidation.1c-l/timed/) preserve dispersion and reset flags. Process CPU includes resets and has coarse resolution.

| Worker use | Used / cap |
|---|---:|
| Points, regions, masks | 9 / 9 |
| Edits and publication | 3 / 6 |
| Consumers including isolated correction | 6 / 6 |
| Rays | 3 / 3 |
| Memory in opposite orders | 2 / 4 |
| Mapping, preflight and historical regression | 3 / 5 |
| Godot including headless | 2 / 3 |
| Escalation | 0 / 2 |

28 launches, zero process failures or cap exits. Builds, existing tests, binary trials and report generation are separate. Six minutes and 4 GiB per process, 6 GiB for Godot. Polls can miss peaks and do not bound a child process tree. Longest timed worker 30.6 s, maximum timed process peak 276,529,152 B. No statistical retries.

**One invalid measurement family.** The original six ordinary `unchanged` rows including the duplicate shared an owner with the mutating door replay. The revision guard could fall through to remapping. Preserve them in raw data, [baseline](evidence/consolidation.1c-l/baseline.json), summaries and [unfiltered pair data](evidence/consolidation.1c-l/pairs.csv). Exclude them from decisions, dashboard and screens. Only that test was replaced with [dedicated cache hits](evidence/consolidation.1c-l/reuse/) that throw on revision change. The other material reads use pinned views or independent writers. Of 1,266 total rows, six excluded and 26 unstable. Quality lists the latter, including L0 random dense class, boundary points, some oscillations, L2 two-seam fallback and distant coarse gap, ordinary L1 direct bind and L0 distributed direct remap. No conclusions rely on those pairs.

## Exactness

[Verification](../scripts/Consolidation1CL/Verify.cs) exercised 4,096 unique round trips and 4,681 aligned groups per order including L0M, all Morton 2³ intervals, nested XYZ bits and larger contiguity, signed seams and legal extremes, and rejected out-of-domain writes. Mapping checks cover the order permutations. A separate coordinate dictionary verifies logical results. For five variants × three travel modes × eleven transitions, seed 71623, check staged invisibility, published and historical cells, gaps, polarity, counts, masks across seams, class, exact X-fast prefix and unavailable evidence through the stopping row at capacities 0/7/4,096. 3,960 randomized rays checked against analytical intersections in current and held worlds, plus any-hit and budget checks and named local and distant fixtures. No mismatch observed. [Initial checks](evidence/consolidation.1c-l/checks/checks1.jsonl) · [1,260-case preflight](evidence/consolidation.1c-l/preflight/checks1.jsonl).

[Build and clients](evidence/consolidation.1c-l/verify/) passed Release solution, separate Fire, optimized Debug Viewer and 176/176 groups, 11 positive binary trials and the expected CS0122 visibility failures. Original 1C also rebuilt. [Historical 6C](evidence/consolidation.1c-l/history/controls.json) passed 38 checks with identical data excluding telemetry. Godot 4.7.2 Mono produced 16 [captures](evidence/consolidation.1c-l/visual/) including [nested](evidence/consolidation.1c-l/visual/layout-3.png) and [sparse](evidence/consolidation.1c-l/visual/exceptions.png). Headless and rendered state JSON matched byte for byte. This checks replay state only. Dashboard tabs received a script smoke test. Regeneration matched all six report files byte for byte. UTF-16 verification logs were normalized to UTF-8.

## 1–2. Layout versus shortcuts

[Shared writer](../scripts/Consolidation1C/Chunks.cs) keeps 256 signed-key partitions, immutable views, the same scratch, polarity, unknown plane and thresholds. [New paths](../scripts/Consolidation1CL/Layouts.cs) are conditionally linked only into this experiment and ChunkLab. L0 retains the original XYZ row algorithm with shared layout dispatch. L0M adds metadata to linear storage. L1 follows [A3](../tools/Spatial.Viewer/SandboxChunks.cs) exactly for dense placement, word 8 × octant + local Z mod 8 and bit X mod 8 + 8 × (Y mod 8), with adaptive C2 ownership. L2 groups eight XYZ 4³ bricks inside each octant. L3 interleaves XYZ bits from low to high. Each applies its permutation identically to exceptions, known occupancy and unavailable positions. No allocated local hierarchy.

| 8³ class, all octants | A3 | L0 | L0M | L1 | L2 | L3 |
|---|---:|---:|---:|---:|---:|---:|
| Empty | 37.52 | 38.18 | 39.40 | 39.38 | 39.27 | 39.56 |
| Full | 50.15 | 331.75 | 57.21 | 56.99 | 57.12 | 57.61 |
| Single | 48.72 | 329.48 | 58.93 | 59.82 | 60.01 | 60.27 |
| Hole | 49.78 | 340.46 | 59.17 | 59.56 | 60.15 | 60.04 |
| Clustered 64 | 49.05 | 930.21 | 959.92 | 65.03 | 64.78 | 64.33 |
| Distributed 64 | 50.30 | 949.37 | 978.86 | 65.05 | 64.52 | 64.57 |
| 255 | 49.99 | 1116.90 | 1115.79 | 65.45 | 64.94 | 65.73 |
| 256 | 50.74 | 262.19 | 309.44 | 57.86 | 58.01 | 58.63 |
| Checker | 50.92 | 260.48 | 309.21 | 57.76 | 58.04 | 58.60 |
| Checker with one gap | 51.54 | 246.30 | 281.12 | 59.91 | 59.83 | 60.04 |

**1. Physical arrangement.** The checker gap was 209.56 ns. Grouping plus its reader saved 202.44 ns for L2. L0M alone lost 18.5% on checker and did not solve distributed sparse work. The repeated 64-row cost is avoidable. The experiment cannot assign a unique fraction to bit placement alone. Reader algorithms, dispatch and validation differ.

**2. Metadata.** On unchanged linear storage the singleton saved 270.55 ns, full saved 274.54 ns and the hole saved 281.29 ns. Whole 16³ checker classification dropped from 920.43 to 60.55 ns. The row fallback in L0M includes general stride and optional counter checks. Its regression is not a pure price for a branch. L2all, the full-range diagnostic, took 40.31 ns checker and 51.17 ns distributed. It calls Inspect directly and bypasses outer class dispatch and a repeated alignment check. Treat only its work counts as evidence about early termination. Its timing cannot establish that disabling shortcuts is faster.

## 3–8. Addressing, classification and ordering

**3. Complete points.** Random 1,024-probe L0/L1/L2/L3 were 18.65/17.47/17.48/17.75 vs Lean A1 23.16 and A3 19.11. L1 was nominally fastest. L2 paired change was +0.10% with −7.66 to +0.31% range. L0 duplicate deviation 5.17% prevents a random equivalence claim. Coherent 17.75/17.70/17.77/18.14 passed the band against L0 for all grouped layouts. L2 also passed X/Y/Z, reverse, stationary, stencil, walk, mixed chunks and within-brick. No consistent directional loss for L2. The sparse L2 median of 33.85 vs 37.95 hides a paired −1.7% and fails the all-worker band. No general point winner.

**4. Aligned class.** Recovery = (L0 − candidate) / (L0 − A3). Both checker gates pass independently with stable controls and screened savings.

| Layout | Central recovery | Paired recovery | Paired time relative to A3 | Distributed saving range |
|---|---:|---:|---:|---:|
| L1 | 96.7% | 96.28–96.74% | 112.93–115.74% | 92.64–93.22% |
| L2 | 96.6% | 96.02–96.60% | 113.99–115.57% | 92.60–93.23% |
| L3 | 96.3% | 95.87–96.33% | 114.59–117.44% | 92.65–93.22% |

A3 leads 8³. L1's small checker lead among adaptive readers is descriptive. Checker 4³ L0/L1/L2/L3 101.42/119.21/61.05/61.58, distributed 266.19/278.66/69.34/69.14. Mixed unknown at the first cell favors immediate row rejection, 56.63 vs L2 59.88. Checker count via eight masks 969.53 vs L2 313.02. The one-slot presence probe rises 54.23 → 141.73 and the 16-slot prefix 79.49 → 165.17. Ordered reconstruction prepares tiles before emitting X-fast rows, even when the caller stops early. Full checker copy 532.10 → 550.80, distributed 981.63 → 408.65. The new path reserves 1 KiB of stack tiles. It does not allocate a managed output array per call.

**5. Unaligned and boundary.** L0 wins direct offset masks, 141.48 vs L2 1179.83. Crossing one/two/three seams 591/529/491 vs 958/842/791. L0 splits rows while grouped paths fall back to 64 points. This is an algorithm gap. Arbitrary boxes use the same point scan, e.g. offset 8³ 9.04 vs 9.08 µs and three seams 5.30 vs 5.50 µs. L1 had the lowest central offset 8³ at 8.99 µs. Thin, column, slab and 2³ scans show no compelling universal advantage. There is no specialized Morton 2³ reader here.

**6. Sparse search.** All three pass ≥75% reduction. L2 remains 14.22 ns above A3 distributed. Across eight octants L0 made 512 row searches with an estimated 3,647 index probes, L2all 16 searches / 97 probes, L2 eight / 57. One lower bound and an in-range test suffice when exceptions cannot fill the region. Otherwise count between two bounds and apply polarity. A singleton uses its decoded coordinate. Unknown overrides mixed. Across mixed checker octants L2 read 57 coverage and seven occupancy words vs L0 449 of each. All-known checker needed eight occupancy reads total vs 64 for L2all and 512 row reads for L0. [Diagnostic traces](evidence/consolidation.1c-l/timed/regions1.jsonl) replay linear binary search and count logical accesses, without hardware branch or cache instrumentation.

**7. Morton.** Encoding alone costs 0.71/1.43/1.99/2.74 ns in L0–L3 order. A 16-entry expansion table costs 2.03 ns for Morton. Preindexed dense reads are about 2.73 ns each. L3's extra contiguity did not pay for XYZ conversion, prefix and ray losses here. The table was only an encoding test.

**8. Compromise.** L2 groups both useful aligned sizes, keeps external XYZ masks and eliminates most regional searches. Prefer it for aligned experiments with L0 retained for short and offset work. A single general default is unjustified.

## 9–11. Logical output and consumers

**9. Direct masks pass.** [Acquisition](../scripts/Consolidation1CL/Operations.cs) uses occupied plus gap words, known = complement of gaps. Both use bit x + 4y + 16z. Conversion of internal Morton masks is included. A1 internal access is a diagnostic limited to compatible aligned inputs, with no partial unknown brick. A0 is Compact. A3 has no matching direct brick operation.

| Checker mask, ns | 64 points | Class then read | Ordered copy | Direct |
|---|---:|---:|---:|---:|
| A0 | 2396 | 2755 | 207.65 | — |
| A1 | 1471 | 1787 | — | 65.71 |
| A3 | 1253 | — | — | — |
| L0 | 1181 | 1267 | 184.39 | 139.94 |
| L1 | 1186 | 1284 | 237.50 | 116.09 |
| L2 | 1202 | 1242 | 173.88 | 57.18 |
| L3 | 1181 | 1235 | 209.68 | 92.29 |

L2 saves a screened 59.1% vs L0 direct, 69.0% vs L0 copy and 67.1% vs its own copy. Distributed direct 309.09 → 63.77, mixed coverage 144.27 → 57.14, hole 156.65 → 58.08. These results justify an optional aligned logical operation for future comparison. No new public API.

**10. Thermal material acquisition passes for the adapter.** [Consumer](../scripts/Consolidation1CL/Integration.cs) mirrors [RoomHeat](../src/Spatial.Thermal/RoomHeat.cs) on 256 physical roots. Check each initial mask against the independent seed and direct/copy results and remaps against point reads. Class path consumes the results, direct/copy initial mapping fills preallocated storage. A3 uses points throughout its acquisition column. These compare geometry costs. The concrete solver view precludes substituting this reader directly without integration changes. No claim for reconciliation, energy transport or whole solver latency.

| Complete operation, µs | A0 | A3 | L0 | L1 | L2 | L3 |
|---|---:|---:|---:|---:|---:|---:|
| Ordinary initial class or A3 points | 296.89 | 310.39 | 154.64 | 156.16 | 142.73 | 140.97 |
| Ordinary copy | 29.07 | — | 33.20 | 47.66 | 31.14 | 33.78 |
| Ordinary direct | — | — | 31.53 | unstable | 9.41 | 11.95 |
| Resident direct | — | — | 31.41 | 24.99 | 9.60 | 12.02 |
| Single edit through direct remap | — | — | 31.12 | 24.95 | 9.74 | 12.37 |
| Brick edit through direct remap | — | — | 33.63 | 27.39 | 12.18 | 14.86 |
| Distributed edit through direct remap | — | — | unstable | 26.13 | 10.91 | 13.55 |
| Ordinary doors and surfaces | 133.44 | 108.10 | 129.46 | 120.99 | 117.51 | 119.19 |
| Resident doors and surfaces | 135.64 | 108.66 | 131.62 | 122.21 | 119.68 | 120.82 |
| Expanded discovery replay | 243.14 | 192.34 | 330.45 | 252.66 | 252.11 | 252.87 |

The class-only L2 improvement stayed inside the band. Direct mapping saved 70.0% ordinary and 69.4% resident vs L0 direct, 93.9% and 93.7% vs L0 class. Ordinary direct allocated 0 B per repeated bind after buffer setup. Cell and brick remaps saved 68.8% and 63.9% respectively. L2 class remaps took 141.43/145.08/148.33 µs for cell/brick/distributed changes. Remaps consume all masks without constructing a new solver state. Dedicated unchanged acquisition checks the revision and reads one cached word, 30.26 ns L0 vs 30.56 L2, zero measured allocation. No repeated geometry or copying of 256 cached masks on hits.

**11. Terrain is qualified.** Same ordered 1,086 faces and door proof checks on seeds of 41,305 and 227,166 cells. Ordinary L2 saved 9.2% within the band, resident 10.3% passed, expanded disjoint discovery 23.7% passed. A3 still leads. The latter replay includes demand reconciliation, edits, class and ray proof with matched score 292 and separate lane checks, excluding full meshing. Ordinary door pairs allocated 6,128 B across the adaptive layouts. Interior, render seam, neighboring and dense edit through two surface extractions took 32.62/32.61/32.82/12.05 µs L0 and 28.38/28.37/28.79/9.73 µs L2, screened savings 12.2–19.1%. Changed interior L2 required 14 classifications, two enumerations and 576 points, dense 14/1/64, with identical faces across models. [Surface diagnostics](evidence/consolidation.1c-l/timed/consumers1.jsonl) include occupancy and surface ticks outside the timed loops. Terrain uses existing surface calls, without a synthetic mask phase, GPU upload, rendering or an additional wind/smoke trial.

## 12–14. Traversal, publication and ownership

**12. Rays.** [Matched traversal](../scripts/Consolidation1CL/RayCases.cs) retains direct, clipping and optional coarse skipping. Checker X 124.70 → 124.91 ns L0 to L2, horizontal diagonal 192.31 → 201.24 and three-axis 146.71 → 149.35. Sparse isolated X 353.15 → 366.39, diagonal 267.66 → 279.32, three-axis 281.11 → 294.87 and oblique 282.61 → 292.59. Tunnel X 345.13 → 361.67. L2 passed the band on these. Random sparse 496.39 → 529.29, paired +6.7% within band with inconsistent direction. Random unknown +4.3% with excess noise. Repeated L3 losses include ±axes, isolated diagonal +6.0%, checker diagonal +7.6% and tunnel +8.2%. Per-cell indexing accumulates on long local walks. No acceleration redesign. At 1,048,576 outside, L2 direct 653.37 µs vs clipped 130.69 ns. Anchored 4,096 gap 2.87 µs direct vs 1.04 µs coarse. Distant L2 coarse gap unstable. Preserve [off-ray controls](Consolidation.1C-Traversal.md).

**13. Writer.** [Independent phase owners](../scripts/Consolidation1CL/Edits.cs) at 256 sites show L0/L2 stage 79.62/79.46 ns (576 B), publish 256.67/239.12 (2,504 B), acquire 29.87/29.69 (0 B). Isolated phases lack duplicate controls. Freeze includes sorted conversion and publication. No separately instrumented conversion-only elapsed estimate. Single edit-to-visible with 0/1/2/4/8 prior readers L0 314/331/330/332/332 ns vs L2 308/331/328/325/330. Endpoints passed equivalence. L2 brick/octant/seam batches 1.87/1.91/2.05 µs, spread 9.95 µs, build 25.94 µs, repeated 1.85 µs and cancelled 1.79 µs passed the band. Stream inconclusive. [Copy records](evidence/consolidation.1c-l/timed/edits1.jsonl) retain descriptor movement, frozen and copied bytes, and transitions.

Specific losses prevent general adoption. At 128↔129 occupied L0 506.06 vs L2 556.37 ns (+9.9%, both 3,348 B). At 3,840↔3,841, dense ↔ 255 holes, 474.75 vs 535.46 ns (+12.8%, range +12.79–14.39%, noise 2.69%, both 3,332 B). L3 lost 13.8% on this transition and 5.2% building roots. The same XYZ prefix has different physical word runs. For example the top Z plane of holes touches four linear words and 16 nested words. Thaw expands a sorted list and freeze scans the scratch in physical order. This is a plausible source of the difference, without proof of causation. At 255↔256, paired L2 +4.3% was below noise, 254 unstable. Isolated promotion 477 → 592 ns across all three pairs warrants caution even without a duplicate. Demotion 503 → 489 ns. No threshold tuning.

**14. Staging.** [Memory](../scripts/Consolidation1CL/Memory.cs) uses independent [forward](evidence/consolidation.1c-l/memory/memory1.jsonl) and [reverse](evidence/consolidation.1c-l/memory/memory2.jsonl) workers with collections outside timing. All four layouts match at 4,096 isolated sites. 775,184 B complete, 404,488 reader alone, 3,753,504 construction traffic, 6,142 directory slots with 24 B block descriptors, inline singletons, no payload arrays. This preserves the [1C](Consolidation.1C-Storage.md) advantage over historical A3 3,036,112 B, while historical Lean was smaller. Single-chunk live bytes 2,880 singleton or hole, 3,032 distributed 64, 3,416 at both 255 and 256 and checker, 3,952 mixed including 512 B extra coverage payload. The first mixed case in each process carried an extra 80 B (4,032 B total), following order from L0 to L3. No repeatable layout-specific increase above 5%. Managed array alignment still erases nominal savings above 252 exceptions. Retiring 0/1/2/4/8 old readers released 0/12,112/14,288/18,640/27,344 B in the L0 forward trial. Process peak about 35 MiB in the memory workers includes runtime and diagnostic temporaries. No exact instantaneous scratch high-water claim.

The isolated writer without the 48 B adapter measured 775,136 B after bulk, empty publish, one completed edit and 129 more ordinary publications. A pending edit raised it to 775,712 B. Only on an idle diagnostic owner, trimming 8,419 slots to three yielded 404,832 B, releasing **370,304 B**. That explains all but 392 B of the 370,696 B complete writer-side difference, including adapter and residual capacity. Do not infer the same saving after regrowth. Keep separate bulk builders, bounded reusable writers and retiring excess capacity as future comparisons only.

## 15–17. Disposition

**15. Reuse candidates.** Carry signed identity, immutable partition sharing, coverage precedence, polarity, singletons, arithmetic aligned words, optional clipping and the independent truth, ray proof and ordered-output tests into the [microvoxel proposal](MICROVOXEL_FIRST_ARCHITECTURE.md). Keep independent implementations and data ownership. L2 is a conventional comparison.

**16. Simpler alternatives.** Use count and singleton metadata first, consider a single validation boundary, direct presence without ordered materialization, lazy ordered prefixes, row decomposition at seams and staging retirement after bulk. Compare optional sparse brick masks to sorted cell exceptions on clustered and distributed occupancy. These remain proposals. [External context](EXTERNAL_BENCHMARKING.md) is also deferred.

**17. Progression.** No concrete correctness or measurement blocker prevents designing independent Path C. Unknowns above limit selection and performance claims. No new intermediate campaign, staging policy, production contract or solver change. Proposed next after review and authorization is **Consolidation.1D — Independent Microvoxel-First Architecture**.
