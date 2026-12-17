# Consolidation.1D | Storage, construction and retention

[Decision](Consolidation.1D.md) · [Physical layout](Consolidation.1D-Architecture.md) · [Forward](evidence/consolidation.1d/memory/memory1.jsonl) · [Reverse](evidence/consolidation.1d/memory/memory2.jsonl)

## 6–7. Which representations earn their cost?

Empty air requires no region. Full occupancy, one occupied exception and one hole each cost 2,656 B complete through the benchmark owner for a single root, including the fixed table. A lone singleton directly constructed took 5,448 B of allocation traffic vs 5,984 through point construction of full or nearly full. Polarity and inline singleton avoid one allocated array per exceptional region. Even one ushort element would require about 32 B on this runtime, roughly 128 KiB across 4,096 regions. That is an analytical counterfactual, without a separate policy timing. A full plane costs 512 B before array overhead.

For n minority exceptions and k touched bricks, compare ceil(n/4) words of indices with 1+k ranked words and 64 dense words. Ties prefer dense, then cells. Thus 253 scattered indices can already tie dense, while clustered information at much higher populations can stay ranked. k counts minority detail, which may be holes. A rank uses one bit test and popcount below that bit, including bit 63. Sparse and dense choices carry no reserved payload slots beyond managed alignment. Writes thaw locally and freeze a new ordered array, so shifts are charged as reconstruction.

| Occupancy | Encoded B C | Live B C | Live B without bricks |
|---|---:|---:|---:|
| 64 in one full brick | 16 | 2,696 | 2,808 |
| 64 across two | 24 | 2,704 | 2,808 |
| 64 across eight | 72 | 2,752 | 2,808 |
| 64 in wall, layer or column | 40 | 2,720 | 2,808 |
| 64 random (41 bricks) or distributed (64) | 128 | 2,808 | 2,808 |
| Local forest, 480 cells | 408 | 3,088 | 3,192 |
| Checker | 512 | 3,192 | 3,192 |
| Checker with one gap | 512 + 512 | 3,728 | 3,728 |

Equal-population ablation supports ranked storage specifically for concentration. Its array header still matters. Keeping a second bitmap for homogeneous minority bricks would add 8 B and save 8 B per full minority brick on the ranked path. It merely ties on one full brick, costs more on the mixed-only cases and could save 56 B on a filled octant. It cannot improve an inline uniform root. Defer until repeated homogeneous runs warrant another reader invariant. [Raw layouts](evidence/consolidation.1d/timed/queries1.jsonl) record full and mixed counts. [Queries](Consolidation.1D-Queries.md) separate execution from bytes.

## 8–9. Total ownership in bytes

Each site occupies one cell in its own 16³ region. Managed deltas after collection include the benchmark adapter. Reader is a separate lifetime, already included in live. Traffic is cumulative construction allocation. Opposite orders confirm sparse totals. A0 Compact, A1 Lean, A2 Uniform and A3 published fixed planes are fresh builds. Trim retires excess capacity in one idle L2 writer. No production staging policy changes.

| Model | Live 4,096 | Reader alone | Traffic 4,096 | Live 16,384 |
|---|---:|---:|---:|---:|
| A0 | 1,861,136 | 1,490,424 | 4,141,080 | 6,439,176 |
| A1 | 311,600 | 311,456 | 545,256 | 1,449,776 |
| A2 | 1,568,728 | 1,568,096 | 6,057,824 | 5,978,672 |
| A3 | 3,036,120 | 2,665,448 | 3,587,576 | 11,251,408 |
| L2 | 775,192 | 404,488 | 3,753,512 | 2,180,592 |
| Trim | 404,888 | 404,488 | 3,753,696 | 1,409,888 |
| C | 237,888 | 237,696 | 1,375,592 | 926,016 |
| C coarse | 241,208 | 241,016 | 1,381,488 | 941,648 |

C uses 41.2% less complete live storage than Trim and 23.7% less than Lean at 4,096. Lean allocates less during construction. At 65,536 sites C used 3,678,528 B vs Trim 6,656,528 and L2 9,975,360. At 1, 16 and 256 sites C used 2,656, 4,472 and 20,208 B. A completely empty C owner used 2,368 B. These results are specific to the distribution, hash and host.

At 4,096 C inline sites, 229,376 B are entries (98,304 B keys and 131,072 B descriptors including padding), plus 2,048 B of table references. Payload arrays are absent. The remaining reader cost includes array headers and the view. At this population the ordinary staging dictionary retained zero slots after bulk. A single dense root is 3,192 vs L2 3,424 B live. An unavailable-only C region measured 3,192–3,272 B depending on first use. A partial gap costs a whole 512 B coverage plane. No evidence of excessive dense ownership. External allocator fragmentation is not separately attributable from managed totals.

After eight mutations with 0/1/2/4/8 held views, clearing the C ring released 0/9,200/11,376/15,728/24,432 B, vs 27,344 L2 and 85,120 Lean at eight. C traffic across the eight edits was 30,000 B vs L2 32,208 and Lean 89,408. Each version shares untouched partitions. Removing a finest override while retaining the prior view kept 2,512 B above the fresh writer baseline including that history. The 128 refine/restore cycles left 208 B above baseline before the held case.

## 10. Bulk retirement and regrowth

The [growth diagnostic](../scripts/Consolidation1D/Memory.cs) streams 4,096 sites in and out six times with two small edits after each transition. Managed deltas include stack-root effects. Use comparable phases. In the last fill, staged C measured 796,296 B and idle after ordinary edits 270,200 B. L2 measured 3,078,832 and 806,568 B. One-time Trim had already regrown to 8,419 staging slots and 781,992 B idle. After final retirement and small edits C showed 32,776 B vs L2 719,536 and Trim 694,960. C was back at three staging slots. Regrowth is real. Final removal traffic was 3,332,464 B C vs 2,678,464 L2. Thousands of simultaneous singleton removals still thaw scratch. Final removal staged C measured 3,229,176 B, slightly above L2 3,165,864. The split policy improves idle ownership while retaining significant transient costs. This test combines staging, directory and payload differences. The L2–Trim contrast isolates the capacity effect. None of these snapshots is a precise instantaneous peak.
