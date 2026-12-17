# Sandbox.6A-C | Where accumulated smoke can condense

16 December 2026 · [Plan](Sandbox.6A-C-plan.md) `e9b407d` · implementation `f004627` · [verification corrections](Sandbox.6A-C-verification-note.md) and disturbance archive `41fee37` · [Lab guide](Smoke-QuickStart.md) · [Time sequence](evidence/sandbox.6a-c/sequence.html) · [Raw evidence](evidence/sandbox.6a-c/)

**The original cubic simulation reached a 2.5 m layer and never merged during emission.** Its concentration still changed steeply with height after 120 seconds without a source. C3 combined horizontally compatible samples at separate heights. As input rose from 108 to 2,048 U, its record count fell from 10,484 to 7,040. At the end of emission it used 26% less live owner memory than the original adaptive control and took about 57% less time for the final 12 seconds of complete work. Dense C0 still owned much less memory. Keep C3 for bounded comparisons, alongside C0 and C1. Park forced cubic C2.

| C1 at 1,024 s | C3 at 1,024 s |
|---|---|
| ![Original adaptive section](evidence/sandbox.6a-c/c1-1024-section.png) | ![Four-plane profile section](evidence/sandbox.6a-c/c3-1024-section.png) |
| ![Original cubic wireframe](evidence/sandbox.6a-c/c1-1024-wire.png) | ![Violet slabs around a detailed plume](evidence/sandbox.6a-c/c3-1024-wire.png) |

## Sequence and controls

Accept [6A](Sandbox.6A.md) within its limits. The prior 48 s trial stopped at 96 U, .75 m, 204 S2 splits and zero merges. It showed a 23.6–26.6% replay saving, 4.22× live owner cost, about 52.5% of owner bytes in contacts, worse maximum synchronous latency and a 1.872 m clearance centroid miss. It established short homogeneous extent behavior only. This checkpoint changes no wind, occupancy, thermal or production default. The synthetic rise rule has no pressure or buoyancy solver.

1. Ran [C0 and C1](evidence/sandbox.6a-c/controls.json) before implementing C2 or C3. [Control changes](evidence/sandbox.6a-c/control-diff.txt) · [hashes](evidence/sandbox.6a-c/control-hashes.json). Extended safety bounds and attached passive observers. C0 is S0, the independent 32³ neighbor calculation. C1 is S2, the 4 m → 1 m → .25 m adaptive owner. The unchanged [6A model](Sandbox.6A-plan.md) uses a .375 m-high four-site source at 2 U/s. Six-face frozen transfers, a 1.5 m/s preferential rise impeded by receiving concentration and diffusion accumulate smoke while spreading it. Signed integer lattice addresses, half-open support, shared area and audited solid displacement remain in force.
2. Both alternatives triggered. The existing trajectory had loaded groups failing the span limit and vertical variation. Ran [C2 and C3](evidence/sandbox.6a-c/alternatives.json) against saved full-resolution observations from the first run. The temporary double arrays on disk (616,562,688 bytes) were comparison scratch and were removed. The archived summaries and implementation reproduce the experiment. No candidate initializes a dense fine simulation. Test expansion and display buffers are separate consumers.
3. Matched .025 s requests, 47,040 steps per lane. Stop input at 1,024 s, redistribute until 1,144, then apply 1/s loss to 1,176. No external influence. Top contact is .01 U in the top meter. Layer depth counts contiguous quarter-meter planes downward from the ceiling with ≥50% of area at ≥.10 U/m³. A loaded merge needs ≥.10 U/m³ **mean**. This event definition allows individual profile planes below threshold. Filled volume counts qualifying locations throughout the room. Rendering has an independent opacity scale.

[Quantity](evidence/sandbox.6a-c/mass.svg) · [Depth](evidence/sandbox.6a-c/depth.svg) · [All first sampled depths](evidence/sandbox.6a-c/depths.csv) · [Records against depth](evidence/sandbox.6a-c/records.svg) · [Resolution](evidence/sandbox.6a-c/sizes.svg)

| First sampled depth | C0 s | C1 and C2 s | C3 s | C1 records | C3 records |
|---|---:|---:|---:|---:|---:|
| .25 m | 11 | 11 | 11 | 9,836 | 9,836 |
| .50 m | 17 | 17 | 17 | 10,592 | 10,592 |
| .75 m | 29 | 29 | 29 | 11,096 | 11,096 |
| 1 m | 54 | 54 | 53 | 13,364 | 10,724 |
| 1.25 m | 101 | 100 | 97 | 13,616 | 9,056 |
| 1.50 m | 174 | 174 | 171 | 13,616 | 9,296 |
| 1.75 m | 280 | 280 | 276 | 13,616 | 8,336 |
| 2 m | 420 | 419 | 415 | 16,640 | 7,520 |
| 2.25 m | 596 | 596 | 592 | 16,640 | 7,040 |
| 2.50 m | 811 | 811 | 807 | 16,640 | 7,040 |

All reached the top meter criterion at 3 s. The two captured lanes first fully covered the ceiling at 18 s. The integer descent timing differences met the gate. No lane reached 2.75, 3, 3.25, 4, 4.25, 6, near-full 7.75 or 8 m. The simulations stopped at the time limit. More smoke continued to accumulate above the front. C1 had a mean of 4 U/m³ over the room but 31.22 at the top plane, a peak of 31.60 and 1,531.63 U in the upper meter. At 1,024 s about 185.56 m³ exceeded threshold including the narrow plume. A bright ceiling alone does not establish deep coverage.

## Why the cubes stayed fine

[Splits and merges](evidence/sandbox.6a-c/changes.svg) · [Rejection reasons](evidence/sandbox.6a-c/holds.svg) · [Vertical structure](evidence/sandbox.6a-c/profile-end.svg)

C1 examines direct children every half second after 1.5 s dwell. A group needs a concentration span ≤.001, clean geometry, no source, no outstanding gradient request and no concentrated incoming demand. Counts below overlap. Vertical and horizontal tests compare samples on common axes within the same sibling group. The whole span is the actual gate.

| Second | Direct groups | Vertical | Horizontal | Gradient | Incoming | Source | Nested | Eligible at inspection |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| 48 | 196 | 196 | 196 | 180 | 160 | 4 | 8 | 0 |
| 100 | 208 | 208 | 208 | 200 | 160 | 4 | 8 | 0 |
| 419 | 256 | 256 | 228 | 252 | 192 | 4 | 8 | 0 |
| 1,024 | 256 | 256 | 256 | 252 | 164 | 4 | 8 | 0 |
| 1,144 | 208 | 208 | 0 | 192 | 0 | 0 | 4 | 0 |

At 1,024 s all 256 direct groups were geometrically eligible. None passed concentration compatibility. 212 had loaded means. No solid or cooldown rejection then. Every root had nested detail. There was no unsupported shape in the cubic control. The incoming diagnostic includes internal child transfers, which can keep a vertically loaded group busy even with a smooth horizontal profile. Raising the incoming limit alone could not have released these groups.

C1 held 16,384 fine and 256 meter records with 264 branches. Its bottom covered plane had 1,024 fine records and the nine planes above had 9,216 fine samples. The source stayed fine. The data cannot identify the minimum necessary detail, but C3 demonstrates horizontal redundancy. C1 lost no records upon crossing 1 or 2 m. No loaded meter or 4 m merge occurred. There was no meaningful first depth for C1.

After removal C1's centroid rose from 7.29845 to 7.32307 m while its top horizontal coefficient of variation dropped from .00478 to 1.76e−6. Its 52 merges through 1,144 s processed only .01190 U combined. Four roots remained nested. The remaining 208 direct groups still failed vertically even with zero horizontal rejections. At the endpoint the top plane mean was 31.435 and the lower covered plane about .361. This is a bounded settling observation. Exact equilibrium remains unproved. C1 reached eight roots during decay at 1,157 s with about .00463 U remaining. Total quantity reached zero only through explicit decay and retirement.

Every second of each run includes cumulative and new topology events, active, empty, root, meter and fine counts, branches, mass, profiles, coverage, capacity, elapsed and allocation fields. Inactive and nonempty counts are the complements within authoritative records. Groups describes the latest pre-merge cubic inspection. Existing profile families are outside that cubic test. EstimatedBytes is a layout estimate, calibrated by retained measurements at selected times. MergedMass accumulates quantity processed by events and can count the same material again. It is not the amount currently in condensed leaves.

## What the alternatives changed

[Implementation](../src/Spatial.Smoke/Profiles.cs) · [Contacts and prediction](../src/Spatial.Smoke/Adaptive.cs) · [Observation](../src/Spatial.Smoke/SmokeView.cs)

**C2.** Allow a loaded direct meter with every child ≥.10, span ≤6 and ≤60% of mean, clean geometry, no emitter and bounded excess child input within each horizontal plane. Reopen on localized receipt, loss of coverage, a strong horizontal jump or a deposit. The central trajectory never qualified for a forced merge. It reproduced C1's counts and errors. This is a negative result for useful natural compression. The forced rule did activate in separate tests below.

**C3.** Test four planes independently in each direct meter family. Each plane must lie on one side of the threshold and have span ≤.02 + .08 times plane mean. A source pins fine detail. Replace all 64 cells together with four aligned 1 × .25 × 1 m records of summed quantity. A zero family can still retreat cubically. The shape retains the vertical distribution including empty planes within a partly filled meter. A profile keeps its quarter-meter step bound. Use the smaller tiled face for area, normal extent for center distance and actual height in point, region, volume, ceiling, displacement and moment calculations. A slab's lateral face is .25 m² and its top is 1 m². Every tile has one owner pair. The branch contributes zero mass.

Restore the four planes to 64 fine children before a local deposit or significant horizontal jump or localized receipt. The distribution per plane is then uniform. Lost horizontal differences cannot be recovered. The incoming heuristic compares the largest quarter-square share times 16 against total incoming rate over .05 s. The allowable excess is .004 + .04c for C3 and .08 for C2 in U/m³. C3 tolerates vertical jumps because each vertical interval survives. A lateral jump above .06 + .15 times the higher concentration requests fine detail. This bounded estimate does not sum every possible coincident subface. Rebind and reevaluate after a split. All current contacts are still globally reconstructed.

At **54 s and 1 m** C3 first condensed loaded groups. Four of 48 cumulative conversions qualified. At 1,024 s it had 168 conversions, 72 loaded, zero immediate reopens, 6,144 fine, 640 slabs, 256 meter leaves and 264 branches. The front retained fine vertical spacing, with only 256 individual quarter-square cells on the bottom covered plane. The interior still held the fine central plume. By 1,144 s 1,024 slabs and 256 meter leaves remained, with 104 cumulative loaded events, eight reopens within half a second and no fine leaves. The clear tail retained height until the residual retired. The 264 subsequent empty merges returned C3 to eight roots.

All 272 central profile conversions together reassigned 2.607 U within planes (half L1, counted per event). The largest single event moved .05317 U, changed a local concentration by at most .27256 U/m³ and changed the declared quarter-path opacity proxy by at most .01758 against a .10 limit. Absolute single-event vertical moment shifts stayed below 1.1e−14 U m. This proxy cannot certify perception through a long optical path.

## Independent verification and local disturbance

[Manufactured controls](evidence/sandbox.6a-c/shapes3.json) · [Accuracy and original failures](evidence/sandbox.6a-c/accuracy.csv) · [Centroid](evidence/sandbox.6a-c/centroid.svg) · [Profile errors](evidence/sandbox.6a-c/profile.svg) · [Original clearance](evidence/sandbox.6a-c/tail.json)

* Fully uniform layers with an additional fine .25 m front gave exactly 1,024, 1,088, 1,152, 1,216 and 1,028 **filled** C1 leaves for .25, 1.25, 2.25, 3.25 and 4.25 m. Whole uniform 1–4 m controls without the front reduced to 64, 128, 192 and four loaded cubes. The tests age groups artificially and inspect before transport. A narrow detailed plume survived. With strong vertical bands C1 retained 16,388 total leaves, C3 needed 1,028 and preserved every concentration exactly. The decimal ramp differed by 2.22e−16 under C3. C2's 256 identical forced meter merges each moved .05 U, lowered the moment by .03125 U m and shifted peak local concentration by .15. Their combined moment displacement was −8 U m. Forced redistribution can introduce downward movement.
* A 64 U inventory in the top or bottom quarter of a 4 m cube has centroid 3.875 or .125 m. Flattening to 2 m shifts either by 1.875 m. Uniform and opposing end bands both center at 2 m despite a local error of 7 U/m³ for the bands. A first moment alone cannot reconstruct that profile. In the replicated 76 s case C1 had eight roots and 1.87226 m error at 72 s. C3 kept 816 slabs and missed by .0000925 m there. Homogeneous collapse explains the scale and sign of the original failure. Subsequent exchange also changes the center.
* In the long run C1 and C2 missed centroid and first moment versus C0 at seconds 1,157–1,167, with 1.87225 m maximum height error. C3 passed all sampled gates against C0. It disagreed with C1's centroid and moment at those same 11 times. All passed the separate height gate at ≥.01 U. Maximum centroid error against C0 above that floor was .01030 m or less. Keeping heights removed the concentrated tail error. It did not demonstrate better general concentration fidelity.
* C1 versus C3 maximum whole-room MAE was .000702 versus .00900 U/m³, loaded MAE .00116 versus .03141, local and seam error .04588 versus .27821 and maximum plane-mean error .00393 versus .00421. Boundaries differed by at most .25 m and top coverage by .007813 fraction. No sampled concentration gate failed. Compare absolute values to the intended consumer tolerance before selecting the approximation.
* All independently expanded inventories met the original 1e−9 × max(1, supplied U) gate. Largest observed absolute residual across the central trajectories was below 5.72e−8 U. C3 at retirement charged approximately 2,047.99999990 U dissipated and 9.93e−8 U retired. There was no uncharged deletion, negative mass, duplicate support, sealed passage, post-removal supply, held-view change or silent unknown acceptance in the checks.

[Edit replay](evidence/sandbox.6a-c/disturb.json) · [Per-event losses](evidence/sandbox.6a-c/transitions.json) · [Local errors](evidence/sandbox.6a-c/disturbance.svg)

At 128 s move the original source, add another, remove the first, insert and clear a solid meter, pulse the former obstruction and stop input. Each action is .25 s apart. The inserted block displaced 3.82088 U for C1 and 3.82796 U for C3. Restore creates clean air. The surrounding 3 × 2 × 3 m probe box had maximum concentration errors .00413, .02986 and .19048 U/m³ for C1–C3. Two C2 events after the edit shifted a combined .01870 U and increased vertical moment .00242 U m. The largest opacity change was .01431. C3's 150 post-128 s conversions reassigned .23868 U with maximum opacity change .01616. All disturbance samples met local peak criteria.

The composite event touched unrelated records through global scans. C3 made 85 splits and rebuilt 2,168,732 contacts in total. Counts peaked at 13,007 records and ended at 5,291. The edited probe itself stayed fine through 135 s. In a separate isolated pulse at signed tick (−14,31,−14) inside an actual loaded slab, a single split restored local detail before adding .05 U. It rebuilt 27,840 contacts. First sample 9.93849 versus 9.95632 U/m³. The slab was back at the 1.525 s sample. Reactivation is spatially local in authority and global in connectivity maintenance.

## Volume, boundary and storage

[Fixed-area table](evidence/sandbox.6a-c/fixed.csv) · [Live storage](evidence/sandbox.6a-c/memory.svg) · [Advancement](evidence/sandbox.6a-c/advance.svg) · [Natural threshold surface](evidence/sandbox.6a-c/front.svg) · [C3 activity](evidence/sandbox.6a-c/work.svg) · [Memory worker 1](evidence/sandbox.6a-c/owner1.json) · [Memory worker 2](evidence/sandbox.6a-c/owner2.json)

Load a horizontal layer at 1 U/m³ by populating fine support only in the manufactured region. Hold threshold area at 64 m². Pack compatible families, take one .025 s step, publish, query and pulse. Five samples per depth per process, reversed lane order. The table reports pooled descriptive medians here only. Full-depth natural behavior and timing gates use separate workers.

| Depth m | C1 packed → first advance | C3 packed → first advance | C3 significant links before step | C3 first step ms |
|---|---:|---:|---:|---:|
| .5 | 4,292 → 4,292 | 452 → 452 | 128 | .015 |
| 1 | 260 → 8,324 | 452 → 4,484 | 256 | 1.613 |
| 2 | 260 → 12,356 | 644 → 4,676 | 512 | 1.671 |
| 3 | 260 → 16,388 | 836 → 4,868 | 768 | 1.717 |
| 4 | 8 → 20,672 | 1,028 → 5,312 | 1,024 | .899 |
| 6 | 260 → 28,736 | 1,664 → 5,696 | 1,536 | .771 |

Uniform concentration still produces preferential upward flux. Equal incoming and outgoing can yield tiny net change. At .5 m the front already had fine vertical support within a meter. Deeper aligned layers also triggered refinement below the front. C1 reopened much of the interior. C3 preserved vertical interfaces, with significant flux counts growing with depth even at fixed boundary area. Initial capacity depends on the fine seed and contact history. C3 live bytes at 6 m reached 5.77 MB despite just 1,664 packed leaves. The timing reversal at 4 m warrants caution about runtime and topology effects. No general boundary-only scaling claim. The experiment holds horizontal shape and source count fixed. It cannot isolate arbitrary shape complexity or multiple-source scaling.

In natural C1, 49,428 contacts at 1,024 s fell to 39,420 at 1,144 s. Above 1e−6 U/s the count fell from 45,728 to 5,912. C3 went from 21,636 to 3,624 contacts, with 19,404 then 716 above the floor. All 1,280 C3 leaves were still transfer-active at 1,144 s. At 1,157 s none of the C3 contacts exceeded the floor and all leaves still had nonzero activity. Threshold interface area omits exterior walls. Dense lanes have implicit connectivity, so zero in explicit contact fields means unavailable for them. No sleeping was introduced.

### Who owns the bytes?

Two independent processes sample live managed differences after collection with a single owner and then an additional immutable publication. The timed trials never force collection. Values below are decimal MB, rounded. Timing and adaptive capacity estimates are independent of the display. Live differences are subject to small collection noise.

| Time | C0 owner | C1 owner | C3 owner | C1 view | C3 view |
|---|---:|---:|---:|---:|---:|
| 8 | .591 | 2.495 | 2.495 | .638 | .638 |
| 48 | .591 | 4.329 | 4.070 | .937 | .780 |
| 512 | .591 | 4.923 | 3.698 | 1.163 | .544 |
| 1,024 | .590 | 4.923 | 3.640 | 1.163 | .529 |
| 1,144 | .590 | 4.522 | 2.949 | .953 | .089 |
| 1,176 | .590 | 2.889 | 2.758 | <.001 | <.001 |

C0 uses 8 bytes of mass, 8 of delta and two single-byte flags per location, plus array headers and owner. A complete observation added 1.049 MB. C1 at 8 s had 8,576 leaves and 136 branches. Its approximately 291 B/leaf includes 1,310,720 B of contacts (152.8 B/leaf), about 976 kB in 8,712 node objects at estimated 112 B each and the remaining ~208 kB in arrays, references, lists, root lookup, emitter collection and owner. Only 68,608 B is leaf mass. The object estimate includes coordinates, extent, area and volume, child reference, age, flags, mass, cached concentration and transport/prediction scratch. The live leaf list and branch list retain their maxima. History copies cells and builds a spatial lookup for adaptive views. These categories overlap the object totals and must not be added again.

C1 peaked at 16,640 leaves, 16,904 sites, 49,428 links. C3 peaked at 11,396 leaves and 34,560 links. Both exceeded the 32,768 slot threshold and retained **65,536 × 40 = 2,621,440 B** through retirement. Sampled live peaks were about 4.92 and 4.07 MB respectively. Peak simultaneous ownership between samples was not directly captured. C3 at 1,024 s saved 57.7% of records and 26.1% of owner bytes against C1. It still needed 6.2× C0's live storage. Every historical view has its own lifetime.

At 8 s, 23,880 of C1's 26,376 used contacts were equal-size. At 1,024 s, C1 had 47,316 regular and 2,112 mixed links. C3 had 19,476 same-shape and 2,160 mixed. All are in known clear air. Solid interfaces carry no explicit transport links. Equal size is an upper-bound proxy for predictable connectivity. Omitting all regular entries would remove 1,892,640 and 779,040 B of **used** slots respectively. Remaining used slots would occupy 84,480 and 86,400 B. Existing untrimmed arrays would save zero until resized. Mixed relationships require area and neighbor proof but might also be derivable. No optimized implementation, lookup cost, separate irregular blocker count or net saving is established.

## Scalar Release cost

[Worker 1](evidence/sandbox.6a-c/cost1.json) · [Worker 2](evidence/sandbox.6a-c/cost2.json) · [Worker 3](evidence/sandbox.6a-c/cost3.json) · [All window summaries](evidence/sandbox.6a-c/costs.csv) · [Machine](evidence/sandbox.6a-c/cpu.json) · [Runtime](evidence/sandbox.6a-c/dotnet.txt)

Single-threaded smoke on a Ryzen 7 7800X3D. Five counterbalanced windows per lane per independent process, duplicate C0 (R), bounded stabilization from the frozen plan. All warm checks passed. Largest early/late drift 4.55%, largest duplicate gap 1.83%. Material floor 10%. Each entry below gives the three separate medians in milliseconds per **12 simulated seconds**.

| Start | C0 | C1 | C2 | C3 |
|---|---|---|---|---|
| 0 | 159.45 / 171.13 / 157.53 | 85.02 / 82.25 / 84.45 | 84.73 / 81.59 / 85.12 | 84.87 / 81.77 / 84.68 |
| 512 | 168.43 / 182.09 / 169.37 | 169.55 / 161.86 / 172.93 | 170.00 / 163.40 / 171.38 | 76.56 / 73.43 / 79.11 |
| 1,012 | 168.83 / 179.87 / 166.27 | 166.68 / 160.73 / 172.35 | 168.15 / 162.02 / 173.10 | 71.41 / 68.82 / 73.76 |

Each replay advances 48 × .25 s using native stable subdivision (384 substeps), publishing, reading a point and integrating a box at every request. Startup includes creation and source registration. Later trials start from deterministic native preconditioning and restore identical ordered support before timing. Worker 1 spent 3.24 s preconditioning C3 through 512 s and a further 2.47 s reaching 1,012. Late restoration added 1.01–1.71 ms per C3 replay and 2.55–2.62 ms for C1 outside the live workload. Raw setup and first trials are retained. Only the first trial in a fresh process experiences that process's full cold start. First C1 startup trials ranged 81.64–172.84 ms with order effects.

C3 and C1 were practically tied at startup. C3 saved 54.25–54.85% against C1 in the middle and 57.16–57.20% late. Late savings versus C0 were 55.64–61.74%. C2 delivered no material advantage. The windows do not constitute a warmed canonical measurement of the full 1,176 s trajectory.

| Late window | Elapsed ms/s | Process CPU ms/s | Equivalent ms at 60 Hz | Mean .25 s advance ms | Worst advance / whole operation ms |
|---|---:|---:|---:|---:|---:|
| C0 | 13.86–14.99 | 14.32–15.63 | .231–.250 | 3.08–3.16 | 4.35 / 4.88 |
| C1 | 13.39–14.36 | 14.32–15.63 | .223–.239 | 2.93–3.13 | 6.57 / 6.92 |
| C3 | 5.73–6.15 | 6.51 | .096–.102 | 1.28–1.36 | 2.52 / 4.15 |

CPU time is coarse process accounting, including runtime threads. The 60 Hz equivalent amortizes elapsed only. In the late C3 window publication cost 6.21–7.45 ms, point reads .007–.010 ms, region reads .90–1.04 ms and allocation 25.39 MB per replay against C1's 55.85–55.86 MB. Across the five late windows C3 recorded 21–22 gen0, 20–22 gen2 and 2.35–5.13 ms total pauses per worker. Last-GC large-object observations reached 34.46 MB and include unrelated capacity in the process. Neither these nor allocation traffic measure live field size.

Instrumented worker 1 late C3 spent 46.83 ms on face evaluation including prediction, 10.44 on commit, 3.62 on inspection, .443 on merge checks and .072 on source. C1 spent 107.25, 24.17, 7.52, .131 and .082 respectively. These windows had no connectivity change. Early C3 spent 16.49 ms rebuilding and .083 ms splitting. Early C1 spent 16.68 and .082 ms. Distinct diagnostic runs should not be added to canonical elapsed.

The matched .025 s instrumented trajectories give phase context. C1 versus C3 summed advancement times in ms were 118 / 90 for seconds 1–8 including rise, 428 / 417 for 9–48 including lateral spreading, 13,740 / 6,867 during subsequent accumulation and descent, 1,425 / 157 during redistribution and 94 / 29 during decay. This includes diagnostic checks inside the owner and excludes observation processing. Counts over complete C1 and C3 trajectories were 2.078 and 1.015 billion evaluated contacts including prediction passes. C3 rebuilt more contacts cumulatively (1.749 vs 1.522 million). Global rebuilds remain a cost even when the represented field is smaller.

## Laboratory and visual review

[Launch and controls](Smoke-QuickStart.md) · [Paired timeline](evidence/sandbox.6a-c/sequence.html) · [Synchronized cuts](evidence/sandbox.6a-c/compare.png) · [Overhead](evidence/sandbox.6a-c/rendered-cost.json)

![C3 accumulation](evidence/sandbox.6a-c/c3-1024.png)

The former column projection fixed the viewing direction and could not reveal depth ordering or interior occlusion. The new [display shader](../tools/Spatial.Viewer/SmokeVolume.gdshader) marches 80 samples through an atlas expanded only for presentation. Soft attenuation and animated shading are cosmetic. A shared simulation clock drives comparison. Raw cuts, topology and work views read owner observations. Full-volume wire mode suppresses coincident identical edges. Slice mode is easier to read. The room supports manual emission, explicit removal without loss, pause and single-step, creation and movement, independent decay, measured speed, orbit and fly, wall and ceiling guides, cuts in two orientations, record inspection and optional diagnostics. The comparison starts a fresh synchronized set. The bounded session pauses at its safety limit.

Reviewed 89 rendered frames including [first contact](evidence/sandbox.6a-c/c3-0003.png), [full ceiling](evidence/sandbox.6a-c/c3-0018.png), [first loaded conversion](evidence/sandbox.6a-c/c3-0054-3d.png), [2 m](evidence/sandbox.6a-c/c3-0415-section.png), [raw peak stage](evidence/sandbox.6a-c/c3-1024-raw.png), [pulse](evidence/sandbox.6a-c/c3-pulse.png), [removal](evidence/sandbox.6a-c/c3-1025.png), [redistribution](evidence/sandbox.6a-c/c3-1144-work.png), [fading](evidence/sandbox.6a-c/c3-1148.png) and [retirement](evidence/sandbox.6a-c/c3-1176.png). There is no C1 loaded merge capture or 3/4 m stage because these events did not occur. The pulse branches from a separate 128 s run.

* The plume has an axial shape. The raw front is stepped. No separate floating stacks, unexplained section seams, instant room equalization, reversed layer progression or sudden loss at removal were apparent. The layer appeared almost stationary after settling despite continued small exchanges. The 3D natural view can saturate to almost featureless white looking into the thickest layer. Reduce opacity and use raw sections.
* No obvious boundary jump between the 53 and 54 s images. Sparse snapshots and proxy opacity cannot rule out transient flicker, frozen appearance or a pop between frames. At high acceleration a one-second change highlight can be brief. The 3D wireframe can become crowded and drops segments with endpoints outside the viewport. Early preview framing clipped the floor and legend and was corrected before full capture. The sealed clear room has no interior barrier to inspect visually. Independent wall and edit tests supply that evidence.
* The scripted clicks exercised play, pause, step, cut, fly and orbit. Shared edits and selection were exercised on all synchronized owners. The long automated capture uses the same solver and sources in batches, bypassing live frame pacing. It verifies continuous emission beyond 48 s. It does not certify every free-flight gesture or sustained 32× responsiveness. Counters in captures include time spent between rendered samples.
* Over 30 paced volume frames with one .025 s request per frame after a pulse, C1 draw CPU averaged .37 / .86 ms with dashboard off / on. C3 averaged .26 / .89 ms. Wall elapsed per frame was about 16–17 ms under the 60 fps launch cap. These short sequential measurements include presentation scheduling, without isolated GPU completion timings. They are outside canonical simulation timings.

## Reproduction and limits

From the repository root, use a fresh output directory with the installed Godot .NET build and SDK. The [runner](../scripts/Run-Sandbox6AC.ps1) supports separate Verify, Bench, Lab and Report stages. Report only needs the built sample, input JSON and the captured PNGs to regenerate the sequence. Keep temporary space for the full control arrays.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6AC.ps1 -Phase All -Output artifacts/replay-6ac
```

[Solution](evidence/sandbox.6a-c/build.txt) and [Godot](evidence/sandbox.6a-c/lab-final.txt) built cleanly. [176/176 Release groups](evidence/sandbox.6a-c/tests.txt) passed, with [independent checks](evidence/sandbox.6a-c/history.log) for smoke, earlier wind and geometry, heat, interfaces, local reconstruction and transport. All 304 historical 6A room rows agreed excluding phase timers. During historical verification the first launcher passed a fixed 4 GiB as available host RAM to geometryD. The historical 35% reserve rule then rejected the run. Passing actual available RAM as the original script does fixed it. No new smoke budget was changed.

[Headless](evidence/sandbox.6a-c/headless.log) and [rendered](evidence/sandbox.6a-c/rendered.log) exited cleanly with identical JSON. All 24 positive-time central capture observations matched the independent extended counts, depth, inventory and transitions. Maximum plane average discrepancy 3.86e−13 U/m³ from different summation order. All 14 SVGs, four CSVs and HTML regenerated byte-identically and SVG XML parsed. [Hashes](evidence/sandbox.6a-c/verification.txt)

Consumed two extended workers, three integrated (edit, transition archive and tail), five targeted including three manufactured attempts and two headless diagnostics, two memory, three canonical timing and all four rendered launches including two previews and an unintended rendered duplicate. [Corrections and failures](Sandbox.6A-C-verification-note.md). Maximum reported successful console working set 124,870,656 B, rendered 332,447,744 B. Largest reported console allocation before serialization about 7.84 GB. Guards are sampled. Failed attempt peaks were not captured. Evidence under 32 MiB. Earlier regression tests, builds and regeneration were separate.

## Decisions

| Question | Disposition |
|---|---|
| 1. Original descent | Supported beyond 1 and 2 m. Unsupported beyond 3 or 4 in this schedule. |
| 2. Loaded cubic retreat during emission | Unsupported at every measured depth. |
| 3. Declining records during growth | Supported for C3. Absent for C1. |
| 4. Constraint | Vertical variation persisted after horizontal equalization. Refinement demand and cubic support also mattered. |
| 5. Forced averaging | Conservation supported. Useful general behavior inconclusive. No active benefit in the central room and measurable vertical shifts elsewhere. |
| 6. Layer advantage | Supported against C1 for loaded records, retained bytes and later complete windows. No early gain against C1 or memory win against C0. |
| 7. Vertical information | Supported for C3, particularly during clearance. The original C1 gate still fails. |
| 8. Reactivation | Supported locally. Global connection repair and delayed recondensation after composite edits remain. |
| 9. Boundary versus volume | Boundary-only scaling unsupported. Through-flow, height count, history and local changes all cost work. General scaling inconclusive. |
| 10. Balance | C3 leads measured late advancement and overall window cost. C0 leads memory and remains the numerical reference. C1 remains a useful cubic control with smaller loaded local errors. |
| 11. Avoidable links | Most used slots were regular. Net recoverable memory remains inconclusive without a replacement. |
| 12. Visual inspection | Supported within the prototype. Slices remain important under opacity saturation. |
| 13. Water | Membership, capacity curves and detailed interfaces merit separate [container experiments](ENVIRONMENTAL_WATER_VOLUMES.md). Hydraulic correctness is untested. |
| 14. Next step | Sufficient evidence for a separately authorized one-aperture versus sealed comparison. Require prescribed exterior, displacement, replacement, opposing flow and clearance audits. No ventilation result here. |

Stop at 6A-C. [C4 and future smoke studies](ENVIRONMENTAL_SMOKE_RESEARCH.md) remain proposals.
