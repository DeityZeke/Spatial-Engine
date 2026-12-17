# Future SpatialLab research

The live sequence follows accepted AHFF.3A. Domain composition, structural physics, query-driven spatial computing and hierarchical rendering remain longer-term research. The handoff records checkpoint boundaries. [Current handoff](HANDOFF.md#next-development-sequence) · [Original moving domains proposal](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md#62-construction-in-moving-domains-future-consumer)

## Immediate sequence

**Separate proposal.** [Event-driven light on the shared lattice, Revision 2](../docs/SPATIALLAB_LIGHT_FIELD_PROPOSAL.md) is archived for future review. It requires separate authorization before any lighting implementation or timing. It does not change the environmental sequence.

**Sandbox.0-D** is accepted. Keep timer and tiering overrides diagnostic and defer writer staging reuse until an integrated constraint warrants it. Sandbox.1A covers demand-driven render preparation. Speculative occupancy representation work is paused. [Runtime diagnostics](../docs/Sandbox.0-D.md) · [Renderer](../docs/Sandbox.1A.md) · [Scale policy](../SPATIALLAB_DESIGN_REFERENCE.md#134-scale-validation)

**Sandbox.0** is accepted as the first integrated consumer. **WSVT.0** used its occupancy, edits, ray inputs and meshing behavior to test wide storage with virtual traversal. Compact remains the selected Sandbox profile. [Sandbox.0 report](../docs/Sandbox.0.md) · [WSVT.0 report](../docs/WSVT.0.md)

### Sandbox.1B — Expanded-world validation

[Accepted at `8e4efb7`](../docs/Sandbox.1B.md). The three terrain implementations passed the structural extent screen through 1,000× per axis. Larger working sets exposed publication costs and linear empty traversal. Preserve the sparse dictionary controls and WSVT.0 dispositions. Direct traversal helped local rays, with no consistent distributed or long-gap advantage. Revisit traversal if a consumer repeatedly casts through long gaps. Revisit preparation if a concrete frame deadline requires dense teleportation. Measure equivalent retired states over longer sessions before drawing native lifetime conclusions. Preserve the 448 km precision case for any future presentation work.

### Sandbox.1B-M — Storage characterization

[Accepted at `fcd137b`](../docs/Sandbox.1B-M.md). Retain Compact as the provisional integrated default. The mixed partition correction reduces copy concentration but local editing still depends on unrelated residency. The frozen adaptive dictionary saved live reader memory for the sparse mix (57%) and terrain (52%). It supports only frozen known-binary data. The corrected conventional interior penalty was +0.375 µs versus +0.373 µs Compact, so neither uniquely isolates local cost from residency. It has no matched writer or performance evidence. Revisit only for a real consumer with equivalent coverage, historical publication, workload and memory constraints.

**Compact per-root ownership and allocation consolidation.** The residual above tracked backing approached 248 B per location at 819,200 sites and stayed effectively constant across densities at fixed population. Root and page objects, arrays, headers and metadata are plausible contributors. Exact CLR attribution is open. About 48 B/site of residual would match the frozen adaptive reader there with everything else fixed. This is arithmetic only. Prior sibling and page SoA experiments did not test cross-root ownership. If memory pressure warrants it, first consolidate allocations with a contiguous AoS root-record control. Isolate field separation with cross-root or paged SoA only where justified. Preserve exact applicable queries and coverage. Check point and traversal parity, immutable publication, directory copies, page replacement, terminal growth, historical ownership and fragmentation.

Keep directory-dominated sparse history, matched writable adaptive storage, Compact construction traffic and temporary memory, distribution-aware encoding, contributor membership and staging, regional clearance or conservative distance evidence and consumer-owned evolving value blocks deferred.

Keep dense geometry preparation and per-frame streaming budgets deferred until a transition deadline matters. Carry the 448 km presentation case into any origin rebasing proposal. Long-range empty-space acceleration needs a measured consumer. Preserve warm-up and crossover methodology as a separate concern where order effects could change decisions. Assess long-term managed and operating-system memory recovery over equivalent retired states. Keep staging-map reuse deferred until an integrated workload establishes a need.

### Sandbox.2 — Obstacle-responsive flow

[Sandbox.2](../docs/Sandbox.2.md) was accepted at `bd89e13`. It tests direct read-only upstream shelter over independently published inputs. Keep exact repeated rays separate from repeated cells or barriers. Revisit preparation only for measured repetition and a meaningful cost. Keep manual ownership of retained observations.

Preserve direct shelter as a control for the [proposed downstream experiment](#environmental-research-sequence). Existing tracers wrap and can cross walls. Their visual behavior cannot verify obstruction.

### Sandbox.3A — Dense thermal reference

[Results](../docs/Sandbox.3A.md) preserve a homogeneous insulated control and [analytical tests](../tests/Spatial.Tests/ThermalTests.cs). Field evolution and ownership are independent. Every cell still participates in each exchange step.

### Sandbox.3B — Material exchange

[Results](../docs/Sandbox.3B.md) accepted at `5f7d049` retain 3A at `b27c80b` and add explicit mapping and signed material transfer. Require exact coverage and local accuracy gates before considering any coarse approximation. Preserve the slow full remap as a control for a future edit workload that actually exceeds budget. A future transport proposal would need an explicit transported quantity and boundary ledger. Conduction alone cannot validate advection.

### Sandbox.3C — Optional local detail

[Results](../docs/Sandbox.3C.md) accepted at `26f8c70` support structural and fixed fine detail in a coarse field. Each field can choose its own resolution independent of maximum address depth, simulation, observation and publication rates. Retain meaningful variation during condensation. One fixed source patch conserved energy but missed the mean and profile targets. The conventional representation sufficed for structure. No deeper tree requirement emerged.

Carry represented area once, accumulate contributions deterministically, test resolution artifacts and measure downstream invalidation in any wind comparison. Thermal symmetry supplies no directional flow law.

Unscheduled thermal questions include refinement halos around concentrated sources, automatic physical-gradient refinement, improved coarse–fine reconstruction, incremental stability reduction and the refinement-density crossover against uniform fine execution. Defer deeper nesting, independent substeps, activation and sleeping, sparse thermal storage and dirty publication until specific accuracy or cost constraints warrant them. Preserve the original questions about 4³ alignment, analytical backgrounds, local departures and condensation. A diagnostic threshold cannot justify dropping transfers.

### Environmental research sequence

The [downstream wind proposal](../docs/ADAPTIVE_DOWNSTREAM_WIND.md) gives the broader design. The [6C report](../docs/Sandbox.6C.md) sets the current review boundary. Every execution step requires separate authorization.

1. **Sandbox.3C** is accepted with numerical limitations. Retain the uniform fine thermal reference.
2. **[Sandbox.4A — Adaptive downstream wind](../docs/Sandbox.4A.md)** was accepted at `93c3dbb` for bounded formation with documented behavioral, numerical and timing limits. Preserve the [frozen reference](../docs/Sandbox.4A-plan.md), signed accounting and cold/warm records. Upstream blending and actual early transfers improved turning with different transit times. Opposing vectors still canceled. Adaptive preparation met the edit thresholds amid substantial drift. No integrated or independent merge win.
3. **[Sandbox.4B](../docs/Sandbox.4B.md)** and the [original world](../docs/Sandbox.4B-Original.md) were accepted at `4132969`. [4B-D](../docs/Sandbox.4B-D.md), accepted at `2ea281b`, demonstrates lane-local windows and explicit open-top evidence. Preserve the plane control and withhold any default change. Keep the constrained and supplied controls separate. Background restoration is explicitly authored. Check the coverage rule and persistent directional conflicts before selecting a model. Time-dependent disturbance lifetime remains open. [4B-R](../docs/Sandbox.4B-R.md) and its [supplement](../docs/Sandbox.4B-R-repeat.md) are accepted. Preserve binary and wide references, the distinction between boundary cell masks and projected area, and unresolved diagonal propagation.
   - **[4B-S](../docs/Sandbox.4B-S.md) accepted at `718ffa7`.** The forest study found a stable yet expensive active population. Preserve the direct uniform and binary controls, full-plane work evidence, supplied recovery and bounded visualization.
   - **[4B-F](../docs/Sandbox.4B-F.md) accepted at `b2ae145`.** Separate exact scalar acceleration from coupled shortening of recovery. Keep context-sensitive recovery distance and independent expansion duration as hypotheses. No automatic implementation sequence.
   - **[F2](../docs/Sandbox.4B-F2.md) exact reference.** Keep matched FXA, R, E, W and C controls. A bounded geometry-only merge lookahead ablation could test dense immediate resplits. Preserve independent background recovery distance and lateral duration as separate behavior research.
   - **[G0](../docs/Sandbox.4B-G0.md) accepted with limits.** Fixed traversal capture and exact response lookup worked. Empty passages condensed to one span. Original and forest E16 favored simple blocks for memory and dense for sampling. Retain [wireframe inspection](../docs/WindWeb-QuickStart.md) independently of runtime selection.
   - **[G1](../docs/Sandbox.4B-G1.md) accepted with limits.** Direct blocks reproduce fresh solves. Keep full reconstruction for historical semantics.
   - **[G1A](../docs/Sandbox.4B-G1A.md) accepted at `072d961`.** A1 is preferred experimentally. A0 remains the historical control and A2 is deferred. A1 fixes the unit response for uniform changes. Its internal numerical cutoff survives. A2 changes expiry and local E16 behavior, requiring separate evaluation. Retain recovery plus window filtering versus combined expiry, geometry-aware recombination lookahead and independent lateral exchange duration and background recovery distance. Introduce vegetation resistance, pressure-sensitive openings, strength-dependent penetration, turbulence and moving obstacles only as independently measured behaviors.
   - **[G2](../docs/Sandbox.4B-G2.md) accepted for directional feasibility.** Independent face-based oblique control, four/eight nearest and blended readers. D4 reduces intermediate RMS but misses near-obstacle and opening targets. Retain D2 as the cheaper continuous control. Require a separate matched near-axis and aperture study before trusting blends for routing. Keep predictive directional preparation, incremental geometry invalidation, regional and overlapping weather, rotational storms, dynamic disturbances, stream jumping, travelling gusts, separated recovery/exchange, scalar filters, packing, SIMD and parallel execution deferred. These are independent options. They need not precede another consumer.
   - **[Environmental weather](../docs/ENVIRONMENTAL_WEATHER_RESEARCH.md) proposed only.** Regional blends and additive disturbances, fronts, rotational storms, moving detail, independent environmental properties and biome transitions need bounded multirate validation. Locally selecting cached uniform winds may miss upstream interactions. Preserve an independent full spatially varying reference and separate visual particles from authority.
   - **[Persistent Wind Propagation Graph](../docs/PERSISTENT_WIND_PROPAGATION_GRAPH.md) deferred.** G1 measured unit scaling against full rebuilds. Require a material repair, dynamic propagation or distinctive gust benefit over simpler caches, with acceptable ownership and maintenance. Retire the runtime graph if these tests fail. Retain inspection. Defer response-run compression, packed prevailing-relative samples, SIMD and parallel execution. Consider shared airspace versus directional routes, bounded predictive preparation and disposable persisted derivatives only if justified. Compare P0 full rebuild and unchanged reuse, P1 geometry, P2 final response and P3 traversal before investing in incremental dependencies, gust histories or temporary cross-stream disturbances. Measure lookup, history, publication and invalidation, including new routes. Keep condensed publication and packing separate.
   - **Deferred SIMD and data layout.** Retain the scalar baseline and portable fallback. Compare contiguous uniform arrays, directional transfer buffers and structure of arrays. Evaluate Vector128, Vector256, AVX2 where supported, optionally AVX-512. Consider unsafe access only with separate measured benefit. Require numerical parity, complete workloads and attribution of layout versus instruction effects.
   - **Deferred parallel execution.** Investigate independent structural traversal, batched beams, dynamic refinement distribution, work stealing and transverse processing. Require explicit interaction barriers and deterministic accumulation. Where supported measure 1, 2, 4, 6, 8 and 16 workers, CPU and elapsed time and interference with competing game work. Consider combination with SIMD only after independent attribution. Neither investigation is scheduled.
   - **Longer term.** Preserve regional vegetation density, direction-dependent permeability, coarse attenuation, geometry-aware aggregate response, exceptional refinement driven by consumers, active-beam budgets, bounded working sets and graceful approximation under resource pressure. No implementation in 4B-R.
4. **[Sandbox.4C — Wind publication](../docs/ADAPTIVE_DOWNSTREAM_WIND.md#subsequent-representation-experiment)** compares floating point, signed components and packed prevailing-relative responses. Investigate quantization, fidelity, representation-specific invalidation and relaxation. Deferred unless a storage requirement justifies it.
   - **[Deferred scheduling](../docs/ADAPTIVE_DOWNSTREAM_WIND.md#deferred-directional-scheduling).** G2 lazy E16 D4 needed 145 solves versus 488 eager. Two required directions produced a 16.39 ms wait that inactive preparation alone cannot remove. Only after a demonstrated integrated constraint, compare lazy rebuilding with invalidation, required headings first, then budgeted predictive work over later ticks. Test bounded resumable spatial units, worst uninterrupted and total cost, coalescing pending edits inside availability limits, suspending speculation under churn and discarding incompatible work. Preregister staleness, solids, invalidated regions, cancellation and restart, reserves, current availability and the predictive win criterion.
5. **[Sandbox.5A](../docs/Sandbox.5A.md) accepted with limitations. [Sandbox.5B](../docs/Sandbox.5B.md) accepted with limitations.** The fixed-rate mixed air projection conserved heat and preserved the aperture pulse within the local gates. Keep the dense fine control. Fine A1 construction, global repairs, full heat mapping, timing drift and extent growth remain constraints.
   - **[Sandbox.5C](../docs/Sandbox.5C.md) accepted with limitations. [5C-L](../docs/Sandbox.5C-L.md) accepted with limitations.** Predictive refinement passed the original moving case. L1 retained connections exactly with a modest replay gain and substantial memory cost. Keep L0 and the fixed halo. Further thermal optimization should not displace the independent consumer. Investigate concentration-aware prediction separately. In 120 of 126 transfer splits no individual face contributed a majority of absolute incoming power. Median largest share was about 8.8%. Keep implicit regular connections, independent temporal refinement and approximate activity policies for separate experiments.
   - **[Sandbox.5D — condensed-native environmental transfer](../docs/Sandbox.5D.md) accepted with limitations.** Preserve spatial economy across operations as a proposed design principle. Use D2 as an adaptive comparison and D0 when demand covers all meter faces. Retain D1 as a coarse control. The D3 endpoint cache added time and ownership. Study the cost of full wind construction, owner indexing and global balance only with a demonstrated consumer need.
   - **[Persistent environmental transport](../docs/ENVIRONMENTAL_TRANSPORT_NETWORK.md).** Retain P0 corrected rates. Compare P1 bounded packets, P2 aggregated transfers, P3 changes and P4 coefficients only if separately authorized. Distinguish G0 routing from balanced air and preserve independent heat, smoke and moisture. Stop at 6A-C. Defer advanced graph comparison, buoyancy and feedback, stream switching, packets, gust fronts, regional weather, temporal refinement, SIMD, parallelism, lighting and packed wind representations.
   - **[Environmental fluid methods](../docs/ENVIRONMENTAL_FLUID_METHODS.md).** Candidate controls for transport, local flow, water, fire and moisture. Keep solver choice, resolution and extent local to each consumer. Preserve scalar references before considering acceleration. The [5A projection](../docs/Sandbox.5A.md#compatibility-and-boundaries) permits reservoir rate changes. Future fixed-flux tests must check each connected component. Test constant directional weights only with shared compatible faces and boundaries, then measure divergence after local weighting and clamping. No directional solver work scheduled.
   - **[Displacement](../docs/ADAPTIVE_DOWNSTREAM_WIND.md#displacement-at-geometry-changes).** Preserve 3B energy imports and exports. Resolve the G1A engulfed tracer explicitly. Air, smoke, suspended material, water and cosmetic particles need separate rules and accounts.
6. **[Sandbox.6A — independent smoke](../docs/Sandbox.6A.md) accepted with limitations.** The incremental schedule supersedes immediate heat and wind integration. Smoke owns conserved quantity, concentration, sources, transport, refinement, lifetime and immutable observations. Only published occupancy is consumed. Keep the [wind integration questions](../docs/ADAPTIVE_DOWNSTREAM_WIND.md#future-environmental-integration) for later.
   - [6B ventilation](../docs/Sandbox.6B.md) accepted with limits. V1 supplied a passive escape path with measurable connected replenishment and depletion. Revisit demand-driven backward supply or reservoir-assisted discharge only with measured shortfall, declared transport delay, membership and finite shared supply.
   - [6C](../docs/Sandbox.6C.md) for review. Direct advection and a vertical path moved smoke. Lower extraction was ineffective. Preserve the raw carrier drift and adaptive shear miss. [6D](../docs/ENVIRONMENTAL_SMOKE_RESEARCH.md) should isolate independent thermal influence, prevent double buoyancy and check combined ownership.
   - [Application inspirations, moving domains and the ship scenario](../SPATIALLAB_DESIGN_REFERENCE.md#622-reactive-worlds-and-moving-domains) guide future acceptance. Compare [connected reservoirs and continuous ordered segments](../docs/ENVIRONMENTAL_TRANSPORT_NETWORK.md#emergent-reservoirs-and-moving-segments) against local movement and the 6C chimney trace. Keep identity, frame, time of flight and mixed storage distinct.
   - [6A-C](../docs/Sandbox.6A-C.md) accepted. C3 preserved vertical detail while reducing loaded records and late cost. Keep the cubic control and dense reference, account for local error, global rebuild and retained contact capacity. The original late centroid gate still fails on C1. C4 remains a proposal.
   - Finish meaningful smoke work first. Reassess after each stage. Combine or omit redundant experiments. Then [Consolidation.1A–1G](../docs/POST_SMOKE_CONSOLIDATION.md) audits dependencies and balanced air, freezes the matched baseline, compares conventional chunks, existing layouts and microvoxel blocks, tests environmental storage and implicit links, selects and archives paths, repeats verification and reviews a workshop and public APIs. Preserve independent pointID, logical volumes and pitch. Separate activity from compression and reusable capacity from reclamation.
   - After consolidation resume selected polishing, light, water and the environmental backlog. Test inherited Y-dependent wind with sparse overrides against factorized and direct fields. AHFF.0 supplied storage evidence only.
   - [Logical water containers](../docs/ENVIRONMENTAL_WATER_VOLUMES.md) are future research only. Test capacity curves and hydraulic membership separately from room identity. No generic volume runtime.
7. **Later integrated workshop demonstration** would combine heat, smoke, chimney and doorway ventilation and exterior wind. Establish buoyancy, draft and conservation requirements before relying on these effects.

### Other research priorities

The longer-term aim is a persistent, environmentally reactive world with independent spatial consumers, representations, resolutions and simulation and publication rates. Other questions include water and conservation, weather, material transmission, light and sound, overlapping semantic volumes, connectivity, analytical time dependence and sparse local deviations. Separate authority, analytical background, spatial evidence, evolving deviations and consumer preparation. Test spatial and temporal response, equilibrium, stability, conservation where applicable, accuracy against higher-fidelity references and complete amortized tick cost. Extract shared mechanisms only from demonstrated independent needs. No additional consumer is authorized.

Plan one comparison against an independently developed external implementation. Use fixed workloads and SpatialLab configurations, and state resolution, output fidelity, validation and read-view ownership on both sides. Keep its results distinct from the project's conventional controls. Maintain automated headless verification and inventory runtime reachability before removing historical or experimental implementations. These priorities run alongside the sandbox work. [Comparison principles](../SPATIALLAB_DESIGN_REFERENCE.md#132-comparative-evidence) · [Experiment dispositions](EXPERIMENT_DISPOSITIONS.md)

## Provisional foundation and the first consumer

R1.8 is an independently usable, documented and validated provisional occupancy foundation. Preserve its spatial semantics and ownership and proof contracts while allowing signatures and physical choices to evolve from consumer requirements. The [R1.8 report](../docs/R1.8.md) records the three public profiles, retained regional capabilities, external integration and measured boundary costs.

R2.0 establishes constant, procedural and texture-backed wind with caller time, adjustable logical evaluation depth and an independent particle workload. Grouped payload-page directories, stable-hole rental, context-derived exact fields and writer-owned scratch reuse remain isolated candidates when a measured application warrants them. H5A remains a separate optional application-driven query study. [R2.0 wind report](../docs/R2.0.md) · [H5 opportunities](../docs/R1.7H5-opportunities.md) · [Arena tests](HIERARCHICAL_ARENA_STORAGE.md) · [Encoding tests](CONTEXT_DERIVED_ENCODING.md)

H4 established partitioned native publication with inherited authority. Keep wider fanout, native compression, depth-aware exact summaries, adaptive backing and packed terminal observation identity as independently justified experiments. A future coherent batch study starts with caller-owned buffers, acquired identity and proof parity before packet execution or SIMD. The G3B and R1.8 integrated harnesses provide distinct lifetime controls. [G3B review](../docs/R1.7G3B.md) · [H4 native directories](../docs/R1.7H4.md)

Give each optional consumer a preferred operating granularity, usually a logical lattice depth with lower values coarser and higher values finer. Choose sensible defaults for independent component storage, provider resolution, sampling support, maximum refinement, update cadence and fidelity. Track allocated, active, changed and requested work independently of theoretical addressable volume.

R2.1 measures direct quantization, regional preparation and independently held cadence. R2.2 builds an optional occupancy-aware shelter consumer over immutable views. Exact proof reuse depends on height, direction and publication. Held wind and geometry can diverge independently. Local openings and directional corrections remain R2.3 research, followed by integrated review in R2.4. Review a separate alternative wind model after R2.4. Keep spatial ownership, environmental influence, time and field migration independently specified. [R2.1 measurements](../docs/R2.1.md) · [R2.2 shelter](../docs/R2.2.md)

Develop the integrated sandbox alongside the individual consumer laboratories. Its scope can grow with independently exercised modules for weather, light, water, heat, sound, semantic volumes, object membership and other spatial behavior. Keep isolated fixtures so the combined world can expose and explain interactions, resource usage and scaling. [Integrated sandbox direction](../SPATIALLAB_DESIGN_REFERENCE.md#121-integrated-spatial-sandbox)

The R2/R3 roadmap also includes independent component resolutions, adaptive condensation, relative values and cache dependencies. [Hierarchical component composition and relative storage](COMPONENT_COMPOSITION.md)

<a id="r1-wide"></a>

### Wide Storage with Virtual Traversal

WSVT formalizes the R1-Wide proposal. WSVT.0 fixed the terminal region at 32³ cells, a publication page at 16³, and a virtual traversal brick at 4³. W2 showed cheaper grouped edits and complete mesh preparation, with higher standalone regional cost and a slower T2 primary ray replay. The faster T0 ablation motivates testing a fixed direct configuration only if a named consumer warrants another comparison. Broader mixed-width upper levels and value backing remain separate proposals. [WSVT.0 report](../docs/WSVT.0.md) · [WSVT specification](../docs/SPATIALLAB_WSVT_RESEARCH_SPEC.md)

## Adaptive Hierarchical Flow Field

AHFF.0 implements independently owned axis-factorized prevailing flow and measures it against equivalent full backing and narrow R2.4 controls. AHFF.1 adds immutable, exact owner-local operations. AHFF.2A adds optional exact prefix compression and leaves the explicit layout as the default. AHFF.2B compares direct records, depth masks and bounded compact addresses. Accepted AHFF.3A adds an experimental selectively evolving component with grouped immutable publication.

Use the AHFF.3A-E results and sandbox workloads to decide whether simpler single-contributor staging, localized validation, directory partitioning, compact branching, adaptive condensation or another change deserves a checkpoint. Analytical sampling, hierarchy materialization and demand-driven preparation each remain candidates. Earlier value encoding, exact sharing and approximation proposals remain separate research questions. Air and water can share a representation while keeping separate producers and evolution. [AHFF.2B report](../docs/AHFF.2B.md) · [AHFF.3A report](../docs/AHFF.3A.md) · [AHFF design](../docs/ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md) · [Adaptive Operating Band proposal](../docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [Comparison corpus](../docs/Wind-Baseline-Corpus.md)

## Spatial domain composition, merging and separation

Investigate independently configured moving spatial hierarchies that can overlap, form nested coordinate frames, attach, detach, absorb authoritative data, or extract regions into new independently movable domains. Keep spatial overlap, coordinate parenting, storage ownership, object identity, simulation ownership and environmental influence independent. Merging and absorption require explicit application-controlled operations. A domain can enter, traverse and leave another domain with its internal hierarchy intact.

Evaluate compatible aligned subtree grafts and immutable backing reuse before reconstructing data. Support independent source and destination resolutions and explicit transfer policies for preserving detail, adopting destination resolution, refining or coarsening locally, retaining overlays, and rejecting lossy transfers. Compare direct grafting with resolution conversion and transformed revoxelization. Define channel-specific composition and transfer rules for authoritative occupancy, materials, conserved quantities and required geometry. Invalidate derived caches when their dependencies change. Publish ownership, topology and coordinate relationships coherently. Held snapshots retain their original relationships, geometry and backing storage.

### Deterministic laboratory scenarios

1. A detailed ship enters, traverses and exits a coarse planetary domain while preserving its internal hierarchy.
2. A moving asteroid explicitly transfers its contents into a planetary hierarchy and retires its independent representation.
3. A fragment separates from a larger domain and acquires an independent transform and hierarchy.
4. Compare a compatible aligned subtree graft with transformed and revoxelized transfers.
5. Query overlapping domains at different resolutions before and after attachment, absorption and separation.

Measure transfer latency, copied bytes, reused storage, allocation traffic, refinement changes, information loss, conservation, query correctness and historical snapshot retention. Keep domain composition optional so single-domain deployments can omit its per-node metadata and recurring work.

## Adaptive multiresolution structural physics

Investigate an optional module with independently configurable spatial and structural hierarchies. Resolve impacts and contact at the finest necessary spatial resolution, propagate responses at coarser levels where accuracy permits, and use a coarse connectivity solve to direct refinement toward stress, deformation, uncertainty and failure. Combine bottom-up impact resolution with top-down refinement. Vary simulation resolution and update cadence independently of authoritative geometry. Coarsening settled regions must preserve permanent deformation, damage and other authoritative state.

Keep structural connectivity independent of spatial adjacency. Evaluate optional aggregate mass, center of mass, inertia, directional stiffness, damping, interface connectivity, stress indicators and failure criteria. Compare precomputed and demand-driven reduced representations with localized invalidation after construction, damage or material changes. Preserve momentum, appropriate energy accounting, force and torque consistency, interface compatibility and material-dependent response. Count each physical contribution once across levels. Establish strength from structural connectivity, interfaces and material response. Coarse occupancy, proximity and simple property averages provide insufficient evidence on their own.

Compare against fully resolved reference simulations with matched initial conditions and material parameters. Investigate adaptive refinement, structural substructuring, reduced-order modeling and multilevel constraint solving before choosing an implementation.

1. Validate a connected beam or block lattice against a full-resolution solver.
2. Combine fine impact with coarse regional load distribution.
3. Run a coarse superstructure solve with selective local refinement.
4. Combine multiresolution and multirate simulation.
5. Exercise localized deformation and connection failure.
6. Separate a fractured or disconnected part into an independent moving domain, sharing compatible backing where possible.
7. Scale to larger construction assemblies and optional articulated-body consumers.

Keep authoritative geometry separate from temporary simulation representations. Integrate attachment, merging, extraction and fracture through explicit composition operations. Define coordinate parenting, spatial ownership, structural connectivity and physical constraints independently. Measure contact accuracy, displacement, stress distribution, fracture location, momentum and energy errors, solver convergence and stability, active degrees of freedom, refinement costs, memory, tail latency and complete workload time. Kernel-only deployments can omit the module's metadata and recurring processing.

## Query-driven spatial computing and hierarchical rendering

Investigate a world-centric substrate where consumers discover, resolve and aggregate information through spatial addresses and independently configurable hierarchies. Test whether costs scale primarily with relevant interactions, actual changes, active simulation and requested output. Keep objects, geometry, fields and physical solvers independently authoritative and use spatial addresses to coordinate their results.

### Kernel and execution research

- Compare hierarchical spatial and attribute predicates using optional category-presence masks and numerical min/max summaries. Preserve exact, conservative, approximate and unresolved evidence. Conjunctions of correlated attributes require joint evidence or refinement when separate summaries can only establish independent matches.
- Evaluate query-specific termination conditions, sufficient-evidence policies, reusable parent-derived geometry and computations, coherent batches with shared traversal state, and bitmask tracking of pending and completed queries. Coherent traversal and invariant precomputation can inform the planned [R1.7F experiment](IDEAS.md#remaining-r17-experiments).
- Investigate registering demand on unavailable representations, local coordinate precision, implicit spatial identity, consumer-specific prepared data and bounded derived caches. Keep optional metadata with the capabilities that need it.
- Separate consumer-initiated query work, mutation-driven updates and dependency invalidation, and activity-driven simulation. Continue required physical processes at their declared cadence under low or zero observation demand. Compare dirty, active and demand-driven processing with capacity-wide scans where they can produce equivalent results.

### Optional rendering module

Compare conventional instancing, hierarchical region enumeration, multiresolution point rendering, per-pixel ray traversal, coherent screen-tile traversal and hybrids. Replay the same authoritative scenes at equivalent visual quality or quantify approximation differences. Investigate screen-space detail selection, hierarchical occlusion, reusable parent projections, query-guided streaming, progressive refinement and prepared GPU spatial pages.

Measure frame latency, image error, geometric detail, visited descriptors, pending queries, memory traffic, upload cost, resident and temporary storage, streaming delays and mutation-to-visible latency. Increase unrelated scene complexity while holding visible output and interactions constant. Maintain independent module tests, benchmarks, debug overlays and deterministic viewer scenarios. Keep the work at the level of optional research prototypes, separate from a production renderer, generalized spatial database, query language or universal scheduler.

### Prior art to investigate

- Euclideon Unlimited Detail, Geoverse and udSDK
- Bruce Dell, EP2898480B1 and US9842425B2
- QSplat and multiresolution point rendering
- GigaVoxels, ray-guided streaming and demand-driven data production
- Laine and Karras, Efficient Sparse Voxel Octrees
- Potree and hierarchical out-of-core point-cloud rendering
- GPU-Accelerated LOD Generation for Point Clouds
- Min-Max Modifiable Nested Octrees (M³NO) for spatial and arbitrary-attribute indexing

Use these references to frame experiments and compare assumptions. Establish SpatialLab's performance through its own measurements. Review applicable licensing and patent constraints before adopting specific techniques or external code.
