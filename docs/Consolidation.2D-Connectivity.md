# 2D · Geometry acquisition and contact reconstruction

[Overview](Consolidation.2D.md) · [Matched timings](Consolidation.2D-Performance.md) · [Source](../src/Spatial.Smoke/Connectivity.cs)

## What caused the room regression?

The [first access profile](evidence/consolidation.2d/profile/profile1.jsonl) kept the 2C plume fixed. Across 12 requests it made 26,574 neighbor checks plus 20,720 ceiling checks. Bounds removed 344. Of 46,950 remaining occupancy calls, 46,882 repeated a meter position. The hottest cell was inspected 4,448 times. Just 68 different cells, four aligned words and one 16 m root served the whole operation. Source registration, external readers and setup are outside these donor counts.

[Next](../src/Spatial.Core.Next/OccupancyView.cs) hashes a root to one of 256 directory partitions. Root zero's bucket was absent with 0, 1 or 16 extra shells. At 256 a single unrelated entry made every miss take the sorted search branch. To separate total residency from bucket occupancy we put a single remote solid in the target partition or another partition. The [repeat](evidence/consolidation.2d/review/review1.jsonl) took 1,676 vs 1,372 µs respectively. The isolated point loop in the first screen took 17.36 vs 10.00 ns. Multiplying the extra point time by 46,950 suggests 346 µs. The observed complete difference was about 304 µs. That estimate is explanatory only. Search-path cost is demonstrated, hardware cache misses were not isolated. Conversion, addressing and repeated ceiling tests account for shared work even without a collision.

## Access selection

| Family · fixture | Lane | Median µs | Worker range µs | B/op | Noise % | Stable |
| --- | --- | --- | --- | --- | --- | --- |
| review · replace | Local | 1139.693 | 1137.543–1145.536 | 120160 | 0.74 | yes |
| review · replace | Neighborhood | 678.187 | 674.874–708.509 | 120160 | 4.47 | yes |
| review · replace | Point | 1736.022 | 1672.578–1787.222 | 119776 | 0.52 | yes |
| review · replace | Words | 905.512 | 903.594–914.812 | 121384 | 0.79 | yes |
| review · rooms | Local0 | 1104.143 | 1099.657–1106.936 | 118616 | 1.19 | yes |
| review · rooms | Local1 | 1105.764 | 1103.029–1106.414 | 118616 | 0.35 | yes |
| review · rooms | Local16 | 1113.364 | 1100.821–1124.557 | 118616 | 0.90 | exclude |
| review · rooms | Local256 | 1129.386 | 1116.014–1132.521 | 118616 | 2.61 | yes |
| review · rooms | Neighborhood0 | 596.085 | 595.762–602.312 | 118616 | 2.37 | yes |
| review · rooms | Neighborhood1 | 611.916 | 600.316–612.664 | 118616 | 2.60 | yes |
| review · rooms | Neighborhood16 | 602.556 | 601.532–616.060 | 118616 | 0.64 | yes |
| review · rooms | Neighborhood256 | 608.772 | 606.360–611.240 | 118616 | 0.94 | yes |
| review · rooms | Point0 | 1381.036 | 1379.864–1504.150 | 118488 | 0.91 | yes |
| review · rooms | Point1 | 1389.891 | 1371.064–1503.710 | 118488 | 1.24 | yes |
| review · rooms | Point16 | 1387.555 | 1385.573–1514.170 | 118488 | 1.10 | yes |
| review · rooms | Point256 | 1678.467 | 1671.350–1811.133 | 118488 | 0.82 | yes |
| review · rooms | Pointcollision | 1675.990 | 1674.344–1788.911 | 118488 | 0.86 | yes |
| review · rooms | Pointother | 1372.427 | 1368.909–1506.850 | 118488 | 1.81 | yes |
| review · rooms | Words0 | 884.024 | 882.578–897.071 | 119024 | 1.28 | yes |
| review · rooms | Words1 | 885.865 | 885.400–890.176 | 119024 | 4.85 | yes |
| review · rooms | Words16 | 891.829 | 881.594–904.729 | 119024 | 3.57 | yes |
| review · rooms | Words256 | 887.659 | 878.694–890.429 | 119024 | 1.69 | yes |

All 15,336 transfers persist. The [local reader](../experiments/Spatial.Activity/Acquisition.cs) resolves a single immutable handle. The word path acquires four aligned occupancy and uncertainty masks through eight direct-mapped slots. The 4³ neighborhood prepares a 27-bit air stencil per donor brick covering diagonally adjacent ceilings. First use of 51 donor bricks costs 1,377 meter probes. Neighborhood performed best here despite more preparation reads because the hot loop uses shifts and bit tests. Before interpreting the raw logs, Point has zero *cursor* lookups because it bypasses that reader. It performs all 46,950 direct accesses. The optional viewer traces use the general query path.

Geometry preparation is lazy inside the replay. Complete 256-room neighborhood time rose from 609 to 678 µs including an internal edit at step seven and restoration at step ten. That difference includes changed transport. It cannot be treated as isolated invalidation. [Paced edit samples](evidence/consolidation.2d/latency.csv) charge creation, replacement or no edit separately. On every replacement the candidate validates coverage, rejects covered sources, accounts displacement, discards derived access and clears all live stencil words. It avoids a world traversal but still touches all resident blocks. A distant unrelated edit therefore remains an opportunity. Estimated per-owner heap after 12 steps excluding shared world was 78,067 B Point, 78,189 Local, 78,597 Words and 78,189 Neighborhood. All currently carry the extra brick fields.

[Signed coverage](evidence/consolidation.2d/proof/proof1.jsonl) checked 11,193 signed positions per reader including unavailable cells. Sixteen access/application combinations tracked 352 observations through blockage, neighboring edits, receiving changes, restoration, a distant edit, unavailable and restored support, movement and removal. The plume's domain remains nonnegative. Signed support is a reader test. Unsupported faces are impermeable under this declared model. Converting unavailable to verified empty would fail the point checks.

## Ordered mixed connectivity

* B0 gathers leaves in depth-first order. The smaller face supplies mixed contacts. Equal faces use the positive direction. Apply equal and opposite rates once from frozen inputs. Preserve historical area, orientation, nonlinear rise, supply, split prediction and merge rules.
* Hybrid derives same-family fine and vertical slab links, retains explicit seams and encodes direction and kind per leaf. This combines B1/B2. At the tile pulse, 14,445 faces derived plus 7,371 stored recover exactly 21,816. The two-byte codes and iteration cost recur. Memory wins and execution loses.
* Patch compares one representative reference per meter because fine families and slab families change as a unit. A changed slot dirties its six neighboring owners. Always rediscover coarse 4 m leaves. Retain stable ordered ranges and alternate buffers. This combines B3 with unchanged topology reuse. A future partial child edit breaking that family invariant requires a new proof or full rebuild. Outside the bounded adaptive room only the original implementation is supported.

| Owner | Generated | Derived | Find calls | Capacity B | Heap before B | Heap after B |
| --- | --- | --- | --- | --- | --- | --- |
| Full | 21816 | 0 | 42600 | 1310720 | 2265304 | 2535920 |
| Hybrid | 7371 | 14445 | 13710 | 327680 | 1296368 | 1567064 |
| Patch | 225 | 0 | 456 | 2621440 | 2278288 | 3859680 |

The patch generates 225 contacts, 98.97% fewer. It copies the other 21,591 in order and still gathers leaves, checks representative identity, sums area and restores roof flags. The dirty neighborhood conservatively includes unchanged faces. The rebuilt count is an upper bound on affected contacts. Full Find calls use six per leaf. Capacities count edge buffers alone, heap deltas include complete owners. First patch allocates a second list with growth slack. The [timings](Consolidation.2D-Performance.md) include this penalty. Reserve patch for recurring topology edits where its memory trade is acceptable.

All three ordered sequences matched the unique original pulse. The diagnostic followed 84 updates, multiple ports, roof closure holding exterior inventory, reopen, neighboring supply, source-driven refinement and recondensation. The final sample still held 0.588 exterior units with 21,657 links. Paired cells, balances, rates, backfeeding and histories matched. Repeated door toggles with changing optional inputs matched through 28 workshop updates. The historical face order and matched rates are the control. No new physical law or proof for arbitrary child topologies is claimed.
