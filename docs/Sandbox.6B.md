# Sandbox.6B | Ventilation of an accumulated smoke layer

**Ready for qualified review.** Keep V1 passive escape as the simplest experimental behavior. A newly opened roof vent sustained discharge well above the source rate. Smoke already in the room fed the opening while the layer receded. Additional drift accelerated early escape but increased local depletion. Neither run reached 90% removal in the allotted time. This is a smoke gameplay experiment with still ambient air. It establishes no pressure, air replacement, real-world fire or ventilation prediction.

[Open Smoke Lab](Smoke-QuickStart.md) · [Paired volume and raw sequence](evidence/sandbox.6b/index.html) · [Frozen plan](Sandbox.6B-plan.md) · [Correction](Sandbox.6B-corrections.md) · [Supply amendment](Sandbox.6B-replenishment.md) · [Evidence](evidence/sandbox.6b/)

![Exterior plume above the loaded workshop](evidence/sandbox.6b/clean.png)

## What changed

Started 17 December 2026 on clean main at `d06fb5b7ba781ee730f3aa28e7182c60484b5cf9`, accepting [6A-C](Sandbox.6A-C.md) with its limits. Plan `bcc243e` preceded the implementation. `60e1e07` contains the boundary path, starting states code and adaptive index correction. The original deep and matrix observations stand. Amendment `96e87a5` precedes supplementary measurements. `68cfcbe` adds probes, checks, timings and the lab, `28916f0` regenerates evidence, `c26c32d` archives it. No change to production choices, wind, heat or Core.

The [smoke owner](../src/Spatial.Smoke/Ventilation.cs) binds a verified, ordered set of quarter-meter face tiles between steps. It rejects overlapping faces, unsupported geometry, occupied tiles and conflicting replacements. Bind pins the adjacent cells before evaluating transfer. Interior solids use meter support. Roof tiles bridge into an explicit 8 × 4 × 8 m exterior. Sides there reflect. The upper boundary finally removes smoke. Wall fixtures exhaust directly to a clean sink. One face has one signed transfer. The old whole-top diagnostic remains separate.

- **V0** runs the sealed equations. A reclosed V1 or V2 retains the exterior, including any plume already above the roof.
- **V1** uses ordinary preferential rise and diffusion. For inside and outside concentrations a and b in U/m³, upward discharge per m² is 1.5a/(1+b/1.5) + .36(a−b). Horizontal faces use the [planned diffusion rule](Sandbox.6B-plan.md). Room transport reads frozen donor states, predicts refinement, stages all transfers, then commits. No path search, forced minimum or remote draw.
- **V2** adds .6a U/(m² s) of outward smoke drift on open faces. The positivity bound covers two possible outward faces, ordinary spread and rise. Both laws can take the nominal .025 s step at the canonical coefficients. Larger requests subdivide. Simultaneous opposing transfers on different faces remain separate. One face carries the net of its physical terms.
- **V3** stayed conditional. Both candidates could answer the scalar question. Neither prescribes bulk volume movement. Ambient air implicitly accommodates relative smoke motion locally. There is no independently paid replacement volume, gas continuity, pressure potential, forced room circulation or oxygen balance. The low vent cannot induce a draft. A carrier model would need separate compatible boundary and volume ledgers.

### Starting state and deep replay

The sealed 8 m cube starts empty with a centered four-cell emitter at y=.375 m, 2 U/s, no loss. Use [the accumulation sequence](evidence/sandbox.6a-c/sequence.html) for first ceiling contact, lateral spread and layer growth. [Starts](evidence/sandbox.6b/starts.json) reproduced sealed record counts, inventory and profiles at 3, 18, 54, 128, 419 and 1,024 seconds per model. Stored cells and resumed cells matched exactly, including a full second from 128 s and one step from 1,024 s. Preparation elapsed including checkpoints, audits and earlier resumption checks was 15.90 / 15.46 / 8.24 s to 1,024 for C0 dense / C1 cubic / C3 layered. Initial construction plus source cost was 2.770 / 2.362 / .026 ms in that order in one process. These are setup observations with first-use effects.

At 1,024 s the room held 2,048 U with a 2.5 m upper layer. Open a 2 × 2 m central hatch at +0, keep emitting until +16, close at +64, reopen at +80 and stop at +160. No dissipation, retirement, imports or displacement. Net removal is initial inventory less current inventory, charging all 32 new units against evacuation. Outer removal subtracts the represented exterior too. No molecule tracking.

| C0 | First ≥.001 U escaped | Room 25 / 50 / 75% | Outer 25 / 50 / 75% | Final room / outside / escaped U | Final depth | Last crossing U/s |
|---|---:|---:|---:|---:|---:|---:|
| V1 | .975 s | 29 / 63 / 125 s | 34 / 68 / 129 s | 294.617 / 16.872 / 1,768.511 | 1.50 m | 4.699 |
| V2 | .950 s | 23 / 52 / 108 s | 28 / 56 / 112 s | 213.791 / 12.019 / 1,854.190 | 1.25 m | 3.571 |

[Clearance by lane](evidence/sandbox.6b/clearance.csv) uses first whole seconds. No lane reached 90 or 99% at either boundary. Final C0 net room removal was 85.6% and 89.6%. Both exceeded the 25% minimum and desired 50%. V2 improved net removal by **4.61%** over V1, below the 10% threshold. Residual discharge was still positive. Exhaustion and asymptotic equilibrium remain unresolved.

![Passive room, exterior and escaped inventory](evidence/sandbox.6b/inventory1.svg)

V1 moved 5.868 U in the first step and 331.807 by +16. At +64 the room held 1,005.582 U and the exterior held 62.200 U. The next step had zero crossing and 61.860 U outside. The room stayed constant while exterior smoke continued upward. At +80.025 discharge resumed at 143.52 U/s. V2 behaved similarly with a larger impulse. [V2 inventory](evidence/sandbox.6b/inventory2.svg) · [Complete raw series](evidence/sandbox.6b/deep.json)

## Supplementary replenishment and backfeeding

The [passive observer](../src/Spatial.Smoke/Replenishment.cs) reconstructs signed transfers from the same frozen state on a fixed .25 m thick patch under the selected opening. For the central hatch this is 1 m³. Incoming and return split the side and lower faces by sign. Through and back split the roof faces. The patch has no direct source. Full room change equals generation minus signed crossing. The [records](evidence/sandbox.6b/supply.json) contain all rings, ten quarter-meter depth samples, the instantaneous layer mean over covered heights, per-side rates and integrals. [Condensed CSV](evidence/sandbox.6b/replenishment.csv) includes inventory changes since the previous observation. Rates describe the last step, concentrations the resulting state. Source at +16 is the final emitting step.

| C0 V1 time | Patch / ring 1 / 1 m below / layer mean U/m³ | Incoming U/s | Discharge U/s | Source U/s | Room U | Reach m |
|---|---:|---:|---:|---:|---:|---:|
| .025 | 25.68 / 31.48 / 13.18 / 12.69 | .08 | 234.73 | 2 | 2,042.18 | 0 |
| 1 | 17.36 / 25.42 / 12.93 / 12.50 | 23.38 | 25.48 | 2 | 2,011.78 | .25 |
| 8 | 13.18 / 20.52 / 9.22 / 11.69 | 18.94 | 19.19 | 2 | 1,880.74 | 1 |
| 16 | 11.74 / 18.81 / 7.45 / 10.86 | 17.92 | 18.06 | 2 | 1,748.19 | 1.5 |
| 64 | 6.45 / 11.98 / 1.57 / 7.84 | 12.87 | 12.96 | 0 | 1,005.58 | 3 |
| 80 | 19.29 / 19.43 / 4.09 / 7.85 | — | 0 | 0 | 1,005.58 | 3 |
| 84 | 7.67 / 13.05 / 2.56 / 7.29 | 13.69 | 14.10 | 0 | 933.68 | 3 |

Reach is the furthest square ring with ≥10% departure from the matched sealed trajectory. Late reach includes whole-layer recession. The selected-patch flux observer stops on closure, while concentration probes continue. At +16 V1 net room slope was −16.06 U/s. Its 312.00 U incoming and .00144 U return support 331.81 U discharge by drawing on the original 31.55 U patch. V2 supplied 21.47 and discharged 21.58 U/s then, with patch concentration 7.72. These **realized rates** leave the maximum capacities unknown.

![Passive supply, discharge and generation](evidence/sandbox.6b/rates1.svg)

| C0, through +84 s | Incoming / return U | Through / back U | First below 75% | Within 10% of first ring after closure |
|---|---:|---:|---:|---:|
| V1 | 1,109.604 / .00186 | 1,146.323 / 0 | .100 s | 2.25 s |
| V2 | 1,276.777 / .00193 | 1,317.374 / 0 | .050 s | 3.25 s |

**Replenished, locally depleted.** Neither retained 75% of starting concentration. The pulse at opening exceeded supply. The surrounding field then largely matched discharge, and recession continued after removal. C3 had the same depletion and recovery times. Maximum tested patch closure error was below 2.2×10⁻¹¹ U. No observed full empty column with a loaded neighboring ring through +84. Lower samples alone approached zero. One sign reversal was flagged per long case around the reopening transition. The counter carries the prior open reading across closure, so that count cannot resolve an isolated physical reversal. Short runs showed zero reversals. No sustained alternating pattern appeared. Nothing here excludes sub-sample artifacts elsewhere.

The .0125 versus .025 s comparison at +8 s changed gross supply by ≤.265 U and crossing by ≤.269 U across both laws and both representations. Maximum local concentration discrepancy was .00705 U/m³. All passed. C0 passive single offset discharge was 63.76 U versus 63.72 from that same opening with its twin open for eight seconds. V2 gave 86.96 versus 86.87. A small reduction is consistent with shared supply. Strong competition remains unproven. A sealed partition admitted zero supply. Opening a remote passage allowed C0 V1 .01268 U in and .01143 U through over six seconds. After passage closure the isolated side still contained smoke. The source side held 62.5553 U across the next six seconds.

The existing staged calculation already supports simultaneous resupply and discharge with finite one-step support. No added propagation mechanism was warranted. Keep [bounded backward demand and explicit reservoir alternatives](ENVIRONMENTAL_SMOKE_RESEARCH.md) deferred. [V1 concentrations](evidence/sandbox.6b/profile1.svg) · [V2 concentrations](evidence/sandbox.6b/profile2.svg) · [V2 rates](evidence/sandbox.6b/rates2.svg)

![Measured transfer arrows and raw section](evidence/sandbox.6b/v1-0120-supply.png)

## Aperture and source experiments

[Matrix](evidence/sandbox.6b/ports.json) and [series](evidence/sandbox.6b/series.csv). C0 starts deep with 2 U/s throughout. At +12 s room mass equals 2,072 U less signed crossing. The 2 m row comes from the matched deep trace. For roof ports subtract exterior inventory to obtain external loss. Wall crossing is already external.

| Opening | V1 / V2 crossed U | V1 / V2 exterior U | V1 / V2 final U/s |
|---|---:|---:|---:|
| .25 m square | 11.70 / 17.54 | 3.10 / 4.86 | .963 / 1.437 |
| .5 m | 33.99 / 48.96 | 10.14 / 15.44 | 2.742 / 3.901 |
| 1 m | 93.21 / 126.01 | 31.95 / 45.83 | 7.214 / 9.498 |
| 2 m | 258.64 / 329.51 | 102.50 / 138.13 | 18.543 / 22.463 |
| 1 m offset ±2.5 m | 91.89 / 123.55 | 31.50 / 45.20 | 7.039 / 9.156 |
| High east wall | 69.95 / 85.23 | 0 / 0 | 5.052 / 5.925 |
| Low east wall | <3×10⁻¹⁰ each | 0 / 0 | <3×10⁻¹¹ each |
| High and low | 69.95 / 85.23 | 0 / 0 | 5.052 / 5.925 |
| Twin 1 m hatches | 141.53 / 192.05 | 31.65 / 45.49 | 7.100 / 9.275 |
| .5 and 1 m | 82.89 / 116.04 | 10.19 / 15.75 | 2.711 / 3.838 |
| Sealed | 0 / 0 | 0 / 0 | 0 / 0 |

Increasing area 64× produced about 22× passive crossing. Outlet depletion, replenishment and exterior loading matter. Step halving and matched representation checks show little numerical contribution on tested arcs. No independent bound on air availability follows. The offset worked without routing. High wall support spanned 6.75–7.75 m. The remaining top .25 m held 491.18 / 488.39 U. The low wall (.5–1.5 m) produced tiny nonzero transfer from diffuse smoke. Adding it had negligible effect. The two roof ports at x=±2 m shared equally at +6 (7.341 U/s each V1). Unequal ports passed 2.748 and 7.347 U/s. Closing the second left the first operative.

| 1 m hatch | Low / matched / high generation U/s | Measured input / mean discharge | Room change U in 12 s |
|---|---:|---:|---:|
| V1 | 1.940 / 7.761 / 15.522 | .250 / .998 / 1.995 | −69.92 / −.17 / +92.91 |
| V2 | 2.622 / 10.490 / 20.979 | .250 / .997 / 1.993 | −94.57 / −.33 / +125.46 |

The no-input means set the three branches before emission. These near-matches are finite-window observations. From empty, .5 U/s through the same setup yielded exterior RMS radial widths .626 / .629 m at +12 versus 1.008 / 1.082 m loaded. At +24 the weak cases held 6.934 / 6.698 U in the room and .874 / .909 outside. The stronger plume spread further here. The two initial states also differ in concentration and source history.

## Local repair and numerical assurance

[Focused checks](evidence/sandbox.6b/ventChecks.json) opened one tile at signed tick (−14,31,−14) over a loaded C3 slab. One request split one meter family before any flow. Reconstructed room samples were identical across the edit. Uniform meter records stayed at 256. Fine records rose from 6,144 to 6,208 and slabs fell from 640 to 636, taking leaves from 7,040 to 7,100. The other 159 slab groups stayed condensed. The first .025 s moved .09012 / .11919 U. The target regained slab form 1.5 s after closure. At +12 s after closure the counts had returned to baseline, with one additional merge and no immediate reopening.

Spatial repair was local. **Maintenance still traversed all 7,100 leaves**, deriving six candidate neighbors per leaf and rebuilding 21,816 contacts. The first step evaluated 21,816. Total reconstructed over the pulse and recovery was 43,452. Compare [6A-C](Sandbox.6A-C.md)'s 27,840 for an isolated pulse. Exactly 7,036 leaves outside the changed family participated in maintenance. V1 / V2 bind took .896 / .861 ms and the first response .451 / .429 ms, about 1.35 / 1.29 ms together. Maximum subsequent step was 1.977 / 1.286 ms. Single instrumented events, including global work. For comparison the central 2 m opening split four families and rebuilt 22,344 contacts. Passive re-opening after settlement rebuilt 4,392. No connectivity redesign here.

Room plus represented exterior equals initial + emitted + imports − wall and outer exits − dissipation − displacement − retirement. Independent sample sums, nonnegativity, signed internal cancellation and source history were checked across both laws. Sealed intervals and 32 toggles had zero accepted closed transfer. Verified rejection of invalid coverage and overlap, held views, uniform diffusion with zero rise, analytical first flux, reversed aperture and source registration, differing publication frequency and reflection. Registration updated existing source IDs in reverse, with sorted storage. This is a limited order check. The three-second mirror error was about 3.6×10⁻¹⁵ U/m³. C0 evaluates room neighbors independently but shares outlet and exterior code. Analytical, blockage, local and timestep tests complement this common-mode limitation.

| Maximum absolute difference vs C0 | Deep C1 | Deep C3 | Matrix C3 |
|---|---:|---:|---:|
| Mean / local including seams U/m³ | .00032 / .02064 | .04854 / 2.5163 | .02917 / 2.3949 |
| Vertical / horizontal center m | .000062 / <1e−12 | .0010 / <1e−12 | .0430 / .00158 |
| Depth m / ceiling coverage fraction | 0 / 0 | .25 / 0 | 0 / .02344 |
| Crossing U / rate U/s | .01233 / .00605 | 2.321 / .1529 | 1.150 / .1654 |
| Outlet mean / near patch U/m³ | .00062 / .00068 | .06835 / .1663 | .2782 / .3368 |
| Exterior peak error U/m³ | .00041 | .09214 | .1261 |
| Plume center height / width m | .000009 / .000007 | .00206 / .00217 | .20391 / .16326 |

These maxima include tenuous exterior tails. Width and height gates require ≥.01 U. Matrix above-wall discrepancy ≤.017 U. First exit differences were within 1 s, and every paired clearance milestone was within 1 s. No tested [spatial or rate gate](evidence/sandbox.6b/exceptions.csv) failed over the sampled comparisons. Unreached thresholds remain inconclusive. C3 preserves the gross behavior here with clearly larger local errors. The independent dense reference remains necessary.

## Complete cost

[Worker 1](evidence/sandbox.6b/price1.json) · [2](evidence/sandbox.6b/price2.json) · [3](evidence/sandbox.6b/price3.json) · [Cost components](evidence/sandbox.6b/costs.csv) · [Distributions](evidence/sandbox.6b/operations.csv) · [Diagnostic phases](evidence/sandbox.6b/phases.csv)

Windows, Ryzen 7 7800X3D, .NET 11.0.1 workstation GC, SDK 11.0.101, single-threaded scalar Release. Each trial restores outside timing and measures 48 requests of .25 s including updates, publication, point and region consumption. Open central at 0, remove at 2, close at 3, offset at 4, close at 7, twins at 8, first only at 10. V0 stays sealed. Five rotating and reversing windows per worker, after bounded stabilization. Per-worker elapsed medians of window means, CPU trial medians from the process clock, allocation per 12 s. Event costs are included. Frame equivalents divide by 60 and imply no frame target.

| Key and model | Elapsed ms/s by worker | CPU ms/s | ms per 60 Hz frame | Allocation MB |
|---|---:|---:|---:|---:|
| 0 C0 V1 | 17.34 / 17.87 / 20.01 | 16.93 / 18.23 / 20.83 | .289–.334 | 56.92–56.93 |
| R C0 duplicate | 17.37 / 17.92 / 20.32 | 18.23 / 18.23 / 20.83 | .290–.339 | 56.92–56.93 |
| 1 C1 V1 | 18.54 / 17.92 / 20.12 | 19.53 / 18.23 / 22.14 | .299–.335 | 58.37–58.39 |
| 3 C3 V1 | 9.18 / 8.73 / 11.51 | 9.11 / 9.11 / 11.72 | .146–.192 | 23.45 |
| 2 C3 V2 | 10.83 / 10.26 / 13.17 | 10.42 / 11.72 / 13.02 | .171–.220 | 24.85 |
| S C3 V0 | 4.53 / 4.12 / 4.20 | 5.21 / 3.91 / 3.91 | .069–.075 | 16.88 |

All warm gates passed. Absolute first-to-last drift ≤8.4%, duplicate gaps ≤1.56%. Material threshold 10%. C3 V1 saved 42.5–51.1% versus C0 and 42.8–51.3% versus C1. V2 cost 14.5–18.0% more than C3 V1. Cross-worker variation matters. First trials include first-use effects. Median restore was 3.66–3.97 ms C3 V1. Its 12 s trace spent 94.89–128.42 ms advancing, 7.02–7.26 publishing, .011–.054 in point reads, .67–.86 in region reads and 2.35–2.43 binding. Medians need not sum. The separately instrumented C3 passive trials spent 44–76 ms on the exterior, 38–45 on room transport, 12–14 on connectivity and about 3 on inspection. Prediction also runs in transport. Do not add these diagnostics to complete timings.

Each worker recorded 240 C3 V1 requests. All times below are in ms.

| Worker | Mean | Median | p95 | p99 | Max |
|---|---:|---:|---:|---:|---:|
| 1 | 2.313 | 2.228 | 4.531 | 5.698 | 5.811 |
| 2 | 2.203 | 2.165 | 4.385 | 5.481 | 5.861 |
| 3 | 2.893 | 2.808 | 4.947 | 6.149 | 6.526 |

Worker 1 medians in ms were 4.53 opening, 2.42 stable single, 2.71 removal, 3.47 closing, 2.24 closed, 5.70 offset reopening, 2.17 twin opening, 1.38 stable twin, 1.31 closing the second. Different times and states confound isolated area comparisons. The sealed control's operation names denote matched schedule slots. The C3 V1 windows saw 28 / 29 / 28 collections in each generation, total pauses 2.845 / 2.946 / 2.559 ms and last LOH sizes 7.22 / 5.73 / 6.60 MB. No rare-stall conclusion.

In the instrumented deep run the C3 passive update cost for the last second at +12 / 64 / 80 / 160 was 16.74 / 10.95 / 6.11 / 9.69 ms with 23,712 / 17,904 / 3,624 / 15,432 links. Reopening reactivates work. Cost can fall with the active layer but the dense exterior still scans on every step.

### Ownership

[Live run 1](evidence/sandbox.6b/live1.json) · [Live run 2](evidence/sandbox.6b/live2.json). Independent forced collection probes outside pricing. Decimal MB rounded, both workers agree at shown precision. Reader is incremental live memory for one retained publication. Early means .25 s with a 4 m exterior. The final capacity stress explicitly turns on 1/s loss after 20 s without a source and 4 s closed. It is excluded from natural clearance.

| V1 | Restored owner | Early owner | Early reader | Owner after 20 s vent | Idle owner after explicit loss |
|---|---:|---:|---:|---:|---:|
| C0 | .591 | .856 | 1.180 | .856 | .856 |
| C1 | 4.924 | 5.189 | 1.295 | 4.697 | 3.155 |
| C3 | 2.265 | 2.617 | .683 | 2.300 | 1.648 |

Restoring C3 rebuilds a 1,310,720 B contact allocation instead of carrying the continuous 6A-C high-water mark of 2,621,440 B. The two owner figures answer different lifetime questions. Even after returning to eight records that restored capacity persists. Four idle seconds took 15.92 / 18.52 ms for C3 versus 93.19 / 92.23 for C0. Doubling exterior height to 8 m adds 16,384 cells, .262 MB owner and .131 MB reader. C3's ten early steps changed from 3.58 to 4.36 ms and 6.50 to 7.14 ms. C0 and C1 short timings varied in sign or size. No stable scaling law or boundary-only work established.

## Interactive review and verification

[Quick start](Smoke-QuickStart.md) · [Controls and replay](../tools/Spatial.Viewer/SmokeVentLab.cs) · [Rendered](evidence/sandbox.6b/rendered.log) · [Headless](evidence/sandbox.6b/headless.log) · [Diagnostic cost](evidence/sandbox.6b/rendered-cost.json)

The existing lab retains original modes, sources, free flight, orbit, cuts and record inspection. A synchronized workshop adds C0, C1, C3 and alternate-law C3. Play, pause, single step, continuous process advancement, both jumps, paired and separate toggles, size and position input, high wall, sealing, switching candidates, retained exterior, reopening, clean presentation and exit were exercised by the lab replay. Automation drives the same handlers with scripted simulation batches. No claim of human usability testing or a sustained interactive frame budget. Raw roof and exterior samples stay on separate sides of the shader plane. Only the presentation uses interpolation and procedural texture.

In the [paired sequence](evidence/sandbox.6b/index.html), the plume first appears directly above the opening. The raw first step has no distant escape. No visible sealed leak, premature clearing, distant wall pileup, unrelated reset or obvious refinement seam was seen at these capture times. The plume is wider under heavy discharge, weakens later and ends at a hard exterior cutoff. After closure a detached remnant is expected, with zero further crossing. Concentration recovery and the reopening impulse appear in raw data. No repeated snapping or alternating empty column was evident. Bright ceiling smoke obscures fine variation even with reduced extinction. Raw cuts show local depletion more clearly. The axis-aligned cases and spaced captures cannot rule out transient merge jumps, off-axis artifacts or low-level oscillation. Use the raw values to assess them.

On the RTX 4070 Ti SUPER with a 60 Hz cap, 16 frames per view averaged 1.05 ms canvas CPU for volume with overlays, 1.99 for supply, 2.56 for wire and .26 for volume without overlays. Frame waits after stepping averaged 14.91–15.94 ms. These are sequential short diagnostics with pacing and first-use effects. Canvas timing excludes GPU completion. The lab’s arrow probe is separate from canonical pricing.

### Reproduction and attempts

Run from the repository root with the installed .NET and Godot versions. Use a fresh output directory for a future independent replication. Regeneration alone reads archived JSON and images.

```powershell
dotnet build examples/Spatial.Smoke.Sample -c Release
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6B.ps1 -Phase Report -Output docs/evidence/sandbox.6b
# Full independent replication when authorized
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6B.ps1 -Phase All -Output artifacts/replay-6b
```

The [solution](evidence/sandbox.6b/build.txt) and [viewer](evidence/sandbox.6b/viewer.txt) built without warnings or errors. [176/176 groups](evidence/sandbox.6b/tests.txt), [scaling](evidence/sandbox.6b/verify.txt), [expiry](evidence/sandbox.6b/f2.txt), [historical and independent consumers](evidence/sandbox.6b/history.log) passed. This includes 304 prior 6A rows excluding timers, smoke symmetry and consumer, geometry, heat, openings, local and transfer checks. All six archived starts were found byte-for-byte in the viewer assembly. The revision file identifies the verified runtime commit. The report command checked 1,093 conditions including standalone C3 correspondence and headless/rendered agreement. Fourteen CSV, HTML and SVG files regenerated byte-identically.

| Budget | Actual launches |
|---|---|
| Extended 4/4 | starts, [aborted deep](evidence/sandbox.6b/deep-first.log), corrected deep and ports |
| Targeted 4/4 | ventChecks, supply, [headless jump assertion](evidence/sandbox.6b/headless-first.log), corrected headless |
| Canonical 3/3 | price1, price2, price3 |
| Live memory 2/2 | live1, live2 |
| Rendered 2/3 | [first capture](evidence/sandbox.6b/preview/rendered.log), final with clearer outlines |

The failed jump used exact equality after repeated floating-point time increments. The corrected verifier requires clock agreement within 10⁻⁷ s and inventory within 10⁻⁶ U. No model or acceptance threshold changed. Both rendered state files matched the corrected headless file byte for byte. Supplementary supply produced 23,405 checks and 1,876 observation rows. Retained evidence about 26 MB. Successful console peak working set ≤209 MB, allocation traffic ≤4.54 GB per process. The final rendered process peaked near 405 MB. Limits were sampled, with no reported budget stops. Builds, historical verification and deterministic regeneration are separate from experimental launches.

## Decisions and stopping point

| Question | Finding |
|---|---|
| 1. Natural escape | Supported within the scalar model at a newly opened aperture. |
| 2. Passive behavior | Rise, lateral resupply, plume, recession, closure and renewed discharge emerged without steering. |
| 3. Extra influence | Unnecessary for this goal. V2 accelerated early discharge and missed the final benefit gate. |
| 4. Size and position | Strong sublinear area response, modest offset penalty and less removal from the high wall. |
| 5. Lower inlet | Negligible effect here. Physical replacement-air influence is untested. |
| 6. Multiple openings | No double withdrawal or ordering discrepancy observed. Only weak competition measured. |
| 7. Layer recession | Supported under the depth rule. Complete clearance remains inconclusive. |
| 8. Loaded slab | Exact restoration before first fine transfer and subsequent recondensation supported. |
| 9. Unrelated work | One local split triggered a full connectivity pass. Computational locality unsupported. |
| 10. C3 | Useful qualified candidate with greater local error. Preserve C0 reference and C1 control. |
| 11. Dominant cost | Exterior and room face traversal in C3, contact capacity in adaptive owners, material reader copies. |
| 12. Missing physics | Bulk replacement, pressure, circulation, thermal feedback and external carriers need other models. |
| 13. Independence | Smoke works without wind or heat and owns its history, rates and removal. |
| 14. Acceptance | Recommend accepting the bounded experiment with its measurement and numerical limits. No production selection. |
| 15. Next question | [6C](ENVIRONMENTAL_SMOKE_RESEARCH.md) should test external influence without double transport. Review [6D](ENVIRONMENTAL_SMOKE_RESEARCH.md#6d--thermal-coupling) for independent heat observations before [consolidation](POST_SMOKE_CONSOLIDATION.md). |

Stop at 6B. No further implementation authorized.
