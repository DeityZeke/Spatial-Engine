# Consolidation.2B | Who owns what

[Review](Consolidation.2B.md) · [Machine-readable ownership](evidence/consolidation.2b/ownership.tsv) · [Actual dependencies](Consolidation.2B-Dependencies.md) · [Reassessment](Consolidation.2B-Simplification.md)

The application selects a common physical frame and expresses dependencies. The system that owns a quantity decides how to store, change and publish it. A provider exposes a reading, support and sufficient identity. A consumer may store its own interpretation. No candidate shares mutable state across simulation owners.

| Component | Role and current authority | Storage and mutation | Mandatory input | Optional influence | Order and public boundary | Disposition and limitation |
| --- | --- | --- | --- | --- | --- | --- |
| Core math | DomainLattice defines signed addresses, depth and metric bounds | Immutable frame and value types | Frame and units | No simulation | Resolve and GetFinestBounds before exchange | Keep virtual hierarchy. Coordinate conversion is cheaper if one axis suffices. |
| Core occupancy | OccupancyWorld owns geometry and coverage | One writer, profile trees and published partitions | Lattice and assignments | External query demand | Stage, Publish, Acquire, hold view | Compact remains default. Lean and Uniform serve different scopes. |
| Next | Ordinary geometry and support | Staged blocks and shared immutable rows | Integer frame | Travel mode and external detail | Publish before Resolve, Mask or Cast | Preferred ordinary path. No arbitrary inherited authority or legacy proof budget parity. |
| Objects | ObjectIndex owns current IDs and bounds | Sorted map then copied ordered array | Half-open boxes | Application updates | Set or Remove then Publish and Query | New small public scan. Linear reads and full copies. |
| Object fixtures | AssociationItemIndex stages item membership | Fixture arrays, association directory and work counters | WorkloadItem and chosen layout | Query predicates | Add, Move, Remove, Finish, Range and Nearest | Internal research specialization. Preserve as scale control. |
| Wind | WindSource and WindField define authored velocity | Values, waves or textures | Core frame, time and source | Shelter and directional layers | Evaluate or bind an acquired geometry view | Keep public analytical entry. Regional preparation has setup cost. |
| Flow | AHFF representation of authored vectors | Factorized profiles, local operations and override maps | Core lattice and source | Residuals and support | Sample configured field or immutable local publication | Retain for reusable overrides. Avoid storing a constant per cell. |
| Active flow | ActiveLocalFlow evolves contributions | Local membership, active set and history | Authored flow observation | Moving or decaying sources | Advance owner then acquire committed vectors | Independent activity mechanism. Large active sets allocate. |
| Downstream | Geometry response derived from flow | Sweep scratch, dense output and experimental caches | Acquired geometry, incident flow and supported box | Requested directions and trace | Prepare compatible view before sampling | Flow includes wind-specific policy. Graph and directional research remain separate. |
| Carrier | BalancedFlux owns corrected volume rates | Private copied faces and temporary solve arrays | Numbered topology, conductance and signed rates | Prescribed or derived input | Construct once, consume Faces after balance | Small public candidate. No automatic geometry or invalidation. |
| Thermal | ThermalField owns energy and sources | Dense energy, material maps, private source set and snapshots | Grid and material behavior | Geometry, partition and application sources | Advance, Publish, Acquire, Sample or Average | Keep conduction. Copies and complete map changes have cost. |
| Thermal research | Refined thermal and RoomHeat own alternative energy states | Refined support, contacts, sparse seams and local maps | Compatible materials and cells | Conservative rates | Bind geometry and validated transport before advancing | Room and AirFlux internals tie correction to heat. Keep numerical references. |
| Smoke | SmokeField owns inventory, emitters and dissipation | Dense or adaptive cells, profiles, contact lists, exterior and snapshots | Own room support and intrinsic rules | Occupancy, apertures, drift and Celsius | Replace then rebind support before Advance and Publish | Public independent owner. Topology repair and snapshots remain costly. |
| Transport helpers | Map compatible faces and resolve flow | Port links, thermal stencils and consumer incidence | Shared physical overlap and boundary law | Balanced volume rates | Validate connection before consumer update | Mostly internal or source linked. No universal transport owner. |
| Sources | Application knows which contributions describe one object | Per-owner IDs and current values | Explicit enable, move and remove | Other consumers of the same ID | Register contributions before the relevant step | Keep local. No cross-owner rollback in example. |
| Observations | Each owner controls revision and retention | Immutable references or copied values | Frame and support identity | Maximum age and history demand | Acquire a committed version, retain until done | No global clock. Heat may reuse identity, smoke copies every Publish. |
| Workshop | Application chooses provider and cadence | Room instances and input readings | Public geometry, heat and smoke for this scene | Wind, sampled Celsius, separate duct | Previous temperature, current wind, smoke step then due heat | Combined example links modules by design. No provider references inside smoke. |
| Presentation | Godot owns controls, visual slices and capture | Two sessions, retained pair, display counters | Viewer assemblies and Godot | Selected demo modes | Render published snapshots | Diagnostic only. Loaded dependencies remain present. |
| Harnesses | Verification, measurement and offline inspection | Seed data, duplicates, raw windows and results | Fixture-specific assemblies | Historical comparisons | Independent workers then offline reports | Research only. Some sources linked or generated. |
| Reference and experiments | Dense oracle and competing layouts | Independent grids, micro, hybrid, ordinary and detail projects | See projects.tsv for each build | Viewer, tests and controls | Compare only matched contracts | Retain evidence without runtime selectors. |

## Spatial agreement

Use signed half-open bounds in a named local frame. A logical index at pitch 2ᵏ m is floor(x / 2ᵏ), including immediately below a negative seam. Parent indices use arithmetic right shift. Overlap needs a strictly positive intersection. In the [alignment test](../scripts/Consolidation2B/Checks.cs) one 32 m root has ten virtual levels. 4 m air, 1 m geometry, 0.25 m sites and 1/32 m detail occupy 128, 32, 8 and one finest ticks per edge. All 84 combinations of pitch, displacement and signed position through ±2³⁵ m agree with literal floor, parent and containment. This checks conversion. It does not create a quarter-metre heat solver in the workshop.

1. Use existing DomainLattice for full addresses, independent axes, range checks and parent relations. WindShelter requires the same instance as the occupancy provider.
2. Use a small dyadic conversion when only one index is required. The test function assumes representable powers and positions. Preserve negative underflow handling and validate the target domain before promoting it to a public helper.
3. A local explicit conversion is adequate at fixed pitch. Smoke uses signed quarter-metre sites. Thermal samples use metres. Next consumes grid units. Do not cast between nominally similar coordinate types without checking origin, scale, coverage and the requested time.

No additional math DLL justified. Long-term candidates should accept a documented frame rather than reconstructing implicit conventions in each sample.

## Inputs and ordering

| Reading | Required evidence | Consumer response |
| --- | --- | --- |
| Point or region | Owner and committed geometry, signed position or box, known coverage | Use exact cells for topology. A mask has separate gaps. Reject missing required support before rebinding. |
| Wind | Velocity, support, direction basis, age and speed bound | Smoke needs an area-averaged normal for each face in this law. The application projects a prescribed strip onto face area. |
| Temperature | Celsius, valid support and maximum | The smoke adapter samples prior heat in metres. Outside support returns null and intrinsic rise continues with a missing-read counter. |
| Material | Solid classification and consumer-owned properties | Thermal mapping assigns heat capacity and conductivity, accounting for replacement energy. |
| Carrier | One orientation, shared rates, volumes, boundaries and matching topology | Verify balance before transfer. The receiver sets its own stability limit, advects its own quantity and records exports. |
| Object | Bounds and retained ordered view | Query without terrain or environmental dependencies. |

[Room](../examples/Modules.Sample/Room.cs) explicitly sequences a 40 Hz smoke owner, 20 Hz heat and a 10 Hz on-demand wind evaluation. Temperature uses the prior committed observation. The wind cache is valid through age three smoke ticks at acquisition. Geometry changes invalidate it immediately. Heat influence expires after two ticks in this demonstration. Pausing heat freezes its clock. The fixture uses serialized local updates, with no atomic world-wide transaction or catch-up on resume. For two-way influences use committed inputs from an earlier step or a declared bounded order. Never invoke the provider's Advance from Sample.

| Condition | Workshop policy |
| --- | --- |
| Absent or deliberately removed | Detach provider and continue intrinsic transport. No ongoing sample work. |
| Known zero | Preserve the declared zero state. Zero velocity can bypass drift. Zero °C is a valid thermal input and changes rise. |
| Known nonzero | Bind an immutable strip or temperature observation for the entire smoke step. |
| Missing or stale optional input | Preserve reason in application state and withdraw the influence. Intrinsic behavior continues. An issued draft on invalid support must be reacquired. |
| Unavailable required geometry or incompatible carrier | Reject binding or construction. Do not publish as clear geometry or zero transport. |

The narrow wind example measures a single downstream probe to drive a two-metre doorway strip. Closing the door blocks that input. It cannot resolve general upstream or recirculating velocity. Wind and heat bindings are independently replaceable. Application readings identify source, revision and tick where needed. A new source may start at the same revision. Use the observation identity and support together, especially across replacement. Topology identity for BalancedFlux is an application obligation.

## Conservation belongs to the consumer

[5A](Sandbox.5A.md) measured 159.377 K uniform drift from raw A1 despite small global discrepancy. Correction reduced drift to 2.78×10⁻¹⁰ K and cost 190.97 CPU ms per simulated second in that experiment. A plausible velocity is insufficient for a conservative thermal claim. Wind owns velocity. A connection builder owns open face geometry and signed integration. Carrier owns the copied rates, compatible boundary solve and residual. Cache by geometry, topology, parameters and applicable input, never just by speed. The receiving solver owns energy or mass and any loss, mixing, source and reset rules.

[BalancedFlux](../src/Spatial.Carrier/Carrier.cs) uses the existing correction on explicit faces. Positive Q leaves A. B = −1 denotes exterior. Zero conductance holds the prescribed rate fixed. Verify compatibility per connected component and fail on nonconvergence or residual beyond 10⁻⁹. The independent duct checks two unit volumes, unit volumetric heat capacity, inlet and outlet and an interior donor transfer. At dt = 0.1 and rates 0, 0.5, 2 and 3 the pulse raises the second cell by 4Q and preserves total heat adjusted for boundaries. Uniform 30 °C stays uniform. The wind-driven case plugs the strip speed into a unit-area inlet. The room conduction model remains separate. A general port mapper, pressure history and fully coupled conservative room are outside this test.

## Sources

A torch with application ID 7 registers watts and emitted units per second independently. Turning it off removes both contributions. The test retained previously injected heat and emitted smoke. A future light could withdraw immediate illumination while heat continues conducting. A fan can change a velocity reading or cooling boundary. Count a transported quantity once even if several providers describe the same physical effect. Future water, precipitation, moisture and fire each need their own persistent ledgers, units and removal semantics. A local ID map and explicit calls suffice here. Transactional failure across many owners would require a separate contract.
