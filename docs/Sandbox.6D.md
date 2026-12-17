# Sandbox.6D | What a cross-draft can capture

**Recommend accepting this bounded gameplay experiment and moving next to the Consolidation.1A audit.** A horizontal draft can intercept most fresh smoke close to an outlet while leaving almost all of a high accumulated layer behind. Sampling temperature is useful for controlling rise. The particular insulated heater produced a modest change. No evidence requires carrying a second scalar, extra shear exchange by default, or a foundation change.

[Plan](Sandbox.6D-plan.md) · [Correction](Sandbox.6D-correction.md) · [Supplemental diagnostic](Sandbox.6D-diagnostic.md) · [Run the lab](Smoke-QuickStart.md) · [Paired images](evidence/sandbox.6d/index.html) · [Evidence](evidence/sandbox.6d/)

![Independent thermal boundaries and smoke after increasing the draft](evidence/sandbox.6d/Fireplace-0760-heat.png)

## A | Where the flow goes

Accept [6C](Sandbox.6C.md) at 94e2add with all qualifications. The original 2 m/s, 12 s stream ended 3.5 m below the layer. Continuing emission there left old and fresh smoke indistinguishable. The new screen uses separate branches, the same 8 m room and V1 walls, no dissipation. C0 checks at 2 m/s preceded the wider C3 screen. Start with 2,048 U and emission off. Straight streams occupy 1 × 2 m, and the bent stream has the same integrated horizontal throughput. Signed face integration at both ports and x=0 verified 2U m³/s for prescribed speed U. These are imposed indoor speeds. No exterior pressure calculation.

[Raw sensitivity](evidence/sandbox.6d/sensitivity.json) · [All cuts, quantities and timings](evidence/sandbox.6d/transport.csv)

| Low speed m/s | Air m³ in 12 s | Export U | Downward feed U | U per m³ |
|---:|---:|---:|---:|---:|
| 0 | 0 | .000009 | .000030 | — |
| .25 | 6 | .000045 | .000017 | .0000075 |
| .5 | 12 | .000234 | .000017 | .0000195 |
| 1 | 24 | .00435 | .000017 | .000181 |
| 2 | 48 | .10561 | .000101 | .00220 |
| 4 | 96 | .75587 | .00190 | .00787 |
| 6 | 144 | 1.44165 | .01058 | .01001 |
| 8 | 192 | 1.94848 | .02273 | .01015 |
| 12 | 288 | 2.55480 | .04443 | .00887 |
| 16 | 384 | 2.87112 | .05937 | .00748 |

The low jet emptied a small pre-existing remnant. Feed increased with speed but supplied little. Export per volume fell beyond 8. Doubling 8 to 16 added 47%, so the stricter <10% doubling criterion did not trigger. Time produced a clearer plateau. At 8 m/s, 30/60/120 s exports were 1.948487/1.948497/1.948516 U, with 2,046.0515 U remaining and 2.5 m layer depth. Passive lost .000077 U by 120 s. At 2 m/s, 60 s export was .105615 U. No dramatic clearance emerged with time. The solver has ordinary diffusion and no induced large circulation.

| Separation or route | Passive export | 2 m/s | 6 m/s |
|---|---:|---:|---:|
| 3.5 m | .000009 | .106 | 1.442 |
| 1 m | .000435 | .210 | 2.845 |
| .25 m | .0308 | .602 | 4.380 |
| Touching | .155 | 1.971 | 8.348 |
| Intersecting, y=6–7 m | 92.385 | 323.241 | 514.389 |
| Prescribed arch | .000009 | 65.747 | 278.727 |

Total U at 12 s, both outlets. Port height changes passive loss even with the same jet area. Direct C0 exported 322.631 U vs C3 323.241. At the same speed the earlier high jet had twice the area, reached the ceiling and also changed port height. Its 959.5 U is a separate case. The prescribed arch rises and descends. It demonstrates a sufficient path without modeling its formation. No general finding about real indoor cross-drafts.

**Reading the evidence.** X, layer and stream cuts sum signed face transfers after predictor retries. Gross negative equals back or down, gross positive equals net plus that magnitude. Feed and lift restrict the horizontal cut to the jet width. They measure opposing face totals after summing mechanisms, so cancellation within one face is unresolved. Cuts count actual contacts, not imaginary flux within an unsplit cell. The arch's y=2 cut and straight band statistics are proxies. Records in JSON include per-port instantaneous mean, rate, whole-band mean, probes and independent ledgers. For the matched thin jet use the top-level stream, mean and above fields, not the legacy wider r.stream. Steps on restored branches include 40,960 historical steps. Timings are cumulative advancement only. The 20.48 U and 20% additional gate passed for direct and arch, failed for low and near. Weak removal by itself does not identify a physical defect.

## B | Intercepting new smoke

[Capture observations](evidence/sandbox.6d/capture.json) · [Integrated results and late rate](evidence/sandbox.6d/capture.csv) · [Supplemental rise](evidence/sandbox.6d/riseProbe.json)

Verify carrier, advance an empty room .25 s, then release 2 U/s for 12 s. The table shows east export divided by 24 U **after eight more seconds**. Inflow is clean. The exterior wall sink records export directly. No independent wall plume is stored. Inlet, inside, outlet and lateral origins have y=1.375 m. The original source at .375 m approaches the stream from below.

| Speed | Below center | Inside center | 7 m from exit | 1 m from exit | Lateral |
|---:|---:|---:|---:|---:|---:|
| 0 | 0% | 0% | — | — | — |
| 1 | .16% | .13% | — | — | — |
| 2 | 3.88% | 3.23% | .08% | 64.08% | .01% |
| 4 | 25.93% | 21.43% | — | — | — |
| 6 | 48.01% | 39.80% | — | — | — |
| 8 | 63.77% | 53.62% | 22.46% | 94.12% | .15% |
| 12 | 81.50% | 71.05% | 42.11% | 97.29% | .25% |

25/50/75/90/95% were crossed. No test reached 99%. At 12 m/s near the outlet, 96.52% had escaped at shutoff, the final six active seconds delivered 97.29% of the source rate, and .650 U remained at 20 s, including .162 U at the ceiling. Other outlet loss was about 4 × 10⁻⁹ U. A finite late window provides no proof of equilibrium. At 8 m/s inside, 51.30% escaped by shutoff, late rate was 53.72%, final capture 53.62%, and 11.09 U reached the top meter. Probes overlap. Export counts all intended wall loss including diffusion and any later recirculation. Clean starts isolate the emitted cohort, not the first passage of each bit of smoke before visiting the ceiling.

At 6 m/s inside, after 20 s the .5 s pulse had exported 37.09%, alternating seconds 38.35%, continuous 38.51%, reversal at 6 s 36.80% and wind removal 10.62%. Target side switches at reversal. Continued emission after wind stops increases the denominator.

**Trajectory.** Explicit .001 s point steps gave 0.667U displacement over 1 m, at most .004 m from U/1.5. This checks the ideal integration. For a central source entering from below, 6 m/s predicts 4 m, close to the observed half-capture transition between 6 and 8. An inside source has only .625 m left, predicting 9.6 m/s to cover 4 m. The measured 50% crossing was already between 6 and 8. Smoke is distributed and concentration resists rise. The additional probe reconstructed a mass-weighted intrinsic preference over the stream from 60 samples in the last 6 s. At 2/6/8/12 the inside values were 1.097/1.229/1.263/1.316 m/s. At 8 the below-center emitter gave 1.387 m/s. Fine-site reconstruction approximates local preference. It omits diffusion and mixed contact geometry. All eleven supplemental capture and late rates matched. Treat the trajectory as an ordering estimate only.

## C | Changing a preference without transporting heat

[H0 and prescribed H1](evidence/sandbox.6d/temperatures.json) · [Evolved observations](evidence/sandbox.6d/fireplace2.json) · [Optional input](../src/Spatial.Smoke/SmokeTemperature.cs) · [Producer and controller](../fixtures/Draft/Fire.cs)

H1 multiplies the existing upward numerator by clamp(1 + (°C − 20)/80, .25, 2). The receiving concentration still divides it by 1 + c/1.5. One upward transfer, no added acceleration. Sample the lower donor center over the current representation. Missing coverage increments a counter and uses H0, absent observations require no producer. Reject invalid bounds. The timestep uses the greater of unity and the declared maximum multiplier plus the existing outgoing airflow and diffusion bound. W0 and H0 remain defaults. Thermal coverage is separately declared over the insulated volume. A wall opening invalidates the registered carrier while the heat volume remains unchanged.

Six seconds emitting, six off, 4 m/s from below. At 6 s the cold, ambient and hot centroid heights were 1.96, 3.95 and 5.88 m. At 12 s their total exports were 6.987, 3.078 and .318 U out of 12. Hot smoke reached the ceiling earlier. Cold smoke stayed exposed to wind longer. No sinking rule. Some cold smoke remained below the ceiling at the last observation, so long-term suspension remains untested. Local heat, hot column, gradient and switching from hot to cold at removal exported 2.030, 1.983, 2.012 and 1.178 U. Warm and cooling upper layers both gave about 3.078 U. Cooling the preloaded upper layer changed top-meter content from 1,705 to 1,445 U yet export stayed 1.948 U. Even uniform −20 °C gave only 2.832 U there. Redistribution within the room and clearance are distinct.

| Real heat at 6 s | Peak °C | Smoke centroid m | Export by 12 s |
|---|---:|---:|---:|
| 4 m, 8 cells | 23.55 | 3.981 | 2.987 |
| 1 m, 512 cells | 106.94 | 4.134 | 3.035 |
| 4 m with one 1 m patch, 71 cells | 123.83 | 4.096 | 3.012 |
| Same patch, H0 | 123.83 | 3.952 | 3.078 |

A single 40 kW point in one quadrant of the four-site emitter gives coarse dilution, asymmetric exposure and a patch seam. The patch overpredicts the peak against dense 1 m here. The evolved centroid shift clears .1 m with local detail. The impact on final capture is small and the 4 m field loses most local contrast. This supports an optional gameplay effect, without establishing accurate plume temperature or an advantage in all scenes. H2 was not triggered. Smoke entering a cold region instantly loses hot preference regardless of age. Carrying excess would answer a different need. There is no transfer of energy into smoke.

## D | Joint history and conditional exchange

An empty ambient room, 20 s of independent 40 kW and 2 U/s sources beginning at 1 s, external setting at 13, door at 14, window at 15, speed increase at 18, shutoff at 21, closure at 24, reopening at 26, reversal at 28. At 15 s 16.79 U occupied the top meter. At 21 s 3.878 U had escaped. At 32 s export was 5.243 of 40 U, with 34.63 U in the top meter. Source-site air fell from 155.3 to 37.2 °C after shutoff. Heat remained in the insulated envelope (800 kJ). Conduction alone redistributes it. The exterior setting only enables the imposed jet with a connected pair. The isolated 1,024 s smoke starts with synthetic climates are separate experiments.

The short real-heat low test exported 3.012 U compared with 9.723 U high and .0498 U on balanced W2 with matched 8 m³/s but distributed velocity. W0 lost under .000001 U. Outdoor constant, Y bands and sheltered chimney exported 11.971, 11.974 and 11.288 U by 12 s. Exterior losses combine top and side exit. The sheltered shaft delayed release into the crosswind. Smoke respects shaft solids. Heat uses the ideal clear box and does not model a chimney wall, vent heat loss, advected heat, fuel or oxygen.

**[W3](evidence/sandbox.6d/shear.json) was triggered.** The one-cell gap missed meaningful removal while direct passed. On shared horizontal contacts only, add min(.18, .08 × .25 × |Δuₓ|) m²/s vertical diffusion, with 2 × .18/h² added to the outgoing limit. No remote term, no diffusion increment for uniform translation. This samples adjacent X normals, a directional proxy. The exchange is conservative. It does not validate turbulence.

At 2 m/s, gap export went from .602 to .707 U, at 8 from 5.815 to 7.056. Inside fresh capture at 12 s changed 2.79 → 2.76% and 51.30 → 50.99%. Direct 8 increased 555.13 → 625.83 U while upper inventory fell by about 71 U. No >20% unexplained layer loss. Y-band export differed by .002 U. The visible plume remained deflected. Low-speed gap substeps doubled from 480 to 960. Timing and numerical diffusion therefore contribute to the comparison. Neither activation objective for adoption passed. Keep the toggle as a diagnostic only.

## Ownership and numerical review

The [public client](../examples/Spatial.Fire.Sample/Program.cs) references only built Core, Smoke and Thermal DLLs. It registered separate power and emission, refined heat without changing smoke, advanced smoke to 3,998 records with 71 heat records and retained the wind token. Checked held outputs, rejection after closure, 40 kJ and 3 U independent input. [Result](evidence/sandbox.6d/consumer.log). The research host still uses Draft's smoke fixture internals, compiled fixtures and Scaling executable dependency for balanced air. Godot includes the fixtures separately. None of those dependencies is required by the public client. There is no change to Core, wind, thermal or active flow. Smoke adds an optional Celsius reader and diagnostics. A supplied immutable observation is trusted for its declared spatial and time support. No automatic joining of producer revisions.

* [514 observations](evidence/sandbox.6d/transport.csv), 38 paired C0/C3 and timestep checks. No gate failures here. Max local discrepancy 1.283 U/m³ within the peak-scaled criterion, centroid .0213 m, depth 0, export .610 U. Largest export difference arose in direct interception. At 12 s coupled .025/.0125 s gave 3.012109/3.011557 U. Dense and adaptive smoke with the same heat gave 2.985210/3.012109 U. Time halving checks use narrower steps under the same outgoing bound. They do not prove convergence at every resolution.
* Retained nonnegative checks, independent reconstruction, coverage overlap checks, quantity and energy residual gates, held-reader checks, sealed geometry, stale withdrawal and uniform carrier tests passed on completed runs. Ambient and deliberately unavailable samples reproduced H0 in checked cells and wall totals. W3 with compatible carrier kept uniform concentration within 1e−7. Historical raw A1/D2/D4 drift and the early 6C shear miss remain disqualifying for broader accuracy claims. No thermal correction of raw airflow.
* **Failure preserved.** First integrated worker stopped when an empty exterior top sampled missing heat. [Reason and fix](Sandbox.6D-correction.md). The corrected rerun kept zero missing coverage for the real trials. No later gate changes. The sample is applied to donor concentrations. It does not evolve parcels, create any additional thermal authority or require mutually aligned refinements.

## Scalar execution

[Worker table](evidence/sandbox.6d/costs.csv) · [Raw 1](evidence/sandbox.6d/price1.json) · [2](evidence/sandbox.6d/price2.json) · [3](evidence/sandbox.6d/price3.json) · [Integrated traces](evidence/sandbox.6d/hosts.csv)

Windows 7800X3D, .NET 11.0.1 workstation GC, Release 11.0.101 SDK. Independent scalar processes. Complete one-second **startup workload** from empty at 4 m/s, 2 U/s, 40 kW where enabled. Includes construction, source registration, geometry, acquisition, 40 smoke requests, 10 heat updates and publications, requested smoke publications, point and region reads. H uses one local 1 m patch. W is a fixed analytical W1 prescription sampled at 10 Hz by the host and on contacts by smoke. No full weather solver. W2 includes grid solve. Standalone W represents a provider with a single probe per update. Disabled measures the empty chamber and instrumented dispatch loop. Idle retains all three owners and zero sources.

| Configuration | Elapsed ms/s, three workers | Frame ms at 60 Hz | Allocated MB/s |
|---|---:|---:|---:|
| Disabled | .0016 / .0016 / .0015 | <.001 | <.001 |
| H | .0149 / .0150 / .0141 | <.001 | .03 |
| W | .0017 / .0017 / .0016 | <.001 | <.001 |
| H + W | .0151 / .0147 / .0147 | <.001 | .03 |
| Smoke | 12.89 / 12.91 / 12.84 | .214–.215 | 10.58 |
| Smoke + W | 29.65 / 29.75 / 29.61 | .493–.496 | 11.76 |
| Smoke + H | 14.56 / 14.46 / 14.54 | .241–.243 | 10.63 |
| All, 40 Hz smoke publication | 35.23 / 35.89 / 34.68 | .578–.598 | 11.80 |
| All duplicate | 34.56 / 34.77 / 33.89 | .565–.580 | 11.80 |
| All, 5 Hz smoke publication | 31.28 / 31.76 / 30.35 | .506–.529 | 2.68 |
| All with W2 | 33.90 / 33.12 / 32.76 | .546–.565 | 11.40 |
| All with W3 | 38.57 / 39.22 / 37.51 | .625–.654 | 11.84 |
| Idle | 18.29 / 18.18 / 17.88 | .298–.305 | 8.31 |

All warmed within the cap, five counterbalanced windows, median of window means. Largest absolute drift 11.3%, largest duplicate gap ~3.2%. Gate 10%. Compared with primary all, 5 Hz saved 11.2/11.5/12.5%, with ~77% less allocation. Against duplicate, savings were ~9.5/8.7/10.5%. A real allocation advantage, borderline elapsed advantage. Reader freshness and number of queries differ by design. [Three](evidence/sandbox.6d/room1.json) [separate](evidence/sandbox.6d/room2.json) [hosts](evidence/sandbox.6d/room3.json) matched final cells and ledger exactly after four seconds including closure and reopening. Smaller read demand does not remove dense exterior work.

**Synchronous work.** Integrated CPU medians 36.46 ms/s each, 31.25 at reduced publication. The OS clock is coarse. Individual 40 Hz request medians .765–.790 ms, p95 1.357–1.403, p99 1.737–1.806, maxima 2.91/5.72/4.22 ms. Each worker had 600 measured integrated requests. Setup excluded from request tails and included in complete cost. The CSV gives per-process CPU, tails, actual calls, GC, LOH, publications and phases. Fast configurations batch multiple trials, with phase counters and request tails retained for the last chamber per batch. No pooled tail estimate.

* 2,528 final smoke records, 71 heat records, 80 smoke substeps, 10 heat steps. 507,745 carrier and 163,152 temperature samples including prediction. Adding heat to smoke + W increased elapsed 5.1–6.1 ms/s. Smoke advancement includes contact-level sampling. Separate producer advance .009 ms/s, heat publication with measurement and sample .005, setup .010–.012, geometry .110–.117, provider reuse about .001, smoke advance 29.73–30.68, smoke publication 3.85–3.98 and reads .17–.21. Independent medians need not sum.
* Worker 1 separate instrumented trace saw 40 splits, zero merges, 3.15 ms contact work, .021 split, .303 inspection, 13.17 interior transport and 14.38 exterior. These components are inside advancement. Across integrated windows gen2 counts 32/29/30, summed pauses 18.19/17.85/17.15 ms, max observed last-GC LOH 4.47–4.65 MB. No claim about rare pauses.
* [Forward](evidence/sandbox.6d/memory1.json) and [reverse](evidence/sandbox.6d/memory2.json) four-instance forced-live probes outside timing, decimal MB. Complete .545 after setup, 1.264 active, .950 after releasing the .313 smoke reader. H alone ~.011, W alone ~290 bytes including host, smoke alone 1.087, smoke + wind 1.252, smoke + heat 1.099, idle .735, W2 1.206. Capacity, latest heat observation and working state included. Allocation traffic and live ownership are separate.
* Cold dedicated integrated setup plus first second 144.84/36.38/39.73 ms. Next second with reuse 117.98/48.44/65.04, closure 155.93/67.01/72.22, reopen 264.67/116.50/119.48. Rebind alone .028–.048 closed and .721–2.958 reopened. The room fills as it runs and producer order affects cold costs. Do not extrapolate one startup second to sustained budgets. Matched one-room scaling 33.95–37.02 ms, adding an empty initialized independent room 51.78–55.65, two active 67.42–70.71. This tests additional bounded rooms, not uniform sparse extent. Scaling-only rows record wall time and traffic.

## Verification, evidence and disposition

[Viewer guide](Smoke-QuickStart.md) · [Control and simulation records](evidence/sandbox.6d/rendered.json) · [Drawing](evidence/sandbox.6d/rendered-cost.json). Headless and rendered observations matched byte for byte at 33 states. Smoke and energy totals matched the independent sequence at seven common checkpoints. The lab exercised play, pause, step, source edits, heat power, W2, reversal, openings, mixing, H0/H1 sync, clean presentation, return and shutdown. 98 images. Sixteen frames per mode averaged 1.22/1.26/8.02/1.68 ms draw submission for volume/raw/heat/wind, waits 13.87/14.66/21.67/13.58 ms. Frame wait includes presentation. No GPU simulation.

The natural and raw sequences show a plume bending, sustained ceiling accumulation after shutoff and an interrupted plume above the chimney. No obvious instant purge, suction, second rise, geometry crossing, cooling reversal or large condensation pop at those observations. The raw grid reveals segmentation. High ceiling opacity masks gradients, source markers are illustrative and a single section omits off-plane smoke. Thermal plates change abruptly at coarse boundaries. The wide overhead layer after closure is consistent with the inventory. No continuous artifact guarantee or physical calibration.

[Release suite](evidence/sandbox.6d/tests.txt) 176/176, [wind](evidence/sandbox.6d/f2.txt), [scaling](evidence/sandbox.6d/verify.txt), [thermal, transport and 304 historical smoke rows](evidence/sandbox.6d/history.log), [six regenerated starts and 3,690 ventilation rows](evidence/sandbox.6d/legacy.log) and [1,716 draft and balanced-air rows](evidence/sandbox.6d/draft.log) passed. Regenerated 514 rows and paired index. Build solution, consumer and viewer, then replay with [Run-Sandbox6D](../scripts/Run-Sandbox6D.ps1) in a fresh output directory. For tables only run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6D.ps1 -Phase Report -Output docs/evidence/sandbox.6d`.

Plan f941fab, A/B 0223da2, C/D c1af22a, correction 789da31, costs 17039df, viewer 4b0f83a, binary consumer baa269b, supplemental probe 04beb3c, replay 7279975, evidence 03712b3. Launch hashes in adjacent .rev files. 6/6 behavior including failure, 3/4 targeted (headless, consumer, rise), 3/3 canonical, 3/3 hosts, 2/2 memory, 1/3 rendered. About 35 MB stored. No resource stops. Corrected replay omits the aborted process.

## Answers and stopping point

1. Separation and stream geometry dominated. A model without induced circulation limits inference.
2. Strength increased initial extraction slightly in inventory terms, then the low stream ran out of supply.
3. Fresh capture at 8 m/s varied from .15% lateral to 94.12% near the outlet after the allowance.
4. Best 97.29%. No 99% result.
5. The point estimate locates the rough transition. It misses its breadth and predicts too late inside the jet.
6. Sampled heat usefully changes rise. The evolved heater had modest influence.
7. Local air suffices for this objective. Thermal history by age remains unrepresented.
8. Cooling the upper layer did not make the low draft useful for clearing it.
9. W3 did not justify its extra work for the declared objective.
10. Independent and combined owners worked with no foundational changes.
11. Complete first-second scalar cost 34.68–35.89 ms and ~1.26 MB live including one smoke reader.
12. Intrinsic resistance governs rise. Carrier paths constrain supply. Global contact repair and dense exterior dominate storage work. Publication adds traffic.
13. **A** No identified correctness blocker for the bounded use. **B** Contact repair, exterior sparsity, cadence, idle overhead and capacity. **C** Age, entrainment, advected heat and induced circulation. **D** Source interception, sampled influence, independent lifetimes and coherent reads are sufficiently demonstrated.
14. Recommend qualified acceptance of 6D. Preserve all historical exceptions.
15. Recommend [Consolidation.1A](POST_SMOKE_CONSOLIDATION.md) as the next authorized decision. No further smoke checkpoint or audit begun.
