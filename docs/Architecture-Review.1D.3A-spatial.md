# Spatial authority and proof · 1D.3A

[Assessment](Architecture-Review.1D.3A.md) · [Costs](Architecture-Review.1D.3A-performance.md) · [Executable contract comparison](Architecture-Review.1A-contracts.md) · [Arithmetic](Architecture-Review.1B-mathematics.md)

## What survived

The [proposal](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md) separated enormous address spaces from work on relevant resident information. R1's multiple readers tested whether logical octree semantics required physical nodes. [R1.8](R1.8.md) retained profiles. [WSVT](WSVT.0.md) separated wide storage from traversal. Conventional and adaptive controls through [2A](Consolidation.2A.md) and [2E](Consolidation.2E-Core.md) made small blocks competitive enough to change the ordinary choice. EF.4 added identity and observation away from storage. PW now exercises a different ownership model from a voxel editor.

| Objective | Assessment today | Consequence |
|---|---|---|
| Cheap point queries, compact occupancy | Achieved for measured local tapes | Keep native point, word and held root. One scattered bit per root still pays an entry. |
| Cheap regional queries | Partially achieved | Good small aligned reads. Missing large sparse range discovery in Next. |
| Directed traversal | Achieved within the finite ray contract | Retain interval, evidence, gap and budget tests. |
| Skip empty or irrelevant regions | Partially achieved | Envelope and coarse skipping trade mutation work for long misses. No arbitrary predicate index. |
| Sparse residency and huge declared worlds | Achieved for isolated known roots in range | A default-empty directory is cheap. Huge explicit unavailable or full regions are a separate problem. |
| Logical granularity independent of storage | Partially achieved | Compact/Uniform retain flexible logical depth. A universal physical hierarchy is superseded by better evidence. |
| Immutable publication, retained history | Achieved per owner | Lifetime cost and coherent cross-owner cuts remain application concerns. |
| Cheap local edits | Partially achieved | Concentrated partitions and extrema defeat locality. |
| Shared information, independent simulations | Achieved at registration level | A volume needs no solver. Interval causality across owners remains unresolved. |
| Avoid repeated traversal and preparation | Partially achieved | Resolve, pages and direct masks exist. Invalidation of dependent geometry remains consumer work. |
| Application-controlled resolution | Obstructed for drop-in migration | Next has no lattice or native independent depths. External transforms suffice for several consumers. |
| Environmental discovery | Partially achieved | AABB registration and observations work. Influence and actual changes differ. |
| Universal query language, loaded-world scheduler, moving hierarchies | Deferred intentionally | No requirement to attach them to ordinary cells. |

Drift is in distribution and verification. A supported assembly carries several generations of experiments, while its smaller intended successor still reaches into its source. There is no evidence that a missing capability in Next has been abandoned across the repository. Dropping the older owner today would effectively abandon several. Keep the small original ideas of direct tests, immutable reads and explicit incomplete answers.

## Contract matrix

Read by operation. The last column is the decision for old-only surface. “External” means a caller or optional adapter can compose existing operations under the stated limitations. Sources include [Core writer](../src/Spatial.Core/OccupancyWorld.cs), [lattice](../src/Spatial.Core/DomainLattice.cs), [Next reader](../src/Spatial.Core.Next/OccupancyView.cs), [writer](../src/Spatial.Core.Next/OccupancyWorld.cs) and [traversal](../src/Spatial.Core.Next/Traversal.cs).

<!-- compare -->
| Capability | Installed Core | Next | Need and placement |
|---|---|---|---|
| Address | DomainLattice, CellAddress with root, local indices and depth | Signed GridPoint, implicit floor-divided 16³ root | Keep integer cells ordinary. External address adapter for tools, legacy heat and LOD. |
| Bounds and units | Lattice root scale, domain to finest conversion | Unit cell, caller supplies aligned finite ray box | Carry unit, origin and transform in owner. Reject exterior assumptions. |
| Signed extremes | Finest indices [−2⁵¹,2⁵¹), negative roots | Same cell interval | Preserve endpoints and negative floor tests. Rebase before floating conversion. |
| Depth | Logical tree up to 30, occupancy minimum two, odd depths possible | Fixed 4 root bits, no user depth | Odd logical levels externally via submask or tiling. Preserve native deep reader for budgeted traversal. |
| Anisotropy | Per-axis binary root scales, shared depth | Index space only | External metric scaling for rectangular cells. Independent per-axis branching absent in both, defer. |
| Relatives | GetChild, TryGetParent, lattice resolution and centers | Root calculation, Local.Contains | External checked parent, child, neighbour with carry across roots. No shared general neighbour service. |
| Point | Profile-backed finest state | GetCell, Local.GetCell | Native Next sufficient for stamps and voxel editor. |
| Classification | Logical addresses, inspection and work limits, including Lean | Aligned 4, 8, 16, no classification budget | Keep native fast path. External hierarchical reduction for larger queries only when bounded. |
| Arbitrary boxes | Compose addresses, tree readers can skip uniform supports | Tile, clip fringe masks, visit empty tiles too | Missing output-sensitive occupied-root discovery for giant sparse windows. Prove workload before adding optional range index. |
| Word access | Private Morton word and historical known-plane variants | Public 4³ Mask at arbitrary minimum, including eight-root seam | Next native. Preserve both planes and declared order. Legacy public enumeration suffices for RoomHeat. |
| Occupied count | Compact/Uniform UInt128 lower bound with stop and unknown, Lean limited | Count int and Gap per admitted cube | External checked wide sum for disjoint tiles. Preserve partial and exact distinction. |
| Existence | HasOccupied may stop on evidence | Presence returns point state | Positive evidence can end early. Absence needs full known support. |
| Enumeration | Profile-specific CopyOccupied order, budget and capacity, Lean lacks full regional suite | Copy X fastest then Y then Z, capacity and encountered gaps | Compare completed sets. Clients requiring a particular truncated prefix must retain old traversal or redesign. |
| Conservative proof | Inspection limits, mixed, unresolved, explicit stops | RegionResult, gaps and ray proof | Never equate unresolved with empty, mixed with unknown or numeric enum ordinals with semantics. |
| Residency | Compact/Lean aligned whole 4³ coverage, Uniform inherited unavailable | Per-cell gaps, absent root known empty | Both encode residency, neither provides loading. Streaming needs external demand and version validation. Large holes favour inherited authority. |
| Ray metric | ToFinestRay scales origin and direction, backing coverage | Explicit 16-aligned GridBounds, half-open parameter | Adapter maps both vectors consistently. A bounded miss says nothing outside. |
| Ray proof | Any or closest, candidate interval, earlier gap, inspection and work | Same proof family with its own accounting | Preserve unknown-before-hit, budget stop and initial ownership. No portable budget unit across algorithms. |
| Regional work | WorkBudget and EvidenceSatisfied where supported | Complete or OutputCapacity for enumeration | External tile budget has different granularity. Keep old proof reader for hard per-node limits. |
| Sparse storage | Compact wide tree, Lean sparse dictionary, Uniform inherited regions | Partitioned sorted roots, sparse exceptions or dense words | Next ordinary. Dictionary stays a low-mutation-overhead control. |
| Uniform writes | Uniform replaces full, empty or unavailable authority at any admitted depth | Replace sizes 4/8/16 including offset, expands locally | No efficient general substitute for very large solids or gaps. Preserve optional Uniform until equivalent range-cost and edit proofs. |
| Mutation | StageCell, StageRegion, Discard, Publish, profile restrictions | Set, validated stable SetCells span, Replace, Discard, Publish | Serialize writes, stage in order, no distributed transaction. Explicitly test failed staging and cancellation. |
| Publication | Readonly view over backing, SharesPublicationWith | Immutable reference, volatile acquire, semantic no-op can retain identity | One writer, concurrent retained readers. Require publication identity as well as revision. |
| Prepared access | Lattice quantization, whole retained view, experimental caches | Resolve holds a single block or its absence | Check location and publication. No automatic refresh. Keep prepared caches optional. |
| Deployment | Larger independent owner with private research readers | Standalone binary, source link to Core stepper | Package neutral private source once per build closure. No reason for a runtime dependency. |
<!-- /compare -->

## Smallest shared mathematics

Use owner-local integer half-open boxes and explicit frame, scale per axis, origin, axis order and sign, handedness, physical dimension, sample location and time. Make the upper plane exclusive even for touching boxes. Intersection takes maxima of minima and minima of maxima with emptiness checked first. Enclosing a transformed box requires all transformed corners and outward rounding. An enclosure is only broad phase. Reject loss for authoritative exact transfer, allow declared cover for discovery, nearest-even for a sample when appropriate. Subtract a nearby integer anchor in widened arithmetic before converting to double or float. Use translation for points only. Rotate vectors, transform normals appropriately and include frame velocity and angular contribution when exchanging velocities on a moving ship. Store the transform version with observations.

Millimetres align with registration and construction, 125 mm bores and 500 mm game stamps. Binary grids support repeated exact halves. 256,000 ticks/m represents both integer mm and integral multiples of 1/2048 m (125 ticks), with signed Int64 magnitude about 3.6×10¹³ m. It cannot absorb arbitrary origins, rotations or unlimited refinement. Reduce ratios by GCD, widen products and endpoint differences, test remainder and range before narrowing. Negative truncation is incorrect for floor. Validate shift operands before shifting. A Y-up east/up/south world maps to east/north/up by (x,−z,y). A vertical section needs its horizontal direction and thickness too. Never silently treat a 2D cut as a 3D field.

Keep conversion tests jointly owned. Share private identical arithmetic only for proven equivalent policies. [1D.2](Architecture-Review.1D.2.md) and [stationary fixes](Architecture-Review.1D.2A.md) justify one stepper with both namespaces built and tested, flooring before shifting near negative subnormals, preserving signed-zero, interval and tie behaviour. Linear bit x+4y+16z differs from interleaved x₀,y₀,z₀,x₁,y₁,z₁. Invert known to gaps only on the valid footprint. Keep the small thermal and smoke indexing expressions local while unchecked and checked overflow contracts differ. Recover a private converter only for a second identical policy. No common public vector assembly.

## Storage choices under stress

[Block](../src/Spatial.Core.Next/Block.cs) groups 64-bit words by octant, supports inline/sorted exceptions including holes, dense 512-byte occupancy and separate unavailable storage. Interior uniformity saves payload within a root. Covering a solid cube of side 1,024 cells would still require 64³ root positions, versus one suitable inherited region. This is a representation bound, no measured latency. Conversely a few distant points need no intervening roots. Direct long misses still cross intervening space. Use Clip for exterior runs, Coarse only when its summary reduces actual traversal enough to repay creation and presence edits.

Publication shares untouched partitions and block payloads. A held view retains replaced partitions until release. Sum unique live payloads, old tables, summary copies and writer capacity separately. [Fixed-demand results](Architecture-Review.1D.3A-performance.md) reject constant edit work. Test a second-level split or persistent directory only on a trace with concentrated writes and retained generations. Compare dictionary, current 256 and inherited controls including teardown. Separate discovery by box overlap from occupancy and from influence. Objects and Volumes linear scans remain appropriate for small sets. Require measured rebuild and query crossover before adding a consumer-owned index.

WSVT virtual levels and adaptive fine-detail promotion remain controls for deep or selectively refined worlds. Ranking a single brick cannot select them. AHFF operating bands and analytical sources can bypass occupancy entirely for prescribed information. Reconsider them for repeated sampling with bounded dirty support. Do not attach summary masks, distance trees, preparation or environmental state to every root. The open decisions are sparse window traversal, true inherited edits, concentrated publication and cross-owner invalidation, each with different drivers.
