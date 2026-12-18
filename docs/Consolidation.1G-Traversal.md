# Consolidation.1G | Discovery, ray proofs and reuse

[Summary](Consolidation.1G.md) · [Representation](Consolidation.1G-Architecture.md) · [Paired screens](evidence/consolidation.1g/screens.csv). † means drift. Timing tables give medians of three workers. Open and drift rows cannot establish equivalence.

## Unrelated work

[Ordinary comparison](../scripts/Consolidation1G/Reads.cs) uses 256 occupied roots with a second ordinary cell in the requested root. Point addresses use ticks on the extension and metres on F2. Class, count and presence request an aligned 8 m cube. Both populations in this table give the same local answers. Remote detail is about 97.7 km away from the 4,096 m path. Flags exceed 5% and noise. Fails exceed 10% with stable consistent regressions.

| Detail | Request | F2 ns | G3 ns | Paired % | Noise % | Screen |
| --- | --- | --- | --- | --- | --- | --- |
| none | any | 53.0 | 129.5 | 142.9 | 1.7 | fail |
| none | class | 50.7 | 129.9 | 155.7 | 1.4 | fail |
| none | copy | 395.9 | 399.4 | 2.0 | 6.8 | drift |
| none | count | 118.8 | 129.3 | 9.0 | 1.6 | flag |
| none | mask | 47.7 | 52.4 | 9.6 | 10.7 | open |
| none | miss | 38.2 | 41.5 | 8.0 | 1.3 | flag |
| none | point | 46.6 | 49.6 | 5.4 | 1.3 | flag |
| none | publish | 249.1 | 555.5 | 121.9 | 13.3 | fail |
| none | ray16 | 386.1 | 415.0 | 7.1 | 9.2 | drift |
| none | ray4096 | 45973.4 | 46129.1 | 0.5 | 3.9 | drift |
| none | visible | 338.4 | 682.5 | 101.0 | 13.1 | drift |
| remote | any | 53.0 | 139.2 | 161.9 | 3.1 | fail |
| remote | class | 50.3 | 139.8 | 177.9 | 0.6 | fail |
| remote | copy | 396.1 | 412.5 | 4.5 | 1.9 | drift |
| remote | count | 119.5 | 139.0 | 18.0 | 2.1 | drift |
| remote | mask | 47.9 | 3169.1 | 6411.0 | 2.2 | fail |
| remote | miss | 38.2 | 51.4 | 34.1 | 1.0 | fail |
| remote | point | 47.3 | 59.7 | 27.7 | 1.5 | fail |
| remote | publish | 246.6 | 551.6 | 124.3 | 11.6 | fail |
| remote | ray16 | 386.6 | 714.9 | 87.1 | 11.2 | fail |
| remote | ray4096 | 46306.5 | 125766.7 | 169.7 | 2.1 | fail |
| remote | visible | 338.9 | 694.3 | 104.9 | 14.8 | drift |

The empty-state shortcut avoids a detail allocation per root. It leaves conversion, method and publication overhead. Count supplies class and presence by doing more work than F2's specialized early exits. Publish includes private writer updates and pairing, excluding the stage call. The no-detail 16 m and 4,096 m ray pairs drifted. The separate empty air16 control measured 83.4 ns F2 and 105.5 ns mixed. With distant detail the 4,096 m ray loses 79.46 µs per call, despite no fine intersections. The wrapper takes a different traversal route on all roots. The ordinary mask falls back to 64 measurements on any detail globally. This is a concrete reason to avoid installing the wrapper unconditionally.

Additional cases in ns. Same places the tick 14 m away in this root, next at 1 m, inside at the origin, manyWorld in 1,024 remote roots and manyLocal in 1,024 local metres. Some counts, masks and enumeration results deliberately differ because G0 lacks the refined data. Treat those as cost context only. The fixed ordinary edit at (7,7,7) is outside the refined metres.

| Case | Operation | G0 | G3 |
| --- | --- | --- | --- |
| same | point | 45.3 | 68.5 |
| same | miss | 38.6 | 52.0 |
| same | class | 48.5 | 17198.7 |
| same | count | 95.5 † | 17287.8 |
| same | any | 50.2 | 17262.5 |
| same | mask | 46.1 | 3545.7 |
| same | copy | 373.2 | 27723.4 |
| same | ray16 | 353.9 | 59321.3 |
| same | ray4096 | 46194.8 | 184409.8 |
| same | visible | 347.1 † | 753.9 |
| same | publish | 250.5 † | 605.3 |
| next | point | 45.5 | 68.3 |
| next | miss | 38.6 | 52.1 |
| next | class | 48.5 | 17308.5 |
| next | count | 95.6 | 17245.5 |
| next | any | 50.4 | 17246.6 |
| next | mask | 46.1 | 3542.2 |
| next | copy | 373.9 | 28049.9 |
| next | ray16 | 358.3 | 59067.7 |
| next | ray4096 | 46280.3 | 184626.8 |
| next | visible | 344.1 | 772.1 |
| next | publish | 245.2 | 602.9 |
| inside | point | 45.6 | 128.0 |
| inside | miss | 38.7 | 52.2 |
| inside | class | 48.5 | 18029.1 |
| inside | count | 95.4 | 17445.6 |
| inside | any | 50.4 | 17450.6 |
| inside | mask | 46.0 | 3564.8 |
| inside | copy | 373.6 | 27842.5 |
| inside | ray16 | 361.8 | 59657.9 |
| inside | ray4096 | 46479.3 | 183854.9 |
| inside | visible | 348.5 | 756.5 |
| inside | publish | 249.2 | 613.5 |
| manyWorld | point | 45.6 | 63.4 |
| manyWorld | miss | 38.6 | 54.2 |
| manyWorld | class | 48.6 | 120.2 |
| manyWorld | count | 95.1 | 119.3 |
| manyWorld | any | 50.4 | 119.4 |
| manyWorld | mask | 45.8 | 3420.8 |
| manyWorld | copy | 371.1 | 390.8 |
| manyWorld | ray16 | 351.3 | 659.5 |
| manyWorld | ray4096 | 46264.0 | 129567.2 |
| manyWorld | visible | 342.8 | 721.5 |
| manyWorld | publish | 248.8 | 561.3 |
| manyLocal | point | 45.6 | 133.2 |
| manyLocal | miss | 38.5 | 51.9 |
| manyLocal | class | 48.8 | 22893.4 |
| manyLocal | count | 95.9 | 22819.9 |
| manyLocal | any | 50.4 | 22861.5 |
| manyLocal | mask | 46.7 | 4592.7 |
| manyLocal | copy | 369.8 | 36337.0 |
| manyLocal | ray16 | 355.0 † | 935129.4 |
| manyLocal | ray4096 | 46303.7 † | 1063386.7 |
| manyLocal | visible | 343.0 † | 780.2 |
| manyLocal | publish | 249.2 | 609.9 |

The ray crosses refined metres in these local cases even when it misses their exceptions. For class the same-root miss remains expensive because d1 probes 512 metres. A coarse root filter by itself cannot address both costs.

## Proof contract

[Traversal](../experiments/Spatial.Detail/Traversal.cs) clips a finite parameter interval, steps 16 m roots, skips known-empty ordinary roots without fine membership, then intersects 1 m cells in order. Each refined metre runs a local stepper at its maximum represented depth. Segment coordinates are ticks, directions and origins supplied in metres, and t is the input ray parameter. Resume the metre or root loop after the exact exit. Uniform comparison forces a single depth on the bounded path. The uninstrumented no-detail shortcut uses F2. Traces count the explicit mixed algorithm even on air.

Closest identifies the first occupied **traversal segment** at the tested depth and its half-open interval. It can subdivide a coarser inherited hit. It does not promise the maximal contiguous occupied interval or the source record identity. An earlier gap yields an unresolved closest result with a candidate when available. A later gap cannot undo a verified hit. Any-hit needs only positive evidence. Budget stops count attempted physical intervals. Inspection limits refer to logical depth and can stop conservatively on a metre. Unknown, budget and inspection stops remain distinct.

The mixed kernel requires 16 m aligned bounds, positions bounded by ±2^40 m, finite scaled directions with nonzero components at least 1e−100 in magnitude, a nonzero vector and a finite nonnegative maximum. Use the narrower common supported domain when comparing with F2. Floating-point ties at extreme range, invalid input parity and budget parity with the F2 shortcut need compatibility work.

[Independent checks](../scripts/Consolidation1G/RayChecks.cs) enumerate literal quarter-cell boxes with half-open parallel axes and positive-length intersections. Six layouts × 500 deterministic rays on retained snapshots gave zero unexplained errors in proof, candidate, repeatability, interval or any-hit. Absolute endpoint difference below 1e−9 was required on these short rays. Axis reversals, diagonal ties, near-axis and random obliques are included. Separate signed axis tests rotate the ray through a tick-sized cube and clip exactly at entry. This is stronger than agreement with the shared uniform stepper. It does not exhaustively prove arbitrary mixed-depth obliques, reflected complex scenes, or every numerical limit.

| 16 m | Proof | Fine steps | Returns | Mixed ns | Uniform ns | C* ns | Mixed* ns |
| --- | --- | --- | --- | --- | --- | --- | --- |
| air | miss | 0 | 0 | 105.5 | 410.7 | 398.2 | 105.6 |
| beside | miss | 1024 | 1 | 52135.8 | 128896.6 | 12394.5 † | 52209.7 |
| tiny | hit | 1 | 0 | 369.9 | 40907.9 | 381.2 | 371.3 |
| opening | miss | 4 | 1 | 673.0 | 1331.0 | 662.1 | 671.2 |
| aligned | miss | 12 | 3 | 973.7 | 1522.1 † | 994.8 | 973.7 |
| alternating | hit | 5 | 1 | 675.3 | 1047.5 | 643.9 | 674.3 † |
| coarseFirst | hit | 0 | 0 | 181.5 | 315.2 | 138.3 | 180.7 |
| fineFirst | hit | 1 | 0 | 220.1 | 324.3 | 165.2 | 220.6 |
| cluster | hit | 1 | 0 | 365.2 | 710.8 | 575.7 | 364.6 |
| levels | miss | 28 | 3 | 1236.4 | 3039.2 | 1649.0 | 1244.4 |
| gap | candidate | 4 | 1 | 360.4 | 521.7 | 294.1 | 358.0 |
| late | hit | 0 | 0 | 180.9 | 258.0 | 137.5 | 181.0 |
| signed | hit | 1 | 0 | 250.5 | 791.4 | 326.8 | 249.5 |
| shallow | hit | 1 | 0 | 216.3 | 262.0 | — | — |
| oblique | hit | 1 | 0 | 225.8 | 272.2 | — | — |
| inside | hit | 1 | 0 | 182.3 | 182.7 | 135.5 | 182.7 |
| unknown | unresolved | 4 | 1 | 589.9 | 1246.0 | 625.9 | 586.7 |

Starred columns use the same second ray with tick-aligned origin and a smaller box for 1E FineCast and the new traversal. The first pair starts half a tick above the two lower faces. C explicitly stops at inspection depth on the two unsupported directions. Its matched checks compare proof and containing ordinary cell. Independent box tests provide the finer identity check. [Raw traces](evidence/consolidation.1g/rays/rays1.jsonl) include stops and intervals. [Summary](evidence/consolidation.1g/summary.csv) separates any-hit from closest.

The single opening resumes after four steps. The aligned and offset walls give a miss and a hit respectively. Three depths resume after 4 + 8 + 16 steps. Versus uniform stepping the single-tick hit saves 99.1%, the opening 49.2% and the oblique fixture 17.1% by paired median. Beside takes 1,024 steps and 10,240 page probes for one displaced tick. That is a severe local miss penalty despite beating uniform. A metre is only a first rejection boundary.

## Distance and extent

Closest µs. Remote in this family means displaced **inside a traversed metre**. The unrelated control above uses a distant root. G0 can establish the same miss on the displaced ray without carrying the obstacle. Cluster hits around halfway. Return crosses three aligned wall apertures with long empty space on both sides.

| Case | Operation | G0 | mixed | uniform |
| --- | --- | --- | --- | --- |
| remote16 | closest | 0.083 | 51.858 | 128.124 |
| cluster16 | closest | — | 0.369 | 0.716 |
| return16 | closest | — | 1.009 | 1.502 |
| remote64 | closest | 0.125 † | 52.257 | 375.402 † |
| cluster64 | closest | — | 0.237 | 2.223 |
| return64 | closest | — | 1.094 | 4.567 |
| remote256 | closest | 0.288 | 52.076 | — |
| cluster256 | closest | — | 0.397 | — |
| return256 | closest | — | 1.425 | — |
| remote4096 | closest | 3.562 | 58.428 | — |
| cluster4096 | closest | — | 3.711 | — |
| return4096 | closest | — | 8.021 | — |
| remote65536 | closest | 55.859 | 164.177 | — |
| cluster65536 | closest | — | 56.845 | — |
| return65536 | closest | — | 114.383 | — |

At 65,536 m the displaced exception still costs 1,024 fine visits, the apertures 12 and the cluster hit one. [Fixed-content extent tests](evidence/consolidation.1g/extent/extent1.jsonl) double each x bound from 2,097,152 to 4,194,304 m with identical steps and ownership. At 256 / 4,096 / 65,536 ordinary slots each checks 4,096 root intervals and four fine steps, with 8,196 / 69,636 / 69,636 total steps. Increasing occupied roots along the ray can add ordinary work. The largest case uses two refined roots and 64 B fine payload.

For the million-metre internal gap, eight casts per diagnostic gave 907–910 µs per direct cast, 901–903 µs clipped and 8.64–8.84 µs coarse with three summary slots. These are unpaired diagnostics. Clipping the outside cannot remove this internal gap. The separate mixed million-metre miss crossed 65,536 roots, reached the formerly distant metre, refined once for 1,024 steps and resumed. Different scenes preclude a speed comparison. Clipping, ordinary and fine work are distinguished by controls and counters. Exclusive phase timings and a mixed coarse accelerator remain outside this evidence.

## Observation-local access

Total ns for the stated read count including initial resolution and any re-resolution every eight points in move and mixed. Move walks metres, mixed cycles four. Gap is unavailable, miss absent. Both paths use the extension with 4,096 ordinary roots. A local value captures immutable basis and group and rejects reads outside its metre. The retained handle continued to read its old state after publication.

| Case | Operation | point | handle |
| --- | --- | --- | --- |
| ordinary | read1 | 54.4 | 52.8 |
| ordinary | read4 | 167.5 | 58.5 |
| ordinary | read16 | 608.8 | 80.8 |
| ordinary | read64 | 2396.3 | 173.7 |
| ordinary | read256 | 9468.6 | 561.6 |
| ordinary | read1024 | 38298.5 | 2028.7 |
| refined | read1 | 93.5 | 87.0 |
| refined | read4 | 323.3 | 124.2 |
| refined | read16 | 1247.9 | 301.9 |
| refined | read64 | 4927.2 | 987.6 |
| refined | read256 | 19630.2 | 3681.7 |
| refined | read1024 | 78378.1 | 14428.0 |
| mixed | read1 | 93.0 | 87.4 |
| mixed | read4 | 325.9 † | 124.1 |
| mixed | read16 | 1110.1 | 261.2 |
| mixed | read64 | 4011.5 | 773.7 |
| mixed | read256 | 15995.0 | 3003.2 |
| mixed | read1024 | 64758.6 | 12021.5 |
| move | read1 | 54.6 † | 54.2 |
| move | read4 | 168.0 | 58.1 |
| move | read16 | 611.8 | 113.0 |
| move | read64 | 2424.1 | 404.0 |
| move | read256 | 8808.2 | 1437.9 |
| move | read1024 | 32227.5 † | 5441.5 |
| miss | read1 | 46.5 | 45.1 |
| miss | read4 | 130.5 | 48.4 |
| miss | read16 | 462.9 | 70.6 |
| miss | read64 | 1774.1 | 166.8 |
| miss | read256 | 7064.1 | 545.4 † |
| miss | read1024 | 28714.5 | 2036.4 |
| gap | read1 | 55.2 | 53.3 |
| gap | read4 | 169.2 | 58.6 |
| gap | read16 | 626.7 | 81.3 |
| gap | read64 | 2448.1 | 175.5 |
| gap | read256 | 9740.7 | 550.8 |
| gap | read1024 | 38941.7 | 2067.2 |

Four ordinary points fell from 167.5 to 58.5 ns, refined from 323.3 to 124.2 ns. Mixed at four drifted. One request offers no demonstrated general reason to prepare a handle. Reuse is a useful optional operation for coherent callers. Random single-point F2 competitiveness against other backends remains unresolved.
