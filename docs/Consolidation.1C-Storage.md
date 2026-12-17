# Consolidation.1C | Storage and ownership

[Conclusions](Consolidation.1C.md) · [Implementation](../scripts/Consolidation1C/Chunks.cs) · [Comparison screens](evidence/consolidation.1c/screens.csv) · [Workers](evidence/consolidation.1c/workers.csv)

## What changed

A3 fixed planes are grouped as eight 8³ octants. A4 removes publication and uses one mutable table. A5 is the historical [frozen reader](../fixtures/SandboxStorage.cs) with a sparse limit of 252. A0 Compact, A1 Lean and A2 Uniform retain their own backing and query guarantees.

C0–C2 use the same Hash256 function as A3. Each dictionary entry has a signed 16³ key and inline descriptor with count, polarity, one optional index and references for data and unavailable evidence. An absent chunk denotes known air. Full needs a descriptor without payload. Coverage-only chunks stay resident. Unknown cells are clear in occupancy, with a separate 512 B plane. Coverage and occupancy cannot answer for each other. Word bit i corresponds to x + 16y + 256z modulo 64. A sorted exception array is decoded on the first staged mutation. All subsequent edits to that chunk share one private dense scratch plane. Publication transfers the plane or emits a compact descriptor. Shared immutable dictionaries survive until the last reader releases them. The pending dictionary keeps capacity.

This isolates encoding within C0–C2. A3 → C0 changes packing, descriptor ownership and writer together. A dense fast path in C0 says little about sorted lookup speed. No new public API or node hierarchy. All three C models add aligned 4³, 8³ and 16³ classification and copy, signed finest-point access, optional acceleration and explicit unavailable cells. The logical lattice remains external. Omitted are general mixed-depth mutation, native nearest, arbitrary region enumeration, caller depth stops and equivalent tree work units.

## Local measurements

Medians in ns including adapter and result consumption. Asterisk flags drift or unstable duplicate. These are discrete fixtures with common point positions. A3 is the fastest published checker reader here. A4 is a mutable floor.

| Operation | A0 | A1 | A2 | A3 | A4 | C0 | C1 | C2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Checker point | 37.18 | 23.83 | 23.82 | 15.70 | 13.97 | 17.71 | 17.81 | 17.82 |
| Empty point | 13.00 | 12.60 | 9.90 | 5.53 | 3.58 | 10.18 | 10.18 | 10.14 |
| Full point | 36.98 | 23.63 | 14.31 | 15.30 | 13.93 | 17.37 | 17.57 | 18.03 |
| One hole | 37.01 | 23.74 | 17.22 | 15.21 | 13.89 | 17.64 | 17.62 | 17.36 |
| 64 in one brick | 28.04 | 13.20 | 17.03 | 15.65 | 14.20 | 18.15* | 33.99 | 34.13 |
| 64 in a wall | 28.15 | 13.94 | 17.29 | 15.62* | 14.06 | 18.13 | 33.69 | 33.75 |
| 64 across bricks | 36.96 | 23.80 | 24.00 | 15.49 | 14.06 | 18.24 | 34.31 | 33.38 |
| Checker class 8³ | 456.87 | 561.81 | 233.08 | 43.96 | 36.23 | 276.65 | 275.30 | 276.46 |
| Single class 8³ | 34.80 | 32.33 | 38.30 | 42.51 | 34.35 | 274.79 | 334.98 | 334.93 |
| Distributed 64 class 8³ | 457.26 | 562.07 | 232.12 | 43.83 | 35.68 | 273.69 | 965.56 | 961.92 |
| One hit in each of 8,192 c1 chunks | 59.49 | 31.20 | 42.76 | 20.68 | — | 23.77 | 23.80 | 23.41 |

A5 took 36.32 ns on those c1 hits. The same 64 occupants dispersed through 64 bricks change Compact and Lean substantially. C1 and C2 still search 64 indices. Eight octant words in A3 become 64 short row extractions in C0, including even the full case. C2 can search a sparse list once per row. This explains a plausible mechanism for the 528.83% paired checker classification penalty vs A3. C2 random points cost 13.49% more and checker toggles 16.65% more. C2 vs C0 checker point medians differ by less than one percent. These results separate the conventional layout penalty from the additional adaptive decision. No general dense adoption.

## Transition evidence

At 255 exceptions, raw indices use 510 B. At 256 the dense plane uses 512 B. C2 flips polarity for 3,841–4,095 occupied cells. One exception in either direction needs no separate array. At one, two, 128, 255, 256 and 3,841 occupied the C2 random reads cost 17.27, 27.21, 33.56, 33.61, 17.60 and 33.80 ns respectively. Dense C0 cost 17.46–18.08 ns at those points. **The storage crossover does not identify a lookup crossover.** At one hole C2 recovers 512 payload bytes against C1. At 255 holes it pays for a search and saves only two raw bytes.

C2 255→256 cost 498 ns and allocated 3,064 B. Reverse cost 541 ns and 3,600 B. At 254↔255, 255↔256 and 256↔257 the alternating medians were 680, 503 and 296 ns. Decoding and re-encoding long sparse lists can cost more than crossing. The harness collected the bounded hysteresis lane alongside the principal policies to avoid a second campaign. The preregistered 2× adjacent sparse trigger did **not** fire. Treat its 301 ns retained-dense oscillation only as an extra diagnostic. No selection or threshold changes.

## Publication

[Independent writers](../scripts/Consolidation1C/Edits.cs) begin with one occupied cell per root. The single edit adds or removes a second. Values are µs except marked ns.

| Cycle | A0 | A1 | A2 | A3 | C0 | C1 | C2 |
|---|---:|---:|---:|---:|---:|---:|---:|
| Build 256 | 87.67 | 15.92 | 158.48* | 22.40 | 25.93 | 25.94 | 25.95 |
| Acquire ns | 36 | 37 | 36 | 36 | 30 | 30 | 30 |
| Stage ns | 117* | 98* | 153 | 95* | 89 | 83* | 78 |
| Publish ns | 739 | 925 | 895 | 224 | 239 | 273* | 256 |
| Single ns | 810 | 1,023 | 1,027 | 297 | 327 | 325* | 333 |
| Single plus eight ns | 860 | 1,034 | 1,078 | 327 | 353* | 342 | 352 |
| Brick | 4.58 | 3.39 | 5.22 | 2.04 | 1.81 | 1.94 | 1.88 |
| Across one chunk | 9.30 | 7.90 | 8.93 | 2.06 | 1.82 | 1.86 | 1.92 |
| One Hash256 bucket | 17.81 | 7.85 | 31.72 | 6.10 | 7.42* | 6.97 | 7.03 |
| Spread | 29.91 | 8.59 | 45.39 | 8.39 | 9.73 | 10.57 | 10.28 |
| Repeated | 3.95 | 3.49 | 4.69* | 2.02 | 1.84 | 1.87 | 1.84 |
| Cancelled | 3.31 | 3.33 | 3.91 | 2.02 | 1.80 | 1.78 | 1.78 |
| Stream 64 | 27.04 | 9.02 | 38.98 | 7.54 | 9.12* | 8.70 | 8.47 |

Whole-chunk replacement via 4,096 staged writes cost 130.48 µs A3 and 111.19 µs C2. This excludes native uniform region shortcuts. The bucket test selects the same 64 keys for everyone, clustered only under the common hash. Spread changed 64 chunks, copied 99 prior entries and emitted 256 sparse bytes on insertion. C2 single allocated 3,080 B including 576 B staging vs 2,952 A3 and 4,368 Compact. Standalone C2 publication allocated 2,504 B. Keep phase timings separate. The complete single C2 cycle regressed 12.63% paired vs A3. Cancellation improved 10.93% paired, on a narrow noise margin. Cancellation here is repeated writes ending empty. A staged nonempty batch publishes one revision, even with no final occupancy difference. Explicit discard never publishes.

## Bulk acquisition

[Mask diagnostic](../scripts/Consolidation1C/Local.cs) uses one bit per cell, x + 4y + 16z, with a separate unknown mask. Direct C2 checker retrieval took 138 ns vs 1,202 ns for points, 1,304 ns via classification and 177 ns via copy. With 64 dispersed exceptions it took 305 ns vs 2,218 ns for points and 301 ns for copy. C2 crossed three chunk seams in 497 ns vs 781 ns via points. Unknown support cost 157 vs 1,225 ns. Empty classification already took only 44 ns vs 145 ns direct. Compact's checker copy took 203 ns vs 2,437 ns via points. Existing enumeration is a serious control for any optional mask API. Charge full consumer time and availability handling first.

## Live ownership and release

[Memory adapter](../scripts/Consolidation1C/Memory.cs) · [Two orders](evidence/consolidation.1c/memory/) · [Threshold and growth](evidence/consolidation.1c/density/)

Full-GC managed deltas outside timing. Live includes the writer with pending capacity and its latest reader. Reader-only drops the writer after returning from the construction stack. Traffic is current-thread construction allocation. The two main workers reversed model and history order. The isolated-site 4,096 and remote values agreed. Small individual deltas are noisier. Counts and byte estimates describe the implementation on this host.

| 4,096 isolated sites | Live B | Reader B | Live B per site | Eight reclaimed B | Remote mix 8,192 live B |
|---|---:|---:|---:|---:|---:|
| Compact | 1,861,128 | 1,490,424 | 454 | 32,080 | 3,353,872 |
| Lean | 311,592 | 311,456 | 76 | 85,120 | 1,449,768 |
| Uniform | 1,568,720 | 1,568,096 | 383 | 32,112 | 3,070,728 |
| Published | 3,036,112 | 2,665,448 | 741 | 29,072 | 5,626,584 |
| Mutable | 2,730,112 | 2,729,936 | 667 | — | 5,089,408 |
| C0 | 2,970,640 | 2,599,944 | 725 | 31,632 | 5,481,336 |
| C1 / C2 | 775,184 | 404,488 | 189 | 27,344 | 1,794,936 |
| T2 | 779,232 | 408,536 | 190 | 27,344 | — |

A5 remote reader alone used 1,307,416 B. The fresh A3 comparison reproduces 3,036,112 − 2,097,152 + 8,192 = 947,152 B as the optimistic isolated replacement arithmetic. Both C1 and C2 went below this estimate by 171,968 B. Their descriptors inline the single exception and replace separate per-chunk objects. They cut A3 live ownership by 74.47% isolated and 68.10% remote, passing 25% on both. C2 remains 2.49× Lean on isolated sites. Across just the 16³ support of each site C2 used .0462 B per logical cell and 189.25 B per occupied cell or active exception. Empty logical space outside that denominator is arbitrary. For 128 chunks of 64 exceptions, 59,192 B means 462.44 B per chunk and 7.23 B per exception.

C2 at 4,096 has 6,142 reserved entries for 4,096 active keys. Its descriptor is 24 B. Estimated directory including descriptor, buckets and 256 pointers is 370,568 B using 60 B per slot. That includes 122,760 B for spare slots. The pending dictionary kept capacity 8,419. Live minus reader was 370,696 B. At 44 B per staging slot plus headers this is consistent with the large retained staging table. Do not add either estimate to live. The reader residual above estimated directory is 33,920 B or 8.28 B per site. This does not establish exact header size. The 128 B/chunk C3 trigger lacks evidence. C2 allocated 3,751,776 B constructing the isolated owner vs A3 3,587,568 B despite its much smaller final live footprint. Dense scratch is still allocated on every touched chunk.

| Sites | 1 | 16 | 256 | 4,096 | 16,384 | 65,536 |
|---|---:|---:|---:|---:|---:|---:|
| C2 live B | 2,880 | 7,864 | 72,760 | 775,184 | 2,180,584 | 9,975,352 |
| A3 live B | 3,312 | 16,264 | 212,056 | 3,036,112 | 11,251,400 | 45,958,616 |
| Lean live B | 7,240 | 11,560 | 34,328 | 311,592 | 1,449,768 | 6,441,768 |

In the independent 128-chunk check, 252 exceptions cost 107,320 B, 253–256 and dense mixed cost 108,344 B. Both orders agreed. **252 is the last saving on this runtime.** At 255 the rounded allocation ties dense even though the raw list is shorter. Full or a single hole used 39,736 B. C0 with one hole used 108,344 B. C2 one-chunk coverage cost 3,416 B live, equal to checker. At full occupancy C2 cost 2,880 B. Adding the first staged change allocated 576 B per touched chunk in the pre-sized test.

C2 reclaimed 0 / 12,112 / 14,288 / 18,640 / 27,344 B releasing 0 / 1 / 2 / 4 / 8 old observations. Average at eight was 3,418 B each. The 256 B residual also occurs at zero readers. Eight latest chunks now own two-exception arrays instead of inline singletons, consistent with eight 32 B allocations. One reversed T2 eight-reader row left 280 B. No claim of exact zero overhead. Across 128 extra 256-chunk load/unload cycles both workers measured zero further live growth after preconditioning, with 431 pending slots and 506 outer slots still reserved. This tests a repeating bounded population, not arbitrary churn.
