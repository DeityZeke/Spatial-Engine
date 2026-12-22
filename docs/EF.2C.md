# EF.2C · Interior pressure computation

> EF.0–3C source links use the frozen revision. [Recover all 13 hosts offline](../archive/Foundation/README.md).

18 December 2026 · [Plan](EF.2C-plan.md) · [Interactive iteration history](evidence/ef.2c/visual.html) · [Reproduction and data dictionary](https://github.com/DeityZeke/Spatial-Engine/blob/af6ce696b8f9512165c5a58599c152ea21932bfc/experiments/Environmental.Pressure/README.md) · [All timing metrics](evidence/ef.2c/summary.csv)

**Keep the previous pressure as the initial guess. Use the resolution-specific SOR trial as the strongest fine-grid comparison for EF.2D.** On the 0.125 m grid it reduced complete elapsed time from 1,116.85 to 563.68 ms for 12 simulated seconds. Pressure still took 77% of the faster replay. No method cleared the speed requirement on every workload.

## Matched comparison

Use the continuous two-room EF.1 block so every color sees current neighbor values. Both rooms advance together. The original and impulse controls reproduced EF.2B Exact final hashes and iteration counts. The original also matched the unchanged EF.1 simulation on every step. No communication frequency change. This isolates pressure work in the continuous layout. Timings compare methods inside this harness.

Median complete elapsed ms across three default Release processes. Bold marks a reduction of at least 5% relative to Previous in **each** of those processes and the separate tiering and PGO disabled run. All 30 cases passed quality.

| Method | Original 180 s | Impulses 75 s | 0.5 m 12 s | 0.25 m 12 s | 0.125 m 12 s |
|---|---:|---:|---:|---:|---:|
| Previous | 357.54 | 164.05 | 2.127 | 25.14 | 1,116.85 |
| Zero | 691.72 | 299.42 | 2.664 | 32.78 | 1,955.83 |
| Fast | 347.27 | **149.92** | 2.177 | **23.54** | **962.26** |
| Check4 | **333.49** | **149.00** | 2.150 | 23.25 | **915.72** |
| Tuned | 318.55 | **135.38** | **1.715** | **21.89** | **563.68** |
| PCG | 1,227.86 | 577.17 | 4.953 | 83.53 | 2,669.76 |

Tuned had the lowest median in all five. Its original replay was 310.99, 318.55 and 357.21 ms against 400.67, 356.56 and 357.54 ms. The third improvement was only 0.09%. Pinned was 301.04 against 357.46 ms. Retain this variability. The 0.5 m replay is especially short.

### Initialization and disturbances

[Phase totals](evidence/ef.2c/phases.csv) and [step traces](evidence/ef.2c/trace.csv) show where previous pressure helps. Zero resets every step. Previous and Zero otherwise run the same 1.65 red-black successive over-relaxation (SOR) loop and aperture offset.

* Original used 50,288 versus 116,912 sweeps and 246.34 versus 574.30 ms of pressure time. Warm initialization saved 57.0% of sweeps and 48.3% of complete elapsed. Over 1,800 steps it won 1,747 by sweep count, tied 52 and lost one. During decay after reopening it used 22,132 versus 59,129 sweeps.
* Opening, narrowing, closure and reopening took 70, 73, 57 and 76 warm sweeps versus 74, 75, 60 and 82 cold. The single warm loss was the following step at 55.1 s, 73 versus 64. The previous state can retain a correction for a transient that has already passed.
* On the impulse trace the only losses occurred one step after each forcing, at 31.8 and 44.4 s. Both needed 98 warm sweeps versus 73 and 74 cold. Initial peak residuals were 1.21 and 1.23/s warm versus 0.117 and 0.126/s cold. Neither was a geometry edit. Across this replay the warm total was still 22,774 versus 50,396. Selective resets or extrapolation would need to repay detection and maintenance overhead.

### Implementation, checks and algorithm

Fast retains the order, arithmetic and 1.65 factor with a contiguous two-color table and a conditional maximum. It matched Previous on every field signature and iteration count. The measured difference includes the new table and right hand side access. It cannot be assigned to the maximum alone.

Check4 retains every offset and neighbor update and computes the convergence maximum only every fourth sweep. On the original it ran 53,392 sweeps and 13,348 tests versus Fast's 50,288 sweeps and tests. It used 215.20 versus 230.02 ms of pressure time. On the fine grid it ran 399 extra sweeps but used 787.23 versus 833.25 ms. The gain relative to Fast is modest and variable. The speed screen compares both to Previous. No combination with Tuned was tested.

Tuned changes only Fast's factor to 1.45, 1.72 or 1.86 from coarse to fine. On the fine grid this cut sweeps from 25,897 to 13,154, peak sweeps from 194 to 77 and pressure time from 833.25 to 435.36 ms. That isolates a 41.4% complete reduction relative to Fast. The 49.5% reduction against Previous includes the loop change as well. These are trial factors for this geometry.

Diagonal preconditioned conjugate gradients (PCG) used the same pressure graph, checked compatibility and removed constant modes per connected component. The fine grid took 27,518 iterations, 27,998 matrix products and 84,234 scalar reductions. The explicit pre-offset residual check at 5e−8/s and vector work cost time. Fine-grid final divergence peaked at 1.68e−7/s versus 4.55e−7/s for Previous. Both cleared the common physical limits. Internal stopping tests differ, so this rejects this implementation and tolerance for the tested workloads only.

## Scaling and attribution

Same two 3 × 2.5 × 2 m rooms, 1 m² floor source footprint, schedule and door dimensions. The bottom source layer becomes thinner with the cells. The finest run halves the timestep for stability. Compare quality within each grid. Neither grid-independent physical accuracy nor large-world scaling was measured.

| Grid | Method | Cells | Steps | Iter/step | Pressure ms | µs/iter | ns/cell/iter | Complete ms/s simulated |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| 0.5 m | Previous | 240 | 120 | 17.45 | 1.24 | 0.591 | 2.46 | 0.177 |
| 0.5 m | Tuned | 240 | 120 | 10.56 | 0.79 | 0.627 | 2.61 | 0.143 |
| 0.25 m | Previous | 1,920 | 120 | 28.77 | 17.30 | 5.01 | 2.61 | 2.095 |
| 0.25 m | Tuned | 1,920 | 120 | 26.30 | 14.27 | 4.52 | 2.36 | 1.824 |
| 0.125 m | Previous | 15,360 | 240 | 107.90 | 986.13 | 38.08 | 2.48 | 93.071 |
| 0.125 m | Tuned | 15,360 | 240 | 54.81 | 435.36 | 33.10 | 2.15 | 46.973 |

Halving 0.25 m to 0.125 m meant 8× cells, 2× steps and 3.75× iterations per step for Previous. Complete time grew 44.4×. Tuned limited iterations per step growth to 2.08×, with 25.8× complete cost. Cost per cell per iteration includes all pressure work. The iteration burden grew much more than that unit cost.

[Instrumented measurements](evidence/ef.2c/quality.csv) independently attributed 892.4 ms to Previous's fine relaxation loop and 67.8 ms to the aperture shift, versus 398.4 and 31.8 ms for Tuned. These single diagnostic samples include repeated timer reads. Do not sum them with the nested pressure or complete timings. On the original the corresponding Previous samples were 244.9 and 20.9 ms.

Fine-grid log₁₀ peak residual reduction per iteration and per pressure µs was 0.0322 and 0.000845 for Previous, 0.0654 and 0.00198 for Tuned, and 0.0381 and 0.000414 for PCG. Starting error affects these ratios. On the fine Previous trace 15.4% of cell observations initially exceeded 1e−5/s. After four sweeps 28.7% exceeded it among steps reaching four. The populations differ and correction can spread. A quiet local cell at initialization is insufficient evidence for skipping it.

## Quality and resources

Independent face reconstruction agreed with maximum corrected divergence within 6.74e−16/s. Across all cases divergence was below 4.57e−7/s, absolute net flow below 6.94e−17 m³/s and room and global ledger errors below 2.62e−10 J and 5.51e−14 tracer units. Peak discrepancies against Previous were below 2.86e−6 K in mean or contrast, 2.72e−6 units in room or lower tracer, 3.62e−8 m³/s gross flow, 6.91e−6 K and 1.90e−7 units locally, 2.65e−7 m/s velocity and 5.93e−6 Pa/m pressure gradient. Event differences were at most one tick. B and lower B arrived at 41.3 and 76.4 s on the original. The short scaling cases did not establish distant tracer arrival.

On the fine grid construction allocated 2,886,496 B for Previous, 3,413,584 B for the specialized SOR variants and 3,888,856 B for PCG. These include the historical Block arrays. The extra 527,088 B or 1,002,360 B includes duplicated stencil storage. These are allocation deltas, not process residency. Timed thread allocation was zero in 117 of 120 rows. The last original case in each default worker recorded 6,216 B, moving between PCG, Zero and Check4. Cause unresolved. Fine p95 step cost fell from 5.65 to 2.62 ms and median process CPU from 1,109.38 to 562.50 ms for Tuned versus Previous.

[Default 0](evidence/ef.2c/default0/cost.csv) · [1](evidence/ef.2c/default1/cost.csv) · [2](evidence/ef.2c/default2/cost.csv) · [Pinned](evidence/ef.2c/pinned/cost.csv). One Windows Ryzen 7 7800X3D host, .NET 11.0.1, workstation GC, unpaced serial runs. Rotated order, disposable warmup up to 500 steps per case. Construction is separate. Width changes including initial compilation are timed. No publication, rendering, cross-thread scheduling or production integration.

## Disposition

Keep Previous, Fast and Tuned as controls. Carry Check4 as a separate test of stopping overhead. Leave synchronization frequency closed for local use. For [EF.2D](../PROJECT_MEMORY/FUTURE_RESEARCH.md) compare coarse corrections and geometric multigrid against the stronger warm controls, including transfer costs and door edits. Keep solve, storage and publication resolution independent where quality permits. Selective numerical activity remains a separate question.

Plan bc02067, measured code 7bb82e4, evidence 95f06cc. Timed hashes, tests and iterations matched diagnostics in all four processes. EF.2B verification, ordinary 176/176 groups, integration checks and Release solution build passed. No runtime selection.
