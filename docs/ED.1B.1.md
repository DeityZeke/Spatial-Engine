# ED.1B.1 · What changes when air has vertical inertia?

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

20 December 2026 · Independent Environmental Dynamics investigation, ready for review

[Open the offline atmosphere](evidence/ed.1b.1/atmosphere.html) · [Frozen plan](ED.1B.1-plan.md) · [Performance](ED.1B.1-performance.md) · [Reproduce and interpret the files](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.VerticalMomentum/README.md) · [All 66 sections](evidence/ed.1b.1/summary.csv)

**Independent vertical momentum reduced and delayed some of the strongest rising motions. Both models still produced grid-scale peaks.** A modest heated surface gave fairly similar answers. With neutral stratification, peak ascent changed from 5.29 to 1.58 m/s and moved from before to after heating stopped. In the original 3D coast, reversing the pressure substitution order nearly mirrored the later pattern. Numerical details can select where a rising band forms.

![Two-cell updraft cores on the 93.75 m grid](evidence/ed.1b.1/unresolved.jpg)

## What to inspect

Open the [pulse](evidence/ed.1b.1/pulse.jpg) at 00:30. The orange heat strip has just switched off. Step to 00:35. Try Neutral on both sides and select Strong motion. For resolution, compare X750 with X93 on the same formulation. Clear Central 6 km to see the full domain and the [ridge](evidence/ed.1b.1/ridge.jpg). For the [historical plan maps](evidence/ed.1b.1/symmetry.jpg) select Alongshore symmetry. Compare Coast with Order at hour 12 using Right minus left. See the [order sensitivity](evidence/ed.1b.1/order.jpg).

The browser shows shared elapsed times, raw grid blocks, cell-centred thermal and pressure fields, east and top face velocity, and next-step buoyancy. Probe values use containing cells. A difference samples left support at the right cell centre, so faces can have different physical locations on unlike meshes. Use common planes for quantitative comparisons. Vector length is capped. Streamlines integrate the instantaneous field using adjacent-face averages. No tracer history is inferred. The time series uses 5 min records or 15 min on solar cases, with connecting lines for orientation. Step extrema in the report resolve events between frames. [Offline Edge checks](evidence/ed.1b.1/browser.txt) verified SHA-256, controls, probes, comparison, 2,386 section frames against double extrema (maximum error 7.32×10⁻⁷ m/s), and all 520 coast maps against counts. The standalone HTML is about 60 MiB.

## Numerical basis and admission

A is the historical dry [ED.1A solver](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.IslandFidelity/Atmosphere.cs), compiled directly with its original [ED.0 pressure factor](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Lid.cs). The new [section implementation](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.VerticalMomentum/Slice.cs) has one horizontal dimension and altitude. There is no north array or implicit thin third dimension. B and C start from rest on the same closed stepped geometry and adopt the same physical inputs. The dry comparison cannot resolve the wet island's cloud or precipitation errors.

* East x relative to centre, altitude z ASL in metres. Default 24 km by 1800 m, 375 by 150 m cells, dt at most 6 s. Cell θ = T + gz/cp − 293.15 K, initially θ₀ = 0.003 z K. Thermal buoyancy b = 9.81(θ−θ₀)/293.15 m/s². Constant density 1.15 kg/m³, cp 1005 J/kg/K. No acoustic modes, rotation, explicit turbulent mixing or density stratification. θ gradients parameterize thermal stability. Pressure is a perturbation with zero spatial mean.
* Both use shared normal velocities, closed solid faces, upwind cell-centre momentum derivatives averaged to faces and implicit linear drag (310 s within 300 m of the floor and 880 s elsewhere). Old momentum transports momentum. Corrected velocities move dry thermal state by equal opposite first-order donor transfers, then the source acts. Each full step tests outgoing volume. The thermal transfer is conservative. The centre-based advective momentum update has numerical dissipation and carries no general momentum-conservation guarantee.
* **B** advances U. Integrate −b from lid to each cell centre, apply its horizontal pressure gradient in the predictor and subtract the mean tentative U over the open height of each cut. In this closed section, integrated continuity makes every cut's total flow identical and the exterior sets it to zero. The cut corrections integrate to a column pressure. Accumulate vertical velocity from horizontal divergence starting at the terrain. Check lid closure before enforcing zero.
* **C** advances U and W with buoyancy averaged to vertical faces. Solve −DGφ = −Dv* and subtract Gφ from tentative velocity, with face gradient G and cell divergence D. Pressure is ρφ/dt. The [band factor](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.VerticalMomentum/Pressure.cs) fixes the last air cell as gauge, keeps blocked rows separate, and checks even the omitted equation. Every column communicates through air above the terrain. This assumes one connected air body. See [Bridson and Müller-Fischer's projection material](https://www.cs.ubc.ca/~rbridson/fluidsimulation/) for numerical background. The two formulations differ in vertical dynamics and in how hydrostatic forcing, drag and projection split within a step.
* Prescribed heating spread through the lowest physical 300 m precedes coupled-slab comparisons. Only the two historical-grid solar controls intentionally use one layer. The primary solar case uses the original dry water/soil capacities, absorption, sensible exchange and cooling from [ED.0](ED.0.md), with a 300 m mean air anomaly and matching drag depth. No forcing depends on observation.

[Controls](evidence/ed.1b.1/tests.txt) passed before interpretation. A manufactured closed loop plus gradient had initial divergence 0.00636 s⁻¹ and residual 3.54×10⁻¹⁸ s⁻¹. C recovered the loop to 7.78×10⁻¹⁶ m/s, matched independent dense pivoted elimination with a different gauge to 8.89×10⁻¹⁶ and preserved the solenoidal input. Stable and neutral rest and disabled lift stayed still. Uniform heating gave at most 2.0×10⁻¹⁴ m/s. A ±0.1 K perturbation produced ±0.00788 in B and ±0.00297 m/s in C on the first step. Upwind derivative and signed internal donor checks passed. Early reflection error ≤1.78×10⁻¹⁵. Reloading copied fields and clock in a fresh solver, translating by ±2³² m, retaining an old frame and disabling tracing preserved compared arrays exactly. Restart rebases budgets. It does not persist the complete diagnostic history.

Across 66 runs no trajectory failed. Worst fractional divergence and pressure defect ≤1.60×10⁻¹⁵. B measures integrated cut error scaled by dt/dx, C independently reapplies the pressure operator scaled by dt. No blocked-face flow, no retries, maximum outgoing fraction 0.662. Thus retry behavior under load is unproven. Mean signed net volume residual at 600 and 1200 m respectively ≤2.40×10⁻¹¹ and 3.25×10⁻¹⁰ m²/s in absolute value. No temperature or velocity clamp. Passing the numerical gates permits comparison, with physical limitations below.

## Paired physical evidence

Rates throughout are **per metre alongshore**. Q is total positive face volume over a plane integrated over all accepted steps divided by simulated duration. Gross downward magnitude matches to the residual above. Reach is highest W > .01 m/s anywhere at any step. Peak width is the contiguous horizontal run ≥ half the instantaneous maximum on its own plane at the time of the strongest ascent.

### Coast and ridge

Prescribed 80 W/m² on the eastern half for 2 h, then 2 h off. [Fixed-time measurements](evidence/ed.1b.1/tracks.csv) and [phase-aware extrema](evidence/ed.1b.1/summary.csv).

| Case | Peak W B / C m/s | Peak seconds B / C | Q600 B / C m²/s | Q1200 B / C | Peak low shore U B / C |
|---|---:|---:|---:|---:|---:|
| Coast | 1.407 / .829 | 7110 / 8178 | 120.77 / 86.72 | 25.85 / 18.98 | .504 / .486 |
| Half timestep | 1.391 / .827 | 6969 / 8169 | 123.18 / 86.67 | 25.10 / 18.88 | .504 / .486 |
| Half dx | 1.780 / 1.519 | 5724 / 7572 | 116.00 / 106.08 | 37.41 / 27.59 | .507 / .500 |
| Half dz | 1.237 / .878 | 6510 / 7212 | 87.38 / 60.17 | 23.29 / 20.35 | .495 / .502 |
| 3600 m lid | 1.267 / .919 | 6804 / 8250 | 103.38 / 102.46 | 21.35 / 17.57 | .508 / .486 |
| Twice active width | 1.639 / .904 | 7668 / 10590 | 232.52 / 151.59 | 66.13 / 37.78 | .507 / .488 |
| Ridge | 1.114 / .668 | 6900 / 7638 | 128.40 / 112.01 | 25.57 / 22.55 | .454 / .443 |

At shutoff the eastern minus western low pressure across the coast was −1.293 / −1.231 Pa. Low U was +.504 / +.485 and the strongest opposite U above 300 m was −.433 / −.446 m/s. Reversing which half was heated reversed pressure and low flow. Peak downward W reached −1.345 / −.781. At the same 7200 s instant Q600 was 923 / 142, far from the whole-window averages. Distinguish a short pulse from sustained exchange. C's lower peak and later timing survive the independent pitch and step comparisons. The amplitude difference shrinks markedly with horizontal refinement. Both base peaks occupy a single cell, at x=9.19 and 11.44 km, well inland and near a wall for C. Doubling the active domain doubles heated area and power as well as moving the walls. This is a combined sensitivity. The fixed-power patch below isolates wall distance.

The ridge rises to 600 m at x=3 km with 1.5 km half-width, rounded at cell centres. Maximum ascent on its western half was .270 / .251 and minimum eastern descent −.068 / −.060 m/s. Halving dx changed these to .436 / .399 and −.617 / −.383. At cutoff the flat domain's bottom-band anomaly averaged .668 / .793 K. Heating over steps shifts vertical support. The ridge changes the pressure field and return path, and the global peak is elsewhere. A section permits passage over the ridge only. No evidence here of realistic lateral bypass or a resolved mountain wave.

The 24 h solar coast produced peak low U .657 / .638, opposite upper extrema −.377 / −.382 and peak W 1.596 / 1.207 m/s. At sunset the mean low anomalies were 1.620 / 1.626 K and Q600 instantaneously 4380 / 1975. By next dawn shore U remained +.180 / +.184 m/s. No sustained overnight reversal in this window. This dry day cannot adjudicate the later wet-island reversals.

### Finite thermal, stability and resolution

A 1,500 m patch received 200 W/m² for 1800 s, then 5400 s without further input. The pulse delivered 540 MJ per metre. All temperatures continue evolving. The table pairs B / C.

| Variant | Peak W m/s | Peak seconds | Full width at half maximum m | Reach m | Q600 m²/s |
|---|---:|---:|---:|---:|---:|
| Pulse | .251 / .231 | 1914 / 1920 | 750 / 750 | 1500 / 900 | 27.25 / 25.29 |
| 3000 m, same power | .066 / .061 | 2352 / 2538 | 1500 / 1500 | 750 / 600 | 18.31 / 17.23 |
| 3000 m, same flux | .229 / .198 | 2406 / 2520 | 750 / 750 | 1500 / 900 | 35.45 / 34.05 |
| Half power | .102 / .098 | 1980 / 1974 | 750 / 1500 | 750 / 600 | 14.93 / 13.68 |
| 9 K/km | .102 / .100 | 1884 / 1890 | 1500 / 1500 | 600 / 450 | 16.14 / 15.26 |
| 9 K/km, 3600 m lid | .102 / .099 | 1896 / 1890 | 1500 / 1500 | 600 / 600 | 15.99 / 14.98 |
| Neutral | 5.288 / 1.581 | 1284 / 2436 | 375 / 750 | 1650 / 1650 | 937.82 / 489.29 |
| −1 K/km | 16.547 / 3.251 | 600 / 1536 | 375 / 375 | 1650 / 1650 | 14630 / 4237 |

Peak low inflow at the patch edges was .447 / .427 m/s. Ascent crossed .01 at 72 / 114 s. Largest increase in the spatial maximum per second was .000289 / .000259 m/s². At shutoff W peaked at .243 / .225, after 5 min .233 / .218, at hour 1 .051 / .050 and hour 2 .021 / .020. The strongest phase occurred about two minutes after shutoff on both. At that phase the two dominant cells straddled the centre. Their weighted centroid was zero. A raw argmax on opposite sides does not establish lateral drift.

At shutoff the 300 m upward rates 268 / 253 m²/s fell to 25.7 / 25.8 at 600 m and 15.3 / 13.4 at 900 m. Five minutes later 600 m rose to 50.2 / 39.0. [Profiles](evidence/ed.1b.1/profiles.csv) at 300 m gave |W| median .00067 / .00028, p95 .157 / .140 and p99 .243 / .225 m/s. Rising and sinking fractions were 6.25% and 18.75%, with four contiguous rising cells. Higher up there were two separate one-cell spans at 600 m. These are spreading and exchange diagnostics. A tagged source and a moving plume boundary would be required for a direct entrainment estimate.

**Stability limited vertical reach in these dry patches.** The 9 K/km case passed the 300 m clearance gate at both lids. Weak velocities below threshold still carry heat. Neutral and unstable backgrounds reached the highest open interface. In unstable air background potential energy is also available across the domain. Extreme magnitudes and grid dependence preclude interpreting them as resolved storms.

| Isolated pulse variation | Peak W B / C | Width m B / C | Q600 B / C | Q1200 B / C |
|---|---:|---:|---:|---:|
| dx 750 | .162 / .157 | 1500 / 1500 | 25.43 / 24.18 | 12.36 / 11.26 |
| dx 375 | .251 / .231 | 750 / 750 | 27.25 / 25.29 | 13.94 / 11.84 |
| dx 187.5 | .386 / .344 | 375 / 375 | 30.34 / 26.97 | 16.83 / 12.27 |
| dx 93.75 | .673 / .522 | 187.5 / 187.5 | 37.52 / 28.17 | 22.76 / 13.36 |
| dz 300 | .415 / .351 | 750 / 750 | 38.19 / 30.54 | 21.41 / 18.14 |
| dz 75 | .206 / .199 | 1500 / 1500 | 24.16 / 22.55 | 12.76 / 11.03 |
| dz 37.5 | .191 / .187 | 1500 / 1500 | 23.52 / 22.16 | 12.81 / 11.15 |
| Half both pitches | .259 / .255 | 750 / 750 | 25.29 / 23.19 | 14.00 / 11.13 |
| 3600 m | .250 / .230 | 750 / 750 | 26.76 / 25.11 | 12.76 / 10.77 |
| 6000 m | .251 / .230 | 750 / 750 | 26.54 / 25.11 | 12.42 / 10.68 |
| 48 km wide | .251 / .231 | 750 / 750 | 27.98 / 25.78 | 14.87 / 12.72 |

**Width failed for both.** At fixed vertical pitch each horizontal halving left exactly two cells across the strongest core. Peak W increased fourfold in B and more than threefold in C. Vertical refinement alone moved the pulse peaks closer together. The small difference at joint half-pitch does not demonstrate convergence. Peak W at 6 / 3 / 1.5 s was .2506 / .2504 / .2503 in B and .2307 / .2309 / .2311 in C. [Frozen sensitivity screens](evidence/ed.1b.1/sensitivity.csv) found no timestep breach. Changing pitch dominates. Upwind diffusion, advective discretization, pressure splitting, unstable near-surface gradients and missing physical mixing remain candidates. No independent mixing coefficient was selected.

The deep **dry** pulse stayed within gates. This does not reverse ED.1A's wet failure. With upper drag at 3600 m Q600 changed to 26.53 / 25.11. Extra drag removed .00757 / .00368 J/m² of kinetic energy without a heat or mass sink. Strong conclusions about an open atmosphere remain unsupported.

## Why the original 3D coast loses symmetry

[Every-step detection](evidence/ed.1b.1/symmetry.txt) · [Growth](evidence/ed.1b.1/growth.csv) · [Paired maps](evidence/ed.1b.1/symmetry-pairs.csv) · [Records](evidence/ed.1b.1/coasts/)

The historical Boussinesq calculation was unchanged for both archived grids. Every hourly positive and negative count through 16 h matched the archive, with peak velocity errors below 10⁻⁸. At hours 8–12 the original rising/sinking counts were 96/32, 224/96, 128/64, 85/32 and 67/225. Refined CoastB gave 0/0, 52/49, 96/86, 164/98 and 116/69. The replicated 2D solution has zero alongshore variance by construction. Through six hours max θ,U,W differences across all 3D cells versus B were 4.94×10⁻¹³ and 3.83×10⁻⁸ in native units. Whole-horizon agreement would fail.

First times below use the largest deviation from the first row at equal x,z in θ, U or W, or absolute V. W RMS removes each x,z alongshore mean, then averages over all cells. The 1200 m playback statistic uses only that plane.

| 3D input | First nonzero s | >10⁻¹² s | >.01 s | W RMS at 12 / 16 h |
|---|---:|---:|---:|---:|
| Original and repeat | 36 | 24012 | 36096 | .0986 / .0958 |
| 150 m spacing, one-layer coupling | 36 | 18468 | 24636 | .2442 / .0961 |
| 500 m horizontal pitch | 36 | 16032 | 29172 | .2832 / .1712 |
| ±10⁻⁵ K | 0 | 0 | 27936 | .1721 / .0933 |
| Reflected perturbation | 0 | 0 | 27984 | See paired maps |
| ±10⁻⁷ K | 0 | 0 | 29004 | .1525 / .0990 |
| Reversed substitution order | 36 | 23952 | 35964 | .0986 / .0958 |

* Coast repeated exactly in the serialized numerical outputs. The first repeat check tried reading an open file. [Original hashes and I/O failure](evidence/ed.1b.1/repeat-io.txt) match the corrected rerun after closing the writer. At hour 8 W RMS was 1.05×10⁻⁵, at 11 .00769 and at 12 .09859. The last hour's log growth was 2.55 per hour. It subsequently fluctuated. At hour 12 the outer eighths had .0915 versus interior .1009. A simple edge-only explanation is inadequate. No periodic side control was tested.
* Heating perturbations add and remove equal θ in adjacent lowest cells just inland at north row 8 or 23. The mirrored 1200 m map agreed after reflection to RMS 2.84×10⁻¹⁴ at 6 h, .000334 at 12 h. The larger seed advanced visible departure by 1,068 s relative to the smaller seed. The unperturbed coast was later still.
* **Ordering selects structure.** The solver has no iterative tolerance. A separate build reverses north rows around the same direct pressure solve on the reflection-invariant flat grid. At 12 h the original versus reversed W map had RMS .04681 m/s and maximum .32835. Reflecting that map back reduced RMS to 6.11×10⁻¹¹ and maximum to 9.82×10⁻¹⁰. The gauge moves too. This isolates sensitivity to the ordered floating-point constraint calculation. It cannot prove that all growth is numerical.
* Alongshore spacing between starts of half-height bands through the 1200 m peak at 12 h was 1.61 km at 750 m and 1.16 km at 500 m, roughly two cells in each. At 16 h the original spacing was 4.25 km. Some records have no second band. The early grid locking, rapid amplification and reflected solutions support a numerical seed amplified by an unstable discrete state. Physical convective instability is plausible. A physical wavelength and real cell locations remain unresolved.

## Conservation and limits of the inference

[Ledgers](evidence/ed.1b.1/ledgers.jsonl) carry heat and mechanical energy separately. Peak dry heat discrepancy 5.99×10⁻⁶ J/m², mechanical residual 1.12×10⁻⁹ J/m² or less. Per-area face KE uses ½ρ dz / Nx times the sum of squared face speeds. Split work uses differences of squared speeds through each accepted substage. The pulse B / C accumulated advection −6.20 / −5.97, horizontal hydrostatic pressure work / vertical buoyancy work +72.19 / +154.38, drag −65.52 / −69.58, constraint correction −.026 / −78.40, and diagnosed W change +.0033 / 0 J/m². Ending KE was .452 / .429. Intermediate pressure losses include splitting effects. B has no vertical work equation. This is a discrete accounting identity with a separate final-state check, without mechanical feedback into heat.

C pulse vertical impulses per area were +3498.83 from forcing, −3428.97 from pressure, −71.31 from drag and +1.45 from transport in Pa s. Across all runs the largest aggregate impulse discrepancy was 1.19×10⁻⁸ Pa s. Walls constrain momentum through pressure. No independent wall stress or total thermodynamic energy closure is established.

Pulse 600 m gross / signed thermal transport was 113.21 / −14.10 kW per metre in B and 105.00 / −13.10 in C. Net donor anomaly transport was +67.7 / +50.8 W per metre. Upwind transport of the stratified background contributes strongly to the signed flux. The first [superseded diagnostic](evidence/ed.1b.1/invalid-signed-gross.csv) summed signed θ by direction and could report negative gross magnitude in unstable air. The corrected version sums absolute face heat. A dedicated negative-donor test passes. All 66 summary rows match except elapsed cost and corrected gross heat. Entire frames.gz and profiles.csv hashes matched. Original sampled summaries and ledgers remain at e1eb908. No state change or threshold adjustment.

## Decision and smallest next test

Retain B as a dry regional direction and cost control. Retain C as a stronger candidate for localized thermals and eventual fire or smoke controls where delay, vertical forcing and decay matter. Neither qualifies as a production regional atmosphere or a verified local plume. No wet feedback, combustion, entrainment closure, upper exchange, sustained instability reference or 3D nonhydrostatic comparison has been established.

The smallest proposed ED.1B.2 test is the fixed-power neutral and stable pulse with a declared physical mixing law versus the present donor control. Independently halve dx and dz with the lid held fixed. Check width, impulse, dissipation, onset, positive and negative heat transport, and whether the core leaves the two-cell regime. Only then repeat at a second lid and consider 3D island work. Preserve both controls. No subsequent stage started.
