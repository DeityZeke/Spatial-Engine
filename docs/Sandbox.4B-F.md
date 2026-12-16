# Sandbox.4B-F — Scalar wind efficiency, interaction filtering and recovery distance

[Preregistered plan](Sandbox.4B-F-plan.md) · [Lab guide](Scaling-QuickStart.md#scalar-recovery-lab) · [Evidence](evidence/sandbox.4b-f/) · [Matched rounds](evidence/sandbox.4b-f/timing.csv) · [Recovery profiles](evidence/sandbox.4b-f/profiles.csv)

**For review.** Separate two decisions. Masking inactive interactions preserves the existing field. Shortening the wake changes both its shape and how much wind the environment supplies or removes. Keep the accepted references and existing sampler. No default changed.

Start `718ffa7dc2a9d4c40b271f623b9e217bf60ad2ac`, frozen plan `73b419b`, tested implementation `f840a603e85d468b1fbab01862935b0052a2d0c6`. The evidence commit contains this report. Resolve it with `git log -1 --format=%H -- docs/Sandbox.4B-F.md`. [Sandbox.4B-S](Sandbox.4B-S.md) is accepted within the recorded limits.

## Experiment

One-metre grid, binary adaptive or direct array U2, X transverse, Y up, +Z inflow at 1 m/s in the console. The original-world replay rotates the same equations into the original +X input at 5 m/s. The minimum environmental footprint is 1 m². Half-metre boundary geometry and sub-metre checker frequencies from earlier studies are outside this experiment. The existing earlier verification suites retain their own historical fixtures.

We recorded [fresh controls](evidence/sandbox.4b-f/baseline.json) before changing the solver. Three adaptive and three direct fields reproduced archived hashes. Retain A3 redirection, local Blend 2 without spread (B2), full local E16, equivalent U16, the frozen plane-wide code and the original interpolator. A3 and B2 diagnostic rows appear in the [matrix](evidence/sandbox.4b-f/matrix.json). All E comparisons preserve 6 m accessibility and 2 m anticipation. Exterior recovery requires an eligible positive stream with sky evidence. Restricted ducts and checkers disable it. This remains a game heuristic.

### Exact work elimination

[Filtering code](../src/Spatial.Flow/WindFiltering.cs) · [Exchange](../src/Spatial.Flow/WindExpansion.cs) · [Anticipation](../src/Spatial.Flow/WindLocal.cs)

- **F0** scans all neighbors on mixing planes. **FX** builds a live word per row while maintaining expiry. Intersect the open current and next planes for each endpoint. An edge qualifies if either endpoint is active. The smaller row-major index owns right and upper edges and processes right first. This includes inactive owners with active neighbors and preserves accumulation order. Width 64 has an explicit valid mask. Endpoints never wrap. Live, X-owner and Y-owner words cost 24 bytes per row. FX counts inactive pairs by population counts. Equal and tiny transfers still run the reference checks. Only meaningful transfers propagate expiry.
- **FA** unions intervening solid rows and projects the target obstacle through the remaining lanes. Mark intervening obstacles inaccessible and leave clear neighbors at distance zero. Enumerate only visible future solids into the original queue in original order. Preserve the reference's per-distance cue, including intervening occlusion and local geometry. The queue and distance buffer already exist. Counts now measure row-word reads versus individual lane probes. A word is not priced as one lane.
- **FXA** combines both without changing their decisions. Direct **UXA** uses both with regular uniform indexing and no tile subdivision. F0 remains available for both layouts. No explicit SIMD, unsafe access, parallel solver or GPU computation was added.

[Checks](../examples/Spatial.Scaling.Sample/FilterChecks.cs) cover 64 deterministic random configurations plus seven designed cases, all filters, signed exposure and expiry traces, routes, equal/tiny handling, same-layout splits, merges, visit counts, state and velocity. The 256 m height test checks every lower sample and all added air. Tests include sealed cavities, missing authority, retained historical readers, reuse and door changes. The [recovery screen](../examples/Spatial.Scaling.Sample/ScalarScreen.cs) compares deterministic raw and smooth wall cohorts and fields against FXA. Long runs check a streaming hash over all Float32 bits and states, a separate per-plane input, changed-state and expiry digest, ledgers and final output slab. No unresolved or negative transport in completed runs.

Two initial diagnostic runs [stopped](evidence/sandbox.4b-f/diagnostic-stop.txt) on an additional exact outlet assertion comparing *different* layouts. Grouped adaptive outlet accumulation produced 2047.9999999999995 against 2048 in row order. Both had the same state hash. Apply the frozen relative 10⁻⁶ ledger rule with absolute floor 10⁻⁶ across layouts. Require exact outlet equality for every filter comparison within its original layout, including U2. The speed ceiling is four times inflow with 10⁻⁶ tolerance. No failed output received timing credit.

## F1 — The recovery decision

[Raw behavior, phase counts and motion](evidence/sandbox.4b-f/behavior.json) · [Distance selection](evidence/sandbox.4b-f/choice.json) · [Fixture definitions](../fixtures/Scaling/World.cs)

A window opens on the downstream side of a solid. Given positive eligible flow, the remaining difference from prevailing is divided by remaining steps. The last step restores exactly. Coupled distance controls both how long lateral exchange can propagate and the restoration ramp. Zero disables both and keeps anticipation. A merge still requires identical input and change flags, appropriate sibling coverage and an unblocked next plane.

At stations −3 through 0 and 1, 2, 3, 4, 8, 16 and 32 m relative to the obstruction's final plane where present, record per-column normal sums, signed flux, peak speed, RMS velocity deviation, transverse RMS width weighted by squared deviation, air below 0.5 m/s forward speed and air at or below 0.05 m/s resultant. Width describes the disturbed field, independent of tracer density. Closed domains and continuing forests can lack a downstream exit. Use volume comparison for those stands. Turns count adjacent moving longitudinal samples beyond 60°. The largest adjacent velocity jump spans wake air pairs. The [thresholds](Sandbox.4B-F-plan.md) are explicit gameplay proxies. They do not establish physical accuracy.

| Environment | Shortest passing coupled setting | Interpretation |
|---|---:|---|
| Free wall, open or closed | 3 m | Two metres removed the second-plane wake |
| Posts, 1 m gap, shifted middle and 8 m channel | 3 m | Opening preserved, short wake visible |
| Restricted open duct | 16 m | No external replacement, shorter exchange left too much still air |
| Fully blocked duct | Off | No transmitted flow and no restoration benefit |
| Restricted checker | 1 m | Pass on the measured gates, with no evidence of general interior suitability |
| 16, 8 and 4 m tree spacing | 1 m | Volume gate passes, stronger external dependence warrants caution |
| Forest to clearing, one and two stands | 2 m | One metre lost the first-plane effect |
| Workshop | No separate fidelity winner | Replay verifies operation. Use the interior reference until validated separately |

The table orders **reach**, not sustained cost. Single-build minima are tabulated separately below. Three metres was the shortest positive setting passing the posts and both principal forests. It is a candidate for exposed environments only.

![Active population](evidence/sandbox.4b-f/population.svg)
![Single diagnostic preparation cost](evidence/sandbox.4b-f/rebuild.svg)
![Deviation from the full model](evidence/sandbox.4b-f/error.svg)

### What is lost

- The open wall retained 4 units through its central cell and the posts 64 through the gaps with a 2 m/s peak. At 2 m both had zero second-plane deviation. At 3 m the wall retained 0.264 m/s RMS versus 0.538 at E16, width 2.20 versus 2.36 m. Posts retained 0.134 versus 0.312 m/s, width 3.32 versus 3.33 m. The free wall maximum jump rose from 2.06 to 2.33 m/s. The smooth wall cohort retained 273 non-exterior passages. Zero accepted blocked or closed-wall crossings.
- Duct E3 mixed for three planes with 56 transfers, E16 for sixteen with 1,116. Neither had background restoration. E3 left 61.3% still against 28.5% for E16 despite the same central throughput. A final outlet total alone would miss the difference.
- Sparse E3 peak dropped from 1,154 to 263, late mean from 660 to 77, visits from 56,920 to 10,602. Dense peak fell from 1,460 to 686, late mean from 1,396 to 536 and visits from 108,869 to 63,362. E2 reached 227 and 632 peak respectively. Dense E2 and E3 both still mixed on 63 planes. Sparse E2, E3 and E16 mixed on 22, 30 and 61 planes.
- An immediate resplit is the same parent origin and side merged on plane k and split on k+1. Dense E16 had 252, E3 1,216 and E2 1,205. E3 split 2,149 times versus 946 at E16. Sparse resplits fell from 102 to 36 at E3. The two-stand E3 run made 5,329 splits versus 3,941, yet visits fell from 426,621 to 130,689. The single stand returned to exact exposed inlet complexity in 3 m versus 16 m. More churn can coexist with less total work.
- Dense supply/damping rose from 213/220 to 967/954 at E3 and 1039/1006 at E2. Sparse rose from 26.6/35.6 to 50.4/50.4 at E3. Measure these as gross unit-lane equivalents. At each run input plus supply less damping and inaccessible and capacity rejection equals outlet. All prescribed input enters the supported solve. Internal transfers cancel in pairs. Unresolved input is zero. Redirection is counted by sends, exchange by absolute transported quantity, restoration separately.

![Gross external adjustments](evidence/sandbox.4b-f/external.svg)
![Immediate resplits](evidence/sandbox.4b-f/churn.svg)

### Strength screen

The two-metre wall and posts triggered the width-loss test. Simultaneous four-neighbor mixing with coefficient a has nonnegative self-weight 1 − degree × a for a ≤ 1/4. Equal/opposite pair changes conserve signed transport before restoration. On a degree-four alternation, contrast multiplies by 1 − 8a. The [32-step diagnostic](evidence/sandbox.4b-f/filters.log) confirms persistent alternation at 1/4. Use that limit only for diagnosis.

At two metres increasing strength from 1/8 through 1/6 to 1/4 raised post expansion into zero-flow lanes from 12 through 16 to 24. The second-plane wake still failed. At three metres the posts passed all three, with reduced external adjustments at higher strength. Both stronger settings failed the wall jump gate. The duct and checker did not trigger this secondary screen. Keep 1/8.

[Wall at 16 m](evidence/sandbox.4b-f/Wall-16.png) · [2 m](evidence/sandbox.4b-f/Wall-2.png) · [3 m](evidence/sandbox.4b-f/Wall-3.png) · [Clearing at 16 m](evidence/sandbox.4b-f/Clearing-16.png) · [3 m](evidence/sandbox.4b-f/Clearing-3.png)


Lowest single uninstrumented preparation among passing baseline-strength rows (distance, ms). These exploratory minima are sensitive to runtime order and should not drive a switch by themselves.

| Free | Closed free | Duct | Closed duct | Posts | Narrow gap | Shifted | Channel |
|---|---|---|---|---|---|---|---|
| 8, 0.220 | 8, 0.215 | 16, 0.237 | 0, 0.056 | 3, 0.137 | 3, 0.130 | 3, 0.142 | 3, 0.217 |

| Sparse | Middle | Dense | Clearing | Two stands | Checker |
|---|---|---|---|---|---|
| 1, 2.048 | 1, 4.963 | 1, 8.551 | 2, 13.596 | 2, 25.671 | 1, 0.206 |

## F2–F4 — Matched scalar costs

[Release rounds 1](evidence/sandbox.4b-f/scalar1.json), [2](evidence/sandbox.4b-f/scalar2.json), [3](evidence/sandbox.4b-f/scalar3.json) · [Window summary and latency tails](evidence/sandbox.4b-f/timing.csv) · [Scheduling projections](evidence/sandbox.4b-f/summary.csv)

Ryzen 7 7800X3D, .NET 11, one scalar solver thread, ordinary JIT and GC settings. Three fresh console processes each rotated 30 entries. Time private preparation plus immutable reference handoff and 4,096 deterministic checksummed reads on the same prepared occupancy. Include mask construction, clearing, ownership and output. Exclude scene generation, diagnostic sampling and rendering. First invocation per entry, pilot, warmup, eight sustained windows and individual build + publication times are archived. The preallocated latency list records one double per rebuild. Windows last at least 0.25 s. The warmup threshold is 1.5 s with three windows within 5% of their median and endpoint drift ≤3%, capped at 8 s plus the finishing window.

All entries stabilized. Round two dense F0 had 9.91% early/late sustained drift, just inside the 10% limit. The duplicate discrepancy kept the gate at 10% for every fixture. Require that margin against the faster adaptive baseline in **each** round. Below are medians of per-process median complete costs in ms. Only columns other than the last three isolate unchanged E16 behavior.

| Forest | F0 | Repeat | FX | FA | FXA | U16 | U16 FXA | E3 F0 | E3 FXA | U3 FXA |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 64 × 32 × 64, 16 m | 6.558 | 6.601 | 5.033 | 6.095 | 4.536 | 6.642 | 4.649 | 3.098 | 1.641 | 3.190 |
| 64 × 32 × 64, 4 m | 12.215 | 12.176 | 11.098 | 10.043 | 9.070 | 11.131 | 7.970 | 9.129 | 5.183 | 5.146 |
| 64 × 64 × 256, 8 m | 64.625 | 64.762 | 51.154 | 52.129 | 38.845 | 65.013 | 39.803 | 47.086 | 19.518 | 24.178 |

U3 here means direct **three-metre recovery**, still 1 m cells. The [selection record](evidence/sandbox.4b-f/selection.json) ranks normalized timings on the two principal forest densities. FXA won among exact adaptive treatments. It saved **30.6–31.3%, 24.6–25.7%, 39.1–40.4%** respectively. FX alone cleared sparse and tall, FA alone cleared dense and tall. No multiplication of effects. Applying both filters to direct U16 saved 29.7–30.5%, 27.4–28.4% and 37.2–38.9% against unfiltered U16. Filtered uniform was 10.9–12.1% faster than filtered adaptive in dense forest, and within 3.1% in sparse and tall at 16 m. The short setting favors adaptive in sparse and tall. The selected replay uses the best adaptive exact configuration to isolate behavior on the existing binary path.

![Matched layouts](evidence/sandbox.4b-f/uniformCost.svg)

Dense round two FXA used 9.094 CPU ms, 9.024 ms preparation, roughly 0.05 µs handoff and 47 µs sampling. Median/p95/p99 build plus handoff were 8.860/9.854/11.765 ms. Allocation was about 2.352 MB per rebuild versus 2.351 MB F0. FXA recorded 75/75/74 collections and 6.658 ms pause overlap across its sustained windows. The 2 MiB retained field still dominates. GC counts over fixed time include different numbers of completed operations. Handoff timings near timer resolution describe a private reference exchange.

### Height, limits and adverse cases

[Long cases](evidence/sandbox.4b-f/long.json) · [Phase costs including instrumentation](evidence/sandbox.4b-f/phases.csv)

| 2,048 m depth | E16 F0 ms | FX | FA | FXA | E3 F0 | E3 FXA | E16 candidates before → after | Cue lane probes → row reads |
|---|---:|---:|---:|---:|---:|---:|---|---|
| 64 × 32, 8 m | 323.48 | 289 | 274 | 244.28 | 197 | 84.57 | 8,184,000 → 4,334,552 | 19,495,168 → 306,080 |
| 64 × 64, 8 m | 495.01 | 390 | 400 | 299.00 | 374 | 136.12 | 16,498,944 → 4,334,552 | 39,084,288 → 612,160 |
| 64 × 32, 2 m | 454.47 | 427 | 375 | 366.51 | 335 | 210.43 | 8,188,000 → 4,306,562 | 27,164,736 → 458,176 |

These are **single diagnostic plain passes** with a 16-plane output ring. They establish executed costs within this run. The earlier 366–488 ms figures included instrumentation. The new instrumented F0 and FXA values were 540/310, 607/414 and 522/420 ms. The first F0 geometry phase alone took 153 ms versus about 6 ms in later equivalent passes, so retain those readings without using that pair as a speed gate. Extra observer work includes state hashing and churn. Plain F0 versus FXA saved 79, 196 and 88 ms. Neither set of measurements establishes large-world publication latency.

Both heights preserve 4,239,284 transfers and 32,486 adjustments. Additional height contributes no enumerated edges after filtering. The word reads, full expiry and restoration passes and writes still scale with height. In the 32,768-tree dense corridor E16 peak/late active were 1,535/1,454 and E3 704/656. Visits fell from 4,048,945 to 2,040,899. Immediate resplits rose from 17,825 to 30,966. Meaningful transfers were 4,090,090 of 4,306,562 enumerated E16 edges versus 572,091 of 867,929 at E3. Tall FXA scratch was 2,564,097 bytes including the output ring, 1,536 above F0. No full long view was retained. The [4B-S limits](Sandbox.4B-S-plan.md) remained in force and no resource stop occurred.

![Edges](evidence/sandbox.4b-f/candidates.svg)
![Lookahead](evidence/sandbox.4b-f/lookahead.svg)
![Height](evidence/sandbox.4b-f/height.svg)

The [adverse matrix](evidence/sandbox.4b-f/matrix.json) includes empty, flat, single changed lane, disjoint corners, checker, fully blocked plane and repeated boundary columns, in that order as stress0–6. A single obstacle reduced candidate count from 31,488 to 4,385. Fully active masks and the restricted checker removed no edge work. The latter had a 5.48 ms FX outlier against 0.48 ms F0, with FXA at 0.45 ms. There is no sustained threshold for dynamically selecting a scan. The dense forest's standalone FX reduction missed the speed gate even though roughly half its pairs were eliminated.


## F5 — Remaining costs

![Scalar timing breakdown](evidence/sandbox.4b-f/phases.svg)
![Remaining work](evidence/sandbox.4b-f/remaining.svg)

Instrumentation changes timing. The per-plane observer also scans every published sample and hashes the input state. Its cost alone was 49–97 ms over 2 km. Compare full uninstrumented builds for implementation choices. In the diagnostic table, access is contained in routing. Discovery, pairs and restoration are within exchange. Exchange includes clearing and copying, restoration includes the sky mask and live-state application. Continuing-tile writes cover only that output path. Other writes occur during routing or uniform processing. These measurements do not isolate memory bandwidth or permit summing inclusive phases.

The 8 m spacing FXA front at 32 m height spent 87.5 ms on routing including 5.35 ms accessibility, 76.6 ms on exchange including 39.3 ms on pairs and 36.0 ms on restoration, 26.7 ms on opening windows, 28.8 ms merging and 1.57 ms anticipating. At 64 m height, pair time stayed near 40.4 ms but restoration reached 58.4 ms and opening windows reached 48.2 ms. In the 2 m spacing case routing took 117.6 ms, exchange 81.0 and geometry 50.7. This explains why reduced pair counts alone cannot predict complete latency.

[Front code](../src/Spatial.Flow/WindSweep.cs) still fills distance and clears sends, initializes three exchange arrays, copies expiry, scans positive exposure, checks geometric neighbors, maps indices by division and remainder and emits every sample. The direct loop uses a value-type lane descriptor. No evidence here isolates allocation of that descriptor, coordinate arithmetic or normalization as the dominant expense. Classification is already shared across planes in one solve. Empty spans avoid exchange, but dense publication still has a fixed write requirement. No F5 micro-optimization was added. The evidence supports isolating expiry and restoration scans before pursuing generic pooling, layout changes or instruction-level work.

## Original sandbox

[Replay 1](evidence/sandbox.4b-f/original1.json) · [Replay 2](evidence/sandbox.4b-f/original2.json) · [Replay 3](evidence/sandbox.4b-f/original3.json) · [All tails](evidence/sandbox.4b-f/replay.csv)

These are headless Godot diagnostics, separate from the sustained console gate. Three fresh processes rotated the local reference, its F0 repeat, FXA E16 and FXA E3. Each had one warm replay and three measured replays per model, 183 rebuild samples per process and model. Each simulated 45 s with original terrain, ordinary navigation, 60 edits, 512 consumers at 30 Hz, 20 Hz environmental cadence and 12 Hz publication opportunities. The existing matched subset uses uniform +X, local eligibility, smooth field sampling and periodic particles. The replay excludes rendering, HUD and tracer collision checks. Selection remains separate. The original supported replay path measured the wind update through availability after the occupancy observation, excluding construction of that occupancy from the individual rebuild. Total replay time includes ordinary edits and consumers.

| Model | Process medians ms | p95 range ms | p99 range ms | Worst ms | Median integrated replay ms |
|---|---|---|---|---:|---:|
| Local E16 | 7.584 / 7.711 / 7.595 | 8.38–8.59 | 8.56–10.07 | 10.99 | 534.81 |
| F0 repeat | 7.547 / 7.672 / 7.630 | 8.32–8.46 | 8.71–9.17 | 10.54 | 532.20 |
| FXA E16 | 4.994 / 5.080 / 5.045 | 5.77–5.94 | 6.17–8.42 | 8.43 | 374.07 |
| FXA E3 | 3.252 / 3.276 / 3.289 | 4.00–4.30 | 4.21–10.52 | 13.33 | 264.41 |

![Sandbox availability](evidence/sandbox.4b-f/original.svg)

The exact path missed a consistent sub-5 ms median. The short behavior cleared 5 ms in all three medians. Neither cleared 2 or 1 ms. A 13.33 ms E3 outlier remains in round two. Local and FXA E16 had identical particle checksums. E3 changed them. The detail pass counted 224,480 classifications and 656,664 fine reads for either distance, 7,995,392 writes and 691,200 reads. No wind raycasts. E16 to E3 cut meaningful exchanges from 2,316,478 to 90,444. Gross supply/damping changed from 42,513/58,921 to 58,551/35,270. Solid sample counts changed from 79,110 to 62,100 and smooth fallbacks from 162,943 to 194,689. Lower latency does not validate a new interior model.

**Reuse.** Each replay built 61 fields and reused the observation 1,289 times, avoiding reconstruction on 95.5% of batches. These acquisitions required no new wind geometry work or field writes. Rebuilding every batch would add 168,951,808 cell writes by arithmetic. Reads and particle integration continue. In round three exact FXA, median sampling over all batches took 47.91 ms, cumulative publication handoff about 20 µs and total process CPU 375 ms. Measured replay allocation remained about 144 MB per trial.

**Scheduling projections** in elapsed ms of rebuilding per second, based on median availability or single uninstrumented streamed preparation. No amortization removes the individual pause.

| Workload | Every 60 s | Every 10 s | 1 Hz | 5 Hz | 10 Hz |
|---|---:|---:|---:|---:|---:|
| Sandbox FXA E16 | 0.084 | 0.505 | 5.045 | 25.23 | 50.45 |
| Sandbox FXA E3 | 0.055 | 0.328 | 3.276 | 16.38 | 32.76 |
| 2 km 8 m spacing FXA E16 | 4.07 | 24.43 | 244.28 | 1221.4 | 2442.8 |
| 2 km 2 m spacing FXA E16 | 6.11 | 36.65 | 366.51 | 1832.6 | 3665.1 |

Values above 1,000 exceed a second of serial execution. Other principal combinations appear in [summary.csv](evidence/sandbox.4b-f/summary.csv).

## Review answers

1. **Cheapest acceptable recovery.** For exposed posts, narrow gaps, shift and channel, 3 m was the lowest-cost passing screen. Free walls passed from 3 m but 8 m had the lowest single timing. Continuing forests and the checker passed at 1 m, stands followed by clearings at 2 m. The open duct required 16 m. The closed duct could disable exchange. No independent workshop fidelity decision.
2. **Two or three metres.** Both materially lowered active population and measured costs in forests. E3 also passed the principal sustained cost gate. E2 has exploratory timings only.
3. **Artifacts.** Two metres erased the second-plane wall and post wake. Short windows increased dense background adjustments and left interior stagnation. Three metres remains a conditional choice.
4. **Churn.** Dense immediate resplits rose nearly fivefold at E3. This consumed some potential savings without erasing the measured overall gain. Sparse churn fell.
5. **Stronger exchange.** More lateral transport did not compensate reliably. The aggressive diagnostic admits undamped alternation.
6. **Exact edge filter.** Supported with the documented checks. Equal and tiny pairs retain bookkeeping. Filtering alone did not clear every speed gate.
7. **Anticipation.** Supported. The projected search eliminates per-lane detailed lookahead on unaffected air. It still reads mask words and clears distances.
8. **Empty height.** Edge count no longer doubled. Mask rows, output volume and several full-plane passes did.
9. **Best exact scalar configuration.** FXA for adaptive runs. Use the corresponding direct control in dense E16 comparisons.
10. **Uniform competitiveness.** Confirmed. Filtered U16 beat filtered adaptive in all three dense rounds by more than 10%.
11. **Cost.** Exact median availability about 5.05 ms in the sandbox, with 244–367 ms per plain 2 km forest traversal at the original two densities. The 3 m variant took about 3.28 ms in the sandbox and 85–210 ms on those streams.
12. **Remaining work.** Routing, live-window maintenance, recovery and exchange, dense geometry proofs and full output writes. Relative cost depends on interaction density.
13. **Further scalar work.** A bounded experiment is warranted. No broad micro-optimization campaign follows.
14. **Packing.** Keep it separate. The retained payload motivates later encoding research, but the measured hot phases include operations that packing output will not remove.
15. **Smallest proposed next checkpoint.** Subject to separate authorization, isolate exact expiry and restoration filtering using the existing row evidence. Preserve reset-only cells, vertical exposure, expiry propagation, fully active fallback and deterministic accumulation. Test sparse, tall, dense, checker and clearing cases against FXA. Do not change distance in that comparison.

| Decision area | Disposition |
|---|---|
| Structural correctness | Supported on the tested cardinal, one-metre domains |
| Environmental fidelity | Exact filtering supported. Shortening is conditional on the obstacle and external ledger |
| Recovery distance | No global change. Preserve 16 m, retain exposed E3 as a candidate |
| Exchange filtering | Exact, targeted speed benefit |
| Anticipation filtering | Exact, targeted speed benefit |
| Scalar computational efficiency | Combined gate passed on all three principal fixtures |
| Memory efficiency | Small bounded mask cost. Dense retention and rebuild allocations unresolved |
| Large-world suitability | Bounded streams supported. Frequent persistent full rebuilds unsupported |
| Interactive usability | Supported for inspecting cached presets with bounded visualization |

## Verification and reproduction

[Guide](Scaling-QuickStart.md#scalar-recovery-lab) · [Runner](../scripts/Run-Sandbox4BF.ps1) · [Plot generator](../examples/Spatial.Scaling.Sample/ScalarReport.cs) · [Build](evidence/sandbox.4b-f/build.txt) · [Godot build](evidence/sandbox.4b-f/viewer.txt)

Open **Wind scaling → Scalar recovery lab**. The [15 captured views](evidence/sandbox.4b-f/) use matched FXA scenes at 16 and 3 m, plus 2 m at the wall. The wall and duct are translated for display, so their initial tile alignment may differ from the centered benchmark. Workshop copies original terrain under a coordinate rotation at unit inflow. The [headless](evidence/sandbox.4b-f/headless.json) and [rendered](evidence/sandbox.4b-f/rendered.json) fields and tracks matched. [Frame intervals](evidence/sandbox.4b-f/frames.json) had medians near 16.67 ms under a 60 FPS cap, 1440 × 930 on RTX 4070 Ti SUPER, 120 intervals per view after 30 settling frames. This measures cached inspection. An [initial headless attempt](evidence/sandbox.4b-f/initial-headless.log) stalled at the 7-cell duct due to integer drawing stride. The test process was stopped, both drawing strides were bounded below by one, and the full comparison was rerun.

[Existing scaling](evidence/sandbox.4b-f/verify.txt) passed 1,700,678 checks and [scalar differential](evidence/sandbox.4b-f/filters.log) passed 3,328,955. Additional checks were 12 baseline, 804 behavior, 551 matrix and 147 long. These include individual sample checks. All 12 SVGs and five CSVs regenerated byte for byte from the archive. See [regressions](evidence/sandbox.4b-f/regression.txt) for 176/176 groups, independent consumers, earlier downstream controls, original and expanded sandbox and thermal verification. The previous 4A, 4B, 4B-D, 4B-R and 4B-S replay comparisons use the original archived bytes.

Workers used **3/36 canonical**, **1/8 large**, **8/8 targeted diagnostic** including the initial baseline, behavior, three matrix attempts and three original-world processes, and **1/4 rendered performance**. Development builds, correctness and legacy regression replays are separate. No canonical round was replaced. Future SIMD, parallelism, packing and subsequent experiments remain deferred.
