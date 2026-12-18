# 2E · Physical ownership

[Report](Consolidation.2E.md) · [Two independent memory runs](evidence/consolidation.2e/memory/) · [Dashboard](evidence/consolidation.2e/index.html) · [Filtered records](evidence/consolidation.2e/ownership.json)

Heap figures are managed byte estimates after collections. Small negative changes reflect noise. Arrays, slots and masks give separate capacity evidence. Allocation traffic includes dead temporary objects. Never add it to live memory. Process peaks cover multiple jobs, runtime and regenerated inputs. No per-operation peak is inferred from them.

## Occupancy

First worker. [BuildLive](../scripts/Consolidation2A/Memory.cs) holds writer plus published snapshot through measurement. Reader column releases the writer. The two states overlap. Worker two reverses the order. Each isolated site occupies a separate 16³ root.

| Scene | Compact live B | Next live B | Compact reader B | Next reader B | Fixed live B |
|---|---:|---:|---:|---:|---:|
| 4,096 isolated | 1,861,152 | 205,328 | 1,490,424 | 204,928 | 3,036,136 |
| 65,536 isolated | 26,597,416 | 3,154,448 | 23,278,160 | 3,154,048 | 45,958,640 |
| Ordinary | 32,384 | 23,448 | 30,464 | 21,552 | 30,344 |
| Resident | 1,957,712 | 600,520 | 1,586,984 | 600,120 | 3,081,944 |
| Expanded | 1,967,824 | 605,864 | 1,597,096 | 605,464 | 3,097,256 |

Next saved 88.1% of the larger isolated writer heap and about 27.6% of ordinary writer heap. At 65,536 roots F2 held 3,154,464 B, Lean 6,441,792, Uniform 24,681,552 and E1 6,656,544. Construction allocated 50.98 MB Next versus 59.51 MB Compact and only 12.13 MB Lean. This leaves a real niche for low-traffic construction. Checker and dense scenes of 256 roots each held about 156 kB Next, 289 kB Compact and 212 kB fixed. More detail changes the ratio.

Eight retained snapshots added 2,054,376 B Compact vs 1,126,120 Next on spread edits, 31,504 vs 23,824 on repeated edits. Next canceled edits added approximately zero. After the separate growth and retirement test the Next net was 2,936 B vs 774,184 Compact. See [live and retired costs](evidence/consolidation.2e/memory/2Alifetime1.jsonl). Counts between zero and eight are measured separately in environmental readers.

## Smoke publication

[Publication ownership](evidence/consolidation.2e/memory/2Dmemory1.jsonl), nine publications and eight older readers, constant layout with one local write.

| Policy | Combined held B | After dropping history B | Allocated B | Reclaimed B |
|---|---:|---:|---:|---:|
| Full copy | 3,234,480 | 941,432 | 2,640,672 | 2,293,048 |
| Share mapping | 3,116,000 | 941,384 | 2,522,480 | 2,174,616 |
| Share unchanged values too | 973,312 | 941,384 | 331,312 | 31,928 |

Sharing pays for sparse changes and multiple readers. Current-only ownership differs by 48 B here. Each changed payload must be detached before any old observation can see a mutation. Membership changes must replace the layout. Identity reuse avoids a fresh allocation. Dense export still materializes the requested volume. The prior and current page counts cannot be summed as independent owners.

[Storage evidence](evidence/consolidation.2e/memory/2Cmemory1.jsonl) shows a single-source edge-four owner at 78,068 B vs 265,702 B for edge 16. A manufactured slab held 4,096 physical scalars in S3 vs 256 S4. The latter still reserved 4,096 scratch slots. Live owner estimates fell from 80,232 to 49,074 B. Fully wet unstructured inventory left both near 646 kB. Empty edge-four ownership cost about 0.5 kB. One million empty advances allocated zero loop bytes and made no inspections. This says nothing about a diffusing positive tail.

At the accumulated quarter-meter hatch, the Full live estimate after binding was 2.536 MB, Hybrid 1.567 MB and Patch 3.860 MB. Edge capacities were 1,310,720 / 327,680 / 2,621,440 B respectively. Patch pays for ordered copies and a second buffer. On the long forward C3 accumulation the initially smaller buffer grew to 2,621,440 B and stayed there through condensation. Restoring a saved state and growing it organically have different high-water costs.

[HeatRoom accounting](Consolidation.2E-HeatRoom.md) separates room state, historical samples, recorded frames and process usage. [Matched sealed smoke](Consolidation.2E-Smoke.md) separates prepared owners and historical changes.
