# Single convector · room history

One modulating convector heats a closed 4 × 2.5 × 3 m room. The experiment uses a 25 cm air grid with 1,920 cells and a separate lightweight lining. All start at the 20 °C exterior temperature. Equalization requires every air cell at 24 ± 0.5 °C, a range ≤ 0.9 K and mean drift ≤ 0.002 K/s. This is a transient tolerance while the surfaces still exchange heat.

The 30 m³ room reached the whole-air tolerance at **1100.0 s**. The heater stayed at 12 W for 10 further ticks (2.0 s) and switched off at **1102.0 s**. Air ranged from 23.646 to 24.283 °C then. The mean changed by -0.0040 K during the hold. There were 0 resets.

Cooling took **13412.2 s** (3.73 h) to bring all air and lining within 0.1 K of 20 °C. The mean air excess halved 2359.2 s after shutdown. These are model times for a lightweight, closed, insulated room.

![Temperature history in three time windows](History.svg)

## Progress through the run

All times are simulated. W is the command for the next interval at a switch. Fill counts cells at or above 21 °C. The liner column is the mean inside surface temperature.

| Event | s | Δs | W | Min °C | Mean °C | Max °C | Floor °C | Ceiling °C | Liner °C | Fill % |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Heater on | 0.0 | 0.0 | 1800.0 | 20.00 | 20.00 | 20.00 | 20.00 | 20.00 | 20.00 | 0.0 |
| 10% at 21 °C | 8.6 | 8.6 | 1800.0 | 20.00 | 20.42 | 34.15 | 21.03 | 20.00 | 20.00 | 10.4 |
| Plume at ceiling | 9.8 | 1.2 | 1800.0 | 20.00 | 20.48 | 34.04 | 21.01 | 20.01 | 20.00 | 11.8 |
| Far ceiling warmed | 23.2 | 13.4 | 1800.0 | 20.00 | 21.11 | 35.06 | 21.09 | 22.14 | 20.02 | 38.8 |
| 50% at 21 °C | 29.2 | 6.0 | 1800.0 | 20.00 | 21.39 | 35.35 | 21.15 | 22.47 | 20.04 | 50.3 |
| Far floor warmed | 45.2 | 16.0 | 1615.5 | 20.19 | 22.06 | 34.39 | 21.46 | 23.08 | 20.10 | 77.7 |
| 90% at 21 °C | 57.4 | 12.2 | 1415.5 | 20.59 | 22.47 | 33.55 | 21.81 | 23.35 | 20.16 | 90.4 |
| 100% at 21 °C | 69.6 | 12.2 | 1250.7 | 21.00 | 22.80 | 32.97 | 22.17 | 23.56 | 20.23 | 100.0 |
| Trim to 12 W | 970.8 | 901.2 | 12.0 | 23.73 | 24.30 | 26.36 | 24.22 | 24.35 | 23.30 | 100.0 |
| All cells in balance | 1100.0 | 129.2 | 12.0 | 23.65 | 23.96 | 24.29 | 23.88 | 23.98 | 23.34 | 100.0 |
| Heater off | 1102.0 | 2.0 | 0.0 | 23.65 | 23.96 | 24.28 | 23.88 | 23.98 | 23.34 | 100.0 |
| Mean excess halved | 3461.2 | 2359.2 | 0.0 | 21.94 | 21.98 | 22.00 | 21.97 | 21.97 | 21.84 | 100.0 |
| All air below 21 °C | 6016.8 | 2555.6 | 0.0 | 20.97 | 20.99 | 21.00 | 20.98 | 20.99 | 20.92 | 0.0 |
| Ambient tolerance | 14514.2 | 8497.4 | 0.0 | 20.10 | 20.10 | 20.10 | 20.10 | 20.10 | 20.09 | 0.0 |

The +0.25 K arrival threshold implies a vertical advance of 0.230 m/s over 2.25 m and lateral spread of 0.177 m/s over 2.375 m to the far strip. These threshold speeds differ from the fastest upward air velocity, 0.580 m/s at 12.4 s. The largest ceiling minus floor layer difference was 1.63 K at 46.6 s. The hottest cell reached 35.71 °C at 5.0 s. Mean heating peaked at 2.985 K/min and post-switch cooling at -0.139 K/min.

## Sensible energy above ambient

| Point | Supplied kJ | Air kJ | Liner kJ | To exterior kJ |
|---|---:|---:|---:|---:|
| 1102.0 s | 406.7870 | 143.0954 | 197.1577 | 66.5339 |
| 14514.2 s | 406.7870 | 3.5796 | 5.4179 | 397.7895 |

The heater supplied 0.11300 kWh, including 24.00 J during the hold and 0.00 J after switch-off. The maximum ledger imbalance was 1.633E-008 J. Peak outgoing heat weight was 0.6613 and maximum absolute velocity divergence was 1.452E-006 s⁻¹.

## Compute cost

The primary run advanced 72,571 fixed 5 Hz ticks in 12.596 s wall time (5,761 ticks/s, 1152.3× simulated speed). Process CPU was 12.594 s (100.0% of one logical core). Setup including the initial resource sample and frame took 7.988 ms. Warm-up and controls took 0.424 s separately.

| Interval | Sim s | Ticks | Timed work ms | Mean µs | p50 µs | p95 µs | p99 µs | Max µs |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Rise | 9.8 | 49 | 30.66 | 625.79 | 617.00 | 721.90 | 751.20 | 751.20 |
| Spread | 13.4 | 67 | 42.02 | 627.09 | 662.40 | 737.00 | 740.20 | 740.20 |
| Fill | 46.4 | 232 | 135.03 | 582.02 | 580.20 | 654.70 | 695.10 | 877.60 |
| Accumulate | 901.2 | 4506 | 1024.31 | 227.32 | 196.20 | 469.30 | 500.90 | 702.90 |
| Settle | 129.2 | 646 | 215.45 | 333.52 | 333.10 | 350.90 | 389.90 | 507.00 |
| Hold | 2.0 | 10 | 3.32 | 331.93 | 330.30 | 338.20 | 338.20 | 338.20 |
| Cool | 13412.2 | 67061 | 10845.91 | 161.73 | 139.80 | 261.10 | 309.60 | 1481.20 |
| Total | 14514.2 | 72571 | 12296.69 | 169.44 | 149.30 | 283.80 | 434.60 | 1481.20 |

| Work per tick | Mean µs | Total ms | % timed |
|---|---:|---:|---:|
| Momentum and buoyancy | 33.67 | 2443.24 | 19.87 |
| Pressure and stability | 118.39 | 8591.57 | 69.87 |
| Air heat flux | 9.72 | 705.25 | 5.74 |
| Surfaces, source and update | 4.24 | 307.58 | 2.50 |
| Observations | 3.34 | 242.73 | 1.97 |
| Control, timing and events | 0.09 | 6.33 | 0.05 |

RAM rose from 25.54 to 45.34 MiB resident. Process peak through the primary run was 45.34 MiB, sampled private peak 31.08 MiB, managed peak 23.10 MiB. Managed allocation during the loop and setup totaled 2.94 MiB beyond preallocated history. Process samples are every 1,000 ticks plus endpoints. History and runtime are included in RAM. The tick timer excludes history storage, replay capture and process sampling. Wall and CPU include them. File export and the Godot player are separate.

## Checks and sensitivity

A separate well-mixed air and lining calculation predicts a slow decay time constant of 3682.2 s. From 1 K mean excess to the end, the spatial model gave 3690.3 s (+0.22% difference). This checks the late tail using the same heat capacities and conductances. It cannot validate early plume motion.

The stationary control and insulated 5,000 J pulse passed. Both step sizes passed the arrival order, energy, shutdown, hold and cooldown checks.

| Step s | Arrival s | Peak °C | Off s | Cool s | Ticks | Wall s |
|---|---:|---:|---:|---:|---:|---:|
| 0.2 | 9.8 | 35.710 | 1102.0 | 13412.2 | 72571 | 12.596 |
| 0.1 | 9.8 | 35.748 | 1102.1 | 13412.2 | 145143 | 18.535 |

Time-step sensitivity **passed** against the planned thresholds. One run per step. This checks numerical consistency only. Grid resolution, material assumptions and turbulent mixing remain unvalidated.

Generated 2026-12-18 07:17:48Z on Microsoft Windows NT 10.0.19045.0, .NET 11.0.1, 16 logical processors. Solver assembly ID 498570a2-ff20-4179-b7fe-d01a7062b4d3, Spatial.Core.Next ID fab9ab9a-6ad2-493f-8b52-ceded3fd4376. The replay retains 837 snapshots. The runner also writes compressed tick CSVs and process CSVs alongside this report.
