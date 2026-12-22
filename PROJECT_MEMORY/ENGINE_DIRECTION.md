# One spatial engine, selectable environmental capabilities

**Maintain administrative information with the owner responsible for changing it. Publish only the information required to interpret, discover and safely consume the resulting spatial state.** [3B.4C](../docs/Architecture-Review.1D.3B.4C.md) readers need immutable group presence, while the writer needs exact populations. Readers that return counts, distinguish uncertainty, carry historical proofs or resume bounded traversal need sufficient information tied to their own revision. Include that information or a correct immutable derivation. Never consult a later writer to answer a historical query. Charge private state, recovery, capacity changes and retained views when evaluating this separation.

[3B.4B](../docs/Architecture-Review.1D.3B.4B.md) demonstrated a useful ownership boundary. Resolve final membership once per publication. Writer-only support metadata can maintain exact reader bounds without adding historical state. Budget-sensitive proofs require matching clipping intervals. Keep reader-visible summary membership independently available. Qualify each reuse against complete workflows and worst-case retirement.

[3B.4A directory research](../docs/Architecture-Review.1D.3B.4A.md) leaves the supported directory intact. Evaluate current residency, historical sharing, lookup and complete publication together. Preserve signed identities, independent readers and unchanged observations. Wider hashing improves many distributions but provides neither spatial ordering nor a worst-case bound. See [review sequence](FUTURE_RESEARCH.md#foundation-sequence).

[3B.3 workspace and ownership](../docs/WORKSPACE.md) · [Supported build](../eng/Current.md) · [Compatibility requirements](../docs/SPATIAL_COMPATIBILITY.md) · [EF and atmospheric recovery](../archive/README.md). The accepted 3B.2 public scope continues. Retain experimental owners and historical controls separately.

**Current selection at [1D.3B.2](../docs/Architecture-Review.1D.3B.2.md).** Use Spatial.Core.Next for ordinary occupancy. Keep Objects, Volumes and Observations optional, original Core in supported compatibility maintenance and [Dynamics](../docs/ENVIRONMENTAL_DYNAMICS.md) independent with only prescribed velocity and two-capacity heat public. Games exercise and inform common engine capabilities. Identify missing general environmental mechanics and implement them in their engine owners before substantial game simulation expansion. Games own interpretation, construction, presentation, controls and gameplay policy.

Environmental simulation is one important use of the engine. The broader objective is efficient storage, discovery, traversal, filtering, retrieval and processing of independently owned spatial information. Keep ordinary spatial use free of environmental costs and assumptions. Different workloads can justify different storage, traversal and acceleration. Preserve [ESC and CDST](FUTURE_RESEARCH.md#proposed-external-spatial-comparison-and-content-driven-compaction) as proposed comparisons.

**[1D.3A proposal for review](../docs/Architecture-Review.1D.3A-destination.md).** Qualify Next for ordinary occupancy, retain legacy proof and uniform requirements, keep Objects, Volumes and Observations optional, and qualify prescribed velocity and heat independently in Dynamics. Preserve the assembly identities during review. These are proposed boundaries. Current source packaging and game access still cross them.

**Foundation goals after [ED.1B.3C.2](../docs/ED.1B.3C.2.md).** Work toward one ordinary current spatial core with independently usable capabilities and one maintained Environmental Dynamics numerical foundation with selectable, composable capabilities. Keep integration explicit and optional for voxel and free-form construction consumers. Minimize active duplication. Retain recoverable historical implementations and extract superior mechanisms with provenance and comparative evidence. Windward remains an independent active consumer, excluded from general archival or retirement. The [assessment sequence](FUTURE_RESEARCH.md#foundation-sequence) authorizes no migration on its own.

**Engine first.** Reusable spatial and physical behaviour belongs in its appropriate engine or optional module. Windward supplies authored geometry, material choices, appliance settings, controls, presentation and persistence. Record any missing contract and prove it headlessly in the intended owner before expanding gameplay. Explicitly prescribed inputs remain legitimate selectable capabilities. Distinguish them from simulated effects. A successful game demo alone cannot establish a general solver. Apply the [readiness criteria](../docs/ED.1B.3C.1-capabilities.md) to independent applications.

Owner direction · 20 December 2026. This is the long-term purpose of the [design reference](../SPATIALLAB_DESIGN_REFERENCE.md). See the [handoff](HANDOFF.md) for what is implemented and the [roadmap](FUTURE_RESEARCH.md#architecture-review) for proposed work. No migration or retirement follows from this direction alone.

21 December 2026 · Keep the active workspace focused on current implementations, real consumers, necessary tools and live comparisons. Preserve findings and independently reproducible controls. Retire a superseded copy once its dependencies, verification and recovery are secure. Change one mechanism inside its living owner where possible. Keep specialized alternatives when their semantics or demonstrated costs warrant them. See the [environmental implementation map](ENVIRONMENTAL_ARCHITECTURE.md).

For every experiment, [compare with relevant historical performance and consider reuse](../SpatialLab-Experiment-Method.md). Preserve successful mechanisms across implementation generations. Bring a proven operation and its tests into the current owner without importing obsolete dependencies. Verify its benefit under current workloads.

## The foundation

Aim for **one coherent ordinary spatial engine**. It should serve Windward's continuous coordinates, irregular modular construction and independently simulated regions, a destructible voxel application, block construction and simulation, sparse large worlds, small dense simulations and possible non-game consumers. Each application owns its gameplay, world rules and presentation. Spatial queries must work without environmental simulation.

Core and Next are independently deployable during this transition. Next began as a simplified successor and leads the ordinary successor candidates. Selection depends on actual capability, correctness, maintenance and complete workload cost. This supersedes any reading of previous separation decisions as a requirement for two permanent ordinary engines. Keep [1B's deployment evidence](../docs/Architecture-Review.1B.md) and small dependency closures. A coherent contract can span several libraries and storage backends. Final name, packaging and architecture remain open.

### Preserve requirements before selecting implementations

| Requirement to assess | What a future inventory must establish |
|---|---|
| Logical identity and addressing | Domain-local coordinate frames, scale, origins, signed precision at large translations, lattice depth independent of records and traversal |
| Different resolution needs | Independent operating bands, arbitrary logical-region operations, what each conversion preserves or loses |
| Authority and availability | Sparse residency, proven empty versus unknown or unavailable, uniform inherited values and sparse exceptions |
| Time and observation | Immutable publication, retained past views, reusable local readers, preparation lifetime and invalidation |
| Query evidence | Point, region, occupancy masks and directional results, candidate versus proof, earlier gaps, work limits and stopping rules |
| Representation choices | Independent storage, traversal and acceleration choices with matched coverage, editing and ownership costs |

Trace each need to real consumers and future application requirements beyond Windward. It may belong in the ordinary successor, an optional module, private mathematics, a conversion boundary, a specialized backend, an adapter or a historical reference. Preserve a demonstrated capability even if its original API changes. An apparently equivalent name or common layout is insufficient evidence of equivalent semantics.

## Why consumer migration paused

The owner reconsidered porting all consumers while alternative environmental approaches were being investigated. Recreating every current algorithm in Next could duplicate work that subsequent simulation research changes substantially. Existing Wind, Flow, Thermal, Smoke and Carrier capabilities remain valuable as supported implementations where in use, runnable controls, tested algorithms and potentially cheaper independent alternatives. Inventory reuse, replacement, optional operation and retirement separately. Keep live consumers supported until an explicit disposition and verified replacement or preservation strategy exist. No blanket migration or deprecation.

## Environmental simulation and optional libraries

[Environmental Dynamics](ENVIRONMENTAL_DYNAMICS.md) aims to demonstrate independently evolving, causally connected environments. Validate the coordinated reference first. Later extract useful capabilities while retaining a reproducible full coupled calculation. A consumer should be able to choose inexpensive prescribed wind or a local heat model without installing or advancing complete weather.

* Distinguish the physical quantity and units, authoritative state, numerical evolution, storage, observation, fidelity settings and application response. For example, sampled velocity can come from a constant, procedure, prescription or simulated pressure and buoyancy. These can support different claims about transport.
* Preserve independent spatial ownership and channel associations, [connections](../docs/EF.4B.md) and [observation](../docs/EF.4C.md). Closely coupled processes can share state, ordered stages and an integration interval. Separate clocks, objects, event buses and assemblies for every variable would require justification.
* Investigate spatial velocity and pressure, buoyancy and circulation, material heat storage and transport, moisture, evaporation, condensation, clouds and precipitation, smoke, ash and other transported substances. Include localized fire and combustion inputs, obstacle shelter, wakes, ventilation, surface water, drainage, streams, accumulation and flooding. Preserve lightweight options, prepared observations, history and persistent activity.

## What players should experience

Regional weather interacts locally with editable construction. A wall, window or opening can shelter or transmit different channels differently. Torches, stoves, campfires, forges and furnaces can leave heat pockets. Wind can carry smoke through vents. Rain can collect, feed streams and flood underground spaces. Consequences persist outside observation. Choose simulation detail by physical requirements, activity, gameplay relevance and available resources. A dormant source can leave an active field.

Future accelerated environmental history could inform climate, lakes, rivers, vegetation and ecology during world generation. The goal is convincing causal behavior for games. Scientific forecasting is outside scope. Require robustness against resolution, arbitrary numerical ordering, boundaries and grid alignment before turning simulated structures into permanent geography. [Dry movement evidence](../docs/ED.1B.2.md) illustrates why a stable bulk statistic cannot certify a local extreme.
