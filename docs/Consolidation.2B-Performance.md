# Consolidation.2B | Timing, memory and fidelity

[Review](Consolidation.2B.md) · [Frozen plan](Consolidation.2B-plan.md) · [Dashboard](evidence/consolidation.2b/index.html) · [Summary](evidence/consolidation.2b/summary.csv) · [Workers](evidence/consolidation.2b/workers.csv) · [2B screens](evidence/consolidation.2b/screens.csv)

## Reading the evidence

One Ryzen 7 7800X3D under Windows 10 Pro, .NET 11.0.1, SDK 11.0.101. [Configuration](evidence/consolidation.2b/Research/machine.json). Scalar optimized Release, workstation concurrent GC, tiering and PGO off. Three fresh workers per timed family. Each performed two warmups and a 10 ms pilot followed by five windows targeting 15 ms. Rotated, reversed orders and identical duplicates. Report median of worker medians. Percentages use paired workers. Noise is the largest duplicate deviation. GC counts below sum measured windows over three workers. Do not add inclusive and isolated times. First-call windows, CPU, LOH, pauses and all duplicates remain in the archive.

† excludes drift above 20% in a primary or duplicate. Five of 95 primary rows excluded. Require consistent direction, >10% median saving, >2× noise, >2 clock ticks per batch and >1 ns per primitive or >1 µs per complete job. Equivalence requires every change within 10% with noise ≤5%. Investigate consistent losses above 5% and noise. Use screens.csv for 2B decisions. The shared pairs.csv reporter uses historical floors. Some contrasts have different behavior and can only describe costs.

## 1. Empty exterior and publication demand

Complete 12-update jobs include construction, binding, source activation, eight emitting steps, removal, four more steps and requested publication. Each step advances 0.025 s. Roof closes after step eight. Full scans all exterior faces. Skip checks for a disconnected roof and reads exterior mass until the first nonzero cell. Wall ports are always processed. Each and Fourth indicate publication frequency.

| Fixture | Operation | Model | Median ns | Worker range ns | B/op | Noise % | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| roof | replay | FullEach | 3239760.00 | 3239540.0–3277940.0 | 2540163.2 | 3.0 | 45/45/45 |
| roof | replay | SkipEach | 3244640.00 | 3231640.0–3273520.0 | 2540163.2 | 1.6 | 45/45/45 |
| walls | replay | FullEach | 4459525.00 | 4392650.0–4524700.0 | 3342704.0 | 3.3 | 38/38/38 |
| walls | replay | SkipEach | 2630666.67 | 2588266.7–2642866.7 | 3342869.3 | 3.0 | 58/58/58 |

The wall-only case improves by 41.1% paired (4.460 to 2.631 ms). The wet roof stays in band at +0.15%. In the separate [16-step proof](evidence/consolidation.2b/alignment/proof1.jsonl), reference wall work counted 755,712 contacts. Skip counted 2,048 port tiles plus 262,144 mass checks. These operations differ. On roof closure the remaining plume forced continued processing. Both paths counted 753,792 contacts and skipped zero steps. No cells, outlet rates, inventories or shared-time histories differed in the checked cases.

| Fixture | Operation | Model | Median ns | Worker range ns | B/op | Noise % | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| walls | replay | FullEach | 4434775.00 | 4423700.0–4607850.0 | 3342704.0 | 0.5 | 37/37/37 |
| walls | replay | FullFourth | 3587000.00 | 3512000.0–3619140.0 | 1444270.4 | 4.2 | 21/21/21 |
| walls | replay | SkipEach | 2681433.33 | 2664750.0–2683616.7 | 3342704.0 | 1.2 | 56/56/56 |
| walls | replay | SkipFourth | 1733322.22 | 1704655.6–1741122.2 | 1444292.4 | 1.7 | 34/34/34 |

A separate factorial comparison gives 20.8% lower time for fewer publications, 39.9% for the exterior guard and **61.6% combined** against FullEach. Allocation falls from 3.34 MB to 1.44 MB per replay (57%). Even after skipping exterior work, reduced demand saves 35.4% paired. The consumer receives three frames instead of twelve, with up to three intervening updates invisible. This change requires agreement on observation age. Earlier [1B](Consolidation.1B-Environment.md) reduced 40 to 5 Hz, saving 77.25% of allocation on a different integrated workload. No extrapolation between scenes.

## 2. Analytical directional shelter

[Implementation](../scripts/Consolidation2B/Exposure.cs). The west boundary supplies +X wind to a 16 × 16 slice. Each of 16 lines stores first unknown and first solid. A known blocker proves direct shelter even with a gap. Else a preceding gap gives unresolved. Ray uses Next Any from the cell center to the west edge. Prepare constructs all 16 lines each pass. Cached excludes construction. Time is ns per whole pass. One lookup always targets the first cell, 256 cover the slice and 2,048 repeat it eight times.

| Fixture | Lookups | Direct ns | Prepare + read ns | Cached ns | Prepare paired % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| empty | 1 | 97.6 | 2412.0 | 19.3 | 2370.9 | cost |
| empty | 2048 | 160823.4 | 7613.9 | 5223.0 | -95.3 | lower |
| empty | 256 | 20301.9 † | 3067.6 | 668.4 | -84.7 | drift |
| gap | 1 | 126.8 | 3066.3 | 19.3 | 2307.7 | cost |
| gap | 2048 | 354341.9 | 8213.0 | 5269.3 | -97.7 | lower |
| gap | 256 | 44679.5 | 3680.1 | 668.1 | -91.7 | lower |
| opening | 1 | 131.3 | 3264.7 | 19.4 | 2402.3 | cost |
| opening | 2048 | 425588.9 | 8215.0 | 4945.1 | -98.1 | lower |
| opening | 256 | 53324.5 | 3900.9 | 624.7 | -92.7 | lower |
| posts | 1 | 132.2 | 4333.6 | 19.4 | 3178.8 | cost |
| posts | 2048 | 457290.9 | 9386.4 | 5136.2 † | -97.9 | lower |
| posts | 256 | 57388.5 | 4949.3 | 650.2 | -91.3 | lower |
| sealed | 1 | 140.0 | 219.3 | 19.2 | 57.3 | cost |
| sealed | 2048 | 332013.0 | 4550.8 | 4377.3 | -98.6 | lower |
| sealed | 256 | 42215.7 | 756.8 | 558.3 | -98.2 | lower |
| wall | 1 | 131.6 | 2942.9 | 19.4 | 2147.3 | cost |
| wall | 2048 | 415281.1 | 7745.1 | 4834.3 | -98.1 | lower |
| wall | 256 | 51550.2 | 3544.1 | 613.4 | -93.1 | lower |

Preparing for a single demand loses on all six scenes. In the opening scene preparation plus 256 lookups takes 3.90 µs versus 53.32 µs direct. With 2,048 requests all six preparation comparisons clear the screen. These points bound an observed change of preference, without locating a precise crossover. Edits require discarding the affected observation. No incremental repair timed.

| Scene | Directly exposed / 256 | Unknown | Central lines lit / 2 | Exterior lines lit / 4 |
| --- | --- | --- | --- | --- |
| Empty | 256 | 0 | 2 | 4 |
| Sealed | 0 | 0 | 0 | 0 |
| Wall | 136 | 0 | 0 | 4 |
| Opening | 156 | 0 | 2 | 4 |
| Posts | 226 | 0 | 1 | 4 |
| Gap | 64 | 192 | 0 | 0 |

Counts include solid positions in the grid denominator. Central and exterior counts sample only the last column. All 1,536 proofs matched literal prefix accumulation and rays. For this binary model the result is either incident speed, zero or unavailable, so identical flags imply zero absolute and relative speed error on defined values. No leakage inside the closed fixture. Clearing restored all lines and held views retained old proofs. Participation here means exposed lines, never particle throughput. No evidence for oblique continuity, redirection, wake recovery, speed concentration, arbitrary origins or fluid fidelity.

## 3. Boundary costs

| Fixture | Operation | Model | Median ns | Worker range ns | B/op | Noise % | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| air | face | Array | 17.20 | 17.2–17.3 | 0.0 | 0.8 | 0/0/0 |
| air | face | Public | 17.15 | 17.1–17.2 | 0.0 | 0.4 | 0/0/0 |
| air | prepare | Original | 155.89 | 154.4–161.1 | 392.0 | 1.2 | 12/3/0 |
| air | prepare | Public | 154.33 | 149.7–154.4 | 448.0 | 1.0 | 10/0/0 |
| geometry | sample | Convert | 20.71 | 20.6–23.1 | 0.0 | 1.3 | 0/0/0 |
| geometry | sample | Local | 13.30 | 13.3–14.5 | 0.0 | 1.1 | 0/0/0 |
| geometry | sample | Native | 20.85 | 20.8–23.4 | 0.0 | 0.7 | 0/0/0 |
| heat | acquire | Current | 17.01 | 17.0–17.1 | 0.0 | 1.0 | 0/0/0 |
| heat | average | Current | 2138.93 | 2131.0–2190.1 | 0.0 | 1.9 | 0/0/0 |
| heat | publish | Current | 18.07 | 17.9–18.2 | 0.0 | 1.4 | 0/0/0 |
| heat | sample | Abstract | 10.55 † | 10.4–10.6 | 0.0 | 1.7 | 0/0/0 |
| heat | sample | Batch | 8.50 | 8.5–8.6 | 0.0 | 3.1 | 0/0/0 |
| heat | sample | Native | 7.99 | 8.0–8.0 | 0.0 | 1.7 | 0/0/0 |
| identity | address | Dyadic | 2.58 | 2.6–2.6 | 0.0 | 1.0 | 0/0/0 |
| identity | address | Floor | 0.64 | 0.6–0.6 | 0.0 | 0.4 | 0/0/0 |
| identity | address | Lattice | 21.52 | 21.5–21.9 | 0.0 | 3.1 | 0/0/0 |
| objects | query | Scan | 306.88 | 305.6–307.0 | 0.0 | 2.2 | 0/0/0 |
| wind | sample | Native | 19.68 | 19.6–19.7 | 0.0 | 2.3 | 0/0/0 |
| wind | sample | Scalar | 0.71 | 0.7–0.7 | 0.0 | 0.9 | 0/0/0 |

Samples and addresses normalize batches of 128. Some single-call results sit near the roughly 17 ns timer and delegate overhead. Array and public face reads and the two-cell projection are in band. Original copies the mutable link input for each solve. Public construction adds 56 B of allocation for independent ownership. No equivalent retained mutable graph was measured. The test establishes a narrow boundary, without establishing large projection cost.

Native thermal reads took 8.0 ns. Batching is in band. The abstract path includes a bounds check and nullable interpretation. Drift rules out a dispatch ranking. Local Next reuse saves 36.3% on one coherent root. Convert computes integer coordinates in-loop, while Native uses prebuilt addresses. They are in band in this case. Floor and Dyadic return only one index. Lattice also produces an address and bounds. Scalar wind is a constant-add lower bound. Neither comparison establishes equivalent general functionality.

## 4. Optional influence costs

| Fixture | Operation | Model | Median ns | Worker range ns | B/op | Noise % | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- | --- |
| air | transfer | Recreate | 158.49 | 155.5–162.3 | 448.0 | 8.5 | 6/4/0 |
| air | transfer | Reuse | 19.92 | 19.9–20.1 | 0.0 | 1.1 | 0/0/0 |
| heat | build | Standalone | 715.25 † | 418.8–873.6 | 12912.0 | 65.4 | 118/9/1 |
| room | build | Off | 333891.11 | 333488.9–341875.0 | 974204.9 | 7.1 | 114/114/114 |
| room | edit | Toggle | 133433.63 | 132816.8–135953.2 | 32760.0 | 1.7 | 1/0/0 |
| room | replay | Both | 4615425.00 | 4553975.0–4720400.0 | 4100376.0 | 4.5 | 44/44/43 |
| room | replay | Degrees | 3163660.00 | 3141520.0–3305580.0 | 4047216.0 | 4.2 | 58/58/56 |
| room | replay | Draft | 3297220.00 | 3205100.0–3308420.0 | 4051692.8 | 2.1 | 53/53/51 |
| room | replay | Heat | 3023816.67 | 2958950.0–3058280.0 | 3691310.4 | 2.2 | 55/55/54 |
| room | replay | Off | 3153100.00 | 2954866.7–3447320.0 | 3690549.3 | 15.4 | 50/50/50 |
| room | replay | Wind | 3230520.00 | 3165860.0–3299040.0 | 4065460.8 | 3.1 | 59/59/56 |
| room | replay | Zero | 2936433.33 | 2863016.7–2949083.3 | 3690480.0 | 2.5 | 57/57/57 |
| smoke | build | Standalone | 204642.67 † | 203157.3–205524.0 | 722157.7 | 4.8 | 153/150/149 |
| wind | build | Standalone | 21.24 | 21.1–21.8 | 112.0 | 2.6 | 23/5/0 |

Room replay includes new construction, two geometry transitions, active heat in every case, twelve smoke advances and publications, and source removal. Off withdraws both influences. Zero sets zero velocity and leaves temperature absent. Draft and Degrees are fixed, Wind and Heat use observed inputs. Both costs 4.62 ms versus 3.15 ms Off (+44.4% paired, 15.4% noise). This adds real evaluations, altered stability limits and potentially changed adaptive state. Single-influence results do not establish equivalence against the noisy Off control. Reusing the verified two-cell carrier saves about 139 ns and 448 B per transfer where inputs are unchanged. The integrated test deliberately reconstructs it. The room uses a separate conductive solver.

Geometry toggling includes occupancy publication, thermal reconciliation and smoke repair. On the short replay, initial room construction alone costs about 334 µs. The isolated heat and smoke construction rows drifted. Standalone end-to-end process duration, including runtime startup and shutdown, is in [client launches](evidence/consolidation.2b/clients/launches.csv). There is no explicit shutdown API. Do not subtract in-process timestamps to estimate destruction.

## 5. Combined update cadence

[Replay](../scripts/Consolidation2B/Lifetime.cs) covers 120 steps or three simulated seconds. Door closes at step 40, opens at 80 when sources stop. Wind is withdrawn at 100. Smoke and publication run at 40 Hz, heat at 20 Hz, observed velocity refresh at 10 Hz and on invalidation. Every row includes a separate duct. No rendering. Setup can include JIT. The first synchronous step can also include one-time compilation. Paced follows unpaced. No drift screen on these short diagnostics.

| Worker | Paced | Skip | Setup ms | Wall ms | CPU ms/s | Active ms/s | µs/30 | µs/60 | p50 ms | p95 | p99 | Max | B/step | GC pause ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | false | true | 67.727 | 130.094 | 46.875 | 43.334 | 1444.468 | 722.234 | 0.684 | 2.350 | 4.780 | 29.142 | 378987.333 | 2.422 |
| 1 | false | false | 0.305 | 117.510 | 36.458 | 39.152 | 1305.079 | 652.539 | 0.891 | 2.014 | 2.839 | 3.764 | 378935.400 | 2.052 |
| 1 | true | true | 0.468 | 2991.385 | 26.042 | 33.392 | 1113.063 | 556.532 | 0.719 | 1.759 | 2.530 | 3.866 | 378808.267 | 1.853 |
| 1 | true | false | 0.317 | 2987.699 | 10.417 | 43.839 | 1461.293 | 730.647 | 0.962 | 2.222 | 2.703 | 3.766 | 378811.667 | 1.554 |
| 2 | false | false | 65.136 | 154.329 | 57.292 | 51.442 | 1714.727 | 857.363 | 0.944 | 2.575 | 4.810 | 28.734 | 379062.267 | 2.479 |
| 2 | false | true | 0.296 | 86.633 | 31.250 | 28.864 | 962.137 | 481.068 | 0.652 | 1.616 | 2.610 | 3.445 | 378939.800 | 2.069 |
| 2 | true | false | 0.466 | 2987.158 | 36.458 | 44.670 | 1488.993 | 744.497 | 1.037 | 2.129 | 3.275 | 3.890 | 378808.267 | 1.871 |
| 2 | true | true | 0.429 | 2990.541 | 26.042 | 33.803 | 1126.766 | 563.383 | 0.715 | 1.888 | 2.431 | 3.531 | 378777.133 | 1.510 |
| 3 | false | true | 65.430 | 124.836 | 41.667 | 41.592 | 1386.408 | 693.204 | 0.665 | 2.250 | 4.597 | 27.996 | 379050.133 | 2.430 |
| 3 | false | false | 0.292 | 116.379 | 41.667 | 38.762 | 1292.077 | 646.038 | 0.844 | 1.972 | 2.740 | 3.814 | 379068.933 | 1.960 |
| 3 | true | true | 0.439 | 2983.866 | 10.417 | 35.092 | 1169.744 | 584.872 | 0.807 | 1.820 | 2.705 | 3.457 | 378871.667 | 1.879 |
| 3 | true | false | 0.297 | 2991.017 | 10.417 | 44.339 | 1477.952 | 738.976 | 1.046 | 2.128 | 2.909 | 3.947 | 378811.667 | 1.241 |

CPU is measured process ms per simulated second with 15.625 ms quantization. Wall includes sleep. Active sums synchronous elapsed excluding sleep. The two equivalent tick columns divide active time by 90 and 180. Percentiles are nearest rank. With the guard enabled paced active elapsed was 33.39–35.09 ms per simulated second and p99 was 2.43–2.71 ms. The 120-step runs miss rare events. Eleven collections per generation were recorded in each run. Allocation remained near 379 KB per update despite less traversal. No whole-game frame estimate follows.

All 12 runs ended at 3.55095101897 units, with 4 units emitted, 0.44693473216 displaced by geometry and 0.00211424887 escaped. Residual magnitude below 1e−8. They counted 25 wind probes, 1,243,832 draft samples and 710,973 temperature reads. Skip replaced 8,478,720 exterior contacts with 2,949,120 cell checks. Both retain 23,040 port contacts.

## 6. Live storage

[Worker 1](evidence/consolidation.2b/Research/memory1.jsonl) · [Worker 2](evidence/consolidation.2b/Research/memory2.jsonl). Forced collections outside timed work. Managed deltas in bytes after eight updates. Both orders returned the same values with and without the guard.

| Inputs | New room | Current | With eight prior smoke views | Reclaimed | Allocated through eight steps |
| --- | --- | --- | --- | --- | --- |
| Off | 778,664 | 860,160 | 2,465,408 | 1,605,248 | 2,687,176 |
| Live pair | 778,664 | 874,272 | 2,526,464 | 1,652,192 | 2,744,984 |

The guard clears the retained 10% target for matched states. The observation ring owns more than the current room. The 16,384-cell exterior remains allocated and copied. A batch of 512 frontiers retained 55,072 B in the first worker, about 108 B each excluding the reference array. Observed process peak across charged launch polling was 96,444,416 B. Polling excludes some child processes and brief runs. Distinguish live storage, traffic and process peaks.
