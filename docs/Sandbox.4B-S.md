# Sandbox.4B-S — Environmental wind scaling, fragmentation and forest traversal

**Result for review, 2026-12-15.** The active front stabilized in the measured long forests. Rebuilding a field still required work along its entire length. Neither exact adaptive traversal nor the direct uniform solver cleared the speed gate against the other. Keep Compact, the wind defaults and the existing sampler. Stop at 4B-S.

[Plan](Sandbox.4B-S-plan.md) · [Interactive quick start](Scaling-QuickStart.md) · [All cases](evidence/sandbox.4b-s/cases.csv) · [Raw evidence](evidence/sandbox.4b-s/) · [Round comparisons](evidence/sandbox.4b-s/gates.csv) · [Trends](evidence/sandbox.4b-s/trend.csv)

Starting HEAD `885be806675eb0ad312b87e9ad53cdbb77ff2d8e`. The [structural reference](Sandbox.4B-R.md) and [repeated-obstacle supplement](Sandbox.4B-R-repeat.md) were accepted. The plan was committed at `a795cd8` before implementation. Tested implementation `f31949b602b6d59fa75d65c70f9bb584beb880ab`. For the final evidence commit use `git log -1 --format=%H -- docs/Sandbox.4B-S.md`. This report accompanies the archive.

## What was measured

All worlds have +Z inflow at 1 m/s, X transverse, Y up. Dimensions are metres. One grid unit is one pitch. The underlying reference runs in grid coordinates, including sampling. Physical step distances scale with pitch. [World.cs](../fixtures/Scaling/World.cs) and [Matrix.cs](../examples/Spatial.Scaling.Sample/Matrix.cs) give exact placement, ordering and parameters. Each case JSON includes its specification, generation and occupancy costs, trees, unique cells, occupied 4³ bricks, inlet area, trials and any stop. A brick here counts covered spatial blocks, independent of Compact's internal allocation.

| Mode | Operation | What survives an obstacle |
|---|---|---|
| S | Binary [4B-R traversal](../fixtures/Refinement/Footprints.cs) on disjoint 16² inlets, no transport | Open owners and terminal records, with projected area checked against independent XY union |
| R | A3 redirection, interruption, accumulation, speed cap and rejection, advancing one plane at a time | Full transverse ownership including solid and zero-flow positions |
| E | R plus local Blend 2 anticipation, expiry propagation, exchange, expansion, verified supply and damping | Exact split and merge state, local influence and transport |
| I | E without exterior restoration | Exchange and redistribution alone |

S reuses a 512-record arena serially. Its reported peak reconstructs a simultaneous front in longitudinal block order, using each tile's exact within-block maximum and preceding tiles' net changes. This is a logical population. Its physical storage is much smaller. `Visits` includes queries by retained parents, `BeamVisits` counts visits by open owners. Terminal area is inlet area less open area. For R/E the adaptive inlet starts at up to 8², with exact binary splitting in each transverse dimension. Visits include split traversal, continuation and merge tests. Generated counts include inlet plus four children per split, with reuse on collapse. They measure work independently from simultaneous storage. There were zero wind raycasts, unresolved owners or environmental terminations in completed runs. Geometry queries include fine reads, so subtract fine reads to obtain regional classifications.

**Controls.** U1 retains a forced-fine list. U2 steps consecutive array indices with reusable plane buffers, zero-capacity beam lists, no size map, split, merge or tile visit accounting. Its population denotes uniform lanes. Shared geometry masks, halo tests, numerical order, eligibility, speed limits, exchange equations and reads keep the comparison matched. Zero U2 tile visits does not mean zero work. U3 changes pitch. U4 samples constant wind or direct column shelter. In the [single diagnostic](evidence/sandbox.4b-s/simple.json), 4,096 requests took 0.018 ms for constant wind and 28.32 ms for the naïve shelter scan with 92,277 cell reads. The latter returned 3,494 clear results. Neither redirects flow. These cold measurements cannot rank production shelter options.

**Continuity and ownership.** The [experimental solver](../fixtures/Scaling/Solve.cs) keeps one front, with full-length geometry masks and lookahead. Only finished output wraps. Dense mode hands a newly built immutable view to a reader through a volatile reference. This measures private construction and handoff, excluding a persistent publisher, history manager or GPU upload. A streamed trial exposes no random-access view. Both write every cell. The public bounds and unsupported directions remain unchanged.

The [tests](../examples/Spatial.Scaling.Sample/Program.cs) compared accepted metre domains, independent solid membership, exact original posts, both transport modes, 1-, 7-, 16-plane and dense storage, instrumented and plain outputs, seams, trajectories, nested prefixes and beam transitions. Hashing includes every state and velocity component. When the reference is dense, direct sample checks supplement the hash. The balance is input + supplied − damped − inaccessible − over-capacity − outlet. Enforce the [frozen tolerances](Sandbox.4B-S-plan.md) including sample error ≤10⁻⁵ and ledger error ≤10⁻⁶ relative with a 10⁻⁶ floor. All matched layouts passed. Long streamed comparisons use hashes and totals. Front transport is distinct from displayed lateral cues and sampled trajectories.

## Primary operational comparisons

Ryzen 7 7800X3D, .NET 11.0.1, Release, no rendering. [Three](evidence/sandbox.4b-s/round1.json) [separate](evidence/sandbox.4b-s/round2.json) [processes](evidence/sandbox.4b-s/round3.json) each rotated 16 cases. The first invocation per entry, pilot, all warmup windows, eight sustained windows and checksums are retained. Warmup ran at least 1.5 s, capped at 8 s plus the finishing window. All entries stabilized and stayed within 10% drift. Each entry measures a rebuild, handoff and 4,096 reads over prepared occupancy. Medians below are medians of three round medians in ms. These are rebuild workloads, with no claim about tail frame latency.

| Fixture | Adaptive | Repeat | U1 | Direct U2 | Required margin |
|---|---:|---:|---:|---:|---:|
| 16 m spacing, 16 trees | 6.642 | 6.560 | 7.509 | 6.652 | 10% |
| 4 m spacing, 256 trees | 12.236 | 12.139 | 11.614 | 11.082 | 10% |
| Three posts | 0.466 | 0.471 | 0.536 | 0.544 | 27.78% |
| Restricted checker | 0.526 | 0.527 | 0.476 | 0.511 | 17.13% |

Use max(10%, twice the largest repeat discrepancy relative to the faster repeat). Every round must win against the competitive endpoint. The direct solver saved 8.04%, 8.86% and 8.70% in the dense forest. On sparse forest it cost 1.41%, 2.75% and 0.15% more. Even comparing against U1 alone, the slower adaptive repeat in sparse round three saved only about 10.2% and round two about 11.6%. U1 is a useful forced-fine ablation. It would overstate the case for adaptation against the competent U2 control. No principal U2 crossover established. Short diagnostic timings include instrumentation and runtime transitions. Never use them to override the gate.

![Operational comparisons](evidence/sandbox.4b-s/cost.svg)
![Scratch by solver](evidence/sandbox.4b-s/memory.svg)

[Phase, allocation, GC and scheduling table](evidence/sandbox.4b-s/windows.csv). Dense forest round three A took 12.277 CPU ms, 12.187 ms preparation, 0.395 µs handoff and 46.7 µs sampling. U2 took 10.870 CPU ms, 11.036 ms preparation, 0.307 µs handoff and 46.2 µs sampling. CPU is process time at coarse OS resolution. Independent phase medians need not sum. Allocations were 2,349,146 and 2,308,365 bytes per rebuild. Sustained windows saw 57/56/56 and 63/62/62 collections with 4.699 and 5.269 ms aggregate pause overlap respectively. See raw windows for live-heap estimates and last-GC LOH observations. First calls include an 85.1 ms dense repeat in round one. Runtime state is shared within a round.

Both forest fields retain 2 MiB. Scratch is 248,129 bytes A or U1 and 207,169 U2. Adaptive metadata adds 20 bytes per inlet lane. Scratch tracks payloads, excluding object headers, fixture occupancy, sample history, verification copies and diagnostic allocations. Projecting 12.236 ms at 0.1, 1, 5 and 10 Hz gives 1.224, 12.236, 61.18 and 122.36 ms of elapsed work per second. These are hypothetical schedules.

### Principal work counts for E adaptive

| Fixture | Inlet / peak / outlet | Created / visits | Split / merge | Queries / fine | Cue lookups / neighbors | Candidate / eligible / transfer | Writes |
|---|---|---|---|---|---|---|---:|
| Sparse | 32 / 1154 / 434 | 4420 / 56920 | 1097 / 963 | 1152 / 512 | 192312 / 132024 | 244000 / 59545 / 54955 | 131072 |
| Dense | 32 / 1460 / 1421 | 3816 / 108869 | 946 / 483 | 13056 / 8192 | 849168 / 331048 | 252000 / 133170 / 127275 | 131072 |
| Posts | 4 / 256 / 4 | 340 / 4846 | 84 / 84 | 296 / 192 | 1792 / 14424 | 7552 / 5704 / 2832 | 12288 |
| Checker | 4 / 256 / 256 | 420 / 7670 | 104 / 20 | 688 / 512 | 1792 / 19696 | 7680 / 7680 / 7236 | 8192 |

The [303 trial rows](evidence/sandbox.4b-s/cases.csv) include geometry, counts, active means and peaks, saturation, exact uniform fraction, time, scratch, retained bytes and host high-water observations. Fragmentation ratio is active/inlet. S also keeps terminal fragmentation separately. Unit coverage divides unit owners by inlet cells including terminated locations in the denominator. Mean owner area at a station is represented area divided by active count. Merge recovery is (peak − outlet)/(peak − inlet) for non-flat environmental trials. Utilization divides transfers by candidate edges, with zero-candidate rows marked 0 by convention. Uniform requires exact exposed +Z over total volume. S has no field or exchange. Raw JSON records cumulative work per plane, active windows, smallest side, spatial variation, incremental timing via consecutive differences, and separate build totals. Environmental geometry proofs occur up front. S stations are 16 m apart. Timing includes observation unless specifically subtracted.

![Exchange](evidence/sandbox.4b-s/use.svg)
![Uniform output](evidence/sandbox.4b-s/uniform.svg)

## Forest depth, density and recovery

The generator places one candidate per complete spacing square in Z then X order. Seed 1729 is primary, 4099 and 7919 replicate random 64 m runs. A separate detail generator uses seed XOR 715. F1 trunks are 1 × 8 × 1 m, F2 changes width and height, F3 adds crossed branches and F4 a solid crown. Bounds clip geometry. Overlap counts once for occupancy. Placements are synthetic. A forest of 32,768 trees does not imply 32,768 successive contacts on one path.

### Fixed 64 × 32 m inlet, F1, 8 m spacing

One metre pitch, one tree per longitudinal metre on average. Each row is a complete nested run. End effects from lookahead can change values near an earlier outlet. Long runs use a 16-plane output slab, with the last also built dense.

| Depth m | E peak | Exit | Generated | Visits | Geometry queries |
|---:|---:|---:|---:|---:|---:|
| 16 | 1139 | 1139 | 1608 | 14313 | 960 |
| 32 | 1262 | 1208 | 2300 | 40121 | 1920 |
| 64 | 1283 | 1193 | 4064 | 92895 | 3840 |
| 128 | 1313 | 1148 | 7484 | 197200 | 7680 |
| 256 | 1313 | 1187 | 14292 | 407897 | 15360 |
| 512 | 1334 | 1178 | 27832 | 829028 | 30720 |
| 1024 | 1334 | 1175 | 54788 | 1668649 | 61440 |
| 2048 | 1334 | 1247 | 108336 | 3346517 | 122880 |

[Longest prefix](evidence/sandbox.4b-s/prefix2048.json). S peaked at 178, ended at 12 open and 512 terminal, generated 696, made 4,938 open-owner visits and 7,495 queries. R peaked and ended at 704, generating 1,672 and making 2,918,598 visits. E made 27,076 splits and 26,671 merges. Its peak fragmentation ratio was 41.69 and exit merge recovery only 6.68%. Both R and E performed 122,880 geometry queries including 65,536 fine reads.

For the second half, average each 16 m window, then compare the first and last quarters of those windows. Require ≤10% of the late mean and population CV ≤0.15. S averaged 12 open, R 703.6 and E 1,185.8. E quarterly means were 1,191.3 and 1,181.8, CV 0.0174. Mean late unit coverage was 55.6%, peak over the run 62.3%, below the 95% saturation threshold. Late E visits averaged 1,639/m and observed time excluding observation callbacks averaged 0.164 ms/m with CV 0.031. The full streamed diagnostic took 365.77 ms wall and 375 ms process CPU. Its 112.4 ms exchange, 89.9 ms routing, 27.9 ms merge, 5.6 ms evidence and 24.7 ms observer timings are components of the run. Writes inside routing, initialization, masks, cue work and other overhead prevent a simple sum from recovering total time. Timers on continuation writes cover that path alone.

![Population](evidence/sandbox.4b-s/population.svg)
![Cumulative traversal](evidence/sandbox.4b-s/work.svg)
![Marginal visits](evidence/sandbox.4b-s/marginal.svg)

### Independent changes

- At **128 m depth**, spacing 16, 8, 4, 2 m gave 32, 128, 512, 2048 trees. S peaks were 175, 178, 166, 25. E peaks were 1154, 1313, 1466, 1526. Earlier termination can make denser geometry cheaper in S.
- **Three seeds** at 8 m spacing gave E peaks 1283, 1301, 1331 and 92,895, 91,607, 93,528 visits. Aligned, staggered, random and clustered 128 m runs gave peaks 1400, 1310, 1313 and 1265. Clustered trees occupied 1,000 unique cells against 1,024 elsewhere. Stepped terrain gave 1454.
- **F0–F4** peaked at 32, 1313, 1418, 1460, 1649. Occupied cells rose from 0 through 1,024, 3,015 and 3,878 to 12,594. Instrumented E preparation ranged from about 3.4 to 29.7 ms. The [one-tree edit](evidence/sandbox.4b-s/edits.json) preserved the old reader, changed the next view and reproduced the original hash on restoration. Removal and restoration occupancy publication took 2.116 and 0.012 ms, with complete field rebuilds of 11.02 and 14.24 ms.
- **Denser corridors** included [4,096 trees over 1,024 m](evidence/sandbox.4b-s/kilometre.json), E peak 1,472 and 224.99 ms, and [32,768 trees over 2,048 m](evidence/sandbox.4b-s/longDense.json), E peak 1,535, 127,344 created, 4,048,945 visits, 1,204,224 queries and 487.63 ms. The latter plateaued at 1,454.2 late active with CV 0.0034, 69.2% mean late unit area and 0.203 ms/m. Supply and damping were about 13,803 and 7,532 unit-lane flow equivalents. These are significant authored terms.
- **Height alone** doubled the 8 m prefix inlet to 64 × 64. E peak rose only from 1334 to 1366. The same 4,239,284 exchanges now needed 16,498,944 candidate tests instead of 8,184,000. Cue lookups rose from 19,495,168 to 39,084,288. The [larger stream](evidence/sandbox.4b-s/heightLong.json) took 559.0 ms wall and 562.5 CPU ms, including 204.3 ms exchange. Full-plane work remains a limitation.

![Density](evidence/sandbox.4b-s/density.svg)
![Complexity](evidence/sandbox.4b-s/complexity.svg)

### Clearings

The [8 m stand](evidence/sandbox.4b-s/exit.json) stopped at 128 m, followed by 128 m clear. S retained 44 active owners plus 480 terminals. R stayed at 704. I ended at 1544. E fell from 1148 to 32 after 16 clear planes, with uniform exposed wind, zero final normal variation and no ongoing exchange. Its exit standard deviation was 0.120 m/s including solids. About 204 units were supplied and 204 damped over the run. [Dense E](evidence/sandbox.4b-s/exitDense.json) fell from 1466 to 32 in the same distance with about 1101 supplied and 540 damped. Both returned to initial population with 100% merge recovery.

In [two stands](evidence/sandbox.4b-s/two.json), E ended the first at 1148, merged back to 32, held 32 through plane 252 and was already at 74 at 256 as the new stand interacted. Peak through the second stand was 1334 versus 1313 in the first. The second stand uses continued random draws. The experiment demonstrates repeated recovery with authored forcing. It provides no evidence of spontaneous complete recovery.

![Clearing](evidence/sandbox.4b-s/exit.svg)

### Size and safe stops

Square F1 worlds at 16 m spacing from 64 through 2048 m doubling had S peaks **153, 356, 744, 1529, 2908, 5747**. Heights were 32 m for the first two, then 64 m. [Largest structural world](evidence/sandbox.4b-s/forest2048.json) contained 16,384 trees, 131,072 cells, 32,768 covered bricks. It generated 22,528 records from 512 initial, ended at 648 active and 16,376 terminal, with 189,646 open-owner visits and 287,472 geometry queries including 55,648 fine reads. Generation, occupancy construction and S took 14.13, 45.77 and 15.42 ms. Single runs include JIT and GC variation, evident in the 72.45 ms smaller 1024 m case. No full square environmental solve beyond 64 m was attempted after the width stop.

The [empty structural world](evidence/sandbox.4b-s/empty2048.json) required 65,536 proofs, one per 16³ root, without refinement. The [empty narrow stream](evidence/sandbox.4b-s/clear2048.json) used 32 E beams, 8,192 proofs, 65,536 visits and 4,194,304 writes with no splits, exchange, supply or deviation. Unrelated addressable space was never instantiated. Requested output volume still matters.

- The budget was the smaller of 2 GiB and 35% of available physical memory, with a 2 GiB reserve. The harness checked availability at worker launch. Bounds on geometry, front, masks and output guard allocation. Timers and work guards are cooperative at bounded checkpoints. Process peak is host high-water over earlier trials as well. This is an experimental budget, without OS isolation. The largest observed trial high-water was about 213 MiB.
- [128 cells across](evidence/sandbox.4b-s/wide-limit.json) stopped at the 64-bit transverse mask limit. The [1024 m spacing-2 structural attempt](evidence/sandbox.4b-s/staging-limit.json) reached projected visit 1,000,008 on placement 125,001. Staging stopped before occupancy publication. No partial result is counted.
- [Dense 64 × 64 × 2048](evidence/sandbox.4b-s/volume-limit.json) would require 128 MiB of output, beyond the frozen 4,194,304-sample limit. Streaming all 8,388,608 samples of the equal-size forest used 2,562,561 tracked bytes including a 1 MiB output ring. The largest published view was **64 × 32 × 2048**, 64 MiB plus 758,017 scratch bytes. Diagnostic construction and handoff took about 382.10 ms, 4,096 reads another 0.253 ms. This is the largest permitted retained case tested. Interactive update suitability at that size is unestablished.

![Completed storage modes, absent bars indicate unmeasured or refused modes](evidence/sandbox.4b-s/limits.svg)

## Obstacle screens

[Segment deltas](evidence/sandbox.4b-s/segments.csv) separate the approaches, row encounters, channel body and wake. The first segment includes setup and all geometry proofs. See [posts](evidence/sandbox.4b-s/posts.json), [checker](evidence/sandbox.4b-s/checker16.json), [long channel](evidence/sandbox.4b-s/channel256.json) and the case files named by the [index](evidence/sandbox.4b-s/cases.csv).

- **Posts.** Original three 2 m posts gave exact mirrored normal velocities, 64 units through the gaps, 192 outside and no rejection. E adjusted 96 approach samples and restored all four inlet owners after 16 clear metres. R retained 106. The half-height split was 30 in gaps, 95 outside below the tops and 131 above the tops. The last bin includes unaffected elevated inflow. Increasing width to 4 m produced 48 still samples and 96 units of gap flow. Increasing gap to 4 m also produced 96, with no still samples. Any intersection blocks a cell. Centered odd-width groups with half-metre edges can widen 1 m posts to 2 m and narrow the effective gaps. The width-1 and gap-1 screens coincide on this grid. The lab independently snaps post origins for display.
- **Checker.** Restricted 4, 8, 16, 32 and 64 m walls with 1 m checks transmitted essentially 2 m/s through half their area, no rejection or supply. Peaks reached the full cross-section. Still cells rose from 2 to 1,922 through opposing contributions. At fixed 16 m extent, frequencies of 4, 2, 1, 0.5 and 0.25 m per check produced 124, 280, 104, 520 and 2320 splits. The 4 m pattern rejected two units, yielding 1.9844 m/s. In the freestanding case 248 units went through the screen and 776 around it. Flux agreement by itself did not ensure successful paths.
- **Channels.** The 256 m channel split 34 times at entry. Over 255 additional body planes it kept 106 records, made 36,210 visits (142/m), wrote 65,280 samples and performed zero exchange transfers or further splits. In the next 16 planes it made 2,832 transfers, 50 splits and 84 merges. Geometry proofs increased from 544 for length 1 to 29,328 for length 256. Front work per metre stabilized, with no demonstrated safe body skip.
- **Rows.** Across 3 × 2, 3 × 3, 4 × 4 and 7 × 6, compare matched aligned and staggered cases. In 7 × 6 the last three aligned rows ended at 208 records each, while staggered ended at 220, 208 and 220. Both peaked at 256 and finally recovered to four. At offsets with 4, 16 and 32 m clear gaps, the last pre-encounter populations were 232, 256 and 4. The next approach can interact before nominal restoration finishes.

### Resolution and geometry

[U3 evidence](evidence/sandbox.4b-s/resolution.json). Fixed 16 × 8 × 32 m, three 1 m posts with 2 m gaps. Conservative rasterization blocks all intersecting cells. Generation and occupancy are charged and reported separately for each pitch. Reach, anticipation and restoration use nearest positive cell counts for 6, 2 and 16 m. At 4 m those become 8, 4 and 16 m. Per-step cue decay, exchange coefficient and grid geometry change the model even when physical lengths match. Velocity RMS covers all quarter-metre reference air centers. Opening flux integrates normal speed over reference gaps. No reference solid was missed.

| Pitch m | Extra blockage of air | RMS m/s | Opening flux | Still m³ on reference air | U2 diagnostic prepare ms | Retained KiB | Gate |
|---:|---:|---:|---:|---:|---:|---:|---|
| 0.25 | 0% | 0 | 48 | 3 | 53.95 | 4096 | pass, reference |
| 0.5 | 0% | 0.120 | 48 | 0 | 8.41 | 512 | pass |
| 1 | 0.589% | 0.356 | 48 | 0 | 5.02 | 64 | fail RMS |
| 2 | 2.554% | 0.645 | 0 | 64 | 0.206 | 8 | fail |
| 4 | 5.697% | 0.660 | 0 | 0 | 0.046 | 1 | fail |

The gate requires ≤5% extra blockage, ≤0.25 m/s RMS and ≤10% opening error. The coarsest pass was 0.5 m. All 128 releases passed the downstream plane at all pitches, including via exterior escape when the gaps were lost. Lateral spread changed from 4.614 m to 4.618 m at 0.5 m and 5.163 m at 4 m. Turns above 60° rose from zero through 1 m to 52 and 64 at 2 and 4 m. Recovery took 16 m through 2 m pitch, 20 m at 4 m. No evidence justifies quarter-metre resolution for this specific target. These single runs identify costs and fidelity, with no general resolution crossover.

![Fidelity](evidence/sandbox.4b-s/fidelity.svg)

### Barrier-aware sampling

[Recorded probes](evidence/sandbox.4b-s/samplers.json) and [implementation](../fixtures/Scaling/Sampling.cs). Raw point lookup, full fallback checked against the existing sampler, and renormalized one-sided support. For a contributor to qualify, every cell between the owner and that corner in the incident box must be accessible. Blocked and unavailable diagonal tests passed. The fallback is the owner. These are field-state reads with zero added raycasts. Identical Euler steps at 120 Hz for up to 32 s use the existing swept test. Stop on the first invalid attempt or exactly stationary step, since the observation is fixed. Stalled includes failure to reach the target within the horizon. A crossing means reaching the plane behind the barrier. These passive tracers cannot establish conservation.

| Scene / policy | Initially ≤0.05 m/s | Crossed | Stalled | Blocked attempts | Turns >60° | Support reads | Timed sampling ms |
|---|---:|---:|---:|---:|---:|---:|---:|
| Wall raw | 500 | 0 | 500 | 0 | 0 | 500 | 0.016 |
| Wall smooth | 212 | 288 | 212 | 0 | 288 | 3995429 | 55.47 |
| Wall one-sided | 36 | 328 | 172 | 152 | 0 | 4004884 | 59.21 |
| Checker raw | 0 | 79 | 49 | 0 | 14 | 239883 | 6.22 |
| Checker smooth | 0 | 79 | 49 | 0 | 16 | 1647168 | 23.03 |
| Checker one-sided | 0 | 64 | 64 | 64 | 0 | 1387050 | 21.02 |

The original 200 first-step fallbacks among 212 stationary starts reproduced. One-sided support removed those fallbacks. It still permits a velocity pointing into a barrier. Every invalid step was refused and no unresolved motion was accepted. Different path lengths and early stops change the totals above. Sampling timing includes clock overhead, excludes the independent sweep and is diagnostic only. Preserve the baseline.

## Review decisions

1. **Simultaneous beams.** See [per-forest peak, mean and exit counts](evidence/sandbox.4b-s/cases.csv) for all tested forest variants. The 2 km E peaks were 1,334, 1,535 and 1,366 for the normal, dense and taller inlets respectively.
2. **Totals.** At 8 m spacing in the principal long corridor, E generated 108,336 records, made 3,346,517 visits and 122,880 geometry queries. Per-case counts above distinguish visits, classifications and reads.
3. **Stability.** Supported through 2048 m under the late-window rule, below finest saturation. Repeated splits and cumulative work continue.
4. **Clearing.** Supported after 16 m for supplied E. Unsupported for exchange alone or pure termination.
5. **Termination.** S permanently retires coverage. R continues routing and E may actively restore it. Low S counts cannot predict environmental costs.
6. **Speed.** Inconclusive against U2. A narrowly beat forced-fine U1 by the sparse gate in all rounds.
7. **Preference.** U2 is a reasonable simpler control at 4 m spacing given its lower scratch and consistent numerical timing advantage. No tested density, size or resolution established a mandatory switch in either direction.
8. **Fidelity.** The smallest tested pitch was 0.25 m. Half-metre U2 was the lowest measured preparation cost among passing uniform pitches and retained one eighth as much. The 4 m grid was cheapest under a no-missed-solid rule alone but erased the gaps. At equal pitch direct and adaptive agreed. S suffices for geometric termination only. No formal latency winner among passing physical resolutions.
9. **Structural maximum.** 2048 × 64 × 2048 m at 1 m, including occupied forest.
10. **Environmental maximum.** All planes of 64 × 64 × 2048 m streamed at 1 m. Wide square environmental scaling remains untested.
11. **Retention.** Largest complete dense field 64 × 32 × 2048 m, 64 MiB. Stable live history at that size remains untested.
12. **Cost drivers.** Empty S pays per root. Empty E pays for output and local scans. Channels repeat front checks. Active forests pay for exchange, cue scans, routing, ownership and output. Dense geometry adds substantial proof work.
13. **Interpolation.** Partial wall improvement, worse checker passage and more invalid proposals. Withhold adoption.
14. **Representation.** Repeated fragmentation alone did not require implicit siblings or a new active cap within these inlets. Keep explicit safety limits. Larger dimensions and low ceilings could change that conclusion.
15. **Regional vegetation.** Cost justifies research. No measured fidelity basis for coarse attenuation, directional permeability or vegetation aggregation.
16. **Optimization.** No production optimization justified. The unchanged transfer count under doubled height makes filtering inactive exchange candidates the strongest isolated test before packing.
17. **Persistence.** Supported as a bounded research reference with reusable immutable reads. Unsupported as a general large persistent tick solver. Dense ownership, rebuilds and substantial external forcing remain unresolved.
18. **Smallest next step, pending authorization.** Measure one exact active-edge mask including its construction against the existing E controls on sparse, dense, checker and clearing fixtures. Require identical outputs, exposure, accounting and restoration. Defer localized reconstruction, empty-root skipping, mixed subdivision, tolerant merging, configurable work budgets, solver selection and storage changes.

**Independent dispositions.** Structural correctness supported on tested cardinal grids. Behavioral equivalence supported for same-pitch controls, conditional for coarsening, unsupported for generalized realism. Traversal plateau supported. Environmental cost still grows with distance. Bounded memory supported inside the declared limits. Uniform speed superiority inconclusive. Interactive inspection supported for the tested presets.

## Verification and archive

[Solution](evidence/sandbox.4b-s/build.txt) and [viewer](evidence/sandbox.4b-s/viewer.txt) builds were clean. [Regression log](evidence/sandbox.4b-s/regression.txt) covers 176/176 groups, independent occupancy, wind, active flow, response and thermal integrations, original and expanded sandbox replays, 4A 4,300,438 checks, 4B 2,132,448, 4B-D 4,515,650 plus 5,538 attribution assertions, and 4B-R 5,304,642 across 190 traversals. Archived 4A, 4B, 4B-D and 4B-R replay files matched byte for byte. [Scaling checks](evidence/sandbox.4b-s/verify.txt) passed 1,700,678 and [diagnostics](evidence/sandbox.4b-s/fidelity.log) 3,816,877, many of them repeated sample or step assertions.

The [runner](../scripts/Run-Sandbox4BS.ps1) and [quick start](Scaling-QuickStart.md) reproduce the scaling suites and plots. Earlier suites used Run-Sandbox4A and Run-Sandbox4B Verify, Check-Sandbox2, Check-Thermal, Run-Sandbox4BD Verify and Diagnostics, and Run-Sandbox4BR Verify and Lab, all in scripts with fresh outputs.

**Workers** used 3/48 canonical, 8/12 scaling, 2/8 diagnostic and 2/6 rendered performance hosts. No canonical replacements. The first [screen archive](evidence/sandbox.4b-s/initial-screen.zip) predates extra peak, expiry and proof counters. The first diagnostic [stopped](evidence/sandbox.4b-s/diagnostic-stop.txt) because the distinct resolution geometry inherited the original post identifier. The rerun gave it a separate identifier, preserving the original flux assertion and thresholds. The canonical rounds preceded these diagnostic and presentation changes. The first [lab timings](evidence/sandbox.4b-s/initial-frames.json) preceded post alignment in the viewer.

[Headless](evidence/sandbox.4b-s/headless.json) and [rendered](evidence/sandbox.4b-s/rendered.json) deterministic fields and tracks agreed. [Frame intervals](evidence/sandbox.4b-s/frames.json) on RTX 4070 Ti SUPER, 1440 × 930, VSync disabled, capped at 60 FPS, had medians near 16.67 ms for each preset after 30 settling frames and 120 timed intervals. This clears the 33.3 ms presentation target for cached field inspection. It excludes rebuilding on parameter changes. The [forest](evidence/sandbox.4b-s/Forest.png), [clearing](evidence/sandbox.4b-s/Clearing.png), [checker](evidence/sandbox.4b-s/Checker.png), [posts](evidence/sandbox.4b-s/Posts.png), [channel](evidence/sandbox.4b-s/Channel.png), [aligned](evidence/sandbox.4b-s/Aligned.png) and [staggered](evidence/sandbox.4b-s/Staggered.png) captures show a smaller inspectable slice. No production default, persistent streaming framework, packed field or subsequent checkpoint was introduced.
