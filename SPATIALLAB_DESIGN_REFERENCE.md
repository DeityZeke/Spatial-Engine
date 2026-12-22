# SpatialLab — Project Vision and Architectural Design Reference

**Revision:** 1.24 · 2026-12-22

**[Current spatial foundation](docs/SPATIAL_FOUNDATION.md)** · Spatial.Core.Next is the ordinary occupancy implementation. [Original Core](docs/SPATIAL_COMPATIBILITY.md) retains supported compatibility responsibilities. The [1D.3B.1 report](docs/Architecture-Review.1D.3B.1.md) supersedes earlier candidate wording.

**One ordinary spatial foundation.** Support applications with different ownership, resolution and representation requirements through a coherent engine. Keep deployment small and capabilities selectable. Independent implementations can coexist during evaluation. Preserve demonstrated requirements through measured transitions. The [owner direction](PROJECT_MEMORY/ENGINE_DIRECTION.md) distinguishes this objective from the current selection of implementations.

**Independent game applications.** Design the shared engine to serve both Windward (`games/Spatial.PlayableWorld/`) and a future voxel application (`games/Spatial.VoxelWorld/`) through independently chosen representations. Use separate Godot projects. Each owns its world, construction rules, destruction mechanics and presentation. Share runtime libraries, developer tools, profiling and environmental visualization only where the contracts fit. Defer the voxel project, including scaffolding, until the first environmental bridge is established and the application receives separate approval.

**Owner clarification · [Representation independence](#6210-representation-independence).** SpatialLab helps independently implemented systems locate, store, sample, publish and communicate spatial information. The game world, gameplay and simulations need no universal voxel model. Occupancy is one service. Environmental computation is one consumer track.

**Status** · Maintained principles through [Consolidation.2F](docs/Consolidation.2F.md). Compact remains installed. [Sorted adaptive L2](docs/Consolidation.1F-Decision.md) is the accepted ordinary experimental foundation. Keep Path C independent.

**Evidence boundary.** The [2E review](docs/Consolidation.2E-Decision.md) reconfirms the [principles audit](docs/Consolidation.2D-Principles.md). Compare equivalent services, including publication age, retained readers and complete update spikes. Geometry reuse, sparse support and immutable pages have bounded demonstrations. Direct and fixed alternatives remain controls. A storage crossover depends on the workload. Separate physical observables such as onset of circulation and arrival of heat. [Future thermal hypotheses](docs/THERMAL_REVISIT.md) remain untested.

**Ordinary ownership.** [Spatial.Core.Next](docs/Consolidation.2A-Architecture.md) was accepted with qualifications in 2A as the preferred ordinary migration candidate. Prefer one immutable view per consumer operation. Require explicit coverage and preserve evidence on incomplete results. Prefer direct region replacement for aligned edits and native batches for irregular terrain. Retain separate Uniform authority for inherited regions. Treat physical traversal budgets and historical logical inspection contracts separately. Carry [independent binary and compatibility limits](docs/Consolidation.2A-Compatibility.md) into module review.

**Optional detail.** Publish ordinary and finer authority together when both are used. Uniform sibling folding must remove shadowed assignments. Exact parent deltas can avoid descendant expansion on aligned roots. A coarse positive bit alone cannot establish a solid region. Keep positive, mixed and unavailable evidence separate. The [measured reader](docs/Consolidation.1G-Traversal.md) paid for distant information even without additional ordinary row fields. Verify both ownership and execution before making discovery universal.

**Logical resolution and physical ownership.** The [experiment](docs/Consolidation.1D-Architecture.md) demonstrates binary intermediate addresses and one explicit sub-metre exception without allocated siblings. An ordinary query must declare how it handles finer authority. A base mask cannot certify a refined ray or environmental sample. Keep independent axes, query acceleration, publication and history as separate costs. A compact record can still require expensive regional work.

**[Component isolation](docs/Consolidation.1E-Selection.md).** Treat staging lifetime, publication, directory and local representation as independent costs. Prefer direct compatible masks for aligned changes. Share discovery only with proof that represented membership, including unknown and refined evidence, remains valid. Match existence, quantity, prefix and ordered delivery to actual demand. Measure ownership after regrowth, complete consumers and output fidelity before migration.

**Ordinary ownership.** Distinguish transient bulk loading from sustained publication. Retire staging capacity separately from empty partition capacity. Compare original native paths as well as matched directories. Preserve signed logical addresses and coherent views across any future refinement. A consumer can reuse logical occupancy words while retaining its own environmental state and numerical rules.

**Scope:** Project identity, enduring principles, spatial model, component architecture, performance ambitions, potential consumers and research guardrails

**Relationship to existing documents:** Companion to the original v0.5 project proposal and the detailed component designs. This document expresses the clarified direction; checkpoint reports and source remain authoritative for what is actually implemented.

> **Space is implicit. Occupancy is sparse. Properties are sampled. Exceptions are stored. Simulation is selective.**
>
> **Scale as a consequence of efficiency.**

**Proposed refinement — preserve spatial economy across operations.** Test whether a compact representation can remain compact through traversal, modification, interaction and publication. Use the largest support that answers the request correctly. Introduce detail only where and while it is needed, before a local difference would be lost. Charge temporary expansion, reverse indices, maintenance and retained versions to the operation. Independent owners decide what detail their conserved quantities and observations require. [Sandbox.5D](docs/Sandbox.5D.md) supports this for aligned adaptive air-to-heat consumption. A uniformly detailed request and globally coupled preparation still have real costs. This remains a design hypothesis outside those measurements.

---

## 1. What SpatialLab is

SpatialLab began with a research question about whether octree-like organization could make spatial information exceptionally efficient to store, traverse, filter, retrieve and process. It remains an exploratory engineering project. Its direction is a lightweight substrate for large spatial domains, independently selected levels of detail and backing proportional to represented information. The final product and mix of consumers remain open.

The current shared addressing model uses a regular, implicit spatial lattice. Every legal address can be calculated. A location may identify a sample point, a region, a group of finer addresses, an optional component record or an evaluation service. Consumers can work in their own continuous coordinates and associate only their bounds or published observations with this index.

Logical regions can be grouped recursively. The purpose of those groups is to exclude irrelevant space, collectively accept relevant space, derive context, retrieve information efficiently and provide useful units of work. An octree is one established way of realizing that idea. It is not the project itself.

**SpatialLab is a spatial information engine that can use trees, not a tree engine that can store spatial information.**

The project should retain the useful properties of octrees, sparse grids and hierarchical spatial structures while remaining free to use simpler or more specialized storage and traversal techniques wherever they are advantageous.

Develop the substrate headlessly with independently usable components and consumers. Each consumer may choose a physical representation and use a hierarchy where it serves its workload.

## 2. Goals and measures of success

The project has two complementary objectives:

1. Establish a coherent spatial foundation suitable for many independent applications, from occupancy and ray queries to environmental fields, object membership and selective simulation.
2. Explore whether this foundation can achieve exceptionally competitive memory use, access latency, traversal, filtering, mutation, processing and scaling compared with established approaches.

Pursue competitive results against strong existing techniques and record where those techniques lead. An unfavorable result may identify which work dominates or where a simpler mechanism fits. Equal or slightly lower throughput may still be worthwhile when memory, correctness, update cost, integration or complete application efficiency improves.

Develop three activities together. Explore spatial mechanisms that could remove work or storage, build meaningful consumers that exercise the substrate, and use comparative engineering to test the actual costs and trade-offs.

| Area | Desired outcome |
|---|---|
| Spatial addressing | Predictable, inexpensive, backend-independent access to any supported location. |
| Storage | Actual backing proportional to useful information, rather than theoretical spatial extent. |
| Point access | Direct arithmetic and inexpensive lookup wherever possible. |
| Directed traversal | Skip irrelevant regions and resolve applicable hits without examining unnecessary cells. |
| Regional searching | Efficient rejection, collective acceptance, refinement, enumeration and aggregation. |
| Processing | Group compatible work, reuse shared context and avoid recalculating stable information. |
| Mutation | Change affected information without rebuilding or revalidating unrelated regions where safe. |
| Concurrency | Coherent independent readers, bounded writer costs and clear ownership. |
| Integration | Small understandable APIs, optional consumers and no mandatory unused subsystem cost. |
| Fidelity | Explicit exact, conservative, approximate and unavailable semantics. |
| Maintainability | The simplest sufficient implementation, with additional complexity justified by evidence. |

The ultimate comparison is not just nanoseconds per primitive. It is complete useful work per unit of CPU time, memory and engineering complexity.

## 3. The fundamental spatial model

This section describes the lattice service. Its binary levels constrain operations using that service. A consumer chooses how to represent the contents of an indexed region.

### 3.1 An implicit lattice, not an allocated point cloud

Imagine an enormous uniform point cloud arranged as a cube, with equal spacing between successive points along each axis. Every point could hold information about occupancy, temperature, light, flow, material or other components.

For a cube containing 1,024 locations per axis, there are 1,073,741,824 logical locations. There is no reason to allocate a billion objects or values merely to establish that these locations exist. Their addresses and spatial relationships follow from the configured lattice.

The same point cloud may support:

- A single global prevailing wind value.
- A horizontal cloud texture.
- A collection of occupied voxel blocks.
- A small set of local temperature exceptions.
- Several overlapping light influences.
- A sparse collection of active objects.

Only the information required by each representation needs physical backing.

### 3.2 Points and volumes are complementary interpretations

A mathematical point has no extent. A logical lattice cell has a finite spatial footprint. In a cell-centered interpretation, the cell center provides a sample point and the cell bounds provide its associated volume.

For a root with edge lengths `(Lx, Ly, Lz)`, binary logical depth `d` gives cell edge lengths:

```text
(Lx / 2^d, Ly / 2^d, Lz / 2^d)
```

A complete root contains `2^(3d)` cells at that depth. For a cubic one-meter root at depth 12, a cell is approximately 244 micrometers wide, comparable to the scale of a small grain of sand. At depth 30, one root has `2^90` possible finest cells. Neither statement implies a dense allocation.

A cell can describe a mountain at one resolution, a room at another, a cubic meter at another, or a tiny material volume at finer resolution. These need not be distinct architectural concepts.

From the applicable address and domain configuration, derive bounds, center, size, parent, child and same-level adjacency whenever cheaper than storing them. Locating actual neighboring represented cells across different refinement levels may still require an index query.

A sampled center value is not automatically a statement about the entire cell. A light observation at the center, a uniform temperature authority covering the cell, and an aggregate amount of water within the cell are different contracts.

### 3.3 Domain and address contracts

Preserve the backend-independent logical lattice established during R1:

- Signed coordinates and floor semantics for negative positions.
- Half-open ownership boundaries, with explicit handling of seams.
- Domain-local coordinates; world placement is a separate concern.
- Independently scaled root axes, including anisotropic physical dimensions.
- Binary logical depth, with odd and even levels supported independently of physical fanout.
- Explicit supported coordinate ranges, depth limits and overflow behavior.

The current lattice supports logical depths through 30. That is an established implementation contract, not a claim that unlimited precision or arbitrary scale is possible. Floating-point position conversion and exact integer addressing have different precision limits.

Multiple moving domains, world transforms and cross-domain queries remain future research. A locally addressed construction or container should ideally retain its internal spatial identity when its world placement changes; this must be demonstrated rather than assumed.

### 3.4 Distinguish the spatial quantities

| Concept | Meaning |
|---|---|
| Addressable space | All legal logical locations and volumes. |
| Represented space | Space described by explicit records, uniform authority, inherited defaults or procedural models. |
| Allocated space | Actual resident topology, values, indexes, descriptors and supporting storage. |
| Active space | Regions selected for a particular calculation or simulation update. |
| Influence space | Regions that may be affected by a source or changed information. |
| Requested space | Regions currently demanded by a consumer. |

These sets are not interchangeable. A tiny source can influence a large region while only a small fraction of that region is requested or actively maintained.

## 4. Hierarchical grouping: filter first, refine only where useful

### 4.1 Why octree-like organization matters

Group neighboring points into chunks. Group those chunks into larger chunks. Repeat at progressively coarser resolutions.

The result provides a means of excluding or accepting large groups without individually inspecting every point. A 64 × 64 × 64 group represents 262,144 potential finest locations. If a query can establish that this entire group is irrelevant, none of those individual locations needs examination.

The same organization supports batch processing and localized updates. A coarse group may share a value, a material, an influence, a processing cadence or an applicable calculation. Where its behavior is not sufficiently uniform, refine only the relevant portion.

The logical hierarchy is independent of physical storage. An octree advances one binary level; a 64-tree advances two. Direct coordinate prefixes, linear records, grids and other representations may describe the same locations without allocating every intermediate group.

### 4.2 Relevance is specific to the query

A group is not universally empty or irrelevant. A region with no solid occupancy can contain wind, light, sound, heat or water. A region with no light sources may receive light from elsewhere.

A summary must establish a fact relevant to a particular component and operation. Examples include occupied presence, full occupancy, local exceptions, source membership, conservative influence bounds, active work, uniformity or a valid aggregate.

For a geometric region query:

1. Reject groups proven disjoint or without relevant information.
2. Accept fully contained groups collectively where the requested semantics permit it.
3. Refine partially intersecting groups or groups whose summaries are insufficient.
4. Produce the requested exact or explicitly approximate results within the allowed work and output limits.

An exact enumeration must still produce each required result. A valid aggregate or presence proof may avoid that enumeration entirely. Independent component masks can reject candidates conservatively, but separate positive matches do not necessarily establish a joint match.

### 4.3 The one-word opportunity

A 4³ spatial group has 64 possible child positions, allowing one 64-bit mask to represent one binary predicate. An 8² horizontal group has the same property. This enables inexpensive zero/full checks, bit tests, intersections and rank indexing through population count when appropriate.

The design should aim to obtain useful filtering or routing work from a loaded word before another dependent memory access. However, bit operations alone do not guarantee fast complete traversal. Metadata, cache misses, geometry, mutation and output costs matter.

One word does not encode every component, every field value or every coverage state. Additional masks and summaries must earn their space and maintenance costs.

## 5. Logical spatial language versus physical implementation

**Derivable spatial information.** Regular arrangements imply dimensions, containment, addresses, neighbors, internal connections and possible traversal order. Derive these when measurement shows lower complete cost than explicit storage and upkeep. Keep explicit relationships where irregularity, movement, edits, exceptional connectivity or measured speed warrant them. Logical addressability, physical storage, simulation activity and publication are separate decisions.


Keep these responsibilities conceptually distinct. They are not a requirement to build five abstraction layers or mandatory interfaces.

```text
Implicit lattice and spatial addresses
       |
Logical grouping and spatial relationships
       |
Independently owned component information
       |
Optional query indexes and summaries
       |
Selective consumer processing and evolution
```

### 5.1 Select the simplest sufficient backing

| Information pattern | Potential representation |
|---|---|
| No explicit variation | No local backing; inherit or evaluate a provider. |
| Uniform information | One value with defined coverage. |
| Procedural information | Function and required parameters. |
| Simple axis variation | Independent one-dimensional arrays or a factorized field. |
| One local exception | Direct relative address, depth, operation and value. |
| Few local exceptions | Small contiguous owner-local records. |
| Sparse independent cells | Hash lookup or sorted spatial keys. |
| Dense bounded detail | Direct-indexed local arrays or packed columns. |
| Complex multilevel variation | Sparse hierarchy, possibly compressed or high-fanout. |
| Repeated information | Palettes, immutable shared patterns or subtree sharing. |

These are candidate techniques, not a required storage-mode enumeration. There is no mandatory progression through these modes, nor a requirement for automatic transitions between them.

An owner with one local operation should not require an allocated tree merely because its logical address is hierarchical. Conversely, a deeply branched region or an occupancy query involving long rays may genuinely benefit from hierarchy.

Design for the common case, support the exceptional case, and test the extreme case. Preserve general depth-30 addressing while measuring narrow physical representations for consumers whose configured operating bands fit them. Consumer profiles are opportunities for component-specific configuration and specialization. [Adaptive Operating Band proposal](docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md)

### 5.2 Established techniques worth drawing from

- Dense grids and sparse hashed bricks for inexpensive local access and neighborhood processing.
- Linear octrees, Morton ordering and sorted address ranges for node-free spatial storage and subtree enumeration.
- Path-compressed hierarchies for sparse deep routes; retain authored operation boundaries.
- Wide trees, packed child masks and parent-local records for fewer dependent reads.
- Adaptive radix techniques for representation capacity that follows actual population.
- Hierarchical grids and hierarchical DDA for coarse-to-fine ray traversal.
- BVHs, dynamic AABB trees and k-d trees for appropriate object and geometric queries.
- Sparse voxel DAGs and shared templates for repeated immutable spatial patterns.

No technique is assumed to be universally better than an octree. Choose according to observable costs and required semantics. A direct hash lookup is attractive for a known point but does not by itself provide efficient empty-space skipping along a long ray.

### 5.3 Separate authoritative data from optional indexes

The representation best suited to retaining information may differ from the representation best suited to searching for it. A component can retain contiguous values with a separate occupancy or influence index, if the index pays for itself.

Do not create a secondary index automatically. Include its build time, resident memory, invalidation, update and historical lifetime in the cost of using it. Authoritative data and indexes must agree at the selected observation boundary.

## 6. Components and independent ownership

### 6.1 Common space does not mean common storage

Spatial components share domain interpretation and logical addresses. Each component owns its authoritative information, storage, numerical operations, resolution, lifetime, update cadence and optional indexes.

For example, an occupancy component may use one-word masks and a wide hierarchy. Wind may use a texture or constant source. Temperature may use uniform regional values. Local flow may use sparse inherited operations. None needs to allocate the others' data.

Avoid a universal spatial node containing mandatory slots for every potential component. Avoid requiring occupancy to exist before an unrelated field can be sampled. Avoid introducing a traditional ECS, global scheduler or universal field manager as a prerequisite for simple spatial information.

### 6.2 Independent and explicit composition

Components can consume other providers through documented inputs, samples or immutable observations. They should not silently mutate another provider's authoritative state.

For example, water may sample wind, temperature and humidity to determine its own evaporation, accumulation or freezing rate. Clouds may sample heat, water and humidity to determine their own evolution. These interactions do not automatically require exact direct transfers between the components.

Where an application needs conservation, pressure, collision guarantees or coupled fluxes, the relevant simulation model must implement those requirements explicitly. Independent sampling is a useful approximation strategy, not a substitute for a conservation contract.

An omitted component should impose no mandatory per-cell storage, periodic polling or recurring dispatch. An installed but inactive component may retain intentionally paused state. Diagnostic visibility and visualization must not alter authoritative simulation state.

[Independent smoke](docs/Sandbox.6A.md) demonstrates a field that can advance using its own intrinsic rule and, where required, published occupancy alone. A source supplies quantity per time. The field owns accumulated quantity. Readers derive concentration using verified air volume and may project visual opacity independently. Keep escape, displacement, decay and retirement explicit. A coarse representation can preserve total quantity while shifting its spatial center. Verify both. Fewer records can still require more live storage once contacts and observation indexes are included.

[Extended accumulation](docs/Sandbox.6A-C.md) tests the distinction between lattice address and represented shape. An owner can combine compatible horizontal samples while retaining independent heights. Verify half-open extent, normal distance, face area, ownership, local reactivation and distribution loss on each supported shape. Spatial uniformity in one direction does not establish uniformity in another, and uniform regions may still exchange quantity. Keep logical identity, geometric membership and hydraulic connectivity separate in [future container research](docs/ENVIRONMENTAL_WATER_VOLUMES.md).

### 6.2.1 Spatial identity and field ownership

**Logical address.** A pointID identifies a bounded volume at a logical depth in its domain, even without a record. It can address a location, parent, child, storage or inheritance site, or a voxel for a consumer. Subdivision permits more information about already addressable space.

**Physical representation.** The lattice survives changes among octrees, Wide64 trees, microvoxel blocks, dictionaries, dense arrays, sparse directories, palettes, slabs and columns. A block implementation puts no microvoxel requirement on callers or unallocated addresses.

**Directional resolution.** Keep detail on the axes that vary. Test uniform cubes, horizontal or vertical slabs, columns, rectangles, axis and plane profiles, detailed blocks, procedural backgrounds and sparse overrides. In 6A-C horizontal condensation preserved vertical smoke detail. Test other fields independently.

**Altitude profiles.** Test inherited Y profiles for surface, above-obstacle, elevated and regional winds with band-specific speeds and directions. Compare procedural profiles with sparse terrain, fire, storm and obstacle overrides. AHFF.0 measured factorized fields. Altitude behavior remains a hypothesis.

**Logical volumes.** Consumers define membership across subdivisions, hierarchy levels and storage boundaries. Lakes, reservoirs, smoke layers, rooms, air passages, clouds, administrative and influence regions may use shapes, lattice ranges, compressed spans, capacity profiles, boundaries or sparse membership.

**Connectivity.** Try deriving block neighbors, consecutive profile layers, equal-pitch faces and regular mappings. Keep explicit links for irregular geometry, mixed pitch, transport rules or measured benefit. Count arithmetic, lookup, memory, repair and publication together.

**Activity.** Inherit verified backgrounds without physical records. Separate residency, transfer, sleep, publication and demand. Steady values can hide through-flow. Establish receiving detail before transfer. Prove retirement and preserve retained views.

**Independent physical responsibilities.** A physical phenomenon may stay active while the calculation determining its movement becomes inactive. Track structural changes (geometry and connectivity), movement-field calculation (pressure, velocity and momentum), transport, composition, sources and sinks, observation demand, publication and presentation independently wherever their dependencies permit. A steady ventilation field can still carry smoke, change local temperature and serve readers. A feedback path such as buoyancy can wake the connected movement calculation. Neither local convergence, a small aperture nor lack of observation proves global validity. Distinguish reusing a field from preparing a transfer operator, advancing inventory and retiring a reader's cache.

**Capacity.** Distinguish live information, reusable space, temporary retention, historical readers and reclaimable dormant memory. In 6A-C the owner retained about 2.76 MB at eight records. Measure repeated activation, long sleep and many independent regions before choosing a reclamation policy.

The section above supplies page 11 of the [maintained principles](SpatialLab-Design-Principles.pdf). The [build script](scripts/Update-DesignPrinciples.ps1) retains the [original source PDF](docs/sources/Design-Principles-original.pdf) with its content credentials separately. The expanded edition is a derivative. [Ventilation](docs/Sandbox.6B.md) restored one meter family while rebuilding over 21,000 contacts. Measure computational locality independently of shape. [Consolidation](docs/POST_SMOKE_CONSOLIDATION.md) proposes matched layout comparisons after baseline review.

### 6.2.2 Reactive worlds and moving domains

**Simplest sufficient model.** Start from the observable behavior and a competent simple control. Add simulation detail, precision or storage only for demonstrated value. Test the complete cost and credibility of the result in a persistent, reactive world.

**Behavioral fidelity.** Protect structure, state integrity and causal order. Define visual, temporal and numerical tolerances for each consumer. Label gameplay approximations. Require conservation and independent checks whenever the model claims them.

**Independent ownership.** Each consumer owns its intrinsic behavior, state, resolution, storage, cadence and publication. Request only sufficient committed observations. Define absence, zero, missing support and stale input. Exchange requires compatible boundaries and ledgers.

**Identity.** A pointID remains a stable local address in its domain. Logical volume identity, backing storage and moving content have separate lifetimes. A volume can overlap different world addresses over time. A transform can move local voxel geometry without rewriting those voxels globally.

**Motion.** Support static, expanding, contracting, translating, rotating and deforming volumes as research cases. Test splits, merges and nested independent domains. Treat coordinate parenting, overlap, ownership and physical attachment separately.

**Queries.** Publish broad-phase bounds and transform with the geometry version. Find candidate domains in world space and sample in local coordinates. Transform directions as well as positions and account for changing gravity-relative orientation. Test edits, entry, exit and separation with held readers.

**Transfers.** Define the transfer surface, frame, ownership transition and time for cross-domain exchange. Publish coherent revisions. Distinguish a mixed reservoir, an ordered segment, a moving distribution, a geometric domain and a propagating wind disturbance.

**Integrated test.** A moving ship has local voxel rooms, heat and smoke, a damaged hull admitting water, a chimney discharging into exterior wind and weather, and nested cargo or vehicles. Require independent state and observable continuity across domain boundaries.

These principles supply page 12. Moving domains remain future research. The [smoke experiment](docs/Sandbox.6C.md) tests optional influence. The [transport proposal](docs/ENVIRONMENTAL_TRANSPORT_NETWORK.md#emergent-reservoirs-and-moving-segments) owns the future segment comparison. No general reaction framework is implied.

#### Application inspirations and future tests

These are user-supplied inspirations for original experiments. They imply no knowledge of proprietary implementations.

| Inspiration | Observable test |
|---|---|
| Teardown | Excavate fine multi-material geometry locally. Verify separated voxel structures move independently. |
| Space Engineers | Move object-local grids across large distances. Verify local simulation continues as structures connect or separate. |
| Minecraft | Test simple addressing and low-cost local block rules for emergent interactions. |
| Historical RedPower and BluePower-style mods | Build multiblock fluid or gas containers and pipes. Test competing inlets, outlets, connected reservoirs, steam, resources and electrical energy distribution. |
| Valheim | Compare shelter and exposure under wind, wetness, heat and cold. Test smoke accumulation, ventilation and gameplay consequences. |
| The Legend of Zelda: Tears of the Kingdom | Test dry vegetation ignition with wind and updrafts, freezing, melting and conduction across materials. Change region, elevation, weather and time. |
| Physical simulations | Establish reference outcomes for heat transfer, fluid movement, atmospheric behavior, light propagation, material interaction, pressure, buoyancy and conservation. |

Candidate causal chains include fire spreading as vegetation dries in wind, heat melting ice into water, electricity interacting with conductive water, smoke escaping in wind or attenuating light, rain increasing wetness outside shelter and fire driving upward air movement. Measure delay, consistency after edits, resource use and discrepancy from the intended outcome. Preserve separate authority for material properties and interacting fields.

### 6.2.3 Environmental observations and transport

Keep the spatial foundation independently useful. Separate the meaning and units of an environmental quantity from its authority, update method, representation, observation, fidelity settings and application response. Validate optional mechanisms against reproducible coupled references. A coupled calculation may require shared state and an ordered integration interval even when observations and deployment are independently configurable.

#### Native background representation and inactivity

A domain can have authoritative state without records at each address. Decide independently what is supported, physically resident, active, observable, rendered and retained for history. Growing logical extent alone should require no corresponding growth in those sets. Declare authoritative inputs, zero or analytical defaults, coverage limits, events that activate destinations, conditions for stopping updates and separate proof for storage release. Unavailable data cannot inherit an unverified zero. Use the largest sufficient support, refine before committing a localized transfer and condense only if required gradients and future behavior survive. Demand can alter publication without changing the simulation clock. Count empty metadata, first use, reactivation and old-reader ownership. [2C examples and limits](docs/Consolidation.2C-Architecture.md).

**Optional external influence.** The receiver can operate without optional providers and owns the meaning of a reading. A provider can be analytical, scripted or simulated. Record its identity, version, support and age when relevant. Reject missing required evidence. On optional withdrawal resume declared intrinsic behavior. Removing an emitter ends its contribution. It does not erase accumulated heat or smoke.

**Proof before skipping.** Test an inactive region against all ways it can receive or retain state. A closed roof can leave an exterior plume. A steady inventory can hide through-flow. [2B](docs/Consolidation.2B-Ownership.md) demonstrates separate rates, explicit source registration and independent public clients. [Measured limits](docs/Consolidation.2B-Performance.md) distinguish a cheaper observation policy from exact work elimination.

[Sandbox.6D](docs/Sandbox.6D.md) exercised four different relationships. A source registered independent watts and smoke units per second. A published Celsius reading changed the smoke owner's intrinsic rise. Shared-face transfers withdrew and deposited the same smoke quantity. A separate carrier correction balanced air volumes. None required joint mutable simulation state. The two energy and quantity ledgers belong to their respective owners. Never count a temperature sample as transferred heat.

The [module audit](docs/Consolidation.1A-Dependencies.md) distinguishes independent owners from distribution boundaries. A velocity observation can influence another system. Using it to carry a conserved quantity also requires compatible face geometry, boundary conditions, volume balance and known validity. Keep the carrier proof separate from each receiver's mapping, stability and quantity ledger. Preserve independent current and retained reader needs. A spatial key needs a domain context even when a particular implementation stores that context separately.

The [three paths](docs/MICROVOXEL_FIRST_ARCHITECTURE.md) remain open. Virtual hierarchy, implicit regular interfaces and a sparse block store are testable physical choices. Keep all logical levels, independent pitch and independent directional variation available even where the storage omits intermediate nodes. Require [matched baseline evidence](docs/Consolidation.1B-Benchmark-Inventory.md) before reorganization.

Test suitability separately from availability. In [6C](docs/Sandbox.6C.md) the raw wind response could be sampled and preserved total smoke accounting while corrupting a uniform tracer. An independent consumer may need a different observation or a balanced carrier for the operation it intends. Keep missing support visible, bind topology-dependent inputs to compatible geometry and retain old answers for held readers. Define the acceptable age of each observation before reducing publication cadence.

### 6.2.4 Independent dimensions and work

**Identity and extent.** Identify the logical thing and the domain of possible addresses. A room, an influence and the material in a room can have different identities even at the same coordinates. A larger domain need not allocate another record.

**Coverage and residency.** Establish where an answer is known. Then decide which values need storage. Verified empty air can inherit zero. An unloaded building needs an explicit uncertainty policy. Storage may remain resident for history alone.

**Resolution.** Select spatial precision and directional precision independently for each owner. Refine ahead of a concentrated transfer. A fine opening may justify better face geometry without a faster clock for every surrounding field.

**Activity and operation.** Ask which records require work and which calculations each requires. Smoke may rise, spread, receive, drain and dissipate simultaneously. A heater can be off while a conductive face is active. A steady reservoir may still have flow.

**Cadence.** Choose when an operation next matters. Honor stability, causal ordering and source schedules. Publication and display clocks can differ from each other and from the time of the physical calculation.

**Observation and retention.** Define the requested output, freshness and lifetime of prior answers separately. Multiple readers may share a coherent immutable layout with independent changing values. Count pinned pages until the last release.

**Presentation.** Render, interpolate and smooth at the quality the audience needs. A visible static wall may require no update. A hidden fire still evolves. Validate geometry and conserved quantities before smoothing.

**Independent choices.** State real dependencies. Smaller cells can tighten an explicit step limit. A fast actuator can need a newer sample. Require evidence for coupling these eleven dimensions in each application.

These principles supply page 13. The [evidence index](docs/Consolidation.2D-Principles.md) distinguishes obligations from strategies.

### 6.2.5 State, operations and interactions

**Separate storage from execution.** One dense local brick inside a sparse directory can sleep, process a singleton, walk set bits or indices, run a dense loop or update an aggregate. Compare execution on the same storage before adding another backend.

**Index work without copying authority.** A record may appear on several processing lists. Consider dirty groups, active faces, local masks or scheduled transitions. Charge discovery, insertion, removal, deduplication, ownership and unused capacity.

**Native condensed operations.** A uniform proportional loss can act on a 100-unit inventory directly. Require equal laws and preserved later interactions. Spatially varying inputs, gradients, materials, localized receipts or differing boundaries may force expansion. Storage savings alone prove no execution savings.

**Sources and state.** Separate source identity, registration and current contribution from accumulated state, optional attribution and derived influence. Removing a torch can end its direct light and future input while deposited heat and emitted smoke persist.

**Evolving regions.** A disturbance can grow along accessible paths, move, refine, exchange, split, persist and retire. A stable identity can cover disconnected subsets, fine boundaries and condensed interiors. Add a region owner only where membership, accounting or queries justify its maintenance.

**Interaction.** Overlap, physical exchange, logical connection, simulation ownership and storage merging are separate decisions. Rooms may exchange heat through a doorway. Two reservoirs may have several ports while retaining their own contents and histories.

**Active interfaces.** Assign each internal transfer one owner and equal opposite postings where conserved. Wake both endpoints on relevant changes. Derive regular neighbors where sufficient. Preserve overlap, barriers, supply and order on irregular seams.

**Bounded selection.** Compare simple alternatives against the same service. Measure preparation, change, sampling, tail latency and complete live and historical ownership. Find observed break-even points. Retire a failed mechanism after bounded corrective work.

These principles supply page 14. See the [thermal region proposal](docs/THERMAL_REGION_RESEARCH.md) for competing hypotheses.

### 6.2.6 Validity, timing and significance

**Acquire enough once.** Choose a point, classification, word, resolved handle, local batch, immutable region or analytical value. Sixty-four quarter-meter cells can share one meter of support only where the geometry contract is identical.

**Validate reuse.** Include geometry identity, coverage, scale, inherited authority, material and boundary rules, source and provider revisions, numerical policy and valid time when applicable. Charge first fill, retained storage, invalidation and later samples separately.

**Discover new paths.** An existing influence list cannot identify every newly opened route. Inspect changed cells, potential contributors, adjacent faces, spatial ranges and reverse dependencies. Continue until unchanged summaries or independent support prove a safe stop.

**Know when to rebuild.** A distant edit may spare a verified local neighborhood. A directional wake, connected reservoir or global correction can have long reach. Preserve a coherent full fallback when dependency evidence is incomplete.

**Deferred evolution.** Store reference state and time, parameters, validity and next transition for an exact analytical law. Integrate fixed-rate filling or exponential loss only over valid intervals. Reconcile before interaction or input change and expose catch-up cost.

**Causal limits.** Preserve transfer timing, input history, event order, historical observations, stability and balances. Advancing less often, solving analytically and publishing less often are independent changes with distinct proofs.

**Significance.** Distinguish mathematical presence, numerical resolution, simulation impact, gameplay relevance and visibility. An invisible diffusive tail can carry measurable inventory or trigger first arrival. Evaluate local error and cumulative domain error over time.

**Charge every loss.** Separate physical loss, boundary export, cessation of input, roundoff and intentional removal. Track deferred and conservatively aggregated quantities as retained information. Declare approximation bounds. A display threshold cannot erase authority.

These principles supply page 15.

### 6.2.7 Sufficient detail and shared authority

**One identity, many roles.** A PointID denotes a bounded volume at its logical depth. It can be an address, parent, child or consumer voxel and inherit information without a stored node. A microvoxel interpretation is optional.

**Largest sufficient representation.** Begin with the largest unit preserving the required service. Refine only where needed. Condense again when fidelity allows, even above the initial operating resolution. Keep logical addressing and future edits valid.

**Share nonzero information.** A thousand locations may share one authoritative solid, temperature, wind band, accumulated layer or reservoir. Apply a common operation once where valid. Preserve quantity, weights and exceptions through every split and merge.

**Variation drives detail.** A full region can be uniform. One opening in an empty region can determine transport. Equal occupancy can require different storage. Compare actual distributions, operations and fidelity.

**Choose each axis.** Cubes, rectangular cells, horizontal slabs, vertical columns, thin boundaries, altitude bands and arbitrary bounded supports are valid designs. A particular reader may accept only aligned cubes.

**Prepare the receiver.** Before averaging an incoming front, source or boundary transfer into a coarse volume, check for lost detail. Refine its receiving support first if needed. Test peak, arrival and conserved total separately.

**Independent scales.** A four-meter air cell may influence many quarter-meter heat cells. Heat may affect the coarser air owner. Declare samples, overlap weights, shared faces, contacts and observation times. Balance transfers exactly where required.

**Declare what is known.** Empty, zero and inherited can be known. Unavailable data may leave an answer unresolved. Invalidated, stale, disabled and absent providers have different meanings. Storage absence alone proves none of them.

These principles supply page 16.

### 6.2.8 Sources, time and fidelity

**Register effects independently.** A torch may register with heat, light and smoke. Removing it stops future input. Keep accumulated heat and suspended mass until transport, losses or explicit removal account for them.

**Advance by operation.** A steady layer can pass mass through its boundary. A cooling body can be motionless. Distinguish resident, populated, changing and active. Prove safe sleep per operation and preserve a wake path for new inputs.

**Allow analytical authority.** A rule may define a wind profile, rotating influence, distance falloff or fill level. Advance predictable temperature or dissipation over elapsed time only within the law's validity interval. Split at events.

**Separate clocks.** Separate time, advancement, geometry events, source updates, publication, sampling, retention and rendering. Synchronize regional clocks when interaction requires it. Define freshness and account for delayed work.

**Respect travel time.** Proposed connected reservoirs may share interior inventory, changing capacity, inlets, outlets and local detail. Preserve split, merge and re-expansion. Reject instantaneous mixing if gradients or propagation matter.

**Distinguish motion.** A translated domain, transported inventory and moving influence are different. A vehicle or ship may carry a local frame. Moving containers and moving simulations remain proposals pending boundary and history tests.

**Test each promise.** Require structural correctness and the agreed conservation laws. Check numerical error, behavioral fidelity, presentation and computational cost independently. Believable gameplay can justify simpler physical models.

**Measure the whole path.** Include conversion, acquisition, contacts, sampling, edits, reconciliation and held views. Compare competent simple alternatives. Switching between dense, sparse, shared or procedural forms also needs repeated transition, stability and peak ownership tests.

These principles supply page 17. The original ten pages retain their numbering and date. Sections 6.2.1, 6.2.2 and 6.2.4 through 6.2.11 supply the ten appended pages.

### 6.2.9 Preserving ordinary execution

**Price the unselected path.** Measure the existing workload before and after adding an optional capability. Leave the new capability disabled for that comparison.

**Separate recurring costs.** Distinguish construction, storage, selection, work per interaction, publication and retained observations. Include the complete consumer cost.

**Share where it works.** Prefer one calculation when it preserves clarity, behavior and speed. Verify how the runtime executes a shared helper in a heavily repeated operation.

**Protect specialization.** Keep measured hot paths direct when necessary. Bound any duplicated logic and check both paths against the same ordered numerical reference.

**Preserve history.** Keep an independently executable strong historical control alongside the current implementation. Compare each with the proposal under matched settings.

**Measure execution directly.** Identical work counts, allocations and outputs can hide changes in calls, data movement or code layout. Time the common case independently of profiling.

**Exercise the lifecycle.** Test initial formation, established and dense states, edits, inactivity and recovery. Separate scheduled update spikes from amortized cost.

**Record the limits.** Preserve failures and unstable runs. Repeat on the intended runtime before generalizing a result across build settings, machines or host applications.

These principles supply page 18. [Regression.1](docs/Regression.1.md) records the motivating transfer experiment.

### 6.2.10 Representation independence

**Start with the physical world.** Describe the game environment independently of its index. Shared spatial infrastructure supports addressing, discovery, queries, sampling, storage, publication, observation and communication. A voxel game or universal discretization is never required.

**Assign distinct responsibilities.** Addresses name locations. Indexes find relevant data. Storage retains it. Simulation evolves it. Sampling answers requests. Translation converts compatible quantities. Publication fixes a consistent view. Distribution selects recipients. Presentation renders it. These roles may share code.

**Index external information.** A record may carry a value, mask, inherited value, aggregate, override, identity, external reference, analytical parameters, immutable observation or evaluator. Keep the simplest representation that meets measured fidelity, cost, scale and interoperability needs.

**Choose four resolutions independently.** Index a river every 64 m, store spline controls about 10 m apart, solve hydraulics over 25 m sections and evaluate a continuous surface. A pressure solver may align several grids. Mark direct, evaluated, interpolated, inherited and aggregated results. Finer queries cannot create resolved detail.

**Let consumers own their models.** Compact masks, trees, microvoxels, sparse records and cuboids are optional tools. Meshes, graphs, analytical or procedural functions, particles and mixed models can supply the same kind of observation. A consumer may work entirely outside spatial storage.

**Communicate the required quantity.** Point, area, ray, direction, surface, integral, gradient, neighborhood and change queries have distinct meanings. A sampled velocity may guide a tracer. Integrated loading, conservative energy exchange and coupled pressure constraints need their own contracts.

**Reuse valid access.** Discover when necessary. Retain coherent views, associations, direct indices, immutable buffers, batches or shared fluxes while valid. Avoid repeated routing, copying, serialization and translation. Simulation, sampling, capture, publication, observation, distribution and coupling may run at different rates.

**Share volume identity selectively.** Common bounds, geometry, contacts and structural revisions can serve independent channels. Each owns its support, storage, behavior, resolution, connection semantics, activity and publication. Grouping a solve need never merge physical owners.

These principles supply page 19. This owner clarification preserves the original discovery and traversal goals. The responsibilities describe choices, without requiring a common record layout, registry, provider hierarchy, event bus, dependency manager or one project per role.

One room could host a water surface, pressure grid, smoke particles, thermal compartment and acoustic portal graph. Wind may be factorized, light evaluated from probes, rays or surfaces, navigation carried by a mesh, NPC awareness obtained from object queries, territory drawn as polygons and population summarized statistically. Networking may consume spatial interest and change observations. A renderer can interpolate a visual field while a gameplay system requests an aggregate danger estimate. Neither acquires authority over the source.

Apply operations by channel. A bridge exchanges across a boundary. Aggregation summarizes state. Logical merging changes identity and physical merging changes ownership or backing. Temporary solver aggregation shares a constraint calculation. Splitting separates owners or calculations. Subdivision adds detail and condensation removes redundant representation subject to the channel's evidence and mutation guarantees. Preserve compatible state and invalidate prepared access on changes to its dependencies. A channel need only implement meaningful queries.

The principles define design choices. [Demonstrated capabilities and limits](docs/Consolidation.2F-Inventory.md) are implementation-specific. Predictive receiving refinement, immutable page sharing and anisotropic layers have bounded experimental evidence. The [research index](docs/RESEARCH.md) distinguishes future models.

**Design inspirations.** Teardown suggests fine destructible geometry and moving constructions. Space Engineers suggests large independent frames. Minecraft and its modifications suggest simple interactions, connected inventories and custom containers. Valheim suggests readable smoke, warmth, shelter and weather. Tears of the Kingdom suggests emergent wind, elevation, heat and material interactions. SimCity and GlassBox suggest route-based aggregate movement. Physical simulations provide behavioral controls. These are desired classes of experience for convincing, persistent interactions at game scale.

### 6.2.11 Authority and prepared observations

**Name the owner.** SpatialLab or an independent system may own persistent information. Consumers may change how they obtain it without changing its storage, evolution or governing simulation.

**Prepare only useful information.** Derived observations can include cached values, sampled fields, aggregates, translations, classifications and prepared query state. Generate, retain, subdivide, condense, replace or invalidate them independently where their contracts permit.

**Declare the request.** Consumers choose observation type, spatial resolution and footprint, frequency, freshness, precision, acceptable approximation, historical consistency, availability and coverage. Preserve missing information explicitly.

**Match meaning and revision.** An exact current request requires compatible current data. Supply older, approximate or coarser observations only by agreement. Identify the provider, channel, support, sampling rule and dependencies. Keep promised historical observations coherent.

**Separate observation operations.** Exact compression preserves all represented information in less storage. Caching retains evaluated results. Materialization prepares explicit data for access. Observation aggregation summarizes a region at declared detail.

**Retire safely.** Observation retirement discards reproducible derived information. Preserve authoritative information, separately owned persistent state and all retained readers. Release backing only after its final user has finished.

**Protect physical history.** Physical aggregation combines authoritative records. Physical condensation reduces authoritative detail. Reconstruction derives a finer representation from what survives. Require separate evidence of conservation, local accuracy and restart behavior.

**Keep direct access available.** A caller can already possess suitable data or know its expected demand. Measure preparation, accounting, refresh, retention and retirement together. These responsibilities impose no universal manager, registry, event system or dispatch path.

These principles supply page 20. They extend [representation independence](#6210-representation-independence). Shared addressing does not require a common cache, dependency graph, provider hierarchy or additional backend.

### 6.3 Share mechanisms after demonstrated need

Potential reusable primitives include signed owner keys, coordinate-prefix tests, packed mask/rank indexing, immutable partitioned directories, packed record ranges, contextual indexing and change identities.

Share such mechanisms where multiple actual consumers require compatible behavior. Do not extract a generic framework merely because two experiments look superficially similar. Occupancy authority, flow operation composition and material-specific numerical rules remain component-owned.

Keep supported runtime, experimental runtime and historical/reference implementations distinguishable. Before removing or moving older implementations, establish dependency reachability from supported public APIs and preserve reproducible evidence.

## 7. Query and observation contracts

| Operation | Intended approach |
|---|---|
| Point sample | Derive the applicable address; directly resolve the relevant provider or backing. |
| Cell-center sample | Resolve the defined center at the requested logical footprint. |
| Ray / directed query | Skip known irrelevant intervals, descend only where required, use local masks or direct traversal. |
| Region classification | Reject, accept or refine groups according to geometry and component evidence. |
| Presence / any-match | Stop when sufficient positive proof is established; require complete relevant coverage for a negative proof. |
| Enumeration | Discover relevant records and emit bounded results in the documented form. |
| Aggregation | Use valid uniform authority or summaries; refine when the requested aggregate cannot be established. |
| Nearest / object search | Use distance bounds, membership indexes or suitable geometric accelerators. |
| Neighborhood processing | Derive same-level addresses and obtain actual neighboring values at the necessary resolution. |
| Bulk sampling | Share context and setup, use contiguous backing and caller-owned bounded outputs where useful. |

Ray traversal is a first-class objective, not an optional afterthought. For known-empty coverage, skip as far as the proof permits. For completely occupied coverage, resolve applicable hits analytically where possible. For mixed local coverage, inspect the necessary cells using an efficient physical layout. Distinguish a verified candidate from a verified closest result; an unavailable earlier interval may invalidate a closest-hit claim.

Unknown, unavailable, absent, inherited, known empty and explicit zero are not interchangeable. For example, no residual record means inherit prevailing velocity, not calm. A missing occupancy provider is not proof of clear space.

Keep query footprint, inspection depth, work limit and stopping reason distinct. Exact queries may return unresolved when their available coverage or budget is insufficient. Approximation must be explicitly selected and characterized.

## 8. Granularity, inheritance and numerical meaning

A provider can have independently selected backing resolution, logical ownership, maximum refinement, consumer sampling depth, query inspection limits, processing granularity, publication cadence and numerical precision. These may have component-specific compatibility constraints; independence does not mean every combination is valid.

A uniform value may cover a huge number of addressable cells. Finer queries do not manufacture additional detail. A sampled field may provide representative values, while another component supplies region-wide authority or aggregates.

Distinguish intensive properties (e.g., temperature or density) from extensive quantities (e.g., total mass). Aggregating the latter generally requires accounting for volume, coverage and overrides. A center observation does not provide an exact volume average.

Local information can include inherited values, additive corrections, absolute replacements, explicit suppression and other operations defined by the component. Missing information must have a documented interpretation.

Physical compression is exact only if it preserves the required observable behavior, including future edits and numerical order where those form part of the contract. Two values that match today may have different meanings tomorrow: an absolute override equal to a prevailing value does not necessarily follow a subsequent prevailing change.

In current AHFF, residual operations must match or refine prevailing ownership, and fit its configured maximum residual depth. Authored additions compose coarse-to-fine with Float32 rounding at every additive step; an absolute operation replaces the inherited velocity. These are current flow contracts, not mandatory semantics for every component.

## 9. Influence, propagation and overlapping information

A component's information can affect spatial locations outside the location where it originates. A light source is a useful example: a source may be represented by one record yet illuminate many regions. Multiple sources can overlap, and obstacles may alter their influence.

Potential strategies include direct evaluation from sources, source membership lists, cached observations, analytically inherited regions, adaptive sampled fields and actively propagated state. Select the least expensive sufficient strategy for the required fidelity.

For a bounded light influence, group-level tests can reject distant regions, accept useful candidates and refine boundaries or occlusion. If a source changes position, its previous and new influence regions identify candidates for invalidation or refresh. This is only sufficient when the influence model supports such bounds; indirect propagation may require a broader dependency frontier.

Where influences overlap, the component defines the applicable composition rule. Source count and source intensity do not by themselves determine final illumination. Occlusion, medium properties and scattering may matter. Lighting, acoustic and fluid models should retain their own semantics.

Do not confuse spatial ownership with physical barriers. Influences and transport may cross owner, chunk and domain boundaries under explicit rules.

The aim is not necessarily to maintain every influenced location. If a source affects a million logical cells but consumers request only a hundred samples, direct or demand-driven computation may be cheaper than eagerly propagating a million values.

## 10. Selective processing, preparation and time

### 10.1 Group work where behavior is equivalent

Spatial grouping is useful for processing as well as searching. A broad uniform region might be updated collectively, with finer processing near sources, transitions or disturbances. Stable regions may require less frequent work than rapidly changing ones.

Collective updates are appropriate only when the numerical model and required error tolerance permit them. Uniform values alone do not establish equivalent evolution: different neighbors, exposure, materials or boundaries can produce different results.

For active evolution, investigate bounded active-region sets, dirty groups, local neighbor/frontier expansion, shared context and adaptive refinement or collapse. Cross-owner transport and boundary conditions must be explicit. Do not begin with a dense global solver merely because the lattice is logically dense.

### 10.2 Verify → read → cache

Use direct computation as an independent reference. Prepare or retain information only when demand, validity and reuse make that worthwhile. A prepared region can be cheaper than millions of repeated rays; a cache can also cost more than direct computation when observations change continuously.

Cache dependencies must cover the relevant source, spatial membership, sampling resolution, inherited authority, provider state, numerical policy and time. Unchanged child backing does not establish unchanged resolved values if an inherited value or external provider changes.

Exact reuse and held-time approximate observations are different contracts. Include preparation, refresh, invalidation, fallback, memory and consumer processing in comparisons.

### 10.3 Independent rates and time

A consumer's integration rate, source evolution rate, sampling rate, cache refresh rate and publication rate need not be equal. Time is an independently supplied input that providers may sample. Pause, slower time and fast-forward should be handled through explicit time semantics rather than forcing every component to share one step rate.

Underlying solvers or schedulers may still require explicit time steps and stability limits. Mixed-rate observations and delayed correction are acceptable when the application selects that fidelity and its error is understood.

## 11. Mutation, publication and lifetime

The established direction is independently owned mutable construction or staging with coherent immutable observations. A serialized writer can prepare an update, validate the affected information and publish a complete replacement. Readers may retain earlier views while unchanged backing is shared.

Aim for localized changes: copy or reconstruct only the relevant record range, owner, directory partition or hierarchy path. Derive summaries bottom-up as appropriate. Keep the authoritative information and its required indexes consistent at publication.

Validation should be proportional to actual dependencies wherever possible. A terminal value change need not logically affect unrelated sibling branches. An ancestor change may affect many descendants. A prevailing-source replacement may change additive values across multiple owners. Optimization must preserve intermediate validity, batch order and failure atomicity.

Do not assume an immutable reference implies all dependent resolved values remain valid. Preserve context and backing lifetimes, and avoid recycling physical slots while retained readers can still observe them.

Measure mutation-to-visible latency, sustained allocation, GC pauses, latency tails, retained backing, reader throughput and synchronization. Include validation, directory reconstruction and index refresh in the complete operation. Compare current-state-only and retained-history implementations under their declared ownership and lifetime guarantees.

Keep localized changes and observations expressible in the spatial substrate. Hosts and optional adapters own broader delivery, subscriptions, networking, scheduling and replay policies.

## 12. Potential consumers and applications

These are directions in which the substrate could be useful, not a commitment to implement every full subsystem in SpatialLab. A consumer may be a provider, a laboratory demonstration, a library module or a future host integration.

| Consumer | Potential use of SpatialLab | Important independent responsibilities |
|---|---|---|
| Occupancy and terrain | Sparse solid regions, ray obstruction, classification, counts, placement, material boundaries. | Geometry fidelity, solid/empty/unknown authority. |
| Physics and collision | Broad-phase candidates, spatial membership, swept queries, voxel or geometric obstruction. | Narrow phase, rigid-body dynamics, contact and response. |
| Wind and airflow | Prevailing flow, textures, shelter, local deviations, ventilation, prepared samples. | Flow evolution and physical or approximate obstacle interaction. |
| Weather and clouds | Horizontal fields, altitude bands, humidity, clouds, heat, sampled interactions. | Weather-specific formation, dissipation and evolution. |
| Thermal information | Uniform temperatures, local sources, boundary gradients, coarse/fine heat sampling. | Appropriate thermal evolution, conduction and conservation if required. |
| Water and currents | Ocean prevailing flow, rip currents, rivers, streams, waterfalls, dynamic containers. | Independent water presence, volume, pressure, temperature, transport and conservation requirements. |
| Lighting | Source lookup, bounded influence, occlusion, overlapping contribution, light probes. | Lighting model, attenuation, radiance and rendering. |
| Sound and acoustics | Spatial source search, obstruction, reflection candidates and listener-dependent observations. | Acoustic propagation, reflections, attenuation and audio processing. |
| Semantic volumes | Overlapping tags and rules from country to room, biome, cleanliness, wealth or PvP zones. | Region identity, overlap, precedence and application rules. |
| Object membership and AoI | Chunk-local entity lists, regional or nearest queries, changed membership, near/far interest. | Entity identity, network policy, delivery, replication and lifecycle. |
| Construction and moving domains | Local material volumes, placement, spatial containers and domain-relative addressing. | Transforms, domain transfers, structural or gameplay rules. |
| Navigation and connectivity | Occupancy and traversability evidence, neighborhood or region relationships. | Path planning, agents, costs and movement policy. |

Examples of composition are optional: occupancy can supply obstruction to lighting and wind; water may use sampled atmospheric conditions; lighting may sample water optical properties. A combined scenario explicitly declares its inputs and consistency requirements.

The project remains headless-first. Godot hosts laboratories and presents results through the same spatial contracts as other consumers. Other host integrations can follow their own application needs.

### 12.1 Integrated spatial sandbox

Develop a cohesive, Minecraft-like interactive world alongside independent consumer test rooms. The rooms isolate one behavior and the world exposes coupled workloads, costs and limitations as consumers mature. Start with a small, navigable environment and editable blocks. Measure navigation, occupancy queries, edits, localized mesh refresh, rendering and consumer updates as real workloads.

SpatialLab owns occupancy and supplies applicable component information. Godot hosts navigation and presentation. Surface geometry, meshes, rendering inputs and prepared observations are derived from acquired spatial state. Keep occupancy edits with its authoritative writer.

Wind and active-flow visualization provide the initial consumer candidates. Clouds, weather, light, water, heat, sound, semantic volumes and object membership are future additions to evaluate progressively. The first world is scoped to research instrumentation and depends on its own checkpoint brief. [Post-AHFF.3A sequence](PROJECT_MEMORY/HANDOFF.md#next-development-sequence)

Sandbox.0 is the accepted starting world. Develop the sandbox as a continuing research instrument alongside isolated laboratories. Prioritize concrete requirements exposed by practical consumers and larger-scale validation. Pause speculative occupancy representation work. Preserve existing experiments and their findings for reconsideration when a consumer exposes a requirement or a scale screen reveals a material cost. Demonstrated correctness defects and practical bottlenecks remain valid investigation targets. [Sandbox.0](docs/Sandbox.0.md) · [WSVT.0](docs/WSVT.0.md)

[Sandbox.2](docs/Sandbox.2.md) demonstrates a read-only composition. Bind published occupancy and active flow once, then request velocity and resolution status at each position. A proved obstruction suffices for binary attenuation. Closest distance still matters for steering and editing. Revisions are local to each authority. This result leaves stronger coupling, evolving write-back and conservation open. [Example](docs/Responsive-QuickStart.md)

[Sandbox.3A](docs/Sandbox.3A.md) adds an independently owned evolving thermal reference. A heater controls future input. Transferred energy belongs to the field. Physical evolution uses a stable timestep independent of read or publication frequency. A bounded dense array shares the signed coordinate convention without requiring occupancy traversal. [Sandbox.3B](docs/Sandbox.3B.md) explicitly maps a captured occupancy view to local thermal properties. Ideal interface edits alter future exchange. Material replacements account for signed exports and imports. Each thermal publication retains its own temperature conversion context.

**Optional local detail.** Each field can choose coarse, uniform or analytical background information and finer explicit detail where geometry, physical behavior or the application requires it. Maximum address depth sets available precision. Storage allocation, normal operating resolution and simulation frequency remain independent. Different fields can resolve the same location at different scales. Ordinary readers should get the applicable local result and valid coarser aggregates without knowing storage layout. Refinement and condensation must preserve declared semantics.

Separate structural refinement, gradient-driven refinement, explicit consumer requests, simulation activation and sleeping, observation demand and publication frequency. [Sandbox.3C](docs/Sandbox.3C.md) tests only structural and fixed requested detail at a single subdivision. Its conserved exchanges still show local profile error. The experiment establishes no need for a general adaptive tree.

**Environmental dependencies in [Sandbox.5C](docs/Sandbox.5C.md).** The [audit](docs/Sandbox.5C-plan.md#design-and-dependency-audit) separates the occupancy publication, air preparer, rate snapshot, thermal authority and observer. A source owns future power. Only heat owns deposited energy. Thermal code accepts absent flow or signed subfaces with a geometry identity and declared pitch. Only the fixture references the [5B](docs/Sandbox.5B.md) producer. Heat topology changes require fresh donor bindings and stability checks. They leave the air solution intact. Changes to geometry invalidate old rates. Unknown material coverage rejects the transition. The measured heat prototype still rebuilds all resident contacts, scans leaves and copies snapshots. Its implicit background assumes known homogeneous air. The port control retains a complete partition and eager face lift. [Persistent transport](docs/ENVIRONMENTAL_TRANSPORT_NETWORK.md) remains a proposal.

## 13. Performance ambition and external competitiveness

We want to know whether our results can beat other approaches on memory, throughput, latency, filtering, traversal, retrieval, mutation and scaling while remaining clean and maintainable.

Competitive performance is a research objective. Claims apply to the implementation and conditions actually measured.

### 13.1 Desired scaling properties

| Variable that grows | Desired response |
|---|---|
| Empty spatial extent | No mandatory backing proportional to empty volume; avoid traversing every empty cell. |
| Logical resolution | Cost follows represented detail and relevant query work, not maximum depth alone. |
| Resident unrelated information | Local access should suffer as little as practical; cache and directory costs remain measurable. |
| Information density | Use compact dense storage where sparsity becomes more expensive. |
| Component count | Pay for applicable installed information and work, not every hypothetical component. |
| Consumer demand | Reuse compatible observations when cheaper than independent recomputation. |
| Local mutations | Avoid unrelated reconstruction, validation and index maintenance. |
| Historical views | Share unchanged information and bound retention costs. |

No implementation can store arbitrarily many independently varying values in constant memory or enumerate unlimited results in constant time. These are scaling objectives, subject to actual information content, query guarantees and hardware.

### 13.2 Comparative evidence

Label each comparison by the source of its baseline.

| Baseline | What the results establish |
|---|---|
| Earlier SpatialLab configuration or revision | Progress, regressions and trade-offs within the project. |
| Project-authored conventional control | Performance against a conventional technique implemented for the project's fixture and specified contract. |
| Independently developed external implementation | Performance against that specific implementation under documented workloads, configurations and comparable guarantees. |

Suitable external comparison families include optimized dense and sparse grids, compact octrees and wide trees, OpenVDB/NanoVDB-style volumetric traversal, OctoMap-style occupancy, voxel hashing, sparse voxel DAGs and optimized geometric accelerators such as Embree for applicable ray workloads.

These are reference techniques and implementations to consider, not mandatory dependencies or a claim of equivalent functionality. A voxel closest-hit query and a triangle intersection query require care before comparison. A static read-only structure and a mutable retained-view structure solve different lifetime problems.

Compare equivalent spatial resolution, geometry, output guarantees, precision, coverage, mutation semantics, hardware and workload. Record implementation/runtime and interop differences. Include a credible optimized baseline rather than deliberately weak controls. Preserve both wins and losses.

### 13.3 Measure complete useful work

Measure complete consumer steps, including lookup, ray and region work, physical reads, output production and update-to-observation cost. Record latency tails, CPU time, allocation throughput, GC pauses, actual resident and peak memory, historical retention, fidelity and implementation complexity.

Use deterministic fixtures and independent correctness expectations, representative coherent and shuffled access patterns, sparse and dense scenes, changing and static workloads, and separate controlled-runtime and ordinary-runtime measurements when useful. Keep diagnostics outside canonical timing. Record enough raw evidence to reproduce the result.

The strongest optimization may eliminate a query entirely. Reusing verified geometric observations for thousands of particles can be more valuable than marginally accelerating each ray. This is why integrated consumers matter.

### 13.4 Scale validation

**Develop small. Validate large. Investigate extremes selectively.**

| Scale | Purpose |
|---|---|
| Standard | Ordinary correctness, development and representative consumer performance. |
| Large | Bounded validation of foundational decisions and their scaling assumptions. |
| Extreme | Explicitly justified capability boundaries, pathological behavior and scaling limits. |

Screen each foundational decision at least once at a meaningful larger scale where applicable. Reuse deterministic fixtures and vary the dimensions that test the hypothesis, such as addressable extent, residency, locality, traversal length, heterogeneity or distributed work. Hold resident information and demand constant for an extent-independence test. Distribute activity and accesses to test general large-world traversal. Apply this policy to occupancy, wind, active flow and future consumers including lighting, weather, water and tagged volumes.

A larger-scale screen can reveal a regression or reversal. Establish repeatability when the result will drive a decision, under matched authority, ownership and workload. An unfavorable result calls for review of the relevant assumption and its practical consequences. [Research roadmap](PROJECT_MEMORY/FUTURE_RESEARCH.md#immediate-sequence)

[Sandbox.1B](docs/Sandbox.1B.md) separates empty extent, long traversal and distributed residency. Its measured 1,000× addressable scale did not change local demand. Long rays still crossed directory entries and a conventional published control exposed bucket-copy growth. Keep these tests separate when evaluating other consumers.

[Sandbox.1B-M](docs/Sandbox.1B-M.md) was accepted at `fcd137b` and separates occupied cells, represented bricks, partition distribution and historical sharing. Compare equivalent ownership graphs. Tracked backing omits metadata and can rank representations differently from live managed readers. Simple adaptive storage can reduce frozen reader cost. A change to the provisional Compact default requires a matched consumer.

## 14. Evidence through AHFF.3A

The following summarizes selected project measurements through the accepted AHFF.3A foundation. The checkpoint reports establish their conditions and limitations.

| Campaign | Established direction | Representative internal evidence |
|---|---|---|
| R1 occupancy | Independent lattice, sparse voxel representations, exact queries, immutable publication and selected public profiles. | R1.6 long sparse late-hit: brick grid 302 µs, octree 2.72 µs, 64-tree 1.69 µs. |
| R1 publication research | Share unchanged backing and localize directory replacement. | R1.7H4 fixed local native edit at 65,536 roots with held views: flat 7.06 ms vs Hash256 6.59 µs. |
| R2 wind | Independent sources, optional occupancy-aware shelter/steering and demand-driven preparation. | R2.3 exact prepared replay reduced approximately 5.14 million rays to 414; R2.4 coherent four-direction 10K step 9.40 ms direct vs 1.34 ms prepared final. |
| AHFF.0 | Static uniform, factorized and bounded full prevailing fields. | Matched 32 × 64 × 32 field: 1,548 B vs 786,432 B raw backing, with full direct reads somewhat faster. |
| AHFF.1 | Sparse authored additive and absolute local operations, inheritance and immutable replacement. | 1,024-operation fixture: 0.90 µs path replacement vs 160 µs reconstruction. |
| AHFF.2A | Optional exact operation-free prefix compression; explicit remains default. | 65,536 scattered owners: 28.50 MiB to 8.00 MiB live; depth-30 hit 108 ns to 40 ns; dense final backing unchanged. |
| AHFF.2B | Internal direct records and compact bounded addresses. | Scattered singleton live backing fell from 8.00 MiB to 4.00 MiB. The hierarchies led the complete static tracer replay. |
| AHFF.3A | Experimental selective active flow with grouped immutable publication. | With 11 of 1,024 sources active, a complete update took 9.69 µs with selective processing and 25.86 µs with full discovery. |

The evidence here compares SpatialLab revisions and project-authored controls. A narrow, independently developed baseline comparison remains planned.

The R1 public occupancy profiles and the independent query-driven R2 wind system remain usable. AHFF provides static authored velocity and an experimental model for local disturbances. [AHFF.2B report](docs/AHFF.2B.md) · [AHFF.3A report](docs/AHFF.3A.md)

The [downstream wind experiments](docs/ADAPTIVE_DOWNSTREAM_WIND.md) include [exact scalar filtering](docs/Sandbox.4B-F2.md) on bounded fronts. The [G0 wireframe](docs/Sandbox.4B-G0.md) uses the existing signed lattice and explicit response samples. Captured routes depend on the solved wind. The [persistent traversal proposal](docs/PERSISTENT_WIND_PROPAGATION_GRAPH.md) compares reuse of geometry, final response and propagation structure. It defines no new kernel contract. Preserve independent geometry and flow authority and coherent reader lifetimes. [G1](docs/Sandbox.4B-G1.md) demonstrated exact direct four-plane output. A unit-response observation can hold strength immutably, but scaling is approximate and sometimes changes materially with direction and exposure. Keep independent reconstruction available. [G1A](docs/Sandbox.4B-G1A.md) established A1 as the preferred experimental unit authority. [G2](docs/Sandbox.4B-G2.md) measures continuous directional samples. Blending does not establish conservative face transport. [Future weather](docs/ENVIRONMENTAL_WEATHER_RESEARCH.md) requires independent spatially varying controls before relying on local cache selection.

[Sandbox.5A thermal advection](docs/Sandbox.5A.md) adds a bounded consumer experiment. Freeze a compatible map, normalized response, direction, recovery and strength per interval. Thermal owns derived air faces, conductive exchange, sources, material reconciliation and reservoir accounting. Each face transfers the same joules between air neighbors. Use the summed outgoing CFL bound. Prescribed balanced rows pass. A1 center averages alone fail equilibrium. A bounded projection restores it at substantial preparation cost and changes local velocities. Keep production conduction and independent occupancy and wind ownership. [Laboratory](docs/Thermal-QuickStart.md#thermal-advection-lab)

The subsequent AHFF.3A-E, Sandbox.0 and WSVT.0 checkpoints provide the analytical, sustained runtime and first integrated-world evidence. Use the sandbox to prioritize API refinement, optimization and consolidation. [Current handoff](PROJECT_MEMORY/HANDOFF.md#next-development-sequence) · [Experiment dispositions](PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md)

## 15. Research discipline and anti-drift guardrails

### 15.1 The question is not "can we optimize this?"

It is "does this change make the spatial information substrate more useful, efficient, reliable or understandable for a real operation or consumer?"

Use the following sequence:

1. Define the information and its required semantics.
2. Determine which information actually needs backing.
3. Identify the simplest credible representation and access method.
4. Measure complete useful work and relevant costs.
5. Add hierarchy, acceleration, caching, compression or parallelism only where justified.
6. Keep the supported surface small and proceed to consumer evidence when further optimization is speculative.

### 15.2 Checkpoint types

| Type | Appropriate scope |
|---|---|
| Research experiment | Small candidate, independent oracle, focused comparison, retained evidence and clear decision. No automatic permanent public API or new viewer. |
| Implementation checkpoint | Independently usable functionality, documented contracts, representative integration and proportionate regression protection. |
| Completion / assurance | Comprehensive supported-path integration, lifetime and failure testing, reproducible comparisons and coherent documentation. |

Do not turn every experiment into a production release. Do not repeat the entire historical benchmark corpus for every small change if a focused frozen control is adequate. Preserve broader assurance at meaningful integration boundaries.

### 15.3 Before authorizing a new campaign

- What user or consumer need motivates this work?
- What information must be represented, at what resolution and with what guarantees?
- Is this addressing, storage, searching, traversal, preparation, mutation or numerical simulation? Are we changing more than necessary?
- Is a simpler direct, uniform, flat, factorized or dense representation sufficient?
- Which current cost is measured, and which is only suspected?
- Can a previous mechanism be reused without importing unrelated semantics or complexity?
- Are exactness, ownership, unavailable coverage and future edit behavior preserved?
- What is the smallest experiment that can resolve the question? What is its stop boundary?
- Would a real consumer reveal more useful information than another isolated optimization?

### 15.4 Warning signs of drift

- Treating a particular octree, fanout, codec or directory as the project identity.
- Allocating per-cell state merely because logical cells exist.
- Requiring unrelated components to share one node layout, update clock or global manager.
- Repeatedly implementing elaborate trees before testing direct alternatives.
- Introducing abstractions for hypothetical consumers rather than demonstrated requirements.
- Optimizing a primitive while a much larger avoidable cost dominates complete work.
- Claiming a faster result while omitting required precision, validation, output, preparation, mutation or lifetime costs.
- Treating an approximation as exact or silently removing explicit authored intent.
- Retaining every experimental variant indefinitely in the supported runtime.
- Reopening completed optimization campaigns without a consumer-driven reason.
- Delaying practical consumers until every possible storage optimization has been explored.

A warning sign calls for review and justification, not automatic rejection. Research can legitimately explore alternatives, and a specialized implementation can be the right outcome.

## 16. Scope boundaries and evolution of the reference

SpatialLab supplies spatial knowledge and optional focused components. It is not intended to become a complete game engine, renderer, physics solver, weather simulator, networking stack, navigation system or acoustic solver by default. Dedicated consumer experiments may implement enough of those behaviors to test the substrate meaningfully.

C#/.NET and the Godot .NET laboratory are the established implementation environment. They are not the conceptual definition of the project. Native, GPU, SIMD, multithreaded and alternative runtime investigations are legitimate if they address measured needs. They do not replace the primary emphasis on eliminating unnecessary work and information first.

This design reference should change when the project's purpose or fundamental contracts deliberately change. Update checkpoint handoff documents when implementation status or immediate plans change. Update detailed component designs when their semantics change. Do not rewrite the project vision merely to justify an incidental experiment.

Where current source or earlier roadmap documents differ from this clarified direction, identify the difference explicitly. Review and adopt changes rather than silently treating the new reference as evidence that a mechanism has already been implemented.

## 17. Final architectural test

A successful SpatialLab should let a host use the same basic spatial language for a vast world and a tiny material volume, for a point sample and a regional search, for a ray and a local simulation update, for independent and overlapping information, without paying the full cost of every possible representation at every location.

It should seek to store less, examine less, move less and recalculate less. Where work cannot be eliminated, it should execute that work efficiently. Where a conventional technique is already the best choice, use it rather than inventing complexity for its own sake.

> **Space is implicit. Information is selective. Resolution is adaptive. Traversal is relevance-driven. Processing is grouped. Components are independent. Scale is a consequence of efficiency.**

---

## Source and companion documents

This reference consolidates the original proposal, the backward architecture review and the owner's subsequent clarifications about the implicit point/volume lattice, hierarchical filtering, propagation, independent consumers and comparative performance ambition. It does not replace implementation reports or prescribe a universal final physical layout.

Repository sources examined at reviewed AHFF.2A commit `de90099eee0a5f6d37bced6afd6d952580e84e9a`:

- [Original v0.5 project proposal](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md) — original identity, lattice, query contracts and optional consumers.
- [Component composition](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/PROJECT_MEMORY/COMPONENT_COMPOSITION.md) — independent authority, inherited values and component-specific processing.
- [Project handoff](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/PROJECT_MEMORY/HANDOFF.md) — reviewed checkpoint state and historical context.
- [R1.6](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/R1.6.md), [R1.7H4](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/R1.7H4.md), [R1.8](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/R1.8.md) — occupancy evidence and provisional public substrate.
- [R2.3](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/R2.3.md), [R2.4](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/R2.4.md) — prepared wind, independent consumer integration and baseline corpus.
- [AHFF design](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md), [AHFF.0](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/AHFF.0.md), [AHFF.1](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/AHFF.1.md), [AHFF.2A](https://github.com/DeityZeke/Spatial-Engine/blob/de90099eee0a5f6d37bced6afd6d952580e84e9a/docs/AHFF.2A.md) — flow direction and exact representation trade-offs.

Additional source: owner-supplied `Gpt idea review.txt`, a backward architecture review at AHFF.1 commit `e6972ab57fd3b696291f4ba24955da1e0f663bc5`. The supplied text ends partway through section 7.2; no conclusions are attributed to the missing remainder. The direct-record experiment and simpler-representation guardrails incorporate the available review and subsequent owner discussion.

Revision 1.1 incorporates the owner's post-AHFF.3A direction alignment. This revision summarizes existing measurements and names proposed external references. [AHFF.3A report](docs/AHFF.3A.md) · [Current handoff](PROJECT_MEMORY/HANDOFF.md)
