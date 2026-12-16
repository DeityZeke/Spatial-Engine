# Sandbox.4B-G0 — Can a captured wind web replace a field?

| Fixture | Raw events | Vertices | Edges | Topology bytes | Complete graph memory | Condensed-field memory | Dense memory |
|---|---:|---:|---:|---:|---:|---:|---:|
| **Original +X E16** | **134,660** | **33,220** | **74,908** | **573,860** | **1,716,344** | **804,280** | **2,128,616** |
| Original +X E3 | 58,756 | 12,566 | 17,159 | 161,191 | 710,640 | 470,632 | 2,128,616 |
| Empty 8 × 8 × 64 | 66 | 2 | 1 | 17 | 4,464 | 4,968 | 69,176 |
| Open wall | 8,606 | 2,425 | 5,760 | 43,350 | 136,320 | 54,248 | 99,608 |
| Three posts | 10,058 | 4,044 | 7,076 | 59,644 | 189,888 | 68,840 | 201,080 |
| Restricted checker | 14,700 | 5,464 | 12,980 | 97,684 | 309,504 | 119,952 | 135,520 |
| Sparse forest | 129,502 | 40,645 | 98,938 | 738,560 | 2,133,808 | 806,336 | 2,111,520 |
| Dense forest | 290,786 | 81,877 | 215,107 | 2,427,225 | 5,407,136 | 1,461,344 | 2,115,360 |
| Tall forest | 1,113,571 | 304,939 | 831,411 | 9,312,333 | 20,561,864 | 5,547,768 | 16,825,208 |

E16 unless specified. S3 compact indexed topology includes roles. Last three columns are median complete **managed reader bytes** including the same observation inputs once per standalone reader. The reference solver maintains ephemeral beams. Vertex counts describe the specified capture convention. Other representations could require different counts.

| Original E16 | Build ms¹ | Random 512 µs | Moving 512 µs | Stationary 512 µs | Branch 512 µs | Edited replay ms² |
|---|---:|---:|---:|---:|---:|---:|
| S0 dense | 4.25 | 4.01 | 3.69 | 3.51 | 3.61 | 340 |
| S1 blocks | 4.95 | 5.74 | 5.30 | 5.43 | 5.44 | 472 |
| S2 indexed | 11.80* | 10.33* | 9.84* | 9.50 | 9.34 | 1,006 |
| S3 compact | 11.76 | 10.81 | 11.46 | 11.21 | 9.50 | 999 |
| S3 preassociated handle | same | 9.54 | 8.95 | 8.78 | 8.87 | — |
| S3 coherent reuse | same | 10.95 | 6.93 | 6.25 | 9.22 | — |

¹ Analytical sum of separately measured phase medians including the required capture or solve. Asterisks flag drift. ² Single integrated headless diagnostic including edits, navigation and 691,200 original particle positions. Console decisions use the repeated windows below.

**Conclusion.** Exact sampling and fixed-field reconstruction succeeded. Uninterrupted empty topology stayed constant. For the original environment, S3 saves 19.37% of complete E16 dense reader memory, narrowly below the 20% threshold. S1 saves 62.22% and runs faster than the web. Dense still wins sampling throughput. The graph currently earns its keep as a diagnostic. No production change and no evidence yet of reusable dynamic propagation.

[Preregistered plan](Sandbox.4B-G0-plan.md) · [Interactive lab](WindWeb-QuickStart.md) · [Evidence](evidence/sandbox.4b-g0/) · [Next research alternatives](PERSISTENT_WIND_PROPAGATION_GRAPH.md)

![Workshop at the published inlet](evidence/sandbox.4b-g0/Original.png)

## 1–3. What actually persists?

The [observer](../src/Spatial.Flow/WindCapture.cs) is optional on the existing [sweep](../src/Spatial.Flow/WindSweep.cs), [exchange](../src/Spatial.Flow/WindExpansion.cs) and [local recovery path](../src/Spatial.Flow/WindLocal.cs). Retain the F2 combined exact scalar path, 6 m accessibility, 2 m anticipation, original external supply and damping rules, 1 m Float32 output, and E16 or exploratory E3. The [shared terrain function](../fixtures/Scaling/SandboxSeed.cs) includes the closed six-cell workshop door, windows, roof, pump house and graded ground. The original box is 64 × 32 × 64, signed inlet −32, +X at 5 m/s. Forest and small controls use +Z at 1 m/s.

**C0.** Record inlet, pass, routed or open lane, solid, artificial interruption, inaccessible stop, split, merge, directed send, signed exchange, recovery, changed cue and outlet as actual events. Keep their order, scalar arguments and the separate final field for reconstruction. Missing geometry withdraws the field. This is lossless for these observations. It omits internal failed tests and a complete history of latent state. One event can represent many cells and a single site can have several roles.

The original E16 case starts with 32 beams, peaks at 1,544, exits with 593 and makes 95,767 visits. It has 1,136 splits, 949 merges, 539 interrupted lanes, 106 inaccessible stops, 628 sends, 37,515 meaningful exchanges, 21,192 recovery changes and 961 changed anticipations. Its 5,485 pass calls cover 64,903 cells (49.5% of the volume), including 62,957 cells in joined multi-plane passes. E3 covers 82,744 cells by continuation (63.1%), including 81,951 in joined passes. A pass records how the solver advanced a footprint. It does not guarantee an unchanged final vector following anticipation.

**C1.** Join consecutive passes and solid spans at exactly the same transverse origin, role and side. A split or merge breaks the run including immediate reversals. Keep active interactions at single-plane detail. Associate transient face transfers with their own lattice sites. Endpoints key on local X, Y, longitudinal boundary and side. Reuse a shared endpoint at compatible adjacent boundaries. Distinct sizes may occupy the same anchor. Split/merge incidence connects parent to four children or the reverse and never adds coverage. Outlet ownership includes zero transport and blocked area. Each active coverage edge occupies [x,x+s) × [y,y+s) × [k₀,k₁), with s² m² per plane. The reference tiles the boundary with smaller aligned squares wherever needed. Shapes are axis-aligned in signed travel coordinates.

**C2.** Compare every resultant component bit and status within each span. Store one AirSample when constant. Otherwise store the local full-resolution values in row-major plane order. Preserve signed zero. No linear wake interpolation or analytical recovery shortcut. The [raw comparison](evidence/sandbox.4b-g0/webaudit.json) uses one-plane indexed spans, distinct from the verbose event list.

| Original +X | Raw spans → C1 | One-plane topology → C1 bytes | C2 samples / extra above one per span | Raw indexed → C2 payload bytes |
|---|---:|---:|---:|---:|
| E16 | 71,654 → 28,425 | 1,521,153 → 573,860 | 34,255 / 5,830 | 3,801,077 → 1,684,592 |
| E3 | 52,829 → 9,249 | 639,869 → 161,191 | 25,504 / 16,255 | 2,266,037 → 678,887 |

E16 reduces span count 2.52× and dense response count 3.83×. Mean / median / maximum length 2.52 / 1 / 64 m. E3 gives 5.71× and 5.14×, with length 5.71 / 1 / 64 m. The E16 graph has 31,410 distinct integer anchor positions and 33,220 sites with footprint identity. Mean fanout among branching vertices 2.91, maximum 5. There are 15,535 sites with multiple incoming send or exchange contributions. These counts include computational connections. E3 has 384 such sites. Of 149,816 E16 edge endpoint references, 33,008 distinct sites are incident and 116,808 repetitions are avoided. An additional 212 sites have flags without incident edges, for example finer cue locations inside coarse coverage. The structure CSV's net endpoint saving subtracts those sites too. E3 has 484 detached sites. There is no unambiguous individual path for mixed transport.

[Structural table](evidence/sandbox.4b-g0/structure.csv) · [Raw events versus records](evidence/sandbox.4b-g0/events.svg) · [Segment lengths](evidence/sandbox.4b-g0/lengths.svg) · [Empty distance](evidence/sandbox.4b-g0/distance.svg)

## 4–6. Storage and addressing

The [readers](../fixtures/Scaling/WebFields.cs) retain geometry and flow observations. S0 uses the existing DownstreamView. S1 uses one 32-bit descriptor per box-relative aligned 4³ tile and either a single exact sample or a padded 64-sample payload. In the original world block boundaries align to the signed metre lattice. Partial test boxes use box-relative boundaries. Uniform prevailing, still, solid and other constant states use the same rule. E16 has 726 mixed blocks out of 2,048.

[S2 and S3](../fixtures/Scaling/WindWeb.cs) use contiguous arrays. S2 uses four 32-bit site components plus a 16-bit flag mask, and two 32-bit endpoints plus one byte of role per edge. S3 uses 7+7+12+2 bits for relative X, Y, plane and log₂ side, with checked ranges and a separate two-byte flag mask. It supports heights to 64 and lengths to 2,048. Two checked 16-bit endpoints per edge through 65,536 vertices, zero valid, no sentinel. Above that, e.g. dense E16, use 32-bit endpoints throughout. No partition or lost cross-links. Direction and world origin come from WindBox. Additional outgoing and reverse adjacency arrays cost zero in the reader. The lab scans edge indices for the selected neighborhood. Each send or exchange retains its own double magnitude. Every span has a 32-bit signed response offset and every response is 16 bytes including state.

| Actual S3 array accounting | Original E16 | Original E3 |
|---|---:|---:|
| Vertex positions | 132,880 | 50,264 |
| Endpoint pairs | 299,632 | 68,636 |
| Flags and role bytes | 141,348 | 42,291 |
| Topology subtotal | 573,860 | 161,191 |
| Transfer quantities | 305,144 | 16,368 |
| Response offsets + samples | 661,780 | 445,060 |
| Reverse spatial lookup | 143,808 | 56,268 |
| **Sampleable array total** | **1,684,592** | **678,887** |
| S2 sampleable array total | 2,382,864 | 898,315 |
| S1 array total | 772,768 | 439,120 |
| S0 array total | 2,097,152 | 2,097,152 |

One-dimensional arrays are trimmed to used length. No spare reader slots. A 2,049-entry prefix directory costs 8,196 bytes. The rest of lookup is a sequence of 32-bit span references per transverse lane, sorted by start. This costs 8.5% of S3 E16 arrays. Unit-cell location uses the same signed floor rule as the reference after WindBox.Local. Side follows logical depth = lattice maximum depth − log₂ side. A span can cross many longitudinal lattice cells. We explicitly checked the public lattice quantizer at each span start. At exactly reversed faces, use the reference travel-frame half-open convention. Do not substitute floor in the unmapped world. No Core changes or separate spatial tree.

**S4 analytical.** Deriving starts from traversal order might save one two-byte endpoint per short edge, at most 149,816 bytes here before exceptions, random seeks and branch tables. The graph would still exceed S1. Four-byte prevailing-relative samples alone would change the total to 1,273,532 or 372,839 bytes. These projections keep offsets, flags, lookup and double transfer weights and omit managed headers. No quantization was tested.

| Original budget, KiB | E16 topology / arrays / managed / packed estimate | E3 topology / arrays / managed / packed estimate |
|---|---|---|
| 64 | no / no / no / no | no / no / no / no |
| 128 | no / no / no / no | no / no / no / no |
| 256 | no / no / no / no | yes / no / no / no |
| 512 | no / no / no / no | yes / no / no / yes |
| 1,024 | yes / no / no / no | yes / yes / yes / yes |
| 2,048 | yes / yes / yes / yes | yes / yes / yes / yes |

[Topology vs all arrays](evidence/sandbox.4b-g0/topology.svg) · [Reader memory](evidence/sandbox.4b-g0/managed.svg) · [Ownership overhead](evidence/sandbox.4b-g0/ownership.svg)

## 7–8. Can a consumer use it?

Yes for the captured observation. [Center and reconstruction tests](../examples/Spatial.Scaling.Sample/WebChecks.cs) compare all 62 bounded captures against an independent unobserved solve and, within its smaller volume cap, the public writer. They check signed component bits, state, accounting, topology, area, reference coverage, ordered endpoints and short-index widening. Slab hashes are meaningful only for streamed probes. Bounded probes leave the hash seed untouched and use direct comparisons. A coverage bitmap checks ownership once per cell. All three alternative readers see the same wake, cue, stagnation, supply and redistribution result. Exact stored results are essential. The vertices and connections alone do not reconstruct the response.

A direct handle is a reader-local span index. Verify longitudinal membership and both transverse bounds before use. Fresh queries resolve the lattice lane then binary search the prefix range. Coherent queries check the last span and search after exit, starting with an invalid handle on each batch. A transient transfer is never returned as the resultant. Tests include random seed 1729, negative origins, translated inlets, both sides of faces and changes of level. The [additional audit](evidence/sandbox.4b-g0/webaudit.json) tested 3,511,674 center-side and adjacent face probes, lattice addressing and closed crossings. Old readers remained unchanged through door edits. Unavailable evidence withdrew the entire view. The sealed duct rejected the attempted passage. No new collision or advection behavior was introduced.

[Godot integration](../tools/Spatial.Viewer/SandboxWindStudy.cs) compares the actual static and ordinary edited 45 s replays at both distances. Raw and smooth samples and fallback decisions matched a simultaneous independent dense writer for S3. The separate S0–S3 hosts within that diagnostic used identical schedules and returned matching per-case final checksums. Static builds once with 1,349 reuse hits. Ordinary B builds 61 times with 1,289 hits. Periodic original particles have no collision correction. Closed-path tests are independent. The assembly implementing the readers is shared by source between console and viewer. No public graph API was added.

## 9. Memory beyond array payload

[Measured ownership](evidence/sandbox.4b-g0/ownership.csv) · [Worker 1](evidence/sandbox.4b-g0/resident1.json) · [2](evidence/sandbox.4b-g0/resident2.json) · [3](evidence/sandbox.4b-g0/resident3.json)

Three independent workers rotate stores with discarded warmups and non-inlined scopes. [Measurement code](../examples/Spatial.Scaling.Sample/WebMemory.cs) forces two compacting full collections around a finalizer wait at each boundary outside timing workers. Subtract the empty baseline and record inputs, completed writer plus reader, reader alone, previous and new observations together, released successor and final empty baseline. The input scope includes the fixture wrapper, so the incremental column can differ from array bytes by small overheads. The reader retains one immutable geometry and flow pair. There is no dense fallback. The second observation changes recovery distance on the same inputs. Count their shared storage once. Report actual GC variability, LOH state and process high water separately.

| Original E16 | Reader | Completed writer + reader | Additional E3 | Total construction allocation |
|---|---:|---:|---:|---:|
| S0 | 2,128,616 | 2,129,696 | 2,097,736 | 2,350,080 |
| S1 | 804,280 | 2,902,608 | 439,752 | 4,695,648 |
| S2 | 2,414,616 | 17,096,096 | 899,184 | 39,260,816 |
| S3 | 1,716,344 | 16,397,824 | 679,760 | 38,562,544 |

C0 holds the dense solve and event list. E16 solver scratch payload 248,897 bytes. The original [diagnostic JSON](evidence/sandbox.4b-g0/webcheck.json) estimated raw capacity using a 40-byte event. Actual aligned WindMark is **48 bytes** as measured in [the memory worker](evidence/sandbox.4b-g0/resident1.log). Retain the original file. The report generator corrects this field to 12,582,912 bytes E16 and 3,145,728 E3, and new captures measure the stride directly. Use a case-sensitive JSON reader for blocks and Blocks. Allocation traffic bounds the newly allocated scratch and retained data from above. Writer-plus-reader after collection excludes abandoned dictionary and list buffers. Process peak includes runtime and preceding cases. Exact instantaneous live construction peak is unresolved. A separate 100,000-iteration publication/readback loop allocated zero bytes and took about 2.6 ns per pair, a private reference handoff only.

The compact reader breaks even when topology + lookup + 8 × transfers + 4 × spans + 16 × response records plus ownership fits within the alternative. On original E16 its arrays cost 80.33% of dense and complete managed reader 80.63%, both marginal. S1 costs 36.85% and 37.78%, both meaningful. E3 S3 costs 32.37% and 33.39%, meaningful, versus strong S1 at 20.94% and 22.11%. E16 topology plus lookup and transfers alone exceeds the complete S1 payload. Even deleting every response record would fail to beat S1 under this contract. Exceptions include empty64 and E3 restricted checker (112,416 versus 119,952 B for blocks). Tall E16 shows expensive wake detail despite cheap extension into added air.

## 10–11. Construction, sampling and amortization

[Three fresh Release workers](../examples/Spatial.Scaling.Sample/WebBench.cs) · [Raw 1](evidence/sandbox.4b-g0/webtime1.json) · [2](evidence/sandbox.4b-g0/webtime2.json) · [3](evidence/sandbox.4b-g0/webtime3.json) · [Per-round clocks, CPU, allocations, GC](evidence/sandbox.4b-g0/timing.csv) · [Decisions and bands](evidence/sandbox.4b-g0/summary.csv)

Fixed fixture order, rotated methods, cold call, pilot and ≥0.4 s warmup capped at 3 s plus last window, last three within 5% of median and endpoints within 3%. Six sustained ≥100 ms windows, median of per-worker median means. Maximum duplicate discrepancy slower/faster minus one determines the slower-than-dense threshold max(10%, twice noise). Require material loss every stable round. Absolute first/last three drift over 10% or failed warmup makes a comparison inconclusive. S2 original E16 construction, random and moving reads and S1 original E3 consumer were inconclusive. No retries. Per-worker ratios use the faster duplicate, so their median differs from the ratio of displayed medians. Build column ratios in the CSV compare separate phase durations only. Windows are reused from F2 and only Full is populated for elapsed work here.

Plain original E16 solve 4.254 ms, solve with actual event capture 6.751 ms, additional S3 build 5.013 ms, S1 conversion 0.694 ms. Corresponding E3 2.603, 3.042, 2.227 and 0.806 ms. Trace overhead includes record emission, growth and collection. No extra diagnostic timers inside canonical assembly. [Instrumented phase breakdown](evidence/sandbox.4b-g0/construction.csv) separates fold, endpoint indexing, encoding, response and lookup. The cold first original profile spent 12.93 ms in deduplication, 2.93 in response and 0.13 in lookup. Do not add those diagnostic numbers to the sustained builds.

On original E16 random 512 reads, noise 1.29%, S3 median matched cost ratio 2.72×, S1 1.44×. Prepared direct handles still cost 2.40× including position validation and excluding association. Coherent moving probes improve over fresh S3 but cost 1.57× dense including initial lookup and exits. The 2,048 / 8,192 raw random batches took 16.07 / 70.21 µs dense, 23.05 / 92.80 µs blocks and 45.12 / 180.84 µs S3. Smooth interpolation and a single integration step over 512 positions took 28.96 / 91.28 / 121.41 µs. These include the experimental method dispatch and validation, so they describe current readers rather than intrinsic representation limits. Even empty64 S3 measured a material 1.89× random access cost. Direct-handle shortcuts are excluded from complete consumer claims.

| Projected original E16, ms | One 512 batch | 10 | 100 | 1,000 |
|---|---:|---:|---:|---:|
| S0 | 4.26 | 4.29 | 4.66 | 8.27 |
| S1 | 4.95 | 5.01 | 5.52 | 10.69 |
| S2* | 11.81 | 11.90 | 12.83 | 22.13 |
| S3 | 11.77 | 11.87 | 12.85 | 22.58 |

[Amortization table](evidence/sandbox.4b-g0/amortization.csv) · [Projected cost](evidence/sandbox.4b-g0/lifetime.svg) · [Access](evidence/sandbox.4b-g0/access.svg) · [Coherence](evidence/sandbox.4b-g0/sampling.svg)

No positive sampling-count crossover against S0 for these random reads. For a hypothetical changing-strength consumer with 512 reads per update, if a graph could replace every full rebuild by an update of cost U, then after N updates its extra initial 7.51 ms would require N × (4.254 − U − 0.0068) > 7.51 ms, ignoring other work. Even at U=0 this needs two avoided builds. A cached unit response could also avoid them. Neither mechanism is established. No such saving exists on unchanged inputs.

[Integrated observations](evidence/sandbox.4b-g0/integrated.csv) include process CPU, allocation, pauses and generations. Trial 4 is an extra dual-reader verification pass. Single fixed-order runs include startup transitions, especially the first static E16 dense trial (35.31 ms first build). Static E16 total S0/S1/S2/S3 measured 255/178/314/218 ms and E3 76/65/124/144 ms. These do not establish a static ranking. Edited E16 S3 allocated 2.35 GB across the trial versus 144 MB dense. Edited E3 elapsed 215/280/464/512 ms. Existing unchanged reuse applies throughout.

## 12–15. Extent, obstacles, direction and behavior

- **Empty.** All five lengths from 16 through 2,048 m retained one 8 × 8 span with two sites, one edge, one sample and 553 bytes of S3 arrays. C0 still emits length + 2 records. The directory scales with cross-section. The existing 2,048-plane guard stopped both 4,096 cases before allocation.
- **Nested structural experiment.** [Independent 4B-R trace](evidence/sandbox.4b-g0/nested.json) uses one owner interval with two endpoint identities plus parent incidence per child, including zero-distance refinement. At depth six, binary / wide single-branch trees have 50/49 and 98/97 vertices/edges respectively, with six versus three splits. Multiple branches reached 114/113 and 194/193. Unknown cases retain 16 unresolved units and one blocked unit in both. Removal and explicit revalidation recover 2/1. Separate [historical mask tests](Sandbox.4B-R.md) cover projected area, unique cells and oriented faces. Environmental diagonal wind remains unsupported.
- **Repeated posts.** Three E16 posts had 4,044 sites and 7,076 edges. Seven repeated rows reached 9,844 and 17,520. Alternating offsets reached 9,880 and 18,032. Aligned and offset checkers, narrow gaps, shifted post, long channel, wall variants and two stands with a clearing are in the matrix. Fine 64² checker reached 3,234,842 array bytes versus 2,097,152 dense.
- **Forests.** Moving from 16 to 4 m spacing increased E16 edges from 98,938 to 215,107 and forced wide indices. Doubling a fixed 256 m stand from 32 to 64 m height added 64 vertices and 32 edges with 17,696 extra array bytes. The 2,048 m 16-plane [streaming runs](evidence/sandbox.4b-g0/webstream.json) counted 9,133,964 / 9,199,564 / 10,155,815 E16 events at 8 m spacing, doubled height and 32,768 trees respectively. E3 counted 1,229,878 / 1,295,478 / 3,262,633. The long suite used counters consistently, including the smaller E3 totals. Full streamed sample hashes matched. No resident web size claim for those corridors or a square world.
- **Behavior dependence.** Original E3 reduces edges 77.1%, vertices 62.2% and S3 live memory 58.6% relative to E16. It changes wakes, sky forcing and expiry. Density can still increase immediate resplits. Geometry determines occupancy, possible openings, initial tiling and some halo tests. Actual membership, continuation, active exchange, changed cues, recovery and merge equality depend on supplied values. Topology bytes are not a measure of reusable geometry-only data.
- **Directions.** Same initial sandbox, complete S3 payload for +X/−X/+Z/−Z E16 is 1,684,592 / 2,255,637 / 1,862,344 / 1,467,739 B. E3 is 678,887 / 550,034 / 519,487 / 669,079 B. Independent four-direction totals 7,270,312 and 2,417,487 B. Eight identical +X-sized arrays would cost **13,476,736 / 5,431,096 B** before ownership. Several caches are plausible only with an explicit multi-MiB budget. No diagonal measurement, sharing benefit or scheduling conclusion.

[Density](evidence/sandbox.4b-g0/forest.svg) · [E16 and E3](evidence/sandbox.4b-g0/distanceEffect.svg)

## 16–18. What to do with the result

The web records observed routes and resultant samples. It lacks blocked alternatives that could open, a complete dependency history, equivalent transfer functions for new inputs, wave delay, reversal policy and a bounded update rule for lateral cycles. Incidence at a site can connect several phases. A merge followed by a split at the same boundary can even reverse an incidence link. Inspector navigation is structural, with no claim of unique causal provenance. No dynamic graph performance or repair locality follows.

Retain the web for inspection. Prefer dense for hot readers and test simple blocks where residency dominates. **Smallest next experiment, only if authorized:** compare a cached 1 m/s dense or S1 response against independent +X rebuilds for the ordinary scene and a narrow opening at several strengths, including zero and the tiny-transfer boundary. Record changed decisions and sample bits before seeking a graph advantage. See the [deferred proposal](PERSISTENT_WIND_PROPAGATION_GRAPH.md).

## Verification and provenance

Start `5c33f07`, [plan](Sandbox.4B-G0-plan.md) `7ba9688`, measured capture/readers `8dd4049`, [integrated code](evidence/sandbox.4b-g0/revision.txt) `bd6f002`. The final evidence commit can be resolved with `git log -1 --format=%H -- docs/Sandbox.4B-G0.md`. No threshold amendments. Windows Ryzen 7 7800X3D, .NET 11 Release, optimized Debug Godot 4.7.2 Mono integration. Reproduction uses [the script](../scripts/Run-Sandbox4BG0.ps1) and [instructions](WindWeb-QuickStart.md). Seven CSVs and eleven SVGs regenerated byte for byte from copied JSON.

The [initial solution build](evidence/sandbox.4b-g0/first-build.txt) exposed missing shared seed links in tests and benchmarks. Corrected both. [Solution](evidence/sandbox.4b-g0/build.txt) and [Godot](evidence/sandbox.4b-g0/viewer.txt) clean. [G0 checks](evidence/sandbox.4b-g0/webcheck.log) 10,260,547 assertions plus [3,511,674 boundary probes](evidence/sandbox.4b-g0/webaudit.log), [streaming](evidence/sandbox.4b-g0/webstream.log) 36 checks. [Scaling](evidence/sandbox.4b-g0/verify.txt), [F2](evidence/sandbox.4b-g0/f2.txt), [historical suites](evidence/sandbox.4b-g0/regression.txt) including 176/176 groups, independent consumers and archived 4A, 4B, D, R, S and F replays all passed.

Workers used 3/3 canonical, 3/6 memory, 1/2 long, 5/6 targeted (screen, boundary, replay, two headless lab checks), 2/3 rendered lab runs. Earlier regression hosts, offline reporting and builds are separate. [First visual pass](evidence/sandbox.4b-g0/first-view/) retained. Adjusted camera framing and slice visibility and added [OBJ export](evidence/sandbox.4b-g0/Wall.obj). No canonical timing replacements. [Headless](evidence/sandbox.4b-g0/headless.json) and [rendered](evidence/sandbox.4b-g0/rendered.json) matched on 16 views. [Native diagnostics](evidence/sandbox.4b-g0/renderer.json) show 391–397 whole-frame draws, 3,468–3,471 monitored objects and 34.2–48.7 MB reported video memory. Short snapshots cannot establish long-run stability. No production contract or default change. Stop at G0.
