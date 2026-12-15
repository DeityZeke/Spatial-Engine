# Adaptive downstream wind propagation

**Unimplemented research proposal.** No acceptance, promotion or authorization to implement. [Sandbox.2](Sandbox.2.md) remains the direct upstream shelter control.

## Question

Can a bounded region prepare downstream wind by spending most work on encountered geometry and active influence? Start with a coarse partition of the incoming wind-facing cross-section. Carry a finite beam or weighted area through each crossing so subdivision preserves represented input. Refine only intersected portions that need detail. Avoid launching a ray per child independent of coverage.

| Region evidence | Candidate behavior |
|---|---|
| Fully empty | Continue coarsely while the beam and applicable direction remain valid. |
| Fully solid | End blocked forward motion and resolve boundary influence without descent. |
| Mixed | Refine affected intersections to a chosen logical depth. At the limit declare approximation or uncertainty. |
| Unavailable | Keep explicit unresolved coverage. |

Test conservation of weight on splitting and recombination, continuity at resolution changes and directional openness. Equal solid fractions can hide different connectivity. A partly occupied tile can contain a complete wall.

## Boundary and gap hypotheses

At a wall, inspect open tangent neighbors above, below and to either side. Compare simple weights with one bounded forward-clearance probe per candidate, favoring open continuation along the original direction. Avoid recursive lookahead. Consider limited backward influence only with a physical rationale and termination bounds. Wide walls might produce stagnation, exposed edges or doors might redirect flow, and connected corners might allow wrapping. Sealed pockets must terminate.

Keep compact axis encoding open. Start with six face choices. If justified, compare a larger signed neighborhood, with 26 nonzero combinations of −1, 0 and +1 across three axes. Another option keeps continuous velocity and discretizes neighbor selection and weights only. No direction count is established.

Investigate whether weighted arrivals through a contraction could raise local speed. Define accumulation, represented area, acceleration bounds, contraction and downstream relaxation rates separately. Measure jet persistence, lateral spreading and recovery toward prevailing conditions as the passage expands. Normalizing velocity or counting open neighbors cannot establish conservation. For a plane, integrate signed normal velocity times represented area and account for side paths and unresolved contributions. Funneling and recovery remain hypotheses.

## Lifetime and evidence

Separate static preparation from gust transport over time. Specify deterministic reduction of overlapping arrivals, introduction and removal of sources, direction changes, enclosed air, unvisited locations, reopened passages, stop rules and maximum propagation work. Track which downstream evidence a geometry change invalidates. A single edit can affect a long downstream path.

Use empty space, a solid wall, an exposed lateral edge, an off-center door, a wide–narrow–wide corridor, a sealed room, a concavity, repeated obstacles, single-block insertion/removal and changing prevailing direction. Compare against direct Sandbox.2 queries where semantics overlap. Declare behavioral differences.

Count initiated rays or beams, refinements, solid terminations, empty traversals, visited and recomputed locations, neighbor probes and total propagation work. Record preparation and sampling costs, managed memory, edge profiles, gap acceleration, recovery distance, directional artifacts, signed inlet/outlet flux, unresolved coverage, convergence and termination. Vary unrelated volume independently before inferring a scaling law.

## Neighborhood and interaction front

For an axis-aligned beam, compare two 3 × 3 planes centered here and one step forward. Classify the center, four tangent and four diagonal positions as open→open, open→blocked, blocked→open, blocked→blocked or unresolved. A clear center can still be influenced by a blocked neighbor. Compare direct samples with 18-bit paired occupancy windows or a 27-bit 3³ volume plus availability evidence. Charge acquisition, halo and brick/root crossings. Skip hierarchically only when the entire swept footprint and relevant halo are proved clear and no interaction is pending. Keep the table's solid, mixed and depth-limit rules.

An arriving redirected contribution may interrupt a clear path. Test bounded propagation fronts that stop the center, collect all applicable arrivals, resolve magnitude and direction deterministically, then continue. Never mark occupancy for these derived events. Test reversing and shuffling input order.

Separate incoming flow from route accessibility. A clear gap can initially carry little flow. A blocked face can receive substantial flow. Compare immediate clearance, bounded weighted neighbor propagation, diffusion or attenuation, backward evidence from outlets and reusable directional geometry. Vary distance, area, onward clearance, alignment and resistance independently. Nearest need not carry most. Track separate invalidation for geometry and accumulated flow.

## Canonical 7 × 7 wall

Leave the center open. First suppress exterior escape in a duct to isolate accumulation. Then expose all four edges to compete with the opening. Test whether edge paths favor the exterior, inner paths favor the gap and intermediate paths divide vertically and laterally, without independent searches or hard-coded rings. Check interruption of the center before it exits, coalescence, downstream spread, processing order and stale influence after closure and reopening. Additional controls include unequal twin gaps, vertical and horizontal slits and a barred fence.

A 16 × 16 m beam could split into four 8 × 8 m beams. Track represented area and applicable normal flux from initial beams through refinement, solid termination, redirection, merged outflow, expansion and retirement. Collect narrow-gap arrivals before resolving outgoing speed. Neither velocity averaging nor normalized weights prove acceleration, mass balance or momentum balance. Reconcile inlet, outlet, lateral escape, blocked or unresolved influence and modeled storage or dissipation. Account for anything removed by caps. Treat results as a game heuristic unless stronger behavior is demonstrated.

After a constriction, compare forward continuation with lateral redistribution into newly open space. Test storing deviations from analytical prevailing wind and distance-based recovery through verified open regions. Measure contraction and recovery separately. Exponential decay alone cannot guarantee flux conservation. Specify retirement thresholds and errors. Unvisited enclosures must not inherit unrestricted outdoor wind.

## Proposed progression and gates

Compare direct Sandbox.2 shelter, adaptive forward termination, neighborhood interruption with local redirection, bounded accessibility propagation with coalescence, then expansion and recovery. These stages are independent of WSVT configurations.

Require central influence, order-independent numerical results within a declared tolerance, bounded branching and termination, valid coverage and removal of obsolete downstream results. Count spatial and neighborhood lookups, interruptions, redirects, merges, accessibility iterations, observations and maximum invalidation distance alongside the original metrics. Measure velocity profiles and signed normal flux across planes. Fewer rays must reduce total work or latency to justify complexity. Independently increase unrelated empty volume at fixed geometry and surface complexity at fixed size. Compare local and downstream recomputation after one edit. Surface scaling and locality remain hypotheses. Preserve genuine distant effects.
