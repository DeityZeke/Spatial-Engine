# Sandbox.4A — Adaptive downstream wind experimental plan

**Approved with amendments following review of `4e0f28c`.** Starting on clean main at `6444605d6afbffabd2cd273f0000214d6c77808c`. [Sandbox.3C](Sandbox.3C.md) is accepted at `26f8c70` with its numerical limitations. This plan narrows the [research proposal](ADAPTIVE_DOWNSTREAM_WIND.md) to a static floating-point response rebuilt on change. The amendment commit freezes the design before implementation and measurement. Only 4A is authorized.

Can local interactions redirect wind credibly, and does working coarsely away from obstacles pay for itself? For a lightweight persistent game world, require structural correctness first, believable behavior second, then complete cost and consumer-appropriate precision. A bounded jet that continues unchanged is a useful intermediate result. Assess its formation here and its expansion in 4B.

## Existing boundaries

| Inspected capability | Use in 4A |
|---|---|
| [OccupancyWorld](../src/Spatial.Core/OccupancyWorld.cs) and [OccupancyView](../src/Spatial.Core/OccupancyView.cs) | Compact, staged cells, published immutable views, `Classify` on aligned cells and `GetCell` for fine evidence. Use `StageRegion` at depth MaxDepth−2 for an unavailable brick. Compare publication identity with `SharesPublicationWith`. |
| [ActiveLocalFlow](../src/Spatial.Flow/ActiveLocalFlow.cs) and [ActiveFlowObservation](../src/Spatial.Flow/ActiveFlowObservation.cs) | Acquire a uniform authored field without local sources. Keep its identity and simulation time. Existing [ordered accumulation](AHFF.3A.md) and [cadence evidence](AHFF.3A-E.md) motivate deterministic reductions and explicit freshness. |
| [ResponsiveFlow](../src/Spatial.Flow/ResponsiveFlow.cs) | A0 uses the actual [Sandbox.2](Sandbox.2.md) sampler. Preserve the independent [R2.4](R2.4.md) [shelter path](../src/Spatial.Wind/WindShelter.cs). Neither supplies downstream redistribution. |
| [SandboxEnvironment](../tools/Spatial.Viewer/SandboxEnvironment.cs), [SandboxReplay](../tools/Spatial.Viewer/SandboxReplay.cs), [WindAdvection](../src/Spatial.Wind/WindAdvection.cs) | Reuse batched reads, position buffers, phase timers, MultiMesh drawing and replay actions. Existing 320 cyan and 192 amber points use different fields, wrap and advance when displayed. Their movement lacks wall checks. Use one independent diagnostic cohort with recorded sweeps and tick-based edits. |

Only the bounded downstream preparer, immutable response, diagnostic movement checks and two simple views are missing. Keep these local to the wind experiment and its consumer. One writer and a single acquired observation suffice. No changes to Core, existing providers or their publication contracts. No global revisions, registry, dependency graph, ECS, general particle or propagation framework, new backend or general multilevel storage.

## Reference algorithm

### Coordinates and switches

Use a common `DomainLattice(6,6,6,6)`, 1 m half-open cells, Y up. Default travel e = +Z with lateral X,Y. Also support −Z and ±X by signed permutation of the entire fixture, faces and velocities. Index planes k in increasing travel order. Use uniform P = Ue, U = 1 m/s unless specified. Calm yields known zero in proved air. Reject unsupported varying, oblique, nonfinite or forced inputs before preparation. Do not infer uniformity from one sample. Require the fixture's explicit uniform source contract.

| Stage | Only change from previous comparison |
|---|---|
| A0 | Direct continuous upstream binary shelter, 8 m, 0.25 horizontal hit factor, 16,384 work. Unresolved retains velocity and flag. Record limitations separately. |
| A1 | Launch forward beams. Terminate at blocks, no side transfers (R = 0). |
| A2 | Inspect neighbors, interrupt clear lanes and allow one tangent step (R = 1). |
| A3 | Propagate accessibility up to R = 6 face steps. Split among shortest routes, accumulate and coalesce. |

A1–A3 share the same front, capacity rule, field and sampling code. A0 is a control for shelter only. Use its original continuous sampling in the replay and sample cell centers for plane comparisons. A1 and A2 isolate mechanism contributions. Full behavioral and efficiency decisions concern A3.

### Geometry and beams

Preclassify only the solve box. Cover it with aligned 8³ cells, subdividing partial boundary cells until contained or disjoint. Skip proved empty cubes. Mark full cubes solid. Descend mixed or inconclusive cubes to 1 m using point evidence at leaves. Build sparse per-plane masks for nonempty tiles. A missing tile means clear only after complete proof. For each interaction read the 3 × 3 masks by indexing these proved tiles on the current and next planes. Stop on any unavailable leaf or exhausted proof budget and invalidate the whole bounded answer as unresolved. This conservative first policy avoids routing through unknown neighbors.

Tile the inlet with aligned squares of side 8, 4, 2 or 1 m, largest fitting first by recursive quartering. For each open square of area A start one beam with normal density U and offer q = UA in m³/s. Reject blocked inlet area once. Keep disjoint footprints, k, uniform normal density, represented input share and resolution state. Carry a direct-input flag initially true, clearing it on receipt of any positive tangent transfer, attenuation or loss of direct supply. A zero-density air lane remains eligible to receive a transfer. Solid cells never become senders. Track inlet provenance separately in correctness runs.

For each pair of planes, form a fine interaction set from current and forward solids and their one-cell transverse halo, clipped to the box. Any legal tangent sender faces a block. Any recipient is a sender or its immediate neighbor. This proves that a clear lane outside the set cannot receive a transfer on this front. Split every touching beam down to unit cells **within the set**, replacing its parent, prorating q and input share by area. In that set acquire paired 3 × 3 occupancy windows (18 bits plus availability), including diagonals for inspection only. Outside edges are closed to side motion. Only four tangent faces permit transfer.

Outside the set, advance uniform squares intact. When the next several planes contain no interactions, write the constant response across the gap in one span per beam, stopping before the next affected front. Never skip a possible receiver. Both adaptive and fine controls can skip the same empty axial intervals. Charge all classification, mask construction and field writes.

### One front

For current air cell i, define d(i) = 0 when the next cell is air or the forward outlet. Otherwise initialize ∞. Use synchronous rounds on current-air face neighbors N(i), holding seeds at zero.

```text
d[r+1,i] = min(d[r,i], 1 + min(d[r,j] for j in N(i)))     # empty minimum = infinity
L(i) = { j in N(i) with d[j] = d[i] - 1 }                 # finite positive d only
w(i,j) = 1 / count(L(i)) for j in L(i), zero otherwise
```

Use the clipped fine set for the rounds. A blocked sender's complete air neighborhood is inside it. A free forward lane is a terminal seed even if it has no incoming beam. Equal shortest splits deliberately avoid a preferred axis or a list of destinations. A longer but less congested route can lose.

```text
for each front k in travel order:
    freeze the incoming partition and current/forward evidence
    split affected squares and compute d through R rounds
    initialize each current-air accumulator b[i] with its incoming q exactly once
    reject incoming q at infinite d and publish calm there
    for h = R down to 1:
        for each i at d = h:
            reduce all arrivals into b[i]
            send b[i] * w(i,j) once to each j in L(i)
            publish the tangent velocity below and consume b[i]
    for each seed i, including the artificially interrupted clear lanes:
        reduce all arrivals, passed = min(b[i], 4*U*A[i])
        reject b[i] - passed, publish e * passed/A[i], send passed once to k+1
    carry unaffected offers unchanged and write zero into unfilled air behind solids
    form next partition from passed offers, then optionally merge compatible siblings
```

Here seeds in the loop mean fine seeds only. Next-plane solid cells receive nothing. On the final plane, pass to the outlet ledger. Current solids have no wind sample. A zero offer behind a wall can later be modified by a new arrival. No spontaneous prevailing fill.

For a finite positive d publish the heuristic tangent vector

```text
V[i] = min(b[i]/A[i], 4U) * sum_j w(i,j) * unit(i to j)
```

Use the full offer for routing. The tangent velocity cap limits the displayed and sampled resultant, without deleting routed weight. Log the vector reduction from opposing directions and from limiting separately. Opposite choices can produce a still point even when two positive route shares exist. This is a falsifiable weakness of publishing one vector. There is no forward component at a blocked face. Unit directions and convex weights bound the norm by 4U.

Use binary64 throughout preparation. Gather own input first, then predecessor slots in fixed world −X,+X,−Y,+Y,−Z,+Z order ignoring the longitudinal pair. Use fixed lexicographic spatial order for ledger totals. Test reversed and seeded shuffled scheduling within each barrier. Each sender has ≤4 children and d strictly decreases. No arrival becomes a fresh source. Mandatory same-cell accumulation resolves the speed cap once. Separately, coalesce four aligned sibling squares bottom-up to side ≤8 only for identical forward density (bitwise), plane, direction, direct-input flag and coverage, no pending arrivals and fully open footprints. Sum shares, preserve area and density. Resplit uniformly when needed. Keep this spatial merge switch independent of mandatory accumulation.

With N unit cells, at most N unit front visits, RN relaxation updates and 4N directed sends are needed, plus bounded tiling, reductions and output. Limit to 64 × 32 × 64 cells in the canonical local frame, ≤2²⁰ geometry requests, 16,384 work per classification, ≤2²² beam visits including splits and merge checks. Count every limit hit. Fail boundedly as unresolved without publishing partial results. No retry loop, recursive route search or reverse feedback.

### Publication and edits

Publish a dense X-fastest array of Float32 vectors and states on a private completed buffer. Use known exposed for proved unchanged direct input, modified for routed or attenuated wind, known still for zero in resolved air, separate solid and unresolved states. Preserve direct versus redirected provenance through splits and merges, even at equal speed. Round once and check finiteness and norm. Retain geometry, flow observation, bounds and input parameters. Discard masks, route weights, front buffers and diagnostic ledgers from the sampling path.

A caller acquires one view and asks for velocity and state at a position or batch. No traversal handles or freshness reconciliation in the caller. Outside returns unresolved. Reuse only for identical acquisitions and parameters. On any changed geometry publication or prevailing input, invalidate the current binding immediately and rebuild the **whole box**. Publish by one reference replacement if inputs still match. Retained old views reproduce their original samples. Compare held and current reads across edits, unchanged binds, equal revision numbers from different owners and interrupted batches.

A new direction changes both sweep and accessible routes. A later world-axis adjustment can become obsolete even if independently decoding a new P is cheap. Rebuild for speed changes too. Test reuse separately in 4C. Never assume a packed coefficient is a routing proof.

## Worked front and transport

Hand calculation for Fixture A at k = 7, U = 1, before any redirection. Coordinates below are transverse cell indices relative to the hole. Each current cell contributes 1 m² and 1 m³/s. In free air the row y = 0 has final distances

```text
x    −4 −3 −2 −1  0  1  2  3  4
d     0  1  2  1  0  1  2  1  0
```

The center has a clear ray. Its forward continuation waits until both descending rounds finish. The following are A3 offers in m³/s, with identical rotations and reflections.

| Lane | Local decision and resulting offer |
|---|---|
| Intermediate (2,0) | d = 2. Split 0.5 left toward (1,0) and 0.5 right toward (3,0). The opposing tangent velocities cancel. |
| Diagonal (1,1) | d = 2. Split 0.5 horizontally to (0,1) and 0.5 vertically to (1,0). The diagonal itself is never a route edge. |
| Adjacent (1,0) | d = 1. Own 1 + 0.5 from (2,0) + 0.5 each from (1,±1) = 2.5 toward the center. |
| Outer edge (3,0) | d = 1. Own 1 + 0.5 from (2,0) = 1.5 toward (4,0). At (3,3) both upper and right exterior routes compete. |
| Exterior (4,0) | d = 0. Own 1 + 1.5 = 2.5 forward. |
| Center (0,0) | d = 0. Own 1 + four arrivals of 2.5 = 11. Pass 4, reject 7. A1 passes 1. A2 offers 5 and passes 4. Record pre-cap offers so saturation cannot conceal the A2/A3 difference. |

Of the 49 wall-aligned inputs, 38 take exterior routes and 4 pass the hole. The 72 exterior inputs in the 11 × 11 fixture also pass. No exterior seed exceeds capacity. Expected outlet total is 114 of 121. In the duct the farthest corner is six face steps from the sole seed. All 49 offer to it. At 1 m², transmitting everything would require 49 m/s. Pass 4 at 4 m/s and **reject 45**. Explicit rejection keeps this model finite and auditable without inventing pressure or upstream feedback. A completely closed duct rejects 49.

**Ledger.** Track input footprint and routed provenance separately from receiving face area. A split partitions the original share by w. At a seed with positive total b, credit each arrival the same accepted fraction `passed/b` and reject its complement. Track labels by linear replay in correctness checks, including later losses. Each front satisfies incoming = passed + rejected + unresolved. For the full box count prescribed inlet offers once, accepted input as the portion reaching the outlet, and all losses once at their terminal event. In a failed whole solve classify the entire input unresolved and discard partial tallies. Redirects, merges and tangent clipping are diagnostics, never additions to the inlet. Do not equate input share with occupied face area.

**Independent field check.** Integrate the sampled raw publication on the inlet, immediately before, through and after each obstacle, at the outlet and through each sealed face. Use `Q = Σ A (V · n)` in m³/s, normal in travel direction for cross-sections. Report both one-sided plane sums and their difference. For a shared face with normal n from L to R also compute signed upwind flux `A [max(0,V_L · n) + min(0,V_R · n)]` with no supply from solid. Inspect the raw fluid-side component toward solid before any correction, including both signs of wall orientation. Bound leakage face by face to prevent cancellation. Compare opening and outlet integrals to passed offers. Report prescribed versus sampled inlet and interior residuals, including rejected flow. The lateral vector field need not carry the route shares. No mass, momentum or incompressibility claim follows. Tracers follow this field, never a ledger branch or a weight lottery.

## Fixed fixtures

All ranges of indices below are inclusive. Boundaries are closed laterally, with an open inlet and outlet. All unlisted cells start known empty.

- **A, wall.** z = 0…16, wall at z = 8, x,y = −3…3 except (0,0). Use transverse −3…3 for the duct and −5…5 for free escape. Run open (remove wall), aperture and sealed aperture in both. A sealed freestanding wall still permits bypass. In separate open-box checks use a sealed 3³ shell centered at (0,0,8), an unavailable 4³ brick starting at (0,0,4), a zero-budget root proof and the corner check in C.
- **B, sparse.** x,z = 0…63, y = 0…31. Three one-cell screens given as (z, x range, y range, hole) are (12, 6…12, 5…11, (9,8)), (32, 28…36, 13…19, (32,16)) and (51, 48…54, 20…26, (51,23)). Alternate closing and opening the middle hole, starting open. Leave intervening spans empty.
- **C, generalization.** In free A shift the hole to (1,0), reflect to (−1,0), then test both together. Rotate the shifted fixture by 90° about Y with its wind and reverse the longitudinal axis with inflow. Include mirrored releases. Toggle the central hole in both A variants during a plume. Repeat the static solve with U = 0, 0.5 and 2, no added sources. For the corner check use a 2 × 2 duct (x,y = 0…1). At z = 7 close (1,0) and (0,1), at z = 8 leave only (1,1) open. No route may link (0,0,7) diagonally to (1,1,7). Also sweep a test segment between their centers.
- **D, structural only.** (i) Increase the enclosing lattice root side from 64 to 512 to 4,096 m using depth and all three root exponents equal to 6, 9 and 12 respectively. Keep the 1 m grid, B solve, origin and occupied cells fixed. Report the hierarchy depth change alongside unused extent. (ii) At B size retain the first one, first two and all three screens. (iii) With all screens fixed, close just the first, middle or last hole from identical starting views. Compare actual recomputation against the changed field footprint. Record input area, classified volume, surface faces, interaction cells, propagation spans, split and merge counts and furthest changed plane. These controls cannot independently identify every scaling exponent.

Run A0–A3 on A for structural and behavioral comparisons. Use A3 for B–D and all stress checks. For A and B compare adaptive and forced-fine A3, with and without spatial merges where applicable. In B check every distinct edit state and reuse the same observation schedule across labels. Check against an independent 1 m occupancy scan. No destinations, width, ring number or fixture coordinates enter the solver.

## Tracer protocol

Use 512 total deterministic releases per A replay at z = 5.5 m. Place four sheets of 49 centered points over the wall footprint at t = 0, 4, 8, 12 s. Add four fixed emitters at transverse indices (0,0), (1,0), (0,1), (4,0) in free A or (3,0) for the last in the duct. Release one from each every 0.2 s from 0 through 15.6 s (316 points). Together these mark central, horizontal, vertical and edge lines. Keep sheets and continuous streaklines separately labeled. At shared timestamps apply edits first, emit second, then advance. Transform positions with the fixture. No random jitter.

Massless points use only sampled velocity. Run fixed forward Euler, 12 substeps per 100 ms environmental tick (1/120 s), independent of display. Split proposed segments at grid faces for a swept supercover check, testing all touched side cells at simultaneous crossings. Record the original segment, time, sampled state and attempted violation **before** correction. Hold the entire step if blocked or unresolved. Record accepted crossings separately. Use half-open ownership with direction-aware crossing tests at exact faces. Stop on box exit without wrap. Count particles engulfed by a new solid separately and retire those only. Preserve all other histories. No buoyancy, diffusion, turbulence, dissipation or smoothing in diagnostics.

Use raw lookup for primary gates. Separately replay cell-centered trilinear interpolation on A, falling back to raw when any nonzero-weight stencil cell is outside, solid or unresolved. Never smooth across a wall. Save positions every 0.1 s to 32 s, first passages at z = 8, downstream probes at z = 10 and 14, and entry/exit times. Compare population maps, centroid, transverse RMS spread, signed bias, downstream width, transit and residence p50/p95 and matched path differences. Keep non-arrivals visible.

Use the same tracks for (1) fixed-emitter diagnostic streaklines and (2) translucent smoke-style marks with age-based opacity only. Freeze identical camera and scale across cases. Save raw traces and matched front and side captures at 7.9, 8.1, 11.9, 12.1, 16 and 24 s. Flag seams, axis streaks, snapping, flicker, jitter, unexplained acceleration, leakage, unexplained trapping, stale flow and disappearing openings. Record missing expansion as a known scope limit. Presentation cannot affect measurement.

### Gate definitions

**Structure.** Zero accepted sealed crossings, corner cuts, duplicate ownership, unproved exposure, stale current reads, nonfinite values or exhausted limits on known fixtures. Require exact solid and coverage states, zero resolved wind inside the sealed shell, and zero leakage within 10⁻⁶ m³/s per face and for the sum of absolute leaks. Require the 4U bound before and after rounding, exactly zero for calm. If rounding alone exceeds it, reduce the largest absolute component by one Float32 step toward zero, equally for ties, and recheck. Fail if still over. Record any such adjustment. Require area discrepancy ≤10⁻⁶ relative to nonzero parent and inlet area and exact zero for zero input. Require ledger residual ≤10⁻⁶ × max(1, prescribed m³/s). Audit rejected as well as accepted shares.

Compare all cells after reversing and shuffling front work (seed 291), reflecting, rotating and reversing geometry and wind together. Require `||ΔV|| ≤ max(10⁻⁶ m/s, 10⁻⁵ × max(||V₁||,||V₂||))`. The absolute floor covers several Float32 rounding steps at unit scale and avoids division by calm. Require matching coverage and route classifications. For adaptive versus fine or merges disabled require identical raw published vectors and states, gate-equivalent ledgers, identical first passages and exit categories and ≤10⁻⁵ m paired position difference. No timing credit if equivalence fails.

**Behavior.** At (0,0,7) and through the open hole require A3 normal velocity ≥ A1 + 1 m/s and at least 2 m/s at z = 10 on axis. Require the worked offers, transmitted, exterior and rejected totals within the ledger tolerance for the default U = 1. Require proportional scaling of speeds and offers for the other positive U cases. Closing removes hole transmission. The shifted peak must follow the opening (higher through it than through the old sealed site). Twin openings must both exceed 1 m/s and agree under reflection. Require a sustained preclosure plume, defined as a new central-emitter passage at z = 10 in each of three consecutive 0.5 s windows ending at 8 s. Apply the same definition after reopening by 20 s.

For static free A, **inner** means the four face-adjacent wall sites at Manhattan distance one from the aperture. **Outer** means the 24 perimeter sites touching exterior along a face. Exclude the direct center and the intermediate band from these two scores, but report all sites. Use first crossing of the wall plane, classify by actual crossing cell. Score accepted inlet shares and raw sheet tracers independently. Require strictly over half of completed inner passages through the hole and over half of completed outer passages outside. Also require ≥1/3 of prescribed inner weight and ≥90% of outer weight transmitted, and ≥90% sheet completion in each cohort by 32 s. The analytic inner acceptance is 4/11 after proportional rejection, so a majority of **all prescribed** inner weight cannot pass. Require 100% final route accounting, no unresolved on known input. No participation threshold for a sealed duct.

For every fraction give count or weight over total launched and over completed, including the excluded band separately. Cross-tabulate first passage (opening, exterior, none) with final status (exited, rejected, unresolved, engulfed, trapped, pending). Trapped means still inside with <10⁻⁴ m total movement in the final 2 s. Retain any earlier passage on such a track. Do not drop stationary split points or treat a tracer as a unit of conserved volume.

**Response.** At 10 Hz environment and 60 Hz display publish closure at 8 s, reopening at 12 s, before same-tick emissions. Time command → geometry publication, geometry → completed solve, solve → readable wind, then first rendered change separately. Require correct authoritative response within one tick and ≤100 ms elapsed from geometry publication for every ordinary A toggle and B edit. Suspend invalid reads and movement immediately. No new crossing from closure until reopening, including particles already upstream. Report unresolved duration. A missed deadline fails even if the next tick succeeds. For deliberately unavailable input return explicit unavailable by the same deadline and stop that case until replacement evidence arrives. Never advance on fallback. Measure publication → first new release reaching z = 10, plume establishment and closure → last crossing separately from solver time. Target display on the next available frame and record misses independently.

## Preregistered performance comparison

**Future budget only.** No performance runs in planning. Record exact commits, Release build, OS, CPU/GPU, runtime, Godot host, GC mode, tiering, PGO and power settings. Use ordinary defaults, sequential fresh processes, no forced GC. Store worker inputs, phase and per-tick raw records, numerical checks, checksums and captures under `docs/evidence/sandbox.4a/`. No pooling independent workers.

| Processes | Cases and purpose |
|---:|---|
| 24 Release | B only. Two workloads × four labels × three independent processes. F = forced unit squares, N = adaptive subdivision without sibling recombination, M = adaptive with recombination, F′ = unchanged repeat of F for noise. |
| 3 rendered | One free A3 toggle replay per fresh Godot process, 1440 × 930, 60 FPS cap, VSync off. Each runs both views from identical reset inputs, alternating which runs first. Report separate frame times, response and presentation delay. |
| 4 targeted diagnostics | One each for F, N and M with detailed B counters and retained-view accounting in both workloads. One raw free A3 static replay process for the particle-count sensitivity below. |
| **31 total** | 24 Release + 3 rendered + 4 diagnostics. Ordinary correctness, build and deterministic replay verification outside these counts. No timing matrix for A0–A2, C, D, rotations or alternate samplers. |

For B, F uses the same coarse geometry evidence, masks, empty axial span skipping, route reductions, dense writes and sampling as M. Force 1 m lateral footprints everywhere, bypass splitting and merge machinery and use contiguous unit runs where possible. N starts coarse and never recombines split siblings. All must match the independent unit classification and equivalence checks. F→N isolates grouping and subdivision, N→M isolates subsequent spatial coalescence. Same-cell reduction is required in every label. No independent speed claim for that arithmetic.

**One B episode** starts from the same open immutable geometry and uniform wind, no wind preparation retained. Include acquisition, classification, preparation, publication, 100 environmental ticks and sampling, integration and swept checks. At tick 0 release 512 points at z = 29.5, x = 16.5…47.5, y = 8.5…23.5 in unit steps. Advance 12 substeps per tick as above. Static binds unchanged each tick. Dynamic toggles the middle hole before ticks 5,15,…,95 including staging, geometry publication and wind rebuild. Keep the previous view through the next tick and check a held probe outside timing. Report fixture creation separately. Measure cold first preparation and first episode, two warm-up episodes, then nine reset episodes. Include all reset costs needed to recreate wind state. Retain cold and warm-up traces separately.

Run three rounds, alternating static-first and dynamic-first. Within each workload use orders F,N,M,F′ then M,F′,F,N then F′,M,N,F. Compare medians of nine complete elapsed episodes per worker within round. Let noise be the maximum across rounds of `abs(F′/F − 1)` for that workload. Require **at least max(10%, 2 × noise)** reduction versus the faster fine repeat in every round for a meaningful M improvement. Apply the same rule to N versus fine and to M versus N for separate attribution. Report absolute savings, ratios, CPU, tick and edit p50/p95/p99/max, build cost, reuse-only time, per-simulated-second cost and static versus dynamic decisions separately. Require structural, timing and behavior gates first. A static win alone supports only static reuse. Report any regression and its frequency. No automatic reruns or changing gates when results overlap noise.

Measure inclusive end-to-end elapsed time independently. Break out non-overlapping wind-only phases (geometry queries, masks, branching, interruption, routing, reductions, coalescence, invalidation and publication), sampling, tracer-only movement and collision checks, and display. Use diagnostic passes for detailed instrumentation and report overhead against the matching Release case. Each B diagnostic runs the same first, warm-up and nine measured episodes per workload, static first. Record processed areas, proof calls, neighbors, active fronts, branches, arrivals, clips, bytes copied and samples. Compare cold cost with cumulative static totals at 1, 10 and 100 ticks. Report any observed crossover separately from extrapolation.

Keep process CPU resolution visible. Report allocation, GC counts by generation, pause deltas, large-object observations, managed live estimates at comparable boundaries, backing and metadata bytes, peak scratch, current and held publication storage and retirement. Distinguish live estimates from owned bytes. Flag unavailable counters, tier transitions, collection overlaps and >20% drift between first and last three warm episode medians. Mark affected claims inconclusive if transitions determine the outcome. Short GC-free runs say little about rare events.

**Sensitivity only.** In the fourth diagnostic compare 128, 512, 2,048 and 8,192 releases. At 128 keep the first sheet and one emitter per scheduled time cycling through the four. At higher counts use 1, 4 or 16 copies of the ordinary release pattern with centered 1 × 1, 2 × 2 or 4 × 4 subcell grids spanning the middle half of each cell. Normalize by actual site and time coverage, flag the sparse schedule confound and report particle steps, cost, concentration, plume distributions and matched visual detail. No headline timing inference. Particle concentration and computational savings remain separate from beam merging.

## Review decisions and limits

Review the six-step equal-shortest rule, explicit rejection of excess input, cancellation at opposing branches, one-cell turning layer, participation floors, response deadline and minimum useful saving. Check whether static nearest-route bias, clipped tangent speeds or raw corner trajectories undermine credibility. No general prediction of pressure, circulation, long-range shelter accuracy or arbitrary wind directions. A full rebuild and dense publication may dominate even very sparse scenes. Record failures before proposing any remedy.

[Sequence](../PROJECT_MEMORY/FUTURE_RESEARCH.md#environmental-research-sequence). 4B owns expansion, equalization, recovery, any needed disturbance lifetime and interactive workshop. 4C owns signed and packed representations, quantization, invalidation and relaxation including any integer trial. Thermal advection and persistent smoke belong to 5 and 6. Defer GPU, SIMD, parallelism, automatic physical refinement, streaming and unrelated storage or publication work. Pressure solvers and full fluid dynamics are outside this experiment.

## Frozen review amendments

**Three efficiency verdicts.** Keep the worker orders and integrated gate above. For each warm episode sum preparation intervals across all builds including geometry evidence, classification, masks, traversal, splitting, accessibility, redistribution, accumulation, merging and dense field construction. Separately sum those intervals plus immutable publication and acquisition including reuse binds. The third interval remains the complete episode including edits, sampling and checked movement. For each of the three categories independently use the existing median, F′ noise and every-round max(10%, twice noise) rule for N vs fine, M vs N and M vs fine. Below 100 timer ticks aggregated per episode or unresolved transition bias means inconclusive. Never substitute a stage win for a complete win or penalize propagation solely for tracer overhead.

**A3 diagnostics.** Keep constant transmitted velocity through clear space and still shadow until a subsequent interaction or exit. No entrainment, dissipation or plume realism claim. Add a 15 × 15 duct (±7) at 1 m to correctness only. The Manhattan diamond contains 1 + 4(1+…+6) = 85 of 225. Require 140 inaccessible, offer 85, transmit 4, reject 81 at capacity and 221 overall. Keep causes separate. Six steps reach 6h along faces at cell side h. General physical-radius policies remain open.

In free A, scan the interaction layer for positive opposing sends with resultant speed ≤10⁻⁶ m/s. Verify the four predicted sites (±2,0), (0,±2) and individual shares, measure actual stationary extent and report the intermediate sheet separately from the unchanged inner and outer gates. Compare ledger destinations with completion and residence. Probe each center and ±0.25 m on each transverse axis at z = 7.5. Replay from the same offsets upstream as well. Count fallback samples, trapping and attempted and accepted crossings under raw and geometry-aware interpolation. Compare the footprint of cancellation to isolated dividing points.

For both sampling modes report first lateral speed ≥0.05 m/s in upstream columns, adjacent-velocity and path turn distributions (median, p95 and maximum) and sharp turns >60° on approach and entering the gap. Ignore either vector below 0.05 m/s and path segments shorter than 0.0004 m. Flag abrupt turns and visibly mechanical motion alongside the visual checklist. Keep particles free of inertia and easing.

### A3-U isolated lookahead

After verifying A3, use the same free A geometry with open hole only. D = 0 calls A3 unchanged. At each preceding plane k inspect the nearest future interaction layer f with 1 ≤ d = f−k ≤ D for each blocked-ahead lane i. Require a proved clear corridor for i and its eligible tangent recipients j through f, including both endpoints and every intermediate plane. Use the ordinary six-round distances at f. Require finite positive distance for i, retain only descending face neighbors, renormalize equally over eligible neighbors. No eligible route means ordinary continuation. Never look past intervening evidence. Use unit lanes for this diagnostic. Count additional probes and work.

Freeze the plane's offers b. Let a = 2^(−d) for eligible lanes, zero otherwise, and t = Σ w(i,j) unit(i→j). Directional blending at D = 2 publishes (b/A)[(1−a)e + a t] without changing any offer. Actual early transfer sends a b w once from the frozen input to each eligible neighbor and keeps (1−a)b. Gather in canonical order with **no same-plane resend**. Let c = retained + received. Forward min(c,4UA), debit overflow separately, and publish (passed/A)[(1−a)e + a t] for an eligible sender, ordinary forward velocity otherwise. This directional cue makes the movement visible while keeping the resultant bounded. Its normal projection differs from the ledger. Compare it independently. Next plane starts only from passed shares. At f use ordinary A3 on what remains. An isolated input of 100 redirected at d = 2 then 1 would send 25 then 37.5 and retain 37.5 before any other arrivals or limits. No recursion or global solve.

Share diagnostic worker four for the actual D = 0…4 sweep, D = 2 blend and release offsets. Prioritize D = 1,2. Compare turning and initial distance, passage, bypass, rejection, stationary sites, tracer motion, visual defects, lookups, operations and complete preparation time (one warm-up, median of nine builds). Single-process costs are descriptive. Keep structural checks, the original analytical and behavioral gates apply to unmodified A3 only. No changes to headline workers.

## Eight hypotheses for review

| Question | Hypothesis and deciding measurement |
|---|---|
| Can blocked neighbors influence a clear path? | Delayed resolution should raise central offers and speed. Compare A1/A2/A3 before and after clipping. |
| Can competing routes emerge? | Local accessibility should sort inner and edge cohorts. Check both denominators, shifted and twin apertures and transformed fields. |
| Can concentration stay bounded? | Rejection should reconcile the duct at 4 passed and 45 rejected. Verify independent surface sums and maximum norm. |
| Does adaptive traversal save complete work? | Open spans may repay subdivision. Compare F/F′ with N and M across full B episodes. |
| Does coalescence help independently? | Uniform siblings may avoid later work. Compare N and M including merge checks, copies and sampling. |
| What sets propagation and invalidation cost? | Surfaces may drive interactions while area and volume drive writes and full rebuild. Compare D counters and changed distances. |
| Are edits timely? | A full bounded rebuild might fit 100 ms. Measure every update, stale-read attempt and postclosure crossing independently of travel. |
| Can consumption stay simple? | One acquired view and point/batch reads should suffice. Verify independent caller parity and held reads with no caller-managed routing state. |
