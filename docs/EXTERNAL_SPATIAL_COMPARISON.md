# External Spatial Comparison · proposed ESC.0–7

After independent foundation acceptance, compare SpatialLab with established implementations at equivalent service. No external dependencies or experiments have been authorized. Each stage needs its own review. Use the same traces, independent oracles and pinned controls for [CDST](SPATIALLAB_CONTENT_DRIVEN_SPATIAL_COMPACTION_AND_TRAVERSAL.md) once the relevant baseline exists.

## Research objective

Determine where SpatialLab is faster, equivalent, slower, more costly in memory or lacking useful capabilities. Compare service guarantees, deployment, generality and maintenance as well as correctness. Look for wins in complete applications even when individual operations cost more. Identify mechanisms worth recovering, optional interoperability and cases where an external backend is preferable. Aim to match or beat established implementations where useful. Leave the outcome open.

## Proposed sequence

### ESC.0 — External dependency and semantic qualification

- Acquire official pinned OpenVDB and NanoVDB source releases.
- Record source provenance, licensing and build configuration.
- Establish isolated optimized native C++ workers.
- Establish shared deterministic geometry, query and mutation traces.
- Establish independent correctness oracles.
- Document comparable and incomparable semantics.
- Verify CPU baseline operation.
- Keep ordinary SpatialLab builds independent of external dependencies.
- Establish reproducible benchmark tooling and result formats.

### ESC.1 — Storage and construction

- Empty and singleton worlds.
- Extreme sparse distributions.
- Spatially coherent occupancy.
- Dense and near-dense fields.
- Large uniform regions.
- Hollow geometry.
- Terrain, caves and layered information.
- Editable construction.
- Expanded declared worlds.
- Construction cost, live storage, peak memory and compaction.
- Storage after deletion and historical retention where applicable.

### ESC.2 — Spatial information acquisition

- Point queries.
- Coherent and shuffled demand.
- Negative coordinates.
- Neighbourhood acquisition.
- Occupancy and availability masks.
- Aligned and offset regions.
- Classification.
- Enumeration.
- Counting.
- Prepared access and repeated reuse.
- Concurrent independent readers.

### ESC.3 — Traversal and spatial exclusion

- Immediate hits.
- Short misses.
- Long exterior misses.
- Long interior empty corridors.
- Sparse distant hits.
- Thin diagonal geometry.
- Cave networks.
- Boundary and precision controls.
- Partially unavailable worlds.
- Coherent and shuffled ray batches.
- Hierarchical empty-space skipping.
- Relevant bounded-work and result-proof comparisons.

### ESC.4 — Mutation, publication and streaming

- Individual edits.
- Local and scattered batches.
- Large destruction events.
- Terrain streaming.
- Geometric replacement.
- Continuous edits.
- Multiple retained historical observations.
- Independent readers.
- Update-to-observation latency.
- Equivalent application guarantees.

### ESC.5 — Representative complete applications

- Headless voxel editing.
- Free-form construction and conservative occupancy.
- Visibility.
- Collision-oriented spatial acquisition.
- Material acquisition.
- Environmental geometry preparation.
- Repeated particle or entity sampling.
- Sparse persistent worlds.
- Predominantly static worlds.
- Frequently changing worlds.

### ESC.6 — General spatial fields and optional GPU evaluation

- General scalar, vector and discrete field storage.
- Sparse and dense numerical representations.
- Independent field preparation.
- OpenVDB and NanoVDB field capabilities.
- Historical AHFF and factorized representations.
- Analytical fields and sparse overrides.
- Whether SpatialLab would benefit from an optional general-purpose
  spatial field capability.
- GPU investigation as a separately controlled execution environment.

### ESC.7 — Architectural disposition

- Complete workload comparison matrix.
- Measured strengths and weaknesses.
- Crossover points.
- Suitable application domains.
- Storage and query mechanisms worth recovering.
- Potential optional external backends.
- Interoperability opportunities.
- Rejected alternatives and negative evidence.
- Recommendations for further spatial development.

## Required comparison principles

- Use actual independently developed external implementations.
- Use official pinned native builds.
- Do not substitute simplified project-authored imitations.
- Use equivalent resolution, geometry and physical support.
- Preserve equivalent occupancy and availability semantics.
- Distinguish topology-only masks from general numerical grids.
- Use each implementation's appropriate optimized accessors.
- Avoid deliberately inefficient point reconstruction.
- Compare equivalent coordinate ranges and precision.
- Include independent correctness references.
- Separate static access, mutable access and publication guarantees.
- Measure both raw native performance and complete application costs.
- Separate C++ and .NET native worker measurements from interop costs.
- Benchmark appropriately batched .NET-to-native integration separately.
- Measure preparation and conversion costs.
- Include actual allocated, live, peak and retained memory.
- Measure workload-dependent crossover points.
- Keep GPU comparisons separate from CPU-only comparisons.
- Preserve both favourable and unfavourable results.

Do not require an external implementation to reproduce a SpatialLab
contract it does not natively support without explicitly identifying
the additional adapter or representation involved.

Likewise, do not credit SpatialLab with functionality that has not
been implemented.

## Candidate controls

- Spatial.Core.Next at 7908e72.
- Any later qualified Next improvements.
- Original Compact.
- Original Uniform.
- Relevant historical octree and 64-tree implementations.
- Relevant historical midpoint and traversal accelerators.
- Conventional dense and dictionary controls.
- Official OpenVDB.
- Official NanoVDB.

Keep 7908e72 recoverable as the first formally selected ordinary spatial foundation comparison baseline.
