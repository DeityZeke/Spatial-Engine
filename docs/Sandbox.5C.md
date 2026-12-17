# Sandbox.5C | Predictive thermal refinement

16 December 2026 · [Frozen plan](Sandbox.5C-plan.md) `433d778` · implementation `c33db64` · [evidence](evidence/sandbox.5c/) · [interactive guide](Thermal-QuickStart.md#predictive-heater-room)

**Result.** Looking ahead reduced the largest local temperature error from 0.0273 K to 0.0060 K against the same reactive rule. Both passed the declared room gates. Predictive heat used about half the elapsed time of uniform quarter-meter heat. A fixed halo around the two known heater positions passed the same gates in roughly one eighth of predictive time. Keep both controls. There is no basis for promoting a general automatic controller.

[5B](Sandbox.5B.md) is accepted at `5eb6ef0` with its drift, dense ownership, scaling and numerical qualifications. The prior 1,985 to 536 unknown reduction and diagnostic workshop preparation improvement do not establish absolute ventilation accuracy. This checkpoint changes no production default.

## Mechanism and accounting

The [dependency audit](Sandbox.5C-plan.md#design-and-dependency-audit) led to a small separation. The [thermal writer](../src/Spatial.Thermal/RoomHeat.cs) receives geometry and optional immutable [rate observations](../src/Spatial.Thermal/RoomObservation.cs). Only the [adapter](../fixtures/Scaling/HeaterRoom.cs) knows PortAir. The still and prescribed paths never build A1. The caller supplies compatible balanced geometry-adjacent rates. The writer rejects stale identities, solid endpoints and unsupported pitches. Arbitrary external rate networks are outside this internal contract.

* A 4 m root can own 64 children of width 1 m. Each may own 64 quarter-meter children. Nodes use signed integer ticks. Internal branches hold addresses and timing, with zero contributing energy. A split assigns 1/64 of the homogeneous parent's joules to each child. A merge sums direct compatible children. The writer classifies known blocks and samples mixed material at meter precision. Unresolved blocks abort before replacement. A changed material exports its old energy and imports the introduced temperature. Occupancy changes invalidate rates.
* [Prediction](../src/Spatial.Thermal/RoomAdvance.cs) follows source placement. For each leaf sum absolute conductive powers and incoming rate times volumetric capacity times absolute donor contrast. Trigger above 0.01 K for 63 times this power times the shorter of 0.1 s and the current safe step, divided by leaf capacity. This assumes concentration into one child. It can over-refine diffuse flows. Sources split to the allowed pitch before input. C3 and C4 evaluate the same pre-step evidence once. C3 applies requests after mixing, C4 before. New gradients from the current deposit enter the next conductive stage. There is no recursive front search.
* [Interfaces](../src/Spatial.Thermal/RoomInterfaces.cs) use the smaller face once and two half-width resistances. Recompute conductances, donor mappings and the minimum stability limit after topology changes. Commit conduction and source input, then move air-carried energy from frozen donor values. Open ends have signed reservoir exchange. Opposing routes stay distinct. The sole global step respects both conduction and 80% outgoing volume limits.
* Siblings need compatible material, spread at most 0.009 K and at least 2 s since their parent's split. Source, pending demand and nested detail veto a merge. Parent-first inspection permits one level of retreat per update. Count the first veto per branch. In C4 through 360 s there were 221,658 demand, 4,004 nested, 100 age, 61 source and 26 spread vetoes. Mixed barriers also held in the channel.
* The working arrays cover resident leaf slots with high-water capacity. Reconciliation rebuilds **all** resident contacts and remaps supplied routes. Publication copies all authoritative cells and builds a lookup dictionary. Point reads try at most three depths. Box reads integrate overlap across all resident leaves. Activity records net conductive change, nonzero advected energy or source input in the last step, inherited on splitting and combined on merging. The inspection preview uses the current transfer state before the next deposit. Inactive leaves are eligible receivers. Only the untouched homogeneous case has a complete idle shortcut. No general sleeping algorithm was tested.

## Heater in the insulated room

[Raw comparisons](evidence/sandbox.5c/roomAccuracy.json) use 0.1 s for all five candidates. Start at 20 °C. Apply 800 W at (0.875, 0.875, 0.875) m, move to (5.125, 1.125, 1.125) at 6 s, remove at 12 s. Compare every quarter-meter center each second through 24 s, then at 60, 120, 240 and 360 s. Local boxes are [0,2)³ and [4,6) × [0,2)² m. Seam error covers both incident leaves. Centroids use excess energy. The [plan](Sandbox.5C-plan.md#fixtures-and-gates) fixes absolute floors and relative allowances. Maxima below can occur at different times.

| Candidate | Peak error K | Local max K | Seam K | RMS K | Box A / B max error J | Centroid m | Arrival s |
|---|---:|---:|---:|---:|---:|---:|---:|
| C0 uniform fine | 0 | 0 | — | 0 | 0 / 0 | 0 | 1 |
| C1 uniform coarse | 7.6961 | 7.6961 | — | .08245 | 3328 / 2601 | 1.966 | 5 |
| C2 fixed halo | .01463 | .03230 | .11942 | .00844 | 166.82 / 58.31 | .06315 | 1 |
| C3 reactive | .01412 | .02732 | .03671 | .00579 | 45.12 / 36.65 | .07221 | 1 |
| C4 predictive | .00551 | .00599 | .03672 | .00579 | 45.19 / 36.70 | .07228 | 1 |

C1 missed peak and local gates at 24 observations each, centroid and first-box energy at 25 each and second-box energy at 19. It missed arrival. C2–C4 passed every gate, including the arrival probe at (1.625, .875, .875) m above 20.05 °C. One-second sampling cannot resolve earlier differences. C4's advantage is local. Its seam, centroid and box maxima show no systematic advantage over C3.

![Peak excess](evidence/sandbox.5c/temperature.svg)
![Position along source line](evidence/sandbox.5c/front.svg)

| C4 second | 4 m / 1 m / 0.25 m | Active | Peak °C | Warm front X m |
|---:|---:|---:|---:|---:|
| 1 | 7 / 56 / 512 | 575 | 26.9391 | 1.625 |
| 6 | 7 / 25 / 2496 | 2528 | 27.7672 | 2.625 |
| 12 | 6 / 15 / 7232 | 7253 | 27.6495 | 6.625 |
| 24 | 6 / 0 / 8192 | 8198 | 20.2212 | 7.875 |
| 120 | 6 / 0 / 8192 | 8198 | 20.0385 | none |
| 240 | 8 / 0 / 0 | 8 | 20.0210 | none |
| 360 | 8 / 0 / 0 | 8 | 20.0192 | none |

The front is the furthest center over threshold on one line. Small changes can keep almost every record active. At 7 s, 64 of 4,418 records were inactive. C4 made four source splits, 126 transfer splits and 130 merges. Peak instantaneous merge disturbance was 0.001846 K, below 0.01 K. C3 reached 0.001849 K. Maximum absolute ledger residual over all observations was 2.29 × 10⁻¹⁰ J or less. The insulated mean is 20 + 9600/(512 × 1000) = **20.01875 °C**. At the cap C4 ranged from 20.018254 to 20.019245 °C. Coarse representation returned while real gradients persisted. No heat was erased.

![Leaf depths](evidence/sandbox.5c/depth.svg)
![Active volumes](evidence/sandbox.5c/active.svg)
![Topology events](evidence/sandbox.5c/events.svg)

The [atmospheric control](evidence/sandbox.5c/roomChecks.json) uses 1,169.5298 J/m³K and 0.0263 W/mK, 10 s steps, 2 W for 600 s then 600 s off. The source cell reached 64.140 °C and fell to 40.014 °C. The 1,200 J remained. There were 134 records and no transfer splits. The short prediction horizon and slow diffusion did not trigger a travelling adaptive front here. The synthetic k = 100 W/mK experiment accelerates observation. Neither control includes convection from buoyancy or a physical heater surface.

## Historical localized heater

The [original fixture](../fixtures/RefinementFixture.cs) supplies the slab, materials and historical fields. Matched 48 one-second steps deliver 307,200 J. C2 here covers 27 roots, the heated root and its neighbors. C4 reaches 1 m at most. [Raw results](evidence/sandbox.5c/roomSlab.json) include construction and publication separately.

| Case | Leaves | Source mean °C | Recovery | Local max K | Seam K | Line max K | RMS K | Advance ms |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Original 1 m | 131072 | 21.36316 | reference | 0 | — | 0 | 0 | 37.60 |
| Original 4 m | 2048 | 22.43720 | 0% | 1.4094 | — | .9678 | .027705 | 1.45 |
| Original patch | 2111 | 21.96454 | 44.01% | .7132 | .7132 | .7132 | .018923 | 7.02 |
| C2 | 3749 | 21.36357 | 99.96% | .01145 | .02780 | .02780 | .000910 | 10.94 |
| C4 | 3245 | 21.38829 | 97.66% | .18573 | .18573 | .06545 | .003169 | 15.64 |

Both clear 75%. The fixed halo moved the seam away from the source immediately. C4 spent fewer leaves and incurred more error near changing seams. Both added resolution using the same interface formula. This does not isolate placement from amount of detail or establish a better seam approximation. Residuals were below 1.3 × 10⁻⁹ J. All 3,749 and 3,245 new leaves registered activity at the last step. The [historical diagnostic](evidence/sandbox.5c/roomFaces.json) counted 40,140, 1,475 and 1,575 legacy leaves with a representable Celsius change in the last second respectively. That stricter test can hide small nonzero Joule changes. Compare authoritative counts directly. Single diagnostic timings include runtime warm-up effects.

## Complete practical cost

Ryzen 7 7800X3D, .NET 11.0.1, scalar Release. [Worker 1](evidence/sandbox.5c/roomTime1.json) · [worker 2](evidence/sandbox.5c/roomTime2.json) · [worker 3](evidence/sandbox.5c/roomTime3.json) · [timing table](evidence/sandbox.5c/timing.csv). Each trial constructs, registers off, drives the same 24 s stimulus in one-second requests, publishes, samples one point and integrates the first box each second. Native safe subdivisions differ from matched accuracy. No equivalence of individual trajectories between schedules is assumed. Five counterbalanced windows of at least 100 ms per lane. No windows dropped. All lanes met warm-up and early/late criteria. C1 drift reached −16.7%. C4 duplicate median gaps were 0.32%, 0.19% and 0.55%, leaving the material threshold at 10%.

| Candidate | Median ms 1 / 2 / 3 | Worker 1 CPU / wall ms per simulated s | Wall ms per illustrative 60 Hz tick | Allocated per replay MB |
|---|---:|---:|---:|---:|
| C0 | 105.18 / 102.67 / 102.96 | 4.557 / 4.383 | .0730 | 71.89 |
| C1 | .0093 / .0089 / .0083 | .00044 / .00039 | .0000065 | .0278 |
| C2 | 6.89 / 6.64 / 6.87 | .304 / .287 | .00478 | 5.33 |
| C3 | 53.78 / 52.86 / 53.27 | 2.279 / 2.241 | .03735 | 16.82 |
| C4 | 53.32 / 53.13 / 52.14 | 2.279 / 2.222 | .03703 | 16.79 |

C4 saved 48–50% vs C0 in all three processes. C2 beat C4 by about 87%. C4 and C3 are a cost tie under the rule. The fixed placements give C2 advance knowledge. Mobility beyond those patches remains untested. C4 median advance calls took 2.06–2.10 ms, about 0.206–0.210 ms per internal step including topology. Worst C4 synchronous construction, advance or publication reached 5.0133 ms. No sustained frame claim. Per-worker CPU quantization matters. C4 recorded 30–31 Gen2 collections across five windows per process, 5.18–6.10 ms total pause and last-GC large-object heap observations up to 7.34 MB. These are process observations influenced by preceding lanes. The table gives collection counts by generation and window totals. No individual pause bound follows.

![Cost and local accuracy](evidence/sandbox.5c/trade.svg)
![Phase costs](evidence/sandbox.5c/phases.svg)

[Separate instruments](evidence/sandbox.5c/phases.csv) place C4 contact rebuilding at 18.0–19.4 ms, prediction at 16.5–17.0 ms and conduction at 12.3–12.7 ms per replay. Source scanning and splitting share the split bucket. Construction and advance are inclusive. Do not add the nested phase times to them. Untimed diagnostic inspection stays out of canonical windows.

[Step isolation](evidence/sandbox.5c/roomFaces.json) found 53.333 s coarse, 1.667 s with one meter patch and **0.104167 s with one quarter-meter patch**, equal to full fine. Over 24 requests the three fixed layouts required 24, 24 and 240 steps, visiting 288, 4,824 and 93,600 contacts. At 134 leaves this is ten times the visits per second of one pass over its 390 contacts. A single pass would be unstable. No local timestepping savings were measured.

## Empty space and storage

[Diagnostic 1](evidence/sandbox.5c/roomMemory1.json) · [diagnostic 2](evidence/sandbox.5c/roomMemory2.json) · [extent table](evidence/sandbox.5c/extent.csv). Nine rotated windows per length after warm-up. Each implicit window has 64 trials. Each port window has one. Compare elapsed medians separately. Live managed deltas use forced collection outside elapsed trials. Construction and growth allocations measure traffic including temporary objects. They do not measure peak simultaneous scratch residency.

| Fixture and length m | Elapsed ms 1 / 2 | Heat bytes | Air and adapter bytes | One snapshot bytes |
|---|---:|---:|---:|---:|
| Implicit 128 | .583 / .582 | 121040 | 0 | 46704 |
| Implicit 256 | .593 / .586 | 121040 | 0 | 46704 |
| Implicit 512 | .586 / .580 | 121040 | 0 | 46704 |
| Port 32 | 2.865 / 2.624 | 100720 | 488088 | 26808 |
| Port 64 | 3.987 / 3.809 | 155560 | 951320 | 30920 |
| Port 128 | 6.088 / 6.050 | 232664 | 1877784 | 36720 |

**Thermal-only pass.** Two bounds and an inherited 20 °C value describe the unused x extension. The known-air fixture has no geometry reads, wind or route preparation. It starts with eight explicit roots (2,880 bytes total initial live state), then materializes a guard before heat can leave the represented region. Ten 0.1 s steps cannot traverse the distance to the closest outer x boundary. All lengths gave the same probe and region checksum, 29 materialized roots, 28 coarse, 56 intermediate and 512 fine leaves. Both elapsed changes per doubling were within 2% and live memory matched exactly. Construction allocated 3,712 bytes and growth 232,528 bytes. Of about 203 live bytes per leaf, edge capacity accounts for 32,768 bytes total, leaf/branch/request lists 8,352 and numeric scratch 9,536. The remainder includes tree nodes, ownership, dictionary, heater and object overhead. This is an explicit homogeneous extension with fixed cross-section. It does not handle unknown material or arbitrary sparse edits there.

**Integrated failure.** The port includes geometry, A1, mixed solve, full lift, adapter, heat binding, ten 0.1 s requests, publication and observation. The port boundaries and solved field vary with length. Treat this as operational scaling, without assuming physical equivalence to the implicit comparison. At lengths 32/64/128, 32/64/128 thermal root classifications plus 256 fine reads built 347/379/443 final leaves. Owner and imbalance arrays cover the full meter domain. The air partition grew 536 → 568 → 632, lifted faces 5,458 → 11,090 → 22,354 and wind samples 705 → 961 → 1,473. The eager adapter duplicates rate support. Construction allocation grew from 1.23 to 3.66 MB. Worker 1 preparation rose 2.25 → 3.12 → 4.78 ms. Thermal build plus binding rose .322 → .454 → .691 ms and advancement .269 → .391 → .596 ms. Port boundary link creation itself took median 1.0–1.2 µs, included in preparation. Insulated outer faces have no separate boundary pass. CPU clock granularity leaves zero CPU readings on some short windows. Use wall observations there.

![Live memory](evidence/sandbox.5c/memory.svg)

The separate **room** live sample at 6 s costs 6,634,320 / 3,128 / 470,584 / 495,296 / 495,296 bytes for C0–C4, about 202 / 391 / 201 / 196 / 196 bytes per authoritative leaf. Another retained view costs 2,619,648 / 936 / 194,592 / 202,128 / 202,128 bytes. C4 has 131,072 edge, 33,344 list and 40,448 numeric scratch bytes at 6 s. Capacity persists after retreat. C4 still has 524,288 edge and 131,168 numeric scratch bytes at 360 s. Leaf retreat alone cannot establish memory reclamation.

## Stable airflow, controls and limitations

[Structural checks](evidence/sandbox.5c/roomChecks.json) verify 8 → 71 → 134, 512 and 32,768 leaves, idle registration, exact uniform split and retreat, reactivation, history, toggling and simultaneous fronts. Reversing registration with fixed IDs and a zero-strength circuit preserved the final cell sequence. The sorted source owner keeps arithmetic order stable. This does not test arbitrary reorderings of floating-point reductions. Sealed routes, unknown materials and stale observations were rejected. The replacement ledger exported 4,000 J and imported 8,000 J. Sixteen seam faces received 6.4 J, matching the coarse loss within 4 × 10⁻¹³ J. A balanced opposing circuit moved 25 J into the receiving half. The prescribed 27 °C control held for 60 s.

The [first integrated launch](evidence/sandbox.5c/roomReplay1.log) stopped at a combined source and topology assertion. It demanded exact equality to 9,600 J and did not print operands. Changed the input equality to the preregistered ledger tolerance and included operands in future failures. [Worker 2](evidence/sandbox.5c/roomReplay2.json) and [worker 3](evidence/sandbox.5c/roomReplay3.json) both recorded 9,600.000000000002 J. There was no replacement launch. Both completed 138 checks each, including 60 s at 27 °C with peak drift 2.48 × 10⁻¹⁰ K.

In the single-opening channel, C4 heated upstream then near the aperture and ran strength 1, 2 and 0.5 for eight seconds each. The thermal count rose 347 → 473 → 536 → 599. Five thermal bindings include the initial one. One captured air solution retained all 536 owners, identical owner map, identical signed rates and zero extra wind samples. No path from the thermal writer to preparation or projection exists. C4 reached 82 steps, exported 0.41024 J net and retained 9,599.58976 J. No merge occurred on this short port replay. The prescribed circuit exercised retreat. Strength changes rescale the outgoing stability limit. There is no inference of submeter transfer from meter air.

![Air and heat](evidence/sandbox.5c/air.svg)

Cold geometry plus A1 and mixed preparation took 45.93 / 47.64 ms and adapter construction 4.84 / 4.95 ms. Subsequent instrumented C4 consumption cost 11.83 / 11.70 ms for 24 s. Worker 2 includes 7.42 ms advancing, 1.21 ms publishing and .60 ms reading. Binding and remaps together were 3.53 ms and advection .54 ms. These nested costs overlap the earlier totals. One preparation was shared by the control and all candidates. The extent windows above provide separately timed complete construction-through-read costs. Two diagnostic processes do not support ranking integrated performance.

## Laboratory and verification

[Launch instructions](Thermal-QuickStart.md#predictive-heater-room) · [Predictive](evidence/sandbox.5c/predict.png) · [Reactive](evidence/sandbox.5c/react.png) · [Circuit](evidence/sandbox.5c/loop.png) · [Prepared channel](evidence/sandbox.5c/channel.png)

[Release solution](evidence/sandbox.5c/build.txt) and [Godot build](evidence/sandbox.5c/viewer.txt) passed with zero warnings and errors. [Historical verification](evidence/sandbox.5c/regression.txt) covers 176/176 Release groups, independent occupation, thermal, wind and flow readers, Sandbox and 3A–3C, 4A through G2, four 5A checks against archived results excluding timers, and 12,991 5B controls. [Scaling](evidence/sandbox.5c/verify.txt) and [F2](evidence/sandbox.5c/f2.txt) passed. [Headless](evidence/sandbox.5c/headless.log) and [rendered](evidence/sandbox.5c/rendered.log) matched byte for byte on four observations and exited with code 0.

Run [the script](../scripts/Run-Sandbox5C.ps1) in a fresh directory for the corrected cases. For report-only regeneration copy the JSON files into a fresh directory and run the Report phase after the Release build. Nine SVGs and three CSVs regenerated byte for byte and the SVGs parsed successfully.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox5C.ps1 -Phase All -Output artifacts/replay-5c
```

Budget used three timing processes, three integrated including the aborted one, five targeted including headless, two memory workers and one rendered launch. Successful console diagnostics sampled peak working sets below 112 MB. No continuous peak log for the Godot host or failed launch. Evidence under 2 MiB. Measurements were made incrementally after the plan and before the implementation commit. The later viewer preview and reporting additions do not participate in timing. Historical verification and regeneration were separate.

## Decisions at the stopping point

1. **Supported.** Heat follows source movement and approaching changes automatically in the synthetic room. Slow atmospheric transfer remained source-local.
2. **Supported.** Pre-transfer detail reduced worst local error. It did not reliably improve every metric.
3. **Mixed.** C4 tied C3 on practical cost. Known-site C2 was much cheaper and recovered more of the historical heater error. Two adaptive levels allow quarter-meter behavior. Their independent value over a single adaptive level at equivalent fidelity remains inconclusive.
4. **Supported.** Detail retreated with conserved energy and bounded merge disturbance. Allocated capacity remained.
5. **Supported within pitch.** Thermal ownership changed under stable prepared flow. Arbitrary finer interpolation remains unsupported.
6. **Supported for known empty extension only.** Heat stayed within 10%. Full channel cost failed.
7. **Unresolved scaling.** A1 coverage, full indexing and lift, adapter copying, materialized port roots and full remaps remain.
8. **Measured penalty.** The global limit increased pass count tenfold for one patch. Spatial savings still survived against C0.
9. **Priorities.** Contact rebuilds and prediction dominate C4. Mapping is significant under flow. Publication and retained capacity matter for history.
10. **Supported as a starting control.** The 5B connection network supplies consistent P0 rates. Travel delay, gusts and persistence across edits remain [research](ENVIRONMENTAL_TRANSPORT_NETWORK.md).
11. **Necessary separations.** Keep geometry version, signed air support, thermal authority, source lifetime and observation independent. A narrow adapter sufficed.
12. **Smallest next test, pending authorization.** Change only contact reconciliation to replace incident seams and compare against full rebuilds on the same C4 decisions, including ordering, conservation, local errors, memory and total replay cost. Keep timestep and airflow fixed. Stop here.
