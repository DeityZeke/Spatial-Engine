# Consolidation.1F | Performance and ownership

[Review](Consolidation.1F.md) · [Decision](Consolidation.1F-Decision.md) · [Frozen method](Consolidation.1F-plan.md) · [Dashboard](evidence/consolidation.1f/index.html) · [Reproduction](../scripts/Consolidation1F/README.md)

F1 is matched E1. F2 is completed sorted M4. Dense forces dense mixed payload in F1. F3 is native fixed published terrain. F0 is Compact. E1, M4 and C labels denote the independent controls. Word selects direct masks. Results are separate processes on one Ryzen 7 7800X3D, Windows 10 Pro 19045, SDK 11.0.101 and runtime 11.0.1. Managed scalar Release, concurrent workstation GC, tiering and PGO disabled. The viewer uses optimized Debug in Godot 4.7.2 Mono.

Median of three process medians. † means at least one primary or duplicate exceeded the 20% drift screen. Exclude from comparative conclusions. The [worker table](evidence/consolidation.1f/workers.csv) has absolute medians, first calls, GC deltas and process CPU. The [paired screens](evidence/consolidation.1f/screens.csv) apply the plan including the 1 µs complete-work floor. Negative paired change favors the second lane. Require consistent sign, stability, >10%, >2× maximum duplicate deviation, absolute floor and timer resolution. Band requires every pair within ±10% and noise ≤5%. Cost flags prompt investigation above 5% and noise. An open comparison cannot establish equivalence. The [summary](evidence/consolidation.1f/summary.csv) has all ranges. Pilot w = −1 excludes first call and two warmups from the counted five 15 ms windows. Timing order rotates and reverses. Duplicate labels repeat jobs, including their prepared owners. Each operation has its own fixture except where stages are explicitly paired or a shared immutable snapshot suffices.

## Complete consumers first

### Terrain, µs per request

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| ordinary | populate | 577.31 † | 578.76 † | 576.26 † | 1244.18 | 2350.63 |
| ordinary | initialMesh | 1370.49 | 1154.83 | 1328.98 | 1283.36 | 1630.24 |
| ordinary | doorsMesh | 118.89 | 94.14 | 118.89 | 112.27 | 144.41 |
| resident | populate | 3984.03 † | 4228.55 † | 4114.57 † | 7220.40 † | 14366.10 † |
| resident | initialMesh | 1612.54 | 1484.08 † | 1558.09 | 1537.09 | 1870.11 |
| resident | doorsMesh | 119.77 | 108.05 | 119.61 | 115.24 † | 145.44 |
| resident | complete | 227.58 | 226.17 † | 230.08 | 237.86 | 290.69 |

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| interior | surface | 15.74 | 12.78 | 15.65 | 14.49 | 18.53 |
| seam | surface | 28.69 † | 23.17 | 27.30 | 26.13 | 32.94 † |
| adjacent | surface | 15.89 | 12.87 | 15.26 | 14.53 | 18.77 † |
| neighbors | surface | 29.16 | 23.71 | 27.74 | 26.96 † | 33.59 † |
| dense | surface | 5.89 † | 5.80 | 5.82 † | 5.68 | 7.69 † |

Population stages deterministic occupied cells and publishes once. Initial extraction traverses the prepared demand list. The 64 × 32 × 64 m sandbox and resident window both emit 13,614 ordered faces. Respectively 256 and 2,025 regions request 944 and 2,841 classifications, 76 enumerations and 21,760 point reads each. Doors include staging six writes, publication and extraction of four fixed regions twice, giving 1,086 faces, 56 classifications, eight enumerations and 2,432 point reads. Verification rays are outside timing. Local repair derives distinct dirty tiles from six neighbors and includes the set construction. Interior requests 7 classes, 1 enumeration and 320 points. The seam requests 14, 2 and 576. The dense trial uses a solid 16³ volume. See [instrumentation](evidence/consolidation.1f/terrain/terrain1.jsonl) for both directions.

Expanded discovery changes three sites, repairs three local keys, teleports and returns, classifying 2,025 entering keys each way with two doorway rays. The initial local window is established before movement. This lane measures discovery and readback, while initialMesh measures actual surface work. The F2 discovery result drifts. No GPU submission or displayed frame is measured.

The ordinary F2 doorway saves 24.76 µs versus F1 and 18.13 µs versus F3. Forced dense differs by less than 0.01 µs from F1 there. Fixed planes simplify ordered output and presence, yet thousands of point reads and many more classifications than enumerations determine the total. The hot consumer also pays observation routing, addressing and scratch access. Different per-call code generation and locality are plausible, unisolated effects. A sum of microbenchmarks would misprice the replay. No decisive fixed terrain advantage survived. The dense edit falls in the F2/F3 band.

### Independent original E1 check, µs

| Case | Operation | E1 | F1 | F2 |
| --- | --- | --- | --- | --- |
| ordinary | doorsMesh | 122.62 | 116.89 | 92.35 |
| ordinary | initialMesh | 1397.98 | 1331.82 | 1122.32 |
| resident | doorsMesh | 124.06 | 117.36 † | 103.79 † |
| resident | initialMesh | 1653.04 | 1570.06 | 1448.10 |
| interior | surface | 16.28 | 15.59 | 12.39 |
| seam | surface | 29.65 | 28.27 | 22.51 |
| adjacent | surface | 16.74 | 15.66 | 12.53 |
| neighbors | surface | 30.55 † | 28.77 | 23.18 |
| dense | surface | 6.27 † | 5.78 † | 5.70 † |

Original E1 retained the faster standalone point path described below. Its replay is slower than F2 despite that advantage. Original L2/E1 also retains different build and query code. Use the native contrast to judge applicability, the matched pair to evaluate directory design.

### Thermal binding and numerical replay, µs

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| ordinary | materials256 | NaN | NaN | NaN | NaN | NaN |
| ordinary | materials-direct | NaN | NaN | NaN | NaN | — |
| ordinary | materials-copy | NaN | NaN | NaN | — | NaN |
| ordinary | cacheHit | NaN | NaN | NaN | NaN | NaN |
| resident | materials256 | NaN | NaN | NaN | NaN | NaN |
| resident | materials-direct | NaN | NaN | NaN | NaN | — |
| resident | materials-copy | NaN | NaN | NaN | — | NaN |

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| cell-class | remap | 221.06 | 163.31 | 221.13 | 151.51 | 306.83 |
| cell-direct | remap | 9.82 † | 7.85 | 9.93 | 11.63 | — |
| brick-class | remap | 222.58 | 166.86 | 222.37 | 154.74 | 313.38 |
| brick-direct | remap | 11.84 | 9.99 | 11.81 | 14.32 | — |
| spread-class | remap | 229.90 † | 170.47 † | 229.20 | 158.50 | 330.83 |
| spread-direct | remap | 10.85 † | 8.95 † | 10.90 | 12.76 | — |

Initial and resident scans acquire 256 logical blocks. Class uses classification with point fallback, direct writes masks and copy reconstructs them from ordered cells. CacheHit validates an unchanged revision and reads one prepared value. Remap includes edit, publication and reacquisition of all 256. One cell, one 64-cell brick or every seventeenth key changes. No direct F0 storage contract assumed. The F3 4³ classification adapter forms a word and mixed classification still incurs fallback.

| Case | Operation | F1 | F2 | Dense | F3 | F0 | C |
| --- | --- | --- | --- | --- | --- | --- | --- |
| room | acquisition | NaN | NaN | NaN | NaN | NaN | NaN |
| room | initialHeat | NaN | NaN | NaN | NaN | NaN | NaN |
| room | reconcile | NaN | NaN | NaN | NaN | NaN | NaN |
| room | advance | NaN | NaN | NaN | NaN | NaN | NaN |
| room | heatReplay | NaN | NaN | NaN | NaN | NaN | NaN |

| Case | Operation | F1Word | F2Word | DenseWord | F3Word | CWord |
| --- | --- | --- | --- | --- | --- | --- |
| room | acquisition | NaN | NaN | NaN | NaN | NaN |
| room | initialHeat | NaN | NaN | NaN | NaN | NaN |
| room | reconcile | NaN | NaN | NaN | NaN | NaN |
| room | advance | NaN | NaN | NaN | NaN | NaN |
| room | heatReplay | NaN | NaN | NaN | NaN | NaN † |

RoomHeat uses a 32³ room in thermal coordinates, eight material keys, 23 °C initial state, 80 W heater, geometry closure, heater removal, reopening and three 0.125 s advances. TestHeat changes the observation boundary and selects the word path in MaterialMask. The original RoomHeat with Compact supplies the reference. Equal final 134-cell publications, 20 input, 3,020 exported, zero imported, 1,542,000 energy, residual zero against tolerance 0.00154804. Unknown replacement throws and leaves cells unchanged. The 24 classifications with 256 fallback point reads become 24 direct words and zero point reads. Acquisition is an eight-key probe, separate from actual solver replacement. F2 full replay falls by 6.86 µs, paired −14.1%. Advance alone stays in band. F1Word, F2Word and F3Word are in band against F2Word. Binding is the useful change. Production solver code remains unchanged.

### Gameplay, µs per 16 steps

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| build | game | 216.81 | 178.97 | 217.87 | 209.32 | 294.34 |
| explore | game | 223.08 † | 213.30 | 210.92 | 266.15 | 145.61 |
| far | game | 584.54 | 511.65 | 565.72 | 416.36 | 478.55 |
| dense | game | 134.79 | 118.81 | 133.85 | 130.79 | 416.05 |
| history | game | 43.48 | 33.31 | 44.03 | 41.10 | 68.46 |
| static | game | 132.08 | 106.90 | 132.00 | 127.15 | 166.13 |
| burst | game | 111.77 | 105.14 | 114.62 | 93.52 | 235.61 |

| Case | Operation | E1 | F1 | F2 |
| --- | --- | --- | --- | --- |
| build | game | 228.39 | 217.63 | 178.44 |
| explore | game | 223.67 | 222.99 | 212.42 |
| far | game | 439.19 | 581.25 | 502.02 |
| dense | game | 134.59 | 135.14 | 117.95 |
| history | game | 44.24 | 42.53 | 32.64 |
| static | game | 138.21 | 130.81 | 105.86 |
| burst | game | 108.33 | 104.32 | 102.82 |

Each step acquires the prior view, stages scheduled changes, calls publish, reads 64 points and probes retained history. G0 rebuilds the door and additional blocks, G1 streams four roots and samples increasingly distant rays at fixed local population, G2 writes concentrated mixed terrain, G3 retains eight readers, G4 reads unchanged snapshots and G5 inserts then removes 256 distributed sites with idle steps and local single edits. The second G1 increases endpoint distance without increasing incoming local sites. The four transient sites alternate, so the total resident count oscillates. The dense batch includes an extra nearby placement. The individual mutation contrast also appears in G3 and G5. G0 includes extraction. Explicit counts below exclude spatial requests internal to extraction and traversal.

| Replay | Staged cells | Nonempty commits | Rays | Classes | Direct points | Historical points | Extractions |
| --- | --- | --- | --- | --- | --- | --- | --- |
| build | 96 | 16 | 16 | 16 | 1024 | 16 | 16 |
| explore | 68 | 16 | 4 | 16 | 1024 | 16 | 0 |
| dense | 272 | 16 | 512 | 512 | 1024 | 16 | 0 |
| history | 16 | 16 | 16 | 16 | 1024 | 100 | 0 |
| static | 2 | 2 | 16 | 16 | 3072 | 16 | 0 |
| burst | 518 | 8 | 16 | 16 | 1024 | 16 | 0 |
| far | 68 | 16 | 4 | 16 | 1024 | 16 | 0 |

F2 clears the F1 gate for building, dense creation, long exploration, history and static reads. It also wins building, dense, history and static against native E1. F0 clears the 4 km comparison. At 65 km F3 beats F2 and F2 loses to original E1. F3 has a separate burst advantage. These loops use direct traversal. Adding an index changes the ownership and update contract.

| Case | Model | Wall ms | CPU ms | B/replay | Live B* | GC 0/1/2 | Pause ms |
| --- | --- | --- | --- | --- | --- | --- | --- |
| build | Dense | 0.2179 | 0.2278 | 49152 | 26344 | 0/0/0 | 0.00 |
| build | F0 | 0.2943 | 0.3088 | 80384 | 27832 | 2/0/0 | 1.35 |
| build | F1 | 0.2168 | 0.1866 | 49152 | 66136 | 2/0/0 | 1.30 |
| build | F2 | 0.1790 | 0.1856 | 46592 | 25864 | 1/0/0 | 0.70 |
| build | F3 | 0.2093 | 0.1822 | 47232 | 26160 | 0/0/0 | 0.00 |
| burst | Dense | 0.1146 | 0.1186 | 491280 | 265120 | 21/0/0 | 11.91 |
| burst | F0 | 0.2356 | 0.2411 | 527496 | 183576 | 11/0/0 | 7.63 |
| burst | F1 | 0.1118 | 0.1141 | 491280 | 127904 | 22/0/0 | 13.17 |
| burst | F2 | 0.1051 | 0.1094 | 431464 | 41432 | 20/0/0 | 11.52 |
| burst | F3 | 0.0935 | 0.0968 | 404544 | 277936 | 20/0/0 | 11.38 |
| dense | Dense | 0.1339 | 0.1405 | 49152 | 26344 | 0/0/0 | 0.00 |
| dense | F0 | 0.4160 | 0.4316 | 89344 | 27960 | 2/0/0 | 1.40 |
| dense | F1 | 0.1348 | 0.1403 | 49152 | 26344 | 0/0/0 | 0.00 |
| dense | F2 | 0.1188 | 0.1242 | 46592 | 25864 | 4/0/0 | 2.48 |
| dense | F3 | 0.1308 | 0.1366 | 47232 | 26160 | 4/0/0 | 2.71 |
| explore | Dense | 0.2109 | 0.2201 | 95328 | 217952 | 0/0/0 | 0.00 |
| explore | F0 | 0.1456 | 0.1529 | 133472 | 185504 | 6/0/0 | 4.32 |
| explore | F1 | 0.2231 | 0.2311 | 95392 | 78056 | 2/0/0 | 1.68 |
| explore | F2 | 0.2133 | 0.2201 | 83840 | 41432 | 1/0/0 | 0.64 |
| explore | F3 | 0.2661 | 0.2761 | 90912 | 238528 | 4/0/0 | 2.39 |
| far | Dense | 0.5657 | 0.6200 | 95328 | 218264 | 0/0/0 | 0.00 |
| far | F0 | 0.4785 | 0.4650 | 133472 | 185912 | 3/0/0 | 2.29 |
| far | F1 | 0.5845 | 0.4960 | 95392 | 78368 | 0/0/0 | 0.00 |
| far | F2 | 0.5117 | 0.4596 | 83840 | 41456 | 1/0/0 | 0.70 |
| far | F3 | 0.4164 | 0.4414 | 90912 | 238792 | 1/0/0 | 0.71 |
| history | Dense | 0.0440 | 0.0451 | 49152 | 48352 | 8/0/0 | 4.72 |
| history | F0 | 0.0685 | 0.0717 | 76928 | 54992 | 3/0/0 | 2.24 |
| history | F1 | 0.0435 | 0.0361 | 49152 | 48352 | 4/0/0 | 2.62 |
| history | F2 | 0.0333 | 0.0344 | 46592 | 46192 | 8/0/0 | 4.87 |
| history | F3 | 0.0411 | 0.0432 | 47232 | 47608 | 4/0/0 | 2.65 |
| static | Dense | 0.1320 | 0.1380 | 6144 | 23312 | 0/0/0 | 0.00 |
| static | F0 | 0.1661 | 0.1772 | 9616 | 24064 | 0/0/0 | 0.00 |
| static | F1 | 0.1321 | 0.1388 | 6144 | 23312 | 0/0/0 | 0.00 |
| static | F2 | 0.1069 | 0.1131 | 5824 | 23072 | 2/0/0 | 1.23 |
| static | F3 | 0.1272 | 0.1326 | 5904 | 23208 | 0/0/0 | 0.00 |

CPU is process work per operation with coarse accounting. Pauses and counts sum the five counted windows across three workers per label, so faster jobs can cause more collections. *Live is one separate forced-collection preflight estimate for the retained replay closure, including owner, buffers and history. Shared initialization, especially the first building lane, can affect it. Use the reversed ownership comparisons below for decisions. Play worker peaks 89.46–89.54 MB cover all jobs, with separate process telemetry in [launches](evidence/consolidation.1f/play/launches.csv). Each replay is a sequence of actions with no assumed game tick. Reset-based isolated solver and mutation jobs exclude setup from elapsed ticks and allocated bytes. Their CPU and collection windows also see reset.

### Ranges and paired changes

Worker ranges in µs. The screen applies to the ordered comparison A → B. Cost includes smaller repeatable losses. See the reverse pair for the full improvement test.

| Family / fixture | Contrast | Worker range A | Worker range B | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| terrain / adjacent / surface | F1 → F2 | 15.85–16.20 | 12.75–12.87 | -19.8 | 2.0 | lower |
| terrain / dense / surface | F1 → F2 | 5.79–5.92 | 5.73–5.85 | -1.1 | 1.1 | drift |
| terrain / interior / surface | F1 → F2 | 15.67–15.75 | 12.64–12.82 | -18.6 | 1.1 | lower |
| terrain / neighbors / surface | F1 → F2 | 29.12–29.26 | 23.62–24.83 | -18.7 | 4.6 | lower |
| terrain / ordinary / doorsMesh | F1 → F2 | 117.44–120.05 | 93.88–97.25 | -20.1 | 2.7 | lower |
| terrain / ordinary / initialMesh | F1 → F2 | 1355.18–1372.93 | 1149.88–1171.63 | -14.8 | 1.7 | lower |
| terrain / resident / complete | F1 → F2 | 224.26–229.58 | 225.73–229.77 | 0.1 | 1.6 | drift |
| terrain / resident / doorsMesh | F1 → F2 | 118.50–119.90 | 107.70–108.88 | -9.1 | 0.8 | open |
| terrain / resident / initialMesh | F1 → F2 | 1589.21–1613.86 | 1475.39–1489.26 | -7.7 | 1.6 | drift |
| terrain / seam / surface | F1 → F2 | 28.68–28.98 | 22.99–23.22 | -19.9 | 1.6 | drift |
| terrain / adjacent / surface | F3 → F2 | 14.51–14.66 | 12.75–12.87 | -11.4 | 1.0 | lower |
| terrain / dense / surface | F3 → F2 | 5.62–5.70 | 5.73–5.85 | 1.8 | 0.8 | band |
| terrain / interior / surface | F3 → F2 | 14.41–14.54 | 12.64–12.82 | -11.5 | 1.7 | lower |
| terrain / neighbors / surface | F3 → F2 | 26.83–27.28 | 23.62–24.83 | -12.0 | 4.6 | drift |
| terrain / ordinary / doorsMesh | F3 → F2 | 111.93–112.53 | 93.88–97.25 | -16.3 | 2.7 | lower |
| terrain / ordinary / initialMesh | F3 → F2 | 1283.28–1286.33 | 1149.88–1171.63 | -10.2 | 1.7 | lower |
| terrain / resident / complete | F3 → F2 | 235.81–241.17 | 225.73–229.77 | -4.7 | 0.9 | drift |
| terrain / resident / doorsMesh | F3 → F2 | 113.90–116.28 | 107.70–108.88 | -6.2 | 0.8 | drift |
| terrain / resident / initialMesh | F3 → F2 | 1528.05–1584.40 | 1475.39–1489.26 | -3.4 | 2.2 | drift |
| terrain / seam / surface | F3 → F2 | 25.85–26.38 | 22.99–23.22 | -12.0 | 0.7 | lower |

| Family / fixture | Contrast | Worker range A | Worker range B | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| thermal / room / advance | F2 → F2Word | 2.44–2.44 | 2.44–2.45 | 0.2 | 0.5 | band |
| thermal / room / heatReplay | F2 → F2Word | 49.83–50.29 | 42.82–43.25 | -14.1 | 1.0 | lower |
| thermal / room / reconcile | F2 → F2Word | 13.34–13.40 | 9.54–9.58 | -28.5 | 0.3 | lower |
| thermal / room / heatReplay | F2 → F2Word | 49.83–50.29 | 42.82–43.25 | -14.1 | 1.0 | lower |
| thermal / room / reconcile | F2 → F2Word | 13.34–13.40 | 9.54–9.58 | -28.5 | 0.3 | lower |
| thermal / room / advance | F2 → F2Word | 2.44–2.44 | 2.44–2.45 | 0.2 | 0.5 | band |
| thermal / room / advance | F2Word → F3Word | 2.44–2.45 | 2.43–2.44 | -0.1 | 0.5 | band |
| thermal / room / heatReplay | F2Word → F3Word | 42.82–43.25 | 43.31–43.58 | 1.4 | 1.0 | band |
| thermal / room / reconcile | F2Word → F3Word | 9.54–9.58 | 9.66–9.67 | 1.0 | 0.3 | band |

| Family / fixture | Contrast | Worker range A | Worker range B | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| play / build / game | F1 → F2 | 216.33–220.77 | 177.63–179.34 | -18.1 | 0.5 | lower |
| play / burst / game | F1 → F2 | 108.14–115.97 | 103.73–107.42 | -5.9 | 4.3 | band |
| play / dense / game | F1 → F2 | 133.99–135.83 | 118.61–119.59 | -11.9 | 1.4 | lower |
| play / explore / game | F1 → F2 | 222.72–223.25 | 211.60–216.39 | -4.4 | 0.8 | drift |
| play / far / game | F1 → F2 | 575.41–623.84 | 501.91–563.88 | -12.5 | 2.8 | lower |
| play / history / game | F1 → F2 | 42.65–43.51 | 32.06–33.50 | -22.9 | 2.4 | lower |
| play / static / game | F1 → F2 | 130.03–132.57 | 105.10–107.98 | -19.2 | 1.0 | lower |
| play / build / game | F2 → F3 | 177.63–179.34 | 207.85–212.60 | 17.8 | 0.6 | cost |
| play / burst / game | F2 → F3 | 103.73–107.42 | 93.28–94.85 | -11.3 | 4.8 | lower |
| play / dense / game | F2 → F3 | 118.61–119.59 | 125.89–144.10 | 10.1 | 1.4 | cost |
| play / explore / game | F2 → F3 | 211.60–216.39 | 264.65–274.96 | 24.8 | 3.1 | cost |
| play / far / game | F2 → F3 | 501.91–563.88 | 398.75–482.06 | -17.0 | 2.8 | lower |
| play / history / game | F2 → F3 | 32.06–33.50 | 40.84–42.04 | 25.5 | 2.8 | cost |
| play / static / game | F2 → F3 | 105.10–107.98 | 123.80–127.72 | 17.8 | 0.7 | cost |
| original / build / game | E1 → F2 | 228.22–231.06 | 178.42–179.20 | -21.9 | 0.3 | lower |
| original / burst / game | E1 → F2 | 107.05–108.84 | 101.96–103.29 | -5.5 | 5.4 | open |
| original / dense / game | E1 → F2 | 134.54–137.17 | 117.25–117.97 | -12.8 | 1.6 | lower |
| original / explore / game | E1 → F2 | 220.05–227.42 | 211.87–215.37 | -5.3 | 2.2 | band |
| original / far / game | E1 → F2 | 432.83–456.38 | 496.66–524.96 | 15.0 | 2.1 | cost |
| original / history / game | E1 → F2 | 44.02–44.32 | 32.52–33.05 | -26.1 | 1.4 | lower |
| original / static / game | E1 → F2 | 135.89–138.46 | 105.37–107.19 | -22.6 | 1.4 | lower |

### Separate synchronous diagnostic, µs

Each entry lists workers 1 / 2 / 3. These are consecutive, instrumented pre-window calls, 128 per gameplay loop and 1,024 per 65K writer. Short observations include startup and collection outliers. They do not establish rare-event safety.

| Replay | Model | p50 | p95 | p99 | Maximum |
| --- | --- | --- | --- | --- | --- |
| visible | F1 | 5.9 / 1.6 / 5.8 | 8.8 / 2.2 / 8.3 | 10.9 / 2.6 / 9.8 | 16.2 / 6304.7 / 12.8 |
| visible | F2 | 1.4 / 1.3 / 1.2 | 2.4 / 5.4 / 1.7 | 3.1 / 6.5 / 2.2 | 14911.3 / 5053.8 / 16404.6 |
| build | F1 | 244.6 / 228.0 / 229.3 | 252.7 / 238.2 / 237.8 | 261.9 / 244.6 / 252.4 | 268.6 / 248.7 / 253.1 |
| build | F2 | 207.6 / 215.3 / 188.5 | 215.8 / 220.0 / 195.3 | 306.4 / 227.8 / 201.5 | 309.1 / 238.7 / 220.7 |
| build | F3 | 238.4 / 216.8 / 219.6 | 245.3 / 226.1 / 225.1 | 254.9 / 230.5 / 239.6 | 290.7 / 233.2 / 254.9 |
| explore | F1 | 242.0 / 247.6 / 242.2 | 251.7 / 375.0 / 251.3 | 273.7 / 433.8 / 259.1 | 304.0 / 443.5 / 321.1 |
| explore | F2 | 213.6 / 218.1 / 214.5 | 357.6 / 364.6 / 219.2 | 368.5 / 573.2 / 221.5 | 370.2 / 1446.8 / 228.8 |
| explore | F3 | 259.6 / 264.6 / 263.2 | 267.2 / 270.5 / 268.1 | 274.1 / 273.3 / 272.4 | 276.0 / 280.9 / 273.5 |
| far | F1 | 626.5 / 635.5 / 576.1 | 647.3 / 652.0 / 593.1 | 685.8 / 656.2 / 612.0 | 689.1 / 721.6 / 623.9 |
| far | F2 | 569.5 / 512.5 / 501.7 | 591.1 / 585.6 / 513.7 | 603.7 / 702.5 / 544.1 | 714.7 / 879.1 / 545.4 |
| far | F3 | 401.5 / 404.3 / 404.0 | 410.2 / 445.2 / 414.3 | 458.1 / 471.1 / 426.2 | 458.4 / 472.2 / 438.2 |
| dense | F1 | 137.7 / 139.9 / 133.2 | 173.1 / 162.2 / 136.6 | 182.8 / 180.5 / 137.8 | 186.0 / 186.7 / 141.2 |
| dense | F2 | 120.7 / 122.5 / 118.8 | 155.6 / 151.0 / 123.2 | 161.7 / 162.0 / 124.0 | 166.6 / 168.1 / 129.5 |
| dense | F3 | 128.2 / 129.4 / 128.1 | 132.4 / 151.3 / 131.8 | 134.6 / 165.8 / 134.1 | 143.7 / 193.3 / 137.6 |
| history | F1 | 43.5 / 43.6 / 43.1 | 46.1 / 47.4 / 44.7 | 47.9 / 52.0 / 47.0 | 53.2 / 54.4 / 47.4 |
| history | F2 | 32.9 / 33.1 / 32.7 | 34.1 / 35.4 / 33.7 | 38.4 / 37.3 / 37.0 | 377.8 / 413.9 / 361.5 |
| history | F3 | 39.4 / 40.6 / 40.0 | 40.5 / 42.5 / 42.0 | 43.6 / 44.9 / 44.3 | 47.5 / 186.0 / 49.5 |
| static | F1 | 130.4 / 130.4 / 132.1 | 136.6 / 135.3 / 136.1 | 183.6 / 136.1 / 140.6 | 220.3 / 143.1 / 141.3 |
| static | F2 | 104.5 / 104.7 / 107.0 | 108.4 / 109.1 / 110.3 | 119.2 / 111.9 / 112.7 | 127.0 / 170.4 / 114.1 |
| static | F3 | 125.4 / 124.7 / 129.0 | 130.6 / 129.5 / 132.9 | 135.4 / 145.8 / 133.7 | 139.4 / 154.3 / 146.3 |
| burst | F1 | 113.0 / 116.3 / 110.0 | 119.9 / 147.0 / 116.1 | 122.6 / 171.2 / 122.0 | 412.1 / 444.3 / 410.4 |
| burst | F2 | 102.1 / 109.0 / 99.7 | 109.7 / 116.2 / 107.7 | 228.8 / 247.3 / 231.7 | 296.8 / 346.1 / 311.3 |
| burst | F3 | 85.4 / 85.8 / 85.3 | 89.6 / 89.4 / 89.8 | 91.8 / 94.3 / 93.7 | 465.4 / 467.4 / 478.7 |

## Ownership and retained observations

Measured managed bytes after collection, writer and current view together. The reader column drops the writer first. Traffic is cumulative allocation through initial publication. Values agree in both orders for these complete live comparisons. Calculated payload and directory omit headers. A reader shares its immutable data with the current writer, so adding their live deltas would double count it.

| Fixture | Roots | F1 live | F2 live | F2 reader | F2 traffic | F2 saving | Dense live | F3 live | F0 live |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| roots | 1 | 2896 | 2656 | 2256 | 5744 | 8.3% | 3432 | 3328 | 3744 |
| cluster | 1 | 2896 | 2656 | 2256 | 5744 | 8.3% | 3432 | 3328 | 3744 |
| roots | 16 | 7880 | 4328 | 3312 | 17440 | 45.1% | 16456 | 16280 | 14272 |
| cluster | 16 | 7880 | 4328 | 3312 | 17440 | 45.1% | 16456 | 16280 | 14272 |
| roots | 256 | 53944 | 18712 | 18312 | 217688 | 65.3% | 191160 | 212072 | 159904 |
| cluster | 256 | 50896 | 18496 | 18096 | 217472 | 63.7% | 188112 | 209520 | 156056 |
| roots | 4096 | 404896 | 205336 | 204936 | 3505392 | 49.3% | 2600352 | 3036128 | 1861144 |
| cluster | 4096 | 396496 | 205336 | 204936 | 3505392 | 48.2% | 2591952 | 3029968 | 1854984 |
| roots | 16384 | 1409896 | 795160 | 794760 | 12632120 | 43.6% | 10191720 | 11251416 | 6439184 |
| cluster | 16384 | 1403416 | 795160 | 794760 | 12632120 | 43.3% | 10185240 | 11246664 | 6434432 |
| roots | 65536 | 6656536 | 3154456 | 3154056 | 50974080 | 52.6% | 41783832 | 45958632 | 26597408 |
| cluster | 65536 | 6656536 | 3154456 | 3154056 | 50974080 | 52.6% | 41783832 | 45958632 | 26597408 |
| brick64 | 256 | 92856 | 57624 | 57224 | 256600 | 37.9% | 191160 | 212072 | 159904 |
| checker | 256 | 191160 | 155928 | 155528 | 217688 | 18.4% | 191160 | 212072 | 288976 |
| forest | 256 | 191160 | 155928 | 155528 | 217688 | 18.4% | 191160 | 212072 | 260256 |
| hole | 256 | 53944 | 18712 | 18312 | 217688 | 65.3% | 191160 | 212072 | 288928 |
| dense | 256 | 191160 | 155928 | 155528 | 217688 | 18.4% | 191160 | 212072 | 288928 |
| room | 256 | 191160 | 155928 | 155528 | 217688 | 18.4% | 191160 | 212072 | 272544 |
| ordinary | 32 | 30560 | 23456 | 21560 | 31400 | 23.2% | 30592 | 30336 | 32376 |
| resident | 4174 | 797544 | 600528 | 600128 | 3913968 | 24.7% | 2643360 | 3081936 | 1957704 |
| expanded | 4196 | 805432 | 605872 | 605472 | 3928928 | 24.8% | 2658752 | 3097248 | 1967816 |

The isolated 4K and 65K reductions are 49.3% and 52.6%. The latter saves 3,502,080 B or 53.44 B/site at that population. Incrementally between 4K and 65K it saves about 53.75 B per additional site. The matched sorted reader has 65,536 slots for 65,536 records. The dictionary reserves 110,336 slots (59.4% utilization). The calculated directory budgets are 3,147,776 and 6,622,208 B including the 2,048 B pointer table. Sorted entries use 24 B signed coordinates and 24 B descriptors. Actual live sorted ownership averages 48.13 B/site. F2 is 272 B above the historical restricted M4 total at each target, a cross-revision observation. F1 and F2 writer-only marginal cost at 65K is 400 B after trimming. The equivalent unbounded L2 and bounded E1 controls measure 9,975,368 and 6,656,536 B. Lean, Uniform and C measure 6,441,784, 24,681,544 and 3,678,536 B.

The ordinary world stores 41,305 occupied cells in 30 dense and two sparse regions. Relative to forced dense, F1 saves only 32 B. In the 4,174-root resident world 67 are dense, 1,024 singleton and 3,083 sparse. F2 payload is 307,650 B. With expanded lane fixtures the counts are 75, 1,038 and 3,083. These are percentages of **resident regions**, with many synthetic remote roots. The small forest tile, room, checker and seeded dense pattern use dense encodings for every root. One brick uses sparse and one missing cell uses inverted inline storage. Empty roots are absent. Full regions remain uniform. Coverage allocates separate gap words when needed and was tested independently. At 256 dense sites the F2 directory saving is diluted to 18.4%, below the sparse target. No claim of a universal dense cutoff.

### Lifecycle

The first growth diagnostic retained discarded return values across collection checkpoints. Its retired F2 reading was 1,010,776 B. Preserve [original histories](evidence/consolidation.1f/history/history1.jsonl) but use [isolated release](evidence/consolidation.1f/release/release1.jsonl) and [reverse](evidence/consolidation.1f/release/release2.jsonl) for lifetimes. The helper returns before collection. Selected first-order deltas in bytes follow. First-lane initialization can contribute 88 B. Publication includes staging settlement.

| Owner | Initialized | Staged 4096 | Published | One edit | Burst 16384 | Ordinary | Retired | Final scratch slots |
|---|---|---|---|---|---|---|---|---|
| F1 | 2488 | 2732272 | 404984 | 405016 | 1532416 | 1531304 | 1115504 | 3 |
| F2 | 2400 | 2732184 | 205416 | 205448 | 795272 | 795240 | 2664 | 3 |
| F3 | 2304 | 2732088 | 3036128 | 3039696 | 11341176 | 11340384 | 1598280 | 17519 |

Dictionary partition capacity can outlive every payload. F2 releases it on replacement. Staged peaks here are samples, not maximum simultaneous scratch. Allocation includes discarded staging planes. Process peaks include host and other owners. See memory and history logs for detailed accounts.

### Extra historical ownership at 4,096 roots

Eight held observations. Reclaimed is the difference after clearing the ring with writer still live. This avoids attributing changes to the newest state or released oracle buffers to historical storage. Raw net and added deltas can include such effects. Copies are emitted rows for F2, prior bucket populations for F1. Frozen payload bytes exclude headers, inline data and old shared arrays. F3 copy instrumentation unavailable.

| Scene | F1 reclaimed | F2 reclaimed | F3 reclaimed | F2 copies | F2 payload B | F2 traffic B |
| --- | --- | --- | --- | --- | --- | --- |
| repeat | 26816 | 23936 | 28544 | 128 | 16 | 29184 |
| same | 26688 | 23808 | 28544 | 128 | 32 | 29312 |
| different | 30288 | 24192 | 31184 | 136 | 32 | 29696 |
| cluster | 29192 | 26312 | 28544 | 128 | 2832 | 29952 |
| spread | 1789424 | 1132352 | 2518128 | 21888 | 4096 | 2704704 |
| cancel | 26688 | 23808 | 28544 | 128 | 0 | 29056 |
| stream | 37248 | 26688 | 33984 | 188 | 0 | 31936 |
| convert | 28832 | 25952 | 28544 | 128 | 2048 | 29056 |
| gap | 28832 | 25952 | 32296 | 128 | 2048 | 33344 |
| sustained | 28024 | 24784 | 29336 | 17508 | 2048 | 3789504 |

| Held | F1 repeated | F2 repeated | F1 distributed | F2 distributed |
| --- | --- | --- | --- | --- |
| 0 | 0 | 0 | 0 | 0 |
| 1 | 3368 | 3008 | 220184 | 145640 |
| 2 | 6704 | 5984 | 432176 | 283088 |
| 4 | 13408 | 11968 | 864352 | 566176 |
| 8 | 26816 | 23936 | 1789424 | 1132352 |

Eight-step mutation checks compare every affected point in every held view after every publication. Sustained uses 1,024 edits and the last eight readers. Conversion toggles 512 clustered cells, gap toggles unavailable support, cancellation writes then restores, stream inserts and removes. Cancelled staging still publishes. In the distributed case releasing eight F2 views reclaims 657,072 B less than F1 because those views held less storage. For one touched partition, sharing plus the common pointer table limits the difference.

## Mutation and stability

### Original M4 scratch confound

| Case | Operation | M4 | Fixed |
| --- | --- | --- | --- |
| single | visible | 443.34 | 478.96 † |
| 1 | build | 364.34 | 333.99 |
| 256 | build | 33604.70 † | 31498.11 † |
| 4096 | build | 984575.00 | 866600.00 |

Times above in ns. Fixed here means corrected M4. The original allocates a redundant plane per freeze. Moving its initializer removes exactly 536 B from a one-cell visible edit (3,392 → 2,856 B) and 2,195,456 B from 4K construction (5,864,120 → 3,668,664 B). Output and retained state agree across 40 random edit rounds. The 4K median paired change −10.45% fails twice the 11.10% duplicate noise gate. Do not credit that time to either directory.

### Freshly prepared writers, ns per visible edit

| Case | Operation | F1 | F2 |
| --- | --- | --- | --- |
| 256 | visible | 316.02 | 292.12 |
| 256 | retained | 336.89 | 311.62 |
| 256 | stream | 443.93 | 416.21 |
| 256 | ring | 336.57 | 309.46 |
| 1024 | visible | 342.86 | 314.72 |
| 1024 | retained | 404.93 | 384.45 |
| 1024 | stream | 482.56 | 456.40 |
| 1024 | ring | 366.23 | 337.92 |
| 4096 | visible | 380.86 | 341.38 |
| 4096 | retained | 699.26 | 652.75 |
| 4096 | stream | 676.93 | 525.93 |
| 4096 | ring | 400.71 | 363.27 |
| 8192 | visible | 492.85 | 397.66 |
| 8192 | retained | 810.80 | 728.17 |
| 8192 | stream | 812.12 | 639.45 |
| 8192 | ring | 509.93 | 413.11 |
| 16384 | visible | 590.38 † | 440.01 |
| 16384 | retained | 1167.75 | 1041.22 |
| 16384 | stream | 1056.97 | 779.31 |
| 16384 | ring | 628.25 | 473.86 |
| 32768 | visible | 945.98 † | 606.73 |
| 32768 | retained | 2018.72 | 1724.50 † |
| 32768 | stream | 2016.83 | 1048.13 † |
| 32768 | ring | 983.43 | 627.86 |
| 65536 | visible | 1557.89 | 903.59 |
| 65536 | retained | 3712.82 | 3158.17 |
| 65536 | stream | 2807.86 | 1616.07 |
| 65536 | ring | 1549.00 | 928.86 |

| Family / fixture | Contrast | Worker range A | Worker range B | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| steady / sites1024 / visible | F1 → F2 | 0.33–0.35 | 0.31–0.32 | -8.0 | 1.6 | band |
| steady / sites16384 / visible | F1 → F2 | 0.58–0.62 | 0.43–0.45 | -23.8 | 5.0 | drift |
| steady / sites256 / visible | F1 → F2 | 0.31–0.32 | 0.29–0.30 | -7.6 | 2.3 | band |
| steady / sites32768 / visible | F1 → F2 | 0.93–0.97 | 0.60–0.61 | -35.9 | 2.0 | drift |
| steady / sites4096 / visible | F1 → F2 | 0.37–0.38 | 0.34–0.35 | -9.2 | 1.7 | open |
| steady / sites65536 / retained | F1 → F2 | 3.69–3.74 | 3.06–3.20 | -14.9 | 3.4 | lower |
| steady / sites65536 / ring | F1 → F2 | 1.47–1.55 | 0.93–0.93 | -40.0 | 2.7 | lower |
| steady / sites65536 / stream | F1 → F2 | 2.65–2.82 | 1.58–1.65 | -41.2 | 2.5 | lower |
| steady / sites65536 / visible | F1 → F2 | 1.53–1.58 | 0.88–0.92 | -42.7 | 2.5 | lower |
| steady / sites8192 / visible | F1 → F2 | 0.48–0.49 | 0.39–0.40 | -18.8 | 11.3 | open |

Ranges above in µs. Separate workers isolate construction timing. Fresh independent writers for every size, mode and model remain live within a worker, sharing GC and process caches. Within a lane the writer persists across windows. Pre-window continuous samples and timing windows have distinct collection exposure. At 65K the same one-site edit copies 275 records for both. F1 allocates 20,488 B and F2 16,080 B. Their primary windows report 59/0/0 and 77/0/0 collections, 17.39 and 21.31 ms total pauses and up to 28.19 MB process LOH after collections. The amount of work in fixed windows differs. Zero gen2 in these windows cannot rule out long pauses. In the separate first F2 sample a 14.91 ms maximum coincides with a run containing a gen2 collection. No causal event trace.

The retained construction control leaves 75,431 staging slots instead of three. Clearing that capacity adds about 2.15 µs for F1 and 2.25 µs for F2 per edit with unchanged copy population and allocation. At high residency this is larger than the directory gap. Allocation bursts, shared process history and collection timing remain credible sources of instability. The previous 1E outliers cannot be attributed uniquely to staging, scheduling, cache behavior or GC. No reliable sign crossover for local edits. Both 16K and 32K F1 visible lanes drift. The 65K result stands on its own.

### Changed batches at 4K residency, µs per request

| Case | Operation | F1 | F2 | Dense | F3 | F0 |
| --- | --- | --- | --- | --- | --- | --- |
| batch1 | acquire | NaN | NaN | NaN | NaN | NaN |
| batch1 | stage | NaN | NaN | NaN † | NaN | NaN |
| batch1 | publish | NaN | NaN | NaN † | NaN | NaN |
| batch1 | visible | NaN | NaN | NaN | NaN † | NaN |
| batch64 | stage | NaN | NaN | NaN | NaN | NaN |
| batch64 | publish | NaN | NaN | NaN | NaN | NaN |
| batch64 | visible | NaN | NaN | NaN | NaN | NaN |
| batch256 | stage | NaN | NaN | NaN | NaN | NaN |
| batch256 | publish | NaN | NaN | NaN | NaN | NaN |
| batch256 | visible | NaN | NaN † | NaN | NaN | NaN |

Acquisition returns one observation. Stage and publish use reset outside the timed interval and include clock overhead. Visible is independently measured from first Set to published revision. No adding isolated phases. At 64 sites F3 publication is substantially cheaper and its full visible result also benefits. F2 sorts staged changes by partition and key, then merges exactly sized arrays. At one site it avoids full sorting. At larger sizes its staging and merge costs can consume the savings from tighter copies.

### Complete transient ownership, ms

| Case | Operation | F1 | F2 |
| --- | --- | --- | --- |
| 256 | construct | NaN † | NaN |
| 256 | lifetime | NaN | NaN |
| 1024 | construct | NaN | NaN |
| 1024 | lifetime | NaN | NaN † |
| 4096 | construct | NaN † | NaN |
| 4096 | lifetime | NaN † | NaN |
| 8192 | construct | NaN | NaN † |
| 8192 | lifetime | NaN † | NaN † |
| 16384 | construct | NaN † | NaN |
| 16384 | lifetime | NaN † | NaN |
| 32768 | construct | NaN † | NaN † |
| 32768 | lifetime | NaN † | NaN † |
| 65536 | construct | NaN † | NaN † |
| 65536 | lifetime | NaN † | NaN |

Construction populates and publishes a new writer. Lifetime adds 32 ordinary edits and reads, a 256-root burst, retirement and a historical read before dropping references. Immediate GC reclamation is outside that timing. The high-residency lifetimes drift, so do not substitute the steady result for this question. At 256 roots the full F2 transient replay costs 40.58 µs more. At 1,024 roots setup costs 53.43 µs extra. This is material for repeatedly rebuilt owners.

**Analytical illustrations.** At 65K the observed steady visible saving of 654 ns per edit buys roughly 93 additional matched failed lookups at the measured 7.07 ns miss penalty. At the 1,024-site setup difference, about 1,900 edits at the observed 28 ns gap would pay for sorting. The edit gap lies inside the equivalence band there, so the latter is especially uncertain. These arithmetic illustrations omit cache and GC interactions. There is no experimentally located lifetime crossover or exchange rate for memory.

## Ordinary reads and traversal

### Points and directory, ns/query

| Case | Operation | F1 | F2 | F3 | E1 |
| --- | --- | --- | --- | --- | --- |
| 256 | random | 31.84 | 22.71 | 18.65 | 19.59 |
| 256 | miss | 22.39 | 19.57 | 8.90 | 13.99 |
| 256 | same | 29.07 | 24.14 | 17.95 | 17.42 |
| 256 | moving | 29.69 | 22.50 | 18.32 | 18.23 |
| 256 | find | 26.79 | 18.00 | — | — |
| 256 | local | 3.72 | 3.81 | — | — |
| 4096 | random | 37.30 | 29.08 | 20.70 † | 22.28 |
| 4096 | miss | 31.73 | 29.23 | 12.23 † | 18.85 |
| 4096 | same | 28.89 | 24.04 | 17.92 | 17.52 |
| 4096 | moving | 30.71 | 25.70 | 18.94 | 18.88 |
| 4096 | find | 32.60 | 24.43 | — | — |
| 4096 | local | 3.81 | 3.66 † | — | — |
| 65536 | random | 41.68 | 39.92 | 23.28 | 24.91 |
| 65536 | miss | 34.44 | 41.51 | 13.74 | 20.82 |
| 65536 | same | 28.94 | 33.06 | 17.93 | 17.97 |
| 65536 | moving | 31.17 | 32.53 | 19.32 | 19.19 |
| 65536 | find | 37.05 | 33.73 | — | — |
| 65536 | local | 3.78 | 3.71 | — | — |

Find includes the resolved block count. Local bypasses the directory. The isolated find median at 256 favors F2 but one process flips direction, so the isolated estimate alone fails the screen. Random matched hits favor F2 at 256 and 4K and fall in band at 65K. Matched repeated reads and failures regress materially at 65K as binary search spans larger partitions. The full native controls beat the matched dictionary. The matched implementation branches between maps and rows and returns a 24 B descriptor. Original E1 has a dedicated dictionary path. Code shape matters independently of the logical partition count. There is no cache-miss or JIT disassembly evidence isolating the cause.

| Case | Operation | F1 | F2 | F3 | E1 | L0 | C |
| --- | --- | --- | --- | --- | --- | --- | --- |
| checker | X | 28.90 | 20.60 | 17.99 † | 17.51 † | 17.52 | 31.48 |
| checker | Y | 28.63 | 20.67 | 17.93 | 17.40 | 17.47 | 31.27 |
| checker | Z | 28.75 | 20.66 | 17.87 | 17.40 | 17.44 | 31.27 |
| checker | repeat | 28.94 | 20.57 | 17.76 | 17.54 † | 17.46 | 31.52 |
| checker | neighbors | 28.73 | 20.65 | 17.86 | 17.62 | 17.46 | 31.43 |

### Supplementary direct reads without the observation wrapper, ns

| Case | Operation | E1 | F1 | F2 | M4 |
| --- | --- | --- | --- | --- | --- |
| 256 | random | 19.01 | 31.26 | 21.91 | 22.09 |
| 256 | coherent | 18.00 | 29.62 | 22.09 | 22.01 |
| 256 | miss | 13.92 | 22.07 | 19.25 | 17.08 |
| 4096 | random | 21.64 | 36.69 | 28.91 | 28.35 |
| 4096 | coherent | 18.73 | 30.53 | 25.19 | 25.68 |
| 4096 | miss | 18.67 | 31.08 | 28.71 | 28.71 |
| 65536 | random | 23.46 | 41.65 | 37.84 | 38.04 |
| 65536 | coherent | 19.02 | 30.96 | 31.90 | 32.99 |
| 65536 | miss | 19.74 † | 34.24 | 39.63 | 40.33 |

This separate family tests the original restricted sorted M4 and the original E1. All M4 → F2 direct contrasts pass the equivalence band except the 256-site miss (about +2.17 ns). The historical key mixer differs. Comparing F2 only to F1 would hide a 14.38 ns 65K random lookup cost relative to original E1. Against an application doing a million independent random reads, that differential projects to about 14.4 ms additional work. It does not predict the building replay.

### Regional evidence, ns/request

| Case | Operation | F1 | F2 | Dense | F3 |
| --- | --- | --- | --- | --- | --- |
| checker | point | 28.40 | 20.58 | 28.77 | 18.33 |
| checker | class4 | 67.85 | 61.05 | 67.75 | 76.40 |
| checker | class8 | 68.24 | 61.35 | 68.29 | 67.61 |
| checker | class16 | 65.63 | 58.93 | 65.60 | 55.47 |
| checker | presence | 61.12 | 52.02 | 61.12 | 42.62 |
| checker | count | 69.28 | 61.32 | 69.06 | 45.59 |
| checker | aligned | 52.07 | 44.81 | 52.04 | 56.78 |
| checker | copy1 | 148.86 | 141.95 | 148.53 | 66.43 |
| checker | copy16 | 170.93 | 164.02 | 170.85 | 79.38 |
| checker | copy512 | 617.20 | 545.05 | 550.69 | 291.70 |
| checker | physical | 1880.64 | 1865.99 | 1837.56 | — |
| single | point | 28.85 | 20.96 | 28.57 | 17.96 |
| single | class4 | 71.02 | 63.75 | 69.06 | 76.65 |
| single | class8 | 71.40 | 62.88 | 69.19 | 67.51 |
| single | class16 | 66.16 | 58.89 | 66.05 | 56.07 |
| single | presence | 60.98 | 53.09 | 61.04 | 42.80 |
| single | count | 80.52 | 73.10 | 68.92 | 45.50 |
| single | aligned | 53.36 | 45.56 | 51.80 | 56.39 |
| single | copy1 | 359.21 | 353.59 | 351.39 | 74.86 |
| single | copy16 | 363.13 | 352.67 | 349.84 | 74.63 † |
| single | copy512 | 360.00 † | 354.33 | 350.76 | 74.45 † |
| single | physical | 76.91 | 71.02 | 67.34 | — |
| brick64 | point | 37.63 | 28.11 | 28.33 | 18.21 |
| brick64 | class4 | 76.22 | 66.78 | 68.23 | 76.80 |
| brick64 | class8 | 74.86 | 65.11 | 68.61 | 68.56 |
| brick64 | class16 | 66.18 | 59.53 | 65.51 | 55.07 |
| brick64 | presence | 91.48 | 82.75 | 60.82 | 42.75 |
| brick64 | count | 149.33 | 140.90 | 68.87 | 45.51 |
| brick64 | aligned | 81.67 | 72.94 | 51.88 | 56.40 |
| brick64 | copy1 | 223.18 | 212.17 | 148.57 | 66.28 |
| brick64 | copy16 | 255.74 | 248.22 | 183.44 | 79.95 |
| brick64 | copy512 | 475.19 | 463.27 | 397.34 † | 131.11 |
| brick64 | physical | 594.64 † | 583.92 | 504.90 | — |
| mixed | point | 28.78 | 20.44 | 28.64 | 18.66 |
| mixed | class4 | 66.70 | 59.61 | 66.73 | 81.25 |
| mixed | class8 | 67.02 | 59.39 | 67.52 | 63.54 |
| mixed | class16 | 66.15 | 58.56 | 65.56 | 55.58 |
| mixed | presence | 60.99 | 52.07 | 61.06 | 42.34 |
| mixed | count | 73.25 | 64.01 | 72.90 | 48.19 |
| mixed | aligned | 52.36 | 44.49 | 52.34 | 62.10 † |
| mixed | copy1 | 150.09 | 142.85 | 151.25 | 66.82 |
| mixed | copy16 | 173.64 | 164.56 | 172.41 | 77.97 |
| mixed | copy512 | 555.98 | 560.10 | 552.60 | 293.79 † |
| mixed | physical | 1882.89 | 1851.46 | 1869.06 | — |
| forest | point | 28.81 | 20.31 | 28.65 | 18.48 |
| forest | class4 | 68.79 | 60.82 | 68.55 | 76.97 |
| forest | class8 | 68.60 | 60.66 | 68.82 | 68.56 |
| forest | class16 | 65.80 | 58.97 | 65.76 | 55.87 |
| forest | presence | 61.25 | 52.32 | 61.00 | 44.00 |
| forest | count | 69.04 | 61.76 | 69.05 | 46.22 |
| forest | aligned | 51.53 | 44.59 | 52.56 | 56.55 |
| forest | copy1 | 197.63 | 190.43 | 197.98 † | 68.55 |
| forest | copy16 | 342.07 | 334.29 | 340.75 | 88.72 |
| forest | copy512 | 377.29 | 370.31 | 376.23 † | 101.53 |
| forest | physical | 281.19 | 277.40 | 285.88 | — |

| Case | Operation | F1 | F2 | Dense | F3 |
| --- | --- | --- | --- | --- | --- |
| inside | mask | 354.42 | 284.92 | 301.93 | 1267.25 |
| one | mask | 352.50 | 278.12 | 303.75 | 1268.23 |
| two | mask | 352.05 | 279.50 | 305.10 | 1276.16 |
| three | mask | 329.74 | 266.06 | 300.99 | 1262.15 |
| negative | mask | 341.96 | 269.49 † | 304.97 | 1277.32 |

Presence, exact count and ordered copies use 8³ requests. Physical output is an unordered occupied-only diagnostic. Prefix proofs reflect the examined row or plane, so a truncated result is never promoted to exact completion. Direct aligned singleton and dense masks are cheap for F2. Sparse exception reconstruction has a real price. With the 64-cell brick, F1 count costs 149.33 ns versus 68.87 ns forced dense. F3 is particularly strong for ordered output and early presence. Its aligned 4³ adapter gathers plane fragments. Offset F3 uses 64 points and should not be treated as a native mask kernel. Both ordinary lanes assemble at most eight overlapping words, preserving XYZ independent of storage and unknown support across seams.

### Rays

Short query ns. Any-hit has a native early positive proof for F1/F2. F3 uses its native closest walker with proof conversion. An occupied candidate after a gap proves existence while closest remains unresolved.

| Case | Operation | F1 | F2 | F3 |
| --- | --- | --- | --- | --- |
| signed | X | 387.58 | 381.34 | 303.49 |
| signed | XAny | 386.25 | 380.93 | 301.95 |
| signed | random | 477.28 | 469.41 | 346.88 |
| signed | edge | 155.91 | 149.18 | 134.68 |
| signed | corner | 429.23 | 425.89 | 316.58 |
| checker | X | 139.79 | 131.10 | 126.40 |
| checker | XAny | 149.72 | 141.61 | 127.29 |
| checker | random | 156.90 | 148.85 | 135.40 |
| checker | edge | 150.34 | 142.91 | 133.73 |
| checker | corner | 164.29 | 162.99 | 156.44 |
| tunnel | X | 381.03 | 374.63 | 302.37 |
| tunnel | XAny | 380.27 | 371.97 | 301.77 |
| tunnel | random | 159.25 | 152.48 | 128.40 |
| unknown | X | 366.98 | 356.09 | 290.75 |
| unknown | XAny | 374.27 | 365.40 | 292.99 |
| unknown | random | 463.03 | 456.12 † | 349.64 |
| isolated | X | 385.38 | 379.09 | 301.69 |
| isolated | XAny | 384.80 † | 378.23 † | 301.10 |
| isolated | random | 478.92 | 468.21 | 344.60 |
| isolated | edge | 156.28 | 156.19 | 133.47 |
| isolated | corner | 428.80 | 418.12 | 317.90 |

Long closest µs. The last digit denotes direct 0, resident envelope 1 or envelope plus 1,024 m summary 2. F30 is native fixed. Controlled origins compare an outside approach to an interior gap with an off-ray resident near the start.

| Case | Operation | F10 | F11 | F12 | F20 | F21 | F22 | F30 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| approach16 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| gap16 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| approach256 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| gap256 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| approach4096 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| gap4096 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN † |
| approach65536 | cast | NaN | NaN † | NaN | NaN | NaN | NaN | NaN |
| gap65536 | cast | NaN | NaN | NaN | NaN | NaN | NaN | NaN |
| approach1048576 | cast | NaN | NaN | NaN | NaN | NaN † | NaN | NaN † |
| gap1048576 | cast | NaN | NaN † | NaN | NaN | NaN | NaN † | NaN |

Index build and maintenance at 4,096 sites, µs per call.

| Case | Operation | F10 | F11 | F12 | F20 | F21 | F22 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| index | buildIndex | NaN † | NaN † | NaN † | NaN † | NaN † | NaN † |
| index | neutral | NaN † | NaN † | NaN † | NaN † | NaN † | NaN † |
| index | membership | NaN | NaN | NaN | NaN † | NaN | NaN |

The 1,048,576 m gap takes 65,537 direct region probes. A bounding box cannot remove an interior gap. Coarse work skips empty spans, though F2’s longest accelerated sample drifts. In the direct gameplay loops repeated 65 km misses can outweigh local publication savings. Build timings include population and drift. Neutral publication retains membership by reference. Alternating leftmost insertion and removal charges summary copying and envelope rescans. F2 coarse maintenance costs about 25 µs per call in this fixture. Keep acceleration optional, with separate end-to-end validation before enabling it.
