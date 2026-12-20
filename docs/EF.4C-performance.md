# EF.4C · When to prepare wind observations

[Report](EF.4C.md) · [Frozen questions](EF.4C-plan.md) · [All 160 comparisons with ranges](evidence/ef.4c/results.md) · [Work counts](evidence/ef.4c/warm/worker1.work.csv) · [Worker](../examples/Spatial.Observations.Sample/Measurements.cs) · [Workloads](../examples/Spatial.Observations.Sample/Workloads.cs)

**Resolve once for Survey.** Direct published wind was close to native in median cost. Materializing the 1,024-cell slice saved time for thousands of reads between changes. An undersized cache could be twenty times slower than direct.

## Measurement boundary

Ryzen 7 7800X3D, Windows, SDK 11.0.101, .NET 11.0.1 workstation GC, ordinary Release defaults, no DOTNET or COMPlus overrides. Unpaced elapsed wall time on one thread. Three independent serial workers per set. Each CSV row is one worker's mean over its listed repetitions. Tables use the median of the three means. Ranges describe between-process variation, without pooling or percentile claims. First workshop creation through first discovered sample after process entry was 14.97 ms (14.34–18.04), 5,952 allocated bytes. Excludes process launch. No rendering or concurrent timing claims.

The [original workers](evidence/ef.4c/worker1.csv) at 97d347f timed some cases before runtime warm-up settled. Worker 1 took 200.6 µs to build and read once at startup versus 14.7 µs for the same page later. At 10275aa the sole corrective rerun added two seconds of representative work after cold measurement and at least 64 calls per case before calibration. The corrected comparison was 14.74 vs 14.71 µs. Retain [all six workers](evidence/ef.4c/). Fixed order, adaptive loop counts, runtime specialization and host noise still limit fine comparisons. The same work CSV was produced in all three corrected processes. No tuning based on held-out demand. A repeatable 20% complete saving is the investigation threshold.

## Direct overhead and storage

100,000 uniform positions within a local slice. All eight warmed paths measured **0 B** per batch with inputs, outputs and any page storage ready. Native calls the concrete Breeze adapter including support, override, AHFF and Reading. Public calls the same through IField. This comparison cannot isolate the cost of Reading relative to raw Vector3 arithmetic. Known volume checks one supplied candidate, resolving membership via binary search. Discovery adds an eight-volume scan and requires a unique channel match. It excludes the example's optional allocating enumeration of all external candidates. Batch writes an output span and reduces it in a second pass. Other loops consume X immediately.

| Path | ns/point | ms/batch | ms range |
|---|---:|---:|---:|
| Native | 14.32 | 1.432 | 1.431–1.437 |
| Public | 14.31 | 1.431 | 1.423–1.889 |
| Bound with registration clipping | 15.29 | 1.529 | 1.515–2.368 |
| Known volume | 24.45 | 2.445 | 2.444–2.487 |
| Discover | 48.50 | 4.850 | 4.810–4.876 |
| Explicit batch | 16.48 | 1.648 | 1.647–1.684 |
| Ready page | 4.49 | 0.449 | 0.437–0.457 |
| 64 ready tiles, linear lookup | 41.11 | 4.111 | 4.086–4.168 |

Public minus native was about −0.01 ns and bound minus native +0.97 ns in medians. Outliers make a strict overhead bound unjustified. One-point public and native calls took 29.6 and 27.1 ns including harness overhead. The batch API did not demonstrate a throughput advantage. On a million nearby reads the layered temperature native/public/bound medians were 1.11/1.35/2.99 ns and reservoir 1.74/1.77/2.79 ns, numerically the same in ms per million. Dispatch and clipping matter more for trivial providers. No recurring allocations here.

| Operation | Median | Allocated B |
|---|---:|---:|
| Workshop with eight registrations, publication and sources | 6.94 µs | 5,416 |
| Filtered discovery only | 25.6 ns | 0 |
| Resolve volume and channel key | 7.9 ns | 0 |
| Bind existing wind field | 50.2 ns | 136 |
| Validate / reject changed geometry | 9.6 / 8.4 ns | 0 |
| Recheck two air routes after remote publication | 469 ns | 0 |
| Build exact page | 14.71 µs | 16,504 |
| Volatile store, acquire, drop reference | 5.3 ns | 0 |

These are separate controls. Do not sum them into inclusive timings. Release measures reference operations, with no synchronous reclamation. One velocity or double reading occupies 16 B, material 2 B, world point 24 B. The AHFF raw backing is 396 B (baseline plus 32 vector entries). A full page adds 16,384 B of readings, a 4×4 tile 256 B plus overhead (376 B creation traffic per additional tile). Preparation shares the immutable source. A fresh wind plus binding and page allocated about 18,008 B per revision. After all timing a separate managed heap census across 256 held independent snapshots with common registration measured +4,468,712 B in each worker, about 17,456 B each. Heap estimates include runtime noise and exclude the preallocated reference array. They do not measure process working set.

With 0/1/8 previous revisions plus current, logical page payload is 16/32/144 KiB. Refresh medians were 23.44/15.08/14.98 µs with similar allocation. The first-case penalty remains unexplained. There is no evidence here that retaining history intrinsically accelerates refresh.

## Break-even and budget

Calculated from warm component medians, 14,712 ns divided by (15.29 − 4.49) ns gives about **1,360 reads** before replacement. This estimate excludes differences in loop shape. Observed costs below include current-source check, preparation where used, reading and dropping the page. Point generation and authoritative publication are outside this comparison.

| Reads | Direct µs | Full µs |
|---:|---:|---:|
| 1 | 0.022 | 14.74 |
| 16 | 0.214 | 15.86 |
| 256 | 3.35 | 16.57 |
| 1,024 | 13.21 | 19.38 |
| 10,000 | 128.76 | 58.22 |
| 100,000 | 1,551.51 | 448.71 |

With 4,096 uniform points full also won, so the sampled crossover lies between 1,024 and 4,096 for this distribution. No exact switching point was measured.

Complete observation cost in µs for 4,096 reads, starting without preparation. FIFO slots are 4×4 tiles. Bypass fills one slot then reads misses directly. Mixed uses one scattered probe for four near probes. Teleport changes patch every 32 reads. Movement crosses eight tile columns. Held-out seed 45107 mixes two patches and scattered demand.

| Demand | Direct | Full | 8 slots | 2 slots | 1 slot | Bypass |
|---|---:|---:|---:|---:|---:|---:|
| Identical | 54.86 | 32.66 | 33.39 | 33.47 | 33.68 | 33.49 |
| Nearby | 54.69 | 32.61 | 33.47 | 33.93 | 33.62 | 33.44 |
| Uniform | 62.95 | 32.87 | 1,092 | 1,052 | 1,084 | 74.17 |
| Two alternating | 53.38 | 32.61 | 35.00 | 34.78 | 1,060 | 60.46 |
| Moving | 51.67 | 32.63 | 44.16 | 38.37 | 37.50 | 67.16 |
| Teleport | 53.79 | 32.59 | 34.75 | 34.49 | 68.21 | 54.18 |
| Mixed | 54.03 | 32.54 | 252.59 | 333.66 | 432.34 | 76.80 |
| Held out | 54.22 | 33.40 | 289.75 | 533.36 | 734.07 | 65.90 |

Alternating two hotspots at budgets 8/2/1 built 2/2/4,096 tiles, hit 4,094/4,094/0 times and allocated 888/840/1,540,176 B. One slot forced 65,536 source evaluations. Bypass used 2,064 evaluations and 456 B. Held-out full saved 38% against direct. Eight slots built 911 tiles and allocated 342,672 B. One tile for fixed demand cost 456 B and ran close to full. Use small pages for predictable compact demand, direct for sparse or uncertain lifetimes, and test the whole region for broad reuse. EF.2F's held-out lazy winner did not carry over.

## Churn and unrelated work

16 frames including creation, publication, validation or rebuild, 1,024 reads per reader per frame and reference retirement. Four sequential readers in the shared row. Batched edits change two remote records before one publish. Rebuild reacts to every publication, validation compares the actual source and relevant geometry. All start with one publication of each kind.

| Workload | Direct µs | Rebuild µs | Validate µs | Registry / wind publications | Validated builds | Validated B |
|---|---:|---:|---:|---:|---:|---:|
| Numerical only | 327 | 357 | 329 | 1 / 16 | 16 | 291,984 |
| Moving requests | 299 | 103 | 102 | 1 / 1 | 1 | 21,864 |
| Remote geometry | 295 | 327 | 105 | 16 / 1 | 1 | 29,544 |
| Local geometry | 299 | 330 | 332 | 16 / 16 | 16 | 302,544 |
| Four readers | 1,157 | 358 | 361 | 1 / 1 | 1 | 21,864 |
| Batched remote | 292 | 326 | 105 | 16 / 1 | 1 | 32,184 |
| Static | 297 | 102 | 102 | 1 / 1 | 1 | 21,864 |

Remote validation avoided 15 rebuilds and 247,560 B compared with unconditional rebuild. Numerical churn saved no clear time with a page and cost about 264 kB extra. Direct is preferable there. No subpage repair on change. In the diagnostic CSV discarded cells include final retirement, full hits include first reads after eager preparation and lazy hits exclude the creating read. Counts refer to the wind path. Adjacency validation is separate.

Expanding only the enclosing island from 128 m to 128 km per side gave **33.01 vs 32.57 µs** (32.72–33.10 vs 32.53–32.64). Both performed eight registration checks, one discovered read, 1,024 prepared entries, 4,096 lookups and 16,504 B allocation. Same answer, within the declared 20% screen. No boundary-motion or infinite-world claim.

| Volumes | Discover ns | Known ns | Bound ns |
|---:|---:|---:|---:|
| 16 | 59.8 | 31.0 | 18.0 |
| 1,024 | 1,379 | 38.7 | 15.4 |
| 16,384 | 35,433 | 35.4 | 14.6 |
| 100,000 | 224,203 | — | — |

The linear scan examines all rows. Each extra volume has an unrelated channel association. Extra provider snapshots are kept alive for known/bound controls through 16,384. There is one relevant provider and no timed scan through external owners. Total provider count affects storage. The cold example list search scales with candidates times published entries. Known lookup scales logarithmically in registrations plus local channel search, route checking with local adjacency and endpoint lookups. Direct demand scales with reads, exact page cost with sampled cells (area at one layer, volume for a 3D region), retained storage with live snapshots. These last scaling descriptions follow the implementation. This campaign does not isolate all factors, establish a universal cache policy or justify a new dependency graph.
