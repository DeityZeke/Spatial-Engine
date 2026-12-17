# SpatialLab | Event-driven light on the shared lattice

**Revision 2 · Research plan · Awaiting separate authorization**

The lighting experiment asks whether keeping a small amount of spatial information about light makes three operations cheaper together. A creature samples its exposure, a door changes which rooms receive light, and a torch goes out. Each operation needs a different way to find the same information.

**Design rule.** Begin with the largest region that can describe the light accurately enough. Refine before combining influences would lose a shadow, an aperture or a required brightness distinction. Resume coarse traversal beyond the detail. Merge when the representation remains valid and the savings pay for the work.

This plan applies the repository’s *SpatialLab Design Principles*, especially rules 1, 3, 4, 6 and 8, and *SpatialLab Experiment Method*. It describes proposed work. No lighting implementation or benchmark result is claimed.

## 1. The scene that should decide the design

Place four colored torches around a square. Add a fifth inside their existing illuminated footprint, flicker it, and remove it. A workshop at the edge of the square begins with its door shut. Open the door, partially block it, close it, remove one exterior torch, and reopen it. An independent interior torch stays on throughout.

| Event | What a reader should observe | What the owner should be able to find |
|---|---|---|
| Fifth torch added | The same locations become brighter | Existing records that can absorb the contribution |
| Door opens | Light reaches a previously dark patch | Incoming influence on the lit side, even if the receiving side has no record |
| Door closes | Only contributions obstructed by the door disappear | Sources and downstream regions that depended on the old opening |
| Torch removed | Other colors and brightness remain intact | Regions influenced by that source, including any blocked paths it owned |
| Door reopens | The removed torch stays gone | Surviving emitters under the new geometry |
| Nothing changes | The same answers remain available | No propagation work for a stored static view |

Run a second version with no interior torch. Include a thin oblique beam that crosses the opening while missing the centers of its neighboring volumes. This is the adversarial case for local discovery.

## 2. What a light record means

The light owner maintains **one combined answer per represented spatial element**. Multiple sources may contribute. Uniform subregions can inherit one answer. A detailed leaf can store local samples. A parent and its authoritative children never both contribute to the same sample.

Keep three questions distinct.

| Question | Minimum useful information |
|---|---|
| How bright is this point? | An aggregate linear RGB value or a local description that evaluates it |
| Which lights could pass through this opening? | Source identities plus conservative spatial reach and visibility information |
| What must change when torch 7 disappears? | Its old footprint, a list of affected regions, or exact cached contributions |

Equal RGB values do not imply equal source membership. Two neighboring regions can share an illumination value yet have different maintenance data. Merge each kind of information only when its own meaning survives. A published reader may need far less information than the writer.

### Source ownership and lifetime

Use a compact emitter array. A lattice coordinate and reverse lookup into the owning world can suffice for a unique stationary light. Give movable or co-located sources stable IDs. Capture position, range, enabled state, intensity and linear color consistently for an update. Retain the old footprint until movement or removal has been reconciled.

A torch may register independently with light and heat. Extinguishing it removes its direct illumination on the next valid publication. Energy already deposited in the thermal field persists. Neither owner needs to know the other’s storage layout.

### A candidate writer layout

~~~csharp
Dictionary<LatticeAddress, int> slotByAddress;
LatticeAddress[] addresses;
LightRecord[] records;
LightSource[] sources;

// The writer can walk the live prefix without allocating a copy.
Span<LightRecord> active = records.AsSpan(0, count);
~~~

An address includes spatial scale where needed. Use an existing lattice addressing convention. Start traversal at the largest useful region, including when looking up an inherited answer. Array order alone provides no spatial containment test.

A dictionary gives point-to-slot access. The contiguous array permits bulk reads, updates and copies without materializing dictionary values on every pass. A source-to-region list lets the writer visit one torch’s records directly. Test both access patterns. Never key dependencies by mutable RGB. If removal moves a slot, repair references or validate handles with generations. Keep writer spans private and published observations stable.

## 3. Represent smooth variation without filling the world

A smooth radial falloff changes at nearly every point. Requiring identical RGB everywhere before a region can remain coarse would defeat the purpose.

| Situation | Candidate representation |
|---|---|
| Known dark or uniform ambient | Inherited default or one uniform value |
| Unobstructed source with established visibility throughout | Source reference and analytic distance falloff |
| Smooth combined variation | Coarse corner values with bounded interpolation error |
| Doorway, fence, partial visibility or shadow edge | Locally refined samples with barrier checks |
| Many fine samples in a small difficult patch | Dense local array if cheaper |

Use 4 m → 1 m → 0.25 m as the first bounded test band. A later 16 m starting region is an option. The smallest permitted cell size is a limit, not a target for every illuminated point.

For direct light, a conservative test can certify a region clear if the entire swept region from source to receiver volume is known empty under the declared endpoint rules. An enclosing box is a simple sufficient test that may fail often. A failed test means inspect more closely. Clear corners alone cannot rule out a blocker between rays. A mixed region can descend or fall back to exact point evaluation. Never interpolate across an opaque barrier. State how shared faces and negative coordinates are owned.

When a door opens, inspect the receiving region **before** adding light. If only a narrow part becomes visible, subdivide that part first. After leaving the aperture, resume coarse work wherever visibility and falloff permit it. Record why each split happened and what prevented merging. Repeated on/off events should expose any split/merge churn.

## 4. Door events and interrupted propagation

Treat opening and closing as geometry edits with old and new occupancy views. Inspect both sides and the full edited volume. For an ordinary local edit the desired fast path is to discover influence nearby, trace it to the relevant sources and continue or withdraw it along affected paths.

### Closing

1. Inspect pre-edit neighboring light regions and any dependencies crossing the former opening. Preserve old information until invalidation is complete.
2. Trace potential contributions back to their sources. Check whether the changed geometry cuts the old source-to-receiver path. Check the full affected shadow beyond the door.
3. Remove only lost contributions or rebuild affected aggregates from surviving sources. Preserve independent interior light. Keep a compact indication of blocked influence where useful for reopening.

### Opening

1. Inspect incoming influence on the exterior and interior sides, including blocked paths that terminated on the door.
2. Recover source identity and original emission data. Check the path from the source through the new opening and onward to candidate receivers. Continue using total distance from the emitter. The door does not become another emitter.
3. Refine ahead of newly visible detail, update the reachable region and stop at verified occlusion or the source range. Handle both directions for an opening between lit rooms.

**Correctness fallback.** A dark sample or empty contributor list cannot certify that no path can open. If nearby records cannot prove candidate completeness, query all source bounds intersecting the edit, initially by a simple scan. Check the affected source footprints conservatively. For batched edits, include both old and new bounds and deduplicate sources and regions. Count fallback frequency and cost. Compare discovered candidates with an exhaustive audit in diagnostics.

**Optional boundary experiment.** Store source IDs at the first obstructing region or face and condense identical lists. Test whether this reduces the cost of reopening. Include deleting a torch behind a closed door and opening two consecutive blockers in either order. A newly opened first blocker can expose another blocker whose dependencies must then be updated. Charge all storage and maintenance to the candidate.

## 5. Addition, removal and flicker

Use finite-range direct emission through opaque geometry for the matched comparison. Freeze sample positions, ray endpoint and corner rules, radius convention, color units and attenuation before implementation. One possible reference law is

~~~text
weight = visible × max(0, 1 − distance / radius)²
directRGB = sum(linearSourceRGB × intensity × weight)
~~~

Keep the sum unclipped. For example, 1.6 minus 0.4 must restore 1.2 even when the display saturates at 1. Keep ambient light separate. Known coverage with no direct contribution may inherit zero. Unknown coverage or exhausted work is unresolved unless the result can still be proved.

For deletion, compare revisiting the old footprint with following source-to-region links. Within each region, either recompute the surviving sum, subtract a reproducible old contribution, or subtract an explicitly retained value. Retire an unused record only when its inherited replacement is valid. Remove stale links and blocked-path entries.

For intensity or color changes, reuse visibility and attenuation only while geometry, range and position remain valid. Apply the difference between the old and new quantized contributions. Quantizing just the difference can accumulate drift. Keep presentation-only flicker separate from gameplay updates.

Test checked fixed-point RGB accumulation against a higher-precision reference. Freeze the unit, maximum contribution, maximum overlap, rounding and overflow policy. Exact reversibility applies to identical integer contributions within range. Test the cost of retained weights and quantify intensity error separately. No early saturation.

## 6. Bounded comparison

Start with one shared scene generator and an independent full-recompute oracle on small domains. Defer new engine-wide abstractions. Use the same coverage, history and edit semantics for matched readers.

| Candidate | What it tests |
|---|---|
| Oracle | Evaluate every fine reference point against all relevant sources after each event. Use offline for correctness. |
| L0 · On demand | Find nearby sources at sample time and check visibility against the captured geometry. Include a no-cache baseline. If caching visibility, count invalidation and stale-entry checks. |
| L1 · Aggregate only | Store combined values, use conservative source bounds to rebuild dirty regions and scan contiguous records for bulk operations. Include a bounded fixed-grid control. |
| L2 · Adaptive regional influence | Start coarse, refine locally and retain shared contributor lists plus source-to-region links. Compare local door discovery with a conservative fallback against the same layout using bounds alone. |
| L3 · Exact contributions | Optional follow-up if deletion or flicker dominates. Retain per-source affected slots and weights. Measure the overlap cost. |
| L4 · Flood fill | Conventional integer neighbor propagation with addition, removal and relighting by surviving sources. Freeze attenuation, color combination and neighborhood. Judge corner wrapping and distance behavior separately. |

**First authorization should cover the oracle, L0, L1 and L2.** Include a small L4 gameplay screen if separately authorized. L4 cannot establish exact direct visibility equivalence. Defer L3 and boundary dependencies until measurements identify their target costs. To isolate resolution from indexing, compare L1 and L2 at matched resolution before enabling adaptive detail.

## 7. Evidence and failure conditions

Proposed gates below must be reviewed and frozen in the implementation plan. They are not measured results.

- **Structure.** Zero direct light through sealed opaque geometry, zero missed affected receivers against the oracle at audited points, zero stale contributions after removal or reopening, and no unresolved answer silently converted to darkness. Audit visibility separately from RGB rounding.
- **Overlap.** At fixed resolution and fixed footprint union, the fifth torch adds zero aggregate slots. Report added source, capacity, dependency and snapshot bytes. Repeat with adaptive resolution and identify legitimate new subdivisions.
- **Numerical accuracy.** Exact variants reproduce the frozen quantized sum. For approximate variants, propose maximum channel error of 1% of one declared reference-white unit at every audited point. Test shadow edges separately. Report false gameplay threshold crossings even when the overall error passes.
- **Determinism.** Reverse source order and equivalent edit order. Run 10,000 flicker cycles and remove the source. Check original values, held views, co-located source IDs and slot reuse. Repeat a translated fixture near zero, negative coordinates and far from the origin.
- **Idle work.** A static stored view performs zero new visibility queries and propagation updates. Account for sampling separately.
- **Scaling.** Double empty world volume at fixed lit content, geometry, resolution and queries. Predeclare interior time and memory tolerances. Measure boundaries separately. Sweep radius 4, 8 and 16 m on the same fixtures. A 16 m sphere at 0.25 m spacing has roughly 1.1 million potential samples. Report the actual work, including longer rays and source discovery for L0.
- **Demand and overlap.** Sweep 0, 64, 512 and 8,192 reads per update for static, door-edit and flicker traces. Compare repeated and moving positions. Separately test 1, 4, 5 and 100 overlapping emitters at fixed spatial union. Use isolated sweeps instead of a full Cartesian product.
- **Cost.** Record unique authoritative records U, sources S, potential and actual contributor links K, visibility queries, candidate sources, boundary records, fallback counts, dirty and visited regions, splits, merges and full scans. Report construction, edit-to-visible latency, sample time, CPU, allocation, live writer and reader memory, retained snapshots, publication and peak scratch space.

For each workload estimate the sampling break-even from measured maintenance and read costs. If stored maintenance costs an extra M per update and saves D per read, the estimated crossover is M / D reads when both are positive. Verify it with a replay around the crossing. Report no observed crossover when appropriate. Do not assume on-demand cost stays flat as radius increases.

Use independent warmed Release processes, counterbalanced ordering and a declared noise gate. Cap domain size, memory, workers and diagnostic retries before running. Separate instrumentation from normal timings. Preserve failed gates and label noisy results inconclusive.

## 8. Decision and handoff

Choose the least expensive representation that meets the consumer’s structural, behavioral and numerical requirements across the measured event and query mix. A sparse gameplay reader may favor on-demand evaluation. Frequent reads or edits may justify persistent regional influence. If neighborhood discovery repeatedly needs a full source scan, report that limitation even if the final illumination is correct.

The primary deliverable is a door-and-torch replay showing aggregate light, source associations, refinement levels and work caused by each edit. Pair every visual claim with oracle checks and work counts. Keep lighting independent of renderer choice, wind and thermal transport. Smoke remains the proposed test of a third consumer reading both heat and wind.
