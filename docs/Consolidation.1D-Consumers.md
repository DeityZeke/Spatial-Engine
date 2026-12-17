# Consolidation.1D | Detail, independent fields and actual acquisition

[Decision](Consolidation.1D.md) · [Tests](../scripts/Consolidation1D/FineChecks.cs) · [Timing rows](evidence/consolidation.1d/summary.csv)

## 15. Virtual depths

All fifteen binary depths from a 16 m root were measured. Each isolated replacement uses one occupied volume in an otherwise empty root. Each fine exception takes one descriptor plus one 20 B record, no explicit branches or sibling payloads. At depth 14 the logical grid contains 2⁴² sites, requiring 512 GiB even at one bit per site if fully dense. One branch has 98 potential sibling volumes across fourteen levels. No such dense allocation was attempted.

| Edge | Value + fine bytes | Sample ns | Same-volume class ns | Stage ns | Publish ns | Alternating edit through publication ns |
|---|---:|---:|---:|---:|---:|---:|
| 16 m | 0 | 39 | 85 | 64 | 190 | 246 |
| 8 m | 72 | 43 | 105 | 12682 | 316 | 12936 |
| 4 m | 16 | 43 | 89 | 1840 | 260 | 2123 |
| 1 m | 0 | 40 | 93 | 206 | 203 | 404 |
| 0.5 m | 20 | 40 | 61 | 97 | 202 | 299 |
| 0.25 m | 20 | 41 | 61 | 96 | 198 | 295 |
| 0.9765625 mm | 20 | 40 | 60 | 97 | unstable | 285 |

The first fine replacement allocated 2,816 B including publication at both 0.25 m and the finest depth. A first 8 m replacement allocated 3,224 B and constructed 512 ordinary positions. This implementation is economical for one fine override and expensive for intermediate base writes. Isolated matching queries do not characterize broad queries over a refined root. Those can inspect all ordinary cells plus repeated fine-list scans. Many fine edits copy a growing list. No claim for arbitrary unbounded depth, cheap broad traversal or general sparse fluid storage. [Branch facts](evidence/consolidation.1d/timed/detail1.jsonl).

## 16–17. Directional detail and overlap

Exact integer equality selects varying axes with weights X=4, Y=2, Z=1. Active coordinates index 1, 4, 16 or 64 values. The cubic control switches from constant to all 64 on any variation. Dense always stores 64. These controls use the same scalar owner. Both are simple local comparisons.

| Variation | Payload B | Writer plus current B | Cubic B | Dense B |
|---|---:|---:|---:|---:|
| None | 4 | 136 | 136 | 384 |
| X, Y or Z | 16 | 144 | 384 | 384 |
| XY, XZ or YZ | 64 | 192 | 384 | 384 |
| XYZ | 256 | 384 | 384 | 384 |

Original scalar GC deltas in the memory workers are invalid. Their input array could die after baseline. The [corrected audit](../scripts/Consolidation1D/Audit.cs) holds input and reference arrays alive, measures 1,024 independent owners, then retains previous views while promoting one value and measures again after release. Both [orders](evidence/consolidation.1d/audit/) were preserved. For Y bands the held pair cost 488 B per owner, dropping to 384 B after release. One exception expands a whole 4³ block. Restoring equality recondenses it losslessly.

Axes Y detection took 67 ns, sample 21.8 ns and complete 64-value iteration 160 ns. Promotion with publication took 303 ns and restoration 340 ns vs cubic 305/345 and dense 290/290. Dense Y sampling and iteration were unstable. XZ promotion/restoration 319/353 ns vs dense 289/291. Full XYZ detection 28 ns can stop sooner. Directional storage earns space on bands and columns at the cost of redetection and copying. This demonstration contains no interpolation, tolerance or conservation model.

The [standalone client](../experiments/Micro.Sample/Program.cs) references only the experimental library with transitive public Core types. It samples the same integer ticks inside an ordinary 1 m occupancy world with a 0.25 m feature, 4 m wind-like bands, 0.25 m heat and constant background. It verifies a quarter-metre query, old views, unchanged supplier identity and new heat value. Each consumer obtains observations explicitly. No registry, automatic cross-field coherence or real solver coupling is assumed. [Client output](evidence/consolidation.1d/quick/client1.log).

## 18. Consumer evidence

The [existing integration code](../scripts/Consolidation1CL/Integration.cs) is compiled with [independent experimental adapters](../scripts/Consolidation1D/Adapters.cs). Times are µs per complete named CPU operation. A3 materials256 uses points. Other models use class then local points. Direct and copy binds write existing buffers. Remaps include publication and consuming all newly acquired masks. No cache reuse is assumed for changed revisions.

| Work | Compact | A3 | L0 | L2 | C |
|---|---:|---:|---:|---:|---:|
| Ordinary materials256 | 296.09 | 309.38 | 153.33 | 143.74 | 241.22 |
| Ordinary ordered copy | 29.18 | — | 33.06 | 30.86 | 50.66 |
| Ordinary direct | — | — | 31.55 | 9.71 | 8.32 |
| Resident direct | — | — | 31.56 | 9.96 | 9.93 |
| Cell direct remap | — | — | 31.19 | 10.14 | 9.93 |
| Brick direct remap | — | — | 33.56 | 12.79 | 12.45 |
| Distributed direct remap | — | — | 32.38 | 11.34 | 11.92 |
| Ordinary door pair | 135.54 | 107.66 | 129.60 | 118.71 | 123.32 |
| Resident door pair | 136.82 | 109.21 | 132.35 | 119.81 | 132.96 |
| Disjoint discovery | 232.03 | 193.22 | 316.60 | 239.14 | 241.31 |

C direct ordinary mapping saved a screened 16.7% paired against L2 (1.40 µs central), with zero measured repeated allocation in either. Resident direct was within band. Class-first and ordered copy were expensive for C. C class-first cell, brick and distributed remaps took 243/246/253 µs. Individual direct remap differences against L2 are descriptive since only L0 was duplicated in those lanes. Dedicated cache-hit owners throw on revision change and returned one cached word in about 33 ns. Earlier shared-owner mistakes are excluded by construction. Bind results match seed and independent point masks. The concrete RoomHeat view still precludes direct foreign-reader reconciliation without changing integration. These measurements establish material acquisition only. No thermal solver step, wind or smoke behavior changed.

Door replays produced identical ordered 1,086 faces and matching LOS on 41,305 and 227,166 seeded cells. C ordinary doors passed the L2 band. Resident doors regressed 9.9% paired. Ordinary door allocations were 6,816 B C vs 6,128 L2 and process CPU averaged about 0.128 ms C vs 0.123 ms L2 (coarse counter). First C door action 129.9 µs, first C direct bind 8.9 µs. Expanded demand, publication, class and proof replay matched score 292 and passed the L2 band. It excludes meshing. Interior, seam, neighboring and dense surface edits through extraction took 29.15/29.29/29.73/9.94 µs C vs 28.75/28.73/29.21/9.73 L2 and 25.23/25.19/25.48/9.32 A3. C saved 10.3–17.5% paired against L0 on those edits. A3 remains the terrain control. No broad end-to-end winner or rendering claim.
