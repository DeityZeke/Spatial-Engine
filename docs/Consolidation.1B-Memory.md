# Consolidation.1B | Ownership, capacity and reclamation

[Report](Consolidation.1B.md) · [Measurement adapter](../scripts/Consolidation1B/Diagnostics.cs) · [Raw ownership](evidence/consolidation.1b/memory/) · [Release controls](evidence/consolidation.1b/retention/) · [Structural diagnostics](evidence/consolidation.1b/diagnostics/diagnostics1.jsonl)

Two isolated processes measured managed deltas with full collections, separate from timing. These are snapshots of reachable managed memory with the writer and its latest reader, subject to GC and first-use effects. Traffic counts current-thread allocations during construction. Directory and payload estimates nest within owner costs and use the existing accounting conventions. They are not additive to the live column. Process peaks include runtime, fixtures, observation and instrumentation. They cannot isolate transient wire bytes or object header overhead.

## Sparse ownership

One occupied cell per aligned 16³ region along X. WSVT groups multiple sites in larger regions. At 4,096 sites there are 16,777,216 cells inside the specified local supports. A hypothetical one-bit plane over these supports would need 2,097,152 B before directory, coverage and history. The logical world outside them needs no such allocation.

| Owner | Live B at 256 sites | Live B at 4,096 sites | B/site | Tracked backing B at 4,096 | Construction traffic B |
|---|---:|---:|---:|---:|---:|
| Lean | 34,328 | 311,592 | 76 | 302,848 | 545,656 |
| Uniform | 234,800 | 1,568,720 | 383 | 1,564,728 | 6,058,224 |
| Compact | 159,888 | 1,861,128 | 454 | 403,368 | 4,141,480 |
| Binary flat | 112,448 | 1,921,312 | 469 | 632,580 | 4,204,336 |
| Mutable chunks | 166,800 | 2,730,112 | 667 | 2,467,596 | 3,068,552 |
| Published chunks | 212,056 | 3,036,112 | 741 | 2,369,448 | 3,587,568 |
| W1 | 605,648 | 9,302,136 | 2,271 | 8,661,584 | 9,927,760 |
| W2 | 231,888 | 3,321,976 | 811 | 2,501,200 | 3,947,600 |

Both processes returned the same sparse owner values. Directory accounting for Compact was 272,296 B, node arrays 98,304 and terminal words 32,768. The residual 1,457,760 B includes writer staging, objects, headers, metadata and untracked allocations. It is an upper envelope for investigation only. For fixed published chunks 2,097,152 B went to occupied planes and an estimated 272,296 to directory slots and table. Hash capacity estimates use 44 B per reserved entry including buckets. Lean packs entries into shard tables. Zero separate terminal bytes in its counter does not mean zero occupancy data. Uniform accounting includes some managed estimates. Do not compare tracked totals as if they were identical categories.

At one fixed 16³ support, the published dictionary went from 2,288 B empty to 3,312 B with either clustered detail or checker data. Nonresident coverage added a plane for 3,848 B. Compact tracked 8 B of terminal data for the cluster, 32 for isolated points and 512 for checker. Uniform used 4,536 B live when assigned an inherited full root vs 15,096 B after filling individual cells. Both had zero separately charged terminal payload. A single hole used 16 B of terminals, checker used 1,024 B. Construction route matters even when logical answers match. Tiny deltas can be noisy. Compact full returned 28,856 vs 4,280 B across workers. Keep both, withhold a precise estimate for that case.

## Held readers and changed records

The first history sweep reused the same owner across lanes. At 4,096 Compact sites the zero-reader row still showed 13,600 B after release. Neither that growth nor the raw delta between successive lanes reliably isolates reader cost. Preserve those rows as diagnostics only.

The supplementary retention pass creates a new writer per count, fills and clears eight sites first, and holds the first K pre-edit observations across eight individual publications. It validates every old and current point, returns from the inspection stack, collects, clears references, collects again and keeps the writer and ring allocated. Order reverses in process two. The table is **bytes reclaimed** on clearing readers, counting shared backing once. Both orders agreed. All 140 post-release residuals were zero in this bounded test. This does not establish long-duration behavior.

| 4,096 sites | 0 | 1 | 2 | 4 | 8 | 8 at 256 sites |
|---|---:|---:|---:|---:|---:|---:|
| Compact | 0 | 13,600 | 16,240 | 21,520 | 32,080 | 26,624 |
| Lean | 0 | 37,408 | 44,224 | 57,856 | 85,120 | 58,288 |
| Uniform | 0 | 14,584 | 17,088 | 22,096 | 32,112 | 25,664 |
| Published | 0 | 14,288 | 16,400 | 20,624 | 29,072 | 23,616 |
| Binary flat | 0 | 216,752 | 431,200 | 860,096 | 1,717,888 | 109,952 |
| W1 | 0 | 22,728 | 30,120 | 40,136 | 59,136 | 56,320 |
| W2 | 0 | 11,048 | 14,368 | 19,968 | 31,168 | 28,352 |

Compact averaged 4,010 B per additional held observation at eight, different from the first reader. In the single-change diagnostic it shared 255 partitions, copied 256 references and 16 entry slots (640 B), wrote one page and eight page bytes. Published chunks also copied 16 entries. W1 and W2 copied 11 slots each, writing 4,096 vs 512 authority bytes respectively, with another 64 reference bytes in W2. This supports measuring ownership and changed-page size independently. Flat vs Compact also changes tree layout, so this comparison alone cannot assign the full difference to partitioning.

## Smoke capacity

| C3 case before timed advancement | Live owner B | Additional reader B | Links | Reserved edge payload B |
|---|---:|---:|---:|---:|
| Empty sealed | 3,552 | 952 | 12 | 640 |
| Wall only | 533,504 | 189,112 | 2,280 | 163,840 |
| Dry roof | 415,288 | 166,680 | 1,524 | 81,920 |
| Wet roof | 2,558,768 | 667,584 | 22,344 | 1,310,720 |
| Closed after wet | 2,557,424 | 667,544 | 22,344 | 1,310,720 |
| Restored sealed | 2,265,240 | 528,664 | 21,636 | 1,310,720 |

The default exterior allocates two 16,384-double arrays, 262,144 payload bytes combined. Each publication clones a further 131,072 B, even for an unused wall-only exterior. Each exceeds the observed 85,000 B large-object threshold individually. The adaptive [reader](../src/Spatial.Smoke/SmokeView.cs) also rebuilds a lookup and cell array every publication. The wall layout stayed at 764 records with zero active cells in the traced quarter second. Held arrays and topology remain visible to readers.

Continuous accumulation reserved 163,840 B of contacts at 1 s, 1,310,720 at 8 s and 2,621,440 at 48 s through 1,024 s. At the final state the 21,636 links account for 865,440 B at the implementation's 40 B estimate. The rest of the 65,536-slot capacity is 1,756,000 B. Restoring the same shapes starts at 32,768 slots instead. This is capacity history. Removing some endpoints would not automatically shrink a list, and trimming can increase future growth costs.

## Interpreting pressure

The 40 Hz integrated fire workload allocated 11,795,552 B per replay. The 5 Hz version allocated 2,683,168. Across the measured windows, inclusive Gen0/1/2 deltas totalled 93/93/93 vs 29/29/29, with 42.63 vs 16.48 ms total GC pause. These are totals from windows with different replay counts. They do not represent 279 independent pauses or per-update maxima. Maximum after-GC LOH readings were 4,490,952 and 4,220,192 B. The late isolated C3 interval allocated only 4,032 B over 512 simulated seconds without routine publication. Its separate probe and timing array allocations are outside that count. Inspect [per-worker raw data](evidence/consolidation.1b/workers.csv) and end records for peak and CPU scope. No inference about rare stalls, native graphics ownership, allocator fragmentation after long churn or sustained combined fire is warranted.
