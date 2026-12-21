# Environmental Dynamics.1A · Does the island outgrow its ceiling?

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

**Implemented for independent review.** At the same terrain and vertical spacing, adding 1,800 m of atmosphere moved the suspended cloud centre up 1,777 m. Gross formation moved up 1,299 m. The original island ran for 30 days without a reset, developed a recurring nighttime offshore wind and still accumulated both heat and vapour. No tested grid establishes a credible cloud height or a sustainable climate.

[Open the offline comparison](evidence/ed.1a/island.html) · [Frozen plan](ED.1A-plan.md) · [Performance](ED.1A-performance.md) · [Source and reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.IslandFidelity/README.md) · [All numerical evidence](evidence/ed.1a/)

![Same terrain and elapsed hour, different numerical ceilings](evidence/ed.1a/ceiling.jpg)

The screenshot is hour 60. The white and amber profiles separate suspended water and formation. Tables below use matched windows. In the replay select a station or click either map, then switch between physical altitude and height above terrain. Common ASL is the default. The normalized view stretches each atmosphere separately. The hourly chart can inspect times between saved spatial frames. [Day 1 and day 30](evidence/ed.1a/warming.jpg) and [deep refinement](evidence/ed.1a/motion.jpg) show two other comparisons.

## Admission and scope

Started at main c5a0135 on environmental-dynamics-1a. [ED.0](ED.0.md) remains an independently buildable control. [File hashes](evidence/ed.1a/original.txt), [fresh baseline](evidence/ed.1a/baseline.csv), [simple controls](evidence/ed.1a/controls.txt) and [restart and reader checks](evidence/ed.1a/verify.txt) precede the comparisons. No runtime, game or architecture branch changes.

* At all 73 hourly instants the fresh original matched 22 historical quantities exactly. A matched the fresh SHA-256 digests of 14 state arrays, time, step and solve counts, accumulators, velocity diagnostics and serialized observations. This includes terrain support and the fields underlying geographic probes. Day three ends at 21,600 steps, maximum sampled-by-step cell speed 3.404 m/s, 3.156 mm evaporation and 0.725 mm mean rain. No baseline physics change.
* Uniform neutral stayed at rest, land and ocean warmed without circulation under uniform forcing, the mirrored coast differed by at most 4.0×10⁻¹³ in the mirror check and disabled lift stayed still. The original dry and water fixtures exercised slab response, donor pulse, ridge blocking, evaporation, condensation, re-evaporation and fallout. At 59–60 h no publication and publication every 1, 10 or 100 steps gave the same endpoint, including held historical probes. One-hour restarts and translations by (+2³², −2³²) m passed A–E with bounds at terrain and lid. A request at 2 m AGL uses a layer centred at 150 or 75 m AGL. It cannot resolve player height. [Edge verification](evidence/ed.1a/browser.txt) checked controls and decoded cloud and deposition totals for 282 frames in 14 cases.
* Across successful records, maximum outgoing fraction 0.84999928, normalized column closure 5.27×10⁻¹⁵ or less, energy discrepancy below 6.79×10⁻¹⁰ and water discrepancy below 7.65×10⁻¹³. No blocked flow or occupied solid moisture observed. Per-step checks retain finite state, positivity tolerance 10⁻¹², 230–355 K, speed ≤50 m/s, donor ≤0.85, minimum trial step 0.25 s, closure <10⁻⁸, relative energy <10⁻⁷ and water <10⁻⁸. Across reported hourly samples, absolute errors ≤0.00170 J/m² and ≤1.71×10⁻⁹ mm. The [independent balances](evidence/ed.1a/budget.csv) compare each layer to actual integrated donor transfers and each slab to its sources every hour. Maximum layer discrepancies 4.21×10⁻⁷ J/m² and 1.15×10⁻¹³ mm, slab 3.69×10⁻⁵ J/m² and 2.61×10⁻¹¹ mm. The heat ledger covers dry static and latent energy plus slab heat. Kinetic energy, mechanical work and precipitation enthalpy are outside that model.
* Preserved three separate diagnostic corrections. [The original column display](evidence/ed.1a/column-invalid-integer-display.csv) used integer height division, corrected and checked against solver saturation. [Warm](evidence/ed.1a/contrast-correction.txt) stopped on an unsuitable 1 J/m² normalization with external flux disabled. Only the two replacement contrasts use the absolute initial 13.45 MJ/m² slab perturbation scale plus a 0.001 J/m² absolute limit. The original [drag counters](evidence/ed.1a/Drag.csv) included rejected predictions. The [accepted-only replay](evidence/ed.1a/acceptedDrag.csv) matched every hourly state. No solver failure was repaired by changing weather inputs.

## What moved with the lid?

Use a 24 km square, 32² columns at 750 m, initially calm at 06:00, nominal 12 s, no prescribed wind. Initial humidity is 76% of local liquid saturation. Fixed elevations rounded to 300 m, maximum 900 m. B and D subdivide identical physical terrain. C and D extend matching lower meshes, air and surface states upward. Added air also adds water and changes the depth constraint. Rain conversion still uses 1800 **seconds**. The original closed sides, terrain and impermeable top remain. [Run definitions](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.IslandFidelity/Run.cs) give all options.

[Hours 1–72](evidence/ed.1a/summary.csv). Shares are sums of hourly suspended mass divided by total mass-hours, with fractional layer overlap for bands. Altitudes in metres are mass-weighted layer centres, paired as ASL / AGL. Formation uses integrated positive phase change before recycling. Peak formation is the centre of the largest cumulative source layer.

| Case, lid and layers | Top layer | Top 300 m | Top 10% | Below 1500 m | Suspended ASL / AGL | Formation ASL / AGL | Peak formation ASL |
|---|---:|---:|---:|---:|---:|---:|---:|
| A 1800 · 6×300 | 96.94% | 96.94% | 58.17% | 3.06% | 1641 / 1519 | 1531 / 847 | 1650 |
| B 1800 · 12×150 | 80.17% | 97.40% | 83.62% | 2.60% | 1690 / 1552 | 1472 / 813 | 1425 |
| C 3600 · 12×300 | 91.85% | 91.85% | 93.23% | 0.08% | 3418 / 3278 | 2830 / 2071 | 3450 |
| D 3600 · 24×150 | 70.24% | 91.89% | 93.86% | 0.10% | 3454 / 3279 | 2694 / 1978 | 3375 |

Both height pairs fail the 300 m independence test and pass the ceiling-dependence flag. Refinement reduced the top cell share dramatically while barely changing the top **physical band**. Only the altitude part of the independence test failed here, since the 1500 m fraction was already small. The source peak can occur below the highest layer. Gross condensation includes repeated cycles of the same water.

* A top layer formed 0.735 mm locally out of 1.208 total, received 0.157 net from below, re-evaporated 0.123 and converted 0.687 to rain, leaving 0.0815. C formed 0.822 locally out of 3.196, received 0.995, re-evaporated 0.113 and converted 1.619, leaving 0.0857. Thus both in-place saturation and upward import matter. Precipitation deposits directly in the source column. There is no fallout travel time or drift.
* At ≥0.01 g/kg the four runs had wet volumes averaging 112, 73, 123 and 94 km³ over 72 hours, peaking at 184, 124, 205 and 162. Wet support existed at 63, 64, 63 and 64 hourly samples. A and C first showed a 900–1500 m envelope at hour 10. By hour 72 the envelopes were 1200–1800 and 3000–3600 m. These are domain bounds across columns. Individual cloud lifetimes cannot be inferred. C still placed 93.06% in the top band through day 7 and A 98.50% through day 30.
* The matched C control divides predicted horizontal momentum in the upper 600 m by 1 + Δt/600 s before pressure correction. Absolute component impulse 33,664 Pa·s and kinetic loss 13.52 kJ/m² at this stage over 72 h, no direct water or heat sink. Top share fell to 86.94%, cloud centre 3401 m, gross rise fell 9%, peak ascent **rose** to 22.63 m/s. This tests upper drag. Opening the lid would change the pressure constraint, reservoirs and exchange accounting.
* First-order donor diffusion, cold saturation, unresolved entrainment, continuous evaporation and blocked export can interact. The matched drag, resolution and rain controls rule out a simple cure through any one of these tested changes. They cannot identify independent contributions from missing mixing or an open atmosphere.

### Validity at depth

The solver advances horizontal momentum, integrates a hydrostatic anomaly, solves a depth-weighted column correction and reconstructs vertical velocities from horizontal divergence starting at terrain. There is no independently advanced vertical momentum. Dry transport conserves a linear dry-static temperature variable θ, initially 0.003z K. T = 293.15 + θ − gz/1005 K, so a dry parcel cools about 9.76 K/km ascending and warms descending, against a background lapse of 6.76 K/km. Phase adjustment exchanges latent heat using 2.5 MJ/kg. Saturation uses background pressure 101325 exp(−z/8400) Pa and a liquid mixing ratio. Pressure anomalies do not feed saturation or density.

[Independent column](evidence/ed.1a/column.csv) integrates hydrostatic balance for the same linear lapse L and dry ideal gas, p/p₀ = (T/T₀)^(g/(287.05 L)), ρ = p/(287.05 T). See [NASA's atmosphere model](https://www.grc.nasa.gov/www/k-12/airplane/atmosmet.html) for the physical comparison. At 0, 1.8, 3.6 and 6 km density falls from 1.204 to 1.014, 0.847 and 0.658 kg/m³ against fixed 1.15. At 6 km the model uses 49.60 vs 47.73 kPa and 1.505 vs 1.564 g/kg saturation. The mass represented high in the column becomes increasingly questionable despite exact internal accounting.

Hours 1–72 in C/D place 11.31/10.59% of airborne water and 97.15/96.25% of cloud in subzero cells. A/B had none. About 94% of C/D conversion occurred in cells cold at hour end, a proxy for phase temperature. [Supercooled liquid](https://forecast.weather.gov/glossary.php?word=supercooled+liquid+water) is possible. Only liquid is supported, with no freezing, snow or mixed-phase energy. Deep precipitation is a sensitivity result.

**E failed.** The 6000 m, 20×300 m stress case starts near 253 K aloft. It reached 50.713 m/s at 43,263 s, exceeding the unchanged bound. Independent restart reproduced the stop. The last complete hour is 12, with only three wet hourly observations. Its lack of lid cloud at that point cannot be compared with three-day totals. F at 40 layers, cloud shading and a 90-day extrapolation were deferred.

## Circulation and surface exchange

At 1200 m ASL the gross rates below use every accepted face transfer, averaged over 72 h. Downward volumes match upward to rounding, with hourly absolute net below 5×10⁻⁸ m³/s. Vapour is the signed integral in equivalent mm. Sensible flux reconstructs cp(T − 293.15) at the upwind **cell centre** from each donor height. The dry static flux is the thermally conserved transport. Their difference includes gravitational height and the donor discretization. Areas count hourly faces beyond ±0.01 m/s. Percentiles are time means of hourly absolute active-face quantiles.

| Case | Gross each way, 10⁶ m³/s | Vapour mm | Sensible / dry static W/m² | Rising / sinking km² | p50 / p95 m/s | Peak low onshore m/s |
|---|---:|---:|---:|---:|---:|---:|
| A | 3.306 | 2.568 | 15.42 / −4.00 | 31 / 101 | .024 / .121 | .562 |
| B | 1.742 | 1.962 | 3.59 / −1.52 | 7 / 42 | .015 / .158 | .492 |
| C | 4.121 | 3.005 | 18.76 / −5.45 | 56 / 79 | .038 / .118 | .638 |
| D | 4.533 | 2.436 | 9.70 / −3.62 | 66 / 90 | .021 / .098 | .745 |

[Paired diagnostics](evidence/ed.1a/paired.csv) show lowest-300 m temperature RMS differences of 0.143 K A/B, 0.118 A/C, 0.120 B/D and 0.141 C/D at nine common stations. All pass the 1 K screen. The 25% flow screen fails for A/B gross flow (−47%), B/D gross flow (+160%) and peak shore (+51%). A/C gross flow rises 24.6%, just inside that individual limit. Vapour changes stay within 25% for those pairs. The lower air has limited thermal robustness. Circulation and moisture response cannot be treated as boundary independent.

| Case | Hourly face extrema up / down m/s | Peak elapsed hour, column (x,y), height | Peak step cell speed m/s | Most westward return above low band at onshore peak m/s |
|---|---|---|---:|---:|
| A | 3.25 / −0.81 | 33, (13,18), 1200 m | 3.40 | −.284 |
| B | 3.34 / −0.79 | 32, (15,12), 1350 m | 4.10 | −.270 |
| C | 19.91 / −4.24 | 12, (15,18), 2700 m | 27.82 | −.269 |
| D | 25.28 / −6.56 | 33, (15,12), 2250 m | 28.66 | −.400 |

The strongest sampled face in each run occupies **one 750 m cell** in both horizontal directions at half maximum, a supplementary, grid-limited width diagnostic. At 1200 m the widest weakly rising spans are 20.25, 6, 18.75 and 17.25 km. The peaks shift in location, time and altitude. A sixfold peak increase with much smaller changes in common-plane gross flow cannot establish stronger bulk overturning by that factor.

### Controls that change the interpretation

* Gas mass interacting with each square metre falls from 345 to 172.5 kg when the lowest cell halves. Historic low drag timescale 310 s vs 880 s elsewhere, transfer from lapse-adjusted air anomaly and wind-dependent evaporation all change effective depth. Exchange on B spreads the same formulas over 300 m using mean anomalies, humidity and horizontal speeds, splitting increments and extending low drag. A / B / Exchange evaporation 3.156 / 2.394 / 3.061 mm, total sensible transfer 1.575 / 1.889 / 1.861 MJ/m², rain .725 / .568 / .727 mm, peak onshore .562 / .492 / .571 m/s, gross rise 3.306 / 1.742 / 2.099 million m³/s. Restoring coupling depth explains much of the rainfall shift. The grouped control cannot apportion drag and sampling separately.
* Native B terrain changes 73 columns. Relative to fixed B, near-air RMS 0.433 K, mean rain .565 vs .568 mm, local maximum 12.72 vs 15.24. Geometry matters locally. All primary comparisons hold terrain fixed.
* First 48 h straight dry Coast / CoastB gross rise 9.285 / 6.223 million m³/s, peak shore .644 / .658. Flat wet / FlatB 2.952 / 1.759 and .567 / .580. A dry elevated island gives 1.821 vs wet 3.379. First 24 h dry flat and elevated give .633 and 1.253. The stronger dry peak belongs to flat terrain, 1.99 vs .83 m/s.
* Six-second A through 48 h changed gross rise from 3.379 to 3.385 million m³/s, peak ascent 3.252 to 3.223, rain .4416 to .4423 mm, near-air RMS .003 K. At 48² and fixed 24 km over 24 h the peak increased 2.00 to 3.44 m/s, gross rise 2.558 to 3.109, rain .112 to .143. Horizontal resampling also changes the represented coastline and terrain. No grid convergence demonstrated.

## Does the island settle?

**No tested trajectory passes the frozen screen.** The [scalar controls](evidence/ed.1a/scalar.csv) solve C dT/dt = absorbed sunlight − offset − slope × temperature anomaly, relative to local initial ground. Average incident sunlight is 900 cos(0.35)/π, multiplied by material absorption. For a periodic solution, mean anomaly equals (mean absorption − offset)/slope. Exponential relaxation has the same time constant C/slope during heating and cooling. An independent 60 s exponential integration of midpoint forcing with a periodic initial condition agreed within 0.0001 K.

| Isolated slab | Equilibrium mean above reference K | Daily min to max anomaly K | Time constant days |
|---|---:|---|---:|
| Ocean | 19.26 | 18.77–19.76 | 23.15 |
| Sand | 7.60 | 2.76–12.65 | 1.64 |
| Soil | 13.43 | 9.99–16.96 | 2.80 |
| Grove | 15.68 | 12.87–18.53 | 3.67 |
| Rock | 10.29 | 6.18–14.54 | 2.12 |
| Lake | 18.37 | 17.41–19.33 | 11.57 |
| Area-weighted single slab | 17.64 | 17.03–18.24 | 18.09 |

The island absorbs 237.824 W/m² and initially loses 132. With a slope of 6 W/m²/K the resulting +17.64 K requirement on the long-run mean surface anomaly is large. The ocean slab alone would average 39.26 °C at sea level. Doubling aggregate capacity doubles the time constant and halves daily range, leaving the mean unchanged. Lowering absorption 10% gives +13.67 K. Increasing slope to 9 gives +11.76 K. Coupled slabs also exchange sensible and latent heat with air. Their individual trajectories need not follow the isolated solutions.

[Daily diagnostics](evidence/ed.1a/daily.csv). A is one 216,000-step trajectory. Temperatures are daily means in °C, energy is cumulative from start, water changes are per day and vapour is the end inventory. The all-air average depends on the column height.

| Case and day | Land | Ocean | Air | Net W/m² | Stored MJ/m² | Vapour mm | Evap / rain mm | Air gain mm |
|---|---:|---:|---:|---:|---:|---:|---|---:|
| A 1 | 21.95 | 20.74 | 14.13 | 97.92 | 8.46 | 17.95 | 1.004 / .112 | .892 |
| A 3 | 22.68 | 21.83 | 15.35 | 91.88 | 24.60 | 19.42 | 1.108 / .284 | .824 |
| A 7 | 24.05 | 23.66 | 17.37 | 81.56 | 54.07 | 22.97 | 1.161 / .272 | .889 |
| A 14 | 26.00 | 26.22 | 20.18 | 67.11 | 98.22 | 29.05 | 1.083 / .248 | .835 |
| A 30 | 29.04 | 30.26 | 24.50 | 44.32 | 172.93 | 40.67 | .855 / .217 | .638 |
| Sky 14 | 16.83 | 19.66 | 14.36 | 4.53 | 3.58 | 21.61 | .403 / .271 | .132 |

Sky changes only the net radiative loss intercept to 237.824 W/m², the reference area's absorbed daily mean. This illustrative linearized loss balances the reference mean under fixed insolation without forcing surface values or resetting the world. Day 14 passes the energy part alone. [Final seven-day drift](evidence/ed.1a/rolling.csv) in the largest temperature mean and in air water was 1.600 K and +4.705 mm for A, 0.561 K and +1.318 mm for Sky. Required <0.2 K and <0.1 mm plus seven daily changes <0.1 K, <0.05 mm and absolute net <5 W/m². C day 7 still gained 81.79 W/m² and .738 mm. The forcing and initial disequilibrium explain the direction of warming. Differences dwarf numerical error. Neither persistent oscillation nor indefinite growth follows from these finite windows.

### Where the water goes

[Matched balances](evidence/ed.1a/summary.csv) in mm per total area. Air gain includes vapour and suspended liquid. Surface change is its negative in this closed system. Rain is a return transfer.

| Run | Hours | Evaporated | Gross formed | Recycled | Deposited | End cloud | Air gain |
|---|---:|---:|---:|---:|---:|---:|---:|
| A | 72 | 3.156 | 1.208 | .401 | .725 | .082 | 2.430 |
| NoRain | 72 | 3.187 | 2.394 | 2.007 | 0 | .387 | 3.187 |
| Flat | 72 | 3.214 | 1.195 | .359 | .758 | .078 | 2.456 |
| C | 72 | 3.242 | 3.196 | 1.168 | 1.940 | .088 | 1.303 |
| D | 72 | 2.492 | 3.190 | 1.221 | 1.914 | .056 | .579 |
| NoLift | 48 | 1.297 | 0 | 0 | 0 | 0 | 1.297 |
| A | 720 | 30.939 | 11.658 | 4.310 | 7.260 | .087 | 23.679 |

* Dry controls have no water processes. Without buoyant forcing the moist atmosphere stays at rest and receives vapour without producing rain in 48 h. Suppressing fallout leaves 4.7 times the suspended water after three days, 89.85% of mass-hours in the top layer, and more than doubles gross rise to 7.517 million m³/s. Recycling and latent heating feed back on motion. Fallout controls the cloud inventory much more effectively than total airborne water.
* Initial RH 60 / 76 / 90% gave first 48 h gross formation .176 / .773 / 1.535 mm and deposition .069 / .442 / .977 mm. Initial humidity is a strong early influence. No evidence here establishes its eventual memory time. Flattening the island with materials retained shifts the updraft peak and nearly doubles its speed while changing three-day mean rain only 4.5%. Mountains are unnecessary for this closed model to make rain.
* After 72 h A had .0369 mm of tagged lake-origin water airborne beyond the lake footprint. At the lowest sampled layer the valley, summit and open ocean carried .369, .0436 and .00236 g/kg respectively. The mixing tag is withdrawn proportionally with rain. It does not reconstruct parcel paths or permanently trace surface water.
* [A hourly records](evidence/ed.1a/profiles/A-hourly.csv) show mean surface inventory 2263.385 → 2239.706 mm. At day 30 ocean averaged 2965.31, lake 1461.12, rock 110.90, grove 59.85, soil 21.95 and sand 3.55 mm. Sand reached .004 mm, no sampled A cell depleted. The largest gain stayed at rock column (15,12) at days 3, 7, 14 and 30, increasing from 18.98 to 46.84, 98.25 and 217.30 mm. Maximum local cumulative deposition was 218.62 mm and largest loss 43.82 mm. There is no local overflow cap or drainage. This artificial storage can keep absorbing rain at a summit. The closed domain still has finite total water. Test drainage and runoff before interpreting ponding or flooding.

## The nighttime reversal

[Reversal timing](evidence/ed.1a/reversal.csv) uses the first west-shore ocean/land face on the central east–west transect, 375 m north of centre. Low and upper values average the bottom and top 300 m. Day and night use successive 12 hourly endpoints after the 06:00 start. Daylight peak above +0.05 m/s followed by two consecutive night samples below −0.05 on at least two nights was required.

* Day 1 the beach became cooler at elapsed hour 21. Low air, integrated column and pressure contrast never reversed. Minimum wind stayed +.043 m/s. Day 7 reached −.015 and nights 14–15 each had just one qualifying sample. **Nights 16–30 all qualified.** On day 30 the surface reversed at hour 712 (22:00), air and low pressure difference at 716 (02:00), integrated thermal contrast at 717. Wind first turned offshore at 716 and passed the threshold for four endpoints starting at 717. Peak daytime +.336, minimum −.100 m/s, integrated offshore speed equivalent to 1.265 km. The uppermost band was also weakly offshore at minimum, so this one transect does not establish a complete reversed circulation cell.
* Sky qualified on all 14 nights. On night 14 its minimum was −.141 with +.052 m/s upper return. The straight dry coast never qualified through seven days, ending with a +.112 minimum despite reversed surface contrast. Unforced +2 K land / −2 K sea and the inverse gave +.308 and −.341 m/s at hour 6. The scheme can respond in either direction. These prescribed contrasts do not count as weather.
* The measured lag and change under Sky support heat storage and atmospheric contrast as explanations. The controls cannot independently exclude momentum persistence, drag, the particular coastline or lateral wall effects. This is a conditional local breeze during an evolving climate.

## Decision for review

| Phenomenon | Disposition | Practical implication |
|---|---|---|
| ED.0 reproduction, closed ledgers, historical access | Verified under tested controls | Keep the original and A as controls |
| Surface inertia, daytime onshore response, moisture transport | Emerged with qualifications | Useful for qualitative game experiments, regional cues and causal probes |
| Nighttime offshore response | Emerged with qualifications | Timing depends on forcing and maturation |
| Vertical structure, width and flux | Sensitive to vertical resolution | No reliable local lift or structural wind loads |
| Cloud height, deeper overturning | Sensitive to boundary conditions | No trusted cloud deck, storm height or rainfall map |
| Evaporation, initial humidity and rain | Sensitive to physical parameterization | Reuse the ledger and tagged-water tests |
| Repeatable heat and water cycle | Failed to emerge | No persistent climate preset justified |
| Mixed phase, realistic deep convection, drainage | Unsupported by the selected model | E failed its speed bound, liquid-only deep precipitation is unreliable |
| Independent roles of mixing, drag and open exchange | Inconclusive | Require matched reference experiments |
| F, cloud radiation, longer forecasts and integration | Deferred | Keep uncertain cloud geometry out of solar forcing |

One original 24 km region required 1.207 MiB of solver arrays and 260.17 s for 30 simulated days with diagnostics. [Three warmed workers](ED.1A-performance.md) put the wet 60× average at 5.85 ms wall per real second for A and 39.5 for D. Adjustment work explains most of the slowdown in A. Smaller steps and repeated predictions also matter at depth. Neither scalability nor a game frame budget was tested.

**Smallest next experiment, subject to review.** Retain 1800 m / 300 m as the cheapest historical control. No tested resolution qualifies as a minimum for credible vertical motion. Compare one dry, two-dimensional heated coast and then one ridge against an independent nonhydrostatic vertical-momentum calculation. Fix geometry, prescribed heat input, 300 m coupling depth, observation planes and time. Vary lid and spacing separately. Compare gross and net exchange, resolved width, phase, return flow, peak sensitivity and mechanical work before restoring moisture. This separates a limitation of continuity-derived lift from humidity and fallout feedback.

EF.0 and EF.1 motivate independent environmental authority and observable causal controls. EF.2C and EF.2D motivate measuring pressure work against a matched reference. EF.3A–C support independent groups and guarded reuse for stable movement. An evolving buoyant column does not demonstrate the stable passive regime or isolated rooms assumed by those optimizations. Keep [weather](ENVIRONMENTAL_WEATHER_RESEARCH.md), [fluid methods](ENVIRONMENTAL_FLUID_METHODS.md) and the [provisional sequence](../PROJECT_MEMORY/ENVIRONMENTAL_DYNAMICS.md) distinct. Stop at ED.1A.
