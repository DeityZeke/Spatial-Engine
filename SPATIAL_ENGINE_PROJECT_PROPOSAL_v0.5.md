# Sparse Spatial Engine — Project Proposal

**Status:** Proposed research and engineering campaign; no implementation or benchmark results yet  
**Revision:** 0.5 · 2026-12-08  
**Working name:** SpatialLab (placeholder)  
**First deliverable:** Standalone spatial kernel laboratory with tested voxel queries, comparative benchmarks and an interactive replay viewer  
**Integration policy:** Clean repository first. UltraSim and other host engines are future consumers, not architectural dependencies.

> **Space is implicit. Occupancy is sparse. Properties are sampled. Exceptions are stored. Simulation is selective.**

**Revision 0.5 scope:** Clarifies modular consumer ownership, explicit composition, shared node-renderer extensions, reproducible isolated and combined scenarios, diagnostic lifetimes and per-module evidence. Preserves the R1.0–R1.1 kickoff and all v0.4 contracts. No additional consumer implementation is required for R1.

**Revision 0.4 scope (retained):** Defines a backend-independent logical lattice, separates query footprint from inspection limits, and distinguishes query proof from stopping reason. Establishes an early comparison of three mutable indexes and a standalone kernel release. Later campaigns extend the kernel to arbitrary geometry, fields and simulation demonstrators. Semantic volumes, physical containers and moving construction domains inform the contracts for those later campaigns. Optional consumer modules share one visual laboratory and can be left out of a kernel deployment.

**Revision 0.3 scope (retained):** Makes consumer-controlled resolution a first-class query contract: explicit depth, physical cell size, independent field/probe/traversal resolution, exact versus approximate semantics, bounded traversal, conservative unresolved results, and performance-versus-accuracy experiments. Retains all v0.2 architecture candidates and the clean-project boundary.

**Revision 0.2 scope (retained):** Adds the one-word traversal hypothesis, parent-grouped SoA sibling storage, terminal-owned data and bottom-up read-only summaries, and explicit experiments for cache locality, mutation and ray throughput. These are leading design directions, not a preselected winning implementation.

## 1. Executive summary

Build a general-purpose, extremely lightweight spatial substrate from a clean foundation. The project will investigate whether a regular, sparse, multiresolution spatial hierarchy can provide a common basis for object membership, occupancy, material boundaries, spatial queries, ray traversal, collision candidates, environmental sampling and optional field simulation.

The design combines ideas from octrees, high-fanout hierarchical grids, implicit point lattices, sparse voxel volumes and data-oriented component storage. The central opportunity is to make a vast world addressable without allocating records for every location, while allowing arbitrary subsystems to query both the contents and properties of space.

A single spatial address can identify a cell volume, a sampling point, a hierarchy region, an optional data location or a unit of processing. The engine should derive coordinates, bounds and adjacency from regular subdivision rules wherever possible. It should store only information that cannot be cheaply reconstructed, inherited, sampled or represented by a larger uniform region.

The project is an **experiment, not a commitment to an octree replacement**. It will implement several credible alternatives, run them against identical scenes and operations, and retain the evidence even when it contradicts the preferred design. A simple grid, compact octree, wide tree, hybrid or specialized BVH may win different workloads. The final result may be multiple interchangeable indexes behind a common contract rather than one universal structure.

Ray traversal is a first-class design objective, not an afterthought. The intended result is an efficient substrate that makes expensive higher-level features—ray-traced acoustics, lighting probes, collision queries, visibility, building placement and spatial networking—more practical.

The leading architecture to investigate is a **hierarchical, spatially addressable bitset with optional data attachments**: 64-way blocks with one `ulong` per binary channel, contiguous sibling mask pools, authoritative terminal payloads and parent summaries derived bottom-up. Traversal descends top-down; mutations originate at terminals and publish consistent derived summaries. Aim to perform as much useful work as possible on a loaded mask before another dependent memory access. Test whether this remains advantageous for arbitrary rays, exact geometry, large working sets and dynamic edits rather than assuming register-level primitives imply fast end-to-end queries.

Consumers can choose the logical footprint of a query independently of how much evidence the engine may inspect. A single logical depth denotes the same footprint in every backend for a configured world. Probe spacing, field support, provider resolution and ray inspection limits are independent. Exact queries may run under caps and explicitly report unresolved results when the available evidence cannot establish the answer.

The first workload is a large, sparse, mutable spatial domain with frequent occupancy, regional classification and ray obstruction queries at independently requested resolutions. Voxel occupancy is the first test representation. Compare a sparse brick grid, a compact octree and a simple 64-tree. Use a shared terminal representation for the controlled comparison, then allow each promising backend to use its preferred layout. The initial backend decision applies to this workload.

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

R1 covers the voxel kernel, comparative benchmarks and replay viewer. Arbitrary geometry, broader collision support, optional field providers and simulation demonstrators are assigned to later campaigns. The project excludes a full game engine, production renderer, rigid-body solver, pathfinding system, weather simulator, networking stack and complete acoustic solver. Throughput and memory targets remain hypotheses until measured. ECS, GPU and distributed execution are optional research directions.

### 2.4 Optional consumer modules

The kernel and a selected backend must be usable independently of application modules and the visual laboratory. Lighting, acoustics, fluids, semantic volumes, construction, weather, thermal simulation, connectivity and higher-level collision each own their runtime and optional data. They use shared spatial contracts where applicable and may use specialized indexes. Kernel query primitives remain directly usable by headless callers.

An unused module adds no mandatory per-node storage or recurring work. Its runtime and diagnostics can be omitted from a core build, test run or benchmark. Modules can explicitly cooperate through inputs the host supplies. For example, a combined scenario can feed a fluid's optical properties to lighting. Both modules must support independent use, and required inputs for the combined scenario are declared at composition time.

Use simple explicit composition as modules arrive. R1.0–R1.1 establishes the core, viewer and headless tool boundaries. Module registration, discovery and loading mechanisms are deferred until there is a concrete need.

Dependency direction is explicit: optional runtime modules consume shared spatial contracts and selected core facilities; neither core nor backends depend on the modules, viewer, scenario harness or report tool. A module owns its authoritative payloads, numerical algorithms, update cadence, lifetime and optional indexes. Declare genuine dependencies at composition time and keep unrelated consumers independent. Cross-module inputs use documented provider contracts or published state; do not allow one module to silently mutate another's authoritative data. Combined scenarios define update order, time semantics and consistency requirements. Missing providers have explicit semantics rather than silently treating unavailable facts as known empty.

Distinguish an omitted module, an installed but inactive module, an active module with overlays hidden, and an active module with diagnostic collection enabled. An omitted module contributes no mandatory per-node storage, periodic polling or recurring dispatch. Inactive modules may retain intentionally paused state; reclamation and invalidation rules are explicit if unloading is supported. Overlay visibility must not change simulation state. No requirement for dynamic assembly discovery, hot unloading, a universal field dispatcher or a generalized plugin framework.

## 3. Core conceptual model

| Concept | Meaning |
|---|---|
| Addressable space | All legal positions and cell volumes, including those with no backing record. |
| Represented space | Cells or regions explicitly or implicitly described by topology, defaults, tiles, procedures or overrides. |
| Allocated space | Actual resident topology and payload storage; count bytes, not just logical cells. |
| Active space | Regions scheduled for a particular simulation or cache update. |
| Object | Stable identity plus position, bounds and semantic properties; can span cells. |
| Spatial field | A property of space, resolved independently of object membership. |
| Spatial domain | A configured logical lattice and the coordinate frame in which its addresses, bounds and queries are interpreted. R1 uses one domain. |
| Semantic volume | A named region with its own shape, identity and optional tags, rules or influence. Overlap with other regions is allowed. |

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

The public logical lattice halves each represented axis at every level. For a cubic root of side length `L`, the cell width at logical depth `d` is `L / 2^d`. For rectangular roots, apply the same formula to each axis extent. A backend can pack multiple logical steps into one physical node, omit uniform branches or store sparse bricks without changing logical addresses. Precompute depth-specific sizes, inverse sizes, shifts and masks where applicable. Derive bounds, centers, parents, siblings and same-level neighbors from the address. Finding actual cross-level leaves can require an index lookup.

A canonical address identifies a signed logical root coordinate, a local path or integer grid coordinate, and a logical level. Define logical root boundaries in the world configuration. Backend chunk and brick dimensions can vary independently. Experiment with Morton-interleaved keys, axis-packed integers and level-specific arrays. A compact key is not necessarily a persistent handle to pooled storage: physical slot reuse requires separate lifetime validation if handles are exposed.

Define floor semantics for negative coordinates, half-open cell bounds `[min,max)`, exact boundary ownership, finite root extent, coordinate rebasing/large-world policy, depth limits, overflow checking and world-to-grid conversion before optimization. Use a canonical finest integer lattice for topology; floating-point world conversions and ray geometry must document precision and tolerance. Do not silently lose coordinate range to flag bits.

Interpret a cell address within its configured domain. Resolve position inputs in the lattice's local frame and document the accepted coordinate and precision range. Carry world placement separately from integer geometry so the same local address and bounds can survive a change in pose. The R1 kernel can receive the lattice configuration explicitly and use one domain. A domain identifier need not be stored in each address, block or node. Domain registration, cross-domain queries and transform snapshots belong to later experiments.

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

A 4³ block has a natural 64-bit occupancy mask and packs two binary logical steps. Per-axis factors 2, 4, 8, 16 and 32 pack one through five steps respectively. A span of 4,096 finest cells per axis is logical depth 12. Aligned uniform 2³, 4³, 8³ and 16³ trees cover that span in 12, 6, 4 and 3 physical steps respectively. Wider masks and child storage can cost more in sparsely occupied nodes.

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

For R1, start with a dense voxel oracle (T0), a hashed brick grid with two-stage DDA (T2), a compact octree (T4) and a simple 64-tree (T5). The brick baseline must skip known-empty chunks before stepping inside populated chunks. Use the same terminal representation for the controlled comparison, then measure preferred native layouts for promising candidates. An optional dense grid or conventional octree can establish a simpler control where useful. Evaluate wider and hybrid candidates when results justify them. R2 compares exact mesh queries with a BVH reference and may include an optimized external baseline such as Embree. Disclose interop and build costs and compare equivalent semantics and quality.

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

### 4.5 Caller-controlled resolution

The logical lattice is fixed for a configured world. A query can request a logical footprint and independently constrain the evidence used to answer it. The footprint of an addressed cell comes from its address. A position-based or sampling query can choose a logical level or a physical scale with explicit rounding. A geometric ray has a path and parameter interval, and can additionally carry an inspection cap.

For a 4,096 m cubic root, these are example footprints and the corresponding node depths when nodes exist in uniform, uncompressed trees.

| Logical depth | Cell width | Octree physical depth | 64-tree physical depth |
|---:|---:|---:|---|
| 0 | 4,096 m | 0 | 0 |
| 1 | 2,048 m | 1 | Virtual octant |
| 2 | 1,024 m | 2 | 1 |
| 4 | 256 m | 4 | 2 |
| 6 | 64 m | 6 | 3 |
| 7 | 32 m | 7 | Virtual octant |
| 8 | 16 m | 8 | 4 |
| 10 | 4 m | 10 | 5 |
| 12 | 1 m | 12 | 6 |
| 14 | 0.25 m | 14 | 7 |
| 16 | 0.0625 m | 16 | 8 |

| Request dimension | Required behavior |
|---|---|
| Logical footprint | Classify the requested cell or compute the requested statistic over its exact support. Finer evidence may be read within that footprint if permitted. |
| Physical cell dimensions | Convert physical scale to a supported logical level using a declared rounding rule such as no coarser, no finer or nearest. For anisotropic extents, report each axis extent and document the size criterion. |
| Maximum inspection depth | Limit the finest logical evidence the query can use, irrespective of how that evidence is stored. A stored summary for an allowed level and a proven uniform ancestor can establish results without finer inspection. |
| Minimum sampling resolution | Require evidence or samples at the specified resolution when the query needs them. A uniform or analytic representation can establish an equivalent result directly. |
| Exactness or approximation | Return a proof for an exact request when available. Adaptive or approximate requests specify a query-specific quality policy or error metric. Report when its tolerance cannot be established. |
| Work budget | Limit declared work units such as node visits or primitive tests. Budget work spent synthesizing summaries. Expose unresolved or partial results, or a continuation when supported. |

A request for the classification of a depth-7 cell with an inspection cap of 12 can inspect through depth 12 while answering for the same depth-7 footprint. With a cap of 7 it can use a published depth-7 summary or a coarser fact that proves the classification, such as a uniform ancestor. A reduction of raw depth-8 occupancy is depth-8 evidence even when the bits reside in the same word as other traversal data. An insufficient summary yields an unresolved result. The cap is separate from an error bound, the number of physical node loads and the physical size of the requested footprint.

For known voxel occupancy, all R1 backends must give the same classification at every supported logical level when the evidence is available and inspection is sufficient. Test an odd level before and after an edit. Capped queries may resolve at different rates when backends publish different summaries. Any proof they return must agree with the oracle.

Uniform terminals and analytic providers can resolve finer logical addresses without allocation when their facts cover the requested area. A stored aggregate can resolve a coarse query while finer detail exists. A region mean, center sample and occupancy bound carry different meanings. Expose the requested and resolved footprint, proof or approximation, and unresolved reason where applicable. Keep physical storage depth and traversal counters available as optional diagnostics. Queries can share a published world snapshot while requesting independent levels of detail.

### 4.6 Shared terminal occupancy primitive

Prototype `SpatialBlock64` as an eight-byte value containing a `ulong` for fully known binary voxel occupancy in a local 4³ block. Use one documented bit order for the controlled comparison. Provide bit tests, set/clear, empty/full tests, regional bit counts and virtual octant classification in R1.1. Add local DDA for any or first occupied voxel with the independent reference work in R1.2. Supply the ray in block-local coordinates and follow the shared start-inside and boundary rules. The value carries no world address, reference, payload, residency flag or hierarchy pointer. The enclosing index supplies those semantics and decides which facts are available under a query cap.

Use these terminal blocks in the brick grid, compact octree and 64-tree for the controlled round. Keep the dense oracle independent of the block, mask code and DDA. Repeat promising comparisons with each index's preferred terminal representation. Keep the block layout internal while the candidates evolve.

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

Example hypothesis for a 64-child hierarchy descriptor (not the eight-byte terminal primitive in §4.6, and not an ABI):

```csharp
struct SpatialHierarchyDescriptor64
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

### 6.1 Semantic volumes (future consumer)

Represent a semantic volume once as a stable record containing its shape, bounds and optional tags, rules or influence parameters. Index its bounds at a suitable scale to find candidates for point or region queries. Resolve exact containment or overlap against its shape when required. An arbitrarily sized region should be queryable without duplicating its record or tags into every covered fine cell.

Semantic volumes may nest or overlap. A tag query may return all applicable regions. A rule or procedural-generation query needs explicit precedence and a deterministic tie policy. An influence query specifies how overlapping contributions combine. Membership uses its own predicate and can change independently of solid occupancy, fluid contents or terrain edits. A later fixture should query two nested regions and a third crossing region, then move or remove one and check membership and rule results.

### 6.2 Construction in moving domains (future consumer)

A construction assembly may own a local lattice and a separate rigid pose in a parent or world frame. Placement operates on its local snap lattice. Elements may span several logical cells and retain authoritative shape and material records. Reusable local occupancy masks can accelerate aligned placements. Exact shape checks can resolve cases a voxel mask leaves ambiguous.

Moving or rotating the assembly should update its pose and any outer broad-phase entry. Internal addresses, occupancy and connectivity stay valid until a local edit changes them. Future cross-domain ray queries can compare hits along the original ray after evaluating candidates in local frames against a consistent pose snapshot. A later experiment should rotate a populated assembly, verify unchanged local addresses and compare transformed ray hits with a world-space reference.

Treat structural connectivity as optional derived data with explicit connection rules, including joint or face compatibility. Opening a seam or removing a connector can split an assembly. Aggregate mass, center of mass and inertia from authoritative element properties in a common frame, with each element contributing once even when indexed in several cells. Test a split and check connectivity and mass totals against a full rebuild.

## 7. Ray traversal, intersections and collision

### 7.1 Core ray contract

Ray traversal must be designed with the topology, not added after the topology is selected. Provide separate semantics for point/volume queries, candidate enumeration, any-hit occlusion, closest-hit geometry, all-hit/ordered segments and integrated transmission. Do not force all of these through the most expensive general-purpose query.

A ray contains origin, direction and a bounded parameter interval; specify whether direction is normalized and whether `t` is distance or an arbitrary parameter. Define start-inside, origin-on-boundary, zero-length and zero-axis cases, grazing edges/corners, finite/nonfinite input validation, ties, self-hit exclusion, maximum distance and unknown-space behavior. Return explicit statuses for invalid input, miss, hit, unresolved and capacity-limited output where applicable. A nearest-hit result may contain object ID, material, hit position, normal and distance; a broad-phase result must not masquerade as a precise geometry hit.

Exact rays can run under depth and work caps. At the inspection limit, known-empty space can be skipped. Proven full solid volumes can establish an occupancy hit under the declared voxel semantics. Approximate transmission or illumination can use a documented quality policy. Exact mesh intersections require evidence from the mesh representation.

Keep query proof, stopping reason and any verified candidate independent. If a ray enters an unresolved interval before intersecting a verified wall, an any-hit query can prove a hit. A closest-hit query can report the verified wall as a candidate while the closest hit remains unresolved. A proven miss requires evidence across the relevant path. Distinguish inspection-depth limits, work-budget exhaustion and unavailable data so the caller can tell whether refining, allowing more work or making data resident could help. Capacity-limited output also carries explicit completion information. Keep rich intervals and traversal telemetry optional on hot paths.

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

Probe experiment: independently sweep probe placement at logical depths 6, 8 and 12 for the illustrative root (64 m, 16 m and 1 m), sample footprint and maximum ray inspection depth. Compare exact rays from coarse probes, capped rays from fine probes and adaptive/error-limited rays. Record actual geometry work, leakage, visibility errors, irradiance error and total probe update cost. Allow a viewer to change these controls without changing the authoritative world or globally refining its topology.

For acoustics, start with direct source-to-listener obstruction and transmission. Add a controlled reflected-path experiment using known primitives and material coefficients; derive relative delay from path length and speed of sound. Visualize candidate paths, energy/attenuation and cache invalidation. Compare voxel-only traversal with exact primitive/BVH-backed traversal, and compare fresh rays with validated cached paths. Sound diffraction, frequency-dependent absorption and full wave behavior are later specialized research. Do not claim a physically complete acoustic solver from straight-ray tests. Optional audible demonstration should follow, not replace, quantified geometric/transport validation.

### 8.5 Other field experiments (deferred)

Local thermal diffusion with insulation, airflow/shelter, liquids, density, pressure, faction influence and magic/elemental concentrations may use the same address and boundary conventions. Each chooses its own update equations, conservation rules, timestep and refinement policy. No need to attach all these components to every node. Add a field only when it demonstrates a useful new capability or exposes a substrate limitation.

### 8.6 Dynamic water and physical containers (future consumer)

Keep physical container boundaries, usable capacity, fluid amount and the fluid's geometric coverage independently queryable. A semantic volume can describe the same area without changing its capacity or contents. A solid-occupancy bit can support rejection tests. Partial filling, material interfaces and transport need their own representation, which can be sparse or uniform where the medium warrants it.

Define units and ownership for additive quantities such as fluid volume or mass, and sum them over disjoint contributions. Specify how quantities are apportioned at coarse/fine boundaries so representation changes and transfers conserve the stored amount. A parent fill fraction is total filled volume divided by total usable capacity where capacity is positive. Density, temperature and pressure each need an explicitly supported aggregation or sampling policy. Derive pressure from the chosen fluid model where applicable.

Track connectivity and permeability separately from occupancy or quantity. A sealed face can prevent flow between adjacent partially filled cells. Medium-aware rays may eventually report ordered segments with medium and path length for transmission. Coarse segments need a documented proof or approximation policy. A later fixture should open a gate between two known-capacity tanks, check total amounts across different resolutions, and compare medium segment lengths against a geometric reference.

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
Spatial.GetCell(addressAtLevel7, Occupancy, Exact(MaxInspectionDepth(12)))
Spatial.GetCell(addressAtLevel7, Occupancy, Exact(MaxInspectionDepth(7)))
Field.Sample<Light>(position, time, LogicalLevel(6), RegionMean)
Field.Sample<Light>(position, time, LogicalLevel(8), RegionMean)
Field.Sample<Temperature>(position, time, CellWidth(16m, NoCoarser), RegionMean)
Spatial.TraceAny(ray, VoxelOccluders, Exact(MaxInspectionDepth(7)))
Spatial.TraceClosest(ray, CollisionGeometry, ExactGeometry)
Spatial.TraceTransmission(ray, LightChannel, Adaptive(errorTolerance, workBudget))
```

Exact hits and misses, conservative candidates, permitted estimates and unresolved results have distinct meanings. Completion or stopping reason is independent of the proof. For example, a verified hit candidate can accompany unresolved closest-hit status and a work-budget stop. Keep result encodings small for hot paths and attach optional intervals and counters when requested. See §4.5 and §7.1.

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
    Spatial.Core/            # addressing and spatial kernel
    Spatial.Contracts/       # shared semantics if a separate project helps
    Spatial.Reference/       # independent simple oracles
    Spatial.Indexes/         # interchangeable candidate structures
    Spatial.Traversal/       # algorithms where reusable
  modules/                   # optional consumer runtimes as they are added
    Lighting/
    Fluids/
    Volumes/
  tests/
    Spatial.Correctness/
    Spatial.PropertyTests/
    Spatial.Stress/
  benchmarks/
    Spatial.Benchmarks/
    Scenes/                 # seeded fixtures and manifests
    Baselines/              # versioned summary reports
  tools/
    Spatial.Viewer/          # shared camera, renderer, selection and inspection
    Spatial.ModuleViews/     # optional adapters for implemented modules
    Spatial.Report/          # JSON/CSV to human-readable reports
  artifacts/                # generated runs; large outputs ignored
  scripts/                  # build, test, benchmark, reproduce
```

Keep the reference independent enough to catch optimized-path errors. Split projects only when their dependencies justify it; the tree is not a mandatory set of assemblies. A simple headless runner should build, execute tests, generate scenes and produce reports without requiring a graphics device. Pin package/SDK versions and record build/runtime configuration. No generated binary, huge benchmark dump or private machine path should be necessary to reproduce a checked-in fixture.

Each future module owns its runtime, tests, a reference implementation where practical, reproducible isolated and relevant integrated benchmarks, and documentation of contracts and limits. Include at least one reproducible interactive scenario with module-specific overlays, selection details and controls as applicable. Keep the viewer adapters on the tooling side of the dependency boundary. The runtime and headless fixtures work independently of their visualizations.

Treat a module's scenario definitions and deterministic input traces as reusable evidence shared by tests, headless benchmarks and viewer replay. Organize module-specific tests, benchmarks, scenario manifests, overlay adapters and documentation with clear ownership; the directory layout can evolve without enforcing a separate assembly for each concern. Document compatible backends and required/optional dependencies. Prefer caller-owned data and direct runtime paths over an abstraction that imposes a cost on unrelated workloads.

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

Maintain two permanent R1 fixtures. The editable, multi-chunk door scene replays open and closed states, exact and capped rays, and odd-level classification before and after publication. Verify that readers see a consistent published state and retain the trace for later cache and field experiments. The uniform-solid excavation fixture carves a small hole, checks inherited values and allocation growth, then refills the hole and measures whether the representation can recover its uniform form.

For the inter-chunk sparsity experiment, keep the populated chunks, local voxel arrangements and hit order fixed while increasing spacing. Run matched long rays across the growing span and fixed-length local rays as a control. Count directory probes, empty chunks crossed and in-chunk visits separately. Vary local occupancy, world extent and ray distance or intersection count in separate sweeps. If directory traversal dominates, compare a hierarchy above the brick directory while keeping local blocks fixed.

### 12.2 Scale and workload axes

Use staged scale points: 1K, 10K, 100K, 1M, 10M and, where memory permits, 100M+ represented values or objects. Separately demonstrate 1B–1T+ legal implicit addresses without materializing them. Report which count is being scaled. Use occupancy densities such as 0.01%, 0.1%, 1%, 10%, 50% and 100%, plus clustered and randomly scattered distributions. Vary topology depth, finest cell size, branching factor, number of fields and fraction of mutable data.

Measure queries at multiple radii and volumes; rays at multiple distances, hit rates and coherence levels; edits at 0%, 1%, 10% and high churn per batch. Test single-thread and worker counts from one through the practical core count, including mixed read/write phases. Scale progressively and stop cleanly at configured memory/time limits. Avoid a full Cartesian sweep initially: use representative screening runs, then targeted sensitivity studies on promising candidates and adversarial scenes.

### 12.3 Cache and mutation sensitivity matrix

Hold fixture, finest resolution, result contract and query trace constant while comparing branching factor, layout and summary policy. Add a synthetic working-set sweep below/around/above the test machine's L1, L2 and last-level cache capacities and into main memory. Measure actual allocated bytes and effective accessed footprint; logical world size is not equivalent to working-set size. Compare sequential/sibling-local, Morton-local, uniform-random and deliberately adversarial access. Vary ray coherence and hit/skip ratio independently of working-set size. Run naturally warm steady-state workloads separately from explicitly defined cold/evicted or randomized workloads; document the eviction method and limitations. Cache counters may not be available on every machine.

Measure query-only, edit-only, alternating published read/write batches and concurrent snapshot modes (where supported). Include unchanged-summary edits, summary-changing edits, last-child removal, split/merge, frequent topology churn, multiple writes to the same sibling group and edits that invalidate rays without changing occupancy. Compare packed relocation vs capacity slack, dirty groups vs full rebuild, early-stop depth distribution and publication/read-lease overhead. Stress memory growth and relocation while held snapshots remain valid. Report amortized update cost and burst/tail latency, not just fastest steady read rate.

Start with a small primitive benchmark covering sequential and random block reads across working-set sizes, direct bit tests and single-block DDA. Treat these as reference costs for diagnosing the end-to-end trace. Add mask generation, virtual skipping and parallel variants when the complete trace identifies a need.

Sweep rays per edit with fixed traces, edit locality and declared batch sizes. Report mutation, aggregation, publication and query time separately, and measure total elapsed time for the full workload. Account for phase time and harness overhead in serial runs. When phases overlap, use the measured elapsed time for comparisons. Record edit-to-visible latency, query tail latency, steady resident bytes and peak temporary memory during publication. Report any observed crossover between summary strategies at the tested batch sizes and query contracts.

### 12.3a Resolution and quality sensitivity matrix

Hold the world, ray origins/directions, field time and reference result constant while sweeping logical footprint, inspection cap, exact/approximate modes, work caps and adaptive error tolerances. Include odd logical levels. A given logical depth denotes the same footprint across backends in the same world. Report physical node and primitive work separately. Match the actual physical footprint when varying world configuration and report rounding and achieved resolution. Distinguish changing the stored representation from changing a query's requested fidelity.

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

For module experiments, replay isolated and combined scenarios against compatible backends using the same input traces and equivalent query contracts. Include a kernel-only configuration. Verify that an omitted module adds neither per-node state nor recurring tasks. Report relevant per-module measurements such as update time and cadence, spatial queries and traversal work, dirty regions, cache results, allocated and resident data, and peak working memory. Account for shared allocations once, label timings as inclusive or exclusive of kernel calls, and measure scenario wall time separately when work overlaps. Show debug rendering and instrumentation costs separately from runtime work. Record enabled modules, backend and diagnostic settings in the result manifest.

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

### 12.7 Module scenario comparisons (deferred until relevant modules exist)

Maintain three independently runnable configurations: core-only; isolated module with declared dependencies; and explicit multi-module integration. Replay equivalent input traces, query semantics and resolution policies across compatible backends. Test interaction order and snapshot consistency in combined scenarios. Record module versions, dependency configuration, active state and diagnostics configuration alongside the normal benchmark manifest. Compare core-only runs with omitted or disabled optional capabilities to detect recurring work and mandatory storage overhead; distinguish deliberately retained paused state from absent-module costs.

| Future scenario | Primary isolated evidence |
|---|---|
| Semantic volumes | Nested and crossing regions, exact containment, tag/rule resolution, movement and overlap density |
| Fluids and containers | Gate edits, conserved quantities, capacity, surface/pressure samples and medium segment lengths |
| Construction domains | Local snapping and shape masks, moving/rotating constructs, connectivity splits and aggregate mass |
| Lighting and probes | Source insertion/removal, door occlusion, resolution and error, propagation and probe ray costs |
| Acoustics | Direct/reflected paths, attenuation, delay and cache invalidation |
| Sampled weather | Map evolution, independent point/region sampling and no unrelated occupancy mutations |
| Combined moving vessel | Domain transforms, hull edits, water ingress, lighting and acoustics; compare against the constituent baselines |

Do not require the future scenarios for R1. When implementing a module, establish a minimal independent reference or analytical fixture and measured isolated baseline before promoting the combined demonstration. Record inclusive/exclusive query costs, shared allocations once, peak memory, elapsed time under overlap, and separately timed visualization/instrumentation. Preserve failing traces and negative results.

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
| Resolution | Cross-backend odd-level parity before and after edits, uniform projection without allocation, exact queries under caps, finer-evidence and work-cap enforcement, unknown versus mixed cutoff, verified any-hit with unresolved closest-hit, distinct stopping reasons and resolution-aware cache keys |
| Collision | Large/overlapping objects, moving bounds, swept volume, no missed collision candidates |
| Fields | Inheritance vs average, explicit default override, interpolation, adaptive error, source removal, blocked faces |
| Streaming | Unloaded vs empty, conservative unknown behavior, reload and state continuity |
| Caches | New blockers in empty space, geometry moves within a cell, material edits, revision wrap/epoch changes |
| Parallelism | Serial/parallel parity, cross-partition edits, ownership, publication and bounded queues |
| Longevity | Allocation churn, memory reclamation, repeated build/dispose, fault/cancellation recovery |

Discrete occupancy and exact query sets require exact parity. Floating geometry uses defined absolute/relative tolerances and deterministic tie policy; approximation quality uses explicit metrics against a higher-resolution or analytical reference. Include quality budgets for field refinement before comparing performance. For example, a lighting experiment should report maximum/mean intensity error and false illumination in occluded reference regions, not just FPS.

No performance result is accepted for a candidate with unresolved correctness failures on the measured contract. Keep failing seeds and minimal reproductions as permanent regression fixtures. Run a quick suite on every change and extended seeded, stress and benchmark suites at checkpoints. Record failures, retries and environmental interruptions rather than concealing them.

## 14. Visual laboratory and observable progress

Use one visual laboratory across kernel and consumer experiments. The base viewer provides camera controls, spatial rendering, selection and inspection of addresses, bounds, occupancy and traversal. The viewer consumes the same scene fixtures and query inputs as the headless runner. Render published runtime snapshots or bounded debug exports. Allow debug rendering and instrumentation to be disabled independently, and report their overhead separately from canonical headless results.

For R1, prioritize the logical cell inspector and a deterministic, step-through replay of edits and exact or capped voxel rays on the door scene. Compare the selected backends on the same trace. The broader field views and layout diagnostics below are roadmap items.

### 14.1 Core viewer capabilities

- Interactive 3D orbit, fly-through and orthographic camera; 2D slices through X/Y/Z; grid depth and LOD selection. Independently control displayed depth, requested query footprint and ray inspection or work limits. Show requested vs achieved level, exact/approximate/unresolved result, skipped/refined regions and reference error; display changes without mutating authoritative topology.
- Wireframe cell bounds, implicit versus allocated nodes, uniform tiles, mixed nodes, empty/solid/unknown classification, occupancy by semantic channel and selected object bounds.
- Select a point or cell and inspect its address, logical and physical depth, derived bounds, occupancy word, child data and revision where available.
- Place/remove/move walls and objects, edit cell materials, toggle doors and change scene density using deterministic recorded operations.
- Cast a ray from the camera or scripted origin; show traversed nodes, skipped regions, descent/ascent, hit normal, exact candidate tests and material. Pause, single-step and replay the traversal.
- Show a selected 64-bit word as both spatial 4³ cells and bit indices, including virtual octant masks, ray candidate masks, rank calculations, sibling pool offsets and dense/packed capacity. Distinguish occupied, full, mixed, unknown and allocated-child state. Show a traversal timeline of local steps, mask rejections, child loads and ancestor transitions; overlay competing algorithms for the same ray.
- Show bottom-up edit propagation: changed terminal, dirty sibling groups, previous/new parent summaries, early stop for unchanged predicates, independently advanced geometry revisions and publication boundary. Inspect derived vs authoritative data and highlight mismatches against a fresh reference rebuild.
- Display AABB/radius query volumes, broad-phase candidates versus exact hits, swept shapes, chunk boundaries and cross-level adjacency.
- Show live counts, pool occupancy, memory by category, activity/dirty regions, node visits, query latency and ray throughput. Separate viewer FPS from headless benchmark metrics.

### 14.2 Field and comparison views

Enabled modules can add independently toggleable overlays, selection details, interaction controls and scenarios to the same viewer. Read state from the running kernel or module and send interactive changes through its normal edit or configuration entry points. Hiding an overlay controls visualization. Omitting the module controls runtime state and work.

The base spatial node renderer supplies a common camera, picking/selection, coordinate and depth display, clipping/slices and replay controls. A module may add an overlay, inspector section, legend, parameter controls and scenario preset; it does not create an independent scene representation. Later moving-domain overlays use the same published domain pose as the base renderer. Visual exports may be bounded or downsampled, but label approximations, truncation and dropped events. Respect read-view lifetimes; do not retain spans across publication or relocation. Interactive mutations use the owning runtime's actual edit entry points and are recorded for deterministic replay. Display depth, module sampling resolution, ray inspection limits, simulation activation and overlay visibility remain independent.

| Future overlay | Example inspection data |
|---|---|
| Semantic volumes | Bounds/shape, nested or overlapping membership, rule precedence and influence |
| Fluids | Presence/fullness, quantity, capacity, surface, pressure and connectivity |
| Construction/domains | Local axes, snap and placement masks, mounts, structural groups and mass |
| Connectivity | Components, face/port connections, bridges and invalidation |
| Lighting and acoustics | Probe and field resolution, propagation fronts, ray paths, attenuation and cache validity |
| Weather | Source texture, sampled points, footprint and provider revision |

R1 needs only the thin base viewer and clear ownership boundaries. Extract a reusable overlay registration or drawing contract once actual modules justify it, not before.

Add side-by-side candidates with synchronized camera and input trace. Use overlays to compare visited cells, missed hits, field errors and memory allocations. Include an address-lattice point display, occupancy/volume display, weather texture scrolling with sampled points, colored light propagation frontiers, probe positions and directional rays, and acoustic direct/reflected paths with attenuation/delay labels. Visualize cache-valid versus invalidated paths when geometry changes. Show resolution and approximation error alongside appealing images. Add synchronized logical depth 6/8/12 comparisons for the illustrative root, exact versus capped rays, and independently adjustable probe spacing, field footprint and ray traversal depth. Plot cost versus accuracy and unresolved coverage from recorded headless runs.

The report tool should generate throughput vs scale and working-set/cache size, ray work decomposition, sibling layout and summary-policy comparisons, p95/p99 latency, bytes per represented value and total resident memory, update/compaction cost, ray work counts, parallel speedup and approximation-quality plots. Expose selected baseline comparisons in the viewer from saved reports rather than presenting noisy live timings as definitive benchmarks.

Validate individual scenarios before composing them. A later combined scenario could use a moving submarine with editable construction, sealed rooms, water ingress, lighting, acoustic occlusion and environmental sampling. Keep the constituent scenarios reproducible so a change in the combined run can be investigated against isolated baselines. Record which backends and modules support each scenario.

### 14.3 Milestone evidence

Each checkpoint produces a human-readable report, machine-readable results, exact reproduction commands, seed/configuration manifests, commit ID, correctness status, known limitations and a small set of screenshots or short screen recordings of the new capability. Maintain a progress dashboard/table in the repository linking evidence, including negative results. Visual novelty is not an acceptance criterion by itself; it must correspond to a tested capability. For a later module checkpoint, include its declared dependencies, independent correctness evidence, isolated benchmark results, applicable integration results, actual module-state overlay evidence, and diagnostic-on/off measurements. Document unsupported configurations and whether the module can be omitted without core state or recurring work.

## 15. Release campaigns and implementation checkpoints

The first release validates a mutable multiresolution voxel kernel. Later campaigns build on the same address and query contracts. Checkpoints describe dependencies and acceptance evidence.

### 15.1 R1 — Spatial kernel laboratory

| Checkpoint | Work | Acceptance evidence |
|---|---|---|
| R1.0 | Fresh repository, pinned toolchain, headless correctness and benchmark harness, deterministic seeds, report format and provisional memory budget | Clean checkout builds. One fixture and a benchmark smoke run can be reproduced from documented commands. |
| R1.1 | Canonical binary lattice and internal SpatialBlock64 primitive | Negative boundaries, overflow, address round trips, exact cell bounds, physical-size rounding, all 64 local indices and all eight virtual octants pass independent checks. A thin interactive viewer displays actual lattice coordinates, cell bounds and block occupancy. |
| R1.2 | Independent dense voxel oracle and small primitive benchmark | Hand-checked and exhaustive small-case parity for occupancy and voxel rays. Sequential, random and single-block measurements are saved. |
| R1.3 | Sparse brick grid with two-stage DDA and initial multi-chunk door trace | An early vertical slice replays a door edit and voxel ray across chunks with reference parity. Exact and capped replay becomes available in the viewer as the corresponding query contracts land. |
| R1.4 | Compact octree and simple 64-tree with the shared terminal block | Compare all three backends on the same queries and edits. Measure equivalent operations and document how each index resolves odd logical levels. |
| R1.5 | Proof, limits and edit publication assurance | Replay the door trace across backends. Verify odd-level queries before and after publication, an unresolved prefix before a verified hit, bounded work and stable read views. |
| R1.6 | Excavation, inter-chunk sparsity and rays-per-edit experiments | Save reference-checked traces and measure memory, directory traversal, publication and end-to-end query costs. |
| R1.7 | Targeted comparison with native terminal layouts | Give promising backends room to use their preferred layouts. Evaluate optimizations one at a time where the measured workload warrants them. |
| R1.8 | Provisional standalone kernel foundation | Independently usable build, reproducible correctness and performance evidence, viewer replay, documented limitations and provisional backend choices for measured workloads. |

#### Provisional release and consumer feedback

Preserve spatial addresses, coverage, proof and publication semantics as the foundation for consumers. Keep physical layout, access paths and provisional interfaces open to changes informed by the first real consumers. Use R1.7G composition evidence to select supported R1.8 configurations and document their workload limits.

#### Initial implementation assignment (R1.0–R1.1)

Review the coordinate and precision contract, local address scope, logical depth, occupancy semantics and future domain compatibility before choosing the minimal foundation. Record the runtime, supported platforms, root configuration and limits, units, bit order and provisional memory budget. Keep backend layout, publication, cross-domain coordination and optional channels open to later evidence.

Set up a fresh, independent repository with reproducible headless builds, correctness checks and a benchmark smoke run. Implement the configured binary lattice and the occupancy primitive. Use independent checks for boundaries, parent and child relationships, overflow, bit indices and virtual octants. Use the thin viewer to inspect real derived cell bounds and the primitive's occupancy. Keep separately reported viewer and kernel measurements. Build and exercise the headless kernel without references to the viewer or future consumer runtimes. Keep initialization and rendering wiring local to the viewer.

Close R1.1 at a review boundary before proceeding with R1.2. Provide decisions and rationale, implemented functionality and repository structure, correctness and build results, measured smoke results with hardware, runtime, build configuration, workload and seed, basic live and allocated memory accounting, visual evidence, exact reproduction commands, known limitations, recommended R1.2 scope, and Git status and commit where applicable. R1.3 remains the first end-to-end door replay checkpoint.

### 15.2 R2 — Extended spatial engine

Compare arbitrary geometry and exact intersections with a BVH reference. Add object membership, dynamic broad phase, sweeps, material boundaries, optional component storage and sampled field providers. Investigate parent-grouped layouts, mutation batching, revision journals, ray cache invalidation, concurrency and lifetime costs when supported by workload evidence. Verify point versus regional sampling and provider resolution with a small deterministic field.

### 15.3 R3 — Simulation demonstrators

Wind is the preferred first consumer experiment. Start with a procedural field or evolving horizontal vector texture that owns its own resolution. The lattice supplies implicit sample positions at the consumer's preferred logical depth. Advance a sampling transform where possible, and measure evolving field data separately. Develop a small optional sampling contract alongside the module. Obstacle attenuation, diversion, permeability and localized flow corrections are subsequent experiments.

Use the standalone kernel in limited weather, adaptive voxel lighting, light probe and acoustic experiments. Keep probe spacing, field footprint and ray inspection policy independently adjustable. Report accuracy, unresolved coverage, update cost and invalidation behavior against reference cases. Building, connectivity and further simulation experiments can grow from the same fixtures when they expose additional kernel requirements. The volume, container and moving-assembly fixtures in §6 and §8 are candidates for later experiments. Their implementation scope and acceptance criteria follow the workloads that justify them.

Let each consumer offer a preferred granularity, usually a logical lattice depth. Lower values select coarser operation and higher values select finer operation. Keep storage, provider and sampling resolution, maximum refinement, cadence and fidelity independently configurable. A primary granularity setting can supply defaults. Measure actual occupied and active work because logical resolution describes potential coverage. Develop each consumer with isolated correctness, performance, viewer and integration evidence before combining it in a cohesive interactive voxel-world laboratory.

### 15.4 Deferred host integration

Treat any UltraSim or other host adapter as a separate project with a fresh integration plan and real-host workloads. A host can take the kernel, a selected backend and only the validated modules it needs. Keep host-specific changes outside the core. Require stable packaging and independent review before external integration.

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
| Optional capabilities add costs to the base kernel | Keep runtime and tooling references outside the core, and check kernel-only builds and workloads |
| Project grows into another complete game engine | Checkpoint scope, evidence-first decisions, defer host features and integrations |

Maintain an architecture decision record for each promoted or rejected topology, storage layout, traversal algorithm, concurrency model and field representation. Include evidence, alternatives, applicability, costs, reversibility and unresolved questions. Preserve the simple baseline even when it loses; it is useful as an oracle or a production option for certain workloads.

### 16.1 R1 release criteria

- From a clean checkout, the core and selected backends build with the viewer and consumer modules omitted. The headless correctness suite and benchmarks reproduce. The viewer replays the same deterministic door trace.
- The brick grid, compact octree and 64-tree have been compared on the same voxel workload using the shared terminal block. Promising backends also have results for their preferred layouts. Publish query and edit costs, cap resolution rates, memory and the conditions where each backend wins.
- The independent reference suite covers the logical lattice, voxel occupancy and rays, mutations, and summary consistency. Uncapped queries agree at odd logical levels before and after edits. Capped proofs agree with the oracle, preserve unresolved cases, and separate depth, work and data availability limits.
- The excavation and inter-chunk sparsity experiments document allocation or recompression, directory traversal and query costs. The rays-per-edit study documents publication latency, total workload cost and peak publication memory.
- The viewer shows the same published occupancy, edits and exact or capped traversal evidence as the tested kernel. Public query and ownership contracts, supported bounds, reproduction commands and provisional backend choices are documented.

Establish performance targets from measured baselines and consumer budgets. Record any backend that wins a specific workload and preserve the simpler controls for future comparisons. Evaluate compatibility with arbitrary geometry and field consumers in the later campaigns.

## 17. Fixed principles and open decisions

| Fixed architectural principles | Open implementation decisions |
|---|---|
| Implicit spatial addresses on a backend-independent binary logical lattice | Physical branching, bit ordering, node layout and terminal representation |
| Logical address interpretation scoped to a configured domain | Domain registration, transform publication and cross-domain routing |
| Caller-controlled footprint, inspection and proof semantics | Traversal algorithms, summary policy and budget units |
| Explicit uncertainty and residency | Directory structure, fallback policies and compaction |
| Authoritative data and derived summaries published consistently | Allocator, snapshot ownership, mutation and concurrency strategy |
| Reproducible correctness and performance evidence | Backend selection by workload, SIMD and parallelization |
| Engine-independent core | Language, SDK, supported platforms and visualization host |
| Optional consumer runtimes and visual tooling with zero mandatory per-node or recurring cost when absent | Module packaging, explicit composition and viewer extension mechanism |

At kickoff, select the initial root size, units, maximum supported logical depth, coordinate encoding, default and override conventions and provisional memory limits. Specify physical-resolution rounding and budget accounting before stabilizing the affected API. Establish error metrics when approximate query modes are adopted.

Keep field providers and explicitly indexed objects authoritative for their own data. Backend experiments can change storage, traversal and publication policies behind the fixed public address and query semantics.

## 18. Research references and prior art

These references inform experiments, not prescribed dependencies or evidence of this project's performance. Compare algorithms on their actual supported workloads; do not transfer published speedups to this project without testing.

- [OpenVDB overview](https://www.openvdb.org/documentation/doxygen/overview.html) and [FAQ](https://www.openvdb.org/documentation/doxygen/faq.html): sparse hierarchy, background values, uniform tiles, fixed-fanout nodes and access patterns. Relevant to implicit space and independently sparse fields.
- [Amanatides and Woo, A Fast Voxel Traversal Algorithm for Ray Tracing (1987), bibliographic record](https://researchr.org/publication/AmanatidesW87/bibtex): starting point for incremental voxel traversal. Investigate hierarchical DDA and wide-tree empty-space skipping as extensions.
- [VoxelRT acceleration-structure experiments](https://github.com/dubiousconst282/VoxelRT#benchmark-of-acceleration-structures) document a two-level brick DDA and sparse 64-tree. Use the algorithms as reference points for the CPU comparison.
- [Intel Embree](https://www.embree.org/): established optimized ray-intersection library and potential geometry baseline. Record version, integration and hardware details if used.
- [Majercik et al., Dynamic Diffuse Global Illumination with Ray-Traced Irradiance Fields (2019)](https://jcgt.org/published/0008/02/01/): directional probe/visibility concepts for later lighting demonstrations.
- [Scaling Probe-Based Real-Time Dynamic Global Illumination for Production](https://research.nvidia.com/publication/2021-05_scaling-probe-based-real-time-dynamic-global-illumination-production): multiresolution probe-related work for later study.
- Further research candidates: sparse voxel octrees, 64-way sparse voxel trees, NanoVDB, Minecraft-style block light and palette encoding, Vercidium's ray-traced audio experiments, dynamic AABB trees, Morton addressing, voxel cone tracing and radiance cascades. Verify algorithm details and licensing before adopting code or making numerical comparisons.

---

**Foundational principle:** Make the elementary spatial operations cheap, predictable and correct enough that useful features become practical as a consequence of their efficiency. Build the evidence before coupling the result to an existing engine.
