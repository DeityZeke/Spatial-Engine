# EF.2E · What a room needs to remember

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Interactive comparison](evidence/ef.2e/visual.html) · [Reproduction](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Features/README.md) · [Plan, technical review and thresholds](EF.2E-plan.md) · [Evidence](evidence/ef.2e/)

**Use a cheap room model for mean temperature when that is the entire question. Keep detailed advancement for exposure, stratification and arrival.** Two room-scale circulation features and one opening response advanced without a pressure solve. The largest room-mean error stayed below 0.21 K across the historical and unseen Feature trials. The original 180 s replay cost 4.46 ms versus 341.37 ms. Yet smoke reached lower B 33.9 s early and the object triggered 10.7 s late. None of the alternatives passed the combined regional, transport, visual or exposure requirements where applicable.

**Demand changed the preferred observation method even with identical outputs.** Between 100 and 1,000 reads per publication, building a table overtook evaluating its knots individually. At 100,000 reads a repeating-position cache beat both. That result supports selective observation preparation. It offers no evidence that an authoritative state can be discarded safely. One conservative reconstruction produced a 10.41 K local discrepancy. One-way detail in B improved local averages but made early arrival worse.

## What was compared

The starting checkout was clean at d243f72 on main, matching origin. The [EF.2D summary](evidence/ef.2d/summary.csv) confirms Previous / Tuned / Warm costs of 2.21 / 1.78 / 1.96 ms at 0.5 m, 25.23 / 22.78 / 23.18 at 0.25 m and 1,142.95 / 580.86 / 395.98 at 0.125 m for 12 simulated seconds. Its [prepared observation study](EF.2D.md) reached about 15 ns per numerical sample and 30 ns for AHFF. Preserve the [independent room control](EF.1.md), [exact coupling result](EF.2B.md), [warm pressure history](EF.2C.md) and EF.2D narrow-opening cautions. A reduction in scalar storage does not relax the face constraints in those tests.

| Family | Persistent information and evolution | What the observer gets |
|---|---|---|
| R0 Tuned | Original HeatRoom for the liner, linked 0.25 m tuned SOR for the connected pair, warm hierarchy for the short fine trial. Staggered motion, pressure and cell inventories | Immutable cell-centred velocity, excess temperature and tracer concentration. Trilinear within each room |
| R1 Floor | Unchanged EF.1 two donors per room with floor deposition, symmetric mixing and opposing exchange. Original, weaker and late only | Piecewise donor values. No local velocity |
| R2 Layers | Four equal-height bands per room. Mix the two halves of each band after every update and suppress the roll | Piecewise scalars. Fixed boundaries at quarters of height. No evolving interface height |
| R3 Feature | Keep the two halves separate. One signed roll per room, one signed opening rate. No detailed input or learned trajectory | Section scalars and continuous motion within the support of each term |
| R4 Factorized / sparse | R3 evaluates separable spatial terms. Virtual, Baked and Cached reconstruct the same discrete observation. A separate small grid samples an already solved R0 | Only the first group can operate without R0. All derived data are disposable |
| R5 Hybrid | R3 drives a single numerical B block from rest. B distribution follows the driver's scalar budget | Analytical A and trilinear B. One-way only |

The [section model](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Features/Sections.cs) derives roll strength and sign from the evolving left/right temperature difference, buoyant velocity scale, half-plan area, gain 0.38 and a 4 s lag. A room-mean contrast drives two opposing opening branches with gain 0.4, 2 s lag and fixed neutral height 1 m. A closed door zeros that term immediately. Section face rates are differences of integrated stream potential. The analytical planar curl uses sinusoidal horizontal and vertical factors, a depth envelope with unit integral and a compact opening term. The curl gives zero normal wall motion on ideal solid faces and balanced section volumes by construction. It does not solve momentum, predict out-of-plane entrainment or establish pointwise accuracy at discontinuities.

The topology permits one roll of either sign or none. It cannot discover multiple vortices. Source placement selects a column. Vertical unstable mixing, heat conduction and the optional liner account for unresolved transfers. Heat and passive mass use the same directed volumes and staged donor states. Only heat conducts and drives the features. No separate smoke lift, loss, artificial travel delay or reference feed. Coefficients and scenarios were frozen before unseen runs. These are laboratory approximations for games, with no life-safety validation.

## Historical rooms and independent advancement

### Lined room

The 4 × 2.5 × 3 m [EF.0](EF.0.md) replay has 1,200 W for 60 s and ten passive units supplied over 20–30 s. The room exchanges heat with its liner and loses energy externally. The tracer persists. Times below are measured from replay start. Arrival uses 0.1 units in the uppermost 0.5 m or far lower quarter. The roll check requires upward, rightward, descending and returning motion simultaneously above 0.01 m/s in the expected directions.

| Model | Roll established s | Ceiling s | Far lower s | Far lower at 90 s | Mean rise at 60 → 120 s, K | Upper minus lower at cutoff, K |
|---|---:|---:|---:|---:|---:|---:|
| Detailed | 10.0 | 24.9 | 47.0 | 3.640 | 1.799 → 1.473 | +0.789 |
| Layers | — | 40.1 | 20.2 | 3.224 | 1.761 → 1.433 | −1.631 |
| Feature | 1.1 | 25.5 | 29.6 | 2.554 | 1.774 → 1.444 | −0.118 |

The detailed 90 s value reproduces the [shared tracer](evidence/ef.0/reference/tracer.csv). Horizontal mixing put material on the far side almost immediately. Direction recovered the order of arrival and much of the rise timing, but the simulated return was too fast. At 120 s the top still contained 1.935 units versus 0.951 detailed. The mean thermal decay conceals this vertical error. Feature agreed in velocity hemisphere at 78.9% of moving probes with a sampled peak of 0.370 versus 0.171 m/s.

### Connected pair

Two 3 × 2.5 × 2 m rooms start at equilibrium. Heat in A runs from 5 to 85 s. The same injection begins at 20 s. The 2 m tall connection opens to 1 m at 35 s, narrows to 0.5 m at 55 s, seals at 70 s and reopens at 100 s. [Integrated exchanges](evidence/ef.2e/local/exchange.csv) and [scores](evidence/ef.2e/local/quality.csv) include all 1,800 steps.

| Model | B / lower B arrival s | Gross volume each way m³ | Net heat J | Tracer A→B / B→A | Net tracer | Cutoff contrast K |
|---|---:|---:|---:|---:|---:|---:|
| Tuned | 41.3 / 76.4 | 10.182 | 43,594 | 6.141 / 1.050 | 5.092 | +0.660 |
| Floor | 37.1 / 48.6 | 14.447 | 43,689 | 6.852 / 1.854 | 4.998 | −1.638 |
| Layers | 38.5 / 40.0 | 14.888 | 41,864 | 7.014 / 2.391 | 4.623 | −2.770 |
| Feature | 37.8 / 42.5 | 14.153 | 43,607 | 7.161 / 2.191 | 4.971 | −0.217 |
| Hybrid | 37.8 / 40.8 | 14.153 | 43,607 | 7.161 / 2.191 | 4.971 | −0.217 |

Tuned agrees with the historical exact arrival and integrated transport figures to displayed precision. The original and reversal hashes match EF.2D. Each model checks paired volume, sealed transfer, material and energy including sources on each step. The original largest instantaneous net imbalance was below 1e−15 m³/s. Heat and tracer ledger discrepancies stayed below 1e−6 J and 1e−10 units in the quality runs. Numerical divergence is applicable to the grids only. Zero in a simplified divergence column means no solve.

The near match in net heat came from different exchanges. Feature sent 59,247 J, returned 16,908 J and conducted another 1,268 J net. Tuned sent 47,891 J, returned 8,431 J and conducted 4,135 J. At 71 and 90 s B held 3.222 units in Tuned and 2.609 in Feature with no door flow. Their lower inventories still increased, from 0.074 to 0.244 and 0.791 to 0.897 respectively. At 101 s upper flow resumed at 0.068 and 0.083 m³/s. The simplified opening supplies material as low as 1 m, directly overlapping the lower half below 1.25 m. More vertical subdivisions alone cannot repair the assumed inflow profile, residence time or lost lateral history.

### Frozen generalization and stress tests

[All scores](evidence/ef.2e/quality.csv) · [One-second histories](evidence/ef.2e/trace.csv). Each held-out variation changes just one input. No calibration search. Width changes apply on the first scheduled tick. On reversal the heater moves to B, with rapid door edits. The stress trace and the four unseen comparisons are separate.

| Input | Detailed lower s | Layers lower s | Feature lower s | Feature maximum room mean error K | Maximum room / upper tracer error | Feature NPC onset minus detailed s |
|---|---:|---:|---:|---:|---:|---:|
| Original | 76.4 | 40.0 | 42.5 | 0.204 | 0.613 / 3.378 | −33.8 |
| Weaker 600 W | 111.7 | 41.6 | 46.2 | 0.147 | 0.571 / 3.453 | −10.8 |
| Source x = 2 m | 69.7 | 40.0 | 40.1 | 0.082 | 1.138 / 3.307 | −41.7 |
| Ceilings 3 m | 51.0 | 38.9 | 41.4 | 0.181 | 0.513 / 3.389 | −1.7 |
| Door edits +10 s | 58.4 | 49.4 | 49.9 | 0.209 | 1.000 / 3.414 | −18.6 |
| Reversal | 46.7 | 30.4 | 33.8 | 0.182 | 0.478 / 3.381 | −7.0 |

Moving the source changed Feature's ceiling velocity at 35 s from +0.591 to −0.591 m/s. Detailed motion also turned left (−0.161). Layers could not distinguish the two lateral arrangements. The establishment test assumes a clockwise roll and cannot date a reversed roll. During heater reversal the detailed upper flow switched at 68.3 s, Layers at 61.1 and Feature at 57.1. Feature missed the sign on 110 of 1,098 significant ticks. The weak case exposed the largest lower arrival error, 65.5 s. No source movement, door flag or stable section weight reliably bounds these errors. A consumer needing arrival or dose should request detail before injection or opening. Waiting until a coarse alarm loses the earlier history.

## Consumer consequences

The [predeclared tests](EF.2E-plan.md) remain separate. A pass for the reference against itself is a consistency control. Sixteen fixed 3D probes compare local samples. The direction statistic is a positive dot product where detailed speed exceeds 0.01 m/s. It tolerates nearly 90° error. Feature scored 94.4% on the original, with peak probe speed 0.393 versus 0.193 m/s. Its temperature, concentration and velocity mean absolute errors were 0.515 K, 0.155 units/m³ and 0.068 m/s.

| Original | NPC false positives / misses | Avoid onset s | Object dose K·s | Peak K | Above 2 K s | Trigger s | Path length / RMS error m |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tuned | 0 / 0 | 105.9 | 683.2 | 5.70 | 151.1 | 29.0 | 8.02 / 0 |
| Floor | 0 / 30 | 108.9 | 510.6 | 4.44 | 133.5 | 46.6 | — |
| Layers | 0 / 57 | 111.6 | 448.8 | 4.08 | 115.4 | 64.7 | — |
| Feature | 338 / 0 | 72.1 | 577.7 | 4.80 | 140.4 | 39.7 | 27.98 / 3.50 |
| Hybrid | 45 / 0 | 101.4 | 577.7 | 4.80 | 140.4 | 39.7 | 19.16 / 2.10 |

The NPC avoids at 0.1 units/m³ at (4.65, 0.6, 1) m. There were 742 positive ticks. Floor passed here and at weaker heat, then missed 182 ticks with delayed edits. Layers passed reversal, weaker and taller. Feature passed only taller. Hybrid missed the 3 s onset gate despite 97.5% overall agreement. The object at (2.16, 2.12, 1) requires all four exposure tests. No simplified result qualified.

A passive point starts above the source at 20 s, Euler at 0.1 s. The [initial wall screen](evidence/ef.2e/screen.csv) exposed clamped grid samples pushing into walls. A common normal taper over the last 0.125 m was frozen before unseen evaluation. The detailed original had seven raw attempted crossings along the new path and zero after taper before rejection. Feature and Hybrid had zero of both. Detailed and Feature reached the ceiling band at 25.3 and 24.9 s, but integrated path exposure differed sharply (413.5 vs 337.2 K·s, 165.3 vs 49.9 concentration·s). A convincing pathline or early ceiling match is insufficient.

| Representation | Regional state | NPC awareness | Thermal exposure | Visual point | Smoke transport | Coupled physics |
|---|---|---|---|---|---|---|
| Detailed | Reference | Reference | Reference | Wall rule required | Reference | Supported on tested grids |
| Floor | Mean only | Restricted | Failed | Unavailable | Failed | Unsupported |
| Layers | Mean only | Restricted | Failed | Unavailable | Failed | Unsupported |
| Feature | Mean only | Taller only | Failed | Failed | Failed | Unsupported |
| Factorized knots | Derived samples | Not tested separately | Not tested separately | Not tested separately | No authority | Unsupported |
| Hybrid | Mean only | Failed | Failed in A | Failed | Failed | One-way boundary only |

All cheap models failed the full regional requirement including upper inventory. Mean-only suitability is a narrower finding under the same 0.5 K component threshold. No new composite success criterion was added.

## How much work is avoidable?

Windows, Ryzen 7 7800X3D, .NET 11.0.1 workstation GC, scalar CPU, unpaced. Three fresh default processes with rotated ordering and one independent tiering/PGO-off confirmation per phase. Patch timings were collected separately after selection. Elapsed stopwatch time includes runtime effects. No parallel overlap, Godot frame deadline, sustained GC or CPU utilization claim. A 5% advantage in every worker is the bar for a firm speed finding. Marginal medians below. Raw default [0](evidence/ef.2e/default0/demand.csv), [1](evidence/ef.2e/default1/demand.csv), [2](evidence/ef.2e/default2/demand.csv) and [confirmation](evidence/ef.2e/pinned/demand.csv) remain separate. The diagnostic processes, audits and offline HTML rendering are outside operational timings.

### Advancement alone

[Worker results](evidence/ef.2e/cost-summary.csv), 180 simulated seconds after a separate 500-step warmup. Construction is separate. Edited steps and p95 are included in advancement.

| Model | Median ms (default range) | PGO/tiering off ms | µs per simulated s | Step p95 µs | Four edit ticks µs | Setup µs / allocated B | Numerical arrays B |
|---|---:|---:|---:|---:|---:|---:|---:|
| Tuned | 341.37 (338.70–355.71) | 306.81 | 1,897 | 244.3 | 3,902 | 104.9 / 495,248 | 493,824 |
| Floor | 0.188 (0.180–0.295) | 0.160 | 1.04 | 0.1 | 0.4 | 0.3 / 344 | 64 |
| Layers | 4.86 (4.76–5.07) | 1.08 | 27.0 | 2.9 | 11.0 | 0.4 / 1,152 | 640 |
| Feature | 4.46 (4.27–4.46) | 1.08 | 24.8 | 2.7 | 10.1 | 0.1 / 1,152 | 640 |
| Hybrid | 244.43 (240.50–277.81) | 144.18 | 1,358 | 210.0 | 1,447 | 109.5 / 224,720 | 223,360 |

Array payload includes numerical scratch and tables, excludes object headers, scalar fields, references and alignment. Setup allocations include those objects and any temporary construction traffic. Live totals and peak process memory cannot be inferred by subtracting these columns. Zero measured step allocation in the median. Tiny readings approach timer resolution. All records are visited every tick. Floor has four donor slots. Layers has eight independent bands stored in 16 slots for a matched ablation. Feature has 16, Hybrid adds 960 and Tuned uses 1,920. The two sectional methods made 41,750 link transfers each. Tuned needed 43,529 pressure iterations, the patch 36,389. Active in the file denotes 1,750 ticks starting with heating. No sleep policy.

Feature removed 336.9 ms and 493,184 array bytes relative to Tuned on this trace. Floor was cheaper still for room means. Neither saving carries the complete detailed contract. [Channel diagnostics](evidence/ef.2e/channels.csv), five repeats, gave 0.228 ms for maintaining movement on fixed heated donors and 2.900 ms for advancing heat with movement. Adding one, four and eight passive channels gave 3.534, 4.807 and 6.657 ms. Each channel adds 256 B including scratch and preserves ten units. The first cost about 22% over heat alone here versus the historical 2.6–3.1% in [EF.0](EF.0.md), where the pressure solve dominated. Fixed donor maintenance is an isolated diagnostic with one 5.90 ms outlier.

### Complete active interval and crossover

[Demand summary with component times and all workers](evidence/ef.2e/demand-summary.csv). Each row advances independently to 40 s outside timing. The next 100 steps include advancement, immutable publication at 1 Hz when requested, one translated lattice lookup and exact bounds check per batch, point evaluation and checksum. Ten batches per positive column. Zero demand still advances the state. Units are **ms per 10 simulated seconds**. Values reflect the actual tiering progression and may be nonmonotonic.

| Mode | 0 | 1 | 100 | 1,000 | 10,000 | 100,000 |
|---|---:|---:|---:|---:|---:|---:|
| Tuned | 17.631 | 19.032 | 18.993 | 23.507 | 20.691 | 45.374 |
| Floor | 0.011 | 0.026 | 0.058 | 0.310 | 2.248 | 9.534 |
| Layers | 0.256 | 0.266 | 0.300 | 0.552 | 2.445 | 9.624 |
| Feature direct | 0.252 | 0.262 | 0.402 | 1.602 | 12.625 | 36.722 |
| Virtual | 0.249 | 0.273 | 1.905 | 13.584 | 92.882 | 352.989 |
| Baked | 0.253 | 3.768 | 3.032 | 3.202 | 5.538 | 28.476 |
| Cached | 0.255 | 0.277 | 1.893 | 13.190 | 23.962 | 10.245 |
| Hybrid | 9.694 | 11.355 | 10.859 | 19.804 | 19.294 | 52.881 |

Only Virtual, Baked and Cached promise equivalent reconstruction. The first evaluates eight knots per read. Baked fills 1,920 once per publication. Cached stores the first min(demand, 2,048) results and uses the known cyclic ordering within that batch. There is no general coordinate hash. Old entries are overwritten before reuse. [Direct verification](evidence/ef.2e/knots.csv) compared every virtual and baked result at 20,480 points, guarded an older snapshot and checked the effect of changing interpolation. All three demand checksums agreed. Against direct continuous Feature at 50 s, knot interpolation changed observations by mean 0.049 K, 0.0137 units/m³ and 0.0104 m/s.

* **Low demand** favors direct computation. At 100, Virtual beats Baked in every worker. At 1,000 and 10,000 the table beats both other matched methods in every worker. The observed first crossover is bracketed by 100 and 1,000. A calculated confirmation estimate using the 1,000-read components is about 268 reads per batch, from (916.7 − 1.4) µs extra preparation divided by 0.3412 µs saved per observation and ten batches. No intermediate demand was timed.
* **Heavy repetition** changes the result between 10,000 and 100,000. At the largest demand Cached performs 163,840 knot evaluations versus 8 million Virtual and 19,200 Baked. It avoids repeated interpolation too. Its default range is 10.23–12.08 ms versus 27.78–30.31 for Baked. The drop from its own 10,000 case is absent with tiering disabled (8.09 → 9.99 ms). Do not project this result onto unique positions.
* **Different contracts** change rankings. Native continuous Feature versus Baked at 100,000 favors Baked under defaults but reverses under confirmation (44.18 vs 49.71 ms). Hybrid exceeds Tuned at high demand by default and reverses under confirmation. Neither supports an unqualified speed claim. For accurate exposure keep the detailed path regardless of demand.

| At 100k per batch | Published array B | Extra cache B | Ten publications µs | Timed allocation B | Evaluation ns/read | Median of worst tick ms |
|---|---:|---:|---:|---:|---:|---:|
| Tuned | 38,400 | 0 | 228.5 | 385,440 | 27.2 | 2.96 |
| Feature | 320 | 0 | 1.1 | 4,640 | 36.7 | 3.69 |
| Virtual | 320 | 0 | 3.4 | 4,640 | 352.9 | 36.60 |
| Baked | 38,400 | 0 | 1,076.1 | 390,080 | 27.2 | 2.88 |
| Cached | 320 | 40,960 | 0.8 | 4,640 | 10.2 | 1.10 |
| Hybrid | 19,520 | 0 | 315.6 | 196,880 | 43.1 | 6.43 |

Cache allocation belongs to setup (42,592 B overall). Baked also creates the short-lived 320 B input table each time. Snapshots contain five floats per slot, plus fixed metadata and analytical coefficients where needed. Floor and Layers publish expanded 16-entry scalars with unavailable velocity, costing 4,640 allocated bytes across ten publications. The shared deterministic point inputs are outside the measurement. Only one latest snapshot is required. Additional history costs additional backing. Timed work includes translation, discovery and consumption. Do not add diagnostic figures to these totals.

[Separate access tests](evidence/ef.2e/queries.csv) cover published native entries, stationary, coherent, shuffled, per-point rediscovery, batched and aggregate reads. Feature took 6.68 / 7.36 / 7.40 ms for 65,536 stationary / ordered / shuffled point evaluations, 22.60 ms with discovery each time and 7.40 ms through the batch buffer. Reading a native scalar slot skips reconstruction. An alternating room aggregate scan for 512 requests took 12,237 µs Tuned, 58 Floor, 100 Layers, 97 Feature and [859 Hybrid](evidence/ef.2e/local/localPoints.csv). These single-process paths include early JIT effects, especially the first grid reads. No replicated microbenchmark win is inferred.

[Post-solve sparse control](evidence/ef.2e/sparse.csv) uses 240 samples at 0.5 m, 4,800 B versus 38,400 B. At 50, 85 and 120 s sampling the existing detailed snapshot cost 15.7, 12.1 and 9.9 µs. Mean errors ranged over 0.058–0.093 K, 0.040–0.059 units/m³ and 0.0092–0.0110 m/s. This still pays the complete grid solve and intermediate publication. It has no conservative flux contract.

## Clock and storage independence

[Cadence diagnostic](evidence/ef.2e/cadence.csv). Same physical inputs, 0.05 / 0.10 / 0.20 s, one process. Errors are maximum deviations from each model's own 0.05 s run at common times. Thermal error covers A mean and vertical contrast. Smoke error covers B total and lower inventories.

| Trace | µs per simulated second in step order | Lower B arrival s | Thermal / smoke error at 0.20 s |
|---|---|---|---|
| Original Tuned | 3,232 / 1,689 / 965 | 76.25 / 76.4 / 76.6 | 0.030 K / 0.067 |
| Original Feature | 9.72 / 4.79 / 2.39 | 42.5 / 42.5 / 42.6 | 0.017 K / 0.019 |
| Reversal Tuned | 3,271 / 1,868 / 1,066 | 46.6 / 46.7 / 47.0 | 0.016 K / 0.073 |
| Reversal Feature | 9.91 / 4.87 / 2.44 | 33.75 / 33.8 / 33.8 | 0.013 K / 0.014 |
| Impulse Tuned | 3,179 / 1,794 / 1,053 | 45.1 / 45.2 / 45.6 | 0.030 K / 0.062 |

Feature has no independent momentum impulse. Its impulse rows are forcing-only controls, unsuitable for disturbance fidelity. At 0.2 s some reversal edits were delayed 0.1 s by clock quantization. The hotter source switch and reversal remain separate from numerical convergence. Finer temporal sampling did little to correct Feature's early arrival.

On the short 0.125 m trace Warm completed 12 s in 511.05 and 210.71 ms with 785 and 435 cycles respectively. The 0.2 s trial stopped after 15 steps at 3 s on momentum stability. Its prefix is excluded from complete comparisons. Even the stable short trial barely transported tracer to B. Feature sees the same short inputs, unchanged 16 slots, no fine grid. There is no claim of independent clocks across pressure-coupled rooms.

## Where detail helped and what was lost

**One fixed hybrid.** The early downstream arrival motivated refining the receiving room from the beginning. [Patch](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Features/Patch.cs) initializes 3 × 2.5 × 2 m of air at rest. The driver imposes equal opposite west-face velocities on the two half-openings and supplies gross scalar budgets plus signed conduction. Pressure correction leaves imposed normals fixed. Internal advection runs before withdrawal. Return first debits the outgoing cells, then proportionally debits remaining B inventory for any shortfall. Add incoming scalar to inlet cells. In total, 0.397 tracer units and zero heat required nonlocal withdrawal. This explicit reservoir approximation undermines spatial fidelity. B's local distribution replaces the driver's B observations. The driver alone owns the totals and receives no feedback. No reference calculation is used in operation.

[Interface diagnostic](evidence/ef.2e/local/interface.csv) measured 81.8 µs block setup and 1.054 ms cumulative interface work within advancement. It reuses padded faces and the driver's exchange record with no extra interface array. Full cell-centre time averages in A were unchanged at 0.618 K, 0.232 units/m³ and 0.081 m/s error. Inside B these improved from 0.313 to 0.133 K, 0.105 to 0.057 units/m³ and 0.038 to 0.0073 m/s. Across the open seam the mean absolute jump in sampled normal speed rose from 0.000008 to 0.0181 m/s versus detailed 0.0088. Temperature jumps were 1.501, 1.047 and 0.395 K respectively. These are sample discontinuities, distinct from paired integrated flux. The fixed patch saved 28.4% median advancement relative to Tuned but did not meet a new consumer contract. Keep it as a diagnostic. Do not expand it.

**One transition.** At 50 s [condense and expand](evidence/ef.2e/transition.csv) detailed heat and mass through four row groups per room (2, 3, 3, 2 rows). The 128 B intermediate preserves per-band totals. Expansion sets each band uniform. The live grid, momentum, pressure, sources and topology remain allocated. This isolates scalar loss and establishes no whole-solver eviction saving. First compression and expansion cost 48.2 and 19.4 µs. The 16-pass means were 507.7 and 8.0 µs, including a large compression timing excursion. No steady-state cost claim.

After 16 immediate round trips heat drift was under 4e−10 J and mass drift under 4e−14 units. The first pass already lost local deviations up to 10.41 K and 1.894 units/m³. Subsequent motion spread the error. At 60 s contrast differed by −1.11 K. At 120 s peak smoke error remained 0.366 units/m³. The reconstruction never satisfied both 0.5 K and 0.1 units/m³ at every cell for ten consecutive steps within 70 s. Preserve fine scalar residuals or the original distribution for exact reconstruction. Future behavioral initialization also needs vertical and lateral history, velocity and pressure history or a validated restart, source and edit epochs, geometry, elapsed time and any wall or reservoir accounts. This was irreversible conservative aggregation with approximate expansion.

**Extent and activity.** [Matched world](evidence/ef.2e/world.csv) translated one pair into an 8 m lattice key. Increasing the root from 64 m to 1,048,576 m kept 493,824 array bytes, 500 advances, 11,868 iterations, 50 publications, 25,600 reads, hash AA769BEA6F278C44 and identical checksums. Simulation took 81.33 and 81.88 ms. Adding 128 then 4,096 inactive keys increased cumulative registry construction allocation from 456 B to 27,088 and 1,224,272 B. These are key placeholders with no solver or per-tick evaluation. Fifty lookups cost 2.0–3.5 µs across the large-root cases. Four additional co-located simplified drivers increased advances to 2,500, publications to 250 and numerical backing to 496,384 B. Only the detailed view served the matched reads. No dense background, overlap arbitration, long-term sleep or large-world throughput result follows.

## Architecture and next decision

| Concept | Smallest useful shared responsibility | Remains local |
|---|---|---|
| Spatial volume | Stable identity, coordinates, half-open bounds and discovery | Internal cells, bands, patches and support |
| Channel | Units, coverage, ownership and validity | Encoding, resolution and numerical state |
| Representation | Declare available fidelity, cost and invalidation | Factorization, tables, caches and retained residuals |
| Simulation | Expose time and state version | Advancement, activity decisions and compatible coupled clocks |
| Connection | Identify changed geometry and shared open support | Face discretization, grouping and correction |
| Observation | Prepared immutable reads, freshness and unavailable results | Interpolation, query thresholds and consumer decisions |
| Interaction | Explicit direction, conserved ledger and paired ownership where required | Pressure solve, transfer law and acceptable approximation |

Several views can occupy the same bounds. Detailed airflow, analytical temperature, layered smoke, aggregate water, factorized wind and gameplay state could each have different ownership. The tests demonstrate joint addressing and alternative views, with shared scalar transfers only where the movement contract agrees. A volume match grants no permission to combine incompatible velocities, duplicate inventory or use point observations as conservative faces. Water, forcing superposition and general multichannel arbitration remain untested. Keep the numerical and analytical specialists independent. No universal provider, selector or production migration is justified.

**Smallest proposed EF.2F** would keep one authority intact and replay a changing demand trace across the equivalent virtual, cached and baked views, including nonrepeating points, publication expiry, memory caps and a decision deadline. Compare with fixed choices and charge all transitions. Defer destructive condensation and numerical sleeping until restart and global error are bounded. [Future sequence](../PROJECT_MEMORY/FUTURE_RESEARCH.md#environmentalfoundation). Stop here.

## Verification and provenance

Plan b8f353b, initial screen aa7c2eb, common wall treatment 4f956f0, base evaluation and patch choice bed2027, measured implementation 6b4b033, archived verification and dashboard c2e31d0. The first patch diagnostic indexed only the background array during direct reads. Corrected before final timings. Initial and final non-patch quality CSVs matched. No parameter refit. The EF.2D historical verifier, Release solution and experiment builds, ordinary verification (176/176 groups, public profiles, Next proof, concurrency and samples) and EF.2E verifier passed. The latter checks 25 distinct cases, repeated original records, 24 clock trials including the expected rejected step, conservation, world controls, transitions and 192 complete demand workloads. The self-contained comparison was rendered locally in Edge. No changes to runtime projects or historical evidence. Local commits only.
