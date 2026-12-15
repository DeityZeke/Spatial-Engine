# Sandbox.3A — Persistent thermal field

**Ready for acceptance as a bounded reference.** A heater supplies power. The field owns deposited energy and continues redistributing it when a heater moves or stops. The dedicated lab shows two warm locations after both sources have been removed. Spatial.Core, Spatial.Wind and Spatial.Flow are unchanged.

Started on clean main at accepted Sandbox.2 `bd89e130e06ca28e5a72316a1f13a5fdfdea12ec`. [Preregistered plan](Sandbox.3A-plan.md) committed separately at `4c7043d0f1634e73f96ff5b69dca8c03e590824b`. Tested implementation `f1a0e023ac4a03359dd11d9c04d2b6de16f7ad2d`. [Environment](evidence/sandbox.3a/environment.json) · [All workers](evidence/sandbox.3a/workers/) · [Independent example](Thermal-QuickStart.md)

## Interactive demonstration

Select **Open thermal lab** in Godot. Press **Run**. Click the XZ slice to move the probe, then **Move to probe** to move heater A. Adjust its power, add B at the same location, and remove both. The dashed outline marks the footprint of an 8 m cube shifted inward near edges. Temperature colors follow fixed piecewise-linear stops at 20, 20.05, 20.25, 21, 24 and 32 °C. Only display colors saturate.

| Scripted observation | Left °C | Right °C | Probe box °C | Input and retained J |
|---|---:|---:|---:|---:|
| [30 s, 4 kW on left](evidence/sandbox.3a/thermal/01-stationary.png) | 29.063 | 20.000 | 20.212 | 120,000 |
| [50 s, 3 + 2 kW on right](evidence/sandbox.3a/thermal/02-overlap.png) | 20.480 | 31.028 | 20.188 | 220,000 |
| [70 s, both removed at 50 s](evidence/sandbox.3a/thermal/03-removed.png) | 20.222 | 20.479 | 20.141 | 220,000 |

The probe moves with the scripted relocation. [Rendered observations](evidence/sandbox.3a/thermal/rendered.json) matched [headless observations](evidence/sandbox.3a/thermal/headless.json) byte for byte. [The lab](../tools/Spatial.Viewer/ThermalLab.cs) starts paused. At 20× speed it schedules 2 simulated seconds every 0.1 real seconds and publishes every second advance. It carries pending work beyond eight advances per frame. Hiding the tab leaves evolution running. Pause freezes the clock, Step advances and publishes once, Publish exposes pending state and Reset recreates the fixture. No terrain or fluid interaction is implied.

## Physical and ownership contracts

[Grid](../src/Spatial.Thermal/ThermalGrid.cs) · [Writer](../src/Spatial.Thermal/ThermalField.cs) · [Observation](../src/Spatial.Thermal/ThermalView.cs)

The 64 × 32 × 64 m box starts at (−32,−8,−32). Two contiguous Float64 arrays hold private current and scratch energy in joules relative to 20 °C. A third buffer belongs to the current published view. The solver uses only signed point and box types from Core. Arithmetic indexing handles negative coordinates, including immediately below a cell boundary. The laboratory material is synthetic, with volumetric heat capacity 1,000 J/(m³ K) and conductivity 100 W/(m K).

For cube width h metres, capacity C = 1,000 h³ J/K, face conductance G = 100 h W/K and T = 20 + E/C °C. Copy the previous state. For each internal positive-axis face transfer (Ei − Ej) G dt / C joules from i to j using only old values. Each internal face contributes equal and opposite changes. Add power × dt to the containing cell. Six-face exchange, exterior insulation and nonnegative heaters give expected energy = initial + input, with boundary transfer zero. No ambient sink. Cooling at a probe can reflect spreading alone.

The largest neighbor count d gives the explicit monotonicity limit C/(d G). Equal substeps cover the entire request. At d = 6 the limits are 1.667, 6.667 and 26.667 s for 1, 2 and 4 m. Exactly at the limit the solver took one step. The next representable larger interval took two. [Limit checks](evidence/sandbox.3a/probes/limits.json) include pulse exchange and uniform equilibrium. A single isolated cell has no conductive restriction. Monotonicity prevents new source-free extrema but does not guarantee accurate decay at the limit.

Zero time is idle. Invalid or non-advancing time, invalid material properties, out-of-domain sources and invalid power fail. The writer rejects over 4,096 substeps or excessive energy before modifying buffers. The preflight reserves numerical headroom for pairwise differences and temperature conversion. Initial temperatures below absolute zero are rejected. No temperature clamping.

One serialized writer applies commands in call order at the next advance boundary. Duplicate registration fails, missing IDs fail and zero power is allowed. Active sources accumulate in ascending ID order. Move and remove affect only future deposition. Changed publication clones the complete field and atomically replaces the reader reference with its own time, step count, revision and energy ledger. Repeated publication without advance returns the same view. Earlier views survive as long as callers retain them.

Point membership is half-open. The regional query weights every intersected cell by its fractional overlap with the requested volume. Empty, invalid or partly outside boxes and unavailable positions throw. No occupancy lookup, fallback ambient reading, global time or shared revision is required.

## Physical verification

[Seven thermal groups](../tests/Spatial.Tests/ThermalTests.cs) independently reconstruct totals from sampled temperatures with compensated summation. The preregistered energy tolerance is 10⁻⁵ J plus 10⁻¹⁰ of the absolute energy scale. Arithmetic and equilibrium tolerance is 10⁻⁹ K. Identical traces use bitwise comparisons.

- An isolated 1,000 W heater delivered 60,000 J in 60 s. The isolated cell retained 60,000 J through 600 s without input. In the conductive fixture the stationary site cooled from 22.465 to 20.129 °C during 60 s after removal, retaining the same domain total. Moving at 30 s left 21.341 °C at the old site and 21.000 °C at the new one after a second. Overlapping 1,000 and 500 W sources, with the second reduced to 250 W halfway through, delivered 82,500 J. [Traces](evidence/sandbox.3a/probes/heaters.json) · [Energy](evidence/sandbox.3a/energy.png) · [Residual](evidence/sandbox.3a/residual.png) · [Movement](evidence/sandbox.3a/movement.png)
- An independent decimal temperature gather on 24 cells with different material coefficients matched the energy scatter within 3.56 × 10⁻¹⁵ K for both points and a hand-weighted partial box over 64 steps. [Decimal comparison](evidence/sandbox.3a/probes/decimal.json)
- A symmetric 100,000 J pulse in 343 cells maintained source-free extrema bounds and reached 20.29154519 °C throughout after 10,000 steps. Final ledger residual was −1.46 × 10⁻¹¹ J, relative error 1.46 × 10⁻¹⁶. Reconstruction from all temperatures differed by −2.62 × 10⁻¹⁰ J. [Sustained run](evidence/sandbox.3a/probes/sustained.json)
- Sampling and publishing every step versus publishing every fifth advance gave identical values at common publications. Two retained readers reproduced earlier temperatures and energy. A batch interrupted by publications stayed on its original view. [Publication trace](evidence/sandbox.3a/probes/publication.json)

### Conservation and accuracy are different tests

Two equal cells starting at 40 and 20 °C approach 30 °C. At 5 s the analytical hot value is 30 + 10 exp(−1) = 33.678794 °C. The numerical solution matched the discrete factor (1 − 0.2 dt) per step. Reducing step duration from 1 to .5, .25 and .125 s reduced absolute continuous error from .4020 to .1920, .0939 and .0465 K. [Analytical plot](evidence/sandbox.3a/analytical.png) · [Trajectory](evidence/sandbox.3a/probes/equalization.json)

For the resolution comparison, initialize exact cell means of 30 + 10 cos(πx/8). The exact amplitude decays by exp(−0.1 (π/8)² t). This mode has zero flux at both ends. Use the same 0.5 s step, coefficients and physical support at every width. Compare with analytical cell means at the corresponding width.

| Width | RMS error at 16 s | RMS error at 64 s | Mean over x ∈ [0,4) at 64 s | RMS contrast at 0 → 64 s |
|---|---:|---:|---:|---:|
| 1 m | .0122 K | .0234 K | 32.394 °C | 7.026 → 2.642 K |
| 2 m | .0626 K | .1216 K | 32.485 °C | 6.891 → 2.690 K |
| 4 m | .2347 K | .4806 K | 32.853 °C | 6.366 → 2.853 K |

The exact regional mean at 64 s is 32.373 °C. Coarser grids retained too much contrast while all preserved the 30 °C domain mean. The largest recorded energy discrepancy reconstructed from temperatures was 4.77 × 10⁻⁷ J on 1,310,720,000 J. This accuracy comparison avoids using peak temperatures from heaters deposited into unequal volumes. [Profiles](evidence/sandbox.3a/profiles.png) · [Errors](evidence/sandbox.3a/accuracy.png) · [Results](evidence/sandbox.3a/probes/resolution.json)

## Performance

[Worker](../benchmarks/Spatial.Benchmarks/ThermalWorker.cs) · [Summary](evidence/sandbox.3a/summary.csv) · [All windows](evidence/sandbox.3a/windows.csv) · [Operations](evidence/sandbox.3a/operations.csv) · [Simulation cost](evidence/sandbox.3a/simulation.png) · [Publication and sampling](evidence/sandbox.3a/reads.png)

27 primary and three supplemental independent Release workers ran on one Ryzen 7 7800X3D, Windows 10, .NET 11.0.1, workstation GC and default tiering. No replacements. Three rotations at each width cover uniform, stationary 1 kW, and moving 1 kW plus a stationary 500 W source, overlapping for half each cycle. Each 48 s cycle advances 24 times, samples a point, a seeded 256-point batch and an 8 m cube after each advance, and normally publishes 12 times. Seed 317. Each worker warmed for at least 0.75 s wall time, reset physical state and measured seven windows. At 1 / 2 / 4 m, 33 / 483–493 / 2,773–2,846 ordinary warm cycles preceded 1 / 4 / 16 measured cycles per window. The largest within-worker slowest/fastest window ratio was 1.097. Short wall intervals and 2 m timing variability limit attribution. No sustained latency guarantee.

The following are ranges of ordinary worker medians of window averages, in µs. Complete work includes movement, advancement, publication and consumption. For the illustrative tick divide cost per simulated second by three (20 simulated seconds per 60 ticks). Presentation is separate.

| Width | Cells / faces per step | Steps per 2 s | Solver step | Advance | Publish | Observation | Complete per simulated s | Complete per tick |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 1 m | 131,072 / 385,024 | 2 | 429–438 | 857–875 | 56.6–60.1 | 4.07–4.24 | 445–454 | 148–151 |
| 2 m | 16,384 / 47,104 | 1 | 51.5–57.5 | 51.5–57.5 | 4.76–8.11 | 2.00–2.05 | 28.6–31.0 | 9.52–10.33 |
| 4 m | 2,048 / 5,632 | 1 | 6.22–6.42 | 6.22–6.42 | .55–.88 | 1.78–1.80 | 4.17–4.34 | 1.39–1.45 |

Advancement alone costs about 429–438 / 25.8–28.8 / 3.11–3.21 µs per simulated second. It accounts for 96% / 89–93% / 73–75% of measured time. Separate diagnostic exchange including copying scratch took 428–442 / 52–57 / 6.21–6.38 µs per step. Source application measured 17–55 ns including clock overhead. Do not add diagnostic times to canonical elapsed. Even uniform fields pay full exchange. At 1 m, 0%, 6.12% and 10.56% of cells changed by over 10⁻⁶ K during seconds 46–48 in uniform, stationary and moving traces. Moving fractions at 2 and 4 m were 11.21% and 13.96%. Below-threshold transfers remain physically relevant.

Moving-case bulk medians include loop overhead. Acquisition took about 2 ns, points 9.3–10.5 ns, a 256-point batch 1.49–1.66 µs, registration into warmed capacity 28–38 ns and movement 23–27 ns. The 8 m box cost about 1.50 / .20 / .07–.09 µs. Preparing XZ sample values took 44–45 / 24 / 6.4 µs. This excludes Godot draw calls, full energy diagnostics and GPU time. Cold field construction including first publication and applicable sources took .68–2.08 ms. At 1 m warmed uniform construction took .40–.46 ms and construction with per-cell initialization .55–.65 ms. The latter includes allocation and publication.

### Memory, runtime and cadence

| Width | Bytes per buffer | Live writer plus current, heated | Extra live bytes for two held readers | Allocated per publication |
|---|---:|---:|---:|---:|
| 1 m | 1,048,576 | 3,146,200 | 2,097,320 | 1,048,672 |
| 2 m | 131,072 | 393,688 | 262,312 | 131,168 |
| 4 m | 16,384 | 49,552 | 32,984 | 16,480 |

Live deltas use forced managed collections only in separate ownership probes with a pre-existing grid. Current includes two private arrays and a published copy. Held deltas are measurements, subject to GC accounting. Observations allocated zero bytes. Across all measured advances the heated cases allocated 24 B per worker and uniform zero. Publication dominated allocation at about 5 MiB/s for 1 m and 5 Hz.

Moving workers used 156.25 / 31.25–46.88 / 15.63 ms process CPU over 151–153 / 38–41 / 22–24 ms wall. CPU quantization is large relative to these intervals. At 1 m each moving run counted 11 collections in each generation and .50–.58 ms total pause. At 2 m doubling publication to 10 Hz preserved the final physical balance, doubled allocated publication bytes from 44,072,448 to 88,144,896 over 1,344 simulated seconds and increased complete cost from 28.56–30.38 to 31.91–32.18 µs per simulated second. Gen2 counts went from 14 to 28. At 4 m the moving workers recorded zero or one gen0 and no gen2. These unpaced observations do not predict rare host pauses.

## Verification and reproduction

[164/164 Release groups](evidence/sandbox.3a/release-tests.txt), [clean solution and managed builds, laboratory checks and Godot replays](evidence/sandbox.3a/verification.txt), and independent binary checks for [occupancy](evidence/sandbox.3a/independent-integration.json), [wind](evidence/sandbox.3a/independent-integrated.json), [active flow](evidence/sandbox.3a/independent-flow.json), [responsive flow](evidence/sandbox.3a/independent-response.json) and [thermal](evidence/sandbox.3a/independent-thermal.json) passed. Original Sandbox passed 28 checks at each of three sizes and 32 graphical checks. Expanded Compact passed 368,119 points across seven destinations. The thermal and regression replays are correctness checks. There were no timed graphical workers.

From the repository root, run the following with a fresh artifact directory for new measurements. The last two commands regenerate the archived tables and plots. Append `-Directory artifacts/sandbox.3a` to those commands for a fresh run.

```powershell
$env:THERMAL_EVIDENCE = "$PWD/artifacts/sandbox.3a/probes"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Sandbox2.ps1 -Output artifacts/sandbox.3a/regression
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-Thermal.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox3A.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Report-Sandbox3A.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Plot-Sandbox3A.ps1
```

## Decision

Keep the dense field as the reference. The next justified physical question is how a defined interface transmits heat and accounts for energy when material changes. Start with two regions and explicit insulating and transmitting controls under separate authorization. The changed-cell fractions motivate preserving sparse and active storage questions. No measured operating constraint currently warrants their complexity. [Adaptive downstream wind propagation](ADAPTIVE_DOWNSTREAM_WIND.md) remains documentation only. No Sandbox.3B or other new experiment has begun.
