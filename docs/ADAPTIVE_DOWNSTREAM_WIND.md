# Adaptive downstream wind propagation

**Research direction.** [Sandbox.3C](Sandbox.3C.md) is accepted with numerical limits. The [Sandbox.4A plan](Sandbox.4A-plan.md) narrows the first experiment to jet formation and passive tracers. The broader design below spans 4A–4C. [Sandbox.4A](Sandbox.4A.md) is accepted for bounded formation. [Sandbox.4B](Sandbox.4B.md) and its [original-world supplement](Sandbox.4B-Original.md) are accepted with limitations. [4B-D](Sandbox.4B-D.md) is accepted at `2ea281b` with local eligibility opt-in. [4B-R](Sandbox.4B-R.md) and its [supplement](Sandbox.4B-R-repeat.md) are accepted. [4B-S](Sandbox.4B-S.md) is accepted. [Scalar filtering and recovery distance](Sandbox.4B-F.md) is accepted with limitations. [F2](Sandbox.4B-F2.md) provided the exact control for [G0 traversal geometry](Sandbox.4B-G0.md), accepted with limitations. [G1 normalized response](Sandbox.4B-G1.md) is accepted with proportionality limits. [G1A](Sandbox.4B-G1A.md) is accepted with A1 preferred experimentally. [G2](Sandbox.4B-G2.md) is accepted for directional feasibility. The frozen plane-wide control remains available. Further experiments require separate authorization. Its question is whether a bounded region can produce credible downstream wind by concentrating work near geometry and active influence. The bounded reference remains experimental. Later behavior and representation choices are open.

The goal is a lightweight, persistent environmental simulation for games. Seek recognizable, reasonably accurate behavior at the lowest complete cost. High-precision computational fluid dynamics is outside this objective. Evaluate candidates in this order.

1. **Structural correctness.** Exclude flow through sealed geometry and invalid diagonal corner cuts. Respect unavailable coverage. Bound propagation, amplification and the lifetime of invalidated answers. Require stable, deterministic results within declared tolerances.
2. **Behavioral plausibility.** Look for shelter, deflection, convergence toward openings, concentration through narrow passages, downstream expansion, gradual equalization, dissipation of disturbances and recognizable responses to edits.
3. **Numerical precision.** Measure the errors that remain. Approximate redistribution, slower updates, quantization, interpolation and temporal smoothing are eligible only within the preceding gates and consumer requirements.

**Evidence and limits**

[Sandbox.2](Sandbox.2.md) supplies the direct upstream shelter control. A proved hit within its 8 m horizontal query scales horizontal velocity by 0.25. An unresolved query preserves the input with `Resolved=false`. This read-only response establishes neither redirection nor transport. Compare only overlapping semantics and identify deliberate differences. Keep [R2 wind](R2.4.md) independently usable.

[AHFF.0](AHFF.0.md) compared prevailing encodings. [AHFF.1](AHFF.1.md) supports sparse authored additions and absolute overrides. [AHFF.3A](AHFF.3A.md) orders overlapping source contributions and publishes immutable observations. [Cadence tests](AHFF.3A-E.md) found trajectory differences with less frequent publication. These are controls for ownership, sampling and freshness. None validates a downstream flow law. Sandbox.3C preserved integrated thermal exchanges while missing local accuracy targets in a source fixture. Check wind profiles separately from integrated transport.

## First bounded experiment

Start 4A with floating-point propagation and publication, the canonical wall, a sparse efficiency fixture and a small passive tracer diagnostic. Keep the reference independent of [WSVT](WSVT.0.md) choices. Use one primary tracer population and isolate count sensitivity from headline timings. Leave the workshop to 4B and encoding to 4C.

### What travels and what a consumer reads

**Transient state** can include beam direction and velocity, represented cross-sectional area, incoming contributions, accessibility and redistribution weights, accumulated influence, pending outgoing paths, flux accounts and relaxation values. Keep routing arithmetic, accumulation and evolving values in floating point. Never repeatedly snap intermediate directions to a codebook.

**Published wind** gives an independent consumer the resultant velocity and applicable coverage at a position or over a defined region. Declare the support of a region answer. Several arrivals can contribute to one value. Publish a coherent observation tied to the applicable geometry, prevailing field, sources and time. Held observations retain their original inputs. Temporary paths and weights need not survive publication. In the later encoding comparison, quantize only at this boundary.

### Adaptive traversal and interaction

Partition the incoming wind-facing cross-section coarsely. Carry finite beams or weighted areas through crossings. Subdivide only affected intersections. For example, four 8 × 8 m children replace one 16 × 16 m beam and together represent 256 m². Count that input once. Check weight at split and recombination, continuity across resolution changes and directional openness. Equal solid fractions can hide different connectivity, including a complete wall.

| Evidence | Candidate action |
|---|---|
| Fully empty | Advance coarsely only with valid direction, proved clearance of the swept footprint and relevant halo, and no pending interaction. |
| Fully solid | End blocked forward motion without descent and resolve boundary influence. |
| Mixed | Refine affected portions to a declared logical limit. Identify any approximation there. Leave unproved connectivity unresolved. |
| Unavailable | Propagate uncertainty to dependent answers. Never assume a route is clear. |

For axis-aligned travel, inspect two 3 × 3 planes centered here and one step forward. Pair the center, four tangent and four diagonal neighbors as open→open, open→blocked, blocked→open, blocked→blocked or unresolved. A clear center can have blocked neighbors. Compare direct probes with two 9-bit occupancy windows (18 bits total) or a 27-bit 3³ mask, each with separate availability evidence. Charge halo acquisition and brick and root crossings. Start with six face routes and continuous velocity. Diagonal observations alone cannot authorize movement through a corner.

At a wall, inspect open tangent neighbors above, below and to either side. Compare simple weights to one bounded forward-clearance probe per candidate along the original direction. Avoid recursive lookahead. A gap may initially carry little flow while a blocked face receives substantial input. Keep route accessibility separate from incoming flow. Test bounded neighbor influence so competing openings and exterior routes can share arrivals. Wide walls may cause stagnation, connected corners may allow wrapping and sealed pockets must terminate.

**Interrupt even a clear path** when redirected contributions can reach it. At a bounded propagation front, pause the center, collect applicable arrivals, reduce in a deterministic order and resolve the outgoing velocity and represented area before continuing. Keep these interactions separate from occupancy. Compare reversed and shuffled input order. After a constriction, compare forward continuation with lateral redistribution into newly open space. Measure jet persistence and recovery toward the local equilibrium.

Use staged comparisons to isolate direct shelter, adaptive forward termination, neighborhood interruption with local redirection, bounded accessibility propagation with coalescence, then expansion and recovery in 4B. Use the direct control and incomplete stages to isolate effects. They need not meet behavioral requirements for a complete downstream candidate. Record failures explicitly. Fewer rays or beams justify added complexity only if total work or latency improves.

### Accounting and stability

Declare the purpose of **each** rule. Accessibility weights rank routes. A normalized split may distribute heuristic influence. Cosmetic smoothing belongs to presentation. A conservative transfer must name its quantity, book equal and opposite amounts on the two sides and pass an independent ledger check. Neither normalized weights nor averaged velocities prove acceleration, mass balance or momentum balance.

For a plane with unit normal `n`, sum `(V · n) × A` over non-overlapping represented **plane** areas for signed volume per second. Account for orientation when mapping beam cross-sections onto that plane. Mass flux also needs density. Track input through refinement, solid termination, redirection, merging, expansion and retirement. Reconcile inlet, outlet, lateral escape, blocked and unresolved contributions, modeled storage changes, losses and amounts removed by caps in consistent units. Keep unknown transport explicit. Measure velocity profiles, signed flux, gap acceleration, lateral spread and recovery distance separately. Exponential decay alone supplies no conservation guarantee.

Before implementation specify source injection and removal, contraction and relaxation rates, distance and iteration limits, branching and total work caps, stop rules and a finite speed ceiling for the **combined** prevailing response and adjustment. Check the resultant after accumulation and again after decoding. Log external input separately from any algorithmic gain or clipping. For a bounded input, require bounded output independent of recirculation count. Verify decay toward the appropriate equilibrium after forcing ends. Never recirculate a merged contribution as fresh external input.

### Principal fixtures and independent expectations

1. **Canonical 7 × 7 wall with central opening.** First isolate the opening in a duct. Then permit escape around all four edges. Send a broad, evenly spaced upstream sheet and deterministic lines aligned with the gap and exterior edges. Track approach, lateral and vertical turning, convergence, exterior bypass, concentrated passage, downstream plume expansion and gradual equalization. Require evidence that redirected arrivals influence the clear center before it exits. Test whether inner paths favor the gap, outer paths favor the edges and intermediate paths divide without hard-coded rings or separate searches per destination.
2. **Existing workshop doorway (4B).** Reuse its geometry, door operation and leeward probes. Compare shelter and recovery on either side under identical inflow. Preserve the direct control even where it lacks the proposed behavior.

Replay open → closed → reopened at fixed simulation ticks in both wall variants in 4A and at the workshop in 4B. Record geometry revisions and wind observations. Preserve the positions and histories of particles already in flight across the edit. Continue them with the newly sampled field. New arrivals must respect the changed barrier immediately. Mark any particle overtaken by new solid geometry separately. Do not reset the plume or count particles already downstream as fresh crossings.

### Three distinct consumers

| Consumer | Scope |
|---|---|
| Passive diagnostic tracers | First experiment. Massless points advected exclusively by sampled wind. No buoyancy, diffusion, turbulence, cosmetic smoothing, dissipation or feedback. |
| Cosmetic presentation smoke | Optional visual pass over replayed results. Soft translucent particles, spatial and temporal interpolation, controlled variation, expansion and fading. No effect on measurements or wind. |
| Persistent environmental smoke | Future field with its own quantity, sources and transport. Independent of particle visibility and camera presence. |

Reuse the [Sandbox.2 particle harness](../tools/Spatial.Viewer/SandboxEnvironment.cs) where applicable. It seeds 320 cyan and 192 amber points (713 and 291), retains previous positions, batches amber samples, counts unresolved results, times sampling, integration and presentation separately and draws oriented MultiMesh instances. Its display toggles gate consumption. [WindAdvection](../src/Spatial.Wind/WindAdvection.cs) wraps positions and has no wall guard. [SandboxReplay](../tools/Spatial.Viewer/SandboxReplay.cs) already toggles the workshop door on an elapsed-time schedule.

Reuse buffers, sample and timing paths, display and door actions. For measurement, advance independently of display, use the fixed tick schedule and track exits instead of wrapping points back into the population. Record identity, release time, path and exit or censoring reason. Before any collision correction, check the proposed swept segment against geometry and log attempted invalid crossings independently of accepted crossings. Flag unavailable segments separately and withhold unproved motion. Check raw face velocities too. A collision guard could otherwise conceal wind through a wall. Keep these additions local to the diagnostic.

Run **raw cell lookup** alongside one common geometry-aware interpolation policy for all candidates. Test raw decoded wind before smoothing. Use identical deterministic releases, fixed seeds, initial positions, integration methods, timesteps, substeps and collision policies across candidates. Match observation times and geometry revisions. Compare each later encoding with the floating-point trajectory replay under the same sampling policy. Show pathlines tracing individual histories, streaklines from continuous release at fixed positions, and instantaneous velocity vectors with optional cell boundaries. Streaklines reveal convergence, recirculation, expansion and changes over time. Save matched captures or deterministic replays. No generic particle framework is needed.

### Invalidation and latency

Separate static preparation from evolving gust transport. Track geometry dependencies of route accessibility separately from accumulated flow. A single edit can invalidate a long downstream path. Compare localized repair with full recomputation, preserve real distant effects and retire obsolete contributions. During a rebuild, flag affected current answers unresolved where validity is lost. Never present a held historical answer as current. Exhausted budgets cannot grant clearance or hide missed deadlines.

**Set acceptable response budgets before implementing.** Specify work per update, maximum age, deadlines in simulated and elapsed time by distance, permitted unresolved duration and what constitutes a changed response or established plume. Compare whole-path evaluation in one update, incremental propagation over updates and time slicing under a work budget as needed. One cell per update over 5 m at 0.25 m takes 20 updates, or 2 s at 10 Hz. Finer detail must not silently change the required responsiveness.

| Clock | Measure separately |
|---|---|
| Field response | Edit to geometry publication, then geometry publication to changed authoritative wind at each probe. Measure removal of invalid airflow after closure and arrival of new airflow after opening. Repeat from disturbance activation, removal and prevailing changes. |
| Processing and publication | Record intentional modeled propagation delay, queued work, computation, result readiness and delay until consumers can acquire it. Measure cosmetic interpolation lag separately. |
| Tracer transport | From geometry publication to the first newly released tracer reaching a downstream probe, and independently to an established plume. Record release lag and actual travel time. Report non-arrivals. |
| Closure | From published closure to cessation of new crossings. Record attempts even if corrected. Distinguish lingering downstream particles from continued leakage. |

Do not charge tracer flight time to the field solver or sum overlapping intervals.

### Evidence and decision

Before running, preregister geometry, release sites and rates, seeds, duration, sample times and planes, denominators, plume threshold, clocks, numerical tolerances and visual defect criteria. Fix these before seeing candidate results. The floating-point reference checks fidelity to the chosen algorithm. Use independent canonical expectations to judge the algorithm itself.

- **Structural gates.** Check raw wind, sealed leakage, corner validity, coverage, bounded work and gain, termination, order independence within tolerance and timely invalidation. Report attempted crossings, actual crossings and unresolved paths separately. Investigate attempts against raw wind and integration error even when collisions prevented leakage.
- **Behavior near obstacles.** Require central influence in the wall experiment. Give priority to particle distributions, centroid shift, spread, downstream plume width, opening throughput and fraction, exterior bypass fraction, transit-time distribution, residence time and directional bias. Track trapped, pending and exited cohorts. Count a first passage once per particle for fractions. Keep repeat passages and signed field flux separate. Supplement distributions with matched trajectory divergence, median and high-percentile displacement error after fixed durations.
- **Visual review.** Look for refinement seams, axis-aligned streaks, angular snapping, flicker, persistent jitter, unexplained acceleration, passage through seals, unexplained permanent trapping, stale flow after edits and smoothing that erases narrow openings. Compare raw and interpolated replays before judging the optional presentation pass.

### Complete costs across experiments

Report absolute CPU and elapsed time for wind, tracer integration and presentation separately and together per update and per simulated second. Include preparation, propagation, geometry queries, branching, neighborhood inspection, redistribution, accumulation, relaxation, invalidation, rebuild, publication, encoding and decoding where applicable, and consumer sampling. Keep inclusive totals distinct from breakdowns.

Count rays and beams created, split, merged, redirected and retired, solid terminations, empty traversals, refinements, interruptions, spatial lookups, neighbor probes, accessibility iterations, observations, visited and recomputed locations and maximum invalidation distance. Report managed allocations, GC and large-object activity where applicable, working and published bytes, peak temporary storage, publication copies and retained historical ownership.

For adaptive storage report actual refined volume fraction, patch count and spatial distribution, payload, metadata, ownership, managed live memory and overhead per patch or block. Compare realistic geometry-driven refinement with illustrative low-refinement cases. Select the least expensive candidate meeting the structural, behavioral, numerical and consumer gates. No reduction in total cost follows from a nominal payload or a smaller path count alone.

## Subsequent representation experiment

Freeze the floating-point propagation output for each replay. Compare **three** publications of the same response at the same time with identical coverage, prevailing input, sampling policy and external disturbances. Use `V = alpha × P + D`, where `P` is independently evaluated prevailing wind, `alpha` is a wind-response multiplier and `D` is a local adjustment in m/s. Multiplication preserves continuous prevailing direction. The multiplier has no established pressure interpretation.

The decomposition is nonunique. Have the reference supply the same unquantized response pair to every encoder. If only a resultant is available, preregister one common decomposition rule first, including zero prevailing wind. Keep independent disturbances distinguishable from prevailing response. Compare against the original resultant. Do not tune the decomposition independently for each format.

| Publication | Candidate rule |
|---|---|
| Floating point | Retain the reference multiplier and three adjustment components at working precision. |
| Three signed bytes + UInt8 multiplier | Predeclare a shared positive component bound `M` in m/s from the permitted adjustment envelope for the workload. Encode each component as nearest integer to `127 × Dᵢ / M`, clipped to −127…127. Reserve −128. Decode as `code × M / 127`. Charge scale metadata. |
| Six direction bits + two reserved bits + UInt16 speed + UInt8 multiplier | Approximate the adjustment by `D = s × normalizedDirection` with a separate scalar speed. |

For both compact records, round `64 × alpha` to the nearest integer and clip to 0…255. Fix nearest-rounding ties, direction tie order, range handling and the declared input envelope in advance. Count every saturation and report its error separately. Include coverage, geometry dependencies, scaling information and access costs for all three. Do not feed decoded values back into propagation.

### Proposed unsigned 32-bit record

| Bits, least significant first | Meaning |
|---|---|
| 0–1 | X adjustment, +X right and −X left |
| 2–3 | Z adjustment, +Z forward and −Z backward |
| 4–5 | Y adjustment, +Y up and −Y down |
| 6–7 | Unassigned flags, write zero pending a concrete use |
| 8–23 | UInt16 adjustment speed, 0.01 m/s per tick, 0–655.35 m/s |
| 24–31 | UInt8 prevailing multiplier code, decoded as `code / 64` |

The field convention above is local to this proposal. Vectors below use ordinary **(X, Y, Z)** order, independent of packing order and viewer orientation. For each axis `00` means absent, `01` positive, `10` negative and `11` invalid. Of 64 six-bit combinations, 27 are valid including stationary adjustment and 37 are reserved. Reject invalid states before lookup. Canonicalize zero speed to zero direction and require zero speed for a stationary adjustment.

For nonzero adjustments, a candidate encoder chooses the unit direction with largest dot product with the input direction and rounds the input magnitude to speed ticks. Normalize a diagonal by the square root of its participating axis count so speed does not grow with that count. Consider a 64-entry table with invalid markers, opposite direction by swapping bits within each pair, popcount of valid direction bits for axis participation and signed neighbor offsets from those pairs. Offsets still require geometry checks. The maximum in-range nearest-rounding error of **0.005 m/s** applies only to scalar speed.

| Multiplier code | 0 | 16 | 32 | 64 | 128 | 192 | 255 |
|---|---|---|---|---|---|---|---|
| Decoded alpha | 0 (fully attenuated) | 0.25 | 0.5 | 1 | 2 | 3 | 3.984375 |

**Worked decodes.** Take `P = (0, 0, 8)` m/s except for the fan. These illustrate the arithmetic without prescribing opening speeds or routing.

| Situation | Alpha code | Adjustment | Speed ticks | Resultant V (m/s) |
|---|---:|---|---:|---|
| Undisturbed outdoors | 64 | none | 0 | (0, 0, 8) |
| Sheltered | 16 | none | 0 | (0, 0, 2) |
| Sealed room without sources | 0 | none | 0 | (0, 0, 0) |
| Narrow opening | 128 | none | 0 | (0, 0, 16) |
| Deflection toward doorway | 32 | +X | 300 | (3, 0, 4) |
| Expanding jet, left flank | 96 | −X | 200 | (−2, 0, 12) |
| Upward disturbance | 64 | +Y | 150 | (0, 1.5, 8) |
| Independent fan, P = (0, 0, 0) | 0 | −Z | 500 | (0, 0, −5) |

The sum can point outside the 26 absolute directions. There is no fixed doubling of angular precision. With zero prevailing wind only the adjustment contributes. Unequal simultaneous lateral and vertical deflections remain difficult. Check the total norm `|alpha × P + D|` against the declared physical or game limit. The multiplier range alone cannot enforce it. If projection to the codebook introduces a forbidden wall-normal component, that result fails the raw field gate even when a corrected tracer would stay outside the wall.

### Coverage, inheritance and fine detail

Keep an analytical prevailing field plus sparse responses. Interpret each location using positive coverage evidence.

| Knowledge | Possible representation |
|---|---|
| Known exposed and unmodified | Inherit prevailing wind without a local record while exposure remains valid. |
| Known modified | Store the applicable response, including independent disturbances. |
| Known sheltered or still | Preserve attenuation or an explicit uniform zero multiplier and zero adjustment for verified calm. |
| Unresolved or unavailable | Report uncertainty. A missing record never proves exposure in an unvisited enclosure. |

Condense uniform responses only when coverage, dependencies and future edit behavior agree. A relaxed response with alpha 1 and zero adjustment may retire only when inheritance is valid. Equality caused by rounding or a momentarily calm prevailing field is insufficient. Preserve optional fine information within normally coarse regions when geometry, disturbances, meaningful gradients or explicit consumer needs warrant it. No particular tree is required.

One candidate 4 × 4 × 4 block has 64 × 4 = 256 payload bytes plus a 64-bit activity mask and a 64-bit dirty mask, **272 nominal bytes** before indexing, ownership, coverage and other overhead. Keep both masks separate from the reserved flags.

### Numerical and behavioral comparisons

Exercise axes, 10°, 22.5° and 45° deflections, full angular sweeps, unequal vertical and lateral components, mirrors, reversals, near-zero and zero prevailing wind, independent fans and disturbances, prevailing rotation and sealed rooms. Test repeated publication and decoding, long-duration drift, saturation frequency and relaxation convergence. Report magnitude, component and angular errors, treating zero-vector angle as undefined. Repeat the response, distribution and visual gates against the floating-point replay.

Compare steady uniform and spatially varied fields at **1 m, 0.5 m and 0.25 m** with physical geometry, duration and release sites fixed. Measure whether interpolation and trajectory sampling across varying cells reduce observable error. Smaller identical cells cannot improve directional quantization in a uniform field.

## Optional optimizations and investigations

These are follow-ups to specific findings. Avoid a full matrix or a commitment to an implementation before the principal comparisons.

### Routing, stability and scale

- Keep small controls for empty space, a solid wall, an exposed edge, an off-center door, a wide–narrow–wide corridor, a sealed room, a concavity, repeated obstacles, one block inserted and removed, and prevailing direction changes. Additional scene candidates include unequal twin gaps, vertical and horizontal slits, barred fences, multiple windows, offset walls, L-shaped passages, a fireplace and chimney, and opposing openings.
- Before accepting any rule that can feed back, stress closed circulation, repeated convergence and splitting, serial narrow passages and feedback paths. Apply long steady forcing, then remove it. Examine gain per cycle and residual flow over time. Reject upward ratcheting, even if a final clamp conceals it.
- If face routes prove insufficient, compare 26 nonzero signed neighbor offsets with continuous velocity and discrete neighbor weights. Require connected clearance for the swept route. Explore diffusion or attenuation of accessibility, reusable directional geometry and backward evidence from outlets. Allow backward flow influence only with a physical rationale and termination bounds. Vary distance, area, onward clearance, alignment and resistance independently. The nearest exit need not carry most of the flow.
- Test distance-based recovery of deviations from prevailing wind through verified open regions. Specify retirement thresholds and errors. Increase unrelated empty volume at fixed geometry, then surface complexity at fixed size. Compare local and downstream work after a single edit before inferring surface scaling or locality.
- Consider contiguous or pooled patches only if actual ownership overhead warrants it. Preserve immutable reads and prevent reuse while historical observations still reference storage.

### Upstream anticipation and conflicting routes

The [4A amendment](Sandbox.4A-plan.md#a3-u-isolated-lookahead) isolates directional blending from moving a diminishing share of each remaining offer into a neighboring stream before obstruction. Keep upstream anticipation, lateral accessibility and downstream expansion or recovery distances independent. At finer resolutions distinguish physical reach from the computational step cap. [Observed results](Sandbox.4A.md#turning-and-upstream-anticipation) show the two-cell variants tying on sharp turns but differing on travel time. Both retain the coarse cancellations.

Later, test whether longer routes can use spare capacity when the nearest opening saturates. Compare distance, available cross-section, remaining capacity and concentration with bounded deterministic allocation and independent accounting. Opposing contributions can yield a stationary coarse vector. Where interpolation leaves incompatible routes unresolved, consider directional conflict as a trigger for subcell refinement. Keep the signed and packed publication comparison in 4C.

### Sandbox.4B-R — Isolated structural replication

[4B-R](Sandbox.4B-R.md) completed the initial single-branch experiment below. The [lab](Refinement-QuickStart.md) uses Compact observations and keeps beam policy independent of storage. Localized detail favored binary subdivision. Broad mixed geometry remains inconclusive. Reuse the coverage oracle and structural counters. Environmental recombination additionally requires equal flow, state and compatible downstream evidence. Keep barrier-aware sampling, active exchange, incremental reconstruction and condensed publication deferred.

<a id="sandbox4b-s--procedural-obstacle-and-resolution-scaling-deferred"></a>

### Sandbox.4B-S — Procedural obstacle and resolution scaling

The [frozen plan](Sandbox.4B-S-plan.md), [report](Sandbox.4B-S.md), [data](evidence/sandbox.4b-s/) and [interactive lab](Scaling-QuickStart.md) cover the first bounded comparison. The following research questions remain useful for replication. The 2 km forest result separates structural termination, continued environmental work on a narrow front and dense field ownership. E recovered after 16 clear metres with external restoration enabled. The direct uniform control stayed competitive. No default change follows. Keep one-sided interpolation experimental given the blocked steps. The next bounded study tested exchange and anticipation masks against both controls.

#### Scalar work and recovery distance

[4B-F plan](Sandbox.4B-F-plan.md) · [Results](Sandbox.4B-F.md) · [Lab](Scaling-QuickStart.md#scalar-recovery-lab)

Keep exact filters independent of wake tuning. Exchange requires both open endpoints and at least one live expiry, including an inactive owner beside an active neighbor. Anticipation can use row words to exclude occluded projections before routing. Preserve deterministic ordering, equal-edge accounting, incoming expiry and the original dense control. Neither mechanism removes the transverse size bound or the cost of writing a dense observation.

Three metres is a candidate for exposed walls and obstacles. Two metres erased the second-plane wake. Supplied recovery increases gross background adjustments and can increase immediate resplits. In a restricted open duct short exchange left too much stagnant air. Preserve 16 m as the comparator. Investigate independent exchange lifetime and geometry-dependent restoration only with separate authorization, explicit external accounting and sealed controls. Keep scalar data layout, SIMD and parallel work deferred as recorded in the [research roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md).

#### Recovery, expiry and reuse

[4B-F2 plan](Sandbox.4B-F2-plan.md) · [Results](Sandbox.4B-F2.md) · [Window controls](Scaling-QuickStart.md#f2-window-filters)

Preserve live lanes even without exchange, include both pair endpoints and carry changes into the next influence mask. Remove prior scratch contributions explicitly. Keep shadow coverage, the final reset and deterministic row order. Adaptive and direct implementations share these opportunities. Investigate whether known geometric halos justify deferring a merge separately from any change in recovery behavior.

The [Persistent Wind Propagation Graph proposal](PERSISTENT_WIND_PROPAGATION_GRAPH.md) compares reconstruction, cached geometry, normalized directional responses and persistent passages. The [G0 lab](WindWeb-QuickStart.md) demonstrates exact fixed observations. On original E16 the graph used more than twice the memory of simple blocks and was slower to sample. G1 measured changing global strength against independent reconstruction. Scalar reuse succeeded on the tested +X weather schedule. The absolute exchange cutoff affects expiry before restoration and caused material E16 errors on other inlets. Keep direct block construction independent of scalar reuse. Require evidence that a graph earns its construction and dependency costs. Incremental invalidation, direction changes, gust histories and stream jumping are deferred. Keep SIMD, parallel propagation, packing and condensed publication independent.

[G1A](Sandbox.4B-G1A.md) freezes strength-independent structure at unit input. Keep the supplied-strength control. Sharing expiry across fed faces can change E16 shelter even when matched tracer sheets agree. [Environmental weather research](ENVIRONMENTAL_WEATHER_RESEARCH.md) extends the future questions to overlapping regions, weather fronts, storms and biome transitions. Test local cache selection against independent spatially varying calculations.

[G2](Sandbox.4B-G2.md) introduced an independent oblique projected-face experiment. Continuous sine-weighted response sampling preserves empty wind. Local errors persist at openings and obstacles. Keep geometric controls, bounded velocity and transport accounting separate. Do not use visual continuity as evidence of directional fidelity.

**Structural baseline from 4B-R.** Separate pure structural replication from redirection, exchange and recovery. Start with a single coarse beam crossing homogeneous space unsplit. Enter a mixed 4 × 4 × 4 block, retire the parent and create up to sixteen cardinal cross-sectional children. Refine only one affected branch at each subsequent depth. With complete sixteen-way replacements, no termination and no merging, expect 1 + 15r active beams after r operations. Track retired parents, new children, unchanged pass-throughs, terminations, represented area, additional branches and reverse merges. Remove obstacles deepest first and verify when unnecessary detail retires. Compare with the current binary split along each transverse axis under matched geometry and physical resolution.

For a 4³ block the union of incoming boundary cells contains 16 for cardinal entry, 28 for two axes and 37 for three axes, by inclusion and exclusion of shared edges and the corner. Keep unique entry cells, physical faces, projected area and generated footprints separate. Do not assume equal projected weights. Horizontal cardinal and diagonal inputs are the eventual primary cases. Vertical movement remains relevant to redirected flow. This preserves a proposed diagnostic, with no diagonal implementation in 4B-D.

Use the [4B post comparison](Sandbox.4B.md) as a small control. The measured subset is frozen. Further work needs authorization. Preregister separate axes of variation so a larger inlet, finer resolution or a denser obstacle pattern cannot masquerade as a change in route efficiency.

| Family | Independent changes and comparisons |
|---|---|
| Parallel posts | Vary count, width, gap, depth, height, incoming beam granularity and minimum local detail. Measure retained coarse travel as well as openings and exterior escape. |
| Checkerboard of cubes and gaps | Vary pattern dimensions, cube size, physical wall dimensions, number of openings, occupied fraction and extrusion depth. In particular hold physical wall size and open fraction fixed while increasing pattern frequency. Look for simultaneous route competition, cancellation, stagnation and subdivision pressure. |
| Repeated obstacle grids | Compare aligned and staggered rows, starting with 3 × 2, 3 × 3 and 4 × 4, then larger configurable arrangements. |
| Channels and canyons | Extrude the same post entrances into longer passages. Separate entrance complexity from traversal length. |
| Repeated splitting and recombination | Separate successive rows by clear reaches of varying length. Track initial, peak and residual beam counts and represented area after every row to distinguish recovery from cumulative fragmentation. |

Repeat fixed physical geometry at different resolutions with comparable physical upstream, lateral and downstream distances. Report computational step caps separately. Compare trajectory continuity, opening flux, cancellation volume, time or distance to equalization, geometric response, memory and complete work per simulated second. Include exact coalescence and forced-fine controls. Preserve equivalent exposure and record externally supplied and removed transport. Only a measured trade-off could justify tolerant merging or an adaptive publication experiment. Keep 4C representation choices independent.

#### Deterministic large-world forest experiment

The [4B-S results](Sandbox.4B-S.md) address a bounded subset. Can adaptive wind travel through thousands of successive obstacles at bounded practical cost while preserving believable local shelter, opening flow and recovery? The [4B-R repeated-obstacle control](Sandbox.4B-R-repeat.md) isolates structural ownership. Environmental propagation requires its own measurements.

Use deterministic seeds, stable tree identities and reproducible edit logs. Save generator parameters, occupied coverage and actual intersected obstacle counts. Grow nested prefixes so extending the forest preserves the existing geometry. Compare independent changes to the following dimensions.

| Dimension | Controlled comparison |
|---|---|
| Width | Vary transverse span at fixed height, depth and density. Record inlet population. |
| Height | Vary vertical span at fixed width and forest depth. Preserve canopy elevations. |
| Traversal depth | Fix the cross-section, direction, resolution and incoming footprints while increasing the number of successive rows through thousands of obstacles. Include matched empty distances. |
| Population and density | Sweep count within fixed bounds, then scale bounds at fixed density. Record overlap separately. |
| Geometry complexity | Change trunks, branching and canopy detail separately with matched placement and measured projected blockage. |
| Distribution | Compare aligned, staggered, seeded random and clustered arrangements at matched population. |
| Minimum granularity | Hold physical geometry and interaction distances fixed. Record finest representable cross-section and lost detail. |
| Forest and clearings | Alternate stands and clear gaps. Vary gap length and number of transitions independently. |
| Established forest edits | Add, remove and restore individual trees and canopy patches after a stable baseline. Check current and retained observations. |

Include adverse offsets that repeatedly expose fresh fine edges, alternating thin gaps and persistent occlusion. Record active and peak populations at every row and clearing, total generated beams and visits, splits, merges, terminations, remaining fragmentation, geometry calls and memory high water. Distinguish a stable plateau, continued growth, saturation at finest resolution and actual recovery. A drop caused by termination does not prove merging. Compare against the fixed inlet and record transmitted, lost and unresolved coverage.

Before large runs, preregister numeric limits for memory, active and generated beams, elapsed time and work per update. Estimate worst-case storage before allocation and stop with an explicit incomplete result at the limit. Use bounded pilots and avoid impractical dense volumes. Where needed, measure streaming structural traversal separately from dense field construction and immutable publication. Report structural-only reach separately from the largest complete environmental run.

Measure total wall and CPU cost, peak and retained memory, occupancy work, redistribution, beam management and publication independently, identifying nested timings. Pair costs with local wake, shelter, opening and recovery measurements against feasible fine controls. Keep regional vegetation density, directional permeability, coarse forest attenuation, geometry-aware aggregate response, consumer-driven exceptional refinement, runtime active-beam budgets, bounded working sets and graceful approximation under resource pressure as future investigations. Safety stops in the experiment confer no approximation policy.

### Particle-count sensitivity

After fixing the wind field, compare **128, 512, 2,048 and 8,192** diagnostic points, optionally **32,768** as a denser sampling reference. Use nested deterministic releases with matched spatial and temporal coverage. Declare whether counts denote total releases or concurrent points and log both, plus actual particle steps. Hold duration, cameras and field updates fixed. Compare processing cost, opening concentration, downstream distributions, measurement stability and visual quality together. Normalize fractions by release cohort.

Test three independent hypotheses. Beam coalescence may reduce propagation work. Natural focusing may preserve useful opening detail with fewer released particles. A lower population may reduce end-to-end particle cost. Check the exterior and plume tails for lost coverage. Evidence for one hypothesis cannot establish the others.

### Relaxation and remaining encoding decisions

For `0 < k ≤ 1`, one candidate floating-point rule for recovery toward undisturbed exposure is `alpha += (1 - alpha) × k`. Repeatedly rounding back to integer codes can stall below half a tick. For example, from code 63 toward 64 at k = 0.1, rounding 63.1 gives 63 again. Preserve higher-precision working state in the reference.

Only if persistent working storage matters, compare this integer alternative for a fixed target and positive relaxation coefficient.

```text
difference = target - current
if difference != 0 and relaxation > 0:
    change = max(1, round(abs(difference) * relaxation))
    current += sign(difference) * min(change, abs(difference))
```

Each active step closes a nonzero integer gap by at least one tick and at most the remaining distance. For unmodified exposed air the multiplier target is 64 and adjustment magnitude target is zero. Use the geometry-dependent equilibrium elsewhere, including a zero multiplier for sealed calm. Test convergence, overshoot, oscillation, retirement time, divergence from floating-point decay and visible steps near equilibrium. Compare any storage savings against the error in response time.

Keep these decisions open until evidence from the three publications warrants another comparison.

- Should adjustment magnitude be absolute or relative to prevailing speed, especially with independent fans? Should direction use world axes or a prevailing-aligned frame, and what happens at calm or reversal?
- Does prevailing rotation require full routing invalidation? Can small speed changes reuse geometry responses without retaining stale contributions?
- Is UInt16 speed precision justified? Does a separate influence scalar serve a demonstrated consumer operation?

## Neighboring airflow influence and induced movement

**Future airflow experiment only.** A door-to-window stream might draw nearby connected air toward its path and then carry it along. Test this as an independently observable velocity or face-rate change without requiring smoke. [6D W3](Sandbox.6D.md) instead added local exchange to smoke. Induced airflow could affect extraction, redistribution of accumulated layers, heat, suspended particles, humidity and other carried material. It has no demonstrated benefit here.

Start from an immutable set of established streams. Resolve inherited prevailing values before classifying motion. Lack of an explicit record, a verified calm volume, inherited motion and unavailable coverage require different handling. Only known, accessible, weakly moving neighbors qualify initially. Protect existing significant directed flow. Accumulate proposals from the original state in deterministic order, bound total speed and induced fraction, and check for amplification across updates. Require an actual open route for a second hop. Specify decay and invalidate on reversal, obstruction or geometry revision.

Compare unchanged wind, immediate neighbors, up to two cells with distance decay, weighting by stream speed or velocity difference, and protected existing flow versus weighted blending. Include a compatible balanced-flow reference. Exercise direct access and blocked access, competing, opposing and colliding streams, shared neighbors, true stillness, unavailable input and reversed enumeration. Verify order independence, boundedness and absence of self-amplification. Measure induced transverse and downstream motion separately.

Inward attraction can create artificial convergence. Track signed carrier divergence, volume balance, supply and replacement routes, wall leakage, constant concentration and transported ledgers. Reject a conservative carrier claim when any fails. Replay [6C](Sandbox.6C.md) and [6D](Sandbox.6D.md) lower draft, one-cell gap, direct interception and emitter-first cases. Compare actual mass exported, new capture, old inventory and visual motion separately. A convincing particle animation alone cannot validate extraction. See the [roadmap](../PROJECT_MEMORY/FUTURE_RESEARCH.md#immediate-sequence).

## Future environmental integration

The [provisional sequence](../PROJECT_MEMORY/FUTURE_RESEARCH.md#environmental-research-sequence) places thermal advection after wind representation, followed by persistent environmental smoke and an integrated workshop demonstration. Reuse release fixtures, paths and probes where useful. Passive tracers can reveal transport routes. Conservative advection of energy or smoke quantity needs its own field-level accounting for interface transfers, sources, sinks, boundaries and stored totals.

**Persistent smoke** could own quantity or density, source identities and emission rates, wind-driven transport, temperature-dependent buoyancy, obstruction, accumulation, ventilation and dissipation. Give it independent resolution, cadence and published sampling. It should evolve without a camera or visible particles. Visibility and lighting, NPC perception, breathing and air quality, contamination and visual smoke may consume it. Scale cosmetic particles independently with the camera.

**Workshop demonstration.** A fireplace emits heat and smoke. Heated smoke rises, meets walls and ceilings and escapes through an open chimney. Blocking the chimney should cause accumulation. Opening a door or window changes ventilation and exterior wind influences the escaping plume. Extinguishing the fire ends new emissions while existing heat and smoke persist. Seek these outcomes through field interactions without scripted exceptions for particular openings or fires.

Rising heated smoke requires a buoyancy mechanism. Predicting draft and compensating inflow may require pressure response or another validated ventilation model. Quantitative accumulation and clearance require conservative transport with explicit losses. The proposed wind multiplier, diagnostic particles and thermal conduction results establish none of these mechanisms.

## Balanced transport as a separate consumer requirement

[Sandbox.5A](Sandbox.5A.md#projection-and-strength-reuse-clarification) reused projected unit flux for strength-only changes with adjustable reservoir rates. The declared face set and boundary conditions matter. The [fluid methods proposal](ENVIRONMENTAL_FLUID_METHODS.md#directional-composition-hypothesis) records a future comparison of compatible global blends against spatial weighting and clamping. No new wind algorithm is implied.

## Deferred directional scheduling

[G2](Sandbox.4B-G2.md) E16 D4 lazy rebuilding used 145 solves versus 488 eager. The maximum observed 16.39 ms lazy wait involved **two immediately required calculations**. Preparing only inactive headings opportunistically cannot remove that edit-time wait. [Thermal coupling](Sandbox.5A.md) also shows that wind availability and usable face transport have separate costs.

Keep synchronous lazy acquisition as the control. After a geometry publication invalidate affected headings, discard incompatible in-progress work and rebuild the required one or two first. Optionally coalesce already pending edits within the promised availability window. Use a reserved budget over later ticks for other invalid headings, prioritizing predicted weather demand. Defer speculation during repeated invalidation or rapid construction. Independently test suspending and resuming even one preparation at bounded spatial work units. Compare maximum uninterrupted cost, total CPU, wasted work, observation wait and memory against ordinary on-demand rebuilding.

Before testing, specify availability of the current observation, maximum staleness, newly placed solid treatment, invalidated regions, cancellation and restart, reserve budgets and the gate for beating lazy preparation. Defer until an integrated consumer demonstrates a material scheduling constraint. Projection latency alone does not establish a directional scheduling benefit.

## Displacement at geometry changes

The G1A tracer engulfed by a closing door needs a consumer policy. Keep 3B thermal replacement imports and exports. Atmospheric air may require displacement or reservoir exchange. Smoke and suspended material may require conservative relocation, trapping or explicit losses. Water needs its own volume and capacity rules. Cosmetic particles may retire or respawn. Specify and audit each independently. [Sandbox.6](../PROJECT_MEMORY/FUTURE_RESEARCH.md#immediate-sequence) remains a separate field experiment.
