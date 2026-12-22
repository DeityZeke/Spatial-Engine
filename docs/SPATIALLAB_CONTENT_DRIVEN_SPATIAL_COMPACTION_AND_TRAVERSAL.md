# Content-Driven Spatial Compaction and Traversal

SpatialLab research proposal · CDST · revision 1

> Owner proposal preserved for future review. Implementation is deferred until foundation acceptance and the first applicable [ESC baseline](EXTERNAL_SPATIAL_COMPARISON.md). The final brief is inactive. Recheck historical paths and assumptions at authorization.

Decision requested — Reserve an experimental track after ordinary core qualification and the first external baselines. Authorize one checkpoint at a time. This document proposes experiments. It records no new engine performance results.

Given the information that actually exists, what is the smallest set of spatial descriptions that preserves everything we need to know, and how can those descriptions themselves accelerate discovering that information?

## 1. Recommendation for the main project

Build from the contents upward. Query from the largest useful description downward. A whole region may provide an exact answer, exclude a candidate, or identify the small part that still needs inspection. When an edit destroys that evidence, repair or discard it before publishing. When detail becomes unnecessary, allow the representation to condense again.

This follows the original Design Reference §4, “filter first, refine only where useful.” Its largest sufficient representation principle reads in part, “Begin with the largest unit preserving the required service. Refine only where needed.”

A caller with a resolved 4³ mask need not start at the world root. The largest useful starting point depends on the request and on information already held.

The first decision is whether a compact description earns its keep twice. Can it reduce stored information and answer a query directly? A thin continuous wall could establish the first occupied cell in one intersection. A box enclosing that wall and a doorway can only direct the search. A separate index can make discovery faster while increasing storage. Report these outcomes separately.

Keep Next as the ordinary control and default during research. Preserve one supported spatial foundation. Environmental Dynamics, editable voxel worlds, free-form construction, sound, light, collision, streaming and network interest are potential consumers. No environmental solver, game engine or game-specific rule belongs in the experiment.

### What the comparison must decide

1. Does a hierarchy over unchanged Next blocks already recover most of the benefit?
2. Can odd-sized exact boxes outperform disjoint fixed blocks once discovery, staging and retained views are charged?
3. Does allowing exact descriptions to overlap improve on an equally capable disjoint compressor?
4. Can certified empty regions speed travel inside populated worlds without hiding edits or unavailable space?
5. Which design provides the best complete service against Next, OpenVDB and NanoVDB for each use case? Which guarantees require extra work?
6. Is any benefit large enough to justify a default change, an optional index, a specialized representation, or further research only?

A negative answer is useful. Smaller descriptor counts alone cannot select a winner.

## 2. Why this merits another experiment

Repository observations below are pinned to 8b67212. Recheck the qualified successor before execution. These are archived results on different workloads, never a combined ranking.

| Prior evidence | Finding | Consequence for this proposal |
|---|---|---|
| Next storage and ray traversal | A 16³ block can encode full, single, sparse, holes, dense and unavailable information. Direct rays traverse chunks and then cells in present chunks. Clip and Coarse add outer rejection and summary skipping. | Retain ordinary point and mask paths. Measure cross-block compaction separately from faster local walking. |
| R1.7D | For an axis-aligned late hit over 262,144 old root widths, 3.909 ms became 1.125 µs. At 8,192 dense roots, 2.666 ms became 2.901 ms with midpoint. Inserting or retiring a root at 4,096 background roots rose from 91.34 to 416.19 µs. | Recover the mechanism as a control. It used disjoint split-axis bounds, nominal roots and a restricted axis path. It never established the value of overlapping exact boxes. |
| Consolidation.2E | At 4,096 m, Next Direct / Clip / Coarse took 2,692 / 142 / 173 ns on exterior approach and 2,877 / 2,885 / 1,068 ns across an interior gap. | Distinguish the two geometries. Test internal misses, late hits and diagonal rays. |
| WSVT.0 | One summary rejected only 22 of 10,965 visited pages. | Measure useful rejections per test and the overhead when summaries reject almost nothing. |
| Architecture Review.1D.3A | At 4,096 roots, one edit copied 16 ordinary rows or 4,096 concentrated rows. Exterior removal rescanned 4,095 entries in accelerated modes. | Attribute directory, index and geometry work separately. Include concentration and boundary deletion. |

Also recover the original Core Uniform and inherited-override controls for huge solids and excavation, the old Compact path for relevant rays, and the best available dense, dictionary or conventional fixed-grid controls for local reads and batched edits. Record historical fixture differences explicitly. Rerun applicable controls from frozen source where practical. A historical correctness defect disqualifies the affected timing comparison.

## 3. What can overlap?

| Description | What a reader may infer | Example |
|---|---|---|
| Exact homogeneous box | Every cell in the support has the stated final property at this revision. | Stone slab, known air corridor, entirely unavailable region |
| Exact additive contributor | The owner contributes a property over its support. Apply the owner's composition rules to obtain final state. | Intersecting wall and column |
| Conservative bound | Disjointness excludes a branch. Intersection identifies candidates. | Building enclosing walls, contents and a doorway |
| Mixed residual | Ask the local representation for the unresolved detail. | Damaged corner, irregular cave wall, fine aperture |
| Certified empty span | A specified predicate is false throughout a verified interval. | No occupied or unavailable cell before a tunnel exit |

There are three independent freedoms. Sibling bounds may overlap even when their children own disjoint records. Exact covers may describe the same occupied cell repeatedly. Multiple indexes may describe the same published facts for different queries. Test each independently. Use one authoritative answer per owner and revision.

A bottom-up bounding volume hierarchy (BVH) groups existing descriptions into progressively coarser bounds. An octree organizes a regular subdivision of space. Either can support coarse-to-fine discovery. Bottom-up construction does not require cubes, eight children, uniform depth or a globally allocated root. The new question for SpatialLab is how exact covers, residual masks and publication interact. See Walter et al., 2008 and PBRT, Bounding Volume Hierarchies.

### Three small witnesses

A slab. An aligned 1,024 × 16 × 1,024 solid has 16,777,216 cells and spans 4,096 full Next blocks. One cuboid suffices geometrically. Count actual descriptor bytes, lookup tables, edit support, availability and retained history. Moving the lower corner by one cell along every axis tests alignment sensitivity.

Crossing walls. Use a 21 × 21 × 1 grid. Each odd x or odd y is solid. Ten full rows plus ten full columns give 20 overlapping boxes. Keeping those rows and splitting each column around them gives 120 disjoint pieces. Both cover exactly 320 cells. Summing contributor sizes would give 420, double-counting 100 crossings. The 120-piece construction is a reproducible control, with no claim of global optimality.

- Remove the whole contributor at y = 1. Exactly 309 occupied cells remain. Cell (1,1,0) stays solid through the column.
- Independently reset the world and destructively clear (1,1,0). Exactly 319 remain. Both covering descriptions must respect the hole.
- Restore each case and require 320, with old readers still observing their original states. Extrude the fixture and include negative translations and a seam-crossing aperture.

Crossing tunnels. Begin with [0,32) × [0,32) × [0,8) solid. Excavate cells with 2 ≤ z < 5 and either 14 ≤ x < 18 or 14 ≤ y < 18. The two voids overlap in 48 cells. Exactly 720 cells are air and 7,472 are solid. Place a single post at (16,16,3), then mark it unavailable, then restore air. A +x ray from (0.5,16.5,3.5) through the domain must successively miss, hit at t = 15.5 with unit direction, become unresolved, and miss. Hold the earlier publications.

### Keep two editing models separate

Voxel edits assign the final state in order. A late clear overrides every earlier cover. Object edits add, move or remove named contributors. Removing one preserves the union of the others. Give every backend the same original commands in the object trial, including the cost of resolving contributors. Run a separate final-cell delta trial to isolate storage. Do not infer ownership from a Boolean union.

A solid base with cuts and later additions needs explicit ordering. Use deterministic ordered assignments for that trial. A base box becomes a candidate wherever exceptions can occur. Bound exception depth, fold shadowed assignments and measure fragmentation. A cut cannot silently reinstate solid cells inside an earlier cut when removed.

Material precedence, semantic memberships, additive source rates and conserved quantities have different owners. A thermal, light or substance consumer must specify its own composition. Geometry overlap never authorizes double-counting mass, energy or occupied volume.

## 4. Implementation candidates and isolation

Keep experimental code outside the ordinary runtime. All new representations must recover the same published facts as the fixture. Begin with axis-aligned integer boxes. Rotated objects use conservative bounds plus an exact source test or a common voxelization policy. Score geometric surface tests separately.

| ID | Candidate and construction | Matched comparison and reason to stop |
|---|---|---|
| N | Qualified Next Direct, Clip and Coarse. Include resolved block reuse and native masks on coherent requests. Also retain the pre-consolidation reference where executable. | Establish the best legal fixed policy for each workload before measuring alternatives. Preserve all three rows. |
| A | Unchanged Next blocks plus a top-level index over present blocks, including unavailable-only blocks. Start with nominal bounds and a spatial midpoint split. Compare median split and tighter occupied-plus-gap bounds separately. | A vs N isolates discovery. Stop index expansion if preparation and updates erase the benefit at realistic demand. |
| B | Disjoint exact cuboids. Extract equal-state runs, merge matching runs into rectangles, then matching rectangles into boxes. Preserve mixed blocks as residuals. Begin with whole blocks, then allow arbitrary integer extents and runs within blocks. | B vs N isolates shape. B plus A's builder vs A isolates compaction under equivalent search. Stop if metadata and repair dominate. |
| C | Overlapping exact cuboids. Generate continuous candidates along each axis from the immutable original state, including already covered cells. Select a cover greedily using new coverage and actual encoded byte savings. Allow residual masks. | C vs B with the same candidate pool, byte model, search budget and builder isolates overlap. Stop if fewer descriptors produce no useful saving or unacceptable query amplification. |
| D | Build a hierarchy bottom-up over blocks, exact boxes and residuals. Compare the same leaves under top-down splits, bottom-up clustering and flat scan. | D over N, B and C separately. Stop widening or refining if additional node work defeats pruning. |
| E | Cache certified empty cuboids or disjoint ray spans inside a finite domain. Separately evaluate solid bases with ordered cuts and sparse exceptions. | Compare to implicit empty space, Clip, Coarse and the same occupied-only hierarchy. Stop if repair, retained history or opening errors dominate. |
| F | Local, optional mixture of boxes, masks, sparse blocks and indexes selected by measured costs. | Compare against the best fixed strategy on unseen traces. Reject if selection merely memorizes fixtures or oscillates with edits. |

### Construction details that make the comparison decisive

- Separate input advantages. Run discovery from identical raw cells or runs, and a second track from authored cuboids or object IDs. In each track allow optimized bulk input for every backend. Report discovery, extraction and conversion. A box supplied by an author is an independently useful best case.
- Separate redundancy from replacement. First test a derived index with the full Next backing charged. Then test standalone lossless storage that retains only descriptors, residuals and necessary maps. Recover all queries without consulting an uncharged copy. Retain an optional mask cache only in a separately priced arm.
- Bound the search. Try x–y–z first, then the six axis permutations under a fixed construction budget. For B and C use identical deterministic seeds, bounded local windows and tie order. For B trim or split covered regions. For C score only newly covered cells while charging duplicate visits and edit dependencies. Reject boxes crossing a hole, wrong state or unresolved exception. Fall back to the original block when savings disappear. Record missed cross-window merges. Compare a tiny exhaustive cover search on selected 4 × 4 slices to quantify heuristic loss.
- Bound the builder. Start D with binary merges using a fixed local neighborhood in spatial order. Minimize increase in enclosing surface area, report overlap and occupancy fill separately. Compare branching factors 2, 4 and 8 on the same leaves. Consider 16 or wider only after a positive result. Keep enclosing empty space visible in diagnostics. Compare full rebuild, dirty ancestor refit, path copying and bounded local rebuild. A refit cannot by itself insert a missing leaf.
- Make fallback safe. A dirty exact descriptor immediately loses its authority in the pending version. Repair it, split it into verified residuals, or publish a fully correct fallback. An older index can miss newly added cells. Either bind a complete index to the new view or cover additions, removals and gaps explicitly before reusing it. Retain earlier data while readers hold it.
- Select locally. F may use descriptor bytes, overlap, past edit rates, observed reuse and query mix. Freeze thresholds on training scenes. Charge statistics, decisions, temporary double storage and hysteresis. Forbid knowledge of future queries. Compare disabled cost against unchanged N.

### Useful independent control

A single-word cache in the existing cell walker can reduce repeated sparse lookups. Measure it separately if a local scan dominates. Give it the same ray boundaries and gaps. A headline speedup over a weak local walker cannot establish the value of a hierarchy.

## 5. Shared query contract

Read the Next contract at the frozen revision. Preserve the following distinctions in the interchange traces.

| Operation | Required result |
|---|---|
| Point and neighborhood | Integer cell state. Test random, coherent, cached and seam-crossing access. Cache by owner and published revision. |
| 4³ mask | Two non-overlapping 64-bit planes for occupied and unavailable. Bit index x + 4y + 16z relative to any valid origin. OR exact same-state coverage after precedence is resolved. |
| Classify, presence, count | Aligned 4³, 8³ and 16³ requests first. Distinguish known occupied count, exactness and gap. Positive presence may be proved before full classification. Count union once. |
| Copy and range | Emit each cell once in the required order, including bounded output, stop reason and gap status. Price ordering and deduplication. Distinguish candidate enumeration, box enumeration and exact cell output. |
| Rays | Run any-hit and closest separately. Compare proof, candidate cell, entry and exit of the first cell, earlier unavailability and stop reason. A box-length span is a separate output. |
| Optional extensions | Arbitrary boxes, nearest occupied cell, all occupied intervals and distance through a material. Define distance to the closed cell bounds and lexicographic tie order for nearest. Merge duplicate spans before calculating lengths. |

### Exact traversal with overlap

Use signed integer index space, half-open cells and bounds, and the finite ray p(t) = origin + t × direction on [0,T). Use the qualified Next envelope alignment for compatibility. Match precision, orientation, origin and endpoint conventions. Parameter t is distance only for a unit direction.

1. Clip to the requested world and candidate node. A miss rejects the entire branch. Visit plausible entries nearest first or use a queue ordered by a conservative entry bound.
2. For an exact final solid, derive the first traversed cell and its clipped interval using the agreed face ownership and direction. For a mixed region, inspect descendants or the existing exact local reader. Apply ordered exceptions before accepting a candidate.
3. Track the earliest verified occupied interval and earliest unavailable interval. For closest, finish every branch that could change the winner or proof, including boundary ties. A confirmed hit beyond an earlier gap is a candidate with unresolved closest proof. For any-hit, a verified occupied cell can prove existence despite an earlier gap.
4. A known-air shortcut may skip only a certified interval for the requested predicate and revision. Clip at incoming exceptions and unknown coverage. With only gaps return unresolved. With complete known absence return a miss.
5. Charge stack or queue storage, duplicate candidates, resolution of ties and local fallback. A full queue must use a correct fallback or explicitly stop unresolved. Never silently drop work.

Counterexample for early exit. Bounds A, B and C enter at 10, 15 and 30. Their actual solids begin at 45, 22 and 35. B wins at 22, and C is safely pruned. Insert unknown coverage at 18. A closest query must now preserve B as an unresolved candidate. A naïve first-leaf traversal fails both cases.

Work limits. Next charges physical probes, so accelerators can exhaust at different locations. Compare unlimited exact answers first. Test each finite policy against its own documented counter with budgets 0, 1, one below completion and exact completion. Enforce inspection-depth limits. If exact compatibility is claimed, match all contractual stop details. Run a separate common logical-budget trial only with explicit, equivalent charging. Report answers completed within equal wall-time budgets as a distinct service.

### Other queries

Nearest uses distance lower bounds to reject farther groups. Range discovery rejects disjoint bounds and accepts a whole group only when the requested aggregate is certified. Overlapping contributors invalidate simple sums. Use local union masks, disjoint intervals or another proven union algorithm. A spatial owner may use these operations for collision candidates, network interest, source discovery, light and sound obstruction, wind shelter or streaming. No occupancy result alone proves absence of those fields.

## 6. External comparisons

Use the project’s external evidence rule. Reuse the proposed external spatial comparison (ESC) harness and tapes if available. If missing, establish the common baseline first. CDST should add candidates to that comparison, without maintaining a second harness.

### Two scorecards per backend

1. Matched operations. Exact binary occupancy with complete coverage, common resolution and common coordinate range, then three-state occupancy. Measure the best correct native implementation for the same answer. Label build and recurring reads separately.
2. Application service. Start from the same input and commands. Produce a reader-visible revision with matching availability, concurrent access and held histories. Include conversion, indexing, synchronization, validation, publication, buffers and retirement. Provide independent columns for native support, an adapter, unsupported, untested and failed correctness.

A missing operation is a capability gap. Give it no fabricated time. A failed run due to the build environment is untested. A slower complete lifecycle can coexist with a faster inner query.

| Backend | Required fair path | Specific trap to avoid |
|---|---|---|
| Next | Direct, Clip, Coarse, native masks and held readers. Include historical and current builds and the candidate disabled. | Comparing every rival exclusively against Direct on a sparse long ray. |
| OpenVDB | Pinned optimized C++ build. Evaluate a supported binary topology or Boolean representation, uniform tiles, bulk fills, pruning, cached per-thread accessors, efficient range iterators and hierarchical traversal. | Active state and stored value are distinct. A volume march can identify an active leaf or tile rather than a particular occupied voxel. Complete the exact cell search and preserve index-ray parameters. |
| NanoVDB | Pinned CPU build, compact supported encoding, cached accessors and applicable hierarchical DDA. Separate direct construction from conversion. Measure fixed-topology updates separately from newly generated topology. | Individual grids have fixed topology. Check the pinned tools for operations producing replacement grids. Include conversion or generation and publication when that is the deployed path. |
| Conventional controls | Dense bitset on bounded worlds, sparse block dictionary, simple disjoint runs and flat AABB scan. Use frozen legacy controls where relevant. | A deliberately slow per-voxel adapter is inadequate when a native bulk operation exists. |

Encoding. In the binary trial explicitly map active topology to occupied and inactive background to known empty, then verify active tiles, leaves and inactive stored values. For three states use two disjoint topology planes or a proven equivalent encoding with explicit background. Include both planes in memory and traversal. Translate half-open integer boxes to inclusive maxima where needed. Test half-cell world transforms, negative cells, non-unit scale and signed zero before timing. Never treat application nonresidency as a default VDB inactive value without the explicit mapping.

Coordinate range. Use a shared representable range for ranking. Test larger native limits separately. If an adapter rebases or partitions distant domains, charge lookup, translation, boundary crossing and index memory. Verify each native tree's limits and use checked arithmetic for extent products.

Execution. Pin official OpenVDB and NanoVDB source to a release plus commit, record source checksum, licenses, dependencies, CMake flags, compiler, CPU target and build commands. Keep builds isolated and opt-in. Use optimized .NET and C++ workers reading the same serialized traces, with whole batches inside each runtime. Do not charge per-call language interop to one native comparison. Add a separately timed batched .NET adapter if the application would deploy it. Match thread counts first, then compare scaling. No relaxed arithmetic in a matched correctness lane.

GPU is optional. Report resident NanoVDB device queries, host-to-device staging, topology generation, synchronization, readback, device memory and complete latency separately. Use comparable batch sizes and precision. A GPU throughput result does not decide CPU single-ray latency.

Primary references for adapter authors. Check the actual pinned headers as well as the OpenVDB overview, volume ray intersector documentation, NanoVDB FAQ and release notes on topology generation. Record deviations by version.

## 7. Test program

Freeze dimensions, density, coordinate transforms, seeds, input order, versions, expected answers and run limits before candidate implementation. Values below are proposed defaults for registration. Reduce a workload before freezing if a documented resource limit requires it. After freeze, preserve oversize failures and incomplete runs.

### Geometry families

| Family | Fixtures and variations | What could falsify the idea |
|---|---|---|
| Solids and strata | Aligned and shifted slab above, 128³ and 256³ solids, 1-, 3-, 15-, 16- and 17-cell thicknesses, vertical cliffs and columns. | Directory or lookup costs outweigh eliminated records. |
| Walls and frames | Crossing-wall witness, scaled 8, 32 and 64 walls per direction with end margins, posts, roof beams, repeated openings, nested rooms. | A disjoint strategy or native tile encoding already does as well. |
| Caves and tunnels | Tunnel witness, intersecting galleries, long enclosed shafts, irregular carved surfaces and occupied islands inside voids. | Empty certificates invalidate often or implicit skipping wins. |
| Terrain | Seeded heightfield, terraced strata, overhangs, caves, sparse trees, narrow shafts and one-cell bridges. | Surface detail consumes most records or masks handle the same work more cheaply. |
| Sparse space | Isolated sites, clustered settlements, asteroid fields, dense row and off-axis roots. Repeat 4, 48, 4,096 and 262,144 region-width separations where supported. | Clip or Coarse already wins, especially on short and exterior rays. |
| Adversarial | Checkerboard, Bernoulli occupancy at 1%, 50% and 99%, diagonal staircases, nested boxes, nearly coincident bounds, gap-only blocks. | Excess duplicate visits, unbounded build time, memory blow-up or missing availability. |
| Free-form input | Rotated and oblique components, thin walls, fine opening and a diagonal obstacle whose AABB intersects a clear ray. | A coarse raster silently closes a real opening or a loose bound returns a false hit. |
| Mutation | Bore and refill tunnels, cut seams, damage and repair a wall, repeatedly remove the outermost member, unload and reload, cancel edits, move contributing objects. | Global reconstruction, fragmented history, stale proof or expensive release dominates. |

World scale. Double declared volume by lengthening one empty axis, then increase each dimension by 1,024× within the common safe range. Hold content, resolution, interior trace and update rate fixed. Separately translate the same scene to large positive and negative coordinates. Independently grow resident populations through 1, 64, 1,024, 4,096 and 65,536 roots. Include deliberately concentrated directory partitions and shallow landscapes one and two regions high. Report exterior boundary effects separately. Repeat the concentration test with unbiased placement.

### Independent correctness oracles

- Enumerate all 65,536 binary 4 × 4 slices. Exhaust all 6,561 ternary 2³ patterns. Compare point states, union size, applicable masks, availability and selected rays against a simple dense array. Test each of 64 solid and gap bit positions, including negative seams.
- On small scenes use an independent ray oracle that intersects the finite ray with each candidate unit box using rational arithmetic for rational input, rejects zero-length contact and resolves half-open face ownership. Handle parallel axes explicitly. Do not reuse the candidate stepper, builder or VDB iterator. On large worlds combine analytic answers with independently checked bounded windows.
- Exercise ±axes, two-axis and three-axis motion, reflected and translated rays, boundary starts, starts inside solids, exact ties, near-parallel rays, zero range, exclusive endpoints and earlier gaps. Carry forward the 1D.2A fixes for negative subnormals, just below zero and just below −1. Separate inputs outside a backend's documented precision range.
- Run at least 10,000 seeded edit commands in bounded worlds with periodic publication and controlled contributor ownership. Compare every published cell, count, ordered copy and sampled ray with independent state. Verify cancellation, discard, failed edits, no-op identity where promised and deletion of the last contributor. Verify identical logical results under equivalent decompositions and reordered commutative additions. Preserve order for replacements.
- Exercise three readers over 700 publications, 6,000 acquisitions per reader, including eight held views. Verify source state and index refer to the same revision. Check capture, release and re-acquisition. Test save/rebuild only for candidates claiming persistence. Concurrency safety and reader completeness are mandatory for a publication claim.
- Store minimal reproductions including the query, source commands, expected and actual result, seed, revision and first affected publication. Preserve initial failures after correction. Any false skip, duplicate exact output, incorrect proof, mutation of a held view or lost update blocks that implementation's affected claims.

### Complete workloads

Use physical commands independent of representation. Freeze identical traces and a result checksum. Include both original object commands and equivalent pre-resolved voxel deltas where applicable. Never allow a checksum alone to replace semantic comparisons.

| Trace | Proposed unit of work | Primary decision |
|---|---|---|
| W1 · Sparse visibility | 10,000 internal rays, even split between late hits and misses, half axis-aligned and half oblique. Separate exterior and early-hit controls. | Does hierarchy A or D skip the interior cheaply? |
| W2 · Editable settlement | 128 publications toggling an opening or removing and restoring a crossing wall. Per revision run 128 visibility queries, 64 local masks and 16 counts. Repeat with 0 and 8 old views. | Do exact covers and object-preserving edits help a modular world? |
| W3 · Destructible terrain | 128 publications cycling 1, 16 and 256 edits, alternating clustered and scattered batches. Follow each with 64 local rays and 64 masks. Include full restoration and compaction debt. | Does the representation survive sustained destruction and recovery? |
| W4 · Enclosed travel | 128 tunnel changes, 256 interior rays per revision, half along corridors. Include off-angle grazing paths, new posts and unknown segments. | Can E repay maintenance without an incorrect skip? |
| W5 · Local consumers | 100,000 random and coherent point reads in separate runs, 10,000 4³ masks split between aligned and seam-crossing, then 256 region acquisitions for a geometry consumer. | Protect Next's local strengths and measure preparation amortization. |
| W6 · Discovery and streaming | 1,024 moving range requests, 1,024 nearest requests and 128 stream-in/out batches with retained observations. Return exact results after candidate discovery. | Which use cases benefit beyond directed traversal? |

For W2 through W4 vary query demand at 0, 1, 8, 64, 512 and 4,096 rays per changed revision on a reduced sensitivity trace. Measure actual crossover. Keep initial build and steady edits separate. Record repeated static queries and any deferred work needed to return the structure to the same ready state. A future voxel application and a standalone modular scene can supply traces without changing Windward.

## 8. Measuring the trade

Follow the current SpatialLab Experiment Method. The thresholds below are proposed research decisions, independent of any existing production approval policy.

Report three totals. Cold construction to first correct answer. Recurring query cost on an already valid immutable view. End-to-end work from edit input through publication, required reads, retirement and any outstanding repair. Record elapsed latency and CPU work separately when scheduling overlaps. Do not add overlapping timing spans.

Count the mechanism. Record descriptors by kind, covered cells per descriptor, summed coverage divided by unique coverage, bounds tested, subtrees rejected, exact accepts, duplicate leaf visits, cells and words inspected, candidate-to-hit ratio, skipped distance, maximum queue size, repairs, splits, merges, dirty blocks, copied bytes, rescans and fallback frequency. Capture query-specific rejection rates for sparse and dense scenes. Run instrumentation separately.

Measure real memory. Distinguish payload, directory, hierarchy, contributor maps, exceptions, materialized masks, writer staging, scratch, resident read view, additional unique backing for histories, allocation per operation, peak construction memory, process baseline and device memory. Avoid double-counting shared pages. Report serialized bytes separately from live memory. Include runtime and dependency footprint in deployment results.

Estimate amortization. For a stable period use incremental preparation and maintenance cost divided by the baseline minus candidate time per equivalent query. A zero or negative saving has no positive query-only break-even. Validate the estimate using measured mixed traces. Never apply an exterior-ray crossover to interior travel.

### Timing discipline

1. Freeze the plan, reference binaries, inputs, oracle output, resource caps, comparison pairs and order before timing. Retain the historical control, qualified present build, disabled path and experimental build.
2. Use one idle machine and reproducible CPU settings. Record CPU, memory, operating system, allocator, compiler, runtime, tiering, PGO, native target, flags and thread count. Keep timing away from concurrent game or research runs. Separate managed and native launch overhead from warmed calls.
3. Use at least three independent ordinary worker groups and one separate pinned-runtime diagnostic group. Warm each backend to stable execution before timing. For k methods use k cyclic rotations and their reversals in every group. Verify equal position counts and pairwise precedence both before and after execution. Pair the same input in whole worker batches. Split large matrices into prespecified matched blocks with shared controls.
4. Report each worker, paired candidate/control ratios, medians, spread, allocation and meaningful p95/p99 latencies. Collect at least 1,000 individually timed publications before a p99 claim. Identify timer resolution, GC pauses and carryover. Never pool individual queries as independent workers.
5. Default cap per timed checkpoint is 1,800 aggregate worker-seconds, 4 GiB per worker and 100 MiB of tracked evidence. Bound scenes before freezing. Retain compact raw measurements, trace recipes and fingerprints. If essential evidence exceeds the planned size, preserve it outside tracked outputs and report the location and recovery requirements. No silent omissions. Allow one preregistered corrective campaign for a demonstrated harness defect, preserving both. Stop at the cap and mark incomplete results.

### Proposed acceptance gates

Ratios below are candidate divided by named control, lower is better. Freeze the primary trace, target resource and comparator before each checkpoint. Use the median of per-worker paired medians. For a confirmed timing decision require all ordinary workers on the same side of the relevant threshold, within-worker median absolute deviation at most 5% of the median paired ratio, and no pinned-runtime opposite effect over 5%. Otherwise mark the timing inconclusive. Report even small differences without claiming universal parity.

| Decision | Required evidence |
|---|---|
| Correct | Zero mismatches within every claimed contract. Exact state, cell identity, proof and order. Declare floating interval tolerance before execution, for example at most four binary64 ULP on qualified non-tied times. A tolerance cannot change a cell or endpoint decision. |
| Meaningful speed improvement | At least 10% lower complete time on the nominated workload, with no more than 10% additional live plus retained bytes. |
| Meaningful space improvement | At least 20% fewer live plus retained bytes, with complete time no more than 5% slower on that workload. Include all auxiliary structures. |
| Extent independence | At fixed content and demand, interior time within ±5%, retained logical bytes within 1% or one fixed descriptor, whichever is larger. Investigate differences separately from translations and residency. |
| Optional mechanism | A speed or space win in its declared use case, a measured crossover or supported range, safe fallback, no new disabled-path recurring allocation and disabled time within ±5%. |
| Default candidate | Additional independent qualification. No confirmed regression above 5% in other primary complete workloads, no publication p99 or peak-memory increase above 10%, and no unresolved correctness or important stability result. |
| External comparison | Per operation and workload, separately report faster, equivalent within ±5%, slower, mixed, unsupported or inconclusive. Require every ordinary worker within the band for timing equivalence. A 5–10% improvement may be measured without qualifying for adoption. |

Use a separate capability table for correctness, editable topology, unavailable coverage, coherent history, deployment and CPU/GPU support. Show time and memory together. Preserve the best trade-offs even when no single method wins. A default choice for SpatialLab and a claim of competitive external performance are separate decisions.

## 9. Checkpoints and stopping rules

Keep this track behind foundation acceptance and the first applicable ESC baseline. The inventory precision investigation, 3D pressure research and Windward remain separate. Share the external comparison fixtures, tooling and evidence identifiers. If only partial baselines exist, fill the relevant missing control before claiming a comparison.

| Checkpoint | Scope | Decision at review |
|---|---|---|
| CDST.0 | Contract, independent oracles, example witnesses, baseline manifest, compatibility and cost inventory. | Are Next and the external paths solving the same problem? Identify blocked lanes. |
| CDST.1 | A vs N on W1, short-local controls and mutation costs. Reproduce the applicable R1.7D selection boundary. | Is better discovery alone sufficient? |
| CDST.2 | B vs C vs N, flat and with one common search policy, on W2 and W3. Compare supplied and discovered descriptions. | Is there value in exact overlap after charging for union and editing? |
| CDST.3 | D with fixed leaf sets, independent arity and update experiments. Include W1, W2, W5 and W6. | Is bottom-up construction worth maintaining? |
| CDST.4 | E and ordered sparse exceptions on W4, including unknown coverage and old views. | Does explicit empty-space evidence improve on implicit empty skipping? |
| CDST.5 | F only if different fixed candidates lead in different regimes. Include held-out W1–W6 and matched external lifecycle runs. | Is adaptation better than a documented fixed choice? |
| CDST.6 | Independent reproduction, use-case matrix, provenance, deployment and recovery. | Recommend default, optional capability, consumer-local tool, third-party backend, archival or rejection per mechanism. |

Allow a later stage to proceed on an independent hypothesis. For example, a poor top-level index does not disprove exact compaction. Do not build an adaptive layer if one simple strategy already dominates. Use an isolated benchmark harness throughout. Any supported integration requires its own review.

### Evidence delivered at each stage

- Frozen question, failure condition, baseline versions, scene and command generators, trace checksums, precision and lifetime contract, resource limits and exact reproduction commands.
- Raw answer differences, minimized failures, work counters, balanced schedules, execution logs, per-worker timings, memory accounting and before/after comparisons with older evidence.
- One compact decision table for the main chat covering what changed, where it won, where it lost, what remains unknown and the next smallest test. Record maintenance cost, source dependencies and how to disable or discard the mechanism.
- When it helps explain a result, provide a self-contained offline viewer replaying the same traces. Toggle authoritative cells, contributors, exact boxes, enclosing bounds, gaps and residuals. Scrub through wall removal and a carved crossing. Step a ray through accepted, rejected and refined regions. Show the nearest candidate, proof, costs and retained revision side by side. Keep rendering outside timing.
- Update current project memory and roadmap only in the authorized implementation checkpoint. Keep proposal, experimental result and accepted runtime status distinct. Preserve independent archive recovery.

## 10. Copy-ready Codex brief for the first checkpoint

The following brief is for use after the main project approves CDST.0. Providing this proposal to a planning chat does not launch the research program.

Carry out CDST.0 — Shared spatial contracts and baseline qualification only. Read this proposal in full, current AGENTS.md, the Design Reference §§4 and 13, the experiment method, engine direction, handoff, active roadmap, qualified Next contract, R1.7D, WSVT.0, Consolidation.2E, Architecture Review.1D.2A and 1D.3A, plus all relevant successor and ESC evidence. Resolve moved paths through the project index. Confirm which current revision is qualified. Record differences from the historical proposal.

Use the primary checkout on local main under the current project workflow. Inspect status, starting revision, concurrent work and ownership. Preserve unrelated changes. No new worktree, branch, push, merge or automatic sync. Stage owned paths only. Keep game code, player data, supported runtime, numerical libraries, historical evidence and other active research untouched. Avoid simultaneous timing campaigns. Recheck concurrent edits before committing.

Freeze a short experimental plan before implementation. Reuse any ESC harness, official pinned external builds and shared trace format. If missing, prepare isolated, reproducible opt-in CPU controls from official sources where dependencies and access allow. Record exact versions, compiler flags, license provenance and build steps. Do not vendor third-party binaries or add ordinary runtime dependencies. If a backend is blocked, preserve the failure and complete the independent qualifying work. Never substitute a home-grown tree for an external result.

Implement or reuse the common trace reader and independent dense and analytic oracles. Qualify the three witnesses in §3, the near-bound counterexample in §5, a mixed occupied/unavailable seam, one oblique internal-gap ray and an exterior approach. Include signed translations and clipped endpoints. Verify point, mask, count, any, closest and held-view behavior where supported. Show exact results after contributor removal, destructive editing and reload or reconstruction. Check the schedule generator on a dry run. Run correctness and build smoke checks only. No performance campaign or global scaling sweep.

Bound this checkpoint to the listed microfixtures, CPU controls, one clean build plus one corrective build per failing external backend, and one reproducible report. Archive source manifests, small raw traces and expected outputs, identify any unsupported guarantee or missing baseline, and document the precise work needed for fair timing. Update only the relevant project memory and roadmap entries. Report source revision, commands, checks, unresolved limitations, owned commits and working-tree state.

Stop for independent review. Do not implement A–F, rework Next, modify Windward or Environmental Dynamics, or begin a later checkpoint.

Decision to carry back. Preserve the freedom to store, group and traverse the same facts differently. Prefer the simplest representation that wins a measured workload while preserving its required answers. The decisive test for overlapping compaction is whether it makes a changing world cheaper to represent and query after the cost of keeping those answers true.
