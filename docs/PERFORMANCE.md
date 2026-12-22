# Performance reference

**[3B.4A root directory study](Architecture-Review.1D.3B.4A.md)** · [Offline replay](evidence/architecture.1d.3b.4a/index.html) · [Complete comparisons](evidence/architecture.1d.3b.4a/summary.csv). At 65,536 sheet roots a local edit through first read took 735 ns on supported Next, 253 ns on experimental S64 and 332 ns on S256. The 4,096-root S256 case regressed. Shallow Coarse retirement still scanned 65,535 roots. Keep thresholds, drift flags and residency trade-offs with these figures.

**Adaptive smoke update.** [Regression.1](Regression.1.md) supersedes the 2E C3 transfer timing reference for the repaired engine. Original benchmark settings give 8.195 s historical, 13.217 s 2F (unstable) and 8.171 s repaired over 40,960 advances. Default-runtime 2F and repaired costs were 8.137 and 8.143 s. Compare the [cold-start trade-off and connectivity results](Regression.1-Performance.md) before extrapolating. [Reproduce](../scripts/Regression1/README.md) · [Interactive table](evidence/regression.1/index.html).

Use the accepted [2E comparison](Consolidation.2E.md) for the installed libraries and the measured candidates. The [service registry](Consolidation.2F-Inventory.md) identifies ownership. Compare matching units, clocks, spatial support and observation semantics. Each row below points to its case family. Underlying [windows](evidence/consolidation.2e/), [worker costs](evidence/consolidation.2e/workers.csv), [paired screens](evidence/consolidation.2e/pairs.csv), [memory](evidence/consolidation.2e/ownership.json) and [interactive plots](evidence/consolidation.2e/index.html) remain frozen.

**Common provenance** · Ryzen 7 7800X3D, Windows 10 19045, .NET 11.0.1 SDK 11.0.101, scalar Release, workstation concurrent GC, tiering and PGO off. Implementation ae6a3d1, measured d9790ce except 2E object, options, dense, ownership, fire and linked room probes at 8736a7a. [Implementation map](evidence/consolidation.2e/implementations.csv) and [process ledger](evidence/consolidation.2e/launches.csv). [2F verification](Consolidation.2F-Verification.md) establishes binary identity across cleanup. No new runtime baseline was fitted.

| Service and evidence | Representative elapsed cost or storage | Qualification |
|---|---|---|
| [Core](Consolidation.2E-Core.md), 2Aqueries | Compact → Next random 57.6 → 19.3 ns, aligned mask 2,391 → 35.2 ns, copy 654 → 515 ns | Mask includes extraction. Fixed copy 301 ns wins. |
| 2Aedits and 2Alocal | Single visible change 1,319 → 417 ns. 256 changes 130.06 → 57.64 µs. Unchanged 41.3 → 40.9 ns | Fixed batch 44.30 µs. Reusing local state can regress random reads. |
| 2Arays, 2Aindex | 16 m closest 217 → 161 ns. 4,096 m approach 217 → 2,692 ns direct or 142 ns Clip | Exterior membership change 351 ns direct vs 21 µs indexed. A distant detail raises a separate 1G comparison from 3.73 to 59 µs. |
| [Occupancy ownership](Consolidation.2E-Memory.md) | At 65,536 isolated sites 26.60 → 3.15 MB. Ordinary 32,384 → 23,448 B. Extra eight spread views 2.05 → 1.13 MB | First memory worker, writer plus observation except extra history. Traffic is separate. |
| 2Eobjects | Sparse 128 scan 155 ns vs bucket 63 ns. Packed 2,048 scan 3.15 µs vs bucket 12.05 µs | Benchmark lookup assumes fixed widths and prebuilt boxes. |
| 2Aterrain | Initial mesh 1.91 → 1.38 ms, door 145 → 89 µs | **Unstable**. No terrain selection claim or GPU inference. |
| [Wind and flow](Consolidation.2E-Environment.md), 1Benvironment | Direct 49.2 vs prepared 17.3 ns, build 9.21 µs. Flow step and publish 71 ns idle, 47.5 µs with 64 active | Descriptive. Four cached headings 22.3 ms dense vs 24.9 ms condensed, 8.39 vs 3.30 MB. |
| 2Aenvironment | Material acquisition 5.17 → 0.309 µs with words. Complete three-advance room replay 54.27 → 44.31 µs | Matched test copy. Advance alone within tolerance. No completed Thermal port. |
| [HeatRoom](Consolidation.2E-HeatRoom.md) | Rise 626 µs/tick, cooldown 162 µs, whole history 169.44 µs. 64 active rooms 37.895 ms vs one 0.593 ms | Independent, synchronized startup. At 5 Hz all active averages 3.16 ms per 60 Hz interval. Actual update costs about 38 ms. |
| [Smoke](Consolidation.2E-Smoke.md), 2Edense | Fine → Local observation at tick 12 1,133 → 93 µs, tick 112 1,263 → 2,148 µs | Dense step alone 830 → 2,102 µs. Full live 591 → 648 kB. Eight older views included 10.03 → 3.17 MB. |
| 2Cextent, 2Dmemory | Empty S3 18.9 ns at 16 and 65,536 m. Copy → Pages 3.23 → 0.97 MB held | Fixed support and localized writes. Do not generalize to arbitrary residency. |
| [Workshop and cadence](Consolidation.2E-Performance.md) | Combined Full → Patch 6.876 → 6.117 ms. Allocation 5.15 → 6.15 MB. Edge capacity 1.31 → 2.62 MB | CPU saving unresolved. Hybrid +21.7%. Paced 2D worker 1 p99 2.878 ms vs 0.142 ms amortized per 60 Hz interval. |

Of 1,179 primary timing rows, 272 failed stability. Some historical controls have limited duplicate evidence. Use the [frozen gates](Consolidation.2E-plan.md) before claiming a change. Never combine speedups across fixtures or infer game FPS from simulated time.
