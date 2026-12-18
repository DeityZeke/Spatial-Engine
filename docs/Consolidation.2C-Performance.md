# 2C · Performance and selection gates

[Overview](Consolidation.2C.md) · [Interactive comparisons](evidence/consolidation.2c/index.html) · [Workers](evidence/consolidation.2c/workers.csv) · [Paired screens](evidence/consolidation.2c/screens.csv) · [Tail distributions](evidence/consolidation.2c/latency.csv)

## Method

Ryzen 7 7800X3D, SDK 11.0.101, .NET 11.0.1, workstation concurrent GC, tiering and PGO off. One scalar process at a time. Three workers per timed family, rotated and reversed jobs and duplicates, two warmups, 10 ms pilot, five ≥15 ms windows. Each table shows median of process medians. The [locked criteria](Consolidation.2C-plan.md) govern paired conclusions, including both duplicates' stability, consistency, absolute floors and noise. Seven of 126 primary rows excluded, duplicates retained. A ratio of table medians may differ from a paired change. See [full results](evidence/consolidation.2c/summary.csv) for drift, allocation, GC, pause, LOH and CPU. Short CPU windows have coarse process timer quantization. CPU in reset jobs includes setup, elapsed and allocation exclude it. Process peak sampled every 200 ms reached 98,443,264 B among launched workers. Console launcher readings do not establish Godot renderer memory. No whole-game extrapolation.

## Equal-service exterior

One C3 owner constructed, bound and advanced 12 × 25 ms. Source removed before step nine and roof closed on non-wall paths. Each step publishes unless marked quarter. Wall has two ports, dry starts with open roof and no emission, wet receives local emission. Same common reads. S0 full, S1 guard, S2 lazy. The first wall S2 row drifted 27.17%. One independent unmodified repeat of the whole family follows. Neither set was pooled or discarded.

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| confirm · dry | S0 | 3142.420 | 3134.320–3159.160 | 2503587 | 0.68 | yes |
| confirm · dry | S1 | 2502.257 | 2477.543–2530.583 | 2503559 | 1.60 | yes |
| confirm · dry | S2 | 271.114 | 267.146–313.858 | 667663 | 8.38 | yes |
| confirm · walls | S0 | 4477.950 | 4444.650–4518.100 | 3342816 | 1.80 | yes |
| confirm · walls | S0quarter | 3583.740 | 3570.620–3617.800 | 1444509 | 1.07 | yes |
| confirm · walls | S1 | 2558.533 | 2537.600–2601.817 | 3342887 | 0.86 | yes |
| confirm · walls | S1quarter | 1694.180 | 1611.780–1708.356 | 1444410 | 2.62 | yes |
| confirm · walls | S2 | 1500.950 | 1432.327–1510.000 | 1507066 | 2.58 | yes |
| confirm · walls | S2quarter | 1349.125 | 1283.642–1352.442 | 788715 | 3.30 | yes |
| confirm · wet | S0 | 3368.240 | 3328.120–3401.800 | 2540275 | 2.46 | yes |
| confirm · wet | S1 | 3300.400 | 3295.960–3352.360 | 2540275 | 2.24 | yes |
| confirm · wet | S2 | 3118.120 | 3109.500–3153.240 | 2409179 | 3.25 | yes |
| exterior · dry | S0 | 3177.080 | 3124.560–3250.580 | 2503587 | 2.06 | yes |
| exterior · dry | S1 | 2576.767 | 2510.129–2681.383 | 2503529 | 4.76 | yes |
| exterior · dry | S2 | 283.819 | 270.550–298.255 | 667663 | 3.03 | yes |
| exterior · walls | S0 | 4583.650 | 4395.875–4704.575 | 3342816 | 2.54 | yes |
| exterior · walls | S0quarter | 3701.260 | 3552.940–3765.400 | 1444443 | 1.54 | exclude |
| exterior · walls | S1 | 2634.850 | 2526.517–2700.300 | 3342887 | 0.93 | yes |
| exterior · walls | S1quarter | 1698.222 | 1640.370–1723.833 | 1444410 | 5.41 | yes |
| exterior · walls | S2 | 1484.727 | 1389.018–1539.000 | 1507066 | 6.11 | exclude |
| exterior · walls | S2quarter | 1382.755 | 1278.950–1413.664 | 788722 | 6.22 | yes |
| exterior · wet | S0 | 3400.800 | 3400.300–3457.140 | 2540126 | 2.21 | yes |
| exterior · wet | S1 | 3409.500 | 3285.220–3415.280 | 2540275 | 3.00 | yes |
| exterior · wet | S2 | 3152.940 | 3109.640–3154.180 | 2409179 | 4.34 | yes |

Repeat wall paired savings were 66.78% vs S0 and 41.96% vs S1 at equal service. Allocation fell about 55% vs either. Dry savings exceeded 89% on repeat. Wet S2 was 7.31% cheaper than S0 on repeat, below the win threshold. No stable wet loss above 10%. S2 quarter saved another 10.38% paired on repeat by requesting nine fewer views. That result requires a consumer accepting older data.

## Sealed fine comparisons

Local includes setup, 12 steps and final observation. S34 denotes S3 edge 4, S416 denotes S4 edge 16. Scan checks every represented slot during donor enumeration. The ordinary path enumerates set bits. Both still walk local scratch during application. Full starts from restored C0, sources removed before timing one step and publication. Accumulated adds restored C3 as a different numerical control.

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| blocks · full | Fine | 1149.250 | 1148.893–1195.123 | 1048744 | 4.34 | yes |
| blocks · full | S3 | 2587.900 | 2570.783–2754.167 | 293384 | 2.17 | yes |
| blocks · full | S4 | 2584.100 | 2581.950–2604.433 | 293384 | 2.05 | yes |
| blocks · local | Fine | 8008.750 | 7981.650–8097.850 | 1640344 | 2.92 | yes |
| blocks · local | S316 | 509.773 | 508.223–521.793 | 397472 | 1.20 | yes |
| blocks · local | S34 | 402.547 | 402.079–405.616 | 116872 | 1.50 | yes |
| blocks · local | S34scan | 422.572 | 414.124–432.174 | 116872 | 1.33 | yes |
| blocks · local | S38 | 399.468 | 385.003–404.063 | 203216 | 2.57 | yes |
| blocks · local | S416 | 506.603 | 504.400–510.823 | 397472 | 0.85 | yes |
| blocks · local | S44 | 395.787 | 395.034–406.627 | 116872 | 7.09 | yes |
| blocks · local | S44scan | 420.572 | 419.603–426.250 | 116872 | 3.77 | yes |
| blocks · local | S48 | 389.977 | 389.031–399.666 | 203216 | 3.62 | yes |
| support · accumulated | C0 | 1155.686 | 1138.571–1167.900 | 1048744 | 2.45 | exclude |
| support · accumulated | C3 | 400.000 | 397.413–400.495 | 528664 | 1.75 | yes |
| support · accumulated | S3 | 2725.767 | 2643.083–3207.800 | 293384 | 4.19 | yes |
| support · accumulated | S4 | 2651.150 | 2614.417–2955.833 | 293384 | 4.83 | exclude |

S34 cuts local elapsed by about 95% paired vs Fine. Scanning the S34 donor slots costs 5.10% more, a review flag below the win criterion. Edge 8 has no decisive time advantage over 4. Edge 16 loses about 26% with far more unused slots. S4 earns no general speed advantage. The fully loaded S3 and S4 both regress about 125% against Fine despite cheaper observation payloads. At complete support, address calculations, sparse indirection, masks and neighbor checks have little empty work left to eliminate. C3 remains particularly effective on stratified accumulation.

## Sustained active diagnostic

128 source-off requests per independent worker after two warm updates, each including publication. CPU rates exclude restore, based on 3.2 simulated seconds. Tails use nearest ranks within each worker. These supplemental sequences lack duplicate screening and establish no new wins. CPU columns give ms per simulated second and amortized µs per 30 and 60 Hz tick. The actual update period is 25 ms.

| Worker | Lane | Mean µs/update | p95 | p99 | Max | CPU ms/s | 30 Hz | 60 Hz |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | C3 | 387.5 | 551.4 | 1607.9 | 2498.3 | 14.6 | 488.3 | 244.1 |
| 1 | S3 | 2728.2 | 2819.9 | 3043.5 | 3252.1 | 107.4 | 3580.7 | 1790.4 |
| 1 | S4 | 2719.6 | 2879.7 | 3034.0 | 4312.7 | 107.4 | 3580.7 | 1790.4 |
| 1 | C0 | 1210.1 | 1474.4 | 1610.1 | 1777.9 | 48.8 | 1627.6 | 813.8 |
| 2 | C3 | 382.7 | 534.0 | 1531.7 | 2445.9 | 24.4 | 813.8 | 406.9 |
| 2 | C0 | 1181.7 | 1485.8 | 1585.7 | 1599.2 | 48.8 | 1627.6 | 813.8 |
| 2 | S4 | 2732.1 | 2797.3 | 3131.3 | 3421.4 | 107.4 | 3580.7 | 1790.4 |
| 2 | S3 | 2611.3 | 2724.7 | 2953.4 | 3564.7 | 102.5 | 3418.0 | 1709.0 |
| 3 | S4 | 2669.6 | 2790.7 | 2817.4 | 2903.2 | 102.5 | 3418.0 | 1709.0 |
| 3 | C0 | 1194.0 | 1534.1 | 1815.8 | 1882.7 | 58.6 | 1953.1 | 976.6 |
| 3 | C3 | 360.8 | 517.7 | 1533.6 | 2427.1 | 14.6 | 488.3 | 244.1 |
| 3 | S3 | 2719.9 | 2780.1 | 2827.0 | 2830.1 | 107.4 | 3580.7 | 1790.4 |

[First worker](evidence/consolidation.2c/Steady/steady1.jsonl) allocated 134,239,232 B C0, 65,048,304 C3, 37,553,152 each sparse lane. Gen 0/1/2 counts were 31/31/31, 17/17/17, 0/0/0 and 1/1/0 respectively. Observed pause totals 2.964, 1.510, 0 and 1.553 ms. Collections reflect shared process history. Last-GC LOH sizes include prior jobs. Zero observed collections gives no rare-pause guarantee.

## Service and lifecycle

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| publication · service | P0x1 | 1238.131 | 1230.523–1254.592 | 154488 | 0.47 | yes |
| publication · service | P16x1 | 1262.425 | 1228.292–1290.900 | 222112 | 2.78 | yes |
| publication · service | P1x1 | 1322.392 | 1292.617–1323.692 | 530728 | 3.08 | yes |
| publication · service | P1x4 | 1316.158 | 1289.367–1350.250 | 530728 | 3.05 | yes |
| publication · service | P4x1 | 1330.350 | 1242.708–1331.408 | 278688 | 2.41 | yes |
| publication · service | P8x1 | 1254.658 | 1234.500–1300.892 | 237824 | 0.56 | exclude |

P is the stride and x the readers at each request. Stride zero skips publication. Every lane executed 16 steps, 46,894 transfers and retained 0.8 units. Maximum age for strides 1,4,8,16 was 0,75,175,375 ms. Allocation tracks demand. Four acquisitions share each publication. Elapsed benefit is inconclusive. After 12 steps a fresh view took 12.1–13.8 µs median across workers. Reacquisition alone took about 18 ns. A native zero read took 20.6 ns and a live point 24.2 ns. Individual first reads often fell below clock resolution, with cold maxima 268–277 µs. A requested 32³ export including allocation cost 301 µs zero or 352 µs live and 262,168 B. No export on a point read.

Paced runs used a 256 m region, prescribed drift and rise, 40 Hz steps and views, 33 reads, 10 cycles of activation, source removal, geometry displacement and empty reuse. 160 samples per process. These diagnostic times include cold compilation. Release timing and heap are [separate](Consolidation.2C-Activity.md).

| Worker | Median µs | p95 | p99 | Max | Second activation µs | First removal edit µs | Later removal edit range µs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 85.5 | 355.4 | 2345 | 8538.4 | 5.4 | 2238 | 85.6–136.8 |
| 2 | 72.9 | 335.4 | 2362.3 | 8641.3 | 5.3 | 2231.8 | 85.4–133 |
| 3 | 85.9 | 314.8 | 2062.4 | 8541.4 | 3.5 | 2004.9 | 90.2–133.3 |

Maxima were the first activations. Peak sampled per-tick allocation 25,592 B. Wake-up delay logged separately. A lazy 16-plane first wet step in the supplementary diagnostic allocated 262,192 B and took 177–179 µs including advancement. This is deferred work. Compare [geometry and extent](Consolidation.2C-Scaling.md) before selecting a path.
