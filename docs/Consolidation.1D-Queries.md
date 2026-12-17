# Consolidation.1D | Queries, changes and discovery

[Decision](Consolidation.1D.md) · [Measurements](evidence/consolidation.1d/summary.csv) · [Strict screens](evidence/consolidation.1d/screens.csv) · [Fixtures](../scripts/Consolidation1D/Queries.cs)

## 11. Where arithmetic helps

Central nanoseconds per operation. All 8³ classifications exercise eight octants. The 4³, count, presence and copy probes use the origin subvolume. Points use 512 seeded probes. A3 supports the measured 8³ class. Its control lacks the same 4³ class/count/mask API. No fabricated comparison for those cells.

| Operation | A0 | A1 | A2 | A3 | L0 | L2 | C | C without ranked |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Checker point | 36.63 | 23.50 | 23.62 | 19.84 | 17.60 | 17.45 | 32.77 | 32.54 |
| Cluster 64 point | 27.12 | 13.00 | 17.29 | 18.13 | 34.71 | 34.00 | 32.63 | 30.98 |
| Distributed 64 point | 36.51 | 23.38 | 23.62 | unstable | 34.44 | 35.21 | 30.80 | 30.89 |
| Checker class 8 | 448.27 | 546.16 | 218.69 | 43.89 | 259.79 | 57.05 | 56.08 | 57.51 |
| Single class 8 | 34.57 | 31.85 | 37.86 | 42.84 | 329.39 | 58.82 | 45.39 | 45.10 |
| Cluster 64 class 8 | 34.33 | 31.73 | 37.58 | 42.73 | 928.63 | 62.64 | 66.87 | 50.07 |
| Distributed 64 class 8 | 446.08 | 539.20 | 217.48 | 44.52 | 933.50 | 63.36 | 51.30 | 49.91 |
| Mixed gap class 8 | — | — | — | 44.13 | 246.11 | 58.52 | 57.25 | 58.25 |

C met the L2 band on checker, clustered and mixed 8³ class and passed the improvement gate on distributed (−19.2%). A3 remained faster on checker. C's sorted directory, validated domain and record dispatch add point cost even with ranked bricks disabled. The checker loss was 87.9% paired vs L2. The distributed point case instead saved 12.5%. Sparse interval readers can prove mixed from one exception if the population cannot fill the request. The ranked reader must reconstruct the applicable words. Thus the cheaper clustered encoding also lost class time against its own cell-only ablation.

| Origin operation | L0 | L2 | C | C without ranked |
|---|---:|---:|---:|---:|
| Checker class 4 | 101.70 | 62.14 | 64.40 | 62.55 |
| Cluster class 4 | 285.77 | 69.76 | 58.75 | 59.22 |
| Distributed class 4 | 266.06 | 70.09 | 59.01 | 58.33 |
| Checker count 8 | 981.27 | 315.91 | 63.40 | 63.73 |
| Cluster count 8 | unstable | 382.49 | 63.96 | 133.80 |
| Distributed count 8 | 2277.65 | 362.58 | 112.04 | 111.60 |
| Checker presence | 54.60 | 142.59 | 46.19 | 46.32 |
| Checker prefix 16 | 91.77 | 175.69 | 131.97 | 133.13 |
| Checker full copy | 543.99 | 559.04 | 1132.05 | 1141.79 |
| Cluster full copy | 1077.98 | 480.17 | 1007.61 | 2070.19 |
| Distributed full copy | 996.82 | 419.40 | 1683.85 | 1685.86 |

Checker class 4 is inconclusive, one paired difference reached +15.36% despite the small central gap. Cluster and distributed class 4 both passed −15.8%. C count resolves the directory once. Controls use eight complete logical mask operations. Presence stops on positive evidence, whereas controls use a one-slot ordered copy. These speedups belong to query design as well as storage. An unknown region without positive evidence stays unresolved. Full ordered copy repeatedly reconstructs words and can repeatedly search sorted indices. Incremental row output helped a short checker prefix, but lost about 301% for distributed full copy. Preserve L2 tile reuse for complete ordered work. Data are insufficient for selecting a hybrid cutoff.

## 12. Assembly at most eight bricks

| 4³ mask | L0 split rows | L2 existing | L2 bounded | C |
|---|---:|---:|---:|---:|
| Aligned | 140.06 | 56.93 | 78.42 | 48.04 |
| One offset axis | 139.96 | 1179.83 | 132.32 | 125.13 |
| Two | 139.87 | unstable | 201.93 | 185.29 |
| Three | 139.95 | 1188.92 | 348.10 | 313.85 |
| Three positive seams | 489.80 | 788.71 | 257.51 | 266.74 |
| Negative seams | 513.42 | 913.97 | 260.52 | 269.63 |
| Distributed | 300.17 | 2193.14 | 404.10 | 367.40 |
| Mixed negative seam | 525.68 | 918.92 | 261.87 | 272.87 |

Use the direct aligned word when possible. Otherwise shift masked X ranges into each requested row, independently for occupied and known, with 1/2/4/8 contributing words. C saved 73.6% on three offsets vs current L2, and its own 64 point reads took 2,083 ns. The very same assembly applied through an L2 adapter saved 70.7% over its fallback. Normalized to bounded L2, C was within band on both seam cases and inconclusive for three internal offsets. Linear rows still win on two and three internal offsets. The portable operation explains much of the benefit. Preserve the original L2 implementation.

## 13. When to accelerate

[Travel cases](../scripts/Consolidation1D/Rays.cs) count summary, region and cell inspections against the physical budget. Clip operations themselves are free in the budget. All coverage is indexed. T0 uses region and cell stepping. T1 clips to resident bounds. T2 additionally skips absent 1,024 m bins. No duplication of occupancy. The scalar stepper advances all tied axes. At matching resolution any-hit can verify positive evidence beyond an unknown. Closest retains only an unresolved candidate behind a gap. A budget stop preserves earlier unknown evidence.

Checker X 126.66 → 142.30 ns, edge tie 132.20 → 146.86 and corner 145.40 → 166.27 from L2 to C, consistent losses. Sparse X 370.40 → 314.52, corner 408.52 → 337.77 and randomized 494.14 → 409.97 passed material savings. Tunnel X 365.45 → 313.58. Early hits expose fixed setup. Repeated cell work depends on the representation. Signed corner C and signed random L2 were unstable.

| At 1,048,576 m, µs | L2 T0 | L2 T1 | L2 T2 | C T0 | C T1 | C T2 |
|---|---:|---:|---:|---:|---:|---:|
| Outside approach | 648.52 | 0.132 | 0.160 | 389.55 | 0.142 | 0.175 |
| Anchored gap | 643.54 | 649.19 | 8.33 | 388.11 | 388.36 | 8.11 |
| 64 remote obstacles | 763.80 | 763.37 | 8.50 | 671.18 | 672.50 | 8.12 |
| 64 nearby off-ray obstacles | 767.15 | 766.92 | 58.17 | 663.33 | 664.44 | 48.51 |
| Nearby, one edit | 0.253 | 1.300 | 1.611 | 0.395 | 2.137 | 2.890 |
| Edit and one ray | 583.06 | 582.54 | 45.88 | 506.33 | 509.93 | 38.96 |
| Edit and eight rays | 4647.28 | 4645.98 | 356.31 | 4041.03 | 4022.53 | 290.87 |

C T0 anchored probed 65,537 regions. T2 checked 1,025 summaries, skipped 1,023 and probed 65 regions with 17 cell inspections. Remote distractors leave this intact. Nearby distractors reduce skips to 960 and raise probes to 4,097. The alternating dynamic midpoint changes effective distance. C T2 rebuilds across 66 or 67 records, costing 8,444 B allocated per edit vs 2,612 B direct. T2 saved 92.3% on edit plus one ray against direct and already paid for maintenance at this sampled demand. At 4,096 m nearby, C direct vs T2 took 2.26 vs 2.49 µs static, 2.17 vs 4.40 µs edit plus one, 14.58 vs 18.15 µs edit plus eight. The same index lost there. Use bounds for outside approaches and consider coarse skipping for long, genuinely empty interior runs only. See [probe facts](evidence/consolidation.1d/timed/rays1.jsonl) and [maintenance ownership](Consolidation.1D-Storage.md).

## 14. What makes edits expensive

| 256 sites, ns | A3 | L0 | L2 | C |
|---|---:|---:|---:|---:|
| Build | 21429 | 25699 | 26440 | 31759 |
| Stage | 93 | 86 | unstable | 423 |
| Publish | 222 | 252 | 266 | 313 |
| Acquire | 39 | 33 | 33 | 33 |
| Single, current only | 299 | 333 | 333 | 717 |
| Single, eight held | 320 | 344 | 346 | 741 |
| Local brick | 2011 | 1862 | 1900 | 2335 |
| Seam | 2143 | 2068 | 2123 | 2736 |
| 64 regions | 8146 | 10256 | 10516 | 38156 |
| 256-region burst | 30655 | 38392 | 39576 | 148364 |

C single edit with 0/1/2/4/8 readers took 717/732/733/734/741 ns. L2 two and four were unstable. C staged 632 B and published 2,360 B in separate owners, acquired with zero allocation. A single change to an existing singleton thaws all words. Multi-region edits also pay for sorting, merging and post-burst dictionary regrowth. The 64-region example touched 64 descriptors, emitted 114 entries in replacement arrays and used 32,768 B scratch. A 256-region burst allocated 222,808 B C vs 205,088 L2. The 252-prefix oscillation benefited from packing, 557 vs 769 ns. At 255 and 3,840 C met the band. On cluster64 C took 567 ns vs 1,060 without ranked bricks, still behind 432 L2. Distributed sparse oscillation cost 1,166 vs 444 L2. Full region via point edits cost 108.44 vs 96.41 µs. Native whole replacement has a different input contract.

| Sites | C point with acquire, ns | C idle, ns | C visible edit, ns | L2 visible edit, ns |
|---:|---:|---:|---:|---:|
| 1 | 61.58 | 36.09 | 705 | 277 |
| 16 | 61.09 | 35.75 | 697 | 280 |
| 256 | 61.65 | 36.05 | 719 | unstable |
| 4,096 | 66.71 | 36.11 | 752 | 733 |
| 16,384 | 67.71 | 35.58 | 932 | 1274 |
| 65,536 | 72.98 | 35.67 | 1457 | 3842 |

At 4,096, paired C edit +5.2% above noise warrants attention. At 16,384 and 65,536 C passes −27.2% and −62.3%. The observed reversal lies between sampled populations on this key distribution. It is not a universal crossover. At 65,536 C allocates 17,384 B vs L2 20,480 for this key. Hash distribution, exact partition lengths and copying strategy differ. Sixteen edits at 4,096 sites followed by 32 reads took 13.84 µs C with separate publications and 11.50 µs batched vs L2 12.46 and 5.41 µs. L2 batched without reads was unstable. C no-read times were 12.17 and 9.90 µs.

Startup of an empty owner including acquire took 83 vs 116 ns warmed, 2,368 vs 4,568 allocated B. First-call samples have shared compilation effects. Empty 16 m C point 37 ns and local ray 80 ns. With one site, point stayed 45.75–45.95 ns and fixed local ray 124–126 ns at 16/1,024/64,000/1,048,576 m. Only the query envelope varies. The directory takes no world extent and performs no periodic maintenance. Unchanged publication is constant work. A second distant site left the local probe at 45.71 ns. Long direct traversal still scales with distance.

Separate instrumented [audit 1](evidence/consolidation.1d/audit/audit1.jsonl) and [audit 2](evidence/consolidation.1d/audit/audit2.jsonl) used 1,024 warm and 8,192 single edits at 4,096 sites per lane. C p50/p95/p99 in µs were 0.7/2.4/3.1 and 0.8/3.3/4.5. L2 recorded 0.6/1.6/3.0 and 0.6/2.4/3.0. C maxima were 1.727 ms and 13.8 µs. At 100 ns clock resolution with occasional stalls these are descriptive only.
