# Consolidation.1C | What long rays pay for

[Conclusions](Consolidation.1C.md) · [Reader](../scripts/Consolidation1C/Travel.cs) · [Fixtures](../scripts/Consolidation1C/Rays.cs) · [Probe counts](evidence/consolidation.1c/structure/structure1.jsonl) · [Distance and activity plots](evidence/consolidation.1c/index.html)

## Matched intervals

T0, T1 and T2 use identical C2 encoding and signed unit cells. The world envelope is ±2²¹. T0 walks 16³ chunks. T1 additionally clips to the exact chunk envelope of all resident evidence. T2 clips too, then walks globally aligned 1,024³ cells, testing a separate dictionary of positive resident counts. A vacant index cell skips up to 64 axis-aligned chunk probes. A populated one contributes the actual clipped interval to the same T0 loop. Even a coverage-only chunk anchors bounds and contributes to the index. One unfavorable distribution can populate every coarse cell along a ray without supplying a single actual hit.

Native Compact, Lean, Uniform and paged WSVT control their own clipping and termination. A3 traverses the same requested world. A3clip receives the precomputed tight envelope supplied independently by the T1 writer. That isolates the cost of changing the clip interval in the same ray code. A3clip has no maintenance charged. T1 and T2 pay to maintain that information in their writer tests.

| Closest ns | Compact | Lean | Uniform | A3 | A3clip | T0 | T1 | T2 | W2 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| R1 approach 4,096 | 215 | 104 | 310 | 1,691 | 112 | 2,669 | 131 | 163 | 225 |
| R1 approach 1,048,576 | 216 | 104 | 310 | 399,416 | 112 | 655,330 | 132 | 163 | 226 |
| R4 gap 256 | 541 | 535 | 1,167 | 448 | 422 | 431 | 440 | 469 | 415 |
| R4 gap 1,024 | 1,223 | 1,722 | 3,206 | 740 | 726 | 932 | 936 | 1,013 | 546 |
| R4 gap 4,096 | 3,896 | 6,632 | 11,203 | 1,918 | 1,900 | 2,850 | 2,841 | 1,036 | 1,084 |
| R4 gap 65,536 | 57,923 | 101,607 | 172,692 | 25,285 | 25,589 | 41,386 | 41,579 | 1,493 | 11,663 |
| R4 gap 1,048,576 | 920,359 | 1,614,310 | 2,743,900 | 404,695 | 402,471 | 658,213 | 653,817 | 8,495 | 181,889 |

A3clip removed 1,579 ns, 93.37% paired with 2.20% duplicate noise, from the **fresh** R1 4,096 m approach. This is enough to reverse the earlier disadvantage to Compact. Avoid assigning exact fractions to old binaries. With both anchors present, T1 still probes 65,537 chunks at 1,048,576 m. T2 did 1,025 summary lookups, skipped 1,023 coarse regions, probed 65 chunks and inspected the same 17 cells. Its first material R4 advantage in the tested distance grid was 4,096 m, 63.74% paired. At 64 m it cost 10.06% more. At 1,024 m W2 remained attractive. At 1,048,576 m T2 saved 98.71% vs T1. **All three still scale with distance** through an internal gap. The index reduces the slope.

In the R5 flanked corridor T2 still probed 961 chunks at 1,048,576 m. Its 19.03 µs compares with 707.77 µs T1. With R10 geometry away from the ray, T2 cost 7.89 µs vs 678.57. At fixed 65,536 m, increasing off-ray sites from 2 to 4,096 moved T2 from .539 to .566 µs and T1 from 41.03 to 69.55 µs. T2 always skipped 65 coarse regions there. Cache and lookup behavior may still vary with residency. Native work counts unavailable through these entry points are marked physical=false. Zero placeholders on those rows and on empty A3 diagnostic shortcuts must be ignored.

## Proof checks

R0–R13 exercised verified empty, approach, near, distant, anchored, flanked, separated islands, dense line, short bored corridor, unavailable-before-hit, off-axis content, streaming and blocker insertion/removal. Dense and bored controls span 64 m. Native R9 uses a whole unavailable 4³ brick, with the candidate retained after the gap. [Differential tests](../scripts/Consolidation1C/Checks.cs) independently intersect unit boxes on signed scenes including tied and random directions. Half-open intervals reject zero-length touches. Any-hit accepts positive evidence, while closest preserves unresolved status with a candidate. Budget counts summary, chunk and cell probes. An exhausted search returns WorkBudget and preserves any earlier gap. A skipped certified region consumes no fictitious cell budget. Native hierarchical work units and adaptive depth limits remain distinct. Timed distance sweeps use +X. Other directions, reversed, boundary, historical and expanded lanes are correctness evidence only.

## What the index costs

At 256 roots T0/T1/T2 built in 25.95/26.71/30.80 µs. A single existing-chunk toggle took 333/316/330 ns (T2 unstable). A boundary insertion followed by removal averaged .278/3.669/3.764 µs per change (T0 unstable). In this thin row essentially every removal touches some bounding plane. T1 and T2 recompute the envelope by scanning the surviving keys. T2 also copies its summary table when coarse membership counts change. Insertion and removal alternate and these numbers are cycle averages. A 64-key stream cost 8.47/11.99/13.74 µs with 58,996/59,080/59,520 B allocation. The coarse index added 4,048 live B at 4,096 sites for 64 populated groups, 89 reserved slots, and 85,096 B at 65,536. At eight held versions with unchanged membership T2 and T0 each released 27,344 B. History cost for continuously changing index membership remains open.

## Observed amortization

One edit, publication and N repeated closest rays. Start with 256 resident sites. The edge case adds and removes a boundary-extending site on alternate calls. Local changes stay in an existing chunk. Long rays traverse 4,096 m. Short rays start two metres before the target. Alternating begins short. Both layouts maintain the same on-ray answers. Primary **adjacent** geometry populates every coarse region along the path, despite an empty ray corridor. The separately [registered supplementary layout](Consolidation.1C-supplement.md) preserves the first anchor and moves 254 distractors vertically, exposing three complete empty regions.

| Complete µs | T0 | T1 | T2 | A3 |
|---|---:|---:|---:|---:|
| Adjacent local, 8 long | 29.31 | 29.39 | 31.19 | 19.21 |
| Adjacent edge, 64 long | 230.22 | 235.50* | 250.03 | 152.87 |
| Adjacent local, 4,096 long | 14,760 | 14,875 | 15,679 | 9,630 |
| Remote local, 1 long | 4.03 | 4.11* | 1.47 | 2.85 |
| Remote edge, 1 long | 4.01* | 7.35 | 4.87 | 2.81 |
| Remote edge, 8 long | 29.72 | 33.03 | 12.48 | 19.92 |
| Remote edge, 8 alternating | 15.45 | 18.87 | 8.71 | 10.67 |
| Remote local, 64 short | 8.02 | 8.34 | 9.95 | 7.94 |
| Remote edge, 64 short | 7.96 | 11.70 | 13.36 | 7.91 |
| Remote local, 4,096 long | 14,962 | 14,964 | 4,447 | 9,966 |

Asterisks indicate unstable groups. In the primary fixture **no T2 advantage over T0 screened through 4,096** for any distribution. In the remote fixture, T2 cleared the materiality gate at **one** long ray per local edit (63.6% paired), and first at **eight** per edge edit (57.9%). The one-ray edge T0 was unstable. Eight is the first observed passing ratio, not an exact boundary. Both alternating cases first passed at eight, with 65.5% and 43.6% paired savings. No measured short-only crossover. Some later points remain unstable. See [individual screens](evidence/consolidation.1c/screens.csv).

An illustrative estimate uses the remote local 4,096-long difference of 10,514 µs / 4,096 ≈ 2.57 µs saved per ray. Edge maintenance adds about 3.4 µs over local maintenance from the edge vs local eight-ray rows. Simple division gives about 1.3 long rays per edge change. The experiment sampled 1 then 8, with no observation at 2. Initial index build, geometry shape and prior capacity change this estimate. The test repeats the same rays after each edit. It cannot justify an always-on index on a varied gameplay trace.
