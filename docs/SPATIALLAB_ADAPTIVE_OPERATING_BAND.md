# SpatialLab — Consumer-Defined Adaptive Operating Bands

**Working research outline · 2026-12-13**  
**Status:** Consolidated branch discussion; proposed direction, not an implementation checkpoint.  
**Audience:** Main SpatialLab architecture conversation and Codex.  
**Relationship:** Companion to `SPATIALLAB_DESIGN_REFERENCE.md`, the existing logical lattice, R1 occupancy research, R2 wind and AHFF. This outline does not supersede their implemented contracts or authorize a rewrite.

> Design for the common case, support the exceptional case, and test the extreme case.
>
> Skip irrelevant depths. Skip irrelevant regions. Access and process only relevant information.

## 1. Why this branch exists

SpatialLab's purpose is to efficiently retain, retrieve, traverse, filter and process spatial information in an implicit multiresolution lattice. Octree-like grouping is useful because it allows large irrelevant areas to be rejected and related information to be processed together. A particular tree representation is not the project's identity.

Our existing research has deliberately tested large, sparse domains, arbitrary mixed-depth entries, depth-30 addressing, inherited values and difficult mutation patterns. Those are worthwhile architectural and correctness tests. However, most intended consumers do not ordinarily need arbitrary information at every possible depth, nor do they need to traverse the entire global spatial hierarchy for local access.

This branch explores reversing the design process:

1. Begin with the practical spatial requirements of each consumer.
2. Establish a preferred operating scale (the origin or seed layer) and normal fine granularity.
3. Permit information to condense above the origin and refine below it within explicit bounds.
4. Allocate only the arrays, masks and values that actually need physical backing.
5. Track which depths contain information so queries and simulation can skip unused levels.
6. Preserve the general depth-30 lattice and extreme tests without making them the normal physical operating model.

The ambition remains competitive memory use, access speed, ray traversal, regional filtering, simulation throughput, update locality and maintainability. Simplification should be measured, not assumed to produce a speedup.

## 2. Common spatial language, bounded consumer profiles

The global lattice continues to establish signed, domain-local addresses, half-open cell ownership, derived bounds, binary logical subdivision and supported coordinate/depth limits. Physical layout remains independent of logical depth.

A consumer selects an explicit spatial operating profile within that lattice. This profile includes:

| Parameter | Meaning |
|---|---|
| Origin / seed depth | Preferred scale for introducing and organizing information. |
| Coarsest permitted depth | Limit of upward condensation. |
| Normal granularity | Intended finest ordinary detail. |
| Exceptional finest depth | Additional local detail permitted when needed. |
| Sampling footprint | Requested observation resolution, not necessarily stored resolution. |
| Spatial bounds | Applicable domain or region, independent of how much backing exists. |
| Adaptation policy | Component-specific refinement and condensation conditions. |
| Processing cadence | Simulation rate, maintenance rate and publication behavior. |

The origin is not a mandatory allocated root for every local region. It is a preferred operating scale. A large uniform region can be represented and processed above it; an exceptional disturbance can introduce detail below it.

The permitted range of depths and the currently populated depths are separate. Neither requires all intermediate levels to contain records or allocated arrays. The selected operating range must fit the global lattice's actual supported depth and geometry.

This is a conceptual profile, not a requirement for a common public `SpatialProfile` class or generic component manager. Components may share simple primitives while retaining independent storage, ownership and numerical semantics.

## 3. Proposed initial showcase profiles

The following values reflect the owner's practical starting preferences. Assume meters, cubic volumes and binary logical subdivision. Water's main chunk size was described as chunk-based, without an explicit numerical size; 16 m is an illustrative working assumption consistent with the other environmental profiles, not a fixed decision.

| Consumer | Origin / main volume edge | Normal cell edge | Additional fine detail |
|---|---:|---:|---|
| Wind | 16 m | 1 m | Configurable if needed |
| Clouds | 16 m | 1 m | Configurable if needed |
| Light | 16 m | 0.25 m | Configurable if needed |
| Heat | 16 m | 0.25 m | Configurable if needed |
| Water | Chunk-based (16 m illustrative) | 0.25 m | 0.125 m for leaks, small flows and exchange |
| Sound | 1 m | 0.25 m intermediate | 0.125 m intended fine granularity |

All may condense upward where their information and behavior permit. All remain user-configurable; these values are intended showcase defaults, not universal limitations or requirements of physical accuracy.

A cloud model may still use a 2D texture or an altitude-layer representation rather than allocate a full 3D field. Sound granularity describes spatial acoustic information, not a mandatory numerical wave solver. Light sample resolution does not dictate occupancy ray resolution. A water exchange may be represented by an explicit transfer rate between volumes instead of allocating a fine fluid field.

### 3.1 Why these profiles matter

A 4³ physical subdivision (wide64) advances two binary logical levels. Most proposed normal operating windows are extremely shallow in physical terms.

| Profile | Finest cells per origin edge | Potential finest cells per origin | Finest local coordinate bits | Physical subdivisions from origin |
|---|---:|---:|---:|---|
| 16 m → 1 m | 16 | 4,096 | 12 | 2 wide64 |
| 16 m → 0.25 m | 64 | 262,144 | 18 | 3 wide64 |
| 16 m → 0.125 m | 128 | 2,097,152 | 21 | 3 wide64 + 1 binary |
| 1 m → 0.125 m | 8 | 512 | 9 | 1 wide64 + 1 binary |

These are logical capacities, not allocations. For example, a completely dense 16 m wind origin at 1 m granularity needs only 48 KiB of raw Float3 velocity payload. That is a credible dense control, not something to avoid categorically. A uniform velocity needs only one value (plus applicable coverage and storage metadata). A sparse variation needs backing only where it varies.

Establish dimensions, coordinate shifts, local address widths, rental sizes and valid depth ranges once at configuration or context construction. Investigate bounded, specialized common paths rather than repeatedly rediscovering arbitrary depth rules in every inner loop. Preserve a general path for other configurations where appropriate.

## 4. Four normal relative resolution states

For a 16 m origin, the proposed ordinary wide64 steps are:

| Two-bit relative code | Relative wide64 level | Volume edge | Binary depth offset |
|:---:|---:|---:|---:|
| `00` | 0 | 16 m | 0 |
| `01` | +1 | 4 m | +2 |
| `10` | +2 | 1 m | +4 |
| `11` | +3 | 0.25 m | +6 |

An optional final binary subdivision creates eight children of half the edge length, e.g. 0.125 m from a 0.25 m cell. The extra subdivision can be represented by a separate flag or contextual child descriptor. It should exist only where required.

Wind and clouds normally stop at `10`; light, heat and ordinary water at `11`. Sound has a different origin size, so its 0.25 m intermediate is `01`, followed by the optional binary step to 0.125 m.

These two bits describe a **relative resolution in a configured local window**, not the entire global address or all possible signed relative levels. They do not need to be stored per record when the containing array, depth collection or record format already establishes the level. The optional binary subdivision is not a fifth value in a two-bit field.

A standalone local record within a 16 m origin could encode a finest-relative position using 18 coordinate bits for 0.25 m detail, plus two normal-resolution bits. With 0.125 m detail, 21 coordinate bits, two normal-resolution bits and one additional-refinement bit would fit in 24 meaningful bits. Such a format would require an explicit canonical alignment/decoding contract. Actual alignment, operation kinds, payload and storage overhead remain separate. Prefer not storing redundant coordinates at all when array position establishes them.

Arbitrary odd binary depths and the full depth-30 addressing capability remain supported by the general lattice. The normal four-state format is an optional local specialization, not a restriction on general addressing.

## 5. Lazy nested arrays and masks

### 5.1 Basic representation

Investigate an array-oriented hierarchy rather than individually allocated objects linked into a conventional tree.

Each represented subdivided volume may hold a mask describing relevant children and a handle to optional child backing. The child positions have fixed spatial meanings. Empty or implicit volumes do not allocate their own child arrays or masks; their parent or applicable directory establishes absence.

For a 4³ subdivision, a single `ulong` represents 64 possible positions. Local child coordinates in [0, 3] give a direct slot:

```csharp
int childIndex = x | (y << 2) | (z << 4);
ulong bit = 1UL << childIndex;
```

If the applicable presence bit is clear, skip that child for the relevant query. If it is set, resolve the child handle or terminal payload. Position, bounds, depth and other context can be derived rather than duplicated in every child record.

An unset **explicit-record presence** bit does not universally mean empty effective information: it may mean inherit, evaluate a provider, or unavailable, depending on the component's coverage contract.

### 5.2 Fixed-size versus packed child ranges

Two simple candidates deserve comparison:

- **Fixed-size child array:** reserve all 64 slots within a rented block. Direct indexing, predictable stride and easy replacement in privately owned mutable backing.
- **Packed child range:** store only represented children in spatial slot order. The presence word and population count determine the packed index. Less sparse memory, but insert/remove may relocate records or replace a range.

```csharp
// Only after checking the presence bit.
int packedIndex = BitOperations.PopCount(mask & (bit - 1UL));
```

With 32-bit child handles and one 64-bit mask, the theoretical raw parent backing is:

| Populated children | Fixed 64 slots | Packed slots |
|---:|---:|---:|
| 1 | 264 B | 12 B |
| 4 | 264 B | 24 B |
| 16 | 264 B | 72 B |
| 64 | 264 B | 264 B |

This excludes headers, descriptors, alignment, allocator bookkeeping, values and publication history. The fixed layout may be faster for direct lookup and frequent changes; the packed layout may save enough memory traffic to win overall. Neither is universally preferable.

An entirely absent parent needs neither block. A uniform region needs no child block. A singleton could use a direct child index/handle or local address/value record rather than rent a full array. A terminal binary occupancy group may be represented solely by one 64-bit mask if that completely describes its required authority; value-bearing components need their own payload.

Start with simple candidates rather than automatically implementing every adaptive node mode. For very deep isolated information, allocating full child blocks at every level would be wasteful. Direct records and existing compressed paths remain useful alternatives.

### 5.3 Arena rentals

Logical nested arrays do not need to be nested managed array objects. A component could rent fixed-size blocks from contiguous or segmented arenas. A parent retains a compact handle rather than a separate child-array reference.

For fixed-size blocks, the address within a segment can be derived as `blockIndex * blockCapacity + childIndex`, subject to checked ranges and the actual arena layout.

A bitmap allocator can track free/rented blocks, independently of spatial presence. The arena may use a small number of sizes if packed and fixed representations coexist. Allocation hierarchy need not mirror spatial hierarchy.

Allocate a child block when it is first required, reuse it while applicable, retire it when no longer required. A returned or retired block may still reserve arena capacity; measure both live backing and actual retained/committed memory.

For immutable publication, construct new or exclusively owned backing, publish coherently, and reuse retired blocks only when no retained reader can observe them. The existing managed-reference view lifetime cannot safely be replaced by immediate pool reuse. Safe reclamation or an explicitly revised lifetime contract would be a separate research requirement.

This is related to the previously preserved HA-SoA research, compact pages, parent-local records and context-derived encoding. The simplified fixed-block version may deserve a focused comparison, not an automatic new allocator framework.

## 6. Upward condensation and the adaptive operating band

The origin can be removed from physical backing when larger regions can represent its information.

For a 16 m origin and wide64 steps:

| Relative wide64 level | Volume edge | Binary depth offset | Meaning |
|---:|---:|---:|---|
| −3 | 1,024 m | −6 | Optional broad condensation |
| −2 | 256 m | −4 | Condensed region |
| −1 | 64 m | −2 | Condensed region |
| 0 | 16 m | 0 | Origin / seed |
| +1 | 4 m | +2 | Local variation |
| +2 | 1 m | +4 | Normal wind detail |
| +3 | 0.25 m | +6 | Normal light/heat/water detail |
| +3 plus binary step | 0.125 m | +7 | Exceptional local refinement |

The upper and lower bounds are consumer-configurable and may differ from this example. Negative relative levels mean coarser *absolute* logical depths, not negative global depths.

A 64 m volume covers 64 aligned 16 m origins. A 256 m volume covers 4,096 such origins. If their information can be represented by one regional record, avoid leaving a forwarding record at every former origin merely to locate that condensed value. The goal is to eliminate unnecessary backing and work.

Broad prevailing/procedural information may exist above or outside this adaptive band without participating in its stored-record tracker. Its applicable authority still needs to be resolved correctly.

### 6.1 What condensation means

Distinguish exact storage compaction, approximate value condensation and simulation coarsening.

- Exact compaction preserves the required represented state and observable edit behavior.
- Approximate condensation intentionally replaces sufficiently similar information within a declared error policy.
- Simulation coarsening treats a larger region as an update unit when its evolution can be acceptably represented collectively.

Identical current values alone are insufficient to establish identical future evolution. Adjacent temperature cells might differ in sunlight, insulation, material or boundary exposure. Two equal flow values may encode different authored additive/absolute operations. Current AHFF must not erase authored intent merely because resolved values coincide.

For evolved fields that explicitly permit approximation, a component may choose a representative value, conservative bounds or suitable aggregates. Intensive values and extensive quantities require different restriction/prolongation rules. Water mass, for example, must not be multiplied by blindly copying a parent's total into every child if conservation is required.

### 6.2 Immediate detail, deferred condensation

Refinement is responsive; condensation is maintenance.

- Introduce necessary detail as soon as a relevant edit or detected influence requires it, before the calculation that depends on that detail or its coherent publication.
- Simulate the represented regions every tick or every N ticks according to their component's rate and numerical rules.
- Evaluate condensation less frequently, using a stable-state criterion and optional maintenance budget.
- Use hysteresis (separate refine and merge tolerances, and potentially a stability period) to avoid oscillating allocation/retirement.
- Track affected parent candidates when relevant information changes; a successful merge can enqueue its parent. Also revisit candidates whose eligibility depends on elapsed time or changing external influences.
- Publish the new representation coherently and reclaim retired memory only when safe.

Immediate refinement is not a promise to detect changes that a consumer has not yet observed. Changes from external providers need an appropriate notification, dependency check or sampling mechanism. Exact and approximate consumers may have different latency requirements.

### 6.3 Mixed-resolution interactions

Large condensed regions must continue to participate in simulation. Their ownership boundaries are not physical barriers. Interactions with finer neighboring regions may use sampling, aggregation, boundary-local refinement or explicit exchange rules.

Do not force an entire coarse volume to subdivide solely because one neighbor contains detail. A leak or a new obstacle may require only a local refinement path. A numerical solver may impose additional balancing, conservation or time-step constraints; these remain consumer decisions, not lattice requirements.

## 7. Operating Depth Mask (ODM)

The final idea in this branch is to track actual depth presence using one machine word, instead of assuming a contiguous operating band or traversing from the global root to discover the relevant starting resolution.

Use absolute binary logical depth as the bit index. For a 32-bit `uint`, bit d describes depth d (0 through 31). Current supported depths 0 through 30 already fit, with one spare bit. Supporting depth 31 would fill the word; supporting maximum depth 32 inclusive would require 33 bits. Do not expand the global lattice merely for bit alignment: address widths, shifts, coordinate ranges and exactness would need separate review.

### 7.1 Separate configuration from actual presence

The owner's proposed seed and granularity flags are useful for establishing the intended operating depths immediately. Keep those configuration facts distinct from actual allocated/represented information.

| Tracker | Meaning |
|---|---|
| Configured/anchor depths | Origin and normal granularity, permitted operating levels and optional limits. May be stored as a mask or derived from the profile. |
| Populated depth mask | At least one relevant authoritative stored record exists at this absolute depth in the tracked scope. |
| Optional routing/active masks | Depths with acceleration backing or simulation work, if those differ meaningfully from authoritative presence. |

Do not set a populated bit solely because a depth is permitted. An entirely implicit consumer can have a zero populated mask and a valid procedural or inherited provider. Routing-only descriptors need not count as authoritative simulation records. The precise predicate and scope must be documented.

A global populated mask uses four bytes. The companion configured mask, if materialized, uses another four. Directory references, counts and metadata are additional costs, not included in those four/eight bytes.

### 7.2 Example

With a 65,536 m cubic root, the 16 m origin is absolute depth 12; 1 m normal wind detail is depth 16. Suppose some information condenses to 256 m (depth 8), while other regions remain at origin and fine resolution:

```text
Depth:          8     10     12     14     16     17
Volume edge:  256m    64m    16m     4m     1m    0.5m
Populated:      1      0      1      0      1      0
```

`PopulatedDepths = (1u << 8) | (1u << 12) | (1u << 16)`.

The coarsest populated level is 8, the finest 16, and only three levels need candidate discovery. There is no implied allocation at intermediate levels. The mask says nothing about the precise X/Y/Z addresses of those records or whether all three affect a particular query.

### 7.3 Bit operations and maintenance

```csharp
// Illustrative C#; validate depth against the configured lattice first.
uint remaining = populatedDepths;
if (remaining != 0)
{
    int coarsest = BitOperations.TrailingZeroCount(remaining);
    int finest = BitOperations.Log2(remaining);
    int count = BitOperations.PopCount(remaining);

    while (remaining != 0)
    {
        int depth = BitOperations.TrailingZeroCount(remaining);
        remaining &= remaining - 1;
        ProcessDepth(depth); // coarsest to finest
    }
}
```

Reverse enumeration is possible by selecting and clearing the highest set bit. Handle a zero mask before deriving depth indices. Validate shift ranges explicitly; C# masks shift counts, so an out-of-range shift must not silently alias another bit.

Set a bit when the first represented record is introduced at a depth; clear it when the last is retired. Use backing-collection emptiness/counts where available, or maintain counts with structural edits. Replacing an existing record must not increment the count as though it were new. A failed or canceled batch must not corrupt presence tracking.

Publish the mask and the backing it summarizes together. A stale positive bit may waste a lookup; a false negative can hide authoritative information. Historical views retain the applicable mask and matching backing.

### 7.4 Scope and optional local filtering

A global component-wide mask is the simplest first candidate. One distant exceptional region can cause lookups at an otherwise irrelevant depth for every query. If that becomes significant, measure per-sector, per-owner or per-partition depth summaries.

Any regional mask must account for relevant coarse coverage crossing or containing that region. Avoid duplicating a forwarding entry for every virtual origin covered by a condensed region. A conservative local summary may be enough, provided it cannot exclude an applicable record.

The two types of mask are complementary:

- Depth mask: which resolutions can contain relevant information?
- Spatial child mask: which positions within a group contain relevant information?

Optional query, subdivision, dirty and active masks answer different questions. Keep each only when it earns its memory and maintenance cost.

## 8. Access and processing architecture

The emerging candidate architecture is a small set of complementary mechanisms, not necessarily one global physical tree:

```text
Global implicit lattice and component profile
                 |
     Populated depth mask / level directory
                 |
    Sparse per-depth addresses or regional index
                 |
  Optional local nested arrays / masks / direct values
                 |
       Component-specific information backing

 Simulation can also enumerate active authoritative
 records directly, without repeating spatial discovery.
```

A level can have its own contiguous backing, hash directory, sorted spatial records, fixed rented blocks or other suitable implementation. Upper condensed records may be retained directly by depth and address; origin-local detail may use bounded nested arrays. A hybrid need not maintain duplicate authoritative values. Any auxiliary indexes must justify their build, update, memory and retention costs.

### 8.1 Point access

Given a position, derive its relevant aligned address at each candidate depth rather than descending all intervening levels. A simple prototype could use depth-specific sparse address lookups. With a populated mask containing 8, 12 and 16, it tests at most three candidate depths (plus any applicable local storage and provider resolution), rather than testing all possible depths.

If the component uses finest-authority replacement, a fine-to-coarse lookup may stop on the first valid covering record. If it uses additive/absolute operations, it must resolve the necessary inherited operations in coarse-to-fine order. Preserve AHFF's exact Float32 operation ordering where applicable. A depth mask is an accelerator, not an authority/composition rule.

### 8.2 Rays and regional queries

The mask can restrict which depth collections are relevant, but cannot identify spatial intersection, order ray hits, establish complete coverage, or skip long empty regions by itself.

Retain positional presence masks, hierarchical empty-space skipping, sorted regional indexes or other acceleration as appropriate. Derive geometric candidate masks, intersect them with applicable presence masks, reject irrelevant groups, accept completely covered groups where the query permits, and inspect finer detail only when necessary.

For binary occupancy, preserve known empty, occupied, inherited and unavailable distinctions. For closest-hit rays, earlier unresolved coverage can prevent a later candidate from being a verified closest hit. Never trade required guarantees for a favorable timing result.

### 8.3 Direct simulation iteration

A major potential benefit is separating discovery from processing. Group authoritative records by actual represented depth and enumerate the applicable active backing directly. A tick does not need to traverse the global spatial tree simply to locate records it already owns.

Condensed regions remain simulation units. Fine regions are processed where needed. A depth-specific cadence may be useful but is not mandated; rates follow component requirements, not depth alone.

If coarse and fine records overlap through inheritance or residuals, define who owns each update and what part of the region it covers. A simple leaf-authority model can use disjoint represented volumes; an inherited-base-plus-residual model needs explicit composition and update rules. Do not process parent and child as duplicate full-volume simulation units. Neighbor and influence discovery still uses spatial queries when required.

## 9. Relationship to the current project

This branch builds on rather than discards previous work:

| Existing concept | Relationship |
|---|---|
| R1 logical lattice and depth-30 checks | Retain the general spatial contract and extreme-case assurance. |
| Wide64 occupancy masks | Natural 4³ local subdivisions and single-word spatial filtering. |
| Compact pages / parent-local SoA | Potential contiguous bounded local backing. |
| Uniform authority and path compression | Avoid redundant descendant storage and routing. |
| Hierarchical arena storage research | Possible rental, locality and lifetime mechanisms. |
| Context-derived encoding | Smaller records when level, origin and child position are known. |
| AHFF | Independent prevailing information, sparse local operations and explicit semantics. |
| Depth-indexed direct records | Natural control for ODM-driven lookup without a physical tree. |

Do not assume all proposed mechanisms are new, nor that they have already been implemented together. Review the relevant source and project memory before proposing changes. The user has not requested an implementation or a change to the accepted main roadmap in this branch.

## 10. Focused research questions and comparison plan

If the main discussion adopts this direction, first select one practical component fixture (wind is a natural candidate) and a modest, bounded comparison. Keep the existing implementations as controls. Do not introduce a universal storage framework or reopen the entire occupancy optimization campaign.

Candidate questions:

1. Can a depth mask and direct per-depth lookup eliminate unnecessary hierarchy traversal for typical point samples?
2. Within a shallow 16 m → 1 m window, do fixed rented arrays, packed mask-indexed arrays or direct records provide the best complete cost? Include a credible dense control and existing compressed hierarchy.
3. Can condensed records be found without duplicating origin forwarding metadata, and can simulation iterate the actual represented volumes directly?
4. Can local refinement respond to changes while delayed condensation reduces backing and processing cost without oscillation or loss of required fidelity?
5. Does an optional regional mask reduce enough irrelevant depth probes to justify its cost? Test only if the global mask shows a material limitation.

Isolate mechanisms where possible. Static exact storage/lookup experiments can precede numerical adaptation; approximate condensation and mixed-resolution evolution require their own model and correctness criteria. Arena reclamation need not be introduced merely to test an array layout. Do not mandate all candidates or all mechanisms in one checkpoint.

### 10.1 Workload classes

| Class | Purpose |
|---|---|
| Showcase | Ordinary consumer profiles, clustered building/local variations, broad stable regions, moving disturbances, mixed coarse/fine boundaries. Drives common-path optimization. |
| Configurable | Different origins, bounds, normal/exceptional depths and consumer-defined policies. Confirms the profile is not hard-coded. |
| Extreme | Existing depth-30 tests, sparse long rays, large unrelated resident extent, arbitrary mixed depths, odd levels and retained history. Protects general capability without dictating everyday layout. |

### 10.2 Evidence to collect

Measure complete point and bulk sampling, ray and region queries where applicable, active iteration and whole update steps, actual resident/peak backing, allocation and rental utilization, index and mask maintenance, edit-to-visible cost, historical view retention, and condensation/refinement churn. Compare matched results and fidelity, not unlike semantics. Report losses as well as wins.

Correctness essentials include empty masks, first/last record transitions, multiple records at one depth, canceled edits, sparse noncontiguous depth sets, out-of-range depths, negative coordinates and seams, odd-depth detail, inherited and explicit states, mixed-resolution boundaries, localized refine/merge, exact or declared approximate equivalence, simulation coverage without double counting, and coherent old/new views. Preserve relevant frozen general-lattice and consumer controls.

No theoretical memory or work calculation in this outline is a measured performance claim. Use project-standard independent expectations and reproducible Release measurements proportional to the experiment. Expand assurance at supported implementation/integration boundaries.

## 11. Suggested handoff to main / Codex

Treat this document as a branch of architectural ideas to evaluate against the current repository and existing design reference. Identify which mechanisms are already implemented, which are preserved research, which assumptions require clarification, and what the smallest worthwhile comparison would be.

The immediate decision is whether to investigate the operating-depth mask, bounded consumer-local array layouts and upward condensation as a focused direction, and in what sequence. Do not automatically replace the accepted occupancy, wind or AHFF paths. Do not assume that static authored flow and approximate simulated flow may use identical condensation rules. Do not expand maximum global depth or change view lifetime contracts without a separately justified proposal.

Preserve the owner's showcase preferences while keeping them configurable. The proposed 16 m water chunk, storage formats, regional mask scope, merge thresholds, precise scheduling and arena implementation are open design choices, not approved specifications. Actual implementation should follow a separately scoped checkpoint and review boundary.

## 12. Summary

The global lattice remains a general implicit spatial language. Each consumer chooses a practical origin, normal detail and explicit operating bounds. Fixed nested arrays and single-word spatial masks may provide simple, inexpensive local access; backing is rented or allocated only when needed. Uniform and stable regions can condense above the origin, and necessary detail can be introduced below it immediately. Condensed regions remain part of simulation. Condensation and reclamation proceed on slower, independently controlled maintenance cadences.

An operating depth mask records which absolute logical levels actually contain represented information. It identifies the coarsest and finest populated levels, skips gaps and supports direct address discovery and depth-grouped processing without imposing an allocated tree at every level. Spatial membership and authority remain separate questions.

**The goal is an adaptive, consumer-defined operating band inside a general lattice: sparse in space, sparse in depth, selective in processing, and simple in the common case.**
