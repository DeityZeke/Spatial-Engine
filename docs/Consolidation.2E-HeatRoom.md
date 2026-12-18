# 2E · Independent HeatRoom reproduction

[Overview](Consolidation.2E.md) · [Fresh report](evidence/consolidation.2e/reference/Report.md) · [Temperature history](evidence/consolidation.2e/reference/History.svg) · [Phase and circulation plots](evidence/consolidation.2e/index.html) · [Player](../scripts/Consolidation2E/README.md) · [Proposed thermal revisit](THERMAL_REVISIT.md)

## What the reference does

[Room](../experiments/HeatRoom/Simulation/Room.cs) uses Next to publish a signed closed shell, reject unknown geometry and compile 1,920 open cells, 5,288 shared faces, 944 wall contacts and the 16-cell heater once. The 16 × 10 × 12 interior at 0.25 m pitch encloses 30 m³. A one-cell ghost ring gives 3,024 slots. No per-tick spatial query or ongoing edit repair. The uniform stencil is a useful independent comparison for a fixed enclosure.

[Flow](../experiments/HeatRoom/Simulation/Flow.cs) stores staggered velocities and cell-centered temperature excess over 20 °C. Upwind momentum, effective viscosity and Boussinesq acceleration predict velocity. A warm-started Neumann solve uses 1.7 relaxation on connected neighbors and a correction threshold of 1e−7, capped at 100 sweeps. Corrected face values carry upwind sensible heat. Equal and opposite diffusion and advective contributions update shared cells. Closed faces admit no mass flux. Each wall face has its own thermal capacity, film exchange and loss to the fixed exterior. The ledger excludes mechanical work. Momentum and heat weights must stay below one and maximum discrete divergence below 1e−5 per second. One explicit transport step occurs per tick. Pressure iterations are internal to that step.

[Experiment](../experiments/HeatRoom/Simulation/Experiment.cs) adjusts delivered heat using previous wall loss and a 600 W/K gain towards 24.3 °C, limited to 12–1,800 W. After all air reaches 21 °C and average lining reaches 23.3 °C the heater trims to 12 W. Require every cell within 0.5 K of 24 °C, range ≤0.9 K and absolute mean drift ≤0.002 K/s continuously for two seconds. Then remove power. Stop when both maxima are within 0.1 K of ambient. These tuned coefficients offer no calibration to a physical room.

The fixed domain eliminates dynamic partitioning, transfer remapping and per-field publication contracts. It adds feedback from heat to velocity, pressure correction and surface storage absent from conduction alone. The three linked simulation sources total 447 lines including the experiment and diagnostics. There is no public general-purpose room owner. The [player](../experiments/HeatRoom/Player/Room.gd) is a separate GDScript recording consumer. No other SpatialLab solver participates.

## Fresh reproduction

Unmodified [original program](../experiments/HeatRoom/Simulation/Program.cs), original [plan](../experiments/HeatRoom/Plan.md), new [5 Hz](evidence/consolidation.2e/reference/ticks-5Hz.csv.gz) and [10 Hz](evidence/consolidation.2e/reference/ticks-10Hz.csv.gz) traces. The first and last columns below use seconds. Primary milestones matched the [original report](../experiments/HeatRoom/Results/Report.md) at its printed precision.

| Primary s | Event | Half-step s where reported |
|---:|---|---:|
| 9.8 | +0.25 K above heater at ceiling | 9.8 |
| 23.2 | Far ceiling | |
| 45.2 | Far floor | |
| 69.6 | Every cell ≥21 °C | |
| 970.8 | Trim | |
| 1100.0 | Start qualifying hold | |
| 1102.0 | End of last powered step | 1102.1 |
| 3461.2 | Mean excess halved | |
| 6016.8 | All air below 21 °C | |
| 14514.2 | Ambient tolerance | 14514.3 |

Cooldown duration was 13,412.2 s for both steps. Hottest cell 35.710 vs 35.748 °C. Stationary control and insulated 5,000 J pulse passed. The heater supplied 406.7870 kJ, including 24 J during the hold. Final air and lining stored 3.5796 and 5.4179 kJ and exterior loss reached 397.7895 kJ. Maximum absolute residual 1.633e−8 J, outgoing weight 0.6613, maximum divergence 1.452e−6 s⁻¹. Shrinking the timestep checks consistency only. Geometry, pressure tolerance and pitch stayed fixed.

The recorded primary run took 12.596 s elapsed and 12.594 s CPU for 72,571 ticks. Setup including the initial history sample took 7.988 ms after 424 ms for controls and warmup. Tick mean 169.44 µs vs the original 167.70 µs as context only. Pressure and stability accounted for 118.39 µs or 69.87%. Cooldown accounts for 67,061 ticks. Initial rise and ceiling spread took 626 and 627 µs per tick versus 162 µs over cooldown. Recording, file output and process sampling have different boundaries from step timing. The reference process reached 45.34 MiB resident and 23.10 MiB sampled managed during the primary run, including preallocated history. Its 2.94 MiB additional managed traffic excludes that preallocation.

## Directional evidence

![Recorded plume and return flow at 18 seconds](evidence/consolidation.2e/player/frame-30.png)

The [fresh recording](evidence/consolidation.2e/reference/replay.json.gz) has 837 snapshots. The decompressed frame sequence matched the original byte for byte through the recorded hold, shutdown and cadence metadata. Runtime and heap metadata differ. The history SVG also matched by SHA-256. Both headless and rendered player checks traversed the same 261 timeline frames with time, power and shape checks. Rendering ran at 59.64 FPS over 4.376 s with a 60 FPS cap, including three captures. Loading took 29.85 ms, peak Godot static storage 67.62 MiB. Compare the [hold](evidence/consolidation.2e/player/frame-158.png) and [cooldown](evidence/consolidation.2e/player/frame-261.png). Arrows are interpolated section projections with a visibility cutoff. Rendering does not execute the solver.

[Independent probes](../scripts/Consolidation2E/Room/Program.cs) link the original classes. The 5 Hz replay reconstructs full-precision feedback up to the recorded trim and uses the recorded switching times. It compares power, mean and maximum air temperature and deposited energy against every exported row at its rounding precision. Only the original reproduction independently runs the thermostat decision. Use face velocities before any display smoothing. The clock includes the control calculation, step and reading. Phase CPU includes extra probes and comparison. The process clock can show zero on short intervals. Single-step maxima and short-phase p99 are exact order statistics with limited predictive value.

## Solver phases

One linked worker below. [All three workers](evidence/consolidation.2e/phases.csv) report temperature limits, maximum divergence, iterations, energy residual and allocations. The [raw traces](evidence/consolidation.2e/room/) include both signs of flux at every tick. Step times in µs. All timed steps allocated zero managed bytes on the current thread in this run. Initialization after warmup, including shell compilation and first reading, took 158–165 µs and allocated 401,704 B across the three observations.

| Phase | Ticks | Mean | Median | p95 | p99 | Max | CPU ms/s | Mean sweeps | Max component m/s |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| ambient | 100 | 74.1 | 73.8 | 77.1 | 80.8 | 83.9 | 0.0 | 1.0 | 0.00000 |
| activate | 1 | 77.3 | 77.3 | 77.3 | 77.3 | 77.3 | 0.0 | 1.0 | 0.00000 |
| rise | 48 | 635.2 | 621.2 | 717.1 | 731.1 | 731.1 | 3.3 | 46.6 | 0.53014 |
| spread | 67 | 639.4 | 656.0 | 743.4 | 943.4 | 943.4 | 3.5 | 46.1 | 0.58035 |
| circulation | 232 | 578.0 | 577.2 | 651.9 | 713.6 | 964.2 | 2.7 | 42.4 | 0.53727 |
| regulated | 4506 | 225.0 | 197.0 | 459.1 | 494.0 | 624.3 | 1.2 | 13.3 | 0.39019 |
| trim | 646 | 330.0 | 329.3 | 344.2 | 349.2 | 442.4 | 1.6 | 22.0 | 0.11625 |
| hold | 10 | 327.8 | 327.0 | 330.9 | 330.9 | 330.9 | 0.0 | 22.0 | 0.02806 |
| shutdown | 1 | 326.4 | 326.4 | 326.4 | 326.4 | 326.4 | 0.0 | 22.0 | 0.02806 |
| early | 11795 | 251.1 | 245.0 | 304.2 | 316.9 | 425.0 | 1.3 | 15.4 | 0.02806 |
| later | 12778 | 190.5 | 195.9 | 221.2 | 224.9 | 272.5 | 1.0 | 10.4 | 0.00471 |
| tail | 29501 | 129.8 | 125.7 | 161.7 | 173.4 | 270.4 | 0.7 | 5.3 | 0.00239 |
| near | 12986 | 109.2 | 104.7 | 139.1 | 150.6 | 205.5 | 0.6 | 3.6 | 0.00049 |

The temperature source enters after momentum. The activation tick therefore still has zero velocity. The prolonged near-equilibrium interval starts when previous mean excess is at most 0.2 K. The solver continues to traverse the fixed grid even there. Pressure iterations account for much of the phase variation. At 5 Hz, the first worker's rise mean implies about 3.18 ms of solver work per simulated second, or 0.053 ms amortized per 60 Hz frame. An actual scheduled rise tick costs about 0.64 ms.

## Signed loop

All three runs first met the four-probe condition at **5.0 s**, the fifth successive tick above 1 mm/s. This measures directional motion before warm air reaches the ceiling threshold. The probe means follow the positive loop directions in the [plan](Consolidation.2E-plan.md). Units are m/s. These are area means over selected portions of two planes. For net flow use the full sections.

| Interval | Up above heater | Out at ceiling | Down far wall | Back near floor |
| --- | --- | --- | --- | --- |
| rise | 0.112888 | 0.008544 | 0.003316 | 0.030730 |
| spread | 0.309159 | 0.128040 | 0.026077 | 0.081142 |
| circulation | 0.216743 | 0.129489 | 0.059455 | 0.100910 |
| regulated | 0.104692 | 0.060313 | 0.035777 | 0.056371 |
| hold | 0.023295 | 0.012254 | 0.013606 | 0.015489 |
| shutdown | 0.023297 | 0.012246 | 0.013590 | 0.015480 |
| early | 0.005730 | 0.002762 | 0.004714 | 0.003106 |
| later | 0.001906 | 0.000061 | 0.001571 | 0.000064 |
| near | 0.000193 | 0.000000 | 0.000158 | 0.000000 |
| Independent peaks | 0.336592 | 0.146151 | 0.066547 | 0.109553 |

Motion persists after the last heated tick. The peak ceiling minus floor temperature was 1.63 K. Net signed volume flux over the complete x=2 m section stayed within 1.46e−6 m³/s and over y=1 m within 2.37e−6 m³/s. Each cut plus the surrounding impermeable walls closes a control volume. The online guard uses a common 15 m³ bound plus 1e−12. As an additional check, dividing absolute net flux by each tick’s positive maximum divergence in the exported traces gave maxima of 1.83 m³ or less at x and 3.16 m³ or less at y, inside the respective 15 and 12 m³ control volumes. Both gross directions can be large with a tiny net. The arrows and signed traces provide directional evidence. No separate particle simulation was added.

## Independent room scaling

Three workers, 32 sequential ticks per active room starting cold at 1,800 W. Each room owns independent geometry and flow. One active column skips calls to every other initialized room, whose physical state is stationary ambient. The small history lane stores 15 doubles per reading, preallocated separately. It omits rendered sections, full solver snapshots and export. Descriptive medians without paired duplicates.

| Rooms | Live B | Build traffic B | One active ms/tick | All active ms/tick | All plus history ms/tick |
|---|---:|---:|---:|---:|---:|
| 1 | 312,008 | 401,704 | 0.591 | 0.591 | 0.591 |
| 4 | 1,247,840 | 1,606,072 | 0.590 | 2.361 | 2.368 |
| 16 | 4,997,936 | 6,423,544 | 0.592 | 9.441 | 9.440 |
| 64 | 19,991,600 | 25,693,432 | 0.593 | 37.895 | 37.790 |

64 rooms require 245,760 B for the short reading history alone. At 5 Hz the all-active window costs about 189 ms/s, averaging 3.16 ms per 60 Hz frame with a synchronized spike around 38 ms. Recording differences here are too small for a speed claim. This measures independent rooms. A larger connected pressure system, actively changing walls, arbitrary source placements and externally validated thermal behavior remain untested. [Thermal revisit](THERMAL_REVISIT.md) proposes lower-cost controls with explicit circulation gates.
