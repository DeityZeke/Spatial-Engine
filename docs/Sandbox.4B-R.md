# Sandbox.4B-R — Structural ray refinement and replication

2026-12-15 · Complete for review · [Frozen plan](Sandbox.4B-R-plan.md) · [Open the lab](Refinement-QuickStart.md) · [Evidence](evidence/sandbox.4b-r/)

[Repeated-obstacle supplement](Sandbox.4B-R-repeat.md) adds checked counters and a bounded clearing test after this checkpoint. The original measurements below remain unchanged.

**The single-branch prediction held at every tested depth.** Seven wide refinements delivered 106 active footprints before one terminal obstruction. Binary reached exactly the same .9765625 mm detail with 43. Median traversal across the three principal round medians was 9.93 µs wide and 3.86 µs binary. At that resolution uniform coverage would require 268,435,456 columns. That uniform number is analytical.

Keep the binary environmental control and Compact storage. Structural evidence supports proceeding to a separately authorized procedural scaling study. It does not establish environmental accuracy, millimetre-scale simulation cost or a universal subdivision policy.

![Actual two-branch playback](evidence/sandbox.4b-r/branch.png)

## Structural contract and independent checks

[Traversal](../fixtures/Refinement/Footprints.cs) · [Geometry generator](../fixtures/Refinement/Scenarios.cs) · [Oracle](../examples/Spatial.Refinement.Sample/Checks.cs) · [All cases](evidence/sandbox.4b-r/cases.json) · [Summary](evidence/sandbox.4b-r/structural.csv)

The fixture layer uses the public [R1.8](R1.8.md) Compact observation, including its existing Wide64 backing. As in [WSVT](WSVT.0.md), logical traversal width is independent of storage width. Count inactive descriptors separately from coverage, consistent with the [AHFF routing comparison](AHFF.2A.md). No Spatial.Core, wind solver or environmental default changed. Primary trials exclude redirection, anticipation, mixing, recovery, integration, smoothing and display.

- A ray is an infinitesimal line. A finite beam owns a half-open transverse square. Its area determines the quantity at unit incident density. An incoming boundary cell may own several physical entry faces. A parent retained as an index has zero active coverage. A terminal blocked or unknown leaf keeps area but stops advancing.
- Each root is 16 m across. N=2ᴰ finest units per axis, finest spacing 16/N m. U and V start at −2N and +N. V is Y. U is X for Z travel and Z for X travel. K advances from zero. Signed longitudinal cells are K−N for positive travel or N−1−K for negative. Compass east is +X, south +Z. The +X transverse display is mirrored relative to WindBox's local X. Coverage uses integer counts up to 2⁴⁸, with exact dyadic areas.
- F creates N² unit columns. B and W start with one footprint. One volume visit uses one classification or one fine read. A clear cube advances its coverage by its side without visiting descendants. Mixed evidence creates f² owners and up to f³ volume tests for f=2 or 4. Reuse ownership across longitudinal slices. Stop fully closed projections. An unavailable fine point remains unknown. An exhausted proof budget withdraws the affected active area as unresolved. Capacity exhaustion throws before issuing a result. Cardinal runs cast zero geometric rays.
- The oracle intersects the original authored boxes in depth order independently at every practical finest column through N=256. At deeper point fixtures it checks rectangle bounds, pairwise disjointness, terminal points and exact totals. Audited splits replace the specific parent with its children. An independently updated owner set checks each event. Reversed and permuted sibling visits agreed on final states, geometry calls and spatial partition. Peak concurrency can depend on order.
- The [existing splitter](../src/Spatial.Flow/WindSweep.cs) uses one-cell halos and 8 m initial tiles. Four separate [control checks](evidence/sandbox.4b-r/headless.json) fed the same projected halos to B. After accounting for its extra 16→8 m split, outlet partitions agreed in count at 13, 31, 40 and 16. This validates the binary count convention only. Environmental equivalence and equal-velocity merging require more evidence.

Each B/W JSON trace is named by case and factor. Child identifiers span FirstChild through FirstChild+Children−1. U, V, K, Side and Area use finest units. Counters are cumulative. Pass counts are volume proofs, distinct from homogeneous child counts. Exit marks the end of the bounded trial even if all coverage terminated early. PeakBytes counts initialized record payload. The array reserves more space. F retains per-case counters and exhaustive validation without recording every fine read. The final report export retains integer areas and 17 significant digits for square metres. The original default CSV formatting rounded ten deep rows. The report script now verifies both representations after reading the export back.

## R1 · Empty distance

One incoming square exited as one square over every tested distance and cardinal sign. No child generation, no terminals and 256 m² transmitted. Each 16 m root needed one classification. There was no cross-root shortcut.

| Roots / calls | Distance | B wall / CPU ns | W wall / CPU ns |
|---:|---:|---:|---:|
| 1 | 16 m | 39 / 41 | 33 / 33 |
| 4 | 64 m | 61 / 61 | 69 / 69 |
| 16 | 256 m | 205 / 205 | 203 / 203 |
| 64 | 1,024 m | 966 / 965 | 752 / 751 |
| 256 | 4,096 m | 6,130 / 6,123 | 2,896 / 2,894 |

[Original batches](evidence/sandbox.4b-r/distance.csv) were too short for the OS CPU clock, sometimes reporting zero. The table uses a [separate diagnostic](evidence/sandbox.4b-r/diagnostic.json) of ≥.5 s per case. Both traverse identical empty code paths. The large long-distance variation, including the B 256 result, cannot establish a width advantage. The robust result is one volume proof per root even with constant beam count.

## R2 · One continuing branch

[All splits by level](evidence/sandbox.4b-r/levels.csv) · [Seven-level W](evidence/sandbox.4b-r/single-7-4.json) · [Equivalent B](evidence/sandbox.4b-r/single-7-2.json) · [Twelve-level W](evidence/sandbox.4b-r/single-12-4.json)

The first root is empty. A single point in the next root drives discovery, with no route supplied to the walker. A complete W subdivision retires one parent and creates sixteen equal projected children. Fifteen are clear. One continues or terminates. B creates four each time. At matched spacing r W splits require 2r B splits. The preterminal predictions are 1+15r and 1+6r respectively. All observed values below matched. Subtract one for the outgoing count when r>0.

| W levels | Minimum side in m | W leaves | B leaves | Uniform columns |
|---:|---:|---:|---:|---:|
| 0 | 16 | 1 | 1 | 1 |
| 1 | 4 | 16 | 7 | 16 |
| 2 | 1 | 31 | 13 | 256 |
| 3 | .25 | 46 | 19 | 4,096 |
| 4 | .0625 | 61 | 25 | 65,536 |
| 5 | .015625 | 76 | 31 | 1,048,576 |
| 6 | .00390625 | 91 | 37 | 16,777,216 |
| 7 | .0009765625 | 106 | 43 | 268,435,456 |
| 8 | .000244140625 | 121 | 49 | 4,294,967,296 |
| 10 | 16 / 2²⁰ | 151 | 61 | 2⁴⁰ |
| 12 | 16 / 2²⁴ | 181 | 73 | 2⁴⁸ |

Zero is the clear inlet. F executed through 4,096 columns. Larger uniform rows are arithmetic only. At level seven, W generated 113 records including seven inactive parents, made 386 classifications and 61 fine reads, and transmitted 105 leaves. B generated 57 including fourteen parents, with 106 classifications and seven reads. At twelve levels W materialized 193 records and made 767 visits. B materialized 97 and visited 193. No dense equivalent was allocated.

![Depth versus leaf population](evidence/sandbox.4b-r/depth.svg)

## R3 · Branching and ownership

For every event, active = incoming + Σ(children−1) − currently terminal leaves − Σ(merged children−1). Generated descriptors include inactive parents. The final partition equals active plus terminal. DFS may already have closed one branch before another splits, so peak simultaneous beams can be lower than the partition size.

| Arrangement | B / W splits | B / W final partition | B / W peak active | B / W visits |
|---|---:|---:|---:|---:|
| Single | 6 / 3 | 19 / 46 | 19 / 46 | 49 / 191 |
| Second after two W levels, N=256 | 10 / 5 | 31 / 76 | 30 / 75 | 80 / 316 |
| Branches at separated depths | 14 / 6 | 43 / 91 | 40 / 88 | 110 / 374 |
| Four clustered | 18 / 9 | 55 / 136 | 52 / 133 | 142 / 566 |
| Four scattered | 21 / 9 | 64 / 136 | 61 / 133 | 166 / 566 |
| Sixteen sibling branches | 69 / 33 | 208 / 496 | 193 / 481 | 538 / 2,066 |
| Shallow broad | 5 / 1 | 16 / 16 | 10 / 16 | 34 / 42 |

Except where indicated N=64. Clustering shares binary prefixes. The clustered and scattered pairs require equal W work counts and 2,900 bytes initialized each. B used 1,460 and 1,700 bytes respectively. Unrelated branches remained coarse. The broad case covers half the inlet with eight aligned cubes. Logical distance, projected distribution and depth each matter. Counting occupied cells alone misses the difference.

![Branch splits](evidence/sandbox.4b-r/branches.svg)

## R4 · Entry geometry

[Face words and exact rays](evidence/sandbox.4b-r/directions.json) · [Structural reference](../fixtures/Refinement/Entry.cs) · [Southeast capture](evidence/sandbox.4b-r/southeast.png)

For n=2,4,8,16 and all 26 nonzero signed lattice directions, enumerate boundary cells whose predecessor is outside. For a active axes this yields n³−(n−1)ᵃ n³⁻ᵃ. One, two and three axes give n², 2n²−n and 3n²−3n+1. Compact's Morton ordering puts X at bits 0 and 3, Y at 1 and 4, Z at 2 and 5. No reusable public face words were exposed. Build six words once, keep each component and popcount their union. Independent per-cell tests cover signs, reversal, axis permutations, edges and corners.

| 4 m cube | Unique cells | Unit face patches | Face-center lines | Projected area |
|---|---:|---:|---:|---:|
| Cardinal | 16 | 16 | 16 | 16 m² |
| Horizontal diagonal | 28 | 32 | 32 | 16√2 m² |
| Three-axis | 37 | 48 | 48 | 16√3 m² |

Southeast enters north and west. Four cells own two patches each. Each patch contributes 1/√2 m². Summing independently agrees with L²Σ|dᵢ| for normalized d. One three-word entry descriptor suffices to describe the inlet. The diagonal diagnostic materializes no downstream beam tree. It traced one representative line per face patch, 864 forward lines across all 26 directions, with separate reversal and blocker checks. These lines do not prove the finite interior clear.

Half-unit integer coordinates permit exact face-center exits. Advance tied axes together with forward half-open ownership and guard incident side cells against solid corner passage. A southeast patch on the west face covering one metre of Y and Z in [.5,2) shifts to [1.5,3) at X=1. Intersecting unit patches gives widths 0, .5, 1, 0 m, hence two nonempty pieces with projected area 1.5/√2 m² in total. A partial footprint needs clipping, orientation and weight, with no fixed 28-record requirement. General oblique polygon clipping, perturbed directions and diagonal environmental propagation remain untested.

## R5 · Termination

At N=16, [the case table](evidence/sandbox.4b-r/structural.csv) records identical area partitions across all four cardinal orientations, F, B and W. Incoming area is 256 m². Clipped area is zero by construction.

| Fixture | Transmitted m² | Blocked m² | Unresolved m² |
|---|---:|---:|---:|
| Clear | 256 | 0 | 0 |
| Full child | 240 | 16 | 0 |
| Single terminal or three aligned blockers | 255 | 1 | 0 |
| Partial screen | 128 | 128 | 0 |
| Full root with hidden point or thin wall | 0 | 256 | 0 |
| One-cell opening | 1 | 255 | 0 |
| Missing brick and point | 239 | 1 | 16 |
| Exhausted classification budget, B and W | 0 | 0 | 256 |

A fully blocking second root prevented a third-root query. The aligned blockers never repeated the first blocked fine read. A mixed ancestor spanning other live columns can still require work around a hidden obstacle. W made 187 visits there versus 127 on the single fixture. This distinguishes proven termination from an assumed whole-volume shortcut.

## R6 · Removal

[Reverse edits](evidence/sandbox.4b-r/reversal.json) · [B collapse](evidence/sandbox.4b-r/merge-2.json) · [W collapse](evidence/sandbox.4b-r/merge-4.json)

At D=14 the three-point fixture required 30 B or 14 W splits. Removing edits in reverse and reconstructing yielded 27→14→0 and 13→7→0. Each result matched the saved earlier partition. Both the old clear and occupied observations remained valid. The separate collapse path classifies both fresh roots before restoring closed leaves and reactivating parents bottom-up on the old topology. It performed 30 or 14 actual merges and returned one operational record. Generated counters remained 121 and 225. The fixed arena retained capacity. Neither layout accumulated operational records over 32 cycles each.

A separate single-point diagnostic timed the two fresh proofs plus restoration and collapse at 214 ns for 14 B merges and 125 ns for seven W merges. These short measurements include timer overhead. No claim of a merge speedup, partial incremental editing or reuse across arbitrary changes follows.

## Timing and resource evidence

[Per-round measurements and normalizations](evidence/sandbox.4b-r/timing.csv) · [Matched decisions](evidence/sandbox.4b-r/verdicts.csv) · [Round 1](evidence/sandbox.4b-r/round1.json) · [Round 2](evidence/sandbox.4b-r/round2.json) · [Round 3](evidence/sandbox.4b-r/round3.json)

Windows, Ryzen 7 7800X3D, .NET 11 Release. Three independent processes, 18 series each with rotated order, duplicate B, cold call, pilot and representative warmup. All stabilized in 1.50–2.54 s inside the 8 s cap. Eight ≥.25 s windows each. Measurements include occupancy queries, traversal, and writing into reusable record storage. They exclude fixture construction, array provisioning, oracle checks, event recording and rendering. Cold calls include first-use effects within each host. Neither first-call time nor cross-case ordering is a reliable layout comparison.

| Case | B wall µs | W wall µs | B CPU µs | W CPU µs | Gate | Result |
|---|---:|---:|---:|---:|---:|---|
| Single, N=64 | 1.61–1.71 | 3.86–4.31 | 1.61–1.71 | 3.80–4.29 | 10% | B |
| Clustered, N=64 | 5.65–6.34 | 12.35–13.55 | 5.59–6.31 | 12.16–13.35 | 10% | B |
| Scattered, N=64 | 6.43–7.32 | 13.64–14.81 | 6.41–7.26 | 13.46–14.65 | 10% | B |
| Single, N=16,384 | 3.67–4.03 | 8.83–10.14 | 3.64–4.00 | 8.76–9.98 | 13.43% | B |
| Broad, N=16 | 1.58–2.01 | 1.37–1.80 | 1.57–2.00 | 1.37–1.80 | 10% | Inconclusive |

Ranges of three round medians for the primary series. The gate uses the worst duplicate difference per case and the less favorable B time for the claimed winner in every round. Duplicate noise ranged from 1.53% to 6.72%. Broad W gains were 7.63%, 12.83% and 10.65%. Only two exceeded 10%. All B/W series stayed inside the drift gate. F at N=64 used 4,096 columns and 524,225 fine reads for the single point, taking 8.98–9.24 **ms**. Scattered F took 9.01–9.73 ms. Clustered F took 9.17–12.50 ms and round two drifted −44.5%. Preserve this unresolved transition. F timing is descriptive only.

![Matched elapsed cost](evidence/sandbox.4b-r/time.svg)

The [address replay](evidence/sandbox.4b-r/diagnostic.json) retained the same query sequence while omitting topology updates. For the deep single point it took 2.75 of 3.73 µs B and 5.87 of 9.48 µs W in that diagnostic. Across cases the separate query loop cost about 58–84% of the corresponding traversal. This suggests substantial geometry cost. Different loops, address storage and cache state prevent exclusive time attribution. Public Classify does not expose directory or internal node visits. Only one backing was tested.

Each initialized record uses 20 bytes. At seven levels B used 1,140 bytes and W 2,260 bytes, or 26.51 and 21.32 initialized bytes per peak active owner including parent overhead. The fixed 16,384-record arena reserved 327,680 bytes in both. F used 81,920 initialized bytes at N=64. These are payload counts, excluding object headers, call stack, immutable geometry and logs. No managed allocation or GC pauses were observed inside sustained windows. No process-wide peak claim. The experiment bounded arena sizes, traces and dense verification cases under the planned 256 MiB experimental budget.

In deep round one, traversal cost divided by splits was 276 ns B and 1,448 ns W. Cost divided by partition leaves was 90 and 96 ns respectively. Per-level cost equals per-split cost for the single path. The timing table distinguishes per stopped leaf, per leaf including open coverage, per level and per visit. These are ratios of inclusive work. The smaller W level count failed to offset more sibling and longitudinal queries on isolated detail.

## Decisions

| Question | Finding |
|---|---|
| 1. Empty beam unsplit? | **Supported** over 1–256 roots in all four signs tested. Cost grows with root visits. |
| 2. Wide 1+15r? | **Supported** through r=12 at all scheduled depths. |
| 3. Binary 1+3r? | **Supported** through 24 binary levels. |
| 4. Additional branches local? | **Supported** on the tested arrangements. Refinement followed mixed projections. |
| 5. Complete ownership accounting? | **Supported** including inactive parent descriptors, terminal area and explicit net merge retirement. |
| 6. Directional counts correct? | **Supported** for 104 size/direction combinations and signed 4³ masks. |
| 7. Diagonal requirements? | **Supported** for exact equal-component lines, ties and the partial-patch example. Clip oriented footprints and weight projected contributions. General finite-area diagonal traversal remains open. |
| 8. Removal restores coarse coverage? | **Supported** by fresh reconstruction and separately by fully clear collapse. Partial incremental merge remains untested. |
| 9. What scales? | Empty distance costs one proof per root. Mixed volume visits, occupied projection, prefixes and sibling fan-out drive refinement. Depth alone is insufficient. |
| 10. Which policy? | **B** won localized, clustered and scattered comparisons. Broad W remains **inconclusive**. |
| 11. Logical versus materialized? | At seven W levels, 268,435,456 potential columns versus 113 initialized records, about 2.38 million to one. All 106 leaf footprints were explicit. Implicit sibling savings are unmeasured. |
| 12. Transfer to wind? | Reuse ownership, clear-proof skipping, orientation checks and work accounting. Wind additionally needs side interactions, state continuity and contribution ledgers. |
| 13. Foundational change? | **Unsupported.** Keep Compact and current defaults. A mixed path with b binary and w wide single-branch splits would yield 1+3b+15w leaves at b+2w bits before termination. No runtime result for this policy. |
| 14. Ready for procedural scaling? | **Yes for planning**, with authorization required. Keep structural and environmental results separate. No scaling run here. |

## Reproduction and verification

Start `2ea281b230a6e06a6f13d1b487573aa417ad64a1`. Plan `a4d457845b0e0f8e88ea236484188a5f3e01dd5f`. Tested implementation `194a3c66ffc55a76fcfe0629ee91ef12491fa248`. The commit adding this report is the evidence tip. Retrieve it with `git log -1 --diff-filter=A --format=%H -- docs/Sandbox.4B-R.md`.

From the repository root with a fresh output directory, .NET 11 and Godot 4.7.2 Mono, run the following in PowerShell. Run the reporting script alone without parameters to regenerate the archived tables and plots.

```powershell
./scripts/Run-Sandbox4BR.ps1 -Output artifacts/replay-4br
./scripts/Report-Sandbox4BR.ps1 -Directory artifacts/replay-4br
```

- [Structural checks](evidence/sandbox.4b-r/structural.txt) passed 5,297,556 assertions across 190 tabulated traversals plus directional, reversal and guard checks. [Release solution](evidence/sandbox.4b-r/build.txt) and [optimized Debug viewer](evidence/sandbox.4b-r/viewer.txt) passed. The final [headless](evidence/sandbox.4b-r/headless.json) and [rendered](evidence/sandbox.4b-r/rendered.json) records are byte-identical.
- [Regression log](evidence/sandbox.4b-r/regression.txt) includes 176/176 Release groups, independent occupancy, wind, active-flow, responsive and thermal readers, Sandbox.2 and expanded checks. 4A passed 4,300,438 checks, 4B passed 2,132,448, 4B-D passed 4,515,650 plus 5,538 attribution checks. All three prior rendered JSON hashes matched. Reproduce with the Verify phases of Run-Sandbox4A, Run-Sandbox4B and Run-Sandbox4BD, the Diagnostics phase of Run-Sandbox4BD, Check-Sandbox2 and Check-Thermal in scripts.
- **Workers** used three independent Release timing processes and one separate targeted Release diagnostic for CPU resolution, query replay and collapse. Four new rendered lab launches including verification. The initial intended headless invocation rendered because PowerShell expanded a scalar flag incorrectly. The runner now passes a string array. The subsequent three matched pairs include a final run on the tested commit. Existing regression and build checks are separate. Principal timings preceded the extra diagnostics, assertions and viewer verification. The measured traversal was unchanged. No noisy observations were replaced.
- [Interactive guide](Refinement-QuickStart.md) · [Clear](evidence/sandbox.4b-r/empty.png) · [Split](evidence/sandbox.4b-r/split.png) · [Nested](evidence/sandbox.4b-r/nested.png) · [Branch](evidence/sandbox.4b-r/branch.png) · [Unknown](evidence/sandbox.4b-r/unknown.png) · [Collapsed](evidence/sandbox.4b-r/collapse.png) · [Binary](evidence/sandbox.4b-r/binary.png) · [Southeast](evidence/sandbox.4b-r/southeast.png)

Stop at 4B-R. The [remaining proposal](ADAPTIVE_DOWNSTREAM_WIND.md#sandbox4b-s--procedural-obstacle-and-resolution-scaling-deferred) is deferred.
