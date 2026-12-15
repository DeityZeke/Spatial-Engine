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
