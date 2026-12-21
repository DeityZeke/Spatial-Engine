# ED.1B.3 · Thermal transport, atmospheric confinement and coastal instability

Historical source paths below use the [recovered experiment tree](../archive/Environmental.3A/README.md).

**Ready for independent review.** Proceed to a bounded dry three-dimensional comparison after review. Use T2 with explicit mixing as a candidate and T0 for continuity. Preserve T1 as a stratification control. Confidence is highest in heat accounting, ordinary bulk transport and the direction of the mixing response. Neutral speed, coastal cell locations and detailed tracer dispersion remain unreliable.

[Open the offline comparison](evidence/ed.1b.3/transport.html) · [Plan](ED.1B.3-plan.md) · [Costs](ED.1B.3-performance.md) · [Reproduce and read the data](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Transport/README.md) · [Research memory](../PROJECT_MEMORY/ENVIRONMENTAL_DYNAMICS.md)

![Recorded 1800 s section, donor and limited transport](evidence/ed.1b.3/transport.jpg)

At heating cutoff on the base grid the donor section had **lost 17.47 MJ/m above 600 m**. The limited full-scalar section had gained **15.00 MJ/m** there under the same 540 MJ/m input. Both conserved whole-section heat. This is why reporting only a corrected flux would miss the important result.

## Controls and admission

Started on clean local main 2d58586. Plan 916bebe, historical parity 4a180e7, published benchmark supplement 19d8826 before candidate changes, operators and manufactured checks e6c9b21, atmospheric campaign 22bceba, timing, evidence and replay 15c16d0. No parallel changes observed. Historical trees and supported paths unchanged.

[Before](evidence/ed.1b.3/before.txt) and [after](evidence/ed.1b.3/after.txt) ran the original 24 historical pairs against ED.1B.1 and compared 25 selected unchanged C cases with an independent 85f03d4 export. At every 300 s observation U, W, pressure, scalar and ground arrays matched bitwise. Archived peak, time, Q600 and final kinetic energy matched. Coverage includes levels 1–3, neutral, stable, wide, high lid, halved timestep and coast with M0, M1, M3 and a targeted M2 control. No parity tolerances were relaxed.

[132 trajectories](evidence/ed.1b.3/results.csv), 202,800 accepted steps, no rejected main steps or failed runs. [Run log](evidence/ed.1b.3/run.txt) totals 113.25 s, longest case 7.84 s rounded up. Historical and small controls separate. 50 selected paired replays across both passes. Timing workers took another 53.38 s. No secondary search for favorable coefficients. [Ledger](evidence/ed.1b.3/ledgers.jsonl) maxima were 0.482 outgoing Courant, 8.11e−15 scaled divergence and pressure residual, 6.58e−9 J/m² heat error, 2.73e−11 J/m² kinetic error and 4.37e−10 kg/(m·s) impulse residual. Wall, temperature, finite state and speed checks held. Manufactured checks exercised nonzero retry, direct smaller-step equality, held frames, restart, rest and unobserved advancement.

C independently predicts both velocities, then projects onto closed-face volume balance. B diagnoses vertical flow. No change to pressure, buoyancy, drag or momentum advection. M0 has no explicit mixing, M1 diffuses thermal anomaly, M2 mixes momentum and M3 does both. K=25 m²/s unless varied. These are idealized Boussinesq sections with constant density, a temperature-like dry static scalar and one metre alongshore. The heat budget measures this dry scalar. It excludes moisture and a prognostic atmospheric energy cycle.

## A · Where the signed heat went

Write the scalar as θ = sz + a. Here a is local anomaly relative to the fixed profile, s in K/m. For an integrated face volume per unit span q = w Δx Δt, positive upward, subtract the transported donor anomaly q a from q θ. The reference part is q s(h−Δz/2) for ascent and q s(h+Δz/2) for descent. Summing and using positive upward and downward magnitudes U and D gives

**E₀ = ρ cₚ s [ h(U−D) − Δz(U+D)/2 ]** in J/m, with ρ=1.15 kg/m³ and cₚ=1005 J/(kg K).

The first term is through-flow of the reference at the plane. At closed section balance the second approaches −ρ cₚ s Δz U. Its sign is independent of which way an individual parcel moves. This is a grid-dependent donor contribution even when net volume is zero. It does not establish that all subsequent anomalies or downward heat transfers are artificial. Initially stratified air changes buoyancy under real displacement. For constant upward w, transporting sz produces local tendency −ws. A passive anomaly equation missing this term would suppress that response.

[All 105 historical trajectories](evidence/ed.1b.3/archive.csv) at both heights matched the predicted donor difference within **3.111e−7 W/m**. The [new independent audit](evidence/ed.1b.3/audit.txt) recomputed the identity on evolving states, summed the four flux contributions and used the prescribed forcing schedule to check both inventories. Largest error in 12,132 plane records was 0.000334 J/m. Below-plane change equals input minus upward transfer. Above-plane change equals transfer because all heating lies below or at the bottom of the 300, 600 and 1200 m cuts. The seed inventory is subtracted.

| Ordinary C M3 at 600 m | Reference | Donor anomaly | Correction | Explicit mixing | Actual net | Anomaly + mixing alone |
|---|---:|---:|---:|---:|---:|---:|
| T0 150 m | −13.205 | +0.014 | 0 | 27.513 | 14.323 | 27.527 |
| T0 75 m | −6.556 | −0.169 | 0 | 26.163 | 19.439 | 25.994 |
| T0 37.5 m | −3.288 | −0.241 | 0 | 25.324 | 21.795 | 25.083 |
| T2 150 m | −13.458 | +0.129 | 12.798 | 23.931 | 23.400 | 24.059 |
| T2 75 m | −6.648 | −0.117 | 6.401 | 24.333 | 23.969 | 24.216 |
| T2 37.5 m | −3.312 | −0.215 | 3.205 | 24.371 | 24.050 | 24.156 |

All rates kW/m averaged over 7200 s, upward positive. The final column is a diagnostic. Under T2 the decomposition uses the donor on T2's evolving state plus accepted corrections. [Planes](evidence/ed.1b.3/planes.csv) contains cumulative amounts and 300 s rates. The numerical corrections alter subsequent explicit mixing, velocity and buoyancy. Even T0's report-only estimate differs from T2 by 4.13 kW/m on the base grid. On the finest ordinary mesh T2 net transfer represents 32.07% of supplied heat and 22.60% of absolute donor transfer at that cut. Gross donor is a common scale, not total unsigned corrected exchange.

## B · Prescribed transport and coupled state

[Flux implementation](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Transport/Flux.cs). All methods use paired conservative exchanges on the same projected velocities within a step. T1 adds the signed half-cell reference difference to vertical donor samples. T2 reconstructs the full scalar in both directions with a monotonized central slope, a Courant-dependent predictor and zero slope on incomplete stencils. Both start with first-order donor, budget positive and negative proposed changes per cell, then apply the more restrictive of the two neighbor allowances to each common correction. This protects the previous stencil range for the solenoidal advection substep. Heating and subsequent anomaly mixing have separate budgets. Closed faces carry zero. These limits do not establish second-order accuracy for arbitrary multidimensional flow.

### Published reversal

The [Rider and Kothe benchmark lineage](https://doi.org/10.1006/jcph.1998.5906) and [published time-reversed vortex specification](https://journal.austms.org.au/ojs/index.php/ANZIAMJ/article/download/2233/1261#page=15) supply the disk and flow. On the unit square use ψ = sin²(πx)sin²(πz)cos(πt/T)/π, (u,w) = (−ψ_z,ψ_x). A disk of radius .15 centered at (.5,.75) deforms then returns because the scalar time multiplier integrates to zero. Tests use T=2 and 8 and a supplementary T=2 raised cosine of normalized radius. Coordinates and time both scale by 1200 for the section harness, with 32² and 64² cells and Δt/Δx=.4. Vertex differences ensure face balance. Each method receives identical midpoint velocities. The sampled initial scalar is the exact final reference. Cell-center sampling and scalar evolution differ from geometric volume-fraction reconstruction. No ranking against published interface codes is implied.

| 64² return | mean absolute | RMS | max error | peak loss | centroid error / side | overlap at 0.5 |
|---|---:|---:|---:|---:|---:|---:|
| Disk 2 T0/T1 | .07247 | .16622 | .79887 | .39781 | .03891 | .454 |
| Disk 2 T2 | .02746 | .09443 | .72101 | .00704 | .00567 | .921 |
| Disk 8 T0/T1 | .12206 | .24435 | .93220 | .85947 | .24922 | 0 |
| Disk 8 T2 | .10278 | .21640 | .93450 | .65158 | .14481 | 0 |
| Bell 2 T0/T1 | .02384 | .08006 | .74219 | .73234 | .04390 | — |
| Bell 2 T2 | .00876 | .03659 | .33753 | .33657 | .00791 | — |

[126 manufactured records](evidence/ed.1b.3/manufactured.csv) include conservation, extrema, radial variance, cost and plane residual. All passed the declared safety and displacement checks. The long reversal defeats both methods at the 0.5 contour. T2 even has slightly worse maximum error there. Short disk timing 50.8 → 92.1 ms and long disk 178.6 → 306.9 ms are illustrative traced controls, outside the warmed campaign. T1 exactly reduces to T0 at s=0, including the prescribed vortex. This is a useful negative result.

* In counterflowing columns at 18.75 m pitch and Courant .4 the first signed transfer of an initially linear profile was −31.64 K·m² per unit span for T0, effectively zero for T1 and −12.66 for T2. The linear interior displaced correctly under all three. The T2 predictor retains the finite-time swept-layer effect. A finite crossing samples different heights on the way up and down. T1's exact instantaneous cancellation need not be exact for a finite step.
* At unit speed, donor displacement in one step has variance h² C(1−C). Thus K_eff = h(1−C)/2, measured 7.50 and 5.625 m²/s at that pitch for C=.2 and .4. T2 gave 1.788 at .4 for the two-cell pulse. Its diffusion depends on shape. For the 128-level smooth translation at .4 the L1 error fell from .01349 to .000480. Explicit K was off. Closed reversal measures irreversible numerical smearing independently of physical mixing.
* The [first harness attempt](evidence/ed.1b.3/support-attempt.csv) stopped when the linear-ramp exclusion left no uncontaminated support. The corrected ramp uses n/16 steps and excludes four stencil widths per step from the turning ends. The gate still requires actual nonempty support. Other translations retain 150 m travel. A viewer binding and pressure-unit label were corrected before final offline verification.

### Ordinary section

Heat 1500 m of ground at 200 W/m² through the lower 300 m until 1800 s, then continue to 7200 s. Three paired grids cover 375 × 150, 187.5 × 75 and 93.75 × 37.5 m. The following [observables](evidence/ed.1b.3/observables.csv) use their own peaks unless stated.

| C M3 | Peak W m/s | Half width m | Q600 m²/s | Heat 600 kW/m | Heat 1200 kW/m | Restricted anomaly L1 K, medium to fine |
|---|---|---|---|---|---|---:|
| T0 | .164 /.185 /.191 | 1142 /999 /965 | 25.39 /25.21 /25.29 | 14.32 /19.44 /21.80 | −1.83 /.80 /2.07 | .000677 |
| T1 | .145 /.167 /.180 | 1208 /1104 /1048 | 26.28 /25.63 /25.48 | 24.48 /24.33 /24.22 | 3.61 /3.49 /3.43 | .000077 |
| T2 | .171 /.187 /.190 | 1003 /966 /970 | 25.88 /25.57 /25.47 | 23.40 /23.97 /24.05 | 3.19 /3.34 /3.36 | .000186 |

The [restricted state comparison](evidence/ed.1b.3/restricted.csv) averages both grids onto common 750 × 300 m cells at 1800 s. Relative to T0 the medium-to-fine discrepancy falls 89% with T1 and 73% with T2. T2 passes all three improvement criteria. T1 passes the inventory and state tests but fails the smooth translation/reversal criterion. Smaller disagreement does not prove smaller absolute atmospheric error. The smallest heat discrepancy alone would select T1.

* [Successive T2 changes](evidence/ed.1b.3/transitions.csv) were 9.50% and 1.72% for peak speed, 3.65% and .43% for width, 2.43% and .34% for 600 m heat, 4.93% and .51% for 1200 m heat. Core support grew 2 → 6 → 10 cells. Equivalent, central 50/90% and RMS widths meet both 15% screens. At 600 m and 1800 s speeds were .0319 / .0335 / .0333 m/s and widths 1424 /1327 /1386 m. These qualify for this ordinary configuration. At 3600 s that plane is below .01 m/s. Its late width is weak evidence.
* Halving only dz changed T0 heat at 600 m by 35.68%, T2 by 2.45%. Halving only dx changed T2 peak and width by 17.63% and 17.18%. A half-cell offset changed T2 peak 12.19%, width 15.13% and heat .14%. Halving dt at the base and finest meshes changed T2 peak, width and heat by less than 1%. Independent alignment and pitch controls remain necessary. Coarse half widths can be misleading with only two cells.
* Stable .009 K/m T2 peaks .0626 / .0568 / .0559 and 600 m heat 22.22 /23.09 /23.20 kW/m. Fixed 600 m speed at shutoff stayed below .01 m/s. Much of this heat is explicit mixing. Unmixed ordinary T2 width collapses 855 → 470 → 218 m. Its signed heat is only −282 /−72 /−89 W/m against a 75,000 W/m mean supply. No robust unmixed width or detailed delivery claim. Regional hydrostatic B T0 M3 gave .173 m/s and 14.01 kW/m on the base mesh. Agreement there cannot justify substituting B for independently evolving vertical momentum.
* The finest T2 kinetic ledger in J/m² had +72.803 forcing work, −.446 advection, −8.455 viscosity, −36.634 projection and −27.240 drag, leaving .0279. These split work terms include numerical losses. They are separate from dry scalar heating. Base T2 peak occurred at 1884 s, after shutoff. At 7200 s the initial tag's peak fraction was .661 at base but .972 at finest. Its inventory above 600 m fell from 12,886 to 873 m² across these resolutions. The historical donor marker tracks origin and residence, with substantial independent numerical diffusion. It cannot validate entrainment or certify T2 accuracy.

## C · A higher ceiling changes the neutral thermal

[Compare the lids](evidence/ed.1b.3/ceiling.jpg) · [Matched histories](evidence/ed.1b.3/tracks.csv). C M3 neutral, same source and physical pitches. Approach means W above .01 m/s in the upper 300 m. Contact means at least 1% of original tagged air there. Pressure range first exceeded 1e−9 Pa at 12 s in every listed case.

| T0 lid | Peak W m/s | Peak s | Approach s | Contact s | Effective top residence s |
|---|---|---|---|---|---|
| 1800 m | 1.685 /2.437 /2.809 | 2322 /2160 /2076 | 798 /636 /582 | 2148 /2118 /2136 | 2288 /2956 /3510 |
| 3600 m | 1.938 /2.674 /3.012 | 2544 /2286 /2160 | 1938 /1722 /1644 | 3708 /3402 /3420 | 731 /1277 /1666 |

Raising the lid increases peaks roughly 15%, 10%, 7%. The tall series still changes by 38% then 13%. T2 shows the same concern, 1.871 /2.522 /2.781 versus 2.083 /2.717 /2.957 m/s. Neither clears the two-transition rule. Reach follows the last open face in both. T1 neutral reduces to T0.

On the medium grid T0 pre/post-contact maxima were 2.423 /2.437 under the low lid and 2.674 /1.802 under the high lid. Tall-lid maxima precede appreciable arrival. Projected pressure and return flow are already responsive. At 1800 s W600 maxima were 1.927 and 1.995 m/s. At 3600 s they were .431 and .510, despite similar Q600 of 449 and 450 m²/s. Top heat then differed by 264 versus 31 MJ/m and marker RMS by 1328 versus 360 m. Top horizontal speed at 2400 s was 1.80 versus .19 m/s and upper return at the right pulse edge 1.66 versus .81 m/s. By 7200 s W600 differed by 58%. Confinement affects late recirculation strongly. These records do not isolate a reflected wave or show that the taller column is boundary independent. Retain the old failed wet 6 km experiment separately. No open-lid or wet rerun.

## D · Coastal variability

[Coastal replay](evidence/ed.1b.3/coast.jpg) · [Regional distributions](evidence/ed.1b.3/regions.csv). Land receives 80 W/m² through 7200 s, then cools by redistribution through 14400 s. No radiative sink. Coordinates below are physical landward distance.

| C configuration | Peak m/s | Time s | Position km | Interpretation |
|---|---:|---:|---:|---|
| T0 M0 original | .829 | 8178 | 11.44 | 562.5 m from wall |
| T0 M0 paired refinement | 1.200 | 7026 | 5.91 | interior |
| T0 M0 48 km full land | .904 | 10590 | 12.56 | twice the heat, wall at 24 km |
| T0 M0 48 km fixed | .846 | 7692 | 6.56 | same 6.912 GJ/m input, second heating edge |
| T0 M1 | .037 | 810 | .19 | thermal mixing alone suppresses late peak |
| T0 M2 | .715 | 7824 | 11.44 | momentum mixing alone retains it |
| T0 M3 | .031 | 840 | .19 | early shore response |
| T2 M0 original / refined | .919 /1.227 | 8010 /6252 | 3.94 /3.09 | interior, grid-sensitive |
| T2 M3 original / refined | .0307 /.0307 | 912 /1212 | .19 /.28 | similar magnitude, shifting time |

Mirroring moved the original peak to x=−11.44 km and the mixed peak to −.19 km. A +1e−5 K perturbation on land left these extrema unchanged to the precision shown. At 8100 s M0 had five one-cell rising runs in interior land at 600 m with mean spacing 1031 m and two in the outer strip. Minimum interior gradient reached −.00790 K/m. M3 had one 3750 m run and a positive minimum interior gradient of .00181 K/m. At refinement M0 had 15 runs in the section with mean spacing 710 m. Individual cores are severely under-resolved. Original M0 peak fell to .0367 m/s by 14400 s, M3 to .00536. At 8100 s the near-shore low/upper mean velocities were +.359/−.072 m/s for M0 and +.255/−.051 for M3. The strongest positive low convergence then lay at the M0 land wall. Interior sea and sea wall had negligible ascent.

**Interpretation.** A thermally unstable layer and later rising structures survive relocation of the wall and alternative advection. The boundary influences the selected structure. Heating footprint edges and numerical amplification remain plausible additional causes. The M0/M3 comparison changes which mode wins. A roughly 96% reduction in peak speed coexists with mean Q600 falling only from 86.72 to 60.79 m²/s. Thermal mixing stabilizes the layer and can remove interesting variability. We cannot decide whether that suppression is physically excessive without independent scale and forcing evidence.

## E · Coefficient sensitivity

T0 base C, K in m²/s. At K=0 all operators are off. See [all independent M1, M2, M3 results](evidence/ed.1b.3/observables.csv).

| K | Ordinary M3 peak / width m | Ordinary 600 kW/m | Neutral M3 peak | Coastal M1 / M2 / M3 peak m/s |
|---:|---|---:|---:|---|
| 0 | .231 /1078 | −13.10 | 1.580 | .829 /.829 /.829 |
| 6.25 | .206 /1058 | −5.63 | 1.720 | .046 /.818 /.045 |
| 25 | .164 /1142 | 14.32 | 1.685 | .037 /.715 /.031 |
| 50 | .133 /1219 | 28.66 | 1.479 | .033 /.736 /.024 |
| 100 | .099 /1286 | 41.49 | 1.061 | .027 /.496 /.019 |

At 25, ordinary thermal-only transported +13.73 kW/m while momentum-only gave −11.53. At 100 those figures are +41.24 and −11.31. Neutral momentum-only still peaked at 1.665 m/s at 100. For ordinary M3, end tag inventory above 600 m rises from 1542 m² at 6.25 to 20,127 at 50 then drops to 18,799 at 100. Coastal M3 post-cutoff peak falls from .0447 at 6.25 to .0163 at 100. The response depends on the scenario, operator and donor bias. K=25 remains a comparison point. The sweep does not calibrate a turbulence law or transfer automatically to T2.

## F · Decision and next experiment

| Question | Decision |
|---|---|
| Economical historical transport | Keep T0 for compatibility and gross circulation. Require a gradient check before using signed heat. |
| Improved transport and numerical diffusion | T2 advances to a controlled comparison. T1 is useful for attribution. Severe reversal still loses thin structures. |
| Physical mixing | Preserve independent thermal and momentum controls. No universal K. |
| Heat delivery | Trust conservative dry inventories and qualified mixed ordinary trends. Withhold claims about precise source-air fraction or wet delivery. |
| Ordinary motion | T2 M3 passes peak and supported width screens. Independent axis and phase sensitivity still matter. |
| Neutral confinement | Keep paired ceilings. Neither neutral peaks nor reach are converged. |
| Coastal instability | Preserve the mechanism and test three-dimensional organization. Do not encode observed hot spots into geography. |
| Resolution and alignment | Retain physical source overlap, common support, paired and independent refinements. |
| Closed boundaries | Keep as explicit controls. Repeat wall and lid changes in 3D. |
| Cost and memory | [T2 costs 34% more](ED.1B.3-performance.md) on the base section. Measure pressure ownership before expanding a 3D domain. |
| Local simulation | Reuse conservative test cases and accounting. No claim of validated ventilation, fire or smoke. |
| Dry 3D readiness | Yes for research after review. No wet or production promotion. |

**Smallest proposed ED.1B.4.** Begin with a tightly bounded dry extruded pulse and coast capable of reproducing the section under invariant alongshore conditions. Require paired-face closure, pressure residuals, source support, common-plane inventory, symmetry, restart and memory limits before allowing transverse perturbations. Compare T0/T2 and thermal mixing on/off at fixed forcing, with an independent ceiling and lateral extent check. Only then return to a small dry island. Explore mode selection there. Do not use neutral maxima, preferred coast wavelengths, cloud formation or precipitation as acceptance targets. No part of that work has started.

### Experimental reuse

VerticalMomentum and Mixing duplicate the enclosing time step and portions of the numerical state. They remain executable historical controls. [Transport](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Transport/Transport.csproj) links pressure, measurements, tests and widths. [Compose.ps1](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Transport/Compose.ps1) reads hash-pinned Mixing sources and generates a build-only section with narrowly scoped hooks for coefficient, correction, lower-plane accounting, fixed-footprint forcing and memory. This avoids a third maintained solver copy. It costs a PowerShell build step and a source review if either historical hash changes. The independent reference assembly has no hooks.

When a second living consumer needs the same operation, evaluate internal Environmental.Dynamics code for state layouts and open-face geometry, paired fluxes, limits, explicit mixing, momentum and buoyancy increments, boundary operators, projection residuals and conservative ledgers. Keep forcing, dimensions, pressure factorization and replay policy replaceable. Geometry, volume conventions, temporal stage order and accepted velocities must remain explicit dependencies. Never split a coupled advance into independently timed providers without reproducing the coupled reference. Preserve frozen controls, compare disablement storage and timing, then consider public extraction separately. No supported library was created.
