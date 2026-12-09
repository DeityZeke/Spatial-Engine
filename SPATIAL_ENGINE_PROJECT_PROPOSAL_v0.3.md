# Sparse Spatial Engine — Project Proposal

**Status:** Proposed research and engineering campaign; no implementation or benchmark results yet  
**Revision:** 0.3 · 2026-12-08  
**Working name:** SpatialLab (placeholder)  
**Deliverable:** Standalone, experimentally validated spatial kernel, benchmark suite and interactive laboratory  
**Integration policy:** Clean repository first. UltraSim and other host engines are future consumers, not architectural dependencies.

> **Space is implicit. Occupancy is sparse. Properties are sampled. Exceptions are stored. Simulation is selective.**

**Revision 0.3 scope:** Makes consumer-controlled resolution a first-class query contract: explicit depth, physical cell size, independent field/probe/traversal resolution, exact versus approximate semantics, bounded traversal, conservative unresolved results, and performance-versus-accuracy experiments. Retains all v0.2 architecture candidates and the clean-project boundary.

**Revision 0.2 scope (retained):** Adds the one-word traversal hypothesis, parent-grouped SoA sibling storage, terminal-owned data and bottom-up read-only summaries, and explicit experiments for cache locality, mutation and ray throughput. These are leading design directions, not a preselected winning implementation.

## 1. Executive summary

Build a general-purpose, extremely lightweight spatial substrate from a clean foundation. The project will investigate whether a regular, sparse, multiresolution spatial hierarchy can provide a common basis for object membership, occupancy, material boundaries, spatial queries, ray traversal, collision candidates, environmental sampling and optional field simulation.

The design combines ideas from octrees, high-fanout hierarchical grids, implicit point lattices, sparse voxel volumes and data-oriented component storage. The central opportunity is to make a vast world addressable without allocating records for every location, while allowing arbitrary subsystems to query both the contents and properties of space.

A single spatial address can identify a cell volume, a sampling point, a hierarchy region, an optional data location or a unit of processing. The engine should derive coordinates, bounds and adjacency from regular subdivision rules wherever possible. It should store only information that cannot be cheaply reconstructed, inherited, sampled or represented by a larger uniform region.

The project is an **experiment, not a commitment to an octree replacement**. It will implement several credible alternatives, run them against identical scenes and operations, and retain the evidence even when it contradicts the preferred design. A simple grid, compact octree, wide tree, hybrid or specialized BVH may win different workloads. The final result may be multiple interchangeable indexes behind a common contract rather than one universal structure.

Ray traversal is a first-class design objective, not an afterthought. The intended result is an efficient substrate that makes expensive higher-level features—ray-traced acoustics, lighting probes, collision queries, visibility, building placement and spatial networking—more practical.

The leading architecture to investigate is a **hierarchical, spatially addressable bitset with optional data attachments**: 64-way blocks with one `ulong` per binary channel, contiguous sibling mask pools, authoritative terminal payloads and parent summaries derived bottom-up. Traversal descends top-down; mutations originate at terminals and publish consistent derived summaries. Aim to perform as much useful work as possible on a loaded mask before another dependent memory access. Test whether this remains advantageous for arbitrary rays, exact geometry, large working sets and dynamic edits rather than assuming register-level primitives imply fast end-to-end queries.

Every applicable spatial query must allow the caller to request its spatial resolution rather than automatically traversing to the finest stored level. The same world may be sampled at depth 3 by a distant lighting probe and at depth 6 by a local system; topology detail, sample spacing, provider resolution and ray accuracy remain independently configurable. Coarse summaries must expose their semantics and limitations, not silently substitute an approximate result for an exact one.

The repository must produce visible progress from the earliest checkpoints: live debug views, deterministic scene playback, traversal visualization, memory and performance overlays, saved benchmark reports and side-by-side comparisons.

## 2. Goals, constraints and non-goals

### 2.1 Goals

- Investigate extremely low memory overhead and high query/update throughput at millions to hundreds of millions of **represented** cells or records, subject to actual hardware budgets.
- Support much larger implicit address spaces without allocations proportional to world volume.
- Provide predictable, testable spatial addressing, point/volume queries, adjacency, ray traversal and broad-phase collision queries.
- Separate topology, occupancy, boundaries, object membership, persistent fields and sampled fields.
- Compare ECS-like component storage with simpler block-local and palette-based storage; favor data-oriented layouts over per-cell objects.
- Support sparse and dense scenes, mutable and immutable geometry, coarse and fine resolutions, 2D/2.5D and 3D use cases.
- Provide explicit caller-controlled query/sampling resolution, by logical depth or physical cell size, with documented approximation, error and work-budget policies. Preserve exact query semantics independently of requested sampling fidelity.
- Measure complete costs: topology, payload, allocation, lookup, updates, compaction, synchronization, query latency and result output.
- Validate independently against reference implementations, analytical cases and reproducible randomized tests.
- Expose a portable core that later hosts can consume without inheriting the experimental UI or benchmark dependencies.

### 2.2 Clean-room project boundaries

Start with a new repository. Do not copy UltraSim kernels, ECS contracts, world coordinates, chunk dimensions, network protocols, scheduler semantics or Godot scene assumptions into the core. Existing project lessons may inform hypotheses and testing discipline, but are not requirements to preserve. Do not write UltraSim adapters until the standalone project has passed its own release gate.

Use a headless-first architecture. A proposed starting implementation is C#/.NET, using a pinned supported SDK chosen at kickoff; it is familiar and allows explicit layouts, spans, bit operations, SIMD and parallel workloads. This is a reversible proposal, not a language mandate. A Godot .NET or other thin visualization host is an optional frontend; no engine object, renderer or UI framework may enter the core. Compare native or GPU backends later where justified by data, with language/runtime differences clearly labeled.

Use reproducible Release builds, explicit dependencies, deterministic fixtures, bounded memory and explicit ownership. Avoid unsafe code until a measured hotspot justifies it; then retain an independently checked safe reference path.

### 2.3 Non-goals for the first release

No full game engine, production renderer, rigid-body solver, pathfinding system, weather simulator, real-time global illumination product, networking stack or complete acoustic solver. Demonstrators are deliberately limited experiments. No promise of physical accuracy, fixed ray throughput, superior Minecraft memory usage or a universal acceleration structure before measurement. No compulsory ECS, GPU, distributed execution or external engine dependency.

## 3. Core conceptual model

| Concept | Meaning |
|---|---|
| Addressable space | All legal positions and cell volumes, including those with no backing record. |
| Represented space | Cells or regions explicitly or implicitly described by topology, defaults, tiles, procedures or overrides. |
| Allocated space | Actual resident topology and payload storage; count bytes, not just logical cells. |
| Active space | Regions scheduled for a particular simulation or cache update. |
| Object | Stable identity plus position, bounds and semantic properties; can span cells. |
| Spatial field | A property of space, resolved independently of object membership. |

Do not conflate these quantities. A billion addressable cells may require no per-cell allocation. A homogeneous region may represent a billion cells using one uniform value. Conversely, 100 million independently varying samples require real storage and processing.

Conceptual layers:

```text
                  Coordinates, addressing, traversal
                                |
              +-----------------+------------------+
              |                                    |
       Spatial topology                     Field providers
   occupancy / membership / boundaries     implicit / sampled / stored
              |                                    |
              +---------------+--------------------+
                              |
                  Query and change contracts
                              |
       physics / rays / audio / lighting / building / AoI
```

The substrate supplies spatial knowledge, not every subsystem's numerical solver. A shared coordinate and change model does not require one physical data structure for all consumers. Specialized indexes or representations remain valid when they outperform the general structure or provide required semantics.

## 4. Addressing and hierarchy

### 4.1 Implicit geometry

For a regular cubic root of side length `L` and constant subdivision factor `b`, a cell at depth `d` has side length `L / b^d`. Mixed branching schedules use `L / product(b_i)` along each axis. Precompute depth-specific size, inverse size, integer shifts and masks where valid. Bounds, center, parent, siblings and same-level neighbors should be derived from address/traversal context rather than stored per cell. Cross-level neighbors may require discovering actual adjacent leaves; do not confuse a computed coordinate with an allocated neighbor.

A canonical address should initially contain a signed root/chunk coordinate, local path or integer grid coordinates, and level. Experiment with Morton-interleaved keys, axis-packed integers and level-specific arrays. A compact key is not necessarily a persistent handle to pooled storage: physical slot reuse requires separate lifetime validation if handles are exposed.

Define floor semantics for negative coordinates, half-open cell bounds `[min,max)`, exact boundary ownership, finite root extent, coordinate rebasing/large-world policy, depth limits, overflow checking and world-to-grid conversion before optimization. Use a canonical finest integer lattice for topology; floating-point world conversions and ray geometry must document precision and tolerance. Do not silently lose coordinate range to flag bits.

### 4.2 Packed addresses and branching candidates

| Variant | Local address example | Children | Occupancy mask only |
|---|---|---:|---:|
| Quadtree | 1 bit/axis (XZ) | 4 | 4 bits |
| Octree | 1 bit/axis (XYZ) | 8 | 1 B |
| 4³ wide tree | 2 bits/axis | 64 | 8 B |
| 8³ wide tree | 3 bits/axis | 512 | 64 B |
| 16³ wide tree | 4 bits/axis | 4,096 | 512 B |
| 8² horizontal grid | 3 bits/axis | 64 | 8 B |
| 16² horizontal grid | `0xXZ` | 256 | 32 B |

`0xFXYZ` in a 16-bit integer can encode four bits each for flags and X/Y/Z. `0xXZ` fits in one byte. These are **local addresses**, not complete world IDs or occupancy maps. Use flags only if a demonstrated need outweighs reduced key range and complexity. Compare axis-packed layouts (`x << 8 | y << 4 | z` for 16³) against Morton ordering and other traversal-friendly layouts.

A 4³ grid has a natural 64-bit occupancy mask. One 16³ level covers the same subdivision as four octree levels, but its wider masks and child storage may hurt cache behavior in sparsely occupied nodes. For 4,096 cells per axis, equivalent uniform depth is 12 (2³), 6 (4³), 4 (8³) or 3 (16³). These are geometric facts, not speed predictions.

Support coarse horizontal XZ organization plus optional local XYZ refinement as a candidate, not a requirement. A hybrid must define vertical bounds, cross-layer queries and seam behavior; it must not miss flying, underground or stacked objects. Mixed branching adds address and traversal complexity and must earn its place.

### 4.3 Candidate topology implementations

| ID | Implementation | Purpose |
|---|---|---|
| T0 | Brute-force object list and small dense voxel oracle | Independent correctness references, not scalability targets |
| T1 | Dense uniform grid | Direct indexing baseline for bounded dense scenes |
| T2 | Sparse hashed chunks with dense/paletted local cells | Flat, practical mutable world baseline |
| T3 | Conventional octree with straightforward child references | Readable tree baseline |
| T4 | Compact pooled/linear octree | Fair optimized octree comparison |
| T5 | 4³ sparse hierarchy / 64-tree | One-word occupancy and reduced depth |
| T6 | 8³ and 16³ hierarchies | Wider fanout and reduced levels; evaluate separately |
| T7 | Hybrid XZ directory + local 3D tree or brick | Surface-heavy and streamed worlds |
| T8 | Static BVH, dynamic AABB tree or grid + local BVH | Specialized object/collision/ray baselines |

Implement the smallest credible set first (T0–T5 and a BVH reference for geometry); add T6/T7 after the harness is stable. For T3/T4 distinguish reference/object overhead from topology itself. For T8 compare against an optimized external library, such as Embree, when feasible, separately disclosing interop/build costs and representation differences. Compare only equivalent query semantics and quality. Optional external libraries are baselines, never mandatory core dependencies.

### 4.4 Leading hypothesis: one-word occupancy and virtual subregions

For a 4³ block, all 64 child presence bits fit in one `ulong`; a 2D 8² block has the same property. The desired hot path is simple zero/full checks, single-bit tests and cheap index arithmetic, with bitwise intersection, population count and trailing-zero count used only when they reduce total work. Do not require a mask comparison or population count where one direct bit check is sufficient. A single word describes one binary predicate, not all possible material, geometry, subdivision or field state. Additional masks must justify their costs.

```csharp
// Valid local cell index: 0..63.
bool empty = occupied == 0;
bool present = ((occupied >> cell) & 1UL) != 0;
ulong candidates = occupied & queryMask;
int count = BitOperations.PopCount(candidates);
```

`PopCount` counts matching cells, not objects; `TrailingZeroCount` enumerates bits in index order, not ray distance order. Guard zero masks and shift bounds (C# masks shift counts). Full presence is not full solidity. Use the same address encoding to derive bounds, centers, neighbors and level sizes; no mandatory position/size stored per node.

With Morton ordering, eight virtual 2³ octants occupy eight contiguous groups of eight bits in a 64-bit block. A block can therefore offer two octree-like levels of classification without storing a second layer of descriptors. Compare direct cell stepping against virtual octant, plane, row and face masks. Derive or precompute masks with a defined bit ordering; verify them exhaustively against independently computed spatial bounds. Axis-packed indexing may be cheaper for some stepping algorithms; Morton is a candidate, not a requirement. Compare actual instructions, table loads and ray work, including setup costs.

### 4.5 Caller-controlled resolution — a foundational contract

The physical hierarchy is a multiresolution representation, not an instruction to always descend to its finest allocated terminal. The caller chooses the logical resolution appropriate to its task. Address resolution, occupancy classification, summary reads, neighborhood/range queries, field sampling and ray traversal must expose resolution controls where applicable. An explicit address already contains a level; a position-based request may supply a resolution policy. Exact geometry queries may instead require refinement until correctness is established.

For an illustrative cubic 4,096 m root with four subdivisions per axis, logical depth 0 is the root itself:

| Logical depth | Cell width | Illustrative use |
|---:|---:|---|
| 0 | 4,096 m | Root summary |
| 1 | 1,024 m | Large environmental regions |
| 2 | 256 m | Regional climate/population |
| 3 | 64 m | Coarse probe placement / ambient summaries |
| 4 | 16 m | Intermediate probe placement / field summaries |
| 5 | 4 m | Local environmental sampling |
| 6 | 1 m | Building or local occupancy |
| 7 | 0.25 m | Fine spatial queries |
| 8 | 0.0625 m | Detailed occupancy |

These are examples, not a fixed root or application-specific depth assignment. The mapping from depth to physical size must come from the configured subdivision schedule. Distinguish **logical level** from physical storage node/virtual octant level: packed or compressed implementations may cross multiple logical levels in one step. In 2D, anisotropic or mixed branching layouts, report per-axis extents and define the size criterion explicitly.

| Resolution policy | Required behavior |
|---|---|
| Exact logical level | Resolve the requested cell or regional statistic at that level; no implicit change of its footprint. |
| Maximum depth | Do not descend past the specified logical level in the constrained traversal; return a proven result or an explicit approximate/unresolved result. |
| Minimum depth | Require at least the specified logical resolution, unless a uniform/analytic representation proves an equivalent result without physical descent. |
| Physical cell dimensions | Convert the requested world-unit scale to supported logical levels using an explicit rounding policy (no coarser, no finer, or nearest). |
| Exact geometry | Establish the requested exact hit/miss or candidate contract; may refine or use local geometry acceleration independently of sample spacing. |
| Adaptive / error tolerance | Refine according to a stated field- or query-specific error metric; indicate when the tolerance cannot be established. |
| Work budget | Limit actual node visits, primitive tests, or other declared work units; return a bounded partial/unresolved result or continuation rather than silently truncating. |

Exact logical level means exact **resolution**, not exact pointwise physical truth. An average, an occupancy bound and a center sample are different quantities. A maximum-depth limit is not an error guarantee; a physical cell size is not a geometry intersection tolerance. Define precedence or reject incompatible combinations (for example exact nearest-hit plus a depth cap that prevents proving it). A cap on traversal must not be bypassed by an unbounded recursive on-demand aggregation; any additional fine-data work required for summary synthesis must be explicitly permitted, measured and budgeted. Prefer prepublished summaries for coarse fast paths, while benchmarking on-demand summaries separately.

Missing physical nodes do not make a requested logical level unavailable: uniform terminals can be projected to finer logical cells without allocating descendants; implicit defaults, analytic fields and procedural providers can resolve their supported queries directly. A stored aggregate can serve a coarse request even when finer geometry exists. A provider that cannot establish the requested resolution or statistic must report the available resolution or unresolved coverage, not invent fine detail. Queries must not mutate or materialize topology solely to satisfy a finer read.

Expose requested and resolved logical level/footprint, source or summary mode, quality/status and error bounds where meaningful. Physical storage depth and traversal work may be recorded separately for diagnostics. Keep hot exact paths lightweight; use compact statuses and optional diagnostic metadata rather than a mandatory large result packet. Independent consumers can request different levels from the same published world snapshot without changing one another's fidelity.

At fanout 64, one, two and three additional uniform subdivision levels represent 64, 4,096 and 262,144 potential descendants per region. Coarse region processing can avoid inspecting these descendants when a suitable summary exists. This is a geometric scaling observation, not a prediction of ray speedup or actual allocated work.

## 5. Storage experiments — ECS-inspired, not ECS-dependent

### 5.1 Spatial components and virtual defaults

A traditional ECS manages explicitly created entities. Spatial addresses already have deterministic identity and existence, so creating an entity for every cell is not inherently useful. Borrow typed component pools, SoA, bitsets, allocation-free hot paths, batch iteration and access scheduling, while avoiding mandatory entity IDs, archetype migration and per-cell object headers.

A field may resolve from an immutable global default, an inherited uniform region, a material table, a procedural provider, a sampled texture, a stored override or an explicit cache. An unallocated cell must not automatically mean air. Distinguish:

- Known implicit/default or uniform values (including air and solid rock).
- Procedural values resolvable without storage.
- Explicit values, including explicit air carved out of solid rock.
- Unloaded/nonresident data and genuinely unknown regions.

Define per-query missing-data policies: collision/visibility must be conservative or return an explicit unresolved result; they must never silently interpret nonresident terrain as empty. Material defaults and environmental defaults remain independent. An air cell can be illuminated, hot, windy or occupied by an actor.

Distinguish **uniform/inherited values** from summaries such as mean, min/max, variance, occupancy count and conservative bounds. A parent average is not a valid child default by itself.

### 5.2 Candidate component storage

| Mode | Example (64 cells, 4-byte values) | When useful |
|---|---:|---|
| Implicit | 0 B cell payload | Default or reconstructable field |
| Uniform | 4 B | Entire block shares one value |
| Sparse | 8 B mask + 4 B per explicit value | Few exceptions |
| Palette | Palette + packed indices | Limited distinct values |
| Dense | 256 B | Frequently accessed or highly varying data |
| Subdivided | Child descriptors + child payload | Fine spatial detail only where needed |

All figures exclude descriptors, indices, alignment, capacity slack and allocation overhead. Support only those modes that benchmarks justify. An independent per-field mask plus rank (`PopCount(mask & (bit - 1))`) can map a child index into a packed array; validate index bounds before shifting. Insertion/removal may require relocation or shifting; compare dense local slots, size-class slabs, paged sparse sets and compact arrays. Use hysteresis and background-free/budgeted compaction within explicit update phases to avoid storage-mode thrashing.

For hot fields, compare one compact AoS packet, SoA arrays, block-local SoA and independent sparse component pools. The public logical sample packet may assemble properties without any corresponding stored aggregate. A caller requesting only light should not have to resolve sound, heat and humidity.

Example hypothesis for a 64-child block (not an ABI):

```csharp
struct SpatialBlock64
{
    public ulong OccupiedMask;
    public ulong SubdividedMask;
    public uint ChildBase;
    public uint PayloadDescriptor;
}
```

A straightforward layout is 24 bytes; verify actual layout and allocation. One such descriptor per fully utilized 64-cell group is 0.375 bytes per potential child slot, before upper hierarchy, storage slack, payload and indexes. The worst case is very different: a sparse branch with one live child may spend the whole descriptor on one child. Define exact meaning of `OccupiedMask` (presence, not necessarily full solidity); derive separate full/partial/unknown classifications and channel masks as needed. `ChildBase` assumes a specified child mapping policy; do not pretend it handles arbitrary sparse mutation without costs.

### 5.3 Parent-grouped SoA and terminal-owned authoritative data

The leading memory-layout hypothesis is that the **parent is a locality boundary for its children**, not an owner of duplicate authoritative child state. Store sibling masks and descriptors in contiguous ranges within typed pools, preferably separated by depth where useful. Parent traversal retains its mask, child range and ray state while visiting children; it need not follow a collection of independently allocated objects. Geometry and environmental payload remain out of the hot traversal arrays.

```text
Depth 0:   root aggregate / child range
                    |
Depth 1:   [sibling mask 0 ... sibling mask N-1]   contiguous
           [child base  0 ... child base  N-1]   separate pool
                    |
Depth 2+:  more sibling ranges or terminal descriptors
                    |
Terminal:  authoritative occupancy, material, geometry, optional data
```

A parent exposes read-only views over the backing arrays rather than assembling a copied record for each child. For example, in an illustrative C# implementation:

```csharp
ReadOnlySpan<ulong> masks = occupancyMasks.AsSpan(start, count);
ReadOnlySpan<ulong> subdivisions = subdivisionMasks.AsSpan(start, count);
ReadOnlySpan<uint> offsets = childBaseIndices.AsSpan(start, count);
```

A `readonly ref struct` may carry those spans plus layout information. Span creation does not copy payload or allocate a managed object. A span is only a view: it does not aggregate its elements, make the backing memory immutable, pin ownership or guarantee a stable snapshot. Obtain it from a valid read phase or explicit read lease; forbid relocation, reclamation and conflicting writes while readers hold it. Do not expose backing arrays for mutation or retain spans across unsupported lifetime boundaries. The parent range is a physical storage locator, not the spatial identity of the children.

Two indexing strategies must be compared:

- Dense sibling slots: child index = `base + localCell`; fixed capacity and direct addressing favor frequent edits.
- Packed siblings: one `ChildPresenceMask` identifies physically stored descendants. If the bit exists, rank via `PopCount(mask & (bit - 1))` gives the offset in the sibling range. Empty/default and terminal regions need not reserve a descendant entry. The mask must be the physical child-presence predicate, not merely occupancy. Insert/remove and relocation costs must be counted.

Compare fixed-capacity, packed and pooled 4/8/16/32/64 capacity classes; defer or budget compaction. Test global SoA, depth-separated SoA, parent-grouped SoA, compact AoS and cache-aligned AoSoA. SoA is not automatically optimal for scalar traversal that needs both a mask and an offset; measure cache lines actually fetched. Morton sibling ordering, alignment and prefetch are experimental variables. Avoid allocating a separate managed array or object per parent.

#### Bottom-up ownership and derived summaries

Authoritative stored cell payload belongs to terminal regions/blocks; a terminal can exist at any depth (including a uniform tile), not just the finest possible cell. Exact object records may also live in a separate authoritative object/geometry pool, referenced by terminal membership or an explicitly defined ancestor-owned large-object index. If objects are indexed above leaves, their contributions must participate in the corresponding summaries and exact query path; a descendant-only summary must never omit them. Independent procedural and sampled fields remain authoritative in their own providers. A coarse uniform field tile is authoritative for its field, not an inferred average; fields may have independent terminal resolutions.

Nonterminal occupancy and field summaries are derived, read-only to consumers. No independent mutable parent copy of a leaf property. A parent may cache derived masks or expose a view over immediate children. The hot ray path should test a stored summary before loading child spans if that is faster; on-demand reductions are a competing implementation, not a requirement to scan every sibling on every ray. Nonterminal metadata such as child links and revision counters is maintained by the index, not supplied as independent world state.

| Summary | Safe aggregation rule / qualification |
|---|---|
| Any relevant occupancy | OR of child presence (and any local contributions) |
| Fully solid | All covered subregions proven fully solid under the selected channel |
| Unknown/nonresident | Preserve unknown coverage; never classify it as empty by omission |
| Category presence | OR; conjunction of independent masks is a conservative candidate, not proof of a matching object |
| Object count | Sum only for disjoint ownership; overlapping memberships require separate unique-count semantics |
| Min/max intensity or density | Min/max over defined coverage and defaults |
| Mean/variance | Volume-weighted sufficient statistics at mixed resolution; never treat mean as uniform |
| Uniform material/field | Prove equality across children including implicit coverage |
| Boundary/connectivity | Conservative directional classification; face averages alone cannot prove connected passage |

Illustrative occupancy-summary encoding:

```csharp
struct OccupancySummary64
{
    public ulong AnyOccupied;
    public ulong FullySolid;
}
```

Each bit refers to the same child volume in both masks. `FullySolid` is a subset of `AnyOccupied` for that predicate. Empty, full and mixed classifications only apply to known coverage; unknown needs an explicit state or mask. A third physical child-presence mask may be necessary; avoid assuming mixed occupancy and allocated descendants are identical. Evaluate a single-mask specialization for binary leaf data and optional summaries for richer contracts. A full node permits a coarse exact answer only for voxel-solid semantics or an independently proven equivalent geometric result; never invent triangle normals or material intersections from occupancy alone.

Compare the following layout/summary candidates under identical topology and semantics (orthogonal to T0–T8):

| ID | Layout / summary strategy |
|---|---|
| L0 | Compact independently indexed AoS nodes, reference cached summaries |
| L1 | Global SoA with the same indexing/summary semantics as L0 |
| L2 | Parent-grouped dense sibling SoA (and depth-separated variant) |
| L3 | Parent-grouped packed sibling SoA, rank mapping |
| L4 | Parent-grouped AoSoA / aligned or capacity-class blocks |
| A0 | On-demand reductions from immediate children, recursively only as required |
| A1 | Eager bottom-up cached derived summaries |
| A2 | Dirty/lazy cached summaries, with queries forced to resolve stale state or use a conservative result |
| A3 | Deduplicated batched bottom-up reductions with stable publication |

Do not implement the full cross-product initially. Isolate the effects of fanout, layout, sibling capacity, bit ordering and aggregate policy. The first comparable 64-tree implementation should be simple, then promote the parent-grouped and derived-summary variants in the same harness.

#### Memory arithmetic and cache expectations

A parent with 64 explicitly stored child masks describes 4,096 grandchild occupancy bits using 512 B of child mask payload, or 520 B including its own mask. With 64-byte aligned cache lines, eight masks fit in one line and all 64 occupy eight lines. Packed groups of 1/4/8/16/32/64 masks require 8/32/64/128/256/512 B respectively, excluding every other field and allocation overhead. Traversal need not load every line, but sibling locality depends on direction, packing and access patterns. Alignment is not guaranteed by an ordinary managed array.

One bit per represented finest-level slot is 125 KB per million slots, 12.5 MB per 100M, and 125 MB per billion (decimal units). This is ideal leaf occupancy payload only; higher-level masks, offsets, unknown/full flags, empty slots, slack, object membership and payload are extra. A 16-byte hot descriptor (`ulong Mask`, `uint ChildBase`, `uint Flags`) is an illustrative minimal specialization; a richer contract may need more fields. Measure actual layout and footprint rather than requiring a 16-byte ABI or assuming one word can encode all states.

### 5.4 Memory targets and accounting

| Explicit payload per cell | 1M | 10M | 100M |
|---|---:|---:|---:|
| 1 B | 1 MB | 10 MB | 100 MB |
| 4 B | 4 MB | 40 MB | 400 MB |
| 8 B | 8 MB | 80 MB | 800 MB |
| 16 B | 16 MB | 160 MB | 1.6 GB |
| 32 B | 32 MB | 320 MB | 3.2 GB |

These are decimal payload-only calculations, not total engine footprints. Track logical cells, allocated blocks, explicit values, occupancy density, live/capacity bytes by pool, hierarchy overhead, object membership, cached data, temporary memory, native/managed allocations, process RSS/peak working set and bytes reclaimed. Measure sparse cases where fixed descriptors dominate. Compare Minecraft-like paletted 16³ sections as a storage baseline, not a claim about the memory of the whole Minecraft game.

Do not allocate hundreds of millions of cell objects just to demonstrate addressability. Test address range separately from resident scale; run 100M+ explicit values only with preflight memory checks and a configurable hard budget. Report skipped or capped runs, not extrapolated successes.

## 6. Objects, geometry and material boundaries

A spatial object is not a spatial cell. Give each object stable identity, authoritative position, bounds and relevant channel/category flags. Test point membership, overlapping AABBs, extended objects and objects larger than leaf cells. Compare multi-cell insertion with hierarchical placement or loose bounds. Any query must account for objects crossing cell boundaries; deduplicate candidates and preserve nearest-hit correctness.

Track object membership separately from full-solid occupancy. A wall can be voxelized, represented as a face boundary, or stored as exact geometry with conservative occupancy as a broad phase. Static structures, dynamic bodies, particles and probes may use different backing indexes and update schedules.

Use a shared material library with separate properties for movement blocking, optical transmission/absorption/reflection, acoustic transmission/reflection/absorption (potentially frequency-dependent), fluid permeability and thermal conductivity. Do not equate opacity with absorption. A white wall may transmit no light while reflecting much of it. Thin walls and doors may occupy directional cell faces (six binary face bits in 3D for a single channel) rather than whole cells. Boundary ownership must be canonical or consistently mirrored; removing one contributor must not erase another contributor's blockage.

For a coarse region classify relevant channels conservatively: fully open, fully blocked, mixed, unknown or uniform material. A wall that occupies part of a parent node cannot make that entire region either fully open or fully solid. Coarse approximations need explicit error bounds or refinement; full-solid masks can terminate appropriate rays, mixed masks cannot.

Provide building/snap queries using the same lattice: quantized placement, bounds and face checks, exact intersection fallback, neighbor enumeration, rotated objects and cross-chunk structures. A door opening is a semantic edit that updates relevant boundaries and revisions; dependent systems consume changes rather than rediscovering geometry. Room/connectivity derivation is a later experiment, with explicit split/merge handling and partial boundaries.

## 7. Ray traversal, intersections and collision

### 7.1 Core ray contract

Ray traversal must be designed with the topology, not added after the topology is selected. Provide separate semantics for point/volume queries, candidate enumeration, any-hit occlusion, closest-hit geometry, all-hit/ordered segments and integrated transmission. Do not force all of these through the most expensive general-purpose query.

A ray contains origin, direction and a bounded parameter interval; specify whether direction is normalized and whether `t` is distance or an arbitrary parameter. Define start-inside, origin-on-boundary, zero-length and zero-axis cases, grazing edges/corners, finite/nonfinite input validation, ties, self-hit exclusion, maximum distance and unknown-space behavior. Return explicit statuses for invalid input, miss, hit, unresolved and capacity-limited output where applicable. A nearest-hit result may contain object ID, material, hit position, normal and distance; a broad-phase result must not masquerade as a precise geometry hit.

Resolution-limited rays are an explicit contract, not a replacement for exact rays. At the requested cutoff, known empty space can be skipped, and proven full solid volumes can establish an occupancy hit under the declared channel. Mixed or unknown coverage cannot establish an exact miss or nearest surface. Return unresolved (or a conservative candidate/blocking classification if that is the requested policy), with the relevant interval where useful. Approximate transmission or illumination may use a documented directional summary with an error/quality policy. Never label a coarse occupancy boundary as an exact mesh intersection. Exact nearest-hit queries must account for unresolved earlier intervals before declaring a later hit definitive.

For a light probe, probe placement depth, field sample footprint, maximum ray traversal depth and precise surface-intersection policy are independent. A coarse probe can cast exact geometry rays; a fine probe may deliberately use a budgeted approximation. Compare both. Use world-unit distance/tolerance separately from cell size and depth. For strict collision queries, preserve conservative broad-phase coverage and require exact narrow-phase results when the caller requests them.

### 7.2 Competing traversal algorithms

| ID | Technique | Evaluation |
|---|---|---|
| R0 | Brute-force ray vs primitive/voxel intersection | Independent reference for small scenes |
| R1 | Flat grid DDA (Amanatides–Woo style) | Simple incremental traversal, setup and step costs |
| R2 | Recursive octree traversal / sorted child AABB intersections | Readable tree reference and baseline |
| R3 | Iterative pooled octree, explicit stack and parametric stepping | Remove recursion and pointer-heavy layout costs |
| R4 | Hierarchical DDA / multilevel empty-space skipping | Skip known empty uniform cells at their largest safe level |
| R5 | Wide-tree traversal, child bitmasks and local DDA | Compare 64-, 512- and 4,096-way nodes |
| R6 | BVH traversal with exact primitive/triangle tests | Independent geometry acceleration baseline |
| R7 | Grid/tree broad phase plus local BVHs or primitive lists | Hybrid arbitrary-geometry world |
| R8 | Coherent packets, SIMD, parallel batches, optional GPU | Throughput after scalar correctness and baseline evidence |

For hierarchical traversal: intersect the root/chunk bounds, find the containing cell, consult channel-specific classification, advance to the appropriate exit boundary for empty cells, descend for mixed regions, run exact tests for candidate geometry, and ascend when leaving the current region. Advance monotonically in ray parameter; define robust boundary tie handling without introducing epsilon gaps that miss thin obstacles. Order traversal front-to-back or use conservative lower bounds for pruning nearest-hit searches. Avoid per-ray managed allocations and unbounded recursion on hot paths; compare stack and stackless options only after parity.

A 64-way mask makes an individual child presence check cheap, but it does not automatically identify the next child along a ray. Compare local DDA, precomputed patterns for restricted ray sets, vectorized slab tests and other justified strategies. Count actual node loads, mask tests, cell steps, skipped distance and primitive intersections; fewer logical levels need not mean fewer cache misses.

### 7.3 Bit-centric traversal laboratory

This is a central research track, not a late optimization. Determine the cost of a register-resident occupancy test, then add traversal state, dependent loads, hierarchy transitions, exact geometry and mutation one layer at a time. Compare both single-ray latency and throughput. For a straight segment through a regular 4³ block, at most ten distinct cell interiors are crossed (one starting cell plus up to three internal plane crossings per axis), ignoring zero-measure contacts; boundary/corner/supercover semantics require their own tests. Hence a local DDA may be cheaper than producing an entire mask or scanning 64 cells.

| ID | Local 64-way strategy | Core question |
|---|---|---|
| B0 | Register-resident bit tests, zero/full checks, rank and enumeration microbenchmarks | What is the primitive floor, independent of traversal? |
| B1 | Local incremental DDA with one occupancy word retained in a local variable | How much does stepping cost with no further node loads? |
| B2 | Virtual octant and other subregion skipping from the same word | Is additional mask arithmetic cheaper than cell steps? |
| B3 | Generate exact or conservative ray candidate mask, then intersect with occupancy | Does building the mask pay for itself? |
| B4 | Precomputed direction/entry masks or lookup tables | Do table size, quantization, false positives and loads offset the benefit? |
| B5 | Sibling-local traversal with retained parent state/ancestor stack | How much does contiguous storage reduce dependent loads and repeated lookup? |
| B6 | Direct versus packed-rank indexing and selective prefetch | Which representation survives sparse/dense working sets? |
| B7 | Coherent batches, SIMD, parallel workers; later GPU | How much additional throughput remains after scheduling and batching costs? |

An example rejection test is `if ((occupied & rayMask) == 0) ...`; this is safe only if the mask covers every cell that could intersect under the requested contract. A nonzero result from a conservative mask is a candidate, not necessarily a hit. An exact voxel mask can establish boolean voxel occupancy, subject to unknown-space handling; arbitrary geometry still requires exact intersection. For nearest hit, order by ray parameter or prove lower bounds, not by numerical bit index. For transmission or all-hit, preserve ordered path segments and material/length semantics. Approximate direction lookup must be conservative for exact queries or explicitly labeled as a quality-limited demonstration.

Benchmark scalar vs mask generation on short, long, axis-aligned, diagonal, grazing and random directions. Measure root entry/setup, per-block stepping, cross-sibling and cross-parent transitions, stack/ancestor reuse, rank lookup, leaf/material fetch and exact intersection separately and end-to-end. Compare isolated warm words with cache-resident blocks, large randomized working sets and real scenes. Do not infer ray throughput from the bit-operation microbenchmark. Inspect optimized JIT/native code where helpful, verifying that a desired bit operation actually maps to the expected instructions on the chosen architecture; record hardware and feature availability.

### 7.4 Channel-specific traversal and materials

A light ray, acoustic ray, line-of-sight ray and physics ray can share traversal mechanics while differing in their blocking rules. For example, a glass wall may stop a movement ray, transmit most light and attenuate some sound. Use conservative per-channel summaries to skip irrelevant subtrees and retrieve material details only at relevant intersections. Distinguish solid surfaces, thin interfaces and volumetric media. Transmission through a medium may depend on path length; multiplying a fixed per-cell attenuation at every resolution is not resolution invariant.

Test binary any-hit, closest opaque hit, material-filtered hit, ordered intersections, and an illustrative transmittance integral. Reflection, refraction, diffraction and scattering belong to consumers or specialized optional modules. A generic occupancy ray is not a substitute for triangle-accurate ray tracing.

### 7.5 Collision and spatial queries

Implement cell lookup, bounding box/radius query, object bounds query, neighbor enumeration, occupancy masks, exact distance filtering and swept AABB/sphere tests. Compare candidate generation with a dynamic AABB tree and flat chunk/grid indexing. Report false-positive candidate rates, duplicate suppression and exact-test cost. Sweeps must conservatively cover the whole swept volume, not just final position or a center ray. Continuous collision detection, contacts and rigid-body response are later consumers, not claims of a fully implemented physics engine.

### 7.6 Batch and cache experiments

Evaluate single-ray latency, small batches and large batches independently. Test coherent rays (camera/probe bundles) and incoherent rays (randomized directions), both warm and cold caches. Experiment with structure-of-arrays ray input, precomputed reciprocal direction, SIMD, task partitioning, sorting rays by origin/direction and bounded caller-owned result buffers. Include batching/sorting costs and report amortized throughput separately from individual latency.

Cached paths may retain traversed region revisions and relevant object/material/transform state, including regions that were empty. A new wall in previously empty space must invalidate a cached path. Source/listener movement and geometry changes can invalidate different portions of a path, but reuse a prefix only if its geometry, origin, direction and dependencies still hold. Compare conservative coarse invalidation with more precise dependency tracking; measure cache memory, validation cost and hit rate alongside avoided rays. Use bounded cache lifetimes and revision-wrap-safe identity or epoch semantics.

CPU traversal is the first target. Later compare compact GPU snapshots and hardware-native acceleration structures (e.g. mesh BLAS/TLAS) where available. Include transfer, build/refit, synchronization, dispatch and readback costs, and distinguish resident GPU rendering from CPU gameplay queries.

## 8. Spatial fields and sampling

### 8.1 Space as an implicit point lattice and a volume hierarchy

A cell has a derived center and bounds. The center is a possible sample point, not a permanently allocated probe; arbitrary positions can also be sampled using appropriate interpolation. This is point-cloud-like in use but differs from an unstructured point cloud: the lattice positions and relationships are implicit.

Each field owns its representation and resolution. The topology may be subdivided for collision while lighting remains uniform, or lighting may be refined in empty air without any object present. Do not force all fields to share the exact allocated branch structure. They share coordinates and addressing; allow separate sparse hierarchies or block pools when this is cheaper.

| Provider | Examples | Storage / update behavior |
|---|---|---|
| Implicit/default | Air material, zero local emission | No per-cell payload |
| Uniform/inherited | Solid rock, constant regional ambient | One value per represented region |
| Procedural | Terrain height/density, biome | Seed, parameters, deterministic evaluation |
| Sampled external field | Weather, clouds, wind, climate, currents | Independent texture/lattice or analytic function |
| Explicit override | Construction, excavation, deposits | Sparse or dense local payload |
| Simulated field | Local heat, colored light, simplified fluids | Dirty/active blocks at independent cadence |
| Derived | Shelter, sky visibility, effective temperature | Composed from relevant providers and geometry |
| Cached | Expensive repeated field queries or probes | Bounded optional storage with dependency revisions |

Use explicit per-field composition rules (priority override, additive contribution, multiplicative attenuation or other well-defined function), units, interpolation, coordinate transforms and time semantics. Material overrides and climate samples must not accidentally overwrite one another. Point sampling is distinct from volume averaging; a coarse node can request prefiltered/mipmapped regional values or conservative bounds instead of using its center sample as an exact summary.

#### Resolution-aware sampling

Provide separate point, region/statistical and interpolated sampling modes. For the same position, `Sample<Light>(..., depth: 3)` and `Sample<Light>(..., depth: 4)` may select different support volumes, filtering and summaries; specify which mode is in effect rather than assuming that requesting a different depth changes an exact point value. Independent texture providers may choose a corresponding mip level or area filter; report its actual footprint, handle unavailable levels explicitly, and avoid claiming that an average is an exact point value. Coarse summaries must include implicit coverage and correct volume weighting. Keep source resolution, requested sample footprint, cache/probe spacing, output interpolation and transport/traversal depth distinct. Cache keys include the relevant resolution, sampling mode, provider/time revision and query semantics; a coarse cached value must not satisfy a finer or exact request unless equivalence is proven.

### 8.2 Weather demonstrator — independent sampled texture

Generate a deterministic 2D horizontal map with cloud density, humidity, temperature anomaly and optionally pressure. A separate vector field can supply wind. Use world XZ for a Y-up test world, or explicitly transform to map XY. Advect/scroll the field by an offset derived from simulation time; allow multiple scales and evolving layers as separate experiments. A 1024 × 1024 RGBA8 texture contains 4 MiB of texel data, before mipmaps and other metadata. Scrolling a fixed map requires changing an offset, not touching every spatial cell; evolving or resampling the field has its own measurable cost.

Demonstrate point samples, coarse regional samples, cloud shadows and temperature variation. Derive shelter from geometry and sample altitude separately. No requirement to simulate global weather by propagating through the occupancy tree. Use a shared time/revision snapshot so batched consumers see consistent weather. Cache selectively; changing a global weather offset must not dirty every occupancy block.

### 8.3 Minecraft-like hierarchical light experiment

Start with a reproducible scalar, integer-level six-neighbor propagation reference. Extend to RGB and material transmission only after correct insertion/removal and obstruction behavior. Compare a uniform fine grid, active-frontier queues, block-local bitsets/bitplanes and hierarchical propagation with adaptive resolution.

Use coarse uniform storage for nearly equal illumination; refine around emitters, colored gradients, walls and shadow edges. Track min/max/variance or explicit error bounds to decide when coarsening is acceptable. Separate exact uniform representation from approximate summaries. For coarse/fine exchange, test face-aware transfer and distance-aware attenuation; a cell-size change must not artificially increase or decrease propagation range. Distinguish max-based game lighting from additive radiance; do not count inherited or aggregated light twice. Track emission, transport and resulting values separately when needed.

A wall should stop direct propagation through its blocked faces; a door opening should permit it. Light may still travel through valid paths around the obstacle. A simple average across a wall is not a safe coarse approximation. Deleting a light or placing an opaque wall must correctly remove stale contributions, not just add new ones. Establish recomputation and convergence references. RGB voxel propagation is an experimental game-lighting model, not physically accurate global illumination.

### 8.4 Light probes and acoustic demonstrations

Activate probes at selected lattice points, adapt spacing to geometry and variation, trace directional batches, store compact irradiance/visibility or directional samples, and interpolate with obstruction awareness. Compare fixed spacing with adaptive spacing and track leakage, visual error, memory, update latency and rays per probe. Demonstrate changing a door, light source and moving object; compare with a dense reference or offline ray-based reference on small scenes. DDGI-style methods are useful research references, not a commitment to implementing an entire renderer.

Probe experiment: independently sweep probe placement at logical depths 3, 4 and 6 (or equivalent physical spacings across backends), sample footprint and ray depth cap. Compare exact rays from coarse probes, coarse rays from fine probes and adaptive/error-limited rays. Record actual geometry work, leakage, visibility errors, irradiance error and total probe update cost. Allow a viewer to change these controls without changing the authoritative world or globally refining its topology.

For acoustics, start with direct source-to-listener obstruction and transmission. Add a controlled reflected-path experiment using known primitives and material coefficients; derive relative delay from path length and speed of sound. Visualize candidate paths, energy/attenuation and cache invalidation. Compare voxel-only traversal with exact primitive/BVH-backed traversal, and compare fresh rays with validated cached paths. Sound diffraction, frequency-dependent absorption and full wave behavior are later specialized research. Do not claim a physically complete acoustic solver from straight-ray tests. Optional audible demonstration should follow, not replace, quantified geometric/transport validation.

### 8.5 Other field experiments (deferred)

Local thermal diffusion with insulation, airflow/shelter, liquids, density, pressure, faction influence and magic/elemental concentrations may use the same address and boundary conventions. Each chooses its own update equations, conservation rules, timestep and refinement policy. No need to attach all these components to every node. Add a field only when it demonstrates a useful new capability or exposes a substrate limitation.

## 9. Execution, mutation and lifetime model

Begin with a deterministic serial implementation. Then test staged mutation batches followed by a stable query phase, immutable snapshots or double-buffered views where necessary, and partitioned writer ownership. Do not introduce a general-purpose scheduler or lock-free structure before establishing measured need. Design the query API to support read-only parallel access from the beginning, with explicit lifetime contracts.

For a moving object compare old/new memberships and update only changed cells; transform changes inside a cell still matter for exact geometry, ray caches and replication. Parent presence bits may stay set if another matching object remains. Use counts or equivalent exact membership state to clear the last contributor. Bulk edits, pruning and compaction must preserve stable external identities, or explicitly invalidate/rebuild transient handles. Guard allocation growth and report rejected mutations without partially committing data.

For the bottom-up variant, begin with a deterministic write transaction: apply terminal edits, mark dirty sibling groups, recompute immediate parent summaries, process affected higher levels in bottom-up order, and publish a consistent read view. Deduplicate dirty parents per batch. Propagate each summary only until its aggregate ceases changing; inserting a cell inside an already mixed region may stop occupancy-summary updates early. This early exit is valid **only for that aggregate**: geometry/transform revisions, counts, other channel summaries, and cached-ray invalidation must still advance where required. Removing the last contributor, changing a full region to mixed and splitting/collapsing uniform tiles must restore exact summaries, including inherited/unknown coverage. Compare incremental updates against full rebuilds from authoritative terminal data. Keep in-place edits, batched publication, copy-on-write and snapshot costs visible; neither a span nor a read-only property is a synchronization mechanism. Do not force full-world copies for every local edit.

Track distinct revisions for topology/membership, geometry/transform, material/boundary and field data as justified. Provide coalesced spatial change journals or dirty-block sets rather than requiring a giant event sink. Consumers may advance at independent cadences; define bounded journal retention and a full-resync path for lagging consumers. Track dependency regions including previously empty cells. Avoid global invalidation where a local update suffices; measure revision propagation overhead, especially when root-level summaries change frequently.

Parallel field processing may exchange halo/boundary data and use staged or double-buffered steps. Define determinism requirements (bitwise equality for discrete topology and integer fields; documented tolerances/order for floating-point solvers). Test race conditions, false sharing, cross-partition changes, bounded work queues, backpressure, cancellation and shutdown. Keep diagnostic tracing off the hot path unless explicitly enabled.

## 10. Proposed API surface (illustrative, not frozen)

```text
Address.Resolve(position, level)
Address.Bounds(address) / Center(address) / Parent(address)
Address.Neighbor(address, direction)

Spatial.GetCell(address, channel)
Spatial.GetCell(position, channel, resolution)
Spatial.QueryBounds(bounds, filter, resolution, output)
Spatial.QueryRadius(position, radius, filter, resolution, output)
Spatial.TraceAny(ray, filter, resolution)
Spatial.TraceClosest(ray, filter, resolution)
Spatial.TraceSegments(ray, filter, resolution, output)
Spatial.TraceBatch(rays, filter, resolution, results)
Spatial.TraceTransmission(ray, channel, resolution)
Spatial.Sweep(shape, displacement, filter, resolution, output)

Spatial.ApplyEdits(edits)
Spatial.GetRevision(region, channel)
Spatial.ReadChanges(cursor, output)
// Internal/diagnostic API within an explicit read lifetime:
Spatial.ReadSiblingGroup(parent, readView) // readonly mask/descriptor spans
Spatial.ReadSummary(region, readView)      // derived, not writable

Field.Sample<T>(position, time, resolution, sampleMode)
Field.SampleRegion<T>(bounds, mode, time, resolution)
Field.SetOverride<T>(address, value)
Field.RemoveOverride<T>(address)
```

Illustrative policy calls (names are not a frozen ABI):

```text
Field.Sample<Light>(position, time, ExactLevel(3), RegionMean)
Field.Sample<Light>(position, time, ExactLevel(4), RegionMean)
Field.Sample<Temperature>(position, time, CellWidth(16m, NoCoarser), RegionMean)
Spatial.TraceAny(ray, LightOccluders, MaxDepth(4))
Spatial.TraceClosest(ray, CollisionGeometry, ExactGeometry)
Spatial.TraceTransmission(ray, LightChannel, Adaptive(errorTolerance, workBudget))
```

An exact geometry result, conservative candidate, approximate estimate, unresolved interval and capacity-limited partial output must remain distinguishable. Resolution policies can be represented as small value types or specialized overloads; defaults are explicit in the contract and exact queries must not silently become approximate. See §4.5 and §7.1 for constraints.

Use typed units, explicit query filters, read/write views and caller-owned buffers where appropriate. Returning `capacity exceeded` or continuation is preferable to silently truncating results. Direct component-specific access may be faster than a general field dispatcher. Keep implementation-specific node layouts private; use common interfaces for fair tests but allow direct optimized paths when benchmarking overhead. Avoid prematurely freezing an ABI or serial format.

## 11. Repository and tooling layout

Suggested layout, subject to kickoff decisions:

```text
SpatialLab/
  README.md
  Docs/
    PROPOSAL.md
    CONTRACTS.md
    EXPERIMENT_MATRIX.md
    DECISIONS/
    CHECKPOINTS/
  src/
    Spatial.Contracts/       # minimal shared types and semantics
    Spatial.Reference/       # independent simple oracles
    Spatial.Indexes/         # interchangeable candidate structures
    Spatial.Traversal/       # algorithms where reusable
    Spatial.Fields/          # optional providers and experiments
  tests/
    Spatial.Correctness/
    Spatial.PropertyTests/
    Spatial.Stress/
  benchmarks/
    Spatial.Benchmarks/
    Scenes/                 # seeded fixtures and manifests
    Baselines/              # versioned summary reports
  tools/
    Spatial.Viewer/          # independent interactive frontend
    Spatial.Report/          # JSON/CSV to human-readable reports
  artifacts/                # generated runs; large outputs ignored
  scripts/                  # build, test, benchmark, reproduce
```

Keep the reference independent enough to catch optimized-path errors. Split projects only when their dependencies justify it; the tree is not a mandatory set of assemblies. A simple headless runner should build, execute tests, generate scenes and produce reports without requiring a graphics device. Pin package/SDK versions and record build/runtime configuration. No generated binary, huge benchmark dump or private machine path should be necessary to reproduce a checked-in fixture.

## 12. Benchmark campaign

### 12.1 Standard scene corpus

All implementations consume identical seeded scene definitions and operation traces. Record a fixture hash, geometry resolution, query distribution, hit rate and expected results. Provide small exhaustive scenes and scalable versions. Do not silently substitute a different representation or quality level to make a candidate faster.

| Scene | Stress characteristic |
|---|---|
| Empty expanse | Implicit defaults, long empty rays, address range |
| Uniform solid mountain | Hierarchical tiles, start-inside rays, excavation overrides |
| Flat terrain / rolling heightfield | Surface-heavy storage and horizontal indexing |
| Scattered wilderness | Sparse objects, long rays, random access |
| Dense checkerboard / noise | Adversarial heterogeneity, worst-case compression |
| City blocks | Mixed density, thin walls, buildings and object queries |
| Multi-storey tower / caves | Vertical layering, cross-level adjacency, 2.5D limitations |
| Room, glass, doors and corridors | Exact boundaries, illumination and acoustic transmission |
| Moving swarm | Membership churn, object transforms and batch updates |
| Large overlapping objects | Duplicate candidates and hierarchy placement |
| Streaming seams | Root/chunk boundaries, loaded/unloaded and negative coordinates |
| Local edits in huge terrain | Mutation, compaction and revision invalidation |
| Weather front | Independent sampling, temporal evolution and cache costs |
| Light/probe laboratory | Colored emitters, shadows, adaptive sampling and removal |

Each fixture should expose ground-truth occupancy, object geometry and material properties where applicable. Include aligned and deliberately misaligned thin geometry, cell-boundary ties, rays from outside the world, short and long queries and static/dynamic mixes. Run voxel-native scenes separately from arbitrary mesh scenes; compare exact triangle queries only with equivalent geometry.

### 12.2 Scale and workload axes

Use staged scale points: 1K, 10K, 100K, 1M, 10M and, where memory permits, 100M+ represented values or objects. Separately demonstrate 1B–1T+ legal implicit addresses without materializing them. Report which count is being scaled. Use occupancy densities such as 0.01%, 0.1%, 1%, 10%, 50% and 100%, plus clustered and randomly scattered distributions. Vary topology depth, finest cell size, branching factor, number of fields and fraction of mutable data.

Measure queries at multiple radii and volumes; rays at multiple distances, hit rates and coherence levels; edits at 0%, 1%, 10% and high churn per batch. Test single-thread and worker counts from one through the practical core count, including mixed read/write phases. Scale progressively and stop cleanly at configured memory/time limits. Avoid a full Cartesian sweep initially: use representative screening runs, then targeted sensitivity studies on promising candidates and adversarial scenes.

### 12.3 Cache and mutation sensitivity matrix

Hold fixture, finest resolution, result contract and query trace constant while comparing branching factor, layout and summary policy. Add a synthetic working-set sweep below/around/above the test machine's L1, L2 and last-level cache capacities and into main memory. Measure actual allocated bytes and effective accessed footprint; logical world size is not equivalent to working-set size. Compare sequential/sibling-local, Morton-local, uniform-random and deliberately adversarial access. Vary ray coherence and hit/skip ratio independently of working-set size. Run naturally warm steady-state workloads separately from explicitly defined cold/evicted or randomized workloads; document the eviction method and limitations. Cache counters may not be available on every machine.

Measure query-only, edit-only, alternating published read/write batches and concurrent snapshot modes (where supported). Include unchanged-summary edits, summary-changing edits, last-child removal, split/merge, frequent topology churn, multiple writes to the same sibling group and edits that invalidate rays without changing occupancy. Compare packed relocation vs capacity slack, dirty groups vs full rebuild, early-stop depth distribution and publication/read-lease overhead. Stress memory growth and relocation while held snapshots remain valid. Report amortized update cost and burst/tail latency, not just fastest steady read rate.

### 12.3a Resolution and quality sensitivity matrix

Hold the world, ray origins/directions, field time and reference result constant while sweeping logical depth (including 3/4/6 where supported), physical cell width, exact/approximate modes, work caps and adaptive error tolerances. For comparisons between different fanouts, compare equivalent **physical footprints** rather than equal numeric depths; report rounding and actual achieved resolutions. Distinguish changing the world representation from changing the query's requested fidelity on the same representation.

Measure point and region samples, occupancy summaries, any/closest-hit rays, transmission, bounds/radius candidates and representative probe updates. Test empty/full/mixed/unknown regions, uniform terminal projection, coarse/fine seams, thin walls and rapidly varying fields. Compare precomputed summary reads, on-demand reductions and exact refinement, including the amortized cost of maintaining summaries. For probes, vary placement density separately from ray depth and sampling footprint. Use a finest-supported or independent analytical/geometry reference; record absolute/relative field error, false occlusion/false visibility, candidate false-positive rate, missed exact hits (must be zero), unresolved fraction, and error distributions. Do not count unresolved rays as successful exact queries. Report throughput, tail latency, visited levels, mask/primitive work, cache footprint, maintenance cost, and total consumer update time alongside quality. Plot Pareto curves of accuracy versus cost; compare at equal contract or equal error/coverage target, not just raw speed.

### 12.4 Operations to measure

| Category | Measurements |
|---|---|
| Addressing | Encode/decode, bounds, parent, same-level neighbors, cross-level lookup |
| Point access | Present/absent/default/uniform/procedural/override reads, hot/cold |
| Occupancy | Set/clear, child mask/rank, volume classification, filled/empty/mixed, virtual octants |
| Sibling layout | Direct/rank lookup, span acquisition, child loads, working-set sweep, relocation |
| Aggregation | On-demand/eager/lazy/batched reduction, dirty groups, early-stop depth, full rebuild, publication |
| Range queries | AABB/radius, semantic filters, counts, output enumeration, candidate quality |
| Ray queries | Setup, any-hit, closest-hit, all-hit, segment/attenuation, coherent and random batches |
| Collisions | Broad-phase candidates, exact tests, sweeps, duplicate rate |
| Mutation | Individual and bulk insert/remove/move, boundary edits, split/merge, refit/rebuild |
| Storage | Allocation, sparse/dense conversions, palette changes, compaction, fragmentation |
| Fields | Sampling, interpolation, mip/region query, propagation, refinement, cache validation |
| Resolution | Requested vs achieved level/footprint, cutoff/refinement work, exact vs approximate/unresolved fractions, quality vs latency and probe spacing vs ray depth |
| Concurrency | Parallel scaling, mixed workloads, publication, synchronization, contention |
| End-to-end | Build, query, mutation and result consumption together; steady-state and burst behavior |

Benchmark equivalent operations, not just inner loops. A cached sample and an uncached expensive query are separate cases; an any-hit ray and a closest-hit ray are different contracts. Measure zero-output and result-heavy queries, and include output capacity and consumption. Prevent dead-code elimination with result checksums outside or minimally within timed regions as appropriate.

### 12.5 Metrics and reporting

Capture wall-clock duration and throughput; mean, median, p95, p99 and maximum latency; sample count and run-to-run variation; managed allocations and GC collections; peak and steady-state memory; live versus reserved bytes by structure; build/refit and update latency; thread count, scaling efficiency and contention. Where hardware counters are available, report cache misses, branch misses and bandwidth with platform/counter caveats. Report node visits, mask tests, primitive tests, skipped distance, field work count and candidate/result count using separate instrumented runs so counters do not contaminate primary timings. Add logical mask loads, child/ancestor lookups, sibling transitions, DDA steps, ray-mask construction cost, virtual-region skips, rank operations, dirty groups, bytes moved, summary updates and propagation-stop depth. Where available, distinguish hardware-measured instructions/cycles, cache misses and memory bandwidth from software counters or inferred traffic; do not label a logical load as an actual DRAM access.

Use warmed Release execution with JIT/tiering documented and separate cold-start measurements. Pin runtime version, CPU/GPU, OS, compiler flags, worker configuration, memory budget, seeds and test parameters. Record power/thermal settings when available. Run multiple independent repetitions, interleave candidates where practical and retain raw samples. Establish a fixed reference host for regression trends while allowing portable correctness tests. Timing comparisons from different machines are not direct speedups.

Every result row should contain at least: run ID, commit, fixture hash, candidate/configuration, semantic mode, resolution policy, requested/achieved logical level or physical footprint, quality/error and unresolved counts where applicable, scale, density, thread count, seed, samples, timing distribution, throughput, allocations, resident/capacity memory, correctness checksum/status and any skipped/error reason. Use versioned JSON/CSV plus generated Markdown/HTML summaries. Compare Pareto fronts for memory, query latency, mutation cost and quality rather than declaring a winner by one number.

### 12.6 Initial performance hypotheses (not acceptance promises)

- One-word occupancy can make individual presence and skip predicates extremely cheap; the key uncertainty is whether this translates into end-to-end throughput once ray arithmetic, cache misses, geometry tests and maintenance are included.
- Parent-grouped sibling storage may reduce dependent loads and improve cache-line utilization; packed SoA may save memory, while AoS/AoSoA or dense slots may win for mixed-field scalar traversal and dynamic mutation.
- Cached bottom-up summaries may outperform on-demand reductions on read-heavy workloads; batched dirty aggregation and early termination may contain update costs. Neither outcome is established.
- A 4³ hierarchy may balance node fanout and cache locality more effectively than an octree or 16³ tree for mixed worlds. Flat grids may win dense local access; BVHs may win exact geometric rays.
- Sparse or uniform field storage should reduce payload for low-density and low-entropy scenes, but dense blocks may win under high churn and random access.
- Warmed core read paths and bounded caller-buffer queries should aim for zero managed allocation. Measure this, not just assert it.
- Independent sampled fields should avoid touching unrelated occupancy records when the weather evolves.
- Hierarchical traversal should measurably reduce empty-space steps in suitable scenes, without compromising hit accuracy.

Illustrative ray-budget targets to motivate experiments:

| Rays per batch | Budget | Required throughput during batch |
|---:|---:|---:|
| 10,000 | 1 ms | 10M rays/s |
| 100,000 | 2 ms | 50M rays/s |
| 1,000,000 | 5 ms | 200M rays/s |

These are arithmetic targets, not achieved rates, CPU cycle estimates or universal requirements. At 100K rays per 60 Hz update the sustained demand is 6M rays/s; finishing each batch in 2 ms requires 50M rays/s during execution. Report hardware, coherence, semantics, scene complexity, number of intersections and concurrency with every throughput figure. Select actual budgets after the baseline campaign, then ratify regression thresholds before subsequent optimizations. A slower, more robust or substantially smaller design may be preferable for some workloads.

## 13. Correctness and assurance gates

Use independent reference implementations, hand-computed analytical scenes, exhaustive small-grid cases and seeded randomized differential tests. A shared helper bug can cause every optimized candidate to agree incorrectly, so critical geometry/addressing assertions must have independent checks.

| Area | Required checks |
|---|---|
| Addressing | Round trips, negative coordinates, parent/child composition, boundaries, overflow and finest precision |
| Topology | No lost or orphaned children, correct summaries, uniform inheritance, split/merge equivalence |
| Bit layouts and sibling ranges | Exhaustive local indices, virtual octant/face masks, rank mapping and zero/full cases; packed relocation, capacity boundaries, stable read views |
| Derived summaries | Compare incremental/lazy/batched summaries against independent full reduction; inherited and unknown coverage, last contributor, full-to-mixed, unchanged-summary revision propagation |
| Mutation | Last contributor removal, repeated edits, object movement, stale handles, failure atomicity |
| Queries | No missed candidates, exact result parity, documented ordering/tie rules, buffer exhaustion |
| Rays | Axis-aligned, diagonal, grazing, start-inside, boundary, thin obstacles, seam, nearest-hit and all-hit parity |
| Resolution | Exact-level footprint, rounding across fanouts, coarse uniform projection without allocation, exact vs approximate distinction, depth/work cap enforcement including on-demand summary work, unknown/mixed cutoff results, nearest-hit unresolved-prefix behavior, independent probe/field/ray settings and resolution-aware cache keys |
| Collision | Large/overlapping objects, moving bounds, swept volume, no missed collision candidates |
| Fields | Inheritance vs average, explicit default override, interpolation, adaptive error, source removal, blocked faces |
| Streaming | Unloaded vs empty, conservative unknown behavior, reload and state continuity |
| Caches | New blockers in empty space, geometry moves within a cell, material edits, revision wrap/epoch changes |
| Parallelism | Serial/parallel parity, cross-partition edits, ownership, publication and bounded queues |
| Longevity | Allocation churn, memory reclamation, repeated build/dispose, fault/cancellation recovery |

Discrete occupancy and exact query sets require exact parity. Floating geometry uses defined absolute/relative tolerances and deterministic tie policy; approximation quality uses explicit metrics against a higher-resolution or analytical reference. Include quality budgets for field refinement before comparing performance. For example, a lighting experiment should report maximum/mean intensity error and false illumination in occluded reference regions, not just FPS.

No performance result is accepted for a candidate with unresolved correctness failures on the measured contract. Keep failing seeds and minimal reproductions as permanent regression fixtures. Run a quick suite on every change and extended seeded, stress and benchmark suites at checkpoints. Record failures, retries and environmental interruptions rather than concealing them.

## 14. Visual laboratory and observable progress

The viewer is an engineering instrument as well as a showcase. It consumes the same scene fixtures and query inputs as the headless runner. It must not become the source of truth or distort official performance measurements. Render snapshots or bounded debug exports; provide toggles for instrumentation and display their overhead separately.

### 14.1 Core viewer capabilities

- Interactive 3D orbit, fly-through and orthographic camera; 2D slices through X/Y/Z; grid depth and LOD selection. Independently control displayed depth, query requested depth or physical footprint, ray cutoff/error/work budget and probe spacing. Show requested vs achieved level, exact/approximate/unresolved result, skipped/refined regions and reference error; display changes without mutating authoritative topology.
- Wireframe cell bounds, implicit versus allocated nodes, uniform tiles, mixed nodes, empty/solid/unknown classification, occupancy by semantic channel and selected object bounds.
- Select a point or cell and inspect address, depth, derived bounds, flags, explicit/inherited/sampled component values, child masks and revision history.
- Place/remove/move walls and objects, edit cell materials, toggle doors and change scene density using deterministic recorded operations.
- Cast a ray from the camera or scripted origin; show traversed nodes, skipped regions, descent/ascent, hit normal, exact candidate tests and material. Pause, single-step and replay the traversal.
- Show a selected 64-bit word as both spatial 4³ cells and bit indices, including virtual octant masks, ray candidate masks, rank calculations, sibling pool offsets and dense/packed capacity. Distinguish occupied, full, mixed, unknown and allocated-child state. Show a traversal timeline of local steps, mask rejections, child loads and ancestor transitions; overlay competing algorithms for the same ray.
- Show bottom-up edit propagation: changed terminal, dirty sibling groups, previous/new parent summaries, early stop for unchanged predicates, independently advanced geometry revisions and publication boundary. Inspect derived vs authoritative data and highlight mismatches against a fresh reference rebuild.
- Display AABB/radius query volumes, broad-phase candidates versus exact hits, swept shapes, chunk boundaries and cross-level adjacency.
- Show live counts, pool occupancy, memory by category, activity/dirty regions, node visits, query latency and ray throughput. Separate viewer FPS from headless benchmark metrics.

### 14.2 Field and comparison views

Add side-by-side candidates with synchronized camera and input trace. Use overlays to compare visited cells, missed hits, field errors and memory allocations. Include an address-lattice point display, occupancy/volume display, weather texture scrolling with sampled points, colored light propagation frontiers, probe positions and directional rays, and acoustic direct/reflected paths with attenuation/delay labels. Visualize cache-valid versus invalidated paths when geometry changes. Show resolution and approximation error alongside appealing images. Add synchronized depth-3/4/6 (or physically matched) comparisons, exact versus capped rays, and independently adjustable probe spacing, field footprint and ray traversal depth. Plot cost versus accuracy and unresolved coverage from recorded headless runs.

The report tool should generate throughput vs scale and working-set/cache size, ray work decomposition, sibling layout and summary-policy comparisons, p95/p99 latency, bytes per represented value and total resident memory, update/compaction cost, ray work counts, parallel speedup and approximation-quality plots. Expose selected baseline comparisons in the viewer from saved reports rather than presenting noisy live timings as definitive benchmarks.

### 14.3 Milestone evidence

Each checkpoint produces a human-readable report, machine-readable results, exact reproduction commands, seed/configuration manifests, commit ID, correctness status, known limitations and a small set of screenshots or short screen recordings of the new capability. Maintain a progress dashboard/table in the repository linking evidence, including negative results. Visual novelty is not an acceptance criterion by itself; it must correspond to a tested capability.

## 15. Implementation checkpoints

The sequence is dependency-based, not a time estimate. Each checkpoint is independently reviewable. Do not start large downstream demonstrations while foundational correctness or reproducibility remains unresolved.

| Gate | Work | Acceptance evidence / visible result |
|---|---|---|
| S0 — Clean foundation | New repository, SDK/toolchain choice, build/test scripts, contracts, deterministic seeds, memory budget and report format | Clean checkout builds; smoke test, headless benchmark and initial viewer run independently; no UltraSim dependencies |
| S1 — Address lattice | Integer coordinates, root/level encoding, negative boundaries, packed paths, derived geometry | Exhaustive small-space and round-trip tests; interactive lattice, slices and address inspector |
| S2 — Reference spatial world | Dense oracle, brute-force geometry, flat grid and sparse chunk baseline; occupancy and edits | Reference parity for queries/mutation; editable world and visible occupancy; first saved benchmark baseline |
| S3 — Hierarchy comparison | Conventional and compact octrees, simple 64-tree, one-word mask tests, parent-grouped SoA and cached/on-demand summary controls; then wide/hybrid candidates if justified | Identical fixture comparisons; memory and lookup/update curves; terminal-to-parent summary parity; bit/sibling inspector and side-by-side tree views; no premature winner |
| S4 — Ray and collision foundation | DDA, octree traversal, bit-centric B0–B6 experiments, hierarchical skipping, exact geometry/BVH baseline, bounds and sweeps | Analytical and differential parity; primitive-to-end-to-end cost breakdown; cache/working-set curves; step-through ray visualizer and candidate overlays |
| S5 — Storage laboratory | Independent component pools, defaults, terminal uniform tiles, sparse/dense/palette experiments, sibling capacity and layout variants | Read/write parity, memory curves, churn and compaction results; component inspector and allocation heatmaps |
| S6 — Dynamic world and parallelism | Membership updates, bottom-up dirty summaries and early stop, boundary edits, revision journals, snapshot/span lifetimes, bounded batches, worker scaling and B7 ray batches | Serial/parallel parity, full-rebuild summary parity, lifetime/stress tests, read/write and churn results; moving swarm, door and dirty-propagation views |
| S7 — Sampled fields | Weather textures, procedural providers, regional sampling and cache policy | Deterministic sampling and time tests; demonstrated weather movement without occupancy mutations; live field overlays |
| S8 — Local field experiments | Minecraft-like lighting, RGB/occlusion, adaptive storage/propagation, coarse/fine seams | Source removal and wall tests, quality/error reports and memory/work comparison; colored lighting debug demo |
| S9 — Ray-based demonstrators | Adaptive light probes, direct/reflected acoustic paths, cache invalidation | Geometry/transport checks, rays/quality/cache costs; interactive probe and audio-path scenes; no leakage through invalid paths beyond defined approximation |
| S10 — Scale and design selection | Large bounded tests, long-run stress, optimization, Pareto analysis, API/lifetime consolidation | Reproducible clean Release evidence; selected primary backend(s), documented rejected variants, independent review and standalone package |
| S11 — Deferred host integration | Optional fresh adapter to UltraSim or another project, workload validation in real host | Separate integration plan and benchmarks; no regressions to standalone tests; host-specific changes kept outside core |

If a later checkpoint reveals a foundational flaw, reopen the affected gate and preserve the earlier baseline. Additional variants are promoted only when evidence warrants their complexity. S11 is explicitly outside the initial standalone project scope.

Resolution requirements apply across existing gates, without expanding S0–S1 into a ray or field implementation: S1 establishes depth/physical-size mapping and an interactive logical-level inspector; S2–S3 establish level-specific occupancy and summary parity including uniform and unknown regions; S4 implements exact and capped ray modes with cutoff status and measured work; S5–S6 verify summary/cache cost and consistent publication across resolutions; S7 verifies point versus regional footprint and provider resolution; S8–S9 demonstrate independently controlled field/probe/ray fidelity and report error-versus-cost curves; S10 requires these contracts and evidence before standalone release.

### 15.1 First implementation assignment (S0–S1 only)

1. Create a fresh repository with the proposal as its initial design document; make no changes to UltraSim.
2. Record the selected language/runtime, supported platforms, coordinate conventions, dependencies and a provisional memory budget in decision records.
3. Establish headless build, test, benchmark and report commands plus a thin viewer shell. Add one deterministic fixture and a reproducible benchmark smoke run.
4. Implement canonical address resolution, parent/child relationships, derived cell bounds and centers for a regular hierarchy. Include 2D/3D packed local addressing experiments, with overflow and negative-coordinate tests.
5. Display an interactive grid, hierarchy levels, selection and coordinate inspector. Implement logical depth/physical size selection with explicit rounding, and display the requested cell bounds independently of viewer zoom. Demonstrate a large implicit address space without allocating per-cell records.
6. Close S1 with tests, visual evidence and a report. Do not build a full ECS, field simulation, ray-tracing renderer or host integration before the next gate.

## 16. Decision discipline, risks and success criteria

| Risk | Mitigation |
|---|---|
| High fanout wastes memory in sparse branches | Compare mask widths, compact children, mixed fanout and flat alternatives |
| One universal structure becomes a bottleneck | Permit specialized per-domain indexes behind shared coordinates and semantics |
| Sparse lookups and mutation become expensive | Compare dense blocks, slabs, rank lookup, snapshots and bounded compaction |
| Sibling SoA locality is weaker than expected | Compare AoS, AoSoA, depth pools, Morton/axis layouts and real working sets; avoid assuming all siblings are accessed sequentially |
| On-demand summaries erase skip advantage, or cached summaries become stale | Compare on-demand and cached policies; enforce full-reduction parity, conservative unknown state and explicit read publication |
| Occupancy unchanged but geometry changed | Track channel-specific revisions independently of occupancy early-stop; validate caches against newly occupied and formerly empty paths |
| Coarse summaries leak light or miss collision | Conservative geometry classification, explicit approximation contracts and refinement |
| Requested fidelity silently differs from achieved fidelity | Explicit depth/size mapping, distinct query modes, conservative unresolved results, independent probe and ray policies, resolution-specific cache keys and equal-quality benchmarks |
| Ray throughput dominated by cache misses / exact geometry | Benchmark locality and primitive counts; use hybrid BVHs and batches where beneficial |
| Field sampling replaces memory cost with excess CPU cost | Compare sampled, cached and stored modes at realistic request rates |
| Parallel edits invalidate snapshots or corrupt membership | Staged publication, ownership, differential tests and bounded journals |
| Scale tests exhaust RAM or run indefinitely | Preflight accounting, hard budgets, progressive scaling and explicit skipped cases |
| Viewer biases benchmarks | Headless canonical runs; diagnostics measured separately |
| Project grows into another complete game engine | Checkpoint scope, evidence-first decisions, defer host features and integrations |

Maintain an architecture decision record for each promoted or rejected topology, storage layout, traversal algorithm, concurrency model and field representation. Include evidence, alternatives, applicability, costs, reversibility and unresolved questions. Preserve the simple baseline even when it loses; it is useful as an oracle or a production option for certain workloads.

**Standalone release criteria:**

- Core builds and runs without any UltraSim or rendering dependency; tests and benchmarks are reproducible from a clean checkout.
- At least a flat spatial baseline, compact octree, wide hierarchy and exact-geometry acceleration reference have been compared on common applicable workloads. One-word traversal, parent-grouped sibling layouts and bottom-up summary alternatives have measured comparisons against credible simpler controls, including cache-size sensitivity and mutation costs.
- All selected read-only views and derived summaries obey explicit lifetime, consistency and ownership contracts. The bit-centric ray experiments show the cost from primitive operations through end-to-end traversal and exact hits; unsupported or losing variants remain documented.
- Addressing, occupancy, mutation, broad phase and ray correctness gates pass on declared supported semantics. Approximate field workloads satisfy their documented error budgets. Caller-controlled resolution is demonstrated across applicable query types, with exact/approximate/unresolved semantics, independent probe spacing and ray depth, and reproducible performance-versus-accuracy curves.
- Memory and performance results identify where each selected representation wins or loses. Large implicit ranges and bounded explicit-data scale are demonstrated separately.
- Viewer demonstrates real data from the tested kernel, including spatial subdivisions, occupancy, ray traversal, mutations, sampled weather and selected lighting/acoustic experiments.
- Storage and scheduling remain independently extensible; no mandatory per-cell property packet or per-cell object allocation.
- Public query/ownership contracts, limitations, baseline evidence and a host-integration boundary are documented. Stable packaging and an independent review precede external integration.

Performance targets must be established from measured baseline evidence and the desired consumer budgets, not invented as achieved numbers in this proposal. If the experiments show that an optimized octree, a simple chunk grid or an external BVH beats the proposed high-fanout topology, that is a successful research outcome.

## 17. Open decisions at kickoff

The proposal deliberately leaves language/SDK and visualization host provisional; root size, units, maximum depth, coordinate encoding, branching schedule, default/override semantics, allocator layout, supported material channels, concurrency strategy and performance budgets require decisions or experimental evidence. Choose a minimal initial set, record assumptions and make alternatives testable rather than building every possible combination.

Physical-resolution rounding, per-provider error metrics, default query policies, supported approximation modes and work-budget units must be specified and tested before stabilizing the API; caller control itself is a requirement, not an open architectural decision.

Specifically leave bit ordering, one-mask specializations, parent-group capacity, AoS/SoA/AoSoA placement, summary caching policy, traversal stack design and snapshot ownership open to evidence. The preferred ownership rule is authoritative terminal data with derived intermediate summaries, while independent field providers and explicitly indexed large objects retain their own authority. Benchmark alternatives without embedding the preferred layout in the public address or query contract.

A useful default investigation order is: deterministic addressing → simple reference → credible grid/octree comparisons → ray traversal → optional storage → field sampling → application demonstrations. This minimizes the number of assumptions that become difficult to reverse later.

## 18. Research references and prior art

These references inform experiments, not prescribed dependencies or evidence of this project's performance. Compare algorithms on their actual supported workloads; do not transfer published speedups to this project without testing.

- [OpenVDB overview](https://www.openvdb.org/documentation/doxygen/overview.html) and [FAQ](https://www.openvdb.org/documentation/doxygen/faq.html): sparse hierarchy, background values, uniform tiles, fixed-fanout nodes and access patterns. Relevant to implicit space and independently sparse fields.
- [Amanatides and Woo, A Fast Voxel Traversal Algorithm for Ray Tracing (1987), bibliographic record](https://researchr.org/publication/AmanatidesW87/bibtex): starting point for incremental voxel traversal. Investigate hierarchical DDA and wide-tree empty-space skipping as extensions.
- [Intel Embree](https://www.embree.org/): established optimized ray-intersection library and potential geometry baseline. Record version, integration and hardware details if used.
- [Majercik et al., Dynamic Diffuse Global Illumination with Ray-Traced Irradiance Fields (2019)](https://jcgt.org/published/0008/02/01/): directional probe/visibility concepts for later lighting demonstrations.
- [Scaling Probe-Based Real-Time Dynamic Global Illumination for Production](https://research.nvidia.com/publication/2021-05_scaling-probe-based-real-time-dynamic-global-illumination-production): multiresolution probe-related work for later study.
- Further research candidates: sparse voxel octrees, 64-way sparse voxel trees, NanoVDB, Minecraft-style block light and palette encoding, Vercidium's ray-traced audio experiments, dynamic AABB trees, Morton addressing, voxel cone tracing and radiance cascades. Verify algorithm details and licensing before adopting code or making numerical comparisons.

---

**Foundational principle:** Make the elementary spatial operations cheap, predictable and correct enough that useful features become practical as a consequence of their efficiency. Build the evidence before coupling the result to an existing engine.
