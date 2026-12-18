# 2C · Environmental scaling

[Overview](Consolidation.2C.md) · [Plots](evidence/consolidation.2c/index.html) · [First worker](evidence/consolidation.2c/Standard/extent1.jsonl) · [Supplement](evidence/consolidation.2c/Supplement/support1.jsonl)

## Fixed content

A cube contains (4 × metres)³ logical addresses. At 256 m a single dense double field would need 8 GiB. The projections below exclude scratch, views and geometry. No such large allocation was attempted. A fixed emitter at cell (18,3,18) has the same floor and unreachable distant walls throughout 12 steps. Each job includes setup and one publication. Empty timing measures repeated steps on a constructed empty owner.

| Side m | Logical cells | Dense GiB projected | Idle S3 / S4 ns | Plume S3 / S4 µs | Inherited slots |
| --- | --- | --- | --- | --- | --- |
| 16 | 262144 | 0.001953125 | 18.6 / 18.6 | 422.8 / 440.5 | 258176 |
| 64 | 16777216 | 0.125 | 18.7 / 18.6 | 438.4 / 437.0 | 16773248 |
| 256 | 1073741824 | 8 | 18.6 / 18.6 | 438.3 / 439.1 | 1073737856 |
| 1024 | 68719476736 | 512 | 18.6 / 18.6 | 437.7 / 421.7 | 68719472768 |
| 4096 | 4398046511104 | 32768 | 18.6 / 18.6 | 433.5 / 427.4 | 4398046507136 |
| 65536 | 18014398509481984 | 134217728 | 18.6 / 18.6 | 435.0* / 439.5 | 18014398509478016 |

Asterisk marks an excluded unstable row. Stable comparisons stayed inside the 10% growth target. S3 elapsed at 65,536 m remains inconclusive. Every plume had 1,703 nonzero cells across 62 active and resident bricks, 3,968 resident slots, 63,984 B arrays, 116,872 B total allocation, 4,429 donor visits, 26,574 neighbor checks, 15,336 nonzero transfers and 3,631 cross-block transfers. Zero explicit connection records. The volume-independent result holds for the exact same local plume, duration and observation. It gives no upper bound for a persistent outdoor release.

## Other dimensions

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| extent · duration | T12 | 399.024 | 398.947–452.415 | 116872 | 5.51 | yes |
| extent · duration | T24 | 5919.100 | 5794.967–6075.933 | 552328 | 2.50 | yes |
| extent · duration | T4 | 5.240 | 5.231–5.366 | 16160 | 1.75 | yes |
| extent · duration | T8 | 85.891 | 77.015–87.560 | 51464 | 10.64 | yes |
| extent · plumes | N1 | 435.486 | 396.713–452.476 | 116872 | 0.63 | yes |
| extent · plumes | N2 | 877.106 | 820.953–914.947 | 233928 | 0.39 | yes |
| extent · plumes | N4 | 1712.089 | 1618.920–1775.767 | 470808 | 0.50 | exclude |
| extent · plumes | N8 | 3360.000 | 3162.940–3438.560 | 943360 | 1.68 | yes |
| extent · rooms | R0 | 1154.131 | 1153.036–1223.646 | 116872 | 0.71 | yes |
| extent · rooms | R1 | 1158.900 | 1150.900–1224.385 | 116872 | 1.22 | yes |
| extent · rooms | R16 | 1149.686 | 1147.300–1241.985 | 116872 | 1.47 | yes |
| extent · rooms | R256 | 1496.555 | 1474.800–1499.445 | 116872 | 0.67 | yes |
| support · geometry | G0 | 1405.018 | 1365.318–1672.022 | 116872 | 2.26 | yes |
| support · geometry | G128 | 1407.800 | 1384.300–1556.970 | 116872 | 2.39 | yes |
| support · geometry | G2048 | 1412.155 | 1399.164–1542.380 | 116872 | 2.17 | yes |

* G counts unrelated solid meter cells alongside a fixed active enclosure. Geometry construction is outside these smoke jobs. A separate distant edit preserved inventory. R adds actual inactive 8 m shells away from the same plume on initially clear support. No smoke initialization per extra room. R256 nevertheless costs 27.9% more paired than R0. Next adds 160 roots in 111 partitions. [Lookup](../src/Spatial.Core.Next/OccupancyView.cs) searches a partition when present. The unchanged transfer count rules out more smoke, while bucket occupancy and cache effects remain hypotheses. A resolved local handle vs repeated points is the decisive 2D test.
* N increases source count at fixed 64 m. Plumes are separate during this interval. N4 has unstable timing. T increases elapsed steps at fixed source rate. Doubling from 12 to 24 steps raised donor support from 1,703 to 11,835 final wet cells, growing elapsed far faster than elapsed simulated time. Positive diffusive tails matter even below visual detection. Long empty waits did zero cell work. [Readership](Consolidation.2C-Activity.md) and [publication cadence](Consolidation.2C-Performance.md) are independent axes.

## Secondary cardinal control

One 64 × 16 set of verified lines, +X wind. W0 uses Next upstream hit rays including the query cell. W1 directly inserts the blocked suffix in a dictionary. W2 emits one interval per blocked line. Both stop at the first obstruction without a dense intermediate. Invalidate with full rebuild on one edit. Compare 1,024 probes before and after the edit to W0 per representation and worker. The existing [2B frontier](Consolidation.2B-Performance.md) is an even simpler control for binary visibility.

| Fixture | W0 ns/read | W1 ns/read | W2 ns/read | W1 / W2 entries | Build µs | Allocated B | Rebuild µs |
| --- | --- | --- | --- | --- | --- | --- | --- |
| empty | 95.68 | 3.59 | 2.13 | 0 / 0 | 9.30 / 9.31 | 112 / 64 | 9.98 / 9.51 |
| wall | 266.12 | 4.82 | 6.66 | 928 / 16 | 10.64 / 2.26 | 73200 / 360 | 9.61 / 2.19 |
| opening | 274.35 | 4.83 | 6.42 | 812 / 14 | 8.85 / 3.48 | 34528 / 360 | 8.32 / 2.83 |
| posts | 312.86 | 4.95 | 3.40 | 174 / 3 | 11.12 / 9.97 | 7424 / 120 | 11.34 / 9.35 |
| alternating | 142.13 | 4.92 | 6.32 | 1016 / 16 | 9.22 / 0.60 | 73200 / 360 | 8.47 / 0.59 |

The compact representation buys setup and allocation savings with some slower reads on obstructed lines. Alternating obstacles cannot fragment binary permanent shadows beyond one suffix. Testing recovery segments requires another behavioral contract. This provides no evidence for redirecting flow, neighboring influence, density concentration, oblique superposition, wake recovery, moving sources or stream switching. Keep sparse deviations and geometry-generated wakes proposed separately.
