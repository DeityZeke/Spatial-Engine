# Ideas and experiments

These entries preserve exploratory fixtures, comparisons and deferred ideas. The handoff records the live checkpoint sequence. Measured results belong in their reproducible reports. R1.2 measured register operations, sequential and random-order reads, clipping, any-hit and first-hit DDA, and the independent dense reference. The R1.3 spacing sweep found that increasing separation grows directory probes while holding the four resident masks and sixteen fine steps constant. In R1.4 the 64-tree reduced far late-hit time, and the grid led short door rays and individual edits. Retain these workloads and snapshot comparisons when revisiting a backend. [Current handoff](HANDOFF.md#next-development-sequence) · [R1.2](../docs/R1.2.md#measured-primitive-benchmarks) · [R1.3](../docs/R1.3.md#measured-baseline) · [R1.4](../docs/R1.4.md#measured-comparison)

The [R1.6 matrix](../docs/R1.6.md#r17-experiment-order) prioritizes incremental root maintenance, then parent-grouped SoA and sibling-range trade-offs. In a follow-up mixed trace, add intermediate query rates inside the measured 1–16 queries/edit bracket before citing a finer break-even. Extend the empty-root sweep only when evaluating a root index, and pair it with fixed local rays and root-spanning edit checks.

## Remaining R1.7 experiments

| Checkpoint | Hypothesis and isolation |
|---|---|
| R1.7B2 | Completed. The fixed partition experiment eliminated all-root metadata reduction on stable edits and bounded deletion recomputation. Keep G, J and K to measure any adaptive or multilevel directory candidate against collisions, query overhead and retained storage. |
| R1.7C | Completed. Opt-in compressed siblings preserve exact and capped proofs and immutable readers. Keep the L depth sweep, K sparse roots, I dense residents and E/M edit regressions when revisiting path selection. |
| R1.7D | Completed. The midpoint index is opt-in for sparse axis-aligned rays over stable root membership. Preserve DDA for dense, short and multi-axis cases and the median control for future membership or spatial-pruning experiments. |
| R1.7E | Completed. Native solid regions and sparse exceptions use exact logical occupancy and immutable updates. Keep explicit occupancy, split and collapse, and inherited override controls for aligned shapes, fragmented data and per-cell edits. |
| R1.7E2 | Completed. Retain terminal runs, grouped split/overlay, mask-bound summaries and transient scratch as measured controls. See the [R1.7E2 review](../docs/R1.7E2.md). |
| R1.7B3 | Completed before composition. Retain recursive column layouts as an opt-in experiment and selected-column refresh as an independent consumer control. See the [R1.7B3 review](../docs/R1.7B3.md). |
| R1.7F | Completed. Keep scalar and the independent traversal switches for composition. Carry early hits, diagonal rays, 256-terminal misses, the large input set and both complete mixes forward. Coherent traversal and reusable parent-derived computations remain [research candidates](FUTURE_RESEARCH.md#kernel-and-execution-research). |
| R1.7F2 | Completed. Retain uncached demand, publication identity, backing identity and the eager and hybrid controls as opt-in experiments. See the [R1.7F2 review](../docs/R1.7F2.md). |
| R1.7G0 | Isolate optional dispatch and refine columnar access. Carry point-only packed SoA and sparse singleton storage into later ablations. Keep direct tiled scans and field-aware ray/classification as measured controls. [G0 review](../docs/R1.7G0.md) |
| R1.7G1 | Matched explicit ablations of directory, backing, routing and traversal. The feasibility review scopes compressed SoA and upper paths above compact pages. [G1 review](../docs/R1.7G1.md) |
| R1.7G2 | Matched native writer, mask bounds, traversal, optional observation and concurrency screens. Carry the measured tunnel, cavity, one-terminal, independent-root and cancellation controls. [G2 review](../docs/R1.7G2.md) |
| R1.7G2A | Measure packed SoA compression with a sparse rank-indexed prefix side array, immutable endpoints and resident singleton terminals. Keep branching spans and exact logical work. [G2A review](../docs/R1.7G2A.md) |
| R1.7G2B | Compress upper unary runs ending at a validated compact page seam. Keep page-local offsets and ordinary page traversal. The sparse reduction is measured and mixed-root ray cost limits use. [G2B review](../docs/R1.7G2B.md) |
| G2C | Measured compact native mixed branches and independently packed terminal words. Carry memory-sensitive native candidates alongside slot controls and track dense reads, packed replacement and exact proof budgets. [Review](../docs/R1.7G2C.md) |

The page experiment shows why placement belongs in every storage comparison. Dense resident strips amortize two-level page headers well. A world of one-brick roots pays the wrappers repeatedly. Use both workloads when changing page capacities or adding dense ranges.

R1.7H isolates repeated classification and repeated search expansion as candidate costs in the benchmark object adapter. Compare one region cursor and a bounded best-first traversal against the loose tree using shared exact predicates and output buffers. Replay the aligned and straddling bounds, sparse queries, duplicate IDs and exact nearest ties. If coherent object publication is useful for a consumer, add a separate stable and historical ownership comparison. Keep the sparse occupancy ray and root-churn controls independent. See the [R1.7H comparison](../docs/R1.7H.md).

R1.7H1 resolves the regional-discovery question with typed retained readers. Keep its present-bit, footprint-mask and containment ablations. H2 should compare near-first depth-first, bounded best-first and small-k selectors with stable exact distance/ID ties, sparse roots and an out-of-bounds query sweep. H3 should hold the H1 reader fixed while measuring sidecar lookup, candidate materialization, compact associations and coherent payload history. The 100,000-point representative workload separates partition discovery from representative gathering and sorting. See the [H1 measurements](../docs/R1.7H1.md).

R1.7H2 establishes retained nearest controls through one million surface points. Hold H2's sorted or best-first path fixed while testing H3 associations. Keep many coincident IDs, small-k and large-k results, unchanged bins, cross-bin motion and owner-compatible historical views in scope. Preserve the separate large-root query/publication comparison and the regional H1 controls. See the [H2 measurements](../docs/R1.7H2.md).

R1.7B measured compact two-level pages at 4.19 million unrelated resident bricks. Live managed storage fell from 65.53 to 33.28 MiB and peak worker memory rose from 678 to 830 MiB. The 256-local-edit latency regression persisted despite relatively small actual page writes. Keep construction staging, reusable mutation scratch and offline-built pages separate from directory and path compression work.

R1.7D leaves localized immutable membership updates, equivalent multi-axis budget arithmetic, tighter index coverage, heterogeneous root-level representation and specialized readers as separate candidates. Retain the off-axis, dense row, long early-hit and sparse-diagonal controls alongside the favorable gap sweep. A root-specific policy would need to compare ordinary occupancy mutations with actual membership changes and verify historical sharing.

R1.7E stages each edited path eagerly. A localized dirty-terminal or dirty-subtree batching experiment could reuse common paths across edits. Carry the current point-painted and brick-fed checkerboards, aligned cavities, fine tunnels and held snapshots forward as separate controls. Evaluate composed path compression using effective child coverage, including any solid or unavailable inherited state.

## Batched native uniform mutation (R1.7E2)

The [R1.7E2 results](../docs/R1.7E2.md) establish a grouped ordered edit trie with immutable publication and a simpler terminal-run control. The fine tunnel and checkerboard benefit from deduplicated reconstruction. Mask-based terminal bounds help when many mixed tiles need reduction. Keep the independent-roots and same-terminal cases as counterexamples to selecting the trie for every batch. Include both arena reuse and transient scratch when measuring allocation versus lifetime cost.

Compare the eager R1.7E writer with a staged edit stream that groups terminal changes, deduplicates dirty ancestors and reconstructs each touched mixed group once from the bottom up. Normalize redundant overrides and collapse uniform paths after resolving the batch. Preserve authoring order for overlapping coarse assignments and fine overrides, including unavailable coverage, canceled edits and complete retirement. Keep published backing immutable and reuse untouched groups across revisions.

Reuse the 64-cell tunnel, 128 scattered excavations, point-painted and brick-fed checkerboards, aligned cavities, and two and eight retained versions. Add a batch with repeated edits to the same terminal and a depth-30 single edit to expose setup cost when little work can be deduplicated. Measure staging and publication, transient slot writes, unique history, allocation and reclamation, query parity and complete workloads. Hold directory, terminal and traversal choices fixed. Compare against the existing explicit octree and both native layouts before R1.7G composition assurance. This is a separate write experiment.

## Early kernel experiments

| Experiment | Setup and evidence to retain |
|---|---|
| Primitive reference costs | Compare sequential and randomized reads over different working-set sizes, direct bit tests and single-block DDA. Use the results to interpret the complete query trace. Always record fixture, seed, hardware, build and runtime. |
| Door replay | Use one editable multi-chunk door fixture across backends. Replay open and closed states, exact and capped rays, odd logical levels before and after edits, and consistent publication. Include an unresolved interval before a verified hit to distinguish any-hit from closest-hit. Reuse later for cache invalidation and lighting. |
| Excavation | Carve a small hole from uniform implicit solid, verify the inherited and explicit-air values, and then refill it. Track subdivision, allocation growth and recovery of the uniform representation. |
| Inter-chunk sparsity | Keep populated chunks, their local occupancy and the order of ray intersections fixed while increasing spacing. Use matched long rays and fixed-length local rays as a control. Count directory probes, empty chunks crossed and local visits separately. Test a hierarchy above the brick directory if directory probes dominate. |
| Rays per edit | Sweep the ratio with identical traces and declared batch sizes. Separate mutation, summary reduction, publication and queries. Keep total elapsed time, edit-to-visible latency, query tails, resident memory and peak publication storage. Find the crossover for cached summaries before optimizing sibling pools. |
| Controlled and native layouts | First hold the terminal block and semantics fixed. Then compare preferred native layouts for promising backends. Use an independent oracle and preserve correctness checksums for both rounds. |

## Edge cases worth carrying forward

- A straight ray through a 4³ block crosses at most ten distinct cell interiors when edge-only and corner-only contacts are excluded. Compare local DDA against generating a ray mask, including mask setup cost. A set bit in a conservative candidate mask is only a candidate. Bit enumeration order does not establish nearest-hit order.
- Keep the empty/full quick checks, virtual octant masks, mask intersections, packed-child rank and physical child presence separate. C# masks shift counts, so validate local bit indices and guard operations before shifting or enumerating an empty mask.
- An object may straddle cells or be indexed above terminals. Parent summaries and exact queries must account for such contributions. Multiple contributors require correct last-contributor removal. Geometry can change while occupancy stays constant.
- A cached ray can cross regions that were empty at publication time. Later blockers in those regions need to invalidate the cached path. Validate snapshots and cache dependencies across root seams and unavailable coverage.
- For far-world coordinate tests, check negative positions, half-open boundaries, overflow and precision near root seams. Preserve integer topology and document where conversion to floating-point world coordinates loses usable resolution.

## Controlled optimization candidates

- R1.6 varies world extent, unrelated resident bricks and local complexity independently. Keep matched local and long rays, edits, memory traffic and retained reader snapshots visible in the results.
- The [R1.7C comparison](../docs/R1.7C.md) measured fewer allocated visits on unary paths and a per-branch detection penalty on dense points. If revisiting the reader, measure that cost against local rays and capped prefix replay. Keep any adaptive representation policy separate from the independent upper-root experiment.
- Keep dirty-root rebuild as an independent reference for incremental dirty-ancestor summaries. Preserve early termination only when the aggregate being propagated is unchanged. Geometry and cache invalidation can still need revisions.

## Demand-driven aggregate experiment

The [R1.7F2 review](../docs/R1.7F2.md) compares immediate eager, batched eager, uncached demand, snapshot-keyed and backing-keyed caches, and hybrid maintenance. The reader-owned bounded weak sidecar leaves authoritative presence, fullness and availability in the original writers. Requests use exact coverage and physical backing. Unavailable cells are counted separately from known occupied and known empty. Keep the two identity strategies for later composition and model lock contention and cold-fill allocation separately.

The synthetic relative-sum control reuses its delta contribution when only the inherited base or irrelevant provider input changes. A relevant provider revision or mixed absolute values require validation under the new dependency key. Carry the historical provider frame, explicit configuration, unavailable coverage and compensation checks forward. Keep generalized component representation, compensation and rebasing in the separate [R2/R3 roadmap](COMPONENT_COMPOSITION.md#bulk-operations-and-aggregate-caches).

The prototype caches requested logical footprints and full child reductions. Localized replacement invalidates an affected backing identity while unchanged children stay eligible. A small direct-mapped cache can displace upper-level results with child entries and increase complete latency. Test compact child-validity masks, admission policies and independent request synchronization if composition warrants a follow-up.

Vary mutation/request ratio, publication batch size, locality, logical depth, cold and warm requests and edits in never-requested regions. Record first-request cost, hit rate, invalidation, reconstruction, version checks, memory, old-reader behavior and complete elapsed time. Authoritative bits and topology remain immutable. Any cache populated by concurrent readers is derived from the exact immutable group it represents. Defer optional consumer channels and reusable cache infrastructure until an isolated kernel fixture demonstrates a benefit.

## Deferred publication and spatial observation research

These ideas come from the Spatial Publication and Distribution Kernel v3.0 addendum. The full separate proposal was unavailable for direct review. Preserve localized change and acquired observation in SpatialLab. A downstream experiment could build distribution, subscriptions and delivery around those contracts when a specific consumer needs them.

| Candidate | Controlled next step |
|---|---|
| Reusable masks and topology | Compare shared Morton, virtual-octant, face, child-offset and depth lookup data with direct arithmetic. Reuse invariant neighborhood templates by configuration, including observers at the same logical resolution. Measure lookup footprint and cost with coherent and shuffled workloads. |
| Implicit identity and compact storage | Derive slot, bounds, depth and child identity from address, traversal state and parent presence masks. Compare AoS, SoA/AoSoA and immutable pages with compact page-relative references. Probe page overflow, rollover, reference relocation, reuse with generation-qualified handles, and reclamation after the last reader releases a snapshot. |
| Cache dependency identity | Use immutable group identity or a generation-qualified handle plus aggregate type, logical footprint and policy. A changed contribution needs new identity. Keep explicit dependency vectors for resources that cross independently changing groups. Validate cold and warm hits without walking the unchanged subtree. |
| Prebuilt immutable regions | Compile canonical occupancy and acceleration data offline. Represent sparse authoritative additions, replacements and explicit removals over that base. An absent override inherits the base. Validate traversal and summaries across edits, especially carved space inside a formerly full region. |
| Representation boundaries | Measure mutable edit storage, published kernel state, prepared consumer resources and serialized bytes separately. Reuse backing storage when the formats and lifetimes permit it. Evaluate compression in its intended access path. |

**Spatial Observation and Publication** is a future optional consumer with its own runtime, independent correctness oracle, benchmarks, scenario inspector and shared renderer overlays. Keep object membership separate from solid voxel occupancy. Choose source chunks, observer footprints, rendering regions and simulation partitions by logical address and resolution. They can span, subdivide or cross physical storage nodes as needed.

A deferred offline fixture could move entities between source regions, compare shared stationary observer membership with a brute-force oracle, and vary logical neighborhood resolution, observation cadence and change density. Candidate observations include versioned regional state, subscriptions, migration, dirty sources, compatible prepared results and residency selection. Compare independently prepared results with shared queries and measure observer reuse and demand-driven preparation before adding transport. A future publication adapter would own recipients, policy, encoding and delivery.

Track residency, activity, observation, preparation and consumption independently. Prepared resources can be requested, produced, leased, retired and reclaimed according to their dependencies and reader lifetimes. Test this first in bounded workloads. An optional replay history and generalized scheduling are distinct follow-up decisions.

## Deferred consumer experiments

- R2.1 demonstrates workload-dependent regional reuse. Future consumers can test source-specific invariant phase preparation, narrower justified contextual keys, or validated retained membership after data shows sufficient reuse. Keep buffer lifetime, source/time/depth context, actual changes and full consumer cost explicit. [R2.1 report](../docs/R2.1.md)

- **Shelter dependencies.** Compare ray-footprint invalidation against conservative publication identity when layers cover larger scenes. Include a door whose influence extends far downstream and an unrelated distant edit. Compare several height layers or short retained-observation slots where a single layer falls back frequently. For R2.3, measure a small opening and wall-edge scenario before considering direction sectors or broader geometric influence maps. [R2.2 report](../docs/R2.2.md)

- **Directionally influenced consumers.** R2.3 measures an XYZ coverage block, a single layer, exact prepared final velocity and independent held policies. Review occupancy-profile limits, display diagnostics, and the shared geometry/time selection boundary in R2.4. Time-only invalidation can be reevaluated for a certified time-independent source. Larger coverage, finer dependency footprints, directional sectors and separate held corrections need individual evidence. [R2.3 report](../docs/R2.3.md)

- **Semantic volumes.** Test two nested regions and a third crossing region. Validate tags, deterministic rule precedence, influence composition, and changes after moving or removing one record. Compare coarse candidate indexing with exact shape membership. A single region record should cover many cells without per-cell copies.
- **Physical containers.** Open a gate between two known-capacity tanks. Check conserved total amount across different resolutions and boundary changes. Keep capacity, quantity, partial fill, permeability and connectivity independently queryable. For a region with positive usable capacity, divide total filled volume by total usable capacity to compute its fill fraction. Compare ray medium segments with a geometric reference.
- **Construction in a moving domain.** A later fixture could rotate a populated assembly, verify unchanged local addresses and compare transformed ray hits against a world-space reference. Remove a connector and compare connectivity and aggregate mass properties with an independent rebuild when structural behavior is in scope. Keep rigid motion separate from edits to the local lattice.
- **Fields and propagation.** Weather can update provider time or position without mutating topology. For probes, sweep spacing, sample footprint and ray inspection independently. Test light removal, thin-wall leakage and a door edit. Acoustics begins with direct path obstruction and transmission before reflections.
- **Larger combined visual laboratory.** A moving submarine remains a deferred combined test for structural edits, sealed compartments, water ingress, lighting, acoustic occlusion and environmental sampling. Sandbox.0 starts much smaller and progresses alongside individual labs. Keep each constituent benchmark runnable so it can explain a cost in the combined scenario. [Sandbox scope](HANDOFF.md#next-development-sequence)

The [future research agenda](FUTURE_RESEARCH.md) records explicit composition and transfer between moving domains, adaptive structural simulation, and query-driven spatial computing and rendering. These are later experiments with independent acceptance criteria.

## Module comparisons and visual diagnostics

- Run three configurations independently. Use a core-only baseline, an isolated module with declared dependencies and an explicitly composed integration scenario. Share deterministic traces across correctness tests, headless benchmarks and viewer replay. Record the active modules, dependency and diagnostic settings, compatible backends, snapshot consistency and update order. Establish independent correctness evidence and isolated measurements before integrating a module.
- Show consumer state through the shared renderer and reuse the published domain pose for moving overlays. Label truncated or downsampled displays. Keep display depth, sample footprint, ray inspection cap, simulation activation and overlay visibility independently controlled.
- Report diagnostic-on and diagnostic-off costs, inclusive and exclusive query timing, peak memory and elapsed time under overlap. Count shared allocations once and keep visualization costs separate.

See the [benchmark campaign](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md#12-benchmark-campaign), [deferred module comparisons](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md#127-module-scenario-comparisons-deferred-until-relevant-modules-exist) and [future release campaigns](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md#15-release-campaigns-and-implementation-checkpoints) for the full plan.
