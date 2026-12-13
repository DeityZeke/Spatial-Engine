# Adaptive Hierarchical Flow Field (AHFF)

**Status:** AHFF.0 through AHFF.2B are accepted. AHFF.3A is accepted as an experimental active-flow foundation.

**Relationship:** Independent follow-on to the existing SpatialLab R2 wind campaign.  
**Scope:** A compact, independently owned, three-dimensional flow representation with optional sparse evolution, applicable to wind, water currents and other suitable directional transport workloads.

## AHFF.0 design and review boundaries

The frozen query-driven wind baseline is `r2.4-wind-baseline`. AHFF.0 establishes an independently owned immutable prevailing source, bounded sampling, and logical ownership contracts. The checkpoint report records the representation and encoding results. [AHFF.0 report](AHFF.0.md) · [Quick start](AHFF-QuickStart.md) · [Frozen wind corpus](Wind-Baseline-Corpus.md)

Prevailing complexity specifies physical representation. Complexity 0 stores one uniform vector. Complexities 1, 2 and 3 use the respective number of independently selected X, Y and Z arrays. The three-bit mask derives axial complexity, and each active axis has its own resolution. Complexity 4 is a separate bounded full spatial representation with independently configured axis resolutions. Spatial index axes can contribute velocity in any direction.

Backing depth, prevailing ownership depth and consumer sampling depth are independent. Piecewise-constant backing may be as fine as its prevailing ownership partition. An implicit ownership cell is an address with derived bounds and carries no mandatory stored record. A local residual or override may match or refine its ownership depth. A coarser residual would span multiple owners. Refining the partition after residuals exist can require splitting or rebasing them. Ownership boundaries do not impede physical transport.

Future regional contexts can select independent representations, depths and resolutions and replace inherited prevailing flow. A river, stream or waterfall can consist of pure absolute overrides. Authoritative replacement survives changes in unrelated inherited water or wind. The same representation can support static data and future optional evolution. Material-specific processes retain their own state and rules.

Keep regional context depth, residual maximum depth, direction precision, velocity precision, omission tolerance, merge tolerance, processing cadence and publication cadence independent of prevailing complexity, backing resolution and ownership. AHFF.0 addresses immutable prevailing data, precision comparisons, bounded root or cell-local contexts and the minimum-depth validator. The roadmap gives the remaining work its own review boundaries.

| Checkpoint | Primary research objective |
|---|---|
| AHFF.0 | Prevailing representation, encoding and spatial contracts |
| AHFF.1 | Sparse hierarchical overrides and residuals |
| AHFF.2A | Exact routing-path compression |
| AHFF.2B | Direct records, operating depth masks and consumer-bounded addresses |
| AHFF.2C | Deferred research on value encoding and exact information sharing |
| AHFF.2D | Deferred research on adaptive accuracy, approximate merging and residual collapse |
| AHFF.3A | Active disturbances, selective processing and immutable observations |
| AHFF.3A-E | Larger analytical versus materialized workloads and sustained runtime evidence |
| AHFF.4 | Optional local flow evolution and cross-region transport |
| AHFF.5 | Occupancy-aware airflow |
| AHFF.6 | Water flow application |
| AHFF.7 | Integrated comparison, assurance and provisional completion |

This table preserves the checkpoint labels and research themes. Each checkpoint has its own review and authorization. [Current development sequence](../PROJECT_MEMORY/HANDOFF.md#next-development-sequence)

### AHFF.1 local operation contract

An owner may contain a sparse hierarchy of exact Float3 operations. A missing operation inherits, an additive operation modifies the incoming velocity, and an absolute operation replaces it. Absolute calm remains explicit. Apply operations in increasing logical depth with one Float32 rounding per addition. Every materialized intermediate velocity must be finite.

An edit replaces the operation at its address. Removal preserves finer operations. Clearing a subtree removes every explicit operation in its region. Compatible prevailing replacement preserves the operation tree and validates the new inherited values. Earlier views retain their original authority and backing. Owner partitions with active local operations require explicit migration if their depth changes, which belongs to separate research. [AHFF.1 report](AHFF.1.md) · [Local operations quick start](AHFF-Residuals-QuickStart.md)

### AHFF.2A exact routing compression

An optional compressed layout represents operation-free single-child routing with owner-local coordinate prefixes and an endpoint at its original logical depth. Authored operations and branching junctions remain explicit boundaries. Prefix mismatch restores the inherited result. Immutable insertion splits at the first divergent or authored depth, and removal can rejoin adjacent routing prefixes. The explicit layout remains the default. Sparse paths save substantial backing and traversal, while dense and shallow fixtures keep the same operation structure and show read penalties. [AHFF.2A report](AHFF.2A.md)

### AHFF.2B direct records and depth masks

The internal comparison stores singletons inline and multiple authored operations in immutable ranges. An owner-local mask supplies populated logical depths for indexed point lookup. A compact exact key covers up to four refinements of the owner, including the 16 m to 1 m showcase. These layouts saved live memory and sped up authored iteration within busy owners. The hierarchies led the complete static tracer workload and shared more backing across edits to busy owners. Compact branching remains independently justified research. [AHFF.2B report](AHFF.2B.md) · [Adaptive Operating Band proposal](SPATIALLAB_ADAPTIVE_OPERATING_BAND.md)

### AHFF.3A active disturbances

An experimental single-writer component keeps an immutable authored view and stages a separate dynamic layer. Sources evolve in a bounded active set, sum contributions within one aligned influence cell and can move or retire. Grouped edits replace the affected dynamic operations at the chosen publication boundary. Readers acquire a coherent immutable pair and can sample it independently. Dynamic influence is additive after authored composition, including in an authored calm cell. [AHFF.3A report](AHFF.3A.md) · [Active flow quick start](AHFF-Active-QuickStart.md)

### Next evidence and consumer checkpoints

**AHFF.3A-E** extends the analytical and materialized comparison to larger source populations and varying spatial distributions, influence overlap and consumer demand. Measure sustained latency, allocation throughput, GC pauses, memory and retained observations under normal runtime conditions. Preserve each control's validation scope and report RMS and maximum fidelity errors where applicable. This evidence supersedes immediate contributor staging optimization in the development order.

**Sandbox.0** follows with a small navigable, editable world that visualizes existing wind and active flow. Godot derives and refreshes surfaces from SpatialLab occupancy. Its actual query, mesh, update and display workloads can justify narrowly scoped fixes. Implementation has its own checkpoint criteria. Staging, validation and storage experiments depend on the evidence these consumers produce. [Development sequence](../PROJECT_MEMORY/HANDOFF.md#next-development-sequence) · [Experiment dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md)

---

## 1. Purpose and motivation

SpatialLab is investigating a shared spatial substrate that allows independently owned providers to describe and sample information at different spatial resolutions and temporal cadences. Occupancy, wind, water quantity, temperature and other properties need not share one physical representation, one allocation policy or one simulation clock.

The R2 wind model evaluates constant, procedural or texture-backed base wind, optionally combines it with geometric shelter derived from an acquired occupancy view, and allows consumers to prepare repeatedly requested observations. R2.4 is the frozen query-driven wind reference for the separate AHFF campaign. [R2.4 report](R2.4.md)

AHFF explores a different primary mechanism: describe a large implicit **prevailing flow** economically, retain **hierarchical absolute overrides** for independent regional flows, and represent **sparse residual variations** only where deviations matter. Optional evolution maintains local flow state; consumers sample the composed field without needing to reconstruct its causes on every read.

The aim is not to replace R2 wind automatically, nor to claim an inexpensive exact fluid solver. It is to investigate a representation and processing strategy whose costs can depend on the complexity and activity of the represented flow, rather than automatically on every logical cell in a domain.

**Scale as a consequence of efficiency.** Do not explicitly store or process information that can be derived from surrounding context. Preserve distinctions that matter to the requested fidelity.

## 2. Conceptual decomposition

AHFF consists of separable concerns, not necessarily separate assemblies or mandatory interfaces:

| Concern | Responsibility |
| --- | --- |
| Prevailing field | Inexpensive default movement derived from compact axis-indexed or regional information. |
| Regional override | Absolute local flow that replaces the inherited baseline; useful for rivers, ducts and independent currents. |
| Residual field | Additive or otherwise explicitly defined corrections to the applicable inherited flow. |
| Evolution | Optional rules that create, transport, modify, damp and retire variations. |
| Boundary information | Independent providers of occupancy, fluid presence, geometry and applicable material properties. |
| Accuracy policy | Spatial depth, value precision, omission and merging tolerances, and temporal cadence. |
| Sampling | Composes applicable information for a consumer at a requested position, resolution and time. |

A field may be entirely static, entirely implicit, heavily overridden, or actively evolving only in a small portion of its domain. None of these is required to allocate the others.

## 3. Factorized prevailing flow

### 3.1 Axis-indexed matrix

For a logical matrix of dimensions `Nx × Ny × Nz`, retain three arrays:

```text
PrevailingX[Nx]
PrevailingY[Ny]
PrevailingZ[Nz]
```

A cell `(x, y, z)` samples the entries at `x`, `y` and `z`. An explicitly defined combination rule produces its prevailing velocity.

For a 16 × 16 × 16 region, there are 4,096 possible spatial cells but only 48 axis entries. Increasing the logical resolution changes the number of entries along each axis, not necessarily the number of explicitly stored 3D cells.

Two useful candidate forms are:

```text
Component-separable:
    B(x,y,z) = (X[x], Y[y], Z[z])

Vector-contribution separable:
    B(x,y,z) = A[x] + Baxis[y] + C[z]
```

The first is especially compact but restrictive. The second lets an axis position contribute a full directional vector (e.g., a height band contributes horizontal wind shear). A direction-and-speed composition is another possible encoding of these contributions. Choose and document the combination rule; do not accidentally sum three full-strength winds when the intended meaning is a single shared speed. Signed vector addition is a natural reference because it preserves cancellation and distinguishes speed from direction.

A separable baseline is **not** capable of independently specifying all possible cell velocities. It compactly specifies a structured family of fields. Regional absolute overrides and sparse residuals supply exceptions that cannot be represented efficiently by that family.

### 3.2 Directional bit encoding — original proposal and candidates

The original concept uses the bit-position direction convention:

| Two-bit code | Meaning |
| --- | --- |
| `00` | No movement |
| `01` | Forward / positive |
| `10` | Backward / negative |
| `11` | Reserved; meaning not yet selected |

Three such pairs specify signed X, Y and Z directions: six bits, 27 combinations including calm (26 nonzero directions). Diagonal movement follows from combining components. The original proposal calls for **six bits per axis and 18 bits in total**, plus speed information, to support combined/partial directions.

The exact meaning of the 18 bits remains a design decision, not a settled wire or memory format. Preserve at least these interpretations for comparison:

- **Three axis-array contributions:** each selected axis entry holds a six-bit XYZ direction code and an applicable speed; the three selected codes comprise 18 direction bits before composition. Fractional relative direction can arise from differing speeds or weights.
- **Three weighted pairs per output component:** six bits per X/Y/Z component, with candidate weights such as full, half and quarter, giving 18 bits total. This is an illustrative extension; redundant encodings and reserved codes need explicit treatment.
- **Quantized signed components:** six bits per output component, or a different measured precision, with a defined signed range, scale and saturation policy. This may make vector arithmetic simpler than ternary bit-pair composition.

A six-bit sign-only direction code cannot by itself distinguish arbitrary angles or component magnitudes. A scalar speed plus a normalized direction gives a different representation from independently signed component speeds. Diagonal normalization, cancellation, fractional directions, calm, reserved codes and the range/precision of speed must be specified before adopting an encoding.

Use ordinary float3 or double-reference vectors as a correctness oracle. Compare compact formats against this reference. An 18-bit payload does not imply an 18-bit allocation or a three-byte complete record: speed, alignment, tags, masks, indices and metadata also matter. Measure byte-addressable versus tightly packed representations and decoding costs. The prevailing arrays may warrant higher precision than the much more numerous residuals.

### 3.3 Regional contexts and independent depth

One global set of axis arrays is not a requirement. A large world can contain independent prevailing contexts at root, region, climate or other applicable boundaries. A context may use one constant, three arrays, a different analytical baseline or no prevailing movement at all.

Keep baseline resolution independent of residual maximum depth. A coarse base can be sampled at fine logical positions without allocating finer baseline arrays. Specify nearest/cell-center or interpolation behavior; finer sampling does not create additional source information. Very deep logical domains must not imply materializing arrays of length `2^depth`.

Context boundaries, interpolation, coordinate frames, signed roots, anisotropic axis extents and deterministic precedence must be defined. Do not require allocating a global array over unbounded signed coordinates.

## 4. Hierarchical inheritance, overrides and residuals

Three fundamental semantics:

| Mode | Meaning |
| --- | --- |
| Inherit | Use the currently applicable prevailing or parent flow. No explicit local value is needed. |
| Delta | Add a local velocity correction to the inherited flow. |
| Absolute override | Replace the inherited flow with an independently specified velocity or regional baseline. |

A conceptual evaluation follows the root-to-leaf applicable path. Start with the prevailing value; an override replaces the accumulated result, and a delta adds to it. A descendant can inherit a parent's override and introduce its own correction. Define whether records store cumulative corrections or incremental corrections; never apply the same delta twice. A uniform zero override is meaningful and differs from missing data/inheritance. Multiplicative effects (e.g., retaining 25% of prevailing horizontal velocity) are a potential additional policy, not a required fourth storage mode.

```text
Prevailing flow at a location:        (10, 0, 2)
Regional shelter delta:              (-7, 0, 0)
Finer roof-region delta:              (0, 3, 0)
Result:                               (3, 3, 2)
```

Absolute overrides are especially important for independent flows. A river with velocity `(-3,0,0)` should not inadvertently accelerate or reverse when an unrelated ocean prevailing field changes. An absolute override remains independent unless the river's own evolution explicitly responds to the ocean. Local eddies can still add residuals within the river's inherited override context.

Spatial precedence should be deterministic. A deeper override replaces inherited contributions at its location; if multiple independent contexts overlap, define ownership or composition priority rather than depending on traversal order. Missing residual state means inherit within a known context, not automatically known fluid presence, known geometry or a valid field outside its domain. Represent unavailable information separately when the provider requires coverage proofs.

## 5. Adaptive hierarchical storage

The SpatialLab binary logical address space, octree and 64-tree research offer candidate backends. The logical flow contract should not depend on which backend wins.

A natural native uniform representation can describe a large region with one inherited value. Refine only at boundaries or where velocity differs sufficiently. A 4 × 4 × 4 terminal may use a 64-bit presence mask plus packed exception records. For child `i`, test its presence bit; for a set bit, the population count of preceding bits yields its packed slot. Absent children inherit the appropriate value. The mask alone cannot distinguish every mode/value; the record or enclosing context supplies that meaning.

Candidate physical encodings include uniform inherited values, singleton exceptions, sparse mask-and-payload terminals, palette indices for repeated values, dense vector terminals and context-derived record formats. Use dense storage when variation is widespread enough that sparse keys and indirection cost more. A spatial tree is an option, not a mandate: compare dense, brick-grid, octree and wide-tree approaches on equivalent workloads when justified.

Record position, depth, format, scale, palette or mode may be derivable from enclosing context. Avoid repeating it per cell when it is genuinely invariant. Keep exact logical depth independent of backend subdivision (including odd depths and bounded depth-30 addressing). Do not blindly allocate data proportional to all possible cells.

The earlier HA-SoA, arena, packed-page and contextual encoding research is relevant but not a prerequisite. Managed snapshot lifetime, retained reader safety and publication costs remain important; never overwrite backing still referenced by a historical reader.

## 6. Accuracy-controlled omission, merging and refactoring

The representation provides several independent fidelity controls:

| Control | Meaning |
| --- | --- |
| Base depth | Resolution of prevailing information. |
| Residual/override depth | Smallest spatial feature that can be explicitly represented. |
| Direction/value precision | Magnitude and angular quantization. |
| Collapse tolerance | Whether a residual differs enough from inherited flow to retain. |
| Merge tolerance | Whether siblings can share one inherited representation. |
| Evolution cadence | Frequency at which local state changes. |
| Consumer sampling | Requested resolution, interpolation and time. |

Example: a baseline of 10 m/s with local values 10.01, 10.08, 9.85, 9.45, 7 and 0.5 m/s. At a 0.2 m/s deviation tolerance the first three are eligible to inherit the baseline; at 1 m/s the fourth is also eligible. The strong shelter remains represented.

Three distinct mechanisms must be evaluated separately:

1. **Residual omission:** remove a local correction that is negligible relative to the actual inherited value.
2. **Hierarchical merging:** replace identical sibling corrections or overrides with one parent value. Approximate merging is possible if the reconstructed field satisfies the selected error contract. Similar resulting velocities are not necessarily equivalent under future baseline changes (absolute overrides and deltas differ).
3. **Baseline refactoring:** absorb systematic residuals into prevailing axis entries or regional contexts, then recompute/reconcile remaining residuals. A single X entry affects up to `Ny × Nz` cells. A refactor must account for previously implicit cells as well as explicit exceptions and must not silently change absolute overrides.

Define a vector-space error metric (e.g., Euclidean velocity error), optional relative/magnitude/direction metrics with calm handling, and whether tolerance is per sample, per region or global. Direction angles near zero speed are not reliable error indicators. Use bounds or independent dense reconstruction to verify claims; repeated approximate merges must not accumulate untracked error. A current-state equivalence claim is distinct from preserving response to future baseline changes.

Hysteresis can reduce churn: e.g., create a residual above 0.2 m/s and remove it below 0.1 m/s after stabilization. These values are illustrations, not defaults. For evolving state, small discarded disturbances could accumulate later; assess approximation error over complete evolution, not just one snapshot.

## 7. Water and air as applications of a shared flow representation

The representation describes movement, not a particular substance. Air and water are both fluids, but water is much denser and much less compressible. Their constraints and evolution rules cannot simply be assumed identical. Share spatial representation, composition, compression and sampling where beneficial; keep material-specific simulation rules independent.

### 7.1 Oceans, lakes and large bodies

Broad prevailing currents can use the compact baseline. Most locations may require no residual or override. Local corrections describe coastal return currents, eddies, obstacles, upwelling, surface wind influence and other departures. A calm lake can inherit zero. Stable authored currents can be sampled without ongoing flow simulation.

A rip current, for example, can be represented as a localized offshore override or strong residual within a surrounding shoreward flow, with feeder and transition regions. This is a useful authored/approximate velocity field. A physically generated rip current additionally depends on waves, water level, bathymetry and pressure; the field representation alone does not solve those dynamics.

### 7.2 Rivers, streams and waterfalls — pure overrides

The prevailing representation is a default, not a compulsory description of every fluid region. Rivers are often winding, narrow and three-dimensional. They may be represented entirely by **absolute flow overrides**, without trying to fit the entire course into the prevailing arrays.

- Straight homogeneous reaches can use coarse inherited overrides.
- Bends, forks, tributaries and complex channel geometry can use finer overrides.
- A waterfall is a three-dimensional override with downward velocity and potentially increasing speed; the impact region may have local recirculation or lateral corrections.
- Rocks, banks, bridge pillars and other obstacles may add localized deviations to the river's inherited flow.
- Where a river meets an ocean or lake, explicitly define the applicable region/transition and whether the two flows influence one another. Do not let accidental additive composition define the confluence.

The rest of the water domain remains on the simple prevailing representation. The river describes only its own flow; the independently owned water-volume provider can determine whether a position is wet. Where coverage permits, a coarse flow override can cover a broader region than the actual water channel and be applied only to the relevant water body. Do not accidentally apply the same override to a different overlapping or adjacent body of water.

Example authored waterfall velocities (domain units/s; not a gravity solver):

| Region | X | Y | Z |
| --- | ---: | ---: | ---: |
| Upper river | 3 | 0 | 0 |
| Lip | 3 | -2 | 0 |
| Upper fall | 2 | -5 | 0 |
| Lower fall | 2 | -12 | 0 |
| Impact zone | 4 | 1 | 2 |
| Downstream river | 3 | 0 | 0 |

A static authored river or waterfall may require no ongoing field evolution. Dynamic disturbances can refine or modify only affected regions.

### 7.3 Wind, buildings and ventilation

A building can create windward slowing, upward or lateral diversion, reduced leeward flow and recovery toward prevailing conditions. A sealed room can override external wind to zero; a ventilation duct or fan can establish an independent local flow. Windows and doors can introduce local interactions.

Local velocity changes describe flow diversion, not by themselves pressure waves. Explicit pressure or compressibility would require additional state and evolution. Keep the initial approximation honest about this distinction.

## 8. Separate fluid presence, quantity and other properties

AHFF describes how a fluid moves. It does not inherently establish that a fluid exists at a position, how much exists, or how its free surface evolves.

| Independent property | Example responsibility |
| --- | --- |
| Occupancy | Solid boundaries and geometric evidence. |
| Fluid presence/volume | Wet/dry coverage, body identity, capacity, amount, fill level. |
| Flow | Velocity and local flow variations. |
| Pressure/depth | Applicable physical or approximate pressure conditions. |
| Temperature | Thermal state and influences. |
| Other fields | Humidity, salinity, sediment, material properties. |

Each can have its own storage, depth, publication and update cadence. Avoid a mandatory dense record that stores all properties for every possible cell.

Opening a floodgate may involve a water-quantity solver that conserves volume and a flow solver that describes movement and disturbances. If exact conservation is required, the owning quantity/transport model must enforce it. Independently sampled velocity alone does not guarantee conservation, incompressibility, no-through-boundary flow, or a physically consistent pressure field. The representation can support both authored currents and more sophisticated solvers without pretending that they are equivalent.

## 9. Optional sparse evolution

The key research opportunity is to move some work from per-consumer geometry queries into maintaining shared, sampleable flow state. This is an option, not a requirement for every field.

Candidate lifecycle:

```text
Implicit prevailing or authored override
    -> geometry/source/disturbance activates a region
    -> derive affected local corrections
    -> transport / spread / redirect / damp corrections
    -> stabilize, merge or collapse eligible variations
    -> return to inherited state when appropriate
```

A moving boat, fan, obstacle or opening can seed variation. Neighbor interactions may spread it. Prevailing or composed flow may carry a disturbance downstream. Relaxation can reduce its magnitude toward the applicable inherited field. A static override can remain active as information without being active as simulation work.

Potential evolution controls include inertia, effective viscosity/diffusion, gravity, relaxation, boundary response, transport policy and time-step limits. Initially these may be heuristic coefficients rather than calibrated physical parameters. Distinguish velocity from transported quantity and momentum. Use a simple independently checked reference update before attempting a highly optimized sparse solver.

Sparse storage does not automatically imply sparse processing: an implicit neighbor may be about to receive a disturbance. Track active regions and a sufficient frontier/halo; define what happens across coarse/fine boundaries and across regional contexts. Time steps and refinement must avoid uncontrolled instability, discontinuities and missed transport. A conservative bounded update, explicit source/sink rules, and deterministic read-old/write-new behavior are suitable initial reference approaches. If later using asynchronous local updates, characterize order dependence and error rather than assuming synchronous equivalence.

Do not prematurely implement a general CFD solver. First establish representation, composition, sampling, accuracy and bounded local evolution with authored fixtures.

## 10. Independent providers and time

Wind and water can each own a separate AHFF instance. Water near the surface can sample wind for an additional influence; wind may sample water movement or temperature when relevant. An independent consumer determines the appropriate time and resolution for those observations.

As with existing SpatialLab environmental design, sampling influence does not require universal exact transfers or synchronization. When a particular solver needs conservation, that solver must enforce it explicitly. No mandatory environmental manager or shared mutable global grid is implied.

Keep time, integration, capture and publication cadence distinct. Static fields require no stepping. Stateful fields retain a well-defined sampled publication/time; they cannot generally evaluate arbitrary past/future times as a stateless procedural source can. Explicit held information may be acceptable, but must remain distinguishable from current or exact same-context reuse. A depth change for an evolving field may require migration/resampling; R2 stateless depth changes do not prove state migration is free.

Preserve single-owner staged writes or explicitly serialized mutation, coherent immutable published reads, historical-view safety, and localized reconstruction where justified. Demand-driven consumers should follow verify -> read -> cache, binding prepared values to all relevant context (baseline, override/residual publication, lattice, resolution, time and policy).

## 11. Theoretical memory illustrations

For a cubic domain with side N, dense storage has `N^3` values; the three-array baseline has `3N` entries. The ratio below compares entry counts, not equal byte sizes or measured allocations.

| Matrix | Dense cells | Axis entries | Dense/axis entry ratio |
| --- | ---: | ---: | ---: |
| 16^3 | 4,096 | 48 | 85.33x |
| 32^3 | 32,768 | 96 | 341.33x |
| 64^3 | 262,144 | 192 | 1,365.33x |
| 128^3 | 2,097,152 | 384 | 5,461.33x |
| 256^3 | 16,777,216 | 768 | 21,845.33x |

Illustrative 256^3 domain: a dense float3 field is 192 MiB raw payload. At eight bytes per axis entry, the baseline is 6 KiB. If 0.5% of cells require eight-byte residual records, the naive explicit payload is approximately 655.36 KiB plus 6 KiB baseline, before merging or metadata. If each compatible hierarchical record covers an average of eight such cells, that illustrative residual payload is about 81.92 KiB. This is not a predicted compression ratio: actual coverage, alignment, velocity similarity and storage costs determine the result.

At high variation density, sparse storage can lose to dense storage. Account separately for actual payload, masks, keys, descriptors, headers, allocated capacity, scratch, publication/history, measured allocation and working-set traffic. Assess total simulation and sample costs, not just record counts.

## 12. Relationship to existing R2 wind

| R2 wind | Proposed AHFF |
| --- | --- |
| Constant/procedural/texture base | Factorized or regional implicit base |
| Optional upstream shelter and local query-driven corrections | Maintained/authored hierarchical overrides and residuals |
| Consumer-owned repeated observation preparation | Shared flow state and optional consumer preparation |
| Primarily stateless base, explicit time | Static or stateful flow with explicit publication/time |
| Fine geometry queries at selected origins | Optional geometry-derived updates to affected flow regions |
| Adjustable depth and cadence | Depth, cadence, value precision, omission and merge tolerance |

R2.2 provides useful motivation: the committed report describes a 100,000-particle, 12-step static shelter fixture with 1.2 million direct rays versus 64 retained on-demand binary proofs, and 29.83 versus 6.19 ms/step. This demonstrates repeated observation reuse, not AHFF performance. It also shows why a cheap sampleable composed field might be valuable: in that same specialized fixture, preparing final velocity took 2.85 ms/step with 768 rays. These numbers are reported evidence, not independently rerun measurements.

AHFF can potentially coexist with R2. A query-driven shelter or directional approximation might generate or seed residuals. Conversely, direct geometric evaluation may be better for rare observations, rapidly changing geometry or low reuse. Compare equivalent intended outputs, include evolution and preparation cost, and do not rank two different approximation models as exact equivalents.

## 13. Original follow-on research themes

These were the original follow-on themes. Later checkpoint reports record which parts were exercised, and the handoff records the live sequence. [Current handoff](../PROJECT_MEMORY/HANDOFF.md#next-development-sequence)

1. **Representation and oracle:** bounded constant/separable baseline, exact inherit/delta/override, signed coordinates and independent depth. Compare direction encoding candidates against a full-vector reference. Test authored oceans, a winding river and a waterfall without dynamic evolution.
2. **Adaptive storage:** exact homogeneous merges, bounded sparse terminals and dense crossover; measure lookup, mutation, backing, snapshots and different variation distributions. Introduce approximation with explicit error bounds and hysteresis as separate tests.
3. **Localized evolution:** one small deterministic disturbance, transport, damping and activation frontier, compared with a bounded dense reference. Test stability and complete work rather than only sample latency.
4. **Boundary influence:** occupancy or fluid-presence sampling, obstacle diversion and geometry changes, with clear unresolved semantics. Compare query-derived and maintained local flow.
5. **Independent applications:** wind and water use the shared representation with separate rules, including authored river overrides and water quantity separation. Evaluate independently timed consumers and coupled sampling only where meaningful.
6. **Integrated review:** direct sampling versus prepared/state-driven flow, read-heavy and edit-heavy workloads, error/memory/throughput trade-offs, Godot and non-friend headless consumers. Decide what becomes provisional public API.

Start with the smallest useful experiment. Do not make arenas, a universal field interface, automatic baseline fitting, general fluid dynamics, exact conservation, or a comprehensive environmental scheduler prerequisites for validating the representation.

## 14. Validation and decisions to preserve

Important fixtures: constant/separable field, nonseparable exception, cancellation/calm, absolute override unaffected by baseline edits, nested residuals, zero override, signed seams and anisotropic cells, depth change, sparse versus dense variation, uniform and nearly uniform sibling regions, repeated collapse/refine, river/ocean transition, waterfall, unavailable coverage, moving disturbance entering implicit cells, and retained historical reads.

Measure complete workflows: initial construction, direct lookup, coherent/shuffled reads, clustered/scattered updates, compression and refactoring, active frontier work, complete evolution plus consumer replay, memory and allocation, publication and history. Use deterministic independent oracles, equivalent fidelity/ownership controls, process-level timing ranges and separate canonical/default-runtime screens. Preserve unfavorable results and document approximation error over time.

Open decisions include the precise 18-bit interpretation; speed encoding and composition; regional baseline selection and interpolation; absolute versus incremental residual format; error metric and merge/rebase strategy; active frontier and coarse/fine transport; material-specific evolution and boundaries; coverage and body identity; publication/migration policy; and the workload crossover between query-driven and state-driven models.

## 15. Project references

- `docs/R1.8.md` — provisional occupancy and shared lattice contracts.
- `docs/R2.0.md` — independent wind provider.
- `docs/R2.1.md` — quantization, preparation and independent cadence.
- `docs/R2.2.md` — occupancy-aware upstream shelter, compact evidence and geometric reuse. Reviewed commit: `596b8c2c69fe5c34d5e19c3fb85b866d146b3d26`.
- `PROJECT_MEMORY/COMPONENT_COMPOSITION.md`, `CONTEXT_DERIVED_ENCODING.md`, `HIERARCHICAL_ARENA_STORAGE.md` — related research.

The design preserves the proposed models and their illustrative tests. The frozen wind campaign and individual AHFF checkpoint reports establish the implementation status and measured evidence.
