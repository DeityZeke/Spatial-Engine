# Consolidation.2A | Production compatibility and migration candidate

Frozen before implementation and measurement. Main b8c4e40d210084737203563275ebf2cdec3ef47b, clean including untracked status. [1G accepted with limits](Consolidation.1G-Decision.md). [Method](../SpatialLab-Experiment-Method.md) · [principles](../SpatialLab-Design-Principles.pdf) · [roadmap](POST_SMOKE_CONSOLIDATION.md). Compact remains the default. Stop at independent review.

## Inventory and hypotheses

A compatibility obligation is semantic (mandatory for claimed operations), B is consumer function (strong objective), C is source fidelity (optional). First column codes below apply to components, separately from compatibility. Use the [dependency audit](Consolidation.1A-Dependencies.md), [simplification inventory](Consolidation.1A-Simplification.md), [1B baseline](Consolidation.1B.md), [1C](Consolidation.1C.md), [layout](Consolidation.1C-L.md), [1D](Consolidation.1D.md), [1E](Consolidation.1E.md), [1F selection](Consolidation.1F-Decision.md) and [1G](Consolidation.1G.md).

| Action | Component, role and users | Evidence, risk and replacement | Compatibility |
| --- | --- | --- | --- |
| A retain | Signed lattice, half-open cell and ray rules for all modules | Keep floor division and range. Make integer ordinary cubes independent of storage. | A |
| B simplify | R1.8 world and view, hot reads in terrain and environment | Preserve stage/publish/acquire. Replace object dispatch and profile checks with a concrete pair. New names and value conversions allowed. | A/B, C optional |
| C rewrite | F2 writer and Hash256 directory, sandbox building | Keep sorted changed partitions, bounded retirement and inline minority. Remove dictionary alternative and unconditional publication. Compare cancellation and editing overhead. | A/B |
| D replace | Compact tree pages and duplicated region readers | Use nested XYZ masks for ordinary terrain and material. F2 wins persistent workloads, risks point and burst cost. Keep bounded ordered output. | A/B |
| E optional | Clipping and coarse summaries for long gaps, Uniform authority for large shapes | Reuse membership-neutral metadata. Measure edge deletion. Preserve Uniform for arbitrary inheritance. Test one bounded background plus local exceptions outside ordinary storage. | A for supported cases |
| F historical | Lean, fixed chunks, E1, 1D path C, compressed paths and parent-column layouts | Cheap point, prefix, sparse and fine counterexamples. Keep implementations runnable. No automatic backend selection. | B |
| G future archival candidate | Temporary imports, selector switches, forced encoding and duplicate research instrumentation | Reproducibility still needs them. Own selected source directly in candidate. | C |
| H defer | Nearest, object association and distance trees, prepared components and detailed query instrumentation | Specialized bounds, ordering and research dependencies justify separate review in 2B. No claim of migration. | B deferred |
| I independent | Terrain extraction, Heat material, Wind shelter, Smoke solid maps, balanced air, Godot | Preserve rules outside the assembly. Use narrowly adapted real access paths and identity checks. | B |

## Intended implementation

Standalone Spatial.Core.Next with no references beyond framework, no generated imports or friend consumers. Concrete OccupancyWorld with Set, Replace, Discard, Publish, Acquire. Immutable observation with GetCell, Classify, Count, Presence, Mask, Copy, Resolve and Cast. Signed ordinary integer grid, known empty default, explicit unavailable plane, aligned 4/8/16 reads and bounded offset operations, half-open clipping, any and closest with gap evidence, inspection and work stops. One writer releases one immutable reference. Preserve identity on effective no-op by local comparison. Optional direct, clipped or grouped traversal. No global detail dispatch. Test independent attachment outside the library. Preserve untouched old API as rollback.

Can a single owned layout preserve the prototype's cost and handle existing workloads? Can direct replacement, local handles and logical word reads avoid real work? Are simpler revisions justified by end-to-end performance and independent use? Compare source files, nonblank hand-written source, declared types, methods, dependencies, dispatch, setup, relocation and deferred functionality separately.

## Tests, controls and gates

1. Validate against literal signed grids, exhaustive local masks, counts, ordered and truncated outputs, replacement and removal, coverage, boundaries, invalid inputs, identity, cancellation, historical values and local handle rejection. Independent ray-box enumeration with absolute interval tolerance 1e−9 on small tests, ties, reversals, gaps and stops. Concurrent single writer with held readers. Separate binary-only client exercising five roles. Any unexplained semantic mismatch blocks that capability. Preserve failed evidence, allow one bounded alternative correction per issue and continue independent work.
2. Fresh Compact, Lean and Uniform where applicable, unchanged F2, fixed chunks, E1 point comparison and native candidate. Separate compatibility and changed acquisition when supported. Signed point, miss, coherent and random batches 1/4/16/64/256/1024, aligned and offset masks, region queries, ordered output. One/eight changes, distributed burst, cancellation, unchanged publish, streaming, direct 4/8/16 and cell equivalents. Uniform 16/64/256 and larger bounded background. Traversal 16/64/256/4096/65536, bounded million gap, interior, approach, oblique and coverage. Fixed content with expanded bounds.
3. Actual sandbox surface discovery and doorway, construction, dense, static and history replays. Compare adapted thermal reconciliation with original heat and direct masks. Bounded wind rays and smoke geometry acquisition. One separate unpaced and paced editable diagnostic with 60 Hz pacing, synchronous tails, CPU, allocation, GC and per simulated second costs. No frame-rate extrapolation. Compare Compact, F2, fixed and candidate in an interactive Godot scene with edits, presets, history, diagnostics and matched headless/rendered captures.
4. Forced-collection memory diagnostics apart from timing. Separate initialization, staged and current owner, reader, eight held and released views, burst retirement and process peak. 256/4096/65536 sites, sandbox, resident expansion and dense terrain. Target ≤10% extra complete sparse owner vs F2 and meaningful Compact savings. Keep sampled and calculated bytes separate.
5. Release scalar, workstation concurrent GC, tiering and PGO disabled. Three fresh independent processes per principal family, deterministic inputs, alternating reversed and rotated order, duplicate controls, two warmups and 10 ms pilot, five ≥15 ms windows. Median per worker then median across workers. Exclude >20% drift including duplicates. Stable band requires all paired changes within ±10% and noise ≤5%. Flag consistent median losses >5% and above worst duplicate deviation. >10% above noise misses retention. Meaningful win requires stable consistent saving >10%, >2× duplicate noise and >1 ns primitive or >1 µs complete, above two timer ticks per batch. Lower cost beyond band satisfies retention only when supported. Otherwise inconclusive. No selection by isolated percentages. Keep raw windows, worker ranges, CPU, wall, allocation, GC and synchronous percentiles separate.

| Charged family | Maximum |
| --- | --- |
| Query and local | 6 |
| Mutation and construction | 6 |
| Traversal and index | 6 |
| Terrain and integrated edits | 6 |
| Environment and heat | 3 |
| Ownership and lifecycle | 6 |
| Expanded, uniform and historical control | 3 |
| Sustained | 3 |
| Concurrent correctness | 2 |
| Visual | 4 |
| Proof, external binary and corrections | 5 |

50 total including failures. 360 s and 4 GiB per launch, 6 GiB for Godot, monitored as in 1G. Builds, existing suite and offline reports separate. Leave unused slots idle. No tuning to win a comparison. Record regressions, missing functionality, uncertainty and whether to proceed with ordinary compatibility, correct bounded defects, keep specializations separate or retain production. No module migration, default change, archival or further checkpoint.
