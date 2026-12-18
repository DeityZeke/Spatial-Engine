# Microvoxel-first architecture | Competing research proposal

**Path C, experimental implementation.** [Consolidation](POST_SMOKE_CONSOLIDATION.md) preserves three independent options. A is the intact working baseline, recovery path and record of capability. B changes one demonstrated burden at a time in existing owners. C asks how little machinery a new implementation needs if extremely detailed editable geometry is common. C can fail without blocking B. An ordinary writable chunk dictionary is an independent control against both. No production migration is authorized.

**[1E comparison](Consolidation.1E.md).** Separating directory, staging and local payload changes the interpretation of 1D. C retains an ownership advantage over bounded L2, while M4 stores smaller ordinary entries. Preserve direct compatible writes, selective index sharing and the [restricted fine proof](Consolidation.1E-Components.md#fine-support). Explicit fine lists need a broad-classification strategy before frequent parent demand. Keep independent environmental owners.

**[1F ordinary selection](Consolidation.1F-Decision.md).** F2 completes sorted adaptive ordinary storage without mandatory fine metadata. Keep independent Path C as the fine reference.

**[1G measured extension](Consolidation.1G-Architecture.md).** A single binary output word can be served directly, but explicit presence, unavailable coverage, occupancy, prefix and alignment cost 32 B per physical page before indexing. Near one exception per metre Flat wins ownership. Packing across many cells and grouping by metre serve different densities. Use exact sibling folding. [Results](Consolidation.1G-Decision.md) favor fixed words for the workshop and sorted metre groups for construction. No automatic switching policy earned preference. Root volume summaries solve a specific classification pathology. The mixed ray can resume coarse traversal, but an offset tick can still force 1,024 local visits. Avoid mandatory dispatch through this reader.

[Writable conventional evidence](Consolidation.1C.md) now separates payload, retained ownership and acceleration. Include C2's inline singleton, explicit unavailable evidence, partition sharing and optional coarse index as controls. See the [local comparison](Consolidation.1C-L.md) for the cost of offset and ordered access. Preserve [matching proof intervals and both distractor layouts](Consolidation.1C-Traversal.md). The 252-exception measured saving boundary depends on the managed runtime. [Independent Path C](Consolidation.1D-Architecture.md) is now implemented in a separate library. See [results and limitations](Consolidation.1D.md) before considering follow-up.

### Candidate combinations for 1D

Keep the sparse signed world directory independent of the virtual mathematical hierarchy. Try independent axis subdivision where logical extents require it. Uniform inherited regions, inline singletons, polarity-aware sorted exceptions and contiguous dense 4³ words grouped into octants can realize logical subdivisions without allocated internal nodes. Keep optional traversal acceleration independent of both. Environmental fields own their resolution, implicit internal connectivity and explicit exceptional interfaces. Preserve separate construction, mutation and publication storage as an option. Charge conversion, retained staging, unknown evidence and historical readers to each candidate.

**Sparse brick masks.** A 16³ chunk could use `ulong presentBricks` and compact `ulong[] occupancyMasks`, indexing represented 4³ bricks by population count below the chosen bit. Compare an optional separate full-brick mask with storing uniform words. Specify overlap, coverage, absent background and bit order before testing. [TreePage](../src/Spatial.Core/TreePage.cs) already explores branch presence, full branches and packed detail. [SpatialBlock64](../src/Spatial.Core/SpatialBlock64.cs) uses Morton order. Account for XYZ conversion. Compare equal counts clustered into one brick and spread over 64 against individual sparse exceptions, including headers, insert movement, immutable copies and full material acquisition. [1D](Consolidation.1D-Storage.md) tested a single ranked presence word and minority XOR masks. The optional second full-brick bitmap remains analytical.

## Foundation and boundaries

A logical pointID is a domain-scoped signed lattice location **and** a bounded volume at a logical depth. Its parent, children, face neighbors and overlap exist even in a never allocated world. Use floor division by powers of two with nonnegative remainders for negative addresses. Split into root and local coordinates before shifting, check limits at either end, and compute physical half-open bounds relative to a local frame with configurable axis scales. Compare mixed depths in a checked common local frame. Reject unsupported ranges explicitly. Parent/child round trips, odd levels, upper edges, negative seams and nonuniform scales are acceptance cases. A missing block alone proves neither known air nor unavailability.

Virtual traversal decomposes a query into the largest regions for which a representation can answer it. A 4³ tile spans two binary subdivisions. The intermediate level can be selected by high bits without allocating a node. Resolve arbitrary rectangular spans and moving logical volumes across tile, root and domain boundaries by exact intersections. Membership and physical partition can change separately. Point queries should need only arithmetic and a lookup. Compare DDA across chunks with optional summaries or a long-range skip structure. Retain lower-bound ordering, exact first hits, ties, earlier coverage holes and explicit exhausted budgets. Reject a directory-only long-ray path if empty traversal dominates.

| Responsibility | Candidate owner and limit |
|---|---|
| Mathematics | Addresses, frame transforms, bounds, intersection and virtual splits usable with private storage |
| Storage utilities | Optional sparse directory, block handles, pages and pools. Handles have generation and lifetime checks. No global allocator requirement |
| Query acceleration | Optional per-query or persistent structures justified by avoided work including maintenance |
| Publication | Optional observation and retained-page service. Each producer sets cadence and consistency |
| Occupancy / materials / objects | Own presence and coverage, material identities and palettes, and moving bounds and IDs separately. One occupied bit cannot identify an overlapping object |
| Wind / balanced air | Independent response samples and signed, boundary-qualified face fluxes respectively. See [air audit](Consolidation.1A-Dependencies.md) |
| Heat / smoke | Separate energy, capacity, mass, sources, activity, integration, subdivision and condensation decisions |
| Integration / presentation | Bind compatible revisions and explicit transfers. Renderer observes prepared data without setting authoritative resolution |
| Tests / benchmarks / history | Independent oracles, controlled workload owners and frozen runnable comparisons outside required runtime paths |

These are responsibilities. Require demonstrated independent distribution or dependency benefits before adding assemblies.

## Physical candidates

Begin sparse globally with a signed region directory. Compare flat region-local indices and small contiguous descriptors pointing into paged arrays. Start with 4³ blocks, then test 8³ or 16³ only if measured directory or interface costs warrant it. Keep a coarse uniform parent as long as possible. A local descriptor may encode a constant, sorted exceptions, an occupancy mask, palette indices or dense values. Store activity and dirty masks only where used. Keep explicit suppression, inheritance, missing observations and known defaults distinct. Preserve fine authoritative edits and future override behavior across representation changes.

First consolidate ownership with identical record fields, iteration and encoding. Then compare AoS and SoA with identical pool ownership. Track fragmentation, spare capacity, pinning by observations, resizing peaks and reclamation. A densely written 4³ occupancy mask takes eight payload bytes. That analytical count excludes keys, coverage, descriptors, summaries and lifetime management.

An optional three-bit mask names varying axes. For side four, pack the indicated local coordinates in fixed axis order.

| Mask example (ZYX) | Values | Example |
|---|---:|---|
| 000 | 1 | uniform |
| 010 | 4 | altitude profile shared across XZ |
| 101 | 16 | columns constant in Y |
| 111 | 64 | fully varying |

Permit slabs, rectangular runs, arbitrary logical volumes, sparse deviations, inherited values and analytical functions beyond these masks. Measure detection, promotion after one exception, repeated layout changes, edit, sampling and publication. Require exact equality when semantics demand it. Audit approximation error separately for bounded condensation. Stop adding encodings if switching costs or testing surface outweigh the observed benefit.

## Connectivity, activity and lifetime

For a regular cube, enumerate positive-axis internal faces once. The analytical count is 3 × 3 × 4² = 144 undirected pairs at side four. Compare arithmetic with a small precomputed pair order. Derive equal boundary faces by opposing local indices and choose a single owner across tiles. At mixed sizes partition the shared opening by intersection area. Verify the sum equals open area, all subfaces have opposite signed contributions and disconnected or closed faces transfer zero. Store exceptional relationships only as needed for obstacles, openings, disconnected topology, cross-frame exchange and coarse/fine interfaces. Distinguish discovery, storage, evaluation and repair. A derived relationship can still require a transfer every step.

Keep logical existence, residency, active work, pending edits, publication and observation demand distinct. Test active block lists with deduplicated dirty faces, source and event wakeups, incident changes and scheduled future activity. Stable concentration with through-flow still carries mass. Predict a receiving split before a coarse transfer destroys local detail. Condense only when later changes remain valid. Validate a dormant-to-active sequence against full advancement, including unobserved time. Reject missed work or resident-wide scanning for fixed local changes.

A single wind volume may inform thousands of fine smoke samples. Reuse only across proven uniform support and matching time, geometry and field revisions. Heat may need different receiving volumes. Local edits invalidate affected dependencies, with any global projection charged explicitly. No forced common pitch, simulation rate or subdivision.

A mutable owner may serve synchronous current reads. A stable view needs a lifetime contract. Test dirty immutable pages sharing unchanged backing, explicit retained observations and independent publication clocks. Double buffers require bounded reader lifetimes. Include acquire, old-page release, revision compatibility, peak overlap and disabled costs. Never compare current-only mutation to retained-history publication as equivalent work.

Future moving objects retain local microvoxel addresses while their world transforms change. Test nested frames, moving environmental contents, simultaneous world and local samples, boundary transfers, deformation and separation. Frame parenting does not change storage ownership. Preserve old transforms and geometry together, and reconcile conserved state explicitly on transfer. Defer moving-domain implementation.

## Smallest sequence capable of rejecting the design

1. **1B** freeze matched A and competent existing controls per [manifest](Consolidation.1B-Benchmark-Inventory.md). Record missing control cells. Preserve A for recovery even if another candidate wins.
2. **1D | Independent Microvoxel-First Architecture.** 1C measured A and the conventional control. 1D compared A, conventional controls and a restricted C. The following larger comparison remains proposed. Compare A, a B ownership-only packing change, a conventional writable hash of chunks with uniform/sparse/dense encodings and C with virtual splits. Give the conventional control good hashing, contiguous local data, batch edits, dirty publication and optional long-ray skipping. Match coverage, retained readers and ordering. Start with one negative seam, one odd-level edit and one sparse ray. Extend to uniform, sparse, dense, clustered, scattered, terrain and microvoxel-heavy scenes, huge signed coordinates, mixed depths, local and distributed edits, points, neighborhoods, regional work, short and long rays, history and unavailable intervals. Measure construction through final release and consumer results. Stop B if consolidation adds indirection without meaningful ownership gains. Stop C if identity, fidelity or lifetime fails, or if conventional chunks match its useful trade-offs with less machinery.
3. **Later environmental storage** compare dense C0, adaptive C3, sparse locally dense blocks with implicit internal contacts, uniform/dense switching, pooled adaptive blocks, then horizontal profiles and exceptional interfaces separately. First replay the single roof edit and an accumulated layer. Add exterior height and idle-room controls. Match emissions, material and geometry, simulated time, constants, timestep, publication, demand, acceptance gates and held readers. Repeat informative contrasts on altitude wind, projected airflow and predictive heat. Keep layout, ownership, connectivity, scheduling, publication and numerical algorithm as separate toggles. Stop implicit contacts on face or balance errors or excessive rediscovery. Stop profiles on lost jets, costly thrashing or dominated total cost. Stop work skipping on missed wakeups. Retain dense controls where every cell works.
4. **After 1G review and separate authorization** consider selection per workload, repeat matched baselines across separate organizational and algorithm changes, then verify the integrated workshop and minimal outside clients. Require independent ablation evidence for any hybrid. Preserve runnable alternatives with meaningful trade-offs.

For each comparison report elapsed and CPU time, worst operation and tails, live and peak memory, allocation and release, physical records, explicit contacts, contacts touched per edit, initialization, dormant and empty-space scaling, samples per second, numerical differences, conservation and complexity (branches, mutable invariants and code to maintain). Predeclare materiality against repeated baseline variability. A smaller payload can coexist with slower edits, worse long-distance traversal, higher publication cost or poorly bounded retention. A local simulation win alone cannot choose the whole engine.
