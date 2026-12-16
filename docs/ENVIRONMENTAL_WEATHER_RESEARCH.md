# Environmental weather research

**Future proposal · December 2026.** This document reserves research questions. It authorizes no implementation or measurement. [G1A](Sandbox.4B-G1A-plan.md) remains a bounded scalar experiment with one uniform cardinal input. Related work includes [adaptive downstream wind](ADAPTIVE_DOWNSTREAM_WIND.md), [response reuse](Sandbox.4B-G1.md), [possible propagation structures](PERSISTENT_WIND_PROPAGATION_GRAPH.md) and [thermal refinement](Sandbox.3C.md).

## What a consumer should experience

A traveler can leave a sheltered workshop, cross a windy ridge and enter a foggy valley while a front moves through both biomes. Wind at an opening should depend on the air arriving from upstream. Temperature and moisture may change on a different schedule. Independent consumers should agree on conditions for the same position and observation even if one draws rain, another measures exposure and a third runs off screen.

Use controlled, repeatable presets spanning calm, light breeze, steady wind, gusty conditions, strong weather and severe storms. Each preset should declare spatial extent, seed, duration, transition, environmental inputs, permitted approximation and resource limits. Include dry and dusty conditions, rain, mist, fog, snow, hail and thunderstorms. Keep wind intensity and precipitation independently adjustable. Presets are gameplay scenarios. Scientific forecasting and public hazard classification are outside this proposal.

## Multiple sources and regional authority

- Investigate overlapping prevailing regions with independently moving bounds, feathering, priorities, background coverage and spatially varying inlet directions and strengths. Define how zero total weight, missing coverage and equal priority resolve. Evaluate normalized vector weighting against an explicitly selected dominant regime. Allow calm as valid evidence.
- Distinguish **blending regional weather** from **adding a local disturbance**. The former selects the ambient condition once. The latter contributes a separately identified departure. Do not count background flow twice. Test the order of composition, obstruction, saturation and damping. Preserve source identities when opposite contributions cancel.
- Study crossing and opposing winds, transitions through calm, gradual rotation across the angular wrap, sudden reversal and interacting fronts. Track the resulting direction, magnitude, cancellation and local transport separately. A weak resultant can coexist with strong individual contributions. Do not infer turbulence from cancellation alone.
- Explore local directional response caches with geometry, lattice, boundary conditions, policy, extent and dependency versions. Keep invalidation, preparation and retention bounded. Publish coherent observations and keep historical responses valid. Declare whether consumers may accept an old response, a coarser result or an explicit unresolved status when inputs change.

## The unresolved local-cache assumption

A uniform-direction response at a point incorporates wind arriving through surrounding geometry. A single local vector may correspond to very different upstream distributions. For example, two inlets can see opposing streams while a doorway probe sees the same ambient vector in both experiments. A locally selected cached field could miss a blocked branch, an accelerated opening, a wake or opposing-route cancellation.

**Retain an independent full spatially varying calculation as the experimental control.** Supply the actual nonuniform inlet and source distribution to that calculation. It must transport those inputs through the same geometry without calling the directional cache under test. Match boundaries, exposed-air rules, resolution, timestep and source semantics. Where the reference itself is approximate, establish its convergence or compare small scenes with a finer reference. A combination of previously solved uniform fields cannot independently validate that combination.

Vary the direction and strength gradients across a fixed obstacle while holding the local probe vector fixed. Sweep the distance over which the wind changes relative to the opening, source radius and upstream influence region. Compare local selection, directional blending, a regional approximation and independent reconstruction. Record where each first violates local or whole-field criteria. Test a fallback based on surrounding variation only after measuring whether it identifies the failures. Treat regions outside the validated envelope as unresolved or use a separately validated calculation.

## Analytical storms and moving detail

Investigate parameterized rotational sources with a center, orientation, core radius, outer extent, translation and life cycle. Specify tangential circulation, radial inflow or outflow and vertical motion separately. Bound the center, fade the outer edge continuously and specify the behavior at zero radius. Keep translation distinct from the wind generated by the source. Test tornado-like concentrated rotation, broad hurricane-like circulation, downbursts with descending flow and outward spread, and other storm systems. These are candidate input models whose interaction with terrain requires validation.

Compare static resolutions against optional moving fine-resolution regions near a core, steep gradient, obstacle or active consumer. Measure costs and discontinuities at entry, exit, overlap, recentering and retirement. Validate obstacle blocking, redirection, opening concentration, roof shelter and wake recovery as systems pass. Avoid applying the same terrain effect at two levels. A moving region needs explicit ownership and transfer rules for persistent quantities.

## Independent environmental properties

Investigate separate authority for temperature, humidity, pressure, cloud cover, suspended moisture, precipitation, dust and other environmental properties. Define units, valid ranges, supported spatial resolution, time integration, boundary fluxes and history per property. Declare when one quantity derives from another. Do not independently advance multiple descriptions of the same water mass. Where conservation is claimed, track reservoirs, phase changes, precipitation, transport, evaporation and losses explicitly. Treat prescribed pressure and a solved pressure field as distinct models.

Biomes may contribute background targets and surface exchange rules. Test gradients across coast, forest, open field, mountain and dry/wet boundaries, including a front crossing several biomes. Account for competing regional and surface influences explicitly. Changes of biome must not erase an advected disturbance or implicitly create conserved material.

Visual rain, clouds, lightning, falling snow, fog and dust particles consume published conditions. Their count, lifetime and visibility may vary independently. Keep passive measurement tracers reproducible. Neither a convincing image nor a tracer trajectory demonstrates conserved heat, water or airborne mass.

## Cadence and bounded work

Separate slow regional evolution, active storm updates, local transport, geometry invalidation, publication, consumer queries and presentation. Test multirate steps with explicit maximum age and interpolation rules. Preserve deterministic time while views are absent. Identify processes that require continued state advancement and those that can be evaluated analytically on demand. Bound simultaneous regions, fields, active cells, cached directions, history, queued work and uninterruptible preparation time. Define degradation and recovery policies before overload trials. Measure worst latency as well as amortized CPU and account for coexisting old and new observations.

## Future validation matrix

| Experiment | Independent variables and controls | Evidence to retain |
|---|---|---|
| Fixed and continuously changing weather | Uniform baseline, fixed and rotating directions, ramps, pulses and abrupt reversal | Magnitude and angle error, temporal continuity, phase lag, repeatability |
| Crossing fronts and overlapping influences | Front width, angle, speed, opposing streams, addition versus blending, ordering | Local and upstream error, cancellation, source attribution, seams |
| Strong rotational and moving systems | Core radius, height, translation, nested moving detail, downburst | Center stability, radial profiles, extrema, errors during handoff |
| Terrain and obstacles | Hills, forest, roof, sealed room, open door, funnel and edits | No leakage, opening participation, wake width, recovery and invalidation latency |
| Calm through extreme presets | Exact calm, tiny signals, peak input, rapid transitions, phase changes | Bounds, finite values, continuity, reservoir and external transport ledgers |
| Multiple biomes | Crossings in both directions, weather crossing boundaries at rest and in motion | Continuity, persistent quantities, hysteresis, repeated traversal |
| Large worlds | Fixed local activity with growing unrelated population, many active storms, cold and warm caches | Resident, temporary and historical bytes, allocations, preparation, CPU and wall time, tail latency |
| Numerical stability and determinism | Matched seeds, mirrored and rotated scenes, perturbations, alternative summation orders, finer resolution and timestep | First divergence, repeated hashes, error distributions, convergence and structural invariants |
| Gameplay fidelity and structural correctness | Matched full nonuniform controls, raw queries, independent consumers, presentation disabled and enabled | Local failure maps, route and exposure decisions, continuity, visual defect checklist, exact versus approximate status |
| Budget exhaustion | Fixed CPU and storage caps, churn, cancellation, late inputs, retirement | Missed deadlines, maximum age, memory recovery, fallback quality and predictable failure |

Before each experiment freeze a small subset, applicable tolerances, reference independence, worker counts and resource ceilings. Begin with an unobstructed gradient and one opening. Add interaction complexity only if those controls can distinguish candidate failure from reference error. No scheduling or physics choice is implied.

[Sandbox.5A](Sandbox.5A.md) demonstrates why cached local velocity requires a separate transport test. Verify discrete volume balance, invariance to the energy zero, boundary exchange and directional errors even when the scalar ledger closes. Repeat on spatially varying inputs against an independent reference. Preserve [consumer-specific displacement and deferred scheduling](ADAPTIVE_DOWNSTREAM_WIND.md#deferred-directional-scheduling). No regional or storm capability follows from these tests.

[Fluid methods](ENVIRONMENTAL_FLUID_METHODS.md) separates global forcing from local plume, water and phase-change solvers. The [directional composition hypothesis](ENVIRONMENTAL_FLUID_METHODS.md#directional-composition-hypothesis) requires compatible boundaries. Weather fronts can violate its spatially constant weighting assumption.
