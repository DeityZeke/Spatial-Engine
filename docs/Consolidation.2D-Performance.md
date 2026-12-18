# 2D · Performance, publication and ownership

[Overview](Consolidation.2D.md) · [Dashboard](evidence/consolidation.2d/index.html) · [Workers](evidence/consolidation.2d/workers.csv) · [Summary](evidence/consolidation.2d/summary.csv) · [Screens](evidence/consolidation.2d/screens.csv) · [Latency](evidence/consolidation.2d/latency.csv)

## Reading the measurements

[Plan](Consolidation.2D-plan.md) and [machine settings](evidence/consolidation.2d/Standard/machine.json). Ryzen 7 7800X3D, .NET 11.0.1, optimized scalar Release, workstation concurrent GC, tiering and PGO off. Three independent processes per principal timing family, rotations and reversals, duplicate controls, cold call, two warmups, 10 ms pilot and five windows ≥15 ms. Report median of worker medians and their range. Exclude drift over 20% including duplicates. A win needs consistent direction, paired median above 10%, above twice maximum duplicate noise, above two ticks and above 1 ns per primitive or 1 µs per complete workload. A stable result with all changes within 10% and noise ≤5% can support the narrow equivalence screen. Investigate repeated >5% losses above noise separately. Pair generation is mechanical. Use only like capabilities and observation service.

442 rows include duplicates. 48 of 221 primary rows failed stability. Results remain available. Review is one independent repeat of acquisition, contact and operation groups, plus a frozen control. Clear records a subsequent, bounded geometry-free correction. Keep these strata separate. Setup in reset jobs is excluded from elapsed and allocations but included in process CPU. [Cold, GC, LOH, allocation and worker CPU](evidence/consolidation.2d/workers.csv) are retained. CPU timer granularity is poor on short windows. Sampled process high water reached 135,340,032 B including runtime, fixture and scratch. No isolated peak managed temporary-byte claim. The process sampler cannot account for all child GPU resources.

## Topology and integrated owners

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| contact · deep | Full | 357.162 | 347.570–375.710 | 24 | 4.22 | yes |
| contact · deep | Hybrid | 733.290 | 723.905–766.590 | 1503 | 2.48 | yes |
| contact · deep | Patch | 363.448 | 355.237–371.544 | 210 | 3.84 | exclude |
| contact · pulse | Full | 1076.586 | 1037.393–1080.221 | 272982 | 5.77 | yes |
| contact · pulse | Hybrid | 588.265 | 561.133–594.692 | 287443 | 3.86 | exclude |
| contact · pulse | Patch | 508.513 | 455.800–594.756 | 2893818 | 9.02 | exclude |
| contact · startup | Full | 4890.200 | 4884.475–4965.550 | 3649568 | 9.05 | exclude |
| contact · startup | Hybrid | 5510.133 | 5194.367–5552.000 | 4319397 | 3.11 | yes |
| contact · startup | Patch | 6326.467 | 6323.300–6388.867 | 6287861 | 4.24 | exclude |
| contact · wet | Full | 9258.600 | 9228.400–9398.250 | 5671664 | 6.16 | yes |
| contact · wet | Hybrid | 11314.250 | 11270.950–11386.200 | 5720436 | 4.12 | yes |
| contact · wet | Patch | 7633.700 | 7496.367–7679.950 | 8294880 | 4.44 | exclude |
| review · deep | Full | 347.091 | 343.873–360.995 | 24 | 0.58 | yes |
| review · deep | Hybrid | 779.855 | 775.040–792.710 | 2786 | 2.69 | yes |
| review · deep | Patch | 360.026 | 355.833–389.246 | 24 | 6.99 | yes |
| review · pulse | Full | 1178.462 | 1158.492–1188.092 | 274065 | 2.77 | yes |
| review · pulse | Hybrid | 585.373 | 569.274–604.512 | 286485 | 3.64 | exclude |
| review · pulse | Patch | 527.179 | 462.903–618.968 | 2893650 | 9.54 | exclude |
| review · wet | Full | 9191.850 | 9187.300–9286.550 | 5668732 | 6.16 | yes |
| review · wet | Hybrid | 11217.050 | 11087.300–11587.500 | 5716600 | 3.11 | yes |
| review · wet | Patch | 7676.000 | 7177.000–7943.250 | 8291408 | 6.25 | yes |
| workshop · combined | Full | 6980.400 | 6910.467–7014.700 | 5149792 | 2.06 | yes |
| workshop · combined | Hybrid | 8392.500 | 8371.000–8467.400 | 5187620 | 1.65 | yes |
| workshop · combined | Patch | 5992.133 | 5981.200–6085.667 | 6146768 | 5.23 | yes |
| workshop · heat | Full | 4371.500 | 4344.175–4400.825 | 4988650 | 1.61 | yes |
| workshop · heat | Hybrid | 5038.033 | 5002.133–5082.567 | 4851629 | 1.96 | yes |
| workshop · heat | Patch | 3883.400 | 3793.050–3899.750 | 5985764 | 2.36 | yes |
| workshop · wind | Full | 4670.725 | 4577.700–4706.925 | 5079184 | 1.81 | yes |
| workshop · wind | Hybrid | 5277.000 | 5222.833–5281.967 | 5109693 | 1.25 | yes |
| workshop · wind | Patch | 4081.825 | 4058.600–4128.675 | 6075472 | 1.52 | yes |

Startup includes Brotli checkpoint read, construction and any policy switch. Pulse isolates bind after reset. Deep measures one 25 ms update without publication. Wet includes port bind, eight updates with views, additional openings and closure. Unlike an isolated edit, steady traversal is sensitive to iterator cost. Hybrid saves storage but regresses about 125% paired on deep and 22% on the repeat wet workload. Patch pulse repeatedly showed lower medians but failed stability, with about 2.89 MB first-edit allocation vs 0.27 MB full. Use the stable repeated wet screen for the 16.4% saving. This falls short of a universal replacement.

Workshop includes setup, 16 updates, closing and reopening a door, source removal and a view each step. The application samples wind at 10 Hz plus invalidation, heat at 20 Hz, smoke at 40 Hz and a separate conservative duct when combined. Patch saves 12.61%, 11.39% and 14.31% paired for wind, heat and combined respectively. Hybrid loses 13–21%. Keep patch conditional on edit frequency and memory. Growth in live support still incurs full gathering and ordering. See [local geometry results](Consolidation.2D-Connectivity.md) and [dense correction](Consolidation.2D-Activity.md).

## Publication

[Observation implementation](../experiments/Spatial.Activity/Inventory.cs). Copy clones all pages and builds the dictionary. Layout shares an immutable key-to-slot mapping only while physical membership is unchanged. Pages also shares immutable value arrays until a changed write, expansion or compression invalidates them. Membership edits discard the layout before reuse. Every snapshot pins its own support, revision and value references. The layout identifies bricks, not per-brick compression shape. All lanes can return the same unchanged payload. Owner time advances separately. Empty observation reuse is per owner. No cross-world singleton assumes identical coverage.

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| publish · all | Copy | 1779.889 | 1760.611–1780.489 | 4210000 | 1.32 | yes |
| publish · all | Layout | 1706.633 | 1703.278–1714.300 | 4047504 | 0.81 | yes |
| publish · all | Pages | 1741.156 | 1721.689–1750.811 | 4047504 | 0.74 | yes |
| publish · moving | CopyP0 | 1858.967 | 1797.544–1879.800 | 157400 | 1.50 | yes |
| publish · moving | CopyP1 | 1907.800 | 1855.378–1914.925 | 534024 | 0.21 | yes |
| publish · moving | CopyP4 | 1871.078 | 1811.844–1880.125 | 281696 | 0.48 | yes |
| publish · moving | LayoutP0 | 1880.563 | 1806.122–1883.838 | 157400 | 1.78 | yes |
| publish · moving | LayoutP1 | 1920.987 | 1868.078–1977.850 | 533864 | 3.62 | yes |
| publish · moving | LayoutP4 | 1868.611 | 1828.478–1875.825 | 281568 | 2.02 | yes |
| publish · moving | PagesP0 | 1847.756 | 1807.789–1858.833 | 157400 | 0.54 | yes |
| publish · moving | PagesP1 | 1925.287 | 1868.222–1926.287 | 533864 | 0.51 | yes |
| publish · moving | PagesP4 | 1870.222 | 1816.633–1875.044 | 281568 | 0.96 | yes |
| publish · one | Copy | 1775.222 | 1770.389–1781.944 | 4210000 | 0.72 | yes |
| publish · one | Layout | 1695.211 | 1688.344–1722.744 | 4047504 | 1.03 | yes |
| publish · one | Pages | 1356.192 | 1347.225–1361.083 | 1034648 | 1.83 | yes |

One and all use 512 resident bricks, transport disabled, with a single emitter. All adds dissipation to change every brick. Twelve updates and reads include initialization. Pages saves 23.89% paired on localized writes. When all values change the 1.63% difference is inconclusive as an improvement. Moving uses expanding support over 16 steps, four acquisitions per requested view. P0 skips publication and P4 requests every fourth update (up to 75 ms older). Service changes primarily affect allocation here.

Repeated acquisition costs about 17 ns with zero allocation. A forced fresh copy of unchanged inventory takes 42.09 µs Copy, 35.93 µs Layout and 3.23 µs Pages, allocating 293,408 / 278,640 / 4,208 B. A requested 32³ contiguous export still allocates 262,168 B and costs 421–458 µs. Snapshot construction creates the reader mapping before the first sample. [Paced traces](evidence/consolidation.2d/paced/paced1.jsonl) include the first sample separately from another 32 acquisitions and reads.

| Policy | Held | Owner B | With history B | Current B | Traffic B | Copied values | Shared values | Release ticks |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Copy | 0 | 646104 | 941672 | 941624 | 2640672 | 294912 | 0 | 2 |
| Copy | 1 | 646128 | 1235080 | 941600 | 2640672 | 294912 | 0 | 1 |
| Copy | 2 | 646128 | 1528488 | 941576 | 2640672 | 294912 | 0 | 2 |
| Copy | 4 | 646128 | 2115304 | 941528 | 2640672 | 294912 | 0 | 1 |
| Copy | 8 | 646128 | 3234480 | 941432 | 2640672 | 294912 | 0 | 2 |
| Layout | 0 | 646104 | 941624 | 941576 | 2522480 | 294912 | 0 | 2 |
| Layout | 1 | 646128 | 1220264 | 941552 | 2522480 | 294912 | 0 | 2 |
| Layout | 2 | 646128 | 1498904 | 941528 | 2522480 | 294912 | 0 | 2 |
| Layout | 4 | 646128 | 2056184 | 941480 | 2522480 | 294912 | 0 | 2 |
| Layout | 8 | 646128 | 3116000 | 941384 | 2522480 | 294912 | 0 | 2 |
| Pages | 0 | 646128 | 935408 | 941576 | 331312 | 33280 | 261632 | 2 |
| Pages | 1 | 646128 | 940200 | 941552 | 331312 | 33280 | 261632 | 1 |
| Pages | 2 | 646104 | 944920 | 941528 | 331312 | 33280 | 261632 | 2 |
| Pages | 4 | 646128 | 954384 | 941480 | 331312 | 33280 | 261632 | 1 |
| Pages | 8 | 646128 | 973312 | 941384 | 331312 | 33280 | 261632 | 2 |

[Worker one](evidence/consolidation.2d/memory/memory1.jsonl) and [worker two](evidence/consolidation.2d/memory/memory2.jsonl) use forced collections in separate heap diagnostics. Traffic covers nine publications. Shared values count each reuse. At eight historical readers Pages reduced estimated combined ownership from 3.23 MB to 0.97 MB. Current-only ownership remains near 0.94 MB. Small deltas can be negative due to heap noise. Dropping references costs only a few 100 ns ticks here. Physical reclamation is separate. No reader can modify the cloned scalar arrays.

## Sustained and paced diagnostics

128 requests per lane and worker over 3.2 simulated seconds of the localized-write fixture. Nearest-rank tails in µs, actual 40 Hz request mean and amortized CPU rates. These series lack independent duplicate controls. They describe latency, without a new win claim.

| Worker | Lane | Mean µs | p95 | p99 | Max | CPU ms/s | µs/30 | µs/60 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | Copy | 221.10 | 255.30 | 356.10 | 698.50 | 9.77 | 325.52 | 162.76 |
| 1 | Layout | 183.48 | 253.50 | 1116.30 | 1378.50 | 9.77 | 325.52 | 162.76 |
| 1 | Pages | 106.10 | 109.40 | 113.80 | 116.00 | 4.88 | 162.76 | 81.38 |
| 2 | Copy | 209.33 | 230.10 | 240.30 | 682.60 | 9.77 | 325.52 | 162.76 |
| 2 | Layout | 165.86 | 213.10 | 795.30 | 1190.40 | 4.88 | 162.76 | 81.38 |
| 2 | Pages | 105.25 | 108.80 | 112.40 | 114.30 | 4.88 | 162.76 | 81.38 |
| 3 | Copy | 207.37 | 223.30 | 234.30 | 695.10 | 9.77 | 325.52 | 162.76 |
| 3 | Layout | 166.03 | 206.70 | 778.20 | 1277.00 | 9.77 | 325.52 | 162.76 |
| 3 | Pages | 104.76 | 107.90 | 115.40 | 133.40 | 0.00 | 0.00 | 0.00 |

Worker one allocations were 37,556,224 / 35,665,920 / 607,232 B for Copy / Layout / Pages. Layout saw one Gen0 collection with 1.172 ms total pause. Others saw none. We saw no Gen2 event or LOH increase. The sequence is too short to bound rare pauses.

The separate 40 Hz paced fixture combines neighborhood acquisition, selective masks and page publication in 256-shell geometry. It restarts every 16 requests, edits at 8, restores at 12. Median elapsed 101–120 µs, p95 514–542 µs, p99 2,737–3,015 µs, worst 4,596 µs across three individual 128-sample runs. Wake delay logged separately. Cold construction contributes to the maxima. Isolated CPU trials imply no whole-game frame rate.
