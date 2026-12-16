# Sandbox.5A · Conservative thermal advection

| Measurement | Conduction only T0 | Prescribed flow T1 | Direct A1 T2 | Corrected T3 |
|---|---:|---:|---:|---:|
| Uniform drift at 60 s, K | 0 | 0 | 159.377 | 2.78e−10 |
| Max absolute divergence, s⁻¹ | 0 | 0 | 0.546896 | 2.16e−13 |
| Independent energy discrepancy, J | 0 | 0 | 2.86e−6 | 6.68e−6 |
| Solid-face leakage, m³ | 0 | 0 | 0 | 0 |
| Centroid error, empty 8 m translation | 8 m stationary | 0 m | 0 m | 0 m |
| Numerical steps over 18 s | 180 | 205 | 500 | 700 |
| CPU ms per simulated second | 8.68 | 15.63 | 51.22 | 190.97 |
| CPU ms amortized per 60 Hz frame | 0.145 | 0.260 | 0.854 | 3.183 |
| Retained increment, MiB | 7.13 | 8.82 | 10.80 | 13.90 |
| Allocated MiB per simulated second | 10.97 | 14.77 | 18.01 | 23.92 |

Rows 1–3 use the original 1 m sandbox, uniform 50 °C, matched reservoir, 0.25 m/s east, E16 where applicable, zero conductivity. Leakage covers the tested solid interfaces. The isolated centroid control uses a compact symmetric pulse. Performance uses medians of three Godot replays including edits and publication. Memory is separate live ownership on the same geometry excluding pre-existing occupancy. [Frozen plan](Sandbox.5A-plan.md) · [Raw files](evidence/sandbox.5a/) · [Launch](Thermal-QuickStart.md#thermal-advection-lab)

**Decision.** Retain T1 as the conservative reference. Reject direct A1 face averages for fixed-density thermal transport. Keep T3 as a bounded diagnostic. It restores constant temperature but changes the input flow and can block for nearly half a second. No production defaults changed. The strongest practical result is that thermal can consume existing immutable wind and occupancy observations without changing either owner. Choosing physically credible air flux remains open.

## Implementation and accounts

[Transport](../src/Spatial.Thermal/ThermalTransport.cs) extends the existing writer internally. [Consumer adapter](../fixtures/Scaling/HeatExperiment.cs) and [workshop](../fixtures/Scaling/HeatWorkshop.cs) are shared lab fixtures. Only the thermal experiment knows all three inputs. No new public coupling API. The occupancy map decides whether a face is open. Warm air touching a conductive wall still conducts. A 3B partition controls conduction only. Use real occupied geometry for a blocked air interface.

Stored E in J = C(T − 20 °C), C = c h³ J/K. Principal synthetic air uses ρ = 1 kg/m³ and specific heat 1000 J/kg/K. Solid c = 4000 J/m³/K. Combined tests use conductivities 100 and 50 W/m/K. Isolated advection sets both to zero. Insulated solids use zero. Representative sensitivity uses 1.1614 × 1007 and 2016000 J/m³/K with 0.0263 and 1.95 W/m/K. Capacities are fixed until material replacement. No evolving density, buoyancy, pressure physics or thermal feedback.

The writer binds final geometry, reconciles removed and introduced material, applies source commands, freezes a compatible response and strength, advances and publishes. Preparing checks publication identity and resolved air coverage. Fields reject mixed coarse cells and unavailable material. Cache hits require the same material map, model, periodicity, signed axis and actual unit response, including recovery. Resolution belongs to the field. A new map rejects old flux even when revision numbers coincide. The adapter must choose the current wind at acquisition. An already captured compatible response stays valid for its interval. Tests held thermal, geometry and wind views across edits, checked reclosure rejection and compared fresh and reused faces and temperatures exactly. No global revision domain was required.

Each substep runs unchanged conductive exchange and source deposition first. Advection uses the resulting frozen donor values. One signed transfer q Δt c(Tdonor − R) debits one cell and credits the other. R normally equals 20 °C. Exterior inflow uses the reservoir and exterior outflow uses the donor. The projection and direct reader use adjacent velocity at the open travel ends and close the remaining exterior faces. Oblique tests open both horizontal axes. T1 uses only full clear rows, with optional periodic wrap. Its lack of flow through the workshop door is an expected limitation. Every internal door is represented explicitly.

The published ledger compares final J to initial + heater + replacement imports − replacement exports + reservoir imports − reservoir exports. The sign of transported energy can differ from that of volume below R. Separate gross counters record both. Independent compensated reconstruction uses sampled temperatures and capacities. Investigation bound max(1e−7 J, 1e−9 times the characteristic absolute contributions). Check excess above 20 °C separately on the translated pulse. Even the absolute-offset control retains 20 °C storage and changes the transported density and exterior account consistently. This is algebraically equivalent for fixed volumes and exposes the effect of a nonzero incidence sum. Heat crossing internal faces cancels. No temperature correction, global balancing or lost time.

## Analytical and interface controls

[Checks](evidence/sandbox.5a/heatCheck.json) · [Profile](evidence/sandbox.5a/heatProfile.json) · [Analytical translation](evidence/sandbox.5a/translation.svg) · [Excess](evidence/sandbox.5a/excess.svg) · [Diffusion](evidence/sandbox.5a/diffusion.svg) · [Seam](evidence/sandbox.5a/seam.svg)

| h, m | RMS K | Mean absolute K | Peak loss K | Final σ, m |
|---:|---:|---:|---:|---:|
| 4 | 2.222 | 1.096 | 7.318 | 8.246 |
| 2 | 1.320 | 0.630 | 4.899 | 7.211 |
| 1 | 0.734 | 0.343 | 2.844 | 6.633 |

A 6 m σ Gaussian at ±1 m/s moved ±16 m in 16 s, matched Courant 0.5. Centroid error below 1e−8 m. The 1 m excess of 451193.0894 J reconstructed within 5.83e−11 J. The sharp profile had 16 m total in the 10–90% bands across its two edges, with no overshoot or undershoot beyond tolerance. The open channel reached 16 m at half height and imported 480000 J at 1 m resolution with zero export. Repeated half-cell circulation diffused a 40/20/20/20 °C loop toward 25 °C in 128 steps. Zero wind matched all 131072 conductive cell temperatures bitwise with a heater. A separate 73.728 MJ compact pulse translated 8 m on all moving empty controls.

The [isolated 3C seam](../src/Spatial.Thermal/SeamTransport.cs) uses actual 3C storage, a 4 m parent and a refined parent with 64 leaves in a periodic eight-metre channel. The physical seam and wrap have distinct sets of 16 one-metre faces. ±1 m/s for 0.5 s moved ±240 kJ across the seam in each hot-donor test. The coarse change equalled wrap minus seam. First-step local error and split/merge residuals were zero, including uniform controls. After 1025 steps worst absolute ledger residual was 1.54e−8 J. Fine and coarse safety bounds are 0.8 and 3.2 s. This covers one orientation and fixed topology during advancement. Arbitrary 3C refinement, mixed leaves and changing topology during transport remain untested.

## The equilibrium failure

[Uniform traces](evidence/sandbox.5a/equilibrium.csv) · [Spatial statistics](evidence/sandbox.5a/heatUniform.json) · [Drift](evidence/sandbox.5a/drift.svg) · [Divergence](evidence/sandbox.5a/divergence.svg) · [Ledger](evidence/sandbox.5a/ledger.svg)

| Scene at 50 °C | T2 peak divergence s⁻¹ | T2 drift K | T3 drift K |
|---|---:|---:|---:|
| Empty | 0 | 0 | 0 |
| Single block | 0.5625 | 61.98 | 9.80e−11 |
| Freestanding solid wall | 0.5625 | 90.73 | 2.52e−10 |
| One-cell aperture | 0.875 | 78.67 | 1.30e−10 |
| Workshop shut | 0.5469 | 159.38 | 2.78e−10 |
| Workshop open | 0.5469 | 159.21 | 3.85e−10 |
| Three posts | 0.0625 | 19.98 | 6.67e−11 |
| Room and exterior | 0.5625 | 113.30 | 1.57e−10 |
| Sparse forest | 0.1025 | 340.99 | 9.91e−11 |
| Restricted duct | 1.625 | 545.78 | 1.83e−10 |
| Workshop E3 | 0.6863 | 186.17 | 3.11e−10 |

Each row uses a 60 s hold. All controls also ran 20 and −10 °C. In the workshop T2 at 50 °C drifted 1.64, 13.48, 49.01, 159.38 and 169.5 K after the first step (0.1 s), 1, 10, 60 and 120 s. At 60 s the range was 21.016–209.377 °C. The largest heating at (−17.5, 2.5, 1.5) reversed to cooling at −10 °C. The 20 °C anomaly test alone returned exactly zero. Cold T2 produced impossible sub-absolute-zero temperatures in the forest and duct. These finite diagnostic failures are preserved.

Workshop positive and negative net volume rates summed to +114.126 and −81.857 m³/s. Absolute sum 195.983 m³/s, integrated 11759 m³ over 60 s, net boundary outflow 32.270 m³/s, RMS divergence 0.01468 s⁻¹. Peak at (−7.5, 4.5, −9.5). Spatial arrays count overlapping air subsets next to solids, in fixed aperture neighborhoods, within 16 cells behind a solid and at the 4× sampled ceiling. Their peaks were 0.547, 0.00257, 0.381 and 0.518 s⁻¹. These are spatial proxies, including an origin box and west door box for the aperture subset. Wake membership does not prove active recovery. The turn case stores fresh statistics per time in `changed`.

T2 imported 19620 and exported 21556.17 m³. Net reservoir energy −54.643 MJ leaves 7594.967 MJ stored to within a few microjoules. The heat ledger cannot detect artificial concentration. At absolute zero reference the same 50 °C workshop drifted **1716.76 K**. The aperture pulse across speed changes and reversal differed by up to 1084.43 K between offsets for T2, below 1e−9 K for T1 and T3. In the changing uniform aperture control, T2 drifted 80.36 K and T3 2.40e−10 K at 60 s.

Only after T2 failed did the uniform worker run T3. Let B be outward incidence, q raw face averages. T3 solves BBᵀp = Bq by bounded conjugate gradients with zero exterior potential, then uses q − Bᵀp. This is a diagnostic minimum-change projection with unit face weights. All air faces participate, even those initially still. T3 took 549 iterations in the workshop, reduced RMS to 3.81e−14 s⁻¹ and net boundary imbalance to 3.47e−12 m³/s. Worst tested 60 s drift including offsets was 3.00e−9 K against 1e−6 K. The sealed interior had zero internal circulation and zero reservoir energy exchange in the dedicated heated-room control. This says little about general recirculation. Projection changes external exchange and raised a workshop face from a field-wide maximum of 4 to 4.387 m³/s per unit prevailing speed. The original input speed limit therefore cannot serve as the timestep rule.

## Projection and strength reuse clarification

This is a retrospective reading of the [frozen T3 choice](Sandbox.5A-plan.md) and archived runs. There was one correction candidate. The [implementation](../src/Spatial.Thermal/ThermalTransport.cs) uses a discrete potential for minimum squared change in volume flux. It does not recover physical pressure in pascals.

### Compatibility and boundaries

In the 1 m experiments each column of B has +1 at the first air cell and −1 at its neighbor, or only +1 on a reservoir face. Divergence is Bq divided by cell volume. The correction uses the transpose on precisely those faces, including initially zero flux. Solid and closed faces are absent, so the solve cannot open a path through them. Unequal cells would need a separately derived area, volume and gradient weighting.

Disconnected regions form independent matrix blocks. Each closed region has zero component sum in Bq by internal cancellation, up to roundoff. Its constant potential is undetermined but cancels in Bᵀp. A fully isolated cell contributes zero. The implementation starts at zero, with no explicit component labeling, gauge fixing or incompatible right-hand-side repair. Reservoir-connected regions are anchored by exterior potential zero. Conjugate gradients stop at maximum absolute **recurrence** residual 1e−12 in unit-response volume-rate units or 800 iterations. The separate diagnostic re-sums corrected face rates. The largest recorded iteration count in the uniform series was 549. The cap alone does not guarantee convergence and the routine does not reject a capped finite iterate automatically.

**T3 permits the two travel ends to exchange air with an adjustable reservoir.** The adjacent A1 velocities seed the rates. Only the exterior potential and incoming temperature are fixed. In the 0.25 m/s workshop the uncorrected inflow/outflow of 327.000/359.270 m³/s became 336.139/336.139 m³/s. Net outward flow fell from 32.270 to 3.47e−12 m³/s. This explicitly changes the supplied boundary flux. An application prescribing inlet or outlet *rates* needs a different constraint. Hold such faces fixed, include their contribution in the balance and check feasibility per connected region. If net prescribed flow cannot leave through an allowed outlet or enter explicit storage, reject that input or change the physical model. Subtracting its mean would erase the mismatch.

| Workshop evidence | Direct T2 | Projected T3 |
|---|---:|---:|
| Peak divergence at 0.25 m/s, s⁻¹ | 0.546896 | 2.16e−13 |
| RMS divergence, s⁻¹ | 0.014683 | 3.81e−14 |
| 50 °C drift at 60 s, K | 159.38 | 2.78e−10 |
| Independent heat discrepancy, J | 2.86e−6 | 6.68e−6 |
| Reverse door outflow over 3 s at 5 m/s, m³ | 95.53 | 164.86 |
| Median face preparation, ms | 7.73 | 407.07 |
| Steady elapsed ms per simulated second at 1 / 5 m/s | 11.08 / 33.12 | 13.59 / 54.80 |

[Uniform data](evidence/sandbox.5a/heatUniform.json) use `ordinary`, 50 °C, R = 20. The archived unit-strength sum of squared changes across all corrected faces is 434.66887. Its square root gives a whole-field Euclidean correction of 20.8487 m³/s at 1 m/s, or 5.2122 m³/s at 0.25 m/s. This norm is neither net boundary flow nor a per-face maximum. The [door sequence](evidence/sandbox.5a/heatShop.json) and increased maximum face speed show that satisfying the heat and volume gates leaves local ventilation accuracy unresolved.

Preparation is the median of 12 initial face builds at the 1 m/s setting, including unit sampling and excluding upstream wind generation. See `initialFace` divided by 10000 in [round 1](evidence/sandbox.5a/heatTime1.json), [round 2](evidence/sandbox.5a/heatTime2.json) and [round 3](evidence/sandbox.5a/heatTime3.json), keys F1 and T3. [Memory A](evidence/sandbox.5a/heatMemory1.json) and [B](evidence/sandbox.5a/heatMemory2.json) both measured 3,248,736 additional retained bytes over T2, exactly 135,364 additional nonzero faces × 24 bytes on that fixture. Setup allocated 26,317,552 additional bytes cumulatively. The four solver double arrays alone require 4 MiB of temporary payload at 131072 cells. Allocation traffic and peak live storage differ.

### What scaling established

* In all four temperature/reference cases of `turn`, the aperture retained its unit coefficients when strength rose from 0.25 to 1 m/s. The independently summed peak divergence rose exactly fourfold from 2.49856e−13 to 9.99423e−13 s⁻¹. Inspect `times[].changed` at 1 and 10 s. The stored 224 iterations describe the original build. Reversal required a different response (218 iterations).
* The [pulse check](../examples/Spatial.Scaling.Sample/HeatShop.cs) compared cached and freshly reconstructed **unit** faces and resulting cell temperatures exactly at 0.25, 1 and 5 m/s in each direction. The [offset rows](evidence/sandbox.5a/heatShop.json) show one build and 16336 samples throughout the forward sweep, two builds and 32672 samples after reversal. The recorded `difference` compares energy references, not caches.
* In the changing-strength stage of [host 1](evidence/sandbox.5a/host1.json), [host 2](evidence/sandbox.5a/host2.json) and [host 3](evidence/sandbox.5a/host3.json), T3 performed zero face builds and zero wind reads during 20 calls and 80 numerical steps per host. The two simulated seconds cost 113.17–118.19 ms elapsed including publication and sampling. The timestep still follows scaled outgoing flow.

Reuse is supported for a nonnegative scalar multiplying this normalized response with unchanged geometry, direction, recovery, face definitions and homogeneous potential conditions. No comparison against a separately solved nonlinear wind at every physical speed was made. A prescribed nonzero boundary contribution that does not scale with the wind would require separate treatment. The [future methods proposal](ENVIRONMENTAL_FLUID_METHODS.md#directional-composition-hypothesis) records the narrower directional superposition hypothesis.

## Workshop and directional controls

[Workshop raw](evidence/sandbox.5a/heatShop.json) · [Door heat](evidence/sandbox.5a/door.svg) · [Reversal](evidence/sandbox.5a/reverse.svg) · [Replacement](evidence/sandbox.5a/edits.svg) · [Direct versus corrected](evidence/sandbox.5a/correction.svg)

T3, synthetic transmitting solids. Interior starts at 30 °C, exterior at 20 °C, 5 kW heater near the entrance, moved inward at reversal. Three seconds per stage. Positive means east into the room. The table uses the **inner** west doorway plane including wall conduction through the same six sites. Centroid uses all air excess. The original windows remain open.

| Stage | Volume m³ | Advected kJ | Conducted kJ | Interior °C | Air centroid X m | West plume kJ |
|---|---:|---:|---:|---:|---:|---:|
| Shut calm | 0 | 0 | −11.56 | 28.95 | −7.50 | 3.99 |
| Shut +1 | 0 | 0 | −10.58 | 28.12 | −7.44 | 7.98 |
| Open +5 | 338.28 | 6.98 | −0.36 | 25.45 | −4.68 | 2.49 |
| Reverse −5 | −164.86 | −793.85 | 0.13 | 24.31 | −9.81 | 1766 |
| Remove | −164.86 | −609.63 | 0.12 | 23.15 | −14.05 | 3063 |
| Reclose | 0 | 0 | −2.48 | 22.21 | −14.54 | 2559 |
| Half open | −129.72 | −114.13 | −0.37 | 21.70 | −15.01 | 1991 |

Inflow averaged 20.021 °C, reversed outflow 24.815 °C, then 23.698 °C after removal. Cumulative heater input stayed at 60 kJ. Reclosure raised cumulative material exports from 20.82 to 37.48 kJ, with zero replacement imports relative to ambient. Partial opening still passed 79% of full reverse volume. The thermal state changed between stages. Do not infer a universal area law. Representative and insulated reverse tests moved 1305 and 1093 kJ out respectively. Insulated closed conduction was zero. Direct A1 passed only 95.53 m³ outward on reversal. Correction thus materially changed doorway response. The sequence demonstrates influence, without establishing quantitatively correct ventilation. Coarse workshop geometry remains rejected.

[Directional stress](evidence/sandbox.5a/heatAngles.json) used 1 m/s, 10 s and two open horizontal axes. Raw T2-style D2/D4 aperture inward Z fluxes at 22.5°, 45°, 67.5° were 1.531/0.957, 2.828/1.768 and 3.696/3.121 m³/s. At 67.5° the downstream pulse measured 2.777/2.728 MJ. Uniform drift reached 102.14/69.87 K. Averaging eight quarter-cell consumer interpolants per cell reduced that pair to 98.42/46.47 K. Sealed duct and enclosed-room plume checks passed. The known G2 aperture uncertainty remains. Keep D2/D4 for cosmetic movement or explicitly approximate influence with local caveats. Both fail direct conservative fixed-density thermal use.

## Cost and stability

[CFL](evidence/sandbox.5a/cfl.svg) · [Limits](evidence/sandbox.5a/limits.csv) · [Instrumented steps](evidence/sandbox.5a/heatStress.json) · [Resolution](evidence/sandbox.5a/resolution.svg)

Use the lesser of conductive stability and 0.8 h³ divided by the largest **sum** of outgoing rates, including reservoir exports. A 1+2+1 m³/s donor took five steps for 0.81 s. No requests exceeded limits except deliberate rejection tests. For one-second requests at 0, 0.25, 1, 5, 10, 20, 40 m/s the original workshop used 1/2/6/26/51/102/203 steps T2 and 1/2/7/31/61/121/242 T3. The stress series advances successive seconds of the same field. At 40 m/s, raw local samples reached 160 m/s. T3 duct took 452 steps at a 2.213 ms bound. At 40 m/s homogeneous T1 used 50/25/13 steps at 1/2/4 m. No time was dropped. At 10 Hz calls, rounding independently per call differs from this one-second schedule.

[Cost by round](evidence/sandbox.5a/cost.csv) · [Duplicate controls](evidence/sandbox.5a/gate.csv) · [Setup](evidence/sandbox.5a/setup.svg) · [Cache](evidence/sandbox.5a/cache.svg) · [Host totals](evidence/sandbox.5a/replay.csv) · [Integrated chart](evidence/sandbox.5a/complete.svg)

Ryzen 7 7800X3D, .NET 11.0.101 SDK. Three scalar Release processes rotated 20 workloads, warmed 12 calls each and ran four alternating forward/reverse windows of 30 calls each from identical state. Each advances 3 s at 10 Hz with a heater. Exclude construction and publication here. Median elapsed milliseconds per simulated second follow.

| Fixture | 1 m/s | 5 m/s |
|---|---:|---:|
| Workshop T0 | 6.68 | 6.87 |
| T1 | 11.49 | 11.68 |
| T2 F0 reconstruct every call | 81.88 | 102.05 |
| T2 F1 retained | 11.08 | 33.12 |
| T3 retained | 13.59 | 54.80 |
| T1 air 1 / 2 / 4 m | 10.54 / 1.38 / 0.152 | 10.51 / 1.33 / 0.156 |
| Thin wall aperture T2 | 1.56 | 4.61 |

**F1 passes the preregistered elapsed gate for T2.** Largest matched duplicate gap across worker totals 3.86%, largest first-two versus last-two shift 7.73%. Gate max(10%, twice 3.86%) = 10%. Savings by worker 86.47/85.79/86.49% at 1 m/s and 67.54/69.29/66.29% at 5 m/s. CPU saved 86.6–89.2% and 68.1–74.0%. Checksums matched. F0 resampled unit A1 over the existing map 89767 times per call. F1 took zero further reads. Allocation fell from 279096168 to 728 bytes/s in these windows. Both pay initial setup. Rebuilding every interval includes scratch and list allocation specific to this implementation. The win does not qualify T2 or establish a T3 speedup.

At 5 m/s round one F1 used 31.25 CPU ms/s, 1042 µs/substep, p99 call 3.69 ms, 136141 active of 389120 inspected interfaces. About 8.1 ns elapsed per active visit including conduction. T3 used 263966 active, 54.69 CPU ms/s and p99 5.88 ms. [Instrumented decomposition](evidence/sandbox.5a/heatProfile.json) over a separate six seconds at 5 m/s measured T2/T3 conduction 130.86/164.43 ms, source 0.029/0.020 ms, limit checks 0.011/0.013 ms and isolated advection 74.26/177.52 ms. Preparing outgoing limits took 0.77/0.65 ms. These nested elapsed timers include instrumentation and JIT effects. Do not add them to complete elapsed time. CPU uses process time in 100 ns units with coarse observed 15.625 ms increments. Zero short-window CPU readings are unresolved. No per-operator CPU precision is implied.

### Integrated execution and ownership

Each [host 1](evidence/sandbox.5a/host1.json), [host 2](evidence/sandbox.5a/host2.json), [host 3](evidence/sandbox.5a/host3.json) executed all four controls in rotated order, optimized Godot Debug host, unpaced. Nine 2 s stages at 10 Hz thermal calls and publications, 512 samples per publication. Seven workshop stages followed by 10 m/s and sinusoidal strength. Strength held per call, cache acquisition each call, five preparations including initial, reversal and edits. No speculative work. T2/T3 each read 448850 wind samples across the entire replay. No new preparation in strength-only stages. Cold world construction recorded separately in `create` once per model, repeated on each row for context. Timing starts before stage commands. `edit` includes source commands, occupancy publication and remap where applicable. Call latency includes preparation, advance, publication and samples. Display work excluded. The 60 Hz conversion is arithmetic.

Median elapsed ms/s were 8.92, 14.45, 45.46 and 188.64. Worst calls were 10.61, 10.70, 79.62 and 494.84 ms respectively, excluding preceding edit commands. Including those commands the largest T3 uninterrupted interval was about 495 ms. T3 face construction consumed 2329–2344 ms over 18 seconds versus 953–999 ms of combined advancement. Median T3 process work was 4911 µs per numerical step including setup. GC counts and cumulative pauses appear by host in the table. T3 saw 9–13 gen2 collections and 1.45–2.53 ms total pauses per replay. The edit stall cannot be explained by these pauses. No real-time target assumed.

[Live worker 1](evidence/sandbox.5a/heatMemory1.json) and [worker 2](evidence/sandbox.5a/heatMemory2.json) reversed order and collected only outside timing. Incremental live bytes per cell 57.0, 70.5, 86.4 and 111.2 including map and writer. Active record stride 24 bytes. T2/T3 derived retention including normalized response was 3.85/7.10 MB and setup allocation 23.38/49.69 MB. Each additional held publication cost about 1.049 MB. The cloned double array alone accounts for 180 large-object payloads of 1048576 bytes per model replay. Active face arrays and the projection scratch also exceed the large-object threshold. This counts identifiable large arrays only. A complete allocation trace was outside the instrumentation. Integrated allocation counts the executing thread. CPU includes runtime work across the process. Single-machine evidence and cold host transitions preclude broader timing claims.

## Laboratory and verification

[Quick start](Thermal-QuickStart.md#thermal-advection-lab) · [Deterministic viewer](../tools/Spatial.Viewer/AdvectionLab.cs) · [Rendered states](evidence/sandbox.5a/rendered.json) · [Headless states](evidence/sandbox.5a/headless.json)

[01 Uniform](evidence/sandbox.5a/uniform.png) · [02 Divergence](evidence/sandbox.5a/divergence.png) · [03 Translation](evidence/sandbox.5a/parcel.png) · [04 Insulated wall](evidence/sandbox.5a/wall.png) · [05 Open door](evidence/sandbox.5a/escape.png) · [06 Reversal](evidence/sandbox.5a/reversal.png) · [07 Removal](evidence/sandbox.5a/retained.png) · [08 Seam](evidence/sandbox.5a/seam.png)

The rendered sequence uses shorter demonstration holds, including a 40 °C warm start and westward escape first. It is distinct from the quantitative stages. Inspect displayed face rates as instantaneous W and m³/s. Integrated exchanges are in the raw workshop file. Tracers are a bounded slice diagnostic of input movement. Unknown coverage rejects preparation before display.

From a fresh output directory, [Run-Sandbox5A.ps1](../scripts/Run-Sandbox5A.ps1) supports Verify, Screen, Memory, Bench, Replay, Lab, Report and All. To regenerate without rerunning workers, copy the JSON and use only Report.

```powershell
$folder = New-Item -ItemType Directory -Path ("artifacts/heat-plots-" + [guid]::NewGuid())
Copy-Item docs/evidence/sandbox.5a/*.json -Destination $folder.FullName
dotnet build examples/Spatial.Scaling.Sample -c Release
powershell.exe -ExecutionPolicy Bypass -File scripts/Run-Sandbox5A.ps1 -Phase Report -Output $folder.FullName
```

[Solution](evidence/sandbox.5a/build.txt) and [viewer](evidence/sandbox.5a/viewer.txt) built successfully. [Regression log](evidence/sandbox.5a/regression.txt) includes 176/176 groups, independent binary consumers, occupancy, Sandbox and 3A–3C thermal checks, historical 4A–F lab controls, G0, archived G1/G1A cases and G2 heading geometry. [F2](evidence/sandbox.5a/f2.txt) and [scaling](evidence/sandbox.5a/verify.txt) passed. A build during report wiring saw a missing method and an overlapping build hit a locked DLL. Both passed after completing the source and serializing verification. Eight rendered and headless states matched exactly. The report checked all host stage balances and sample checksums across hosts. Regeneration reproduced 16 SVGs and five CSVs byte for byte.

**Recorded host limitation.** All three replay processes saved complete data and printed PASS before a final draw accessed an uninitialized display-only field. See [original log](evidence/sandbox.5a/host1.log). The draw guard now has a separate [exit check](evidence/sandbox.5a/exit.log). No host timing was repeated. Interpret those measurements as completed replay intervals with a subsequent teardown failure. No clean full rerun of the fixed host is claimed.

Started clean at `924ea96`. Frozen plan `cda711c`, transport and canonical workers `b6e384a`, rendered and integrated lab `8c09880`, [verified implementation](evidence/sandbox.5a/revision.txt) `b41d3c7`. The final evidence commit and working tree status are reported in the handoff message to avoid a self-referential hash. Worker use was 3/3 canonical, 3/3 integrated, 4/6 targeted (checks, workshop, directional, profile), 2/3 stability (uniform, stress), 2/2 memory and 1/2 rendered lab. Headless parity, exit, build, regeneration and legacy regressions separate. No stress limit hit or timing reroll.

## Decisions against the twenty questions

1. **Zero wind** reproduced the conductive control bit for bit.
2. **Prescribed flow** met the energy, donor, translation and boundedness checks, with first-order diffusion.
3. **Direct A1** failed constant preservation near obstacles. Ambient-only tests missed it.
4. **Divergence** reached 0.547 s⁻¹ in the original workshop and 1.625 s⁻¹ in the duct at only 0.25 m/s.
5. **Largest local errors** occurred near concentrated and obstructed flow. The ordinary extreme was west of the workshop at (−17.5, 2.5, 1.5). The restricted duct had the largest ordinary-reference 60 s drift at (0.5, 0.5, 2.5), just downstream of its throat.
6. **Global balance** concealed extreme local heating and cooling.
7. **Correction** or independently balanced flux is necessary under this fixed-capacity assumption.
8. **Projection** achieved both heat and constant preservation on the bounded trials. Local plausibility and affordability remain open.
9. **Energy zero** was immaterial within tolerance for T1/T3 and materially changed T2.
10. **Workshop** responded in the expected direction, with reversal, removal and reclosure. Quantitative ventilation remains unverified.
11. **Solids** admitted no advective transfer. Conductive and replacement exchanges remain separate.
12. **Coarse–fine** cancellation held on the isolated periodic seam only.
13. **CFL** cost rose to 242 workshop steps and 452 duct steps per second for T3 at 40 m/s. Coarser homogeneous cells reduced the requirement.
14. **Caching** reduced complete T2 advance cost in all canonical rounds. The corrected rebuild remains expensive.
15. **Ownership** worked without modifying occupancy or wind.
16. **Consistency** required captured compatible observations, response-specific derived data and rebinding after edits. No new synchronization primitive.
17. **Blends** remain experimental appearance and influence inputs. They failed direct thermal qualification.
18. **Smoke and weather** need independent extensive ledgers, volume and reference tests, explicit reservoir, source, loss and [displacement policies](ADAPTIVE_DOWNSTREAM_WIND.md#displacement-at-geometry-changes). Particle movement cannot establish these.
19. **Readiness** supports considering one narrower 5B validation. Defer Sandbox.6 until a credible transport contract exists. Neither is authorized here.
20. **Smallest next experiment** would compare one opening and its sealed twin against independently prescribed balanced throughflow, hold upstream volume fixed, reverse, then reclose. Measure flux, peak speed, local pulse and repair latency before choosing a runtime correction. Stop at 5A.
