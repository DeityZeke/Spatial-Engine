# Sandbox.4B-G1A — Which wind response should be authoritative?

| Measurement · E16 | A0 existing reference | A1 normalized authority | A2 structural eligibility |
|---|---:|---:|---:|
| Paired outlet below → above cutoff | (0,2) → (1,1) | (1,1) throughout | (1,1) throughout |
| Maximum perturbation amplification | 1.19×10⁷ | 1.19×10⁷ | 1.19×10⁷ |
| Mirrored maximum relative error | 0 | 0 | 0 |
| Sealed geometry violations | 0 | 0 | 0 |
| Ordinary initial construction | 4.38 ms | 4.96 ms | 5.01 ms |
| Changed strength | 4.27 ms | 5.43 ns | 5.46 ns |
| Raw sample | 11.07 ns | 23.69 ns | 23.59 ns |
| Changing weather, integrated | 2,052 ms | 110 ms | 109 ms |
| Weather plus edits, integrated | 2,270 ms | 411 ms | 415 ms |
| Retained managed bytes | 2,128,784 | 801,424 | 811,504 |

| Measurement · E3 | A0 existing reference | A1 normalized authority | A2 structural eligibility |
|---|---:|---:|---:|
| Paired outlet below → above cutoff | (0,2) → (1,1) | (1,1) throughout | (1,1) throughout |
| Maximum perturbation amplification | 6.14 | 6.14 | 6.14 |
| Mirrored maximum relative error | 0 | 0 | 0 |
| Sealed geometry violations | 0 | 0 | 0 |
| Ordinary initial construction | 2.76 ms | 3.18 ms | 3.18 ms |
| Changed strength | 2.60 ms | 5.49 ns | 5.33 ns |
| Raw sample | 11.25 ns | 22.20 ns | 21.96 ns |
| Changing weather, integrated | 1,237 ms | 105 ms | 104 ms |
| Weather plus edits, integrated | 1,375 ms | 303 ms | 301 ms |
| Retained managed bytes | 2,128,784 | 470,800 | 470,800 |

**Recommend A1 for further uniform cardinal strength experiments.** It preserves the existing unit solve, removes strength-triggered routing changes and retains the direct block savings. Keep A0 selectable whenever the supplied-strength result is required. A2 isolates expiry sharing from the transfer cutoff but changes local E16 behavior substantially. Withhold adoption pending a gameplay decision about the changed recovery. No default changed.

[Plan](Sandbox.4B-G1A-plan.md) · [Evidence directory](evidence/sandbox.4b-g1a/) · [Lab instructions](WindWeb-QuickStart.md#recovery-eligibility) · [G1 limitations](Sandbox.4B-G1.md)

The tables compare dense A0 against direct 4³ blocks for A1 and A2. Timings cover the original +X workshop. Integrated elapsed time covers 45 simulated seconds per process. Amplification is the largest measured absolute vector error divided by the actual injected magnitude in the perturbation sweep. A0 and A1 share a unit solver. The manufactured cutoff test is separate. All safety and agreement claims below are bounded by the cases exercised.

## 1–4. What controls propagation?

All three policies use signed cardinal propagation, 1 m cells, the local F2 rules, six-cell access, two-plane anticipation and the selected recovery distance. Inputs use the same geometry and exposure. A0 rebuilds at a changed strength and reuses unchanged fields. A1 solves once at 1 m/s per dependency revision. A2 changes just the pair policy in the unit solve. See [exchange](../src/Spatial.Flow/WindExpansion.cs), [eligibility fixtures](../fixtures/Scaling/Eligibility.cs) and [observation handling](../fixtures/Scaling/Weather.cs).

**1.** A0 tests |difference| > 1e−9 before both transfer and expiry sharing. A pass can activate a previously inactive lane, alter the remaining restore duration, affect subsequent eligibility and change merging. Through-open geometry, live windows, restricted boundaries, roof exposure, capacity and the last-plane reset impose additional decisions. Strictly positive mixed transport gates recovery. Exact zeros, cancellation, equality flags and route partitioning can affect activity and classification. Summation order, conversion to Float32, anticipation and the inward 4× clamp are additional rounding sites. The fixed-decision recovery term is proportional to (inlet − mixed) / remaining. External supply and damping account for its sign. Their totals change when the decisions change.

**2.** A1 is acceptable provisionally for gameplay requiring predictable global strength variation. The unit response determines structure. An observation retains that immutable response and its own strength. Each raw velocity scales before interpolation with the 4× bound. At positive strength the response classification is retained. At zero known air becomes still. Solid and unavailable remain distinct. Scaling follows from this definition. It provides no independent evidence of physical accuracy.

**3.** The [two-lane runs](evidence/sandbox.4b-g1a/thresholdA.json) reproduce the historical Float32 result, then use adjacent binary64 speeds around 5e−10 m/s and reflected layouts. Below and at the boundary A0 emits normalized (0,2). Just above, a transfer of roughly 1.25e−10 allows recovery to produce (1,1). E16 restoration counts jump from 0 to 32. A1 and A2 retain (1,1) across external changes. Injecting near-equal fed inputs *inside* a unit solve still switches A1 sharing at the old condition. A2 shares even at equality with zero arithmetic transfer. Covered lanes did not restore. Simultaneous expiry and renewal were checked against the frozen incoming pair.

![Paired outlet](evidence/sandbox.4b-g1a/cutoff.svg)
![Recovery events](evidence/sandbox.4b-g1a/eligibility.svg)

**4.** A2 evaluates a face only if both lanes are open now and next plane and at least one window is live. Either strictly positive frozen input witnesses support. Share the later existing deadline simultaneously, without refreshing it. Transfer every nonzero difference divided by eight. Each lane has at most four neighbors, leaving at least half its positive input before restoration in exact arithmetic. Sharing alone supplies no transport. Restoration still needs positive mixed transport, a live eligible exterior lane and sky access. The deadline bounds propagation between independent obstacle exits. This separates sharing from the face magnitude test using existing state. Exact zero and underflow remain boundaries. This is a fed-flow test, with no proof of representation-independent connectivity.

## 5. Does A2 add recovery or change shelter?

Yes. The [unit comparisons](evidence/sandbox.4b-g1a/behavior.json) cover 23 fixtures at each distance. A1 reproduced all A0 unit samples and classifications exactly. Both direct readers matched their own dense samples, including the sampled off-center interpolation checks. The following four A2 E16 cases exceeded both the local 1% and whole-volume 0.1% RMS criteria.

| Unit scene | Peak m/s | RMS m/s | Restorations A1 → A2 | Expiries A1 → A2 | Merges A1 → A2 |
|---|---:|---:|---:|---:|---:|
| +X | 3 | 0.01545 | 20,971 → 21,801 | 1,646 → 1,898 | 945 → 989 |
| +X door open | 2.5 | 0.01383 | 20,970 → 21,801 | 1,645 → 1,898 | 915 → 959 |
| −X | 2 | 0.01235 | 33,956 → 35,505 | 2,679 → 3,240 | 1,160 → 1,233 |
| −Z | 2 | 0.01977 | 17,444 → 18,405 | 1,556 → 1,917 | 759 → 837 |

![Recovery and expiry](evidence/sandbox.4b-g1a/recovery.svg)

At +X, both policies changed 961 upstream anticipation cues for E16 and 862 for E3. In E16 the 1,728 still air cells stayed still, yet 568 classifications changed. Air cell counts with axial velocity below 0.9 m/s summed over planes increased from 6,051 to 6,124. Summed axial deficit rose from 4,136 to 4,158 and lateral magnitude fell from 1,433 to 1,431. Supply rose from 141.38 to 144.51 and damping from 193.94 to 197.08 in solver transport units. Extra recovery can damp accelerated flow too. The four cases gained no new moving cells and lost none. This does not justify every changed live route.

The central wall aperture reached 4 m/s, the closed center zero. In the E16 wall case, 49 cells remained below 0.9 at plane 12 and the last deficit occurred at 21. E3 had none at 12 and the last was at 10. These are wake cross-section proxies. The restricted duct had one positive opening cell, zero external recovery and 49 positive outlet cells under E16 versus 25 under E3. Preserve the [duct limitation](Sandbox.4B-F.md). All E3 unit comparisons stayed within both velocity gates. E3 is a shorter behavioral model.

The sealed wall and enclosed room had no detected leakage. Roof and withdrawal tests passed. Area error was zero. Maximum absolute unit balance residual was 2.64e−11 after prescribed input plus supply less damping, capacity loss, inaccessible transport and outlet. No nonfinite or over-limit raw velocity was found. A retained open observation survived closure, a distance change, unavailable publication and restoration. An unavailable response stayed unresolved even at calm.

## 6–7. Numerical sensitivity and symmetry

[744 perturbation records](evidence/sandbox.4b-g1a/perturb.json) · [Summary](evidence/sandbox.4b-g1a/stability.csv) · [264 transforms](evidence/sandbox.4b-g1a/symmetry.json)

**6.** All 292 preregistered small-error comparisons passed. The six scenes included the two problem directions, wall, posts, a cancellation control and sealed geometry. Perturbations at selected live sites covered both signs from 1e−14 to 1e−6, individual inputs, paired differences and matched transfer adjustments where applicable. Repeats reproduced sample bits and trace records. Reversing, regrouping, partitioning and shuffling the incoming sums gave zero peak published error here. These changes exercise one accumulation stage.

E16 amplified a roughly 1e−14 internal change into a 1.19e−7 m/s Float32 step, explaining the large ratio in the table. E3 small-case peaks were zero for A0/A1 and 1.25e−13 for A2. Across the whole sweep peaks were 1.38e−6 and 1.23e−6 m/s respectively. Up to 1,048 weak route records differed in one posts comparison. No ≥1% route, expiry, restoration, activity, still-state, split or merge differences appeared. The closed-wall cancellation control reached 2.38e−7 m/s, with divergence extending at most one plane. Ordinary small perturbations could leave weak differences up to 13 planes downstream. The deliberately constructed boundary shows why this finite result cannot guarantee stability for every input.

![Perturbation sweep](evidence/sandbox.4b-g1a/perturbation.svg)

**7.** Reflecting geometry and reversing the inlet produced identical mapped velocities. Yaw rotations of 90°, 180° and 270° at 5 m/s preserved exposure and produced peak errors relative to inlet of 7.45e−10, 1.39e−17 and 1.39e−17 for E16 A0/A1/A2. E3 maxima were 0, 0 and 4.44e−17. States, expiry, recovery, participation and mapped decision sets agreed. Only six comparisons had any velocity differences, involving offset and twin apertures at 180° and the dense forest at 90° or 180°. Maximum mapped supply and outlet differences in unit terms were 5.46e−13 and 2.51e−12. The differences are consistent with rounding. These tests do not isolate an individual instruction or tie break. The measured symmetries are behavioral. Turning the wind alone in a fixed asymmetric workshop is a different experiment.

![Mapped errors](evidence/sandbox.4b-g1a/transforms.svg)

## 8–10. The failed directions and what players would see

**8.** The [cardinal sweep](evidence/sandbox.4b-g1a/directionA.json) includes 16 strengths per inlet, from calm through 40 m/s. The old absolute cutoff changes which tiny differences can share a deadline. Exposure and downstream redistribution amplify those differences unevenly by direction. At 0.25 m/s, −X A0 recorded 33,333 restorations and 2,488 expiries versus 33,956 and 2,679 at unit. For −Z these were 17,122 and 1,472 versus 17,444 and 1,556. G1 isolated the cutoff mechanism. These counts cannot attribute each individual downstream change to a single face.

**9.** A1 supersedes that behavior for strength changes. It still differs from A0 by 1.5× and 2.5× inlet locally at 0.25 m/s for −X and −Z. At −Z, 5, 10 and 20 m/s still yield 1.25×, 1.25× and 2× peak disagreement respectively. Of 64 E16 comparisons per candidate, 20 A1 and 42 A2 cases failed at least one velocity gate against independent reconstruction. For E3 both passed all 64 with maximum relative error ≤4.27e−7. No general equivalence claim.

![Directional failures](evidence/sandbox.4b-g1a/directions.svg)
![Strength ramp](evidence/sandbox.4b-g1a/strength.svg)

**10.** The normalized responses look plausible in the inspected views and give continuous shape under a scalar ramp. Temporal evidence is stronger than the still captures. In the [0.25–20–0.25 m/s ramp](evidence/sandbox.4b-g1a/ramp.json), maximum 100 ms velocity changes were 2.07 m/s for all three on −X. On −Z the A0 maximum was 19.73 m/s versus 2.07 for A1 and A2. Dividing by successive positive inlet speeds exposed A0 shape changes of 2 and 2.50 versus at most 4.78e−7 for the normalized policies. These normalized changes are close to rounding precision. Either cached field can still differ from reconstruction by 40 m/s on this sweep. Door and abrupt input transitions are intentional discontinuities.

[Passive sheets](evidence/sandbox.4b-g1a/sheets.json) used 256 seeded points per configuration, seed 1729, 5.5 m upstream, including opening-aligned releases. Each 12 s case used identical sweeps, 10 Hz weather, 30 Hz consumption with four 1/120 s substeps, raw and smoothed queries. Schedules covered fixed, up/down, pulses, boundary steps including calm, and varying strength with opening at 3 s and closure at 8 s. Transit measures first crossing of the projected workshop face, including exterior bypass. A point stopped outside the field can count as stationary.

| Ramp endpoint | Opening | Bypass | Mean / median crossing s |
|---|---:|---:|---:|
| −X raw | 119 | 112 | 2.609 / 2.375 |
| −X interpolated | 118 | 125 | 2.680 / 2.400 |
| −Z raw | 141 | 94 | 2.296 / 2.283 |
| −Z interpolated | 155 | 101 | 2.322 / 2.317 |

At every matched observation the models agreed on passage, bypass, downstream, interior and stopped counts and mean and median transit. Peak differences from A0 were 0.219 mm in centroid, 0.239 mm in spread and 62.52 mm for one individual trajectory. There were zero attempted and accepted blocked crossings. One raw −X tracer was inside a newly closed door in each model. The edit engulfed the point without a crossing. A production consumer still needs an explicit policy for particles caught by changed geometry. Calm produced no tracer displacement. These sparse sheets can miss substantial local differences. The separate sealed controls carry the enclosure result.

Inspect [−X](evidence/sandbox.4b-g1a/MinusX.png), [−Z](evidence/sandbox.4b-g1a/MinusZ.png), [expiry](evidence/sandbox.4b-g1a/Expiry.png), [pair](evidence/sandbox.4b-g1a/Pair.png), [variable](evidence/sandbox.4b-g1a/Variable.png), [gust](evidence/sandbox.4b-g1a/Gust.png), [door](evidence/sandbox.4b-g1a/Door.png) and [calm](evidence/sandbox.4b-g1a/Calm.png). The wake and lateral activation check flags the A0 shape jumps. No comparable normalized ramp jump, stationary population flicker relative to the matched controls, axis bias on transforms, sealed filling or measured doorway leak emerged. A2 changed shelter on already moving routes. The captures cannot exclude transient visual flicker or certify every doorway trajectory. Viewer smoke is cosmetic and viewer dots use a lighter display step. Only the numerical sheets use the matched swept collision oracle.

## 11–12. Where the extra sample time goes

[Worker one](evidence/sandbox.4b-g1a/access1.json) · [Worker two](evidence/sandbox.4b-g1a/access2.json) · [Costs](evidence/sandbox.4b-g1a/cost.csv)

**11.** Each dense path reads the same unit response at 5 m/s into the same destination, 24 × 100,000 seeded positions per window, six windows per process and distance. E16 process means in ns per sample follow. These are cumulative alternatives.

| Access | Duplicate | Multiply | State and calm | Include bound | Wrapper | Batch |
|---:|---:|---:|---:|---:|---:|---:|
| 8.59 | 8.63 | 9.44 | 15.80 | 18.64 | 19.09 | 17.39 |
| 8.53 | 8.50 | 9.31 | 15.53 | 18.53 | 19.10 | 18.80 |

![Dense paths](evidence/sandbox.4b-g1a/attribution.svg)

Adding state and calm handling accounts for the largest step, then enforcing the speed bound. Multiplication alone cost about 0.8 ns. Common coordinate conversion and validity work are included in access. Wrapper cost above the bound path was small. These tests do not separate branch prediction, inlining and instruction layout. No code-generation or interface conclusion follows.

**12.** No consistent material semantics-preserving reduction was identified. Retain state, calm, validity and bound checks. Stop without an optimization candidate. The dense alternatives still offer lower lookup cost if ownership budgets allow.

| Distance and output | Initial ms | Edit ms | Raw ns | Interpolated ns | Initial allocation MB |
|---|---:|---:|---:|---:|---:|
| E16 A0 dense | 4.38 | 4.27 | 11.07 | 71.79 | 2.352 |
| E16 A1 dense | 4.44 | 4.28 | 18.93 | 86.01 | 2.353 |
| E16 A1 blocks | 4.96 | 4.90 | 23.69 | 107.65 | 1.943 |
| E16 A2 dense | 4.55 | 4.53 | 19.04 | 88.03 | 2.353 |
| E16 A2 blocks | 5.01 | 5.11 | 23.59 | 107.54 | 1.953 |
| E3 A0 dense | 2.76 | 2.66 | 11.25 | 73.55 | 2.353 |
| E3 A1 dense | 2.65 | 2.60 | 18.93 | 87.05 | 2.353 |
| E3 A1 blocks | 3.18 | 3.23 | 22.20 | 106.01 | 1.284 |
| E3 A2 dense | 2.66 | 2.63 | 19.33 | 88.48 | 2.353 |
| E3 A2 blocks | 3.18 | 3.28 | 21.96 | 104.52 | 1.284 |

Diagnostic estimates use the median of process medians of three windows. Edit includes invalidation and rebuilding. Interpolation includes a raw lookup. Reader estimates use a separate compacted live-heap delta with the writer gone, including retained geometry. A1 E16 reader payload was 769,744 bytes and A2 779,824. E3 both used 439,120. Dense payload was 2,097,152. A2 adds a policy flag and pair work, with no additional persistent lane array. Optional audit data are excluded. E16 block content accounts for 10,080 extra payload bytes. The measured differences between the two cached timings are too small to rank them.

## 13. Complete consumer cost

[Summary and gates](evidence/sandbox.4b-g1a/summary.csv) · Console [1](evidence/sandbox.4b-g1a/authority1.json), [2](evidence/sandbox.4b-g1a/authority2.json), [3](evidence/sandbox.4b-g1a/authority3.json) · Godot [1](evidence/sandbox.4b-g1a/host1.json), [2](evidence/sandbox.4b-g1a/host2.json), [3](evidence/sandbox.4b-g1a/host3.json)

Each row covers the same 45 s timeline with 512 consumers, 30 Hz sampling, 10 Hz strength updates and 691,200 positions. The console moves seeded queries independently of their result and accumulates the integration result against a published geometry tape. The separate headless Godot hosts include feedback into the original 320 + 192 particle positions, navigation, selection, environment publication and live edits. Rendering, comparison overlays and individual operation instrumentation are excluded. W0 holds inputs fixed, W2 varies strength and W5 adds 60 edits.

| Case | Console elapsed ms A0 / A1 / A2 | Console process CPU ms | Console allocated MB | Host elapsed ms | Host CPU ms |
|---|---|---|---|---|---|
| E16 W0 | 62.8 / 93.7 / 96.0 | 63 / 102 / 94 | 2.37 / 1.96 / 1.97 | 294 / 212 / 128 | 344 / 266 / 234 |
| E16 W2 | 2079 / 93 / 93 | 2125 / 94 / 94 | 1059 / 1.96 / 1.97 | 2052 / 110 / 109 | 2172 / 109 / 109 |
| E16 W5 | 2299 / 403 / 408 | 2320 / 422 / 406 | 1153 / 119 / 119 | 2270 / 411 / 415 | 2328 / 422 / 422 |
| E3 W0 | 57.8 / 85.9 / 87.9 | 55 / 94 / 94 | 2.37 / 1.30 / 1.30 | 61 / 104 / 102 | 63 / 109 / 94 |
| E3 W2 | 1274 / 84 / 88 | 1305 / 86 / 94 | 1059 / 1.30 / 1.30 | 1237 / 105 / 104 | 1297 / 109 / 109 |
| E3 W5 | 1380 / 277 / 276 | 1406 / 273 / 281 | 1153 / 78.4 / 78.4 | 1375 / 303 / 301 | 1453 / 313 / 297 |

![Changing weather](evidence/sandbox.4b-g1a/variable.svg)
![Integrated edits](evidence/sandbox.4b-g1a/integrated.svg)

Canonical elapsed and CPU figures are medians of three per-process two-window means. Warmup preceded the rotated forward and reverse orders. A0 has a duplicate for noise. Worst duplicate gaps for W0/W2/W5 were 8.07/1.64/4.68% for E16 and 20.75/4.51/2.88% for E3. Require a win against the faster control or a loss against the slower exceeding max(10%, twice noise) every round, with ≤15% drift. Both cached policies won W2 and W5. The smallest improvements across the two candidates and all rounds were 95.45% and 82.12% for E16, 92.80% and 79.41% for E3. E16 W0 lost at least 43% for the two block readers, roughly 31–33 extra milliseconds total. E3 W0 drift reached 17.38%, inconclusive. Host medians are supplementary single windows per process, particularly sensitive to startup in W0. Do not rank fixed host readers.

All methods build once on W0 with 1,349 unchanged acquisitions. W2 rebuilds fell from 450 to one, regional classifications from 1,656,000 to 3,680 and fine reads from 4,845,600 to 10,768. W5 builds fell from 490 to 61, classifications from 1,803,200 to 224,480 and fine reads from 5,275,112 to 656,664. The initial build and each observed edit still cost a solve. Changed strength alone reused the same response with no geometry work, full copy or reconstruction and zero steady managed allocation. These savings apply under the respective behavioral contracts.

Across measured console windows, A0 maximum Gen0/1/2 counts were 167/165/164 versus 18/17/16 across cached rows. Maximum accumulated pauses per window were 15.96 versus 3.86 ms. Hosts reached 166/165/164 versus 17/17/16 and 27.97 versus 2.51 ms total pause. Allocation is measured on the calling thread. CPU is process-wide. Collection and pause figures include runtime activity. They are neither worst individual pauses nor paced frame bounds.

Four-second auxiliary E16 W2 runs with 2,048 then 8,192 consumers took 199–208 and 247–248 ms for A0, 29.9–30.3 and 111.5–114.5 ms for A1. Both counts used one A1 preparation versus 40 A0. At 60 Hz weather and 30 Hz consumption A0 rebuilt 120 times with latest-value publication and 240 with mandatory publication. A1 retained one response under either rule. See the access files for both distances and A2. This is limited single-machine evidence on a Ryzen 7 7800X3D, .NET 11.0.1, Godot 4.7.2 .NET.

## 14–15. Disposition and limits

**14.** Prefer A1 experimentally where unit-authoritative gameplay is intended. Preserve A0 for exact historical behavior and as the independent control. A2 demonstrates a viable separation of expiry from arithmetic. Additional recovery and the four E16 outliers require independent acceptance. No automatic crossover, packing or runtime graph selection follows.

**15.** Resolve the acceptable local shelter and discontinuity envelope before generalizing. Preserve the internal cutoff and exact-zero caveats, the restricted duct limitation and scalar filtration follow-ups in the [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md). Future G2 must compare independent oblique solutions with blending across eight horizontal directions, including resultant magnitude, cancellation, openings, rotation, reversal and preparation cost. The [weather proposal](ENVIRONMENTAL_WEATHER_RESEARCH.md) defines an additional independent spatially varying control. Structural direction masks establish no such environmental response. Keep the [graph continuation tests](PERSISTENT_WIND_PROPAGATION_GRAPH.md) conditional.

## Verification and reproduction

Clean start `5464e59`. Frozen plan `91e5327`. The [first threshold worker](evidence/sandbox.4b-g1a/initial-threshold.log) reproduced both historical outlets then failed an overly broad renewal assertion. [Clarification](Sandbox.4B-G1A-plan.md#diagnostic-assertion-correction) `134e641` preceded the corrected test. It now derives expected sharing from the frozen pair. No candidate or acceptance gate was tuned. [Timed implementation](evidence/sandbox.4b-g1a/timing-revision.txt) `36a75a1`. [Completed implementation](evidence/sandbox.4b-g1a/revision.txt) `d6ea6ba`. The evidence commit contains this report.

- [Release solution](evidence/sandbox.4b-g1a/build.txt), [Godot](evidence/sandbox.4b-g1a/viewer.txt), [regressions](evidence/sandbox.4b-g1a/regression.txt), [F2](evidence/sandbox.4b-g1a/f2.txt) and [field checks](evidence/sandbox.4b-g1a/fieldsA.log) passed. Coverage includes 176/176 groups, independent consumers, thermal and sandbox scenes, historical 4A through F comparisons, G0 reconstruction and G1 threshold, proportions, invalidation and paths. Historical implementations remain available.
- [Headless](evidence/sandbox.4b-g1a/headless.json) and [rendered](evidence/sandbox.4b-g1a/rendered.json) output matched across 13 views. [Renderer diagnostics](evidence/sandbox.4b-g1a/renderer.json) are separate. Three CSVs and ten SVGs regenerated byte-identically in a clean directory and passed SVG parsing.
- G1A used 3/3 canonical, 3/3 integrated, 6/6 targeted including the stopped and headless runs, 2/2 sampling and 1/2 rendered workers. No timing retries. Builds, archived regressions and offline reporting were separate. [Replay script](../scripts/Run-Sandbox4BG1A.ps1) phases are Verify, Screen, Sampling, Bench, Replay, Lab and Report. Use a fresh directory. For offline regeneration use only Report with copied JSON and a Release build. The superseded failed assertion is recorded separately.
- Stop at G1A. The [environmental weather proposal](ENVIRONMENTAL_WEATHER_RESEARCH.md) is documentation only.
