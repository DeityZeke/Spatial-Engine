# Hierarchical component composition and relative storage

Recorded 2026-12-09 for future R2/R3 experiments. R1.7E supplies the binary occupancy example of coarse authority, inherited defaults, sparse overrides and reversible recompression. Keep the specialized occupancy paths and eight-byte occupancy word available to deployments that can omit a component system entirely.

## Independent representations and authority

A logical spatial address names a bounded volume and can derive a representative sample point. Derive address, dimensions, position and hierarchy relationships where possible. Keep logical lattice depth, physical topology, component storage resolution, query footprint, inspection cap, sampling resolution and simulation processing resolution independently configurable. Refined geometry can share a coarse temperature or density value. Empty occupancy can coexist with finely subdivided environmental fields. The same logical region may be terminal for one component and subdivided for another.

Compare implicit and procedural defaults, uniform authoritative values, inherited defaults with sparse overrides, dense blocks, packed sparse blocks, palettes and independent component subdivision. Promote common values and materialize only regions that change. Demote to explicit or dense storage when heterogeneity justifies it. Test majority promotion, palettes, deferred condensation and hysteresis independently. A physical rewrite is lossless only when it preserves effective values, authority, coverage and the semantics of future edits. An explicit replacement that happens to equal the current inherited value may need to remain authoritative after a later parent change.

Optional component-specific difference masks can identify branches with applicable deviations. A query can then terminate at coarse authority when the branch has no applicable exceptions. Track physical presence, inherited presence, descendant exceptions, explicit suppression, unavailable coverage and derived aggregate validity distinctly. Keep masks optional. Independent summaries can conservatively reject candidates. Compound matches need joint evidence or refinement.

Each component defines equality, applicable operations, inheritance, aggregation, subdivision, merge and conservation rules. Authoritative defaults apply to their declared coverage. Derived aggregates summarize that coverage and must exclude portions replaced by overrides. Treat extensive quantities such as total mass differently from intensive values such as density.

## Relative storage and mutation

Compare absolute values, inherited defaults, additive deltas, multiplicative modifiers, binary difference masks, absolute replacements and explicit suppression. Each component defines which operators are supported and their numerical semantics, including composition order. An additive path can accumulate its applicable deltas. A missing delta applies the identity operation. Unknown coverage has an explicit state.

Keep these writes distinct.

- Modify a local delta or set a desired effective value by computing the required delta.
- Change a base and keep existing descendant deltas, so effective values follow the applicable base change.
- Change a base and preserve descendant effective values. For additive composition, subtract the inherited change from the affected delta. Apply the compensation at the highest valid subtree boundary when its entire coverage shares the same transformation.
- Set an absolute authoritative value that is independent of preceding inherited values, suppress the inherited component, or remove a redundant delta when its future behavior is equivalent.

Evaluate zero-elision, promotion of common differences, rebasing to a predominant value, sparse difference masks, dense relative blocks and compact signed encodings with wider or absolute fallbacks. Compare eager, batched, deferred and adaptive detection using deduplicated dirty component groups. Test hysteresis where frequent edits cause promotion and demotion to alternate. Declare quantization or approximation and measure fidelity separately from exact rewrites.

## Parent-owned records and prepared consumption

A logical spatial child can keep its unique address without an independently allocated component container. Its parent can own child-specific numeric columns, masks, sparse exceptions, inherited authority, or immutable references to independently identifiable blocks. Preserve independent lattice, component, query and processing resolutions. The writing authority and the prepared consumer representation have separate lifetimes.

Borrow dense numeric spans while their immutable backing remains alive. Expose the actual sparse, uniform or absent mode and materialize it only when a consumer needs dense values. Consumers can process independent blocks as segments, copy selected columns into scratch, gather several blocks, or refresh only changed blocks. Stable destination slots can avoid moving a whole suffix after a packed source edit. Match validation to source identity, semantic context and destination placement. Relative data can remain prepared while an inherited base changes under exact additive semantics.

R1.7B3 demonstrates these mechanisms with recursive occupancy masks and a small signed-value laboratory. The synthetic channels validate publication, aliasing, packed-rank changes and backing-based refresh. Treat generalized components, provider scheduling, domain transfers and independent observation/publication adapters as separate later designs. An observation adapter could reuse immutable prepared records without requiring any renderer, transport or consumer dependency in the kernel. See the [R1.7B3 review](../docs/R1.7B3.md) and [spatial publication research](IDEAS.md#compact-publication-and-spatial-observation).

## Bulk operations and aggregate caches

Compare explicit dense SoA, SIMD, sparse processing and direct uniform transformations. A shared value allows one bulk operation only when every covered element has equivalent update behavior. Check differences in material, exposure, sources, boundaries and other dependencies. Preserve explicit single-writer ownership of published transitions and immutable historical views. For parallel experiments, partition independent regions, exchange required boundary state and publish coherently.

Consider eager essential summaries and optional demand-driven aggregates. Validate against applicable ancestor defaults, overrides, descendant changes, provider revisions and requested resolutions. Unchanged child backing can coexist with a changed inherited value, so cache identity must cover those dependencies.

Test base-relative aggregate representations. For a uniform additive shift with unchanged weights and complete coverage, minimum, maximum and mean shift by the same additive amount. Range, variance and count stay invariant under the corresponding exact mathematical semantics. Validate the actual implementation's numeric behavior per aggregate. Relative cache reuse requires an equivalent transform of the whole covered distribution. Mixed absolute data, nonlinear operations, unknown coverage, weight changes and provider changes need their own dependency checks. These cases inform the proposed [R1.7F2 cache experiment](IDEAS.md#demand-driven-aggregate-experiment).

## Measurements and experiment order

1. Compare absolute, inherited, relative and hybrid encodings on uniform, clustered, fragmented and randomized fixtures. Verify effective resolution, accumulation order, authority, unknowns and numerical equivalence.
2. Exercise parent propagation and descendant compensation, promotion, expansion and rebasing under sweeps of mutation and query rates, component sizes, override density, spatial resolution and simulation activity.
3. Compare bulk and explicit updates and validate derived caches under equivalent shifts, absolute islands, nonuniform changes and changing coverage or weights.
4. Ablate combinations with difference masks, path compression, compact pages and demand-driven aggregation under matched resource limits.

Measure actual component and metadata storage, resident and temporary memory, query and accumulation cost, parent and compensation writes, condensation and rebasing, logical operations and physical work, cache validation and reuse, snapshot publication and history, parallel CPU cost and complete elapsed simulation time. Check fidelity throughout. Use the [R1.7G evaluation amendment](R1.7G_EVALUATION.md) for absolute costs, amortization and composition evidence. Generalized component management, scheduling and field solvers remain future research.
