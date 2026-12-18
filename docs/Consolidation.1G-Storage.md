# Consolidation.1G | Ownership, discovery and edits

[Executive results](Consolidation.1G.md) · [Design](Consolidation.1G-Architecture.md) · [Dashboard](evidence/consolidation.1g/index.html). Timings use three worker medians. † excludes the result from timing verdicts. See [paired screens](evidence/consolidation.1g/screens.csv) for noise, drift and sign. All byte figures are decimal bytes.

## Complete managed owner

[Ownership worker one](evidence/consolidation.1g/ownership/ownership1.jsonl) and [reverse order](evidence/consolidation.1g/ownership/ownership2.jsonl) measure forced-collection live deltas including the staged writer's retained capacity and current view. Exclude warmup. For positive fixtures subtract 3,240 B for the settled empty owner. Separate reader-only and prepublication samples are in each row. These samples can miss transient peaks. They are neither RSS nor allocation traffic.

| Fixture | Writes | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- | --- |
| isolated | 1 | 3464 | 3608 | 3632 | 3608 | 3608 | 3728 |
| plane | 1 | 3464 | 3608 | 3632 | 3608 | 3608 | 3728 |
| plane | 4 | 3520 | 3632 | 3632 | 3632 | 3632 | 3728 |
| plane | 16 | 3936 | 4336 | 4336 | 4336 | 4336 | 4720 |
| plane | 64 | 5336 | 6888 | 6888 | 6888 | 6888 | 8424 |
| plane | 256 | 9176 | 8424 | 6888 | 6888 | 6888 | 8424 |
| plane | 1024 | 23920 | 20864 | 14720 | 14720 | 14720 | 20864 |
| plane | 4096 | 85360 | 73088 | 48512 | 48512 | 48512 | 73088 |
| mm | 1 | 3464 | 3608 | 3632 | 3608 | 3608 | 3728 |
| mm | 4 | 3520 | 3632 | 3632 | 3632 | 3632 | 3728 |
| mm | 16 | 3760 | 3728 | 3728 | 3728 | 3728 | 4112 |
| mm | 64 | 4720 | 4112 | 4112 | 4112 | 4112 | 7016 |
| mm | 256 | 8560 | 5648 | 4112 | 4112 | 4112 | 5648 |
| mm | 1024 | 23920 | 11792 | 5648 | 5648 | 5648 | 12608 |
| mm | 4096 | 85360 | 36368 | 11792 | 11792 | 11792 | 39488 |
| roots | 1 | 3464 | 3608 | 3632 | 3608 | 3608 | 3728 |
| roots | 4 | 4192 | 4768 | 4864 | 4768 | 4768 | 5248 |
| roots | 16 | 6840 | 9144 | 9528 | 9144 | 9144 | 11064 |
| roots | 64 | 15056 | 24272 | 25808 | 24272 | 24272 | 31952 |
| roots | 256 | 50384 | 87248 | 93392 | 87248 | 87248 | 117968 |
| roots | 1024 | 191696 | 339152 | 363728 | 339152 | 339152 | 462032 |
| roots | 4096 | 756944 | 1346768 | 1445072 | 1346768 | 1346768 | 1838288 |
| cells | 1 | 3464 | 3608 | 3632 | 3608 | 3608 | 3728 |
| cells | 4 | 3696 | 4240 | 4336 | 4240 | 4240 | 4720 |
| cells | 16 | 4376 | 6504 | 6888 | 6504 | 6504 | 8424 |
| cells | 64 | 4720 | 13184 | 14720 | 13184 | 13184 | 20864 |
| cells | 256 | 8560 | 42368 | 48512 | 42368 | 42368 | 73088 |
| cells | 1024 | 23920 | 159104 | 183680 | 159104 | 159104 | 281984 |
| cells | 4096 | 85360 | 626048 | 724352 | 626048 | 626048 | 1117568 |

The first deep exception costs 224 B incremental Flat, 368 B Grouped and 392 B Words. One record needs no chain at either d6 or d14. Compare 4,096 quarter cells across 256 metres in one plane with 4,096 tick cells on a small plane within one metre. The same 256 pages and 8,192 B Words payload yield 48,512 and 11,792 B total. The former saves 43.2% complete and 44.9% incremental versus Flat, missing 50%. The latter saves 86.2% complete and 89.6% incremental. Its reader alone is 10,776 B and its staging sample is 171,792 B. The wide plane reader is 47,496 B and staging is 153,144 B. For a single record per metre in one root the map overhead makes Words 8.49 times the total of Flat. One per separate root also favors Flat. Depth alone is a poor predictor.

### Promotion

Increment over settled owner, positive brick. The two page columns compare Adaptive with solid writes versus holes. These sizes are fresh constructions. Ascending and descending mask checks and incremental publication are separate.

| Applied | Stored | Flat B | Grouped B | Words B | Adaptive B | Adaptive pages | Hole pages | Dense B |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 1 | 1 | 224 | 368 | 392 | 368 | 0 | 0 | 488 |
| 2 | 2 | 240 | 376 | 392 | 376 | 0 | 0 | 488 |
| 3 | 3 | 264 | 384 | 392 | 384 | 0 | 0 | 488 |
| 4 | 4 | 280 | 392 | 392 | 392 | 0 | 0 | 488 |
| 8 | 8 | 360 | 424 | 392 | 392 | 1 | 1 | 488 |
| 12 | 12 | 440 | 456 | 392 | 392 | 1 | 1 | 488 |
| 16 | 16 | 520 | 488 | 392 | 392 | 1 | 1 | 488 |
| 24 | 10 | 400 | 440 | 424 | 424 | 2 | 2 | 616 |
| 31 | 10 | 400 | 440 | 424 | 424 | 2 | 2 | 616 |
| 32 | 4 | 280 | 392 | 392 | 392 | 0 | 0 | 488 |
| 33 | 5 | 304 | 400 | 424 | 400 | 0 | 0 | 616 |
| 40 | 12 | 440 | 456 | 424 | 424 | 2 | 2 | 616 |
| 48 | 20 | 600 | 520 | 424 | 424 | 2 | 2 | 616 |
| 56 | 14 | 480 | 472 | 424 | 424 | 2 | 2 | 616 |
| 60 | 18 | 560 | 504 | 424 | 424 | 2 | 2 | 616 |
| 63 | 14 | 480 | 472 | 424 | 424 | 2 | 2 | 616 |
| 64 | 0 | 72 | 72 | 72 | 72 | 0 | 0 | 72 |

Grouped ties Words at four stored exceptions on a single page. Five is the programmed first promotion, with return at four or at two for Sticky after promotion. These thresholds scale by distinct page prefixes. The measured storage ordering against Flat changes between 8 and 12 writes in the first layer. The 32-write half brick collapses to four records. No single write count defines a profitable switch. A full brick removes all detail, leaving the ordinary occupied row (+72 B). Filling with holes instead returns 3,312 to 3,240 B. The 64-byte dense array also beats Flat on some concentrated layouts but loses to Words on the plane. A mask-only result omits most ownership.

### Other distributions

[Structural diagnostics](evidence/consolidation.1g/extent/extent1.jsonl) in a 4 m cube. Flat payload is 20 times canonical count. Mixed uses different cell sizes, so write count cannot be converted to volume by multiplying by one cell size. Empty fine storage for solid means ordinary authority.

| Distribution | Writes | Stored | Metres | Pages | Word payload B | Flat payload B |
| --- | --- | --- | --- | --- | --- | --- |
| column | 16 | 16 | 4 | 4 | 128 | 320 |
| shell | 1352 | 1352 | 56 | 56 | 1792 | 27040 |
| solid | 4096 | 0 | 0 | 0 | 0 | 0 |
| slab | 256 | 256 | 16 | 16 | 512 | 5120 |
| checker | 2048 | 2048 | 64 | 64 | 2048 | 40960 |
| random | 280 | 280 | 64 | 64 | 2048 | 5600 |
| mixed | 1366 | 1366 | 64 | 1184 | 37888 | 27320 |
| repeated | 820 | 820 | 64 | 64 | 2048 | 16400 |
| cluster | 343 | 146 | 7 | 14 | 448 | 2920 |
| tunnel | 4080 | 72 | 4 | 8 | 256 | 1440 |

## Discovery

Nanoseconds per request. C is freshly measured historical Path C. Its recursive parent answers the same occupancy question on this plane. G1 also has a maintained summary.

| Case | Operation | Flat | Grouped | Words | Adaptive | Sticky | Dense | C |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| plane1 | sample | 49.9 † | 61.5 † | 66.0 | 61.0 | 61.4 | 65.8 | 40.9 |
| plane1 | parent | 58.8 | 59.2 | 59.1 | 59.6 | 59.5 | 59.5 | 46621.4 |
| plane4 | sample | 52.9 | 62.2 | 65.4 † | 62.5 | 61.2 | 65.6 | 41.5 |
| plane4 | parent | 59.4 | 58.6 | 59.5 † | 58.4 | 58.5 | 58.5 | 56686.0 |
| plane16 | sample | 69.9 | 62.2 † | 66.0 † | 61.6 † | 61.8 | 65.2 | 46.5 |
| plane16 | parent | 59.3 | 58.6 † | 59.0 | 58.3 | 58.5 | 58.9 | 113298.5 |
| plane64 | sample | 152.4 | 62.5 | 65.5 | 61.9 | 63.0 | 67.2 | 74.1 |
| plane64 | parent | 58.7 | 58.2 | 59.0 | 58.8 | 59.0 | 58.9 | 359947.6 |
| plane256 | sample | 484.2 | 64.5 | 65.8 | 66.6 | 65.5 | 67.0 | 196.3 |
| plane256 | parent | 58.9 | 58.5 | 58.3 | 58.5 | 58.7 | 58.6 | 1401645.5 |
| plane1024 | sample | 1842.8 | 66.5 | 67.2 | 67.0 † | 66.6 | 67.1 | 693.7 |
| plane1024 | parent | 58.9 | 58.7 | 59.3 | 59.2 | 59.1 | 58.7 | 7293133.3 |
| plane4096 | sample | 7222.5 | 68.5 | 68.1 † | 67.1 | 67.8 † | 68.6 | 2702.4 |
| plane4096 | parent | 59.0 | 58.7 † | 58.9 | 58.9 | 58.6 | 58.9 | 59375900.0 |

At 4,096 entries, C takes 59.38 ms (58.73–60.81 ms) to classify the parent. Words takes 58.9 ns using one delta and zero descendant probes. G1 already does the same work. Attribute the classification improvement to summary availability. Grouped samples the last point in 68.5 ns versus 7,222.5 ns Flat. Adaptive also clears 75% versus both controls. The Words point row drifted. At 64 entries Grouped already beats Flat. A partial d2 request consults 64 group positions even on this dense plane. Flat partial diagnostics stop at 64 records. The [ordinary](Consolidation.1G-Traversal.md) d1 costs expose the risk of extrapolating from whole roots.

| Case | Operation | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- | --- |
| local1 | sample | 49.9 | 61.5 | 66.9 | 61.4 | 61.3 | 66.6 |
| local1 | class | 93.7 | 64.5 | 63.5 | 63.3 | 63.7 | 64.0 |
| local4 | sample | 53.7 | 62.4 | 67.0 | 62.2 | 62.3 | 66.2 |
| local4 | class | 175.5 | 63.9 | 63.8 | 63.4 | 63.5 | 63.7 |
| local8 | sample | 57.9 | 63.6 | 66.7 | 67.0 | 66.7 | 66.4 |
| local8 | class | 275.4 | 63.9 | 63.8 | 63.6 | 63.7 | 64.1 |
| local16 | sample | 69.9 | 65.7 | 66.9 | 66.9 | 66.9 | 67.5 |
| local16 | class | 404.9 | 64.7 | 64.1 | 63.8 | 63.8 | 63.4 |
| local24 | sample | 60.1 | 65.7 | 70.0 | 72.7 | 70.7 | 70.0 |
| local24 | class | 301.2 | 63.6 | 63.7 | 63.6 | 63.9 | 63.1 |
| local32 | sample | 53.5 | 61.4 | 65.9 | 62.3 | 61.5 | 64.5 |
| local32 | class | 160.6 | 63.4 | 63.6 | 63.7 | 63.7 † | 64.0 |
| local48 | sample | 78.0 | 65.1 | 66.7 | 66.7 | 67.5 | 66.2 |
| local48 | class | 551.6 | 63.7 | 64.1 | 63.8 | 64.9 | 63.4 |
| local63 | sample | 67.8 † | 64.0 | 67.0 | 66.2 | 66.9 | 66.5 |
| local63 | class | 352.8 | 63.4 | 63.2 | 64.0 | 63.8 | 63.5 |
| local64 | sample | 41.4 | 41.3 | 42.4 | 41.2 | 41.3 | 41.2 |
| local64 | class | 45.1 | 45.1 | 48.3 | 45.0 | 45.0 | 45.0 |

## Construction and removal

[First order](evidence/consolidation.1g/construction/construction1.jsonl) and [reverse order](evidence/consolidation.1g/construction/construction2.jsonl) cover 4,096 edits. Traffic counts allocated bytes between prepared inputs and final publication. Copied counts materialized payload, including ordinary row copies where reported. Container internals, staging allocation and headers are additional. The individual lane publishes after every replacement. Its last extra publish is a no-op. Group sorts writes before timing, word assigns 256 full masks via the same staging logic.

| Order | Metric | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- | --- |
| staged | traffic | 592096 | 455832 | 527480 | 617648 | 617568 | 558232 |
| staged | copied | 81920 | 32768 | 8192 | 8192 | 8192 | 17408 |
| individual | traffic | 626240664 | 8738936 | 10131576 | 11176056 | 11176056 | 10623096 |
| individual | copied | 167813120 | 278528 | 131072 | 118784 | 118784 | 278528 |
| group | traffic | 591120 | 455776 | 527456 | 617568 | 617568 | 558176 |
| group | copied | 81920 | 32768 | 8192 | 8192 | 8192 | 17408 |
| word | traffic | 591120 | 455776 | 527456 | 617568 | 617568 | 558176 |
| word | copied | 81920 | 32768 | 8192 | 8192 | 8192 | 17408 |

Historical C used 671,615,632 B in both repetitions with a single publication. Merely staging Flat on F2 cuts that to 591,120–592,096 B, over 99.9% saved. This changes both owner and writer. **Against matched Flat**, staged Words (527,456–527,480 B) saves about 11%, Grouped about 23%, and Adaptive increases allocation. All miss 90%. Individual publication saves 98.38% for Words and 98.60% for Grouped, clearing 90% and missing 99%. Flat rewrites 8,355,840 untouched literals there. Do not compare that individual traffic to the historical single publication.

Complete construction µs including writer initialization and volume check. Individual timing here covers only 64 writes. The 4,096 individual lane above is diagnostic.

| Case | Operation | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- | --- |
| staged4096 | construct | 337.61 | 343.02 | 456.71 | 512.75 | 514.46 | 472.71 |
| group4096 | construct | 336.00 | 342.26 † | 454.85 | 515.12 | 513.50 | 473.33 |
| word4096 | construct | 347.32 † | 355.54 | 466.82 | 522.84 | 524.79 | 484.76 |
| individual64 | construct | 76.08 | 41.00 | 49.82 | 49.78 | 49.11 | 57.81 |

Single toggles in ns including publication (visible), publication alone with preparation excluded (publish), or a pair of opposite edits including both publications (oscillate). Count 64 starts condensed. Count 5 crosses the Adaptive boundary, including one observed demotion on removal. Direction-specific timing is unresolved because both directions alternate.

| Case | Operation | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- | --- |
| count1 | visible | 384.8 | 390.4 | 462.0 | 449.7 | 453.5 | 519.2 |
| count4 | visible | 720.9 | 619.8 | 779.3 | 772.8 | 764.9 † | 913.5 |
| count5 | visible | 800.9 | 638.6 | 833.7 | 905.3 | 976.9 | 959.5 |
| count5 | publish | 486.4 | 438.9 | 598.5 | 684.3 | 753.6 | 697.9 |
| count16 | visible | 1577.8 | 899.1 | 1335.4 | 1594.9 | 1615.8 | 1478.3 |
| count64 | visible | 396.8 | 405.1 | 471.7 | 463.0 | 463.4 | 536.2 |
| count256 | visible | 5677.3 | 1025.9 | 1476.5 | 1735.7 | 1747.6 | 1586.8 |
| count4096 | visible | 68455.0 | 1170.5 | 1635.3 | 1898.7 | 1897.7 | 1759.7 |
| count4096 | publish | 62483.0 | 820.9 | 1262.8 | 1517.7 | 1510.0 | 1355.2 |
| positive | oscillate | 1605.0 † | 1265.1 | 1629.5 | 1796.3 | 1944.8 | 1917.5 |
| holes | oscillate | 1629.4 | 1305.1 | 1650.5 | 1827.9 | 1973.4 | 1927.7 |

Sticky avoids repeated switches but costs 8–9% more on both oscillations than Adaptive. Grouped costs about 29% less than Adaptive. No hysteresis recommendation. On the large plane Words inspects 16 local entries, rewrites 32 B, updates one summary and shares 255 groups. Flat examines 8,208 records including staging, rewrites 4,080 unrelated literals and materializes 81,900 B. A 4,096-entry single metre still needs 4,096 record reads and 8,192 B rewritten in Words. Removing the last record from one of 4,096 metres shares 4,095 others. In 4,096 separate roots one root is targeted. Immutable dictionary internal paths are opaque. One summary change counts a nonzero delta update, excluding the per-entry arithmetic and containment scans whose time is included.

All layouts retired all fine roots after forward, shuffled, reverse and parent removal while the previous view retained detail. These diagnostics vary construction order with removal strategy. They establish retirement, without isolating a fastest order. Large staged maps are trimmed. Exact transient high water per fixture remains unresolved.

## Historical retention

Bytes reclaimed after releasing the observation ring. [First](evidence/consolidation.1g/lifetime/lifetime1.jsonl) and [reverse](evidence/consolidation.1g/lifetime/lifetime2.jsonl) use 32 publications with ordinary, remote fine, local and unavailable edits on a seeded plane. The live owner, ring and reference values survive the release. This measures marginal history with sharing.

| Readers | Flat | Grouped | Words | Adaptive | Sticky | Dense |
| --- | --- | --- | --- | --- | --- | --- |
| 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| 1 | 84392 | 3472 | 3480 | 3456 | 3456 | 3672 |
| 2 | 168520 | 6544 | 6544 | 6520 | 6520 | 6832 |
| 4 | 336960 | 13056 | 13088 | 13032 | 13032 | 13664 |
| 8 | 673696 | 25880 | 26032 | 25856 | 25856 | 27184 |

Eight views cost 673,696 B Flat versus 25,880 B Grouped and 26,032 B Words in both orders. Words allocation during these edits was 201,976 B versus 8,055,456 B Flat. The current owner also changes, so the net live change and history released need not match. Historical root totals, remote ticks and ordinary cells were reread after every step. The [lab replay](evidence/consolidation.1g/visual/headless.json) also revisits the pre-promotion reader. No unbounded retention or concurrent stress claim follows.
