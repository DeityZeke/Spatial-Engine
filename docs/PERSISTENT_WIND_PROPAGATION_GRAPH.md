# Persistent Wind Propagation Graph

**Research proposal, December 2026.** [Sandbox.4B-G0](Sandbox.4B-G0.md) tested fixed observations and geometry capture. Dynamic implementation remains deferred. A graph is one possible experiment. No cache, new transport, ownership contract or execution framework has been selected. See [adaptive downstream wind](ADAPTIVE_DOWNSTREAM_WIND.md), [local exposure](Sandbox.4B-D.md), [directional masks](Sandbox.4B-R.md), [scale](Sandbox.4B-S.md), [recovery](Sandbox.4B-F.md) and [scalar follow-up](Sandbox.4B-F2.md).

Use [5A corrected unit faces](Sandbox.5A.md#projection-and-strength-reuse-clarification) as a simpler reuse control where transport is required. The [fluid methods proposal](ENVIRONMENTAL_FLUID_METHODS.md) separates connectivity from conservation. A graph repair would need to restore component compatibility and verify volume residuals even outside a locally changed route.

The [P0–P4 transport proposal](ENVIRONMENTAL_TRANSPORT_NETWORK.md) compares this geometry web with balanced connections, aggregated movement, travelling changes and reusable coefficients. [5C](Sandbox.5C.md) reuses existing prepared rates through a narrow thermal adapter.

## G1 evidence and continuation criteria

[G1A](Sandbox.4B-G1A.md) adds an inexpensive unit-response control for uniform strength changes. Include its direct condensed reader in future comparisons. A change in eligibility changes the reference response. Match the policy before attributing a difference to traversal. Keep the diagnostic graph independently useful. No further graph compression is scheduled.

[Normalized response](Sandbox.4B-G1.md) removed strength-only rebuilds in every cache. The web lost to simpler readers. Direct condensed output from finalized planes was exact on the tested solves. Global scaling was approximate and failed on ordinary E16 −X and −Z cases. Suppression of a tiny exchange can prevent shared expiry and later restoration. Test the policy separately. Never infer general superposition from a successful directional sample.

Keep the graph as a runtime candidate only if future experiments demonstrate material incremental geometry repair savings, material dynamic propagation savings, or gust or disturbance capabilities beyond simpler delayed sampling, at acceptable complete ownership and maintenance costs. If those experiments show no meaningful advantage, retire it as a runtime representation. Preserve its independent diagnostic and visualization role. Exact response-run compression remains deferred until a justified workload needs this storage.

[Sandbox.4B-G2](Sandbox.4B-G2.md) compared cardinal and eight-direction blends against independent oblique transport. Eight cached responses improved intermediate RMS while retaining large local errors. Include simple demand rebuilding as a geometry-edit control for any future graph study. Structural 26-direction mask tests do not establish environmental fidelity. Defer directional scheduling, predictive preparation, local repair, physical travelling gusts, stream jumping and parallel transmission.

## Traversal generation and shared airspace

The [G0 lab](WindWeb-QuickStart.md) makes the actual sweep into an indexed wireframe. Segments own square cross-sections over half-open longitudinal intervals. Split and merge incidence describes ownership transformations. Directed lateral records represent contributions. A future wind update might follow established routes and choose applicable branches or granularity. G0 stores results of one solve and lacks a catalog of dormant alternatives, complete dependency witnesses and a state transition operator.

Compete independent directional webs against direction-independent volumetric connectivity. Compare explicit open-face adjacency, implicit neighbors derived from the signed lattice, and shared geometry with separate directional routing and response records. Test clearance under refinement, reverse access, ambiguous boundaries, space for negative evidence, shared ownership and cost to enumerate a cross-section. Charge the memory of each measured directional web before choosing current, next, adjacent, bounded recent or all eight caches.

If weather is known in advance, try preparing an upcoming direction in single-threaded increments with 0.10, 0.25, 0.50 and 1.00 ms per frame. Measure longest uninterruptible phase, completion latency, discarded work, cancellation, edits during preparation and peak coexistence. Publish only after validating all dependencies and completing the new observation. Define the supported fallback when the next field misses its deadline. Keep prior readers coherent.

Future transmission must preserve splash around obstacles, lateral exchange, wakes, anticipation, sky exposure and recovery. Test temporary refinement, merging and local departures independently. For generated or static worlds, consider storing a disposable versioned derivative keyed by lattice, authoritative geometry, direction, solver and policy versions. Reject stale or incomplete data and rebuild from authority. No serialization contract exists.

## What might be reusable?

In a static workshop, turning up the wind can change the response while leaving the walls, exits and many potential routes intact. In a forest a small obstacle can affect thousands of downstream cells. Can software reuse the former without ignoring the latter? The goal is for recurring work to follow actual environmental changes, active disturbances and requested observations. Charge for any retained state, rebuilding and sampling this requires.

Use the existing [writer and immutable reader](../src/Spatial.Flow/DownstreamWind.cs), [propagation and partitioning](../src/Spatial.Flow/WindSweep.cs), [local windows](../src/Spatial.Flow/WindLocal.cs), [exchange](../src/Spatial.Flow/WindExpansion.cs) and [exact filters](../src/Spatial.Flow/WindWindows.cs) as executable references. Preserve authoritative geometry and authored flow as separate inputs. Keep world axes, resolution, simulation cadence, consumer sampling and publication lifetime explicit. An unresolved cell remains unavailable. Reuse requires matching immutable inputs, direction, supported coverage, model version, resolution and recovery policy. Preserve prior readers while replacing an observation atomically.

| Alternative | Retain between changes | Work on a strength change | Decisive comparison |
|---|---|---|---|
| P0 optimized scalar | Current immutable result, with existing reuse on unchanged acquisitions | Full solve and publication, adaptive and direct controls | Baseline including zero rebuilds on a quiet scene |
| P1 cached geometry | Classified occupancy, exits, sky evidence, accessibility, possible routes and clear distances for this direction | Re-evaluate transfers, active choices, recovery and output | Does removing discovery alone cover cache build, memory and invalidation? |
| P2 cached final response | Directional unit field plus evidence, status and required side data | Potentially just replace a scalar and multiply on sampling | Can the simplest response satisfy fidelity at real read volume? |
| P3 persistent traversal | Segments, potential edges, geometry dependencies, partitions and optional state | Propagate changed state through active paths and publish changed results | Must outperform the simplest adequate control, especially P2, on a complete workload |

Always measure identical consumer output. Include a dense publication control when P3 can answer on demand. Test both high read demand and no reads. Static prevailing strength plus unchanged geometry may give P0 little to improve. With N changes and Q samples, compare construction + N × update + Q × lookup + maintenance, retirement and history. Calculate crossover only where the measured marginal saving is positive. Then test on both sides with actual edit and observation schedules.

## Is strength separable?

For positive strength s, try v(p,t) = unitResponse(p,d) × s(t). For fixed routes, area partitions and lifetimes, division among branches, signed sums, a constant fractional exchange, caps proportional to s and interpolation toward s are positively homogeneous in real arithmetic. A constant sky decision is compatible with scaling. A cap fixed in absolute units would break that property. Superposition of arbitrary directions does not follow.

Audit every decision before relying on this shortcut.

- The exchange test skips a difference at or below 10⁻⁹. Scaling can change that test and therefore the transmitted expiry and later eligibility. Zero speed also changes positivity and stillness. An additive local source, thresholded gust or absolute background supply would require independent handling.
- The fourfold cap scales, but Float32 conversion, the final component decrement used to respect the norm ceiling, exact equality in merging, cancellation and assignment of modified flags can change decisions. A later blend reads the rounded field. Scaling a previously rounded vector can round differently from recomputing. Check neighbor occlusion, changed flags and merges even when the final velocity difference is small.
- A unit solution does not supply an independent dynamic disturbance. Define whether scaling precedes or follows raw and interpolated sampling. Carry coverage and solids separately. At zero strength require the independently solved status and ledger. Negative speed requires a new direction.

## Traversal as passages and events

Consider a homogeneous beam crossing 35 m, meeting a wall, subdividing and redirecting through openings. Fine streams travel several metres and compatible ones recombine for another 61 m. Try storing the two long passages as start, direction, represented footprint and length, with implicit interior positions. Both coarse beams and fine streams qualify. Prove constancy of the complete state or store an exact evolution rule over the span. Clear geometry alone says nothing about a changing recovery value, future anticipation or a lateral donor.

Break or annotate spans at refinement, splits, potential merges, obstructions, route choices, openings, lateral transfers, recovery changes and changes of represented area. Keep potential routes distinct from active connections. Require a partition of incoming and outgoing footprint area with deterministic contribution order. A shared downstream passage can have many inputs. Strictly increasing downstream distance defines an acyclic subgraph. Same-plane exchange uses a frozen input and signed accumulation. Lateral, feedback and anticipation dependencies may form cycles. Define explicit phases, double buffering and a bounded fallback before introducing any iterative treatment. An ordinary tree loses joins.

A possible contiguous layout for a first sizing exercise follows.

```text
Segment     Start  FirstConnection  Length  ConnectionCount  Direction  Resolution  Flags
Connection  TargetSegment  TransferWeight  Flags
```

**Analytical only.** With region-relative 32-bit start and first edge, 16-bit length and degree, two bytes for direction and resolution together and 16-bit flags, a segment might fit 16 bytes. Eight bytes for an edge might fit a 32-bit target and Float32 weight only if flags are implicit or kept elsewhere. Never quietly reduce weight precision. Compare wider exact edges. Check scale, orientation, range, external tables, long spans split into records, overflow degree and cross-region addressing. Compare contiguous arrays of records and columns with range indices. Avoid per-segment managed objects.

For S segments and E edges the illustrative floor is 16S + 8E bytes. At one edge per segment this already reaches the current 16-byte dense sample budget at S = 2/3 of the dense cell count, before indexing. Count represented area, dependency witnesses, reverse edges, lookup by spatial point, multiple directions, live values, dirty information, queues, allocator slack, temporary rebuilding, immutable generations and slow-reader history. Include the backing pages for random lookup. Compare against a retained dense field separately from the [16-plane streaming control](Sandbox.4B-S.md). A ring alone cannot serve arbitrary world reads.

[Preliminary counters](evidence/sandbox.4b-f2/churn.csv) count calls to Continue, their covered cells, visits, splits and merges. The empty fixture covers all 24,576 cells through continuation. Repeated posts cover only 2,992 of 12,288 at E16. The tall 2 km forest covers 6,092,450 of 8,388,608. These are individual plane events, including fine lanes. The counters cannot link identities across planes, infer interruptions from transfers or count unique connections. G1 needs span identity, complete-state continuity and join accounting before estimating S or E. High continuation and high churn can coexist.

## Directional preparation

East is +X, south +Z and up +Y. In compass order use horizontal (X,Z) signs N (0,−1), NE (+1,−1), E (+1,0), SE (+1,+1), S (0,+1), SW (−1,+1), W (−1,0), NW (−1,−1). Normalize diagonals for a specified speed. Preserve vertical redirection and local 3D disturbances. [WindBox](../src/Spatial.Flow/DownstreamWind.cs) supports signed cardinal travel. Structural entry masks do not solve diagonal wind. First specify inlet clipping, physical path length, projected area and corner ownership, adjacency and occlusion, exterior coverage and equal-speed reference reconstruction for each new direction.

Try two bytes per region for eight valid and eight dirty flags. Bind each to a geometry lineage and policy version. A dirty direction cannot supply a current result even if retained for history. Compare current only, current plus forecast next, current and both adjacent, bounded recent directions with eviction and all eight precomputed. Measure cold preparation, resident and peak bytes, reuse, eviction, switch latency and availability on a missing direction.

For continuous rotation compare nearest direction, neighboring response blends and route reuse with live redistribution against independent reconstruction at the requested angle once supported. Check artificial stagnation from opposing vectors, directional bias, motion beside obstacles, sealed regions, smooth rotation, abrupt reversal and a missing or evicted direction. Recheck paths across doors even when both endpoints are valid. Define fallback or explicit unavailability before testing blends.

## Gusts and time

Compare immediate rescaling everywhere, explicit transmission of gust state along paths, and bounded history lookup. A delayed presentation might use

```text
localStrength = history.Sample(time − travelDelay)
localVelocity = response(position, direction) × localStrength
```

Compare distance divided by configured wave speed, integrated local response speed with a defined stall policy, and separate arrivals along incoming paths. At joins compare earliest arrival, contribution-weighted delay and a bounded small set of dominant delays. Measure phase error, attenuation, pulse broadening, cancellation, memory and missed history. Define start-up, oldest available data and invalidation behavior. A visually plausible delay establishes no conservative transport of smoke or energy.

Allow an old gust to continue on a retained direction as a new one enters elsewhere. Bound active generations and history duration. Track who owns the old geometry, directional records and time samples. On a geometry change, prevent stale passages leaking through a newly closed barrier. Compare retirement, revalidation and rebuilding. Keep the original graph available to historical readers. Account explicitly for overlap and external energy input.

## Invalidation and coherent observation

1. Classify a change as geometry/topology, transmitted input, local disturbance, publication only or new directional preparation. A single edit may have several effects.
2. Mark directly affected regions, including negative evidence about blocked and absent connections. Use geometry witnesses or conservative spatial expansion around removed barriers. Forward edges of the old graph cannot enumerate newly possible routes.
3. Recompute local paths, updating reverse links for additions **and** removals. Include upstream anticipation, accessibility distance and alternate routes, lateral neighbors, changed roof columns and exterior evidence, expiry, recovery, merge eligibility, area ownership and shared downstream branches.
4. Compare complete outgoing dependency state against the previous version in deterministic order. Include velocity, transported amount, area, active connections, eligibility, exposure, remaining recovery, expiry and any state needed to reproduce later decisions. Equal velocities alone cannot justify stopping.
5. Notify affected dependents on change, propagate until unchanged, and publish only with coherent inputs. Define bounded work and full-reconstruction fallback on cycles, excessive fanout, missing evidence or budget exhaustion. One upstream gate can legitimately affect an entire corridor.

A 4³ region could use one 64-bit word each for GeometryDirtyMask, InputDirtyMask, OutputDirtyMask and PendingMask. That is 32 bytes per allocated set before direction or generations. Deduplicate regional work and compare masks with a small deterministic queue. No per-cell callbacks or subscriptions are implied. Test exact equality first using independent full reconstruction after **every** edit. Equality after quantization is valid only for a separately specified publication contract and sufficient future state. Bounded approximate influence termination requires its own error, stability and recovery tests.

## Independent local disturbance experiment

A fine-scale disturbance might allow influence to jump from an established stream to another. Compare temporary lateral exchange, dormant neighbor edges, local connection discovery, temporary subdivision and transient departures from paths followed by recovery and recombination. Keep temporary state removable independently of the underlying routes.

For equal areas, A/B/C = (1,1,1) could become (1,0.4,1.6). The signed donor debit and receiver credit are both 0.6, preserving a total of 3. For unequal areas balance area × normal transport and account separately for a fan or other external input. Check sign, capacity rejection, gain bounds, solids, aperture evidence, unavailable coverage and deterministic accumulation. Forbid double spending, feedback amplification and unlimited cyclic propagation. On removal prove that temporary edges and refinement retire without permanently corrupting topology.

Use three parallel streams, a solid separating wall, a doorway, an internal disturbance in a coarse beam, a lateral fan, vertical thermal-style forcing, competing opposing influences, multiple streams at a narrow opening and a moving source crossing streams. Measure amount and direction, activated connections, temporary refinement, downstream reach, recovery distance and duration, recombination, signed residual and incremental CPU, latency and storage. Keep the independent Float32 control. Test the no-source limit exactly. New source physics needs an independent local reference with matching forcing.

## Staged decisions

Freeze fixtures, schedules, resource caps, error limits, noise gates, history depth and consumer loads before each future stage. Use fixed seeds, independent workers, full elapsed and CPU, cold, warm and unchanged cases, tails and historical memory. Include the ordinary edited replay, empty and dense controls, wall, posts, checker, workshop, restricted duct and nested forests as appropriate. Preserve raw lookup alongside common interpolation, deterministic massless tracers, pre-correction crossing attempts and accepted crossings. Any accepted sealed crossing, stale authority, invalid unknown handling, unaccounted gain or resource violation disqualifies the affected claim.

| Stage | Smallest useful comparison | Failure or stopping condition |
|---|---|---|
| Normalized response ([G1 result](Sandbox.4B-G1.md), limited scope) | Reconstruct independently at 0, 0.25, 0.5, 1, 2, 5, 10, 20 and 40 m/s. Compare with a cached 1 m/s directional result times each strength. Record bit mismatches, component, magnitude and angle errors, wake profiles, topology, merges, expiry, structure, ledgers and tracer distributions. Include differences near the transfer cutoff. | One changed required decision defeats exact scaling. A visual approximation needs a separately approved tolerance. If P2 is adequate and cheaper for the target workload, stop there. |
| Future traversal and storage | Compare P0–P3 on identical observations. Record construction, steady updates, publication, random and coherent point reads, spatial lookup, total managed bytes, retained histories, degree and span distributions, and complete consumer cost. | Reject a graph advantage if fragmentation exceeds dense storage, the index erases savings, CPU work does not fall or construction fails to amortize. |
| Future invalidation | Toggle doors, edit fences, remove trees, place and remove roofs, open new passages, repeat upstream edits and perturb shared branches. Add unrelated world population at fixed local demand. Compare every step and retained view with independent P0. | Any stale result fails exactness. Report where affected work approaches full reconstruction, including adversarial edits. Prefer rebuilding there if cheaper. |
| Future transmission | Static and continuous strengths, isolated and repeated pulses, rotation and reversal. Compare all three time models. Use deterministic passive tracers for measurements and cosmetic smoke for visual review. Report field change separately from plume arrival. | Reject added history or transmission complexity if a simpler response meets the same gameplay criteria, or if old directions leak, amplify or exceed bounds. |
| Future stream jumping | Isolate the nine local tests above after establishing a no-disturbance control. Compare temporary mechanisms with explicit local reconstruction. | Reject invalid paths, unstable cycles, donor imbalance, persistent artifacts or higher cost without independently useful behavior. |

These are alternatives and possible investigations. None mandates a graph, universal scheduler, packed response or change to the spatial kernel.
