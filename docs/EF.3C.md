# EF.3C · Stable movement-field reuse and prepared transport

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

[Compare workloads interactively](evidence/ef.3c/visual.html) · [Frozen plan](EF.3C-plan.md) · [Reproduction and CSV definitions](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.MovementReuse/README.md) · [Numerical audit](evidence/ef.3c/quality.csv) · [Worker medians](evidence/ef.3c/summary.csv) · [Gain tests](evidence/ef.3c/comparisons.csv)

**Keep guarded movement reuse for the tested passive model.** Across three ordinary workers, the 32-room replay fell from 180–191 ms to 43–44 ms, then to 38–40 ms with prepared transfer weights. All 2,020 post-formation updates transported tracer and none needed another projection. About 808 m³ crossed the inlet. Prepared weights retained the same measured answers as movement reuse alone.

**Exactness has a narrower scope.** An initialized uniform fixed point remained exactly equal to full calculation. Flow settled from rest had small continuing changes. Freezing it met the numerical limits over the tested windows. In heated circulation, an ungated freeze caused a 10.05 K local error despite balanced ledgers. Keep feedback-driven airflow active.

## What was compared

The project links the unchanged [EF.3B](EF.3B.md) grid, pressure solver, transport and historical replay, plus the [EF.3A](EF.3A.md) nonlinear two-room solver. The experiments run outside the maintained solution. No playable-world change. Ordinary cases use 0.5 m cells, dt 0.2 s, drag 1/s, one connected pressure calculation and simultaneous passive donor transfers. The new Full driver reproduced the historical five chains at every tick for pressure, velocity, concentration and input/output. The historical executable remains separately runnable.

| Arm | What survives a tick | Disposition |
|---|---|---|
| Full / R1 | Pressure warm start. All projections performed | Reference |
| Fixed | Refresh every 16 updates and on driver changes | Reject after disturbances |
| Convergence | Four small updates, then hold until structural change | Reject for missed forcing |
| Dependency | Reproject on inputs changing, immediately hold again | Reject during relaxation |
| Combined / R2 | Retain pressure and normals after four consecutive full steps with max normal change ≤1e−10 m/s and valid dependencies | Bounded passive candidate |
| Flux / R3 | R2 plus signed face volume per tick | No qualifying gain over R2 |
| Weights / R4 | R2 plus donor, receiver, fraction and crossing flag per moving face | Optional stable transport candidate |
| Shared use / R5 | Apply one R3 or R4 plan to independent passive channels | Demonstrated with four and eight channels |

R0 cold pressure starts were outside this comparison. R5 is an application of the same preparation. The experiment includes every constituent update and its ownership costs. The plan is rebuilt on the first retained tick after reconvergence. While reconverging, channels use the original full transfer. No threshold removes small nonzero fluxes. A different dt, geometry, channel law, capacity or feedback path would require fresh compatibility checks.

## A · Complete cost and independent scaling

Warmed median wall ms per complete replay. Each row includes setup and 128 formation steps. Worker order is default0, default1, default2. The pinned worker disables tiering and PGO.

| Rooms | Transport steps | Full ms | Combined ms | Ordinary saving | Pinned full → combined ms |
|---:|---:|---:|---:|---:|---:|
| 2 | 220 | 1.49 / 1.54 / 1.49 | .77 / .79 / .77 | 48–49% | 1.62 → .88 |
| 4 | 340 | 4.88 / 5.07 / 4.87 | 1.97 / 2.07 / 1.98 | 59–60% | 5.16 → 2.24 |
| 8 | 580 | 14.50 / 15.06 / 14.57 | 4.94 / 5.09 / 4.92 | 66% | 15.56 → 5.70 |
| 16 | 1,060 | 49.18 / 50.54 / 50.08 | 13.74 / 14.34 / 13.85 | 72% | 53.98 → 16.45 |
| 32 | 2,020 | 180.38 / 184.11 / 190.78 | 43.17 / 43.19 / 44.34 | 76–77% | 195.15 → 52.15 |
| 16 | 600 | 30.41 / 30.90 / 32.11 | 10.47 / 10.63 / 10.92 | 66% | 38.38 → 12.59 |
| 32 | 600 | 63.15 / 64.46 / 65.98 | 22.44 / 22.68 / 23.65 | 64–65% | 70.72 → 26.86 |

At equal duration, doubling 16 to 32 rooms cost 2.14× for Combined in worker 0. Both transport windows last 120 s after formation. This deliberately truncates the longer pulse before its 128 s mean, so use the original lengths for delivery analysis. The historical 32-room control measured 181.36 / 184.13 / 184.92 ms in this campaign.

**Worker 0 normalization.** Complete medians divide by all simulated updates. The final column divides separately instrumented post-formation time by gross inlet volume. Each pair reads Full → Combined.

| Rooms | µs/update | ms/s simulated | µs/room/update | ns/cell/update | Post µs/m³ |
|---:|---:|---:|---:|---:|---:|
| 2 | 4.28 → 2.22 | .021 → .011 | 2.14 → 1.11 | 33.48 → 17.36 | 10.67 → 2.49 |
| 4 | 10.43 → 4.21 | .052 → .021 | 2.61 → 1.05 | 40.75 → 16.43 | 25.39 → 4.65 |
| 8 | 20.48 → 6.98 | .102 → .035 | 2.56 → .87 | 39.99 → 13.64 | 50.10 → 9.19 |
| 16 | 41.40 → 11.56 | .207 → .058 | 2.59 → .72 | 40.43 → 11.29 | 101.44 → 18.37 |
| 32 | 83.98 → 20.10 | .420 → .100 | 2.62 → .63 | 41.01 → 9.81 | 204.85 → 35.66 |

The full 32-room replay cost 223.25 → 53.43 µs per post-formation m³ including startup. All cuts carry the same throughput. Counting that volume once exposes extra work along the path. At equal duration the Combined per-cell cost was 14.05 versus 15.05 ns for 16 and 32 rooms. The falling original per-cell column partly reflects amortizing formation over more ticks.

[Independent phase sample](evidence/ef.3c/default0/phases.csv) for 32 rooms gave 126.99 ms of projection and 38.40 ms of transfer in Full. Combined took 13.86 ms forming and 28.64 ms transferring. The transfer phase itself changed even with the same donor code. The cause was not isolated. The old 3.25× illustration assumed all other costs remained fixed and combined separate passes. Use observed complete ratios, 4.18–4.30× here. Post-formation p99 fell from 107.3 to 18.2 µs in worker 0. Fixed achieved 51.42 ms but still hit 98.3 µs p99 on periodic refresh.

## B · Validity and invalidation

The [event record](evidence/ef.3c/events.csv) separates changes to the connected calculation from reader and passive-source activity. Each structural revision discards old transfer addresses. Every physical driver change wakes the whole connected solution before advancing material. The fixture compares driver values directly, with fixed dt, spacing, fluid law and coefficients.

| Workload | Driver changes | Combined skips / steps | Longest hold | Full → Combined ms, worker 0 |
|---|---:|---:|---:|---:|
| Partial closure, moving aperture, closure, reversal, reopening | 5 | 518 / 880 | 155 | 16.43 → 12.27 |
| External pressure, outlet change, reverse and restore | 4 | 490 / 950 | 129 | 11.40 → 7.82 |
| Controlled inlet speed | 4 | 540 / 550 | 265 | 7.32 → 2.85 |
| Fan start, stop and one-tick local impulse | 4 | 337 / 680 | 120 | 18.05 → 12.42 |
| Pressure changes every three ticks | 113 | 3 / 340 | 3 | 15.36 → 15.35 |
| Passive injection, second tracer, view, overlay and retirement | 0 | 480 / 480 | 480 | 7.36 → 3.24 |

The moving obstruction relocates a single opening across a four-face slot. No solid displaces stored material. For uniform inlet velocity v the discrete pressure drive is length × (v + (v − previous v)/dt). Two speed changes each require a transition and a holding pressure. Peak inlet error was 3.08 × 10⁻¹¹ m/s or less. A general mixed-boundary solver was outside scope. The reader holds 5,248 B of copied velocities, checks the copy on retirement and computes a peak overlay. No graphics subsystem is involved.

* Fixed missed relaxation between refreshes. Peak velocity error reached 0.470 m/s on doors. Its steady 32-room control paid for 126 projection refreshes that Combined avoided.
* Dependency responded to every driver event, yet froze the pressure-change replay up to 0.784 m/s away from Full. Inertia continued after the input stopped changing.
* Convergence ignored four pressure changes and reached 1.00 m/s error. The slow ramp missed 799 changes and accumulated 0.00158 m³ error. Structural rebinding alone was insufficient.
* Combined missed zero changes. The churn case barely reused anything. Its ordinary time change ranged from 0.1% faster to 0.4% slower. No qualifying gain.

**Limits of a steady test.** With an exactly initialized 0.5 m/s plug and matching linear pressure, the discrete predictor returns the same velocity. The 500-step control was exact. Starting from rest leaves a small drag transient. In the uniform ideal recurrence, remaining speed error contracts by 1/1.2 each full step. Freezing an early solution can preserve a persistent bias, allowing cumulative transfer error to grow. The 32-room hold differed by 5.90 × 10⁻⁸ m³. A separate 10,000-step four-room hold differed by 2.94 × 10⁻⁷ m³ over 4,000 m³. Require an error budget or renewed validation before extrapolating to indefinite operation.

Across all 19 linear fixtures Combined stayed below 2.85 × 10⁻¹⁰ m/s velocity, 1.17 × 10⁻⁹ pressure, 1.06 × 10⁻¹⁰ concentration, 2.64 × 10⁻¹⁰ m³ stock and 1.90 × 10⁻⁹ m³ input or delivery error. No threshold tick changed. The peak ledger discrepancy was below 5.01 × 10⁻¹³ m³. [Individual channel balances](evidence/ef.3c/channels.csv). The existing EF.3B numerical diffusion remains.

## C · Does preparation pay?

Complete median ms, worker 0. Incremental savings compare Weights against Combined across ordinary workers.

| Fixture | Full | Combined | Flux | Weights | Additional saving | Weight capacity B |
|---|---:|---:|---:|---:|---:|---:|
| 8 rooms, 1 channel | 14.50 | 4.94 | 5.04 | 4.61 | 6.3–6.8% | 31,104 |
| 8 rooms, 4 channels | 20.82 | 11.00 | 11.26 | 9.80 | 9.1–10.9% | 31,104 |
| 8 rooms, 8 channels | 28.46 | 18.81 | 19.65 | 17.60 | 6.4–14.0% | 31,104 |
| 32 rooms, 1 channel | 180.38 | 43.17 | 43.97 | 38.27 | 10.5–11.3% | 123,264 |
| Doors, 4 channels | 16.43 | 12.27 | 12.39 | 11.82 | 3.7–5.4%, inconclusive | 15,264 |

The stable rows all passed the incremental timing screen including the pinned control. Flux alone never passed it against Combined. The directed plan changes donor selection, data layout and arithmetic together. The gain cannot be assigned to multiplication removal alone. Comparing the final configuration directly with Full gives a 78.8–79.2% reduction at 32 rooms. More channels shift cost toward transport.

R3 and R4 exactly matched R2's observed fields, stock, delivery and timing of arrival in every fixture. Here weights depend only on geometry, normals, dt and equal cell capacity. The grid has exactly representable power-of-two cell volumes. Do not assume exact equivalence for nonlinear limiters, changing density, reactions or heterogeneous cells.

One 32-room plan served 2,020 ticks. Its preparation interval totalled 56.8 µs including per-step clock overhead versus 36.6 µs with no build in Combined. Numeric backing rose from 365,488 to 488,752 B and complete allocation from 748,152 to 871,440 B. Flux used 41,088 extra payload bytes. Doors rebuilt six times over 518 retained updates. Churn spent one preparation on three uses. Its Weights median varied from 15.39 to 19.95 ms across workers, failing the spread test. The experiment does not establish a general break-even duration.

## D · Nonlinear and thermal controls

[EF.3A feedback audit](evidence/ef.3c/feedback.csv). Full runs the original nonlinear predictor and pressure groups. Certified skips only proven rest and resumes full calculation on the first impulse or thermal source, including subsequent cooling. Stale deliberately retains the tick-31 solution while transfers and sources continue.

| Two-room scene | Certified skips / 220 | Full → Certified ms, worker 0 | Stale peak speed error m/s | Stale peak heat-field error K |
|---|---:|---:|---:|---:|
| Still air with passive smoke | 219 | 17.06 → 6.44 | 0 | 0 |
| Local momentum impulse | 29 | 31.47 → 30.10 | .108 | 0 |
| Thermal circulation | 29 | 48.25 → 47.09 | .414 | 10.05 |

Certified reproduced all checked values exactly. Only still air passed the gain screen. In the thermal case stale gross doorway movement was 0.000049 versus 0.445 m³. A balanced ledger cannot establish correct circulation. This comparison demonstrates safe fallback. Reuse of a nonzero nonlinear equilibrium remains unverified.

## Evidence and decision

Ryzen 7 7800X3D, Windows x64, .NET 11.0.1 workstation GC. [Raw batches](evidence/ef.3c/default0/runtime.csv) and [runtime settings](evidence/ef.3c/default0/host.csv) are archived per process. Three rotated ordinary workers and one pinned worker, 59 jobs each. All 708 warmed batches met 15 ms. The first-use costs of 21.96, 121.64, 104.93 and 21.74 ms cover different jobs. CPU samples have coarse process-clock granularity. Recorded batches included 21 gen0, 17 gen1 and 16 gen2 counts. Collection counts can overlap. No forced collections. The numerical CSVs reproduced byte for byte. A speed gain requires ≥5% median improvement per worker including pinned and ordinary max/min ≤1.15 for each arm. Correctness overrides speed.

**Recommendation.** Carry guarded passive reuse, separate movement and transfer validity, and optional prepared weights into EF.4 design. Preserve global fallback for changed drivers or feedback. EF.3D would require a material remaining connected-domain cost in a representative consumer and a global correctness check. Frequent pressure churn and continuously heated rooms remain useful adversaries. These results alone do not justify extending the optimization series. Stop for review.
