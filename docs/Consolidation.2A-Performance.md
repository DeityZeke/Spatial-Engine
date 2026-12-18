# Consolidation.2A | Performance and ownership

[Review](Consolidation.2A.md) · [Frozen screens](Consolidation.2A-plan.md) · [Dashboard](evidence/consolidation.2a/index.html) · [Worker values](evidence/consolidation.2a/workers.csv) · [Summary](evidence/consolidation.2a/summary.csv) · [Paired screens](evidence/consolidation.2a/screens.csv)

## How to read the numbers

One Ryzen 7 7800X3D, Windows 10 Pro, SDK 11.0.101, runtime 11.0.1, concurrent workstation GC, tiering and PGO off. Scalar Release. Three fresh processes per timed family with varied order, duplicates, two warmups, a 10 ms pilot and five windows targeting at least 15 ms. Primary values are medians of worker medians. Percentages use paired workers. † excludes drift above 20% including duplicates (45 of 521 primary rows). Dashes are unmeasured. No rank inferred from a small difference. The [plan](Consolidation.2A-plan.md) fixes absolute floors, repeatability, duplicate noise, investigation and ±10% retention gates. A screen marked open lacks adequate support. CPU and collection counters cover broader windows than the inner wall timer when setup is excluded. See raw JSONL for individual windows. Never add inclusive times to their parts.

F0 is production Compact, Lean and Uniform are other production profiles. F2 is frozen 1F Hash256, F3 fixed conventional, E1 the point control. Next is native for queries, casts and the corrected native load. Shared owner operations including terrain, edits and play use the comparison bridge. Direct denotes a regional edit or direct traversal as applicable. Local, Resolved and Word change acquisition. These are fresh comparisons. Older [1B measurements](Consolidation.1B-Core.md) such as 5.36 ns fixed-directory empty lookup versus 12.5 ns Compact and 1,592 ns dictionary exterior traversal versus 39 ns Compact at 4,096 use different controls and bounds.

## Actual terrain and repeated interaction

Microseconds per job including requested output. The ordinary terrain has 13,614 initial faces and 1,086 across door work. The resident case adds unrelated structures.

| Case | Operation | F0 | F2 | F3 | Next |
| --- | --- | --- | --- | --- | --- |
| ordinary | populate | 2376.97 | 576.46 | 1233.37 | 979.17 |
| ordinary | initialMesh | 1639.56 | 1248.07 | 1301.21 | 1019.67 |
| ordinary | doorsMesh | 145.33 † | 107.47 † | 113.92 | 80.74 |
| resident | populate | 14842.10 † | 4211.50 † | 8548.65 † | 6565.67 † |
| resident | initialMesh | 1868.64 | 1603.32 | 1539.76 | 1335.90 |
| resident | doorsMesh | 147.13 | 122.33 † | 115.29 | 91.16 † |

Initial extraction improves against both Compact and F2. Door extraction has a stable improvement against fixed. F2 and Compact door timings drifted. The ordinary adapter load lost 69.1% against F2. Cell-by-cell fills below also lost 13–64% on repeatable paths. This prompted the [single bounded correction](Consolidation.2A-bulk.md).

| Case | Operation | F2 | Adapter | Next | Batch | Convert |
| --- | --- | --- | --- | --- | --- | --- |
| ordinary | load | 522.87 | 967.21 | 421.15 | 260.23 | 533.22 |
| resident | load | 4132.88 † | 6426.23 | 3203.54 † | 2739.15 † | 5751.67 † |

Microseconds to construct, stage and publish. The 41,305 ordinary positions are already in the target type except for Convert. Adapter performs model dispatch and conversion per cell. Next calls Set directly. Batch validates once across the span and reuses consecutive patches. Convert adds a fresh array before Batch, raising allocations from 31,064 to about 1,022,425 B and adding about 273 µs. The large adapter penalty cannot be assigned solely to coordinate conversion. Produce native positions at the source when possible. The expanded comparison is inconclusive. The original regression remains part of the record.

### Matched 16-step scenarios

Each replay publishes and reads points, history, classification and closest rays. Build includes extraction every step. Dense uses 512 casts and classifications each. Static makes extra acquisitions, burst inserts then removes 256 sites, history holds eight views. Checksum agreement supplements independent tests. Units are µs per complete replay.

| Case | Operation | F0 | F2 | F3 | Next |
| --- | --- | --- | --- | --- | --- |
| build | game | 302.09 | 201.81 | 218.17 | 164.92 |
| dense | game | 422.74 | 122.69 † | 134.61 | 119.05 |
| history | game | 74.01 | 36.50 | 45.57 | 30.25 |
| static | game | 176.57 | 114.17 | 138.59 | 87.00 |
| burst | game | 238.29 | 109.92 | 95.52 | 97.34 |

| Family / fixture | Contrast | Worker range A | Worker range B | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| play / build / game | F2 → Next | 198.99–201.85 | 164.77–167.89 | -17.2 | 0.7 | lower |
| play / burst / game | F2 → Next | 107.30–111.13 | 96.79–98.89 | -11.0 | 2.5 | lower |
| play / dense / game | F2 → Next | 122.66–123.18 | 117.17–120.18 | -3.4 | 0.7 | drift |
| play / history / game | F2 → Next | 36.06–36.85 | 29.79–30.57 | -17.9 | 2.1 | lower |
| play / static / game | F2 → Next | 112.99–122.57 | 86.91–103.97 | -23.1 | 0.8 | lower |
| play / build / game | F0 → Next | 301.16–302.27 | 164.77–167.89 | -45.4 | 0.6 | lower |
| play / burst / game | F0 → Next | 235.94–240.88 | 96.79–98.89 | -58.9 | 2.0 | lower |
| play / dense / game | F0 → Next | 419.46–430.91 | 117.17–120.18 | -72.1 | 0.7 | lower |
| play / history / game | F0 → Next | 72.49–75.06 | 29.79–30.57 | -58.9 | 2.6 | lower |
| play / static / game | F0 → Next | 173.62–184.79 | 86.91–103.97 | -49.9 | 0.8 | lower |
| play / build / game | F3 → Next | 217.11–219.29 | 164.77–167.89 | -24.0 | 0.8 | lower |
| play / burst / game | F3 → Next | 94.84–96.04 | 96.79–98.89 | 2.0 | 2.0 | band |
| play / dense / game | F3 → Next | 134.32–134.63 | 117.17–120.18 | -11.6 | 2.0 | lower |
| play / history / game | F3 → Next | 45.40–46.00 | 29.79–30.57 | -33.6 | 1.7 | lower |
| play / static / game | F3 → Next | 136.73–146.71 | 86.91–103.97 | -36.4 | 0.8 | lower |

Next saves roughly 45–72% versus Compact on these loops. Four F2 comparisons clear the benefit screen. Dense remains undecided against F2. This evidence covers short rays. Long traversals were measured independently.

Separate synchronous sample, worker 1, 128 calls, µs per replay. These tails do not replace the repeated timing windows.

| Scenario | µs p50 | p95 | p99 | Max | B/replay | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- |
| build | 177.7 | 184.8 | 198.1 | 203 | 46464 | 0/0/0 |
| dense | 120.1 | 123.8 | 171.5 | 179.7 | 46464 | 0/0/0 |
| history | 30.7 | 31.3 | 34.7 | 35.2 | 46464 | 0/0/0 |
| static | 87.3 | 90.4 | 95 | 120.5 | 5808 | 0/0/0 |
| burst | 97.1 | 100.8 | 118.9 | 365.9 | 431400 | 1/0/0 |

### Heat and independent environmental geometry

Microseconds per job. The thermal replay includes acquisition. See [consumer boundaries](Consolidation.2A-Compatibility.md).

| Case | Operation | F0 | F2 | F2Word | F3 | F3Word | Next | NextWord | Resolved |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| room | acquisition | 5.66 | 4.23 | 0.36 | 3.04 | 0.43 | 3.42 † | 0.31 | — |
| room | initialHeat | 9.91 | 8.89 | 7.24 | 8.70 | 7.37 | 8.42 | 7.26 | — |
| room | reconcile | 15.36 | 13.88 | 9.90 | 12.70 | 9.98 | 13.06 | 9.82 | — |
| room | advance | 2.56 | 2.56 | 2.56 | 2.55 | 2.54 | 2.56 | 2.55 | — |
| room | heatReplay | 55.62 | 52.59 | 44.62 † | 50.74 | 45.25 | 50.25 | 45.07 | — |
| room | smoke512 | 21.53 | 13.32 | — | 17.68 | — | 10.65 | — | 6.31 |
| room | shelter64 | 19.88 | 11.19 | — | 12.06 | — | 11.92 | — | — |

Twenty-four masks remove 256 point reads in the room. The complete NextWord replay improves 10.5% over the classified path and 19.2% over Compact. F2Word drift prevents a ranking there. The unchanged advance takes about 2.56 µs. Resolved access cuts solid-map extraction by 40.4%. Upstream shelter costs about 0.73 µs more per 64 casts than F2 (about 7%, within band) and about 8 µs less than Compact. Conversion and ray setup remain in that path. No claim about downstream simulation speed.

## Lifetime in the editable sandbox

Each group of five rows is one worker in execution order. Load includes startup and potentially JIT. Paced runs follow unpaced runs. After 32 warmups, 240 steps represent four simulated seconds. Hold eight snapshots, change six door cells and remesh four regions every fourth step, cast once and read 32 cells every step. No drawing. Active elapsed excludes pacing sleep. Divide total active time by 4, 240 or 120 to obtain the next three columns. All percentiles and maxima are synchronous µs, nearest rank. Edit p99 covers 60 stage-to-publish intervals. Consumer includes remeshing. CPU is process time divided by four.

| Path | Load µs | Active µs/s | µs/60 | µs/30 | Median | p95 | p99 | Max | Edit p99 | Acquire p99 | Consumer p99 | B/step | Process ms/s | GC 0/1/2 |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| F0 | 76209.7 | 1158.4 | 19.31 | 38.61 | 1.6 | 73.2 | 76.4 | 77 | 4.5 | 0.1 | 74.2 | 1162 | 3.91 | 0/0/0 |
| F2 | 9218.1 | 857.4 | 14.29 | 28.58 | 1 | 54.5 | 55.1 | 58.2 | 0.6 | 0.1 | 54.6 | 728 | 0.00 | 0/0/0 |
| F3 | 3220.7 | 926.6 | 15.44 | 30.89 | 1.2 | 59.1 | 61 | 62.6 | 4 | 0.1 | 57.7 | 738 | 0.00 | 0/0/0 |
| Next | 11620.8 | 804.1 | 13.40 | 26.80 | 0.8 | 51.3 | 54.9 | 55.6 | 0.8 | 0.1 | 54.5 | 726 | 3.91 | 0/0/0 |
| Next paced | 975.6 | 1139.8 | 19.00 | 37.99 | 3.4 | 73.2 | 88.7 | 136.8 | 70.1 | 0.3 | 83.5 | 726 | 0.00 | 0/0/0 |
| Next | 15785.5 | 641.0 | 10.68 | 21.37 | 0.8 | 41.4 | 43.5 | 47.1 | 3.5 | 0.1 | 43 | 726 | 0.00 | 0/0/0 |
| F3 | 5727.4 | 909.0 | 15.15 | 30.30 | 1.2 | 57.8 | 59.9 | 61.3 | 2.5 | 0.1 | 59.2 | 738 | 3.91 | 0/0/0 |
| F2 | 8931.3 | 838.7 | 13.98 | 27.96 | 1 | 53.1 | 56.1 | 61.8 | 0.8 | 0.1 | 55.7 | 728 | 0.00 | 0/0/0 |
| F0 | 32653.4 | 1153.0 | 19.22 | 38.43 | 1.6 | 72.6 | 75.6 | 76 | 2.7 | 0.1 | 74.1 | 1162 | 0.00 | 0/0/0 |
| Next paced | 974.1 | 1096.9 | 18.28 | 36.56 | 3.2 | 72.9 | 82.8 | 92.7 | 9.3 | 0.4 | 78.1 | 726 | 0.00 | 0/0/0 |
| F0 | 39092.7 | 1145.4 | 19.09 | 38.18 | 1.6 | 72.7 | 75.3 | 80.4 | 6.4 | 0.1 | 72.4 | 1162 | 0.00 | 0/0/0 |
| F2 | 9267.7 | 831.2 | 13.85 | 27.71 | 0.9 | 53 | 53.8 | 62.4 | 1.2 | 0.1 | 53.5 | 728 | 0.00 | 0/0/0 |
| F3 | 3237.6 | 897.1 | 14.95 | 29.90 | 1.2 | 57.1 | 59.2 | 62.4 | 3.6 | 0.1 | 58.7 | 738 | 0.00 | 0/0/0 |
| Next | 11513.2 | 635.1 | 10.59 | 21.17 | 0.8 | 40.1 | 41 | 46.7 | 0.8 | 0.1 | 40.4 | 726 | 0.00 | 0/0/0 |
| Next paced | 961.3 | 1059.8 | 17.66 | 35.33 | 3.1 | 71.2 | 83.9 | 109.7 | 11.5 | 0.3 | 73.1 | 726 | 0.00 | 0/0/0 |

Paced p99 was 82.8–88.7 µs, including one worker with a 70.1 µs edit p99. The 10 MHz clock barely resolves single acquisitions. Process accounting advanced in 15.625 ms increments so zero means below resolution. Four seconds with zero collections cannot bound rare pauses. Use the isolated live-owner measurements below. Some replay heap deltas include loss of seed references and are negative. No frame rate or long-run CPU guarantee follows.

## Storage and lifecycle

Managed bytes after forced collection outside timing, ranges across two runs. Sites is the fixture label or generated root count. Next view isolates the retained reader. Allocated is construction traffic, neither peak nor live bytes.

| Shape | Sites | Compact | Lean | Uniform | F2 | Fixed | Next | Next view | Next allocated |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| roots | 256 | 159912 | — | — | 18720 | 212080 | 18704 | 18304 | 217672 |
| cluster | 256 | 156064 | — | — | 18504 | 209528 | 18488 | 18088 | 217456 |
| roots | 4096 | 1861152 | 311616 | 1568744 | 205344 | 3036136 | 205328 | 204928 | 3505376 |
| cluster | 4096 | 1854992 | — | — | 205344 | 3029976 | 205328 | 204928 | 3505376 |
| roots | 65536 | 26597416 | 6441792 | 24681552 | 3154464 | 45958640 | 3154448 | 3154048 | 50974064–50980088 |
| cluster | 65536 | 26597416 | — | — | 3154464 | 45958640 | 3154448 | 3154048 | 50974064 |
| checker | 256 | 288984 | — | — | 155936 | 212080 | 155920 | 155520 | 217672 |
| dense | 256 | 288936 | — | — | 155936 | 212080 | 155920 | 155520 | 217672 |
| ordinary | 32 | 32384 | — | — | 23464 | 30344 | 23448 | 21552 | 31384 |
| resident | 4174 | 1957712 | — | — | 600536 | 3081944 | 600520 | 600120 | 3913952 |
| expanded | 4196 | 1967824 | — | — | 605880 | 3097256 | 605864 | 605464 | 3928912 |

Sparse complete owner passes the 10% F2 screen. At 65,536 sites it uses 88% less than Compact. Construction allocates about 51 MB versus roughly 12 MB for Lean. The dense cases pay for word arrays. Peak polling across workers reached 234,848,256 B for a process, with no attribution to a particular object. Sampled staged bytes below show transient ownership. Neither measurement isolates the instantaneous build peak.

Worker 1 in bytes except slots. Growth proceeds from 4,096 staged sites through publication, one change, 16,384 sites, one small edit (Idle) and removal of all sites. The last four columns are separate eight-view release deltas after eight publications starting at 4,096 sites.

| Owner | Init | Staged | Published | Edit | Burst | Idle | Retired | Slots | Repeat | Spread | Cancel | Stream |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| F0 | 2880 | 1553016 | 1861152 | 1861152 | 6528952 | 6528160 | 773768 | 0 | 31552 | 2105072 | 3264 | 38248 |
| F2 | 2496 | 2732280 | 205512 | 205544 | 795368 | 795336 | 2760 | 3 | 23936 | 1132352 | 23808 | 26688 |
| F3 | 2312 | 2732096 | 3036136 | 3036136 | 11341184 | 11340392 | 1598288 | 17519 | 28544 | 2518128 | 28544 | 33984 |
| Next | 2480 | 2732264 | 205496 | 205528 | 795352 | 795320 | 2744 | 3 | 23872 | 1132288 | 0 | 26624 |

Idle keeps the actual population. Retiring pending capacity leaves three slots in Next. Repeated edits release about 24 KB of history, distributed changes over 1.1 MB. Cancelled edits retain no additional observations in Next. Small negative net differences in raw samples reflect heap measurement noise.

## Construction and publication

Nanoseconds per operation. Owner construction includes the harness wrapper. Visible includes staging. Publish excludes it. Stream is insertion and removal of 64 sites. Fill alternates occupied and empty with publication. Only aligned 4³ uses a matched Compact direct edit here.

| Case | Operation | F0 | F2 | F3 | Lean | Next |
| --- | --- | --- | --- | --- | --- | --- |
| init | owner | 172.0 | 93.2 | 98.4 | 340.4 | 90.7 |
| 1 | load | 800.2 | 310.9 | 260.2 | 827.9 | 311.9 |
| 256 | load | 83451.1 | 32964.9 | 18729.7 † | 15290.0 | 32181.8 |
| 4096 | load | 1325400.0 | 1085114.3 | 505816.7 | 214822.9 | 1034686.7 † |

| Case | Operation | F0 | F0Direct | F2 | F3 | Next | NextDirect |
| --- | --- | --- | --- | --- | --- | --- | --- |
| batch1 | visible | 1214.5 | — | 359.3 | 682.3 | 370.5 † | — |
| batch1 | publish | 1091.6 | — | 283.2 † | 530.4 | 276.6 † | — |
| batch8 | visible | 5124.4 | — | 1726.8 | 1929.6 | 1652.4 | — |
| batch8 | publish | 4338.2 | — | 1219.0 † | 1139.2 | 1237.4 | — |
| batch256 | visible | 128635.0 † | — | 61547.1 | 43407.2 | 58551.0 | — |
| batch256 | publish | 102077.6 | — | 39394.5 | 19050.8 | 38302.0 | — |
| identity | cancel | 347.0 | — | 292.7 | 315.9 | 144.5 | — |
| identity | none | 42.6 | — | 40.3 | 40.9 | 40.6 | — |
| identity | same | 93.2 | — | 277.5 † | 282.7 | 126.5 | — |
| stream | pair | 52538.1 | — | 20039.9 | 14053.1 | 18848.0 † | — |
| aligned4 | fill | 3722.8 | 718.3 | 1127.1 | 1964.1 | 1633.3 | 336.2 |
| aligned8 | fill | 25958.3 | — | 6506.2 | 14082.7 | 10658.0 | 293.9 |
| aligned16 | fill | 200770.7 | — | 49899.0 † | 110796.3 | 83097.8 | 334.4 |
| offset4 | fill | 6315.6 | — | 2195.8 | 2654.2 | 2510.9 | 1753.9 |
| offset8 | fill | 29790.1 | — | 7841.5 | 14888.0 | 11962.9 | 5570.8 |
| offset16 | fill | 211215.3 | — | 51988.2 | 112200.0 | 85676.7 | 35385.1 |

Direct aligned 16³ takes roughly 334 ns versus 83 µs through individual adapter calls. Offset replacement expands internally. Cancellation saves about 51% versus F2 through identity preservation. Staging the already present value costs 37% more than Compact. Fixed wins the 256-change publish by about 2×. The candidate must encode and compare changed rows and replace sorted bucket contents. These differences are consistent with that work, without isolating every instruction.

## Query costs

Nanoseconds per operation. Random uses 256 preselected addresses among 4,096 sites. Other operations target the first checker region or a missing root. Copy emits 256 ordered positions. Some controls construct masks from 64 points.

| Case | Operation | F0 | Lean | F2 | F3 | E1 | Next | Adapter |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 4096 | random | 58.7 | 31.5 | 28.4 | 39.6 | 42.5 | 19.1 | 26.0 |
| 4096 | miss | 41.3 | 42.1 | 41.8 | 36.8 | — | 39.2 | — |
| 4096 | class | 480.8 | 19102.0 | 48.6 | 69.9 | — | 41.2 | — |
| 4096 | copy | 651.3 | — | 534.8 | 295.1 | — | 518.4 | 904.5 |
| 4096 | count | 212.8 | — | 69.7 | 48.9 | — | 54.6 | — |
| 4096 | presence | 112.2 | — | 51.3 | 45.7 | — | 37.1 | — |
| 4096 | mask | 2653.4 | 1554.6 | 47.7 | 58.9 | — | 36.2 | — |
| 4096 | offset | 2016.1 | 1532.9 | 287.8 | 1028.3 | — | 221.1 | — |

Fixed saves work on simple word access. Next costs 76% more for ordered copy, 12% more for count and 7% more for a miss. Bridging adds about 36% to Next random reads and 75% to copy with temporary output and conversion. Avoid mandatory translation on hot paths.

Nanoseconds per entire batch, including handle resolution and change detection.

| Case | Operation | F2 | F3 | Next | Local | Word |
| --- | --- | --- | --- | --- | --- | --- |
| stationary | read1 | 45.5 | 53.1 | 35.1 | 42.9 | 39.5 † |
| stationary | read4 | 122.4 | 155.0 | 92.8 | 57.9 | 40.5 |
| stationary | read16 | 430.7 | 560.2 | 331.8 | 132.9 | 56.8 |
| stationary | read64 | 1665.8 | 2174.2 | 1280.1 | 446.0 | 110.1 |
| stationary | read256 | 6582.2 | 8666.6 | 5128.1 | 1642.6 | 307.4 † |
| stationary | read1024 | 26526.1 † | 34532.2 | 20292.2 | 6441.0 | 1105.0 |
| move | read1 | 45.5 | 52.8 | 35.0 | 42.6 | 39.4 |
| move | read4 | 122.5 | 154.8 | 94.0 | 58.5 | 40.6 |
| move | read16 | 430.3 | 558.5 | 329.2 | 134.3 | 120.0 |
| move | read64 | 1639.3 | 2072.5 | 1243.6 | 493.2 | 429.5 |
| move | read256 | 6595.4 | 8365.1 | 5023.3 | 1958.0 | 1721.8 |
| move | read1024 | 26355.6 | 33444.3 | 19710.9 | 7976.3 | 6905.1 |
| random | read1 | 44.5 | 49.9 | 34.5 | 42.3 | 37.5 |
| random | read4 | 121.1 | 144.4 | 93.5 | 115.5 | 109.5 |
| random | read16 | 423.2 | 525.9 | 320.2 | 407.4 | 389.3 |
| random | read64 | 1737.2 | 2488.2 | 1240.2 | 1641.0 | 1549.3 |
| random | read256 | 7435.4 | 10267.3 | 4982.0 | 6649.5 | 6309.8 |
| random | read1024 | 29749.3 | 41772.2 | 19900.1 | 26893.2 | 25550.5 |
| gap | read1 | 46.2 | 53.1 | 35.0 | 42.8 | 40.8 |
| gap | read4 | 124.1 | 155.8 | 94.6 † | 58.6 | 44.4 |
| gap | read16 | 438.4 | 569.3 | 330.9 | 135.6 | 64.6 |
| gap | read64 | 1683.7 | 2196.1 | 1289.7 | 451.4 | 112.9 † |
| gap | read256 | 6764.8 | 8698.0 | 5137.5 | 1693.9 | 306.3 |
| gap | read1024 | 26586.5 | 34779.6 | 20187.5 | 6624.0 | 1093.1 |

Four stationary reads justify reuse on this fixture. Four scattered reads cost more through a handle. Choose by known locality. A word here exploits an x-axis sequence and retains both planes.

## Traversal and optional maintenance

Nanoseconds per cast. Approach begins outside resident support. Gap includes an off-ray resident near the origin. Unknown places unavailable support before the candidate.

| Case | Operation | F0 | F2 | F3 | Next | NextClip | NextCoarse |
| --- | --- | --- | --- | --- | --- | --- | --- |
| gap16 | Closest | 328.5 | 292.5 | 343.8 | 296.4 | 303.7 | 335.3 |
| gap16 | Any | 328.2 | 295.4 † | — | 301.4 | 314.0 | 346.9 |
| door16 | Closest | 404.2 | 410.2 | 349.0 | 415.3 | 423.6 | 452.9 |
| door16 | Any | 408.1 | 419.6 | — | 425.0 † | 433.2 † | 464.7 |
| unknown16 | Closest | 374.7 | 296.9 | 349.5 | 302.1 | 308.9 | 342.7 |
| unknown16 | Any | 379.9 | 310.7 | — | 311.8 | 320.2 | 353.6 |
| dense16 | Closest | 282.7 | 147.9 | 171.6 | 156.5 † | 165.8 † | 196.7 † |
| dense16 | Any | 254.7 | 158.9 | — | 166.4 | 175.9 † | 207.7 † |
| oblique16 | Closest | 351.1 | 333.3 | 395.0 | 333.7 | 347.3 | 388.5 |
| oblique16 | Any | 349.3 | 343.1 | — | 342.2 | 355.9 | 398.3 |
| approach16 | Closest | 214.4 | 133.5 | 137.1 | 137.8 | 138.2 | 169.8 |
| approach16 | Any | 221.0 | 142.6 | — | 148.2 | 148.7 | 181.5 |
| gap64 | Closest | 364.6 | 328.2 | 367.0 | 330.2 | 336.1 | 372.1 |
| approach64 | Closest | 215.1 | 175.5 | 156.8 † | 174.3 | 145.5 | 172.5 |
| gap256 | Closest | 532.9 | 502.3 | 442.1 | 449.2 | 461.6 | 490.5 |
| approach256 | Closest | 213.5 | 346.4 | 238.7 | 301.6 | 139.6 | 171.0 |
| gap4096 | Closest | 3876.5 | 3853.1 | 1880.9 | 2947.8 | 2931.4 | 1082.6 |
| approach4096 | Closest | 213.8 | 3650.9 | 1677.0 | 2738.9 | 139.2 | 170.9 |
| gap65536 | Closest | 57521.8 † | 57189.0 | 25037.3 | 42427.4 | 42579.3 | 1512.3 † |
| approach65536 | Closest | 215.6 | 56474.8 | 24688.7 | 42199.2 | 140.9 | 170.9 |

The 65,536 approach costs about 42 µs direct versus 216 ns Compact and 141 ns clipped. The same length inside the support envelope exposes the limits of clipping. Fixed also wins the direct gap and short door cases. Two diagnostic workers held two roots and one 1,048,576-cell gap constant while changing box half-width from 2²¹ to 2³⁵. Coarse traversal took roughly 8–16 µs per cast versus hundreds of µs direct over 16 repeats. This is a scale check outside the timing screen.

Nanoseconds per edit including publication on 4,096 roots.

| Case | Operation | F2Direct | NextDirect | F2Clip | NextClip | F2Coarse | NextCoarse |
| --- | --- | --- | --- | --- | --- | --- | --- |
| neutral | visible | 344.16 | 328.81 | 335.76 † | 323.77 | 345.03 | 346.45 |
| outer | visible | 340.33 | 338.37 | 24226.61 | 20306.08 | 24412.50 | 20682.37 |
| interior | visible | 298.95 | 294.84 † | 24100.48 | 20348.10 | 24440.72 | 20486.10 |

Neutral membership shares summaries. Removing an extreme rescans 4,096 entries and can cost about 20 µs versus 0.34 µs direct. The case labelled interior is interior in x but extreme in y, so it also rescans. A genuinely non-extreme deletion remains unmeasured.

At edges 16, 64 and 256 a homogeneous Next cube needs 1, 64 and 4,096 entries with zero separate payload. Production Uniform handles edge 2²⁰ and exceptions without that expansion. Extent diagnostics include first-use effects and different work. They justify retaining the separate capability without timing a winner.

The final [ownership diagnostic](evidence/consolidation.2a/exceptionOwnership/exceptionOwnership1.jsonl) isolates an island in air, full replacement, one cavity, two opposite cavities and restoration. All five historical states passed. At 256³ cells Next retained one row for the island and 4,096 for the other states. The latter require 198,656 estimated directory bytes per view before accounting for sharing and array overhead. All five need zero separate occupancy payload. Allocations over the sequence were 6,814,272 B for tiled staging versus 21,072 B for Uniform. Uniform alone repeated the full sequence at edge 2²⁰. This is a single allocation diagnostic including first-use effects. It supports retaining Uniform when large overwrites matter.
