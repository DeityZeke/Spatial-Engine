# ED.0 · How much weather can an island make for itself?

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

20 December 2026 · Independent Environmental Dynamics experiment · Implemented for review

[Open the recorded island](evidence/ed.0/island.html) · [Map capture](evidence/ed.0/island.jpg) · [Moisture capture](evidence/ed.0/moisture.jpg) · [Costs and storage](ED.0-performance.md) · [Frozen plan](ED.0-plan.md) · [Standalone source](https://github.com/DeityZeke/Spatial-Engine/tree/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island)

**Differential heating produced a repeatable onshore breeze from rest.** Reversing the coast reversed the flow. Turning off thermal buoyancy left the same sunlight and material contrasts, yet removed all movement. The wet island accumulated vapour, grew suspended cloud water and deposited water. The decisive qualification is where that cloud went. **96.94% of the hourly cloud inventory summed over time was in the uppermost 300 m**, touching the imposed ceiling. The simulation demonstrates linked processes. It cannot yet predict local weather.

There is no prescribed wind, chance of rain, weather script or rule pointing towards the land or the ridge. Solar phase drives an energy input. Model choices include stratification, friction, initial moisture, saturation, loss to the sky and how excess cloud becomes rain. This is a test of causal realism for games. It is neither climate equilibrium nor field validation.

## Reading the island

Use the local HTML file in a recent browser with gzip DecompressionStream. Start at day 1, 14:00 with Nearshore and West beach, then select **East wind** in the probe plot. Change the comparison to **No lift**. For the main uncertainty set the map to **Cloud water**, choose **1,650 m ASL** and then **1,350 m ASL** during day 2. Select cloud water in the section too. **Coast** offers all four resolution and timestep choices. The comparison uses the same physical point and elapsed time, applying the primary air layer's centre height to the other grid. Gaps indicate missing support. Names always denote the original geography.

Play, pause, restart, step or scrub hourly frames. Click the plan map to move A or B. The section follows a named transect or A. The oblique view exaggerates terrain. Streamlines are instantaneous horizontal traces, with “lowest air” following stepped terrain. They cannot show parcel histories or transport through the ridge. Arrows are capped and calm directions below 0.02 m/s are hidden. Map scales are fixed and clipped, probe values retain the underlying recorded range. The sea tint conveys coastline proximity only. Diagnostics show hourly state, cumulative residuals and timing. Playback cannot feed the solver.

## What emerged

| Phenomenon | Disposition | Deciding observation |
|---|---|---|
| Unequal heating and heat retention | Emerged and verified | Equal-energy slabs and homogeneous day cycles separate material response from circulation. |
| Low onshore flow with upper return | Emerged and verified | Mirror, disabled buoyancy, pitch, layer and timestep tests agree on the main direction. |
| Nighttime offshore breeze | Failed to emerge | The straight coast still had a warm land surface at dawn. The island beach cooled below sea temperature but low air remained onshore. |
| Inland warming and terrain redistribution | Emerged with qualifications | The dry height toggle changed matched air readings. Lift also occurs over flat land. |
| Lake cooling and export of moisture | Emerged with qualifications | Replacing the lake changes the surface and one active cell. A source tag independently records lateral export. |
| Downslope circulation and sheltered cold pool | Observed but not independently established | Weak local reversals and overnight cooling give no consistent drainage or exceptional cold pool. |
| Moisture transport, phase exchange and latent heat | Emerged and verified | Controlled transfers, source export, no-lift comparison and ledgers support the implemented mechanisms. |
| Suspended cloud and surface deposition | Emerged with qualifications | Strong lid concentration, instantaneous fallout, uncertain vertical motion and no wet refinement control. |
| Visible fog, detailed convection and droplet flight | Unsupported by the selected model | A wet layer centre 150 m above ground cannot establish surface visibility. |
| Daily recurrence | Observed but not independently established | Three afternoons and three dawns differ systematically. Mean heat and vapour are still increasing. |
| Imposed prevailing flow and persistent climate | Deferred | No separate prescribed-wind case or seasonal forcing. |

## Controls before interpreting the mountains

[Verification transcript](evidence/ed.0/verification.txt) · [Ten-minute coast series](evidence/ed.0/coast.csv) · [Hourly stations](evidence/ed.0/stations.csv) · [Hourly balances](evidence/ed.0/hourly.csv) · [Per-run checks](evidence/ed.0/runs.csv)

A 1.8 MJ/m² impulse raised ocean, lake, grove, soil, rock and sand by 0.150, 0.300, 0.947, 1.241, 1.636 and 2.118 K. The equal withdrawal returned each to baseline against decimal arithmetic. With exchange enabled, uniform soil and ocean warmed by 4.038 and 0.646 K by noon. From sunset to sunrise they lost 4.662 and 0.500 K. Both remained warmer than at initialization. The insulated stratified control retained its initial readings and all three homogeneous worlds had zero recorded speed.

The straight coast has water west and soil east. Positive U at the shared face is onshore. Times below start at 06:00. Contrast samples are at ±2,625 m east, 375 m north. Onset is the first ten-minute record over 0.05 m/s. Integrated U uses trapezoids on that fixed face and is a signed transport distance, **not** a pathline. Multiply by the bottom layer thickness for volume per metre of coastline. That thickness changes in the nine-layer case.

| Grid and step | Onset | Peak U and time | Peak contrast K | U at 16:30 | Max upward face speed at 16:30 | Dawn U | Integrated U |
|---|---|---|---:|---:|---:|---:|---:|
| 32² × 6, 12 s | 09:40 | 0.6268 at 16:30 | 6.028 | 0.6268 | 0.641 | 0.1856 | 30.003 km |
| 32² × 6, 6 s | 09:40 | 0.6269 at 16:30 | 6.027 | 0.6269 | 0.595 | 0.1854 | 29.973 km |
| 48² × 6, 6 s | 09:30 | 0.6230 at 17:00 | 6.023 | 0.6170 | 1.519 | 0.1832 | 30.339 km |
| 32² × 9, 12 s | 09:20 | 0.6765 at 16:50 | 6.050 | 0.6701 | 1.464 | 0.1806 | 32.745 km |

Speeds in m/s. Compare horizontal refinement against the **6 s** row. At 16:30 the six-layer baseline had a −0.3415 m/s return and transect minimum W of −0.539 m/s. The CSV's returnU is the most negative face across layers, including the bottom, clipped above at zero. At positive bottom U a negative value establishes an upper return. upperMeanU is inferred from column closure. The independent noon mirror check also logged opposite signs at the lowest and highest faces. The largest reflected velocity or temperature error was 3.98 × 10⁻¹³ in the respective units. Disabling buoyancy gave zero speed.

The main daytime flow passed the planned 25% screen. Peak U changed by 0.023% at half timestep. Night flow decayed to 0.186 m/s with land still 0.666 K warmer. The upward extrema at matched time more than doubled on refinement. Day maxima also shift (1.770, 1.534, 2.321, 1.520 m/s in table order). A hydrostatic diagnosis from concentrated horizontal convergence is vulnerable to grid-scale peaks. A finer run does not establish their accuracy. The early slight offshore drift at the island beach (−0.0046 m/s one hour after initialization) does not establish a recurrent land breeze.

## Geography, attribution and the three-day run

All comparisons below use elapsed hours. The station file covers open sea, nearshore, beach, lowland, slope, summit, valley, lake and lakeshore at **every open height**. Surface entries repeat across the column. Never sum those repeats.

* At +10 h the wet island beach was 28.40°C against 21.15°C nearshore. Low air at 150 m moved east at 0.570 and 0.323 m/s respectively. Expanding the sea margin from 24 to 36 km total width at the same pitch gave 0.599 and 0.362 m/s. The west slope's low W changed from 0.144 to 0.149 m/s. The local breeze survives moving the walls. Wider water changed peak speed and domain-mean day-one deposition (0.092 vs 0.112 mm over different areas). Boundary independence of the wet solution remains open.
* The flat and raised dry islands use the same cover. At 1,050 m ASL above the summit site, +10 h air changed from 12.39 to 13.41°C, U from −0.036 to +0.039 and W from +0.178 to +0.227 m/s. Above the west slope W fell from +0.228 to +0.061. Changing elevation reroutes air and changes heating height. It does not uniformly amplify lift. The experiment lacks a flat wet island for attributing cloud to the mountain alone.
* At the same hour, replacing the dry ridge fixture's inland ground by lake lowered the local surface from 27.27 to 22.39°C and changed low U from −0.543 to −0.223 m/s. This toggle changes capacity, absorption and exchange together and lowers one terrain cell. In the wet run, lake evaporation declined from 0.0743 to 0.0479 mm/h by first dawn. Beach evaporation fell from 0.0180 to 0.0031. The lowland slab cooled from 26.91 to 20.78°C. Valley low air cooled from 21.24 to 20.50°C, remaining warmer than lowland air at 20.27°C.
* At +10, +34 and +58 h beach U was 0.570, 0.527 and 0.515 m/s. At successive dawns it was 0.064, 0.056 and 0.043. A warm air column and stored motion can outlast the local surface contrast. Their separate contributions were not isolated. Nearshore dawn surfaces rose from 20.56 through 21.10 to 21.61°C.
* With buoyancy disabled but the same incident energy, the wet island evaporated 0.774 mm in one day, reached peak spatial RH of 88.92% at dawn, exported no lake tag and produced no wind, condensate or rain. In the coupled run evaporation reached 1.004 mm and gross condensation 0.237 mm. At +9 h max RH was 98.53%. By +10 h the first hourly cloud record reached 0.279 g/kg locally. Wind changes the evaporation rate, so this comparison tests the whole feedback, not advection alone.

| Dawn | Stored change MJ/m² | Air vapour mm | Cloud mm | Cumulative deposit mm | Solver seconds to date |
|---|---:|---:|---:|---:|---:|
| Start | 0 | 17.074 | 0 | 0 | 0 |
| +24 h | 8.460 | 17.953 | 0.0126 | 0.1120 | 4.338 |
| +48 h | 16.658 | 18.614 | 0.0662 | 0.4416 | 11.309 |
| +72 h | 24.596 | 19.423 | 0.0819 | 0.7254 | 19.649 |

[Post-run replay audit](evidence/ed.0/supplement.txt) sums equal-volume cloud samples across **all** hourly cells. 96.94% were in the top layer by mass. The largest lowest-layer value was just 0.0093 g/kg. No independent fog observation follows. Rain peaks at 19.15 mm in a single column versus 10.26 mm at the summit station and 0.318 mm at the beach. Neither lid height nor effective vertical mixing was varied in the wet run. Those local totals should be treated as model outputs only.

Nine lake cells cover 5.0625 km². From start store plus local deposit minus final store, their cumulative evaporation was approximately 0.04144 mm averaged over the **whole domain**. At the end 0.03891 mm of the lake tag remained airborne, 0.03694 outside the lake footprint. The difference of about 0.00253 mm between emission and airborne tag is inferred removal by fallout under proportional mixing. The valley's lowest air had 0.369 g/kg tagged at +72 h. This label follows water last evaporated from the lake, combining vapour and liquid. It does not resolve separate ocean, initial and soil sources or individual condensation histories. No boundary export is possible.

## Numerical contract

The [fixture and stations](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Terrain.cs) are the exact specification. East and north are signed metres about the centre. The square runs from −12 to +12 km with upper edges excluded. A 7.3 by 6.3 km semi-axis ellipse with angular harmonics 3, 5 and 9 forms the coast. Gaussian rises of 980, 535 and 405 m, a 220 m valley subtraction and coastal taper give a rounded summit of 900 m. The lake is an ellipse centred at (2.65, 1.05) km with radii 1.36 and 1.12 km. Terrain sampled at centres blocks whole layers. The 750 m pitch leaves several ocean columns and a resolvable ridge and lake while keeping 21,600 solves practical. Six 300 m layers give 5,999 open cells out of 6,144, 1,012.331 km³ of air inside a 1,036.8 km³ box. Finer tests use 500 m horizontally or 200 m vertically. None resolves slopes continuously.

[Surface and phase laws](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Physics.cs) use illustrative effective constants, without tuning to a weather record.

| Cover | MJ/m²/K | Absorbed fraction | Exchange W/m²/K | Evaporation factor | Initial kg/m² |
|---|---:|---:|---:|---:|---:|
| Ocean | 12 | .92 | 18 | 1 | 3000 |
| Sand | .85 | .66 | 12 | .10 | 4 |
| Soil | 1.45 | .79 | 14 | .26 | 30 |
| Grove | 1.90 | .84 | 21 | .62 | 65 |
| Rock | 1.10 | .72 | 13 | .04 | 3 |
| Lake | 6 | .90 | 16 | 1 | 1500 |

Time t is seconds since 06:00. With a = 2πt/86400 and latitude φ = 0.35 radians the equinoctial east, north, up sun vector is (cos a, −sin a sin φ, sin a cos φ). Mid-step horizontal shortwave is 900 times positive up in W/m². Each slab absorbs its fraction and loses 132 + 6 times its departure in K from the initial local baseline, in W/m². Exchange uses slab minus lowest-air temperature extrapolated to ground using the initial lapse. It enters air and leaves ground equally. Horizontal exposure isolates capacity and geometry. No slope illumination, shadow, cloud radiation, lateral soil conduction, explicit turbulence, ocean circulation, runoff or external water refill.

**Atmosphere.** A single horizontal layer loses the return path. A room-scale isothermal reference neglects cooling during ascent. A 3D nonhydrostatic projection would test vertical acceleration at higher cost, while an anelastic model would account for density stratification. Here the regional question justified a layered hydrostatic Boussinesq approximation first. Use constant effective dry density 1.15 kg/m³, g = 9.81 m/s², cp = 1005 J/kg/K, reference 293.15 K, initially calm. The advected temperature coordinate θ = T + gz/cp − 293.15 starts at 0.003 z K. Thus initial T falls roughly 6.76 K/km, and dry ascent at fixed θ cools by g/cp. This is linearized dry static energy, not a fully compressible parcel calculation.

1. [Predict](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Atmosphere.cs) horizontal east and north face momentum from upwind cell-centre velocity derivatives, hydrostatic pressure and implicit linear drag with 310 s near the floor and 880 s elsewhere. Integrate the negative thermal buoyancy anomaly −g(θ−0.003z)/293.15 from lid down to the cell centre. No virtual-temperature correction, condensate loading, Coriolis force or prognostic vertical momentum.
2. Impose zero integrated horizontal divergence per column. The [lid solve](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Lid.cs) weights each neighbour by shared open layer count, fixes the last gauge, and solves a banded Cholesky system with negative predicted net outflow on the right. Add the left minus right solution to each open face. Reuse the factor only. All columns share an open top layer. A disconnected graph would require separate gauges. Pressure observation combines the hydrostatic head and correction times pitch/step, multiplied by density with spatial mean removed.
3. Reconstruct upward velocity from horizontal divergence starting at the impermeable floor. Measure the unclosed lid flux as a fraction of cell volume per step before enforcing zero. Closed sides and lid permit explicit mass checks and no imposed air supply, at the cost of trapping heat and moisture. Check outgoing volume fraction ≤0.85, retry at half step if needed, abort below 0.25 s. The 12 s nominal and 6 s comparison steps required no retries. This bound protects donor transfers and does not prove all modes stable.
4. Advance θ, vapour, cloud and lake tag using equal opposite donor-cell transfers on each open face. Apply heat exchange, then evaporation, then phase adjustment and optional fallout. The fixed-order splitting, first-order mixing and centre-to-face momentum approximation limit accuracy. A 40-step pulse of unit mass starting at cell 6 at Courant 0.4 reached centroid 22, standard deviation √9.6, minimum zero and mass 0.9999999999999999. The spread quantifies numerical diffusion.
5. Wet air starts at 76% RH. Saturation mixing ratio is 0.622 e/(p−e) with e = 611.2 exp(17.67 C/(C+243.5)) Pa, C in °C, and prescribed diagnostic p = 101325 exp(−z/8400) Pa. The slab supplies up to its remaining store at density × wetness × (0.0025 + 0.0009 times horizontal speed) × positive surface saturation deficit. Evaporation withdraws 2.5 MJ/kg from the slab. Solve for transfer x from vapour to liquid satisfying q−x = qsat(T + Lv x/cp,z), limited by liquid available for negative x, with up to 30 bisections. Release the corresponding heat or absorb it on re-evaporation. Deposit excess above 0.25 g/kg with fraction 1−exp(−dt/1800) directly to the underlying slab. This is a conversion rule, without time of flight. The controlled supersaturated cell condensed 1.2911 g/kg, leaving a mixing-ratio residual of −4.32 × 10⁻¹³ kg/kg. Separate trials exhausted 1 g/kg of liquid, checked dry-store refusal, latent cost, subthreshold retention and positive fallout.

**Accounting.** Per horizontal m² the three-day input was 69.7534 MJ, less 8.1095 reflected and 37.0475 lost to the sky. The 24.5964 MJ storage increase includes slab sensible energy, air dry static energy and vapour latent energy. Ground-to-air sensible transfer of 1.5752 MJ is internal. The ledger excludes kinetic energy, pressure work and condensate enthalpy. Water includes finite slabs, vapour and suspended liquid. Evaporation 3.15579 mm, gross condensation 1.20801, re-evaporation 0.40066 and fallout 0.72540 leave 0.08195 suspended. Accumulated rain counts a transfer already returned to the store.

Final discrepancies were +1.13 × 10⁻⁵ J/m² and −6.78 × 10⁻¹¹ mm. Peak energy residual divided by incident plus absolute sky loss was 9.47 × 10⁻¹¹ and water residual divided by initial inventory was 8.79 × 10⁻¹⁴, both with unit floors. Large ocean stores dilute relative error, hence the absolute amounts. Maximum continuity defect was 7.37 × 10⁻¹⁶ per step, outgoing fraction 0.14065, maximum cell-centred 3D speed 3.404 m/s. No sampled blocked-face or solid moisture leak, invalid state, negative inventory beyond tolerance or stop-limit failure was recorded. Momentum has drag and wall reactions, with no closed momentum ledger. Neutral, mirrored and disabled tests check spurious generation. The three-day positive heat trend is explained by net input and leaves indefinite stability open.

## Authority and observations

[Frame.Sample](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Observation.cs) takes signed horizontal metres, metres ASL and the exact publication time in simulated seconds. It uses the containing half-open cell with no interpolation, returns null outside, in solid or at a different time, and returns the column's surface alongside open air. Ground and layer centre are metres, temperatures °C, absorbed shortwave W/m², store kg/m², evaporation and deposition mm/h, accumulated deposit mm. Rates are from the last step, initialized to zero. Air carries centred east, north and vertical m/s, horizontal speed and clockwise degrees toward from north, pressure anomaly Pa, RH %, vapour, cloud and lake tag g/kg. Zero speed has no direction. Missing moisture or fallout has null readings, distinct from zero. Dry aggregate counters stay at zero and must be interpreted using the scenario.

Fields are doubles. Hourly browser frames use signed integer rounding at 0.01°C, 0.1 W/m², 0.001 kg/m², 0.0001 m/s, 0.01 Pa and percent, 0.00001 g/kg and mm or mm/h. Direction and speed are recomputed. Maps can draw many pixels per cell without creating extra measurements.

The no-reader one-hour trajectory agreed byte for byte in the compared fields, clock and transfer totals with 300, 30 and 6 publications, retaining one, one and four plus a sentinel initial view. Held views remained readable and the initial sample unchanged. Shifting the origin by (+2³², −2³²) m preserved the fields and all nine sampled sites at 1,500 m. This tests translation, not a larger active region.

## Implications for SpatialLab

* [HeatRoom](Consolidation.2E-HeatRoom.md) and [EF.0](EF.0.md) support precomputed open faces and sharing face fluxes across compatible passive quantities. Their room-scale pressure and heat assumptions cannot supply vertical thermodynamics. Here vapour changes heat and next-step movement. Keep the surface and atmospheric inventories distinct, with coordinated energy and phase exchange.
* [EF.1](EF.1.md), [EF.2A](EF.2A.md), [EF.2B](EF.2B.md) and [EF.3A](EF.3A.md) distinguish ownership boundaries from pressure connectivity. The entire sky is connected here. [EF.2C](EF.2C.md) and [EF.2D](EF.2D.md) motivate explicit pressure attribution and a future iterative comparison when band storage dominates. A regional column solve and a fine room projection have different unknowns. Their timings are not a speed comparison.
* [EF.3B](EF.3B.md) found transport in settled flow and [EF.3C](EF.3C.md) found a 10.05 K error freezing heated circulation. Reuse geometry and factorization here. Recomputing movement is warranted by changing heating, humidity and momentum. No evidence supports freezing even while unseen. [AHFF](AHFF.3A.md) and [downstream wind](ADAPTIVE_DOWNSTREAM_WIND.md) remain candidates for local detail or distribution, without replacing the regional causes.
* [EF.4C](EF.4C.md) fits optional discovery, validated provider lifetime and prepared reads. A single known owner needs neither a volume registry nor page invalidation. A typed copied frame preserves a joint timestamp, source grid, availability and historical lifetime without runtime dependencies. [Bridge.0A](Bridge.0A.md) similarly kept heating alive with Survey closed. [Architecture Review](Architecture-Review.1A.md) stays independent. No runtime assembly was required. Shared signed addressing and observation contracts may help at an actual consumer boundary.
* Persist clock, material and terrain identity, slab energy and water, air momentum, thermal and phase inventories and any required provenance and accumulation. Derive solar geometry, saturation, pressure constraint and display fields. A restart promising identical instant reads would also need phase alignment and last-rate diagnostics. No save/reload contract was tested.
* A local domain could take time-stamped boundary fluxes, temperature and humidity. It would need conservative area/time remapping, compatible pressure conditions, explicit ownership of displaced regional volume and a return ledger for sources. Activate from physical disturbances, terrain changes, unresolved gradients and demand. Retire only after reconciling outstanding transfers, stored state and an error bound against continued evolution. Fronts and storms need evolving regional gradients or independently moving sources with spatially varying reference controls. Uniform directional cache selection alone is unverified.

**Recommended ED.1, pending authorization.** Hold the lower mesh and surface forcing fixed, raise the ceiling with additional layers and compare a matched upper-boundary treatment. Then separate vertical spacing, horizontal pitch and timestep in wet controls with and without terrain and fallout. Track height-resolved water, vertical flux, common-altitude flow, energy drift, deposition footprint, pressure cost and error against a small nonhydrostatic reference. Establish whether a repeatable lower atmosphere survives before investing in adaptive storage or gameplay rain.

## Reproduction and scope

Started on clean main at 7aabdce. [Plan](ED.0-plan.md) committed as 62b1c54 before code. No active conflicting checkout found. Standalone Windows PowerShell and .NET 11.0.101 Release from the repository root.

```powershell
powershell -NoProfile -File experiments/Environmental.Island/Run.ps1 -CheckReplay
dotnet run --project experiments/Environmental.Island -c Release -- clock
```

The first command builds only Island and creates a fresh timestamped directory under artifacts/ed0. It invokes dry, water, readers, series, three serial cost processes and pack. Omit -CheckReplay without Edge. [CheckReplay.ps1](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/CheckReplay.ps1) uses a fresh local Edge profile and saves two captures beside the supplied HTML. The second command starts paused. Use step for one solver step, hour or day for unpaced advancement to that interval, reset for the identical initial state and quit to finish. The 72 h clock cap is independent of replay speed.

The recorded campaign ran the individual lanes in order. The wrapper was syntax checked. The manual clock smoke check and packed-frame audit were added afterwards without changing the numerical model. No correction rounds or failed numerical gates. The optional extra no-fallout island and imposed-wind comparison were omitted. Build and controls cover only this experiment. The existing solution AirState ambiguity, Windward, Bridge, EF and the architecture sequence remain untouched.
