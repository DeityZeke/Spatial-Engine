# Post-smoke consolidation research

18 December 2026. [6D](Sandbox.6D.md) accepted with limitations. [1A audit](Consolidation.1A.md) accepted. [1B baseline](Consolidation.1B.md) accepted with gaps. [1C competition](Consolidation.1C.md) accepted with limitations. [1C-L](Consolidation.1C-L.md) accepted with limitations. [1D](Consolidation.1D.md) accepted with qualifications. [1E](Consolidation.1E.md) accepted with limitations. [1F](Consolidation.1F.md) accepted with qualifications. [1G](Consolidation.1G.md) accepted with limitations. [2A](Consolidation.2A.md) accepted with qualifications. [2B](Consolidation.2B.md) accepted with qualifications. [2C](Consolidation.2C.md) accepted with qualifications. [2D](Consolidation.2D.md) accepted with qualifications. [2E](Consolidation.2E.md) accepted with limitations. [2F](Consolidation.2F.md) closes this campaign for independent review. No migration or later execution is authorized. Follow the [principles](../SpatialLab-Design-Principles.pdf), [design reference](../SPATIALLAB_DESIGN_REFERENCE.md), [method](../SpatialLab-Experiment-Method.md), [dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md) and [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md).

## Consolidation.1A | Architecture and dependency audit

Trace references, public APIs and actual call sites in Spatial.Core, occupancy, object and bounds indexes, wind, active flow, balanced airflow and transport, heat, smoke, Godot, benchmarks and historical code. Inventory duplication, deprecated paths, unnecessary abstraction, consumer rules in shared foundations, unintended dependencies, implicit relationships and overlooked conventional controls. Identify who owns balanced air geometry, solve, rates, revision compatibility, invalidation, remapping, fallback, reader lifetime and cost. Check for hidden mandatory producers.

Build and exercise isolated clients with heat alone, wind alone, smoke without either, each optional integration independently, and Core without environmental modules. Require library use without Godot and consumers with their own physical stores addressing the same lattice. Retain the dependency graph and failing examples.

The [build and runtime maps](Consolidation.1A-Dependencies.md) distinguish the usable binary surface from internal research hosts. Keep A intact, test [B simplifications](Consolidation.1A-Simplification.md) independently, and permit the [C proposal](MICROVOXEL_FIRST_ARCHITECTURE.md) to fail independently of B. Include a competitive conventional writable chunk control. [Neighboring airflow influence](ADAPTIVE_DOWNSTREAM_WIND.md#neighboring-airflow-influence-and-induced-movement) remains separate future research.

## Consolidation.1B | Matched baseline before cleanup

The [coverage manifest](Consolidation.1B-Benchmark-Inventory.md) was sampled under the [plan](Consolidation.1B-plan.md). [Actual coverage](evidence/consolidation.1b/coverage.csv) includes 24 measured groups, three verified only and two deferred. Keep the [baseline and runner](../scripts/Consolidation1B/README.md) for later repeats. 1C measured a writable sparse control. Zero exterior ownership remains future research. [Measured ceilings and rejection tests](Consolidation.1B-Opportunities.md) qualify the longer research agenda below.

Freeze build, hardware, runtime, seeds, requests, ownership, coverage and correctness gates before changing organization. Repeat on the same machine for each comparison. Historical runs guide fixture choice. Acquire a fresh baseline across every supported implementation.

| Tier | Required coverage |
|---|---|
| Quick | Signed addressing, boundaries, mixed depths and odd levels, occupancy, point and neighbor reads, smoke tests for each consumer and basic edits |
| Standard | Batch and coherent queries, rays and closest hits, classification, counts, enumeration, regional operations, object indexing, bounds, radius, frustum and nearest queries |
| Extended | Sparse and dense populations, long empty traversal, construction, local and dispersed edits, publication, retained readers, idle and disabled costs, integrated workflows |
| Historical | Pinned commands, runtime, datasets and expected results for comparison or recovery of superseded paths |

Measure absolute complete latency, throughput, tails, allocation, reclamation, GC, live, peak and historical memory. Record initialization, CPU, steady and amortized costs, noise controls and failure traces independently.

### Environmental fixtures to freeze before cleanup

* Archive the [6C](Sandbox.6C.md) restored room, lower 2 m/s draft, high route, arch, chimney first and last arrival and the failed shear and raw uniformity checks. Include geometry revision changes and retained readers.
* [6D](Sandbox.6D.md) adds the same low stream with 0–16 m/s sensitivity, fixed-area separation, clean air established before emission, fixed sources across the stream and 8 s allowance. Keep cumulative capture distinct from late discharge.
* Preserve real 4 m, 1 m and locally refined thermal readings with .25 m smoke. Measure H0/H1 with independent sources, W1 and compatible W2. Distinguish the cost of applying an influence, transferring a conserved quantity and balancing the carrier. No hidden mutable state or mandatory producer.
* Replay the integrated fireplace history, separate enabled, idle and disabled ownership, one and two rooms, the 40/5 Hz publication comparison at fixed advancement, local aperture edits, invalidation, contact reconstruction, capacity and dense exterior work. Require matched freshness when comparing alternatives. Compare conventional implicit neighbors and simpler source controls before adding infrastructure.

## Consolidation.1C | Writable adaptive chunk competition

[Results](Consolidation.1C.md) cover M0 and M1 below. Keep the matched clipping and internal gaps separate. The [regional penalty](Consolidation.1C-Storage.md) motivates a narrow packing test. M2, M3 and the broader design comparisons remain proposals requiring authorization.

### Future competing microvoxel architecture

Can a simpler block implementation retain SpatialLab's useful discoveries while lowering cost or complexity? Preserve pointID semantics, independent consumer pitch, immutable publication, retained history, exact coverage and query behavior. Compare competent implementations with matching mutation and reader contracts.

| Candidate | Experiment |
|---|---|
| M0 | Current Spatial.Core implementations with independently useful mechanisms retained |
| M1 | Conventional chunk directory with uniform, sparse and dense local states and efficient transitions |
| M2 | Compact microvoxel blocks with inherited values, sparse overrides, activity masks and implicit regular connectivity |
| M3 | Add individual justified hierarchy accelerators to M2 and measure each contribution |

Test contiguous local arrays with AoS and SoA controls, compact descriptors, array ownership, palettes, adaptive operating bands, binary versus wide subdivision, virtual logical traversal, localized edits and copy-on-write. A proposed three-bit axis mask in a 4³ block would select 1 uniform value, 4 along one axis, 16 across two or 64 independent values. Test each orientation, lookup, mutation, promotion, conversion, selection, publication and churn cost before keeping it. Measure multi-axis residuals and compare full detail. Neither trees nor blocks receive a presumption of superiority.

## Consolidation.1D | Independent Microvoxel-First Architecture

[1D results](Consolidation.1D.md) and [MicroLab](../scripts/Consolidation1D/README.md) remain available. Preserve A, the separate simplification question B, [writable conventional controls](Consolidation.1C-L.md) and the [independent C experiment](Consolidation.1D-Architecture.md). Environmental work and [external comparisons](EXTERNAL_BENCHMARKING.md) remain future research. Later sections describe proposals, without authorization to execute.

## Future environmental storage

Compare conduction, moving heat, predictive refinement, smoke accumulation, condensation, ventilation, wind traversal, balanced air-to-heat transfers, geometry changes, dormancy and reactivation with matched fidelity. Keep local receiving detail ahead of narrow transfers. Repeat [6B's opening](Sandbox.6B.md) over one loaded slab with unrelated residency varied. Count actual touches, rebuilds, retained working memory, observation costs and changes in error. Compare implicit regular links to explicit mixed faces. Test equilibrium separately from through-flow simplification with delay, inventory and transient response controls.

[6A-C](Sandbox.6A-C.md) ended accumulation at 1,024 s with 256 uniform meter records, 640 slabs in 160 groups and 6,144 fine records in 96 groups. The 7,040-record C3 owner used about 3.64 MB versus dense 590 KB. It retained 2,621,440 bytes of contact capacity. About 90% of used contacts connected like shapes. A reloaded 6B fixture has a different allocation history.

| Hypothetical packed C3 payload | Bytes |
|---|---:|
| 512 descriptors × 16 | 8,192 |
| 7,040 double masses | 56,320 |
| 7,040 double deltas | 56,320 |
| Two 64-bit masks per meter block | 8,192 |
| Illustrative subtotal | 129,024 |

This is arithmetic only. Boundary mapping, prediction, lookup, allocator slack, publication, temporary conversion and ownership are missing. Compare measured owners, peak storage, reactivation and many-region reclamation before drawing conclusions.

### Preserve the 6B repair and 6C influence workloads

Reproduce [6B](Sandbox.6B.md) from C3 at 1,024 s. Pulse a single .25 m roof tile at (−14,31,−14) for .025 s and close for 12 s. Four slab records in one meter family became 64 fine records. All 7,100 leaves participated and 21,816 contacts were reconstructed. Total through recondensation reached 43,452, with the restored group back in slab form at 1.5 s. Compare implicit connectivity and microvoxel candidates on the identical vertical profile, first transfer, post-close trajectory, cost of unrelated work and held observations. Keep continuous and reloaded owners separate. C3's contact allocation depended on the lifetime high-water mark. The 4 m dense exterior could cost as much as or more than the adaptive interior. Repeat with fixed local motion and varied empty height.

[6C](Sandbox.6C.md) adds a prescribed lower stream, direct interception, vertical arch, raw environmental divergence and a balanced 1 m lift into .25 m smoke. Preserve the shear discrepancy. Audit repeated sampling and the reference to the scaling executable required to use its research-only projection. Compare the [future segment and reservoir proposals](ENVIRONMENTAL_TRANSPORT_NETWORK.md#emergent-reservoirs-and-moving-segments) only after consumer need and baseline review. Use [application scenarios and moving domains](../SPATIALLAB_DESIGN_REFERENCE.md#622-reactive-worlds-and-moving-domains) for API review.

## Consolidation.1E | Architectural component isolation and hybrid selection

[Matched results](Consolidation.1E-Performance.md) support bounded L2 as the ordinary experimental control and sorted L2 as a smaller restricted candidate. Preserve independent C for detail and direct mutation. [Proposed selection](Consolidation.1E-Selection.md) · [HybridLab](../scripts/Consolidation1E/README.md). The original cleanup proposal below remains deferred.

### Deferred selection and cleanup

Name fastest, lowest-memory and simplest adequate options per workload. Identify a general default, justified specializations, experimental paths and archival candidates. Mark superseded interfaces and preserve recoverable runnable snapshots, historical tests, data and commands. Separate production libraries, optional modules, experiments and benchmarks. Require demonstrated common needs from multiple consumers before proposing a universal framework.

## Consolidation.1F | Ordinary architecture selection

[Measured consumers](Consolidation.1F-Performance.md) support the [accepted experimental sorted adaptive foundation](Consolidation.1F-Decision.md) for persistent ordinary worlds. Compact remains installed. Preserve native fixed and E1 controls. No production change authorized.

## Consolidation.1G | Adaptive Fine-Detail Promotion and Traversal

[Evidence](Consolidation.1G.md) supports optional inherited authority and local refinement on the unchanged F2 row. Use [workload-specific controls](Consolidation.1G-Decision.md). The automatic page threshold missed selection. Publication frequency changes allocation conclusions. Whole-root classification can use exact volume deltas, but unrelated rays and partial requests remain costly. [Fine Detail lab](../scripts/Consolidation1G/README.md) · [Research inventory](Consolidation.1F-Decision.md#future-research-inventory).

## Consolidation.2A | Production Compatibility and Migration Candidate

[Review record](Consolidation.2A.md) · [Decision C](Consolidation.2A-Decision.md) · [Contract boundaries](Consolidation.2A-Compatibility.md). The candidate proves ordinary immutable publication, direct masks and optional local reuse. Preserve Compact and separate Uniform. [Detail work](Consolidation.2A-Architecture.md#detail-boundary) remains independent. Next is the preferred ordinary migration candidate.

## Consolidation.2B | Module Ownership, Dependency Isolation and Consumer Reassessment

[Evidence](Consolidation.2B.md) establishes narrow public binary routes for ordinary occupancy, object discovery, wind, flow, heat, smoke and prescribed volume balance. Keep the [ownership and timing qualifications](Consolidation.2B-Decision.md). Application wiring controls freshness and source identity. Existing internal helpers remain research controls.

## Proposed Consolidation.2C | Consumer simplification and inactive processing

[2C results](Consolidation.2C.md) support lazy exterior allocation and conditional sparse smoke. C3 remains the loaded reference. Preserve [2B opportunities](Consolidation.2B-Simplification.md) and the [updated register](Consolidation.2C-Architecture.md). No automatic storage switch.

Keep [wind](ADAPTIVE_DOWNSTREAM_WIND.md), [propagation graph](PERSISTENT_WIND_PROPAGATION_GRAPH.md), [fluid methods](ENVIRONMENTAL_FLUID_METHODS.md), [transport](ENVIRONMENTAL_TRANSPORT_NETWORK.md), [weather](ENVIRONMENTAL_WEATHER_RESEARCH.md), [smoke](ENVIRONMENTAL_SMOKE_RESEARCH.md), [lighting](SPATIALLAB_LIGHT_FIELD_PROPOSAL.md) and [water](ENVIRONMENTAL_WATER_VOLUMES.md) as separate research tracks. Distinguish a supplied influence from a conserved exchange.

### Proposed Consolidation.2D | Connectivity, sampling, publication and consumer implementation consolidation

Measure implicit regular contacts and localized reconstruction against the 21,816-contact pulse. Test resolved geometry handles and batched acquisition with zero to 256 inactive neighbors. Require unchanged coverage, face ownership, first discharge and replenishment, coherent publication, retained reads and complete costs. Separate topology reuse and observation demand. Revisit thermal equilibrium proofs, fixed wind frontiers and client dependencies only at demonstrated boundaries.

* 2C accepted with qualifications.
* [2D findings](Consolidation.2D-Decision.md) accepted with qualifications. Local geometry and immutable observations are promising. Ordered repairs remain conditional on edit frequency and memory. Preserve the [principles audit](Consolidation.2D-Principles.md) and [future thermal regions](THERMAL_REGION_RESEARCH.md).
* [2E assessment](Consolidation.2E.md) and [simplification inventory](Consolidation.2E-Selection.md) cover matched cases with [explicit gaps](evidence/consolidation.2e/coverage.csv). The [2F closeout](Consolidation.2F-Decision.md) records a bounded migration recommendation and [verified restoration](Consolidation.2F-Archival.md). [Thermal revisit](THERMAL_REVISIT.md) remains separate.
* 2F reviews archival, deprecation and documentation cleanup.

Each later checkpoint requires subsequent authorization. Preserve independent tracks for lighting, water, regional weather, moving domains, fine detail, coordinate compression, scheduling, SIMD and low-level optimization, parallelism, GPU compute and external benchmarks. No production replacement, source deletion, historical cleanup or simulation redesign follows automatically. Keep pressure research, general reservoirs, thermal regions, universal activity or storage frameworks and full wind replacement deferred.

### Deferred baseline repetition

Rerun 1B. Record capability regressions, any historical losses, whether selected implementations remain best supported for intended workloads, changes in memory, allocation and latency, and whether dependencies and implementation complexity improved. Isolate organization-only changes from algorithm changes and noise using separate commits and matched runs.

### Deferred integrated demonstration and API review

Consider a small editable workshop with fine multi-material geometry, excavation, doors and windows, heat, airflow and smoke. Show each independent resolution and its cost as geometry changes. Supply minimal standalone examples of each selected public API.

## Rejection conditions and exit

Reject a foundation requiring a record per address, shared physical layout, finest pitch for all consumers, global environmental refinement after fine edits, horizontal duplication of an altitude profile, cube-aligned logical membership, allocation of every intermediate depth or unrelated environmental systems. After verification and review, resume selected implementation polishing, light, water and the remaining environmental backlog.
