# SpatialLab project memory

Start with the [current handoff](HANDOFF.md), [developer guide](../docs/WORKSPACE.md) and [offline workspace inspector](../docs/evidence/architecture.1d.3b.3/index.html). [Current support](../docs/SPATIAL_COMPATIBILITY.md) · [Historical recovery](../archive/README.md) · [Decisions](DECISIONS.md) · [Roadmap](FUTURE_RESEARCH.md#foundation-sequence).

Keep enduring principles in the design reference. Record current implementation ownership and experiment disposition under the [lifetime rules](../SpatialLab-Experiment-Method.md#experiment-lifetime). Preserve historical measurements and unresolved failures.

<details>
<summary>Earlier checkpoint notes and reference links</summary>


**[Owner direction](ENGINE_DIRECTION.md)** · One eventual ordinary engine. Preserve capability by requirement and independent deployment where useful. Existing environmental consumers remain supported while alternatives are evaluated.

**[Environmental implementation map](ENVIRONMENTAL_ARCHITECTURE.md)** · [Current code and verification](../experiments/Environmental.Dynamics/README.md) · [ED.1B.3C for review](../docs/ED.1B.3C.md) · [Research sequence](ENVIRONMENTAL_DYNAMICS.md).

**[ED.1B.2 · Dry thermal width and mixing](../docs/ED.1B.2.md) accepted with qualifications** · [Replay](../docs/evidence/ed.1b.2/mixing.html) · [Performance](../docs/ED.1B.2-performance.md) · [Reproduce](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Mixing/README.md). Ordinary width stabilized with thermal diffusion. Neutral extremes and signed heat need separate tests. See [current workflow and handoff](HANDOFF.md).

**[Architecture Review.1D.2](../docs/Architecture-Review.1D.2.md) for review** · Private stepper link, separate quarter-metre formulas, [timing qualifications](../docs/Architecture-Review.1D.2-performance.md) and [two historical geometric failures](../docs/Architecture-Review.1D.2.md#geometric-counterexamples). Full verification now runs both material and mathematical regression clients.

**[Architecture Review.1D.1](../docs/Architecture-Review.1D.1.md) accepted** · 1A–C accepted with qualifications. Installed RoomHeat now uses existing regional copy capability for mixed materials, retaining Lean's exact fallback. [Confirmed workshop reduction of 16.00%](../docs/Architecture-Review.1D.1-performance.md). Keep Core and Next independent. [Provisional sequence](FUTURE_RESEARCH.md#architecture-review).

**[Architecture Review.1C](../docs/Architecture-Review.1C.md) accepted** · [Room inspection](../docs/evidence/architecture.1c/room.html) and [performance](../docs/Architecture-Review.1C-performance.md). Keep ownership independent. Compact word access recovered most of the measured thermal gain.

**[Architecture Review.1B](../docs/Architecture-Review.1B.md)** · [Interoperability](../docs/Architecture-Review.1B-mathematics.md), [DLL and source inventory](../docs/Architecture-Review.1B-assemblies.md) and [acquisition costs](../docs/Architecture-Review.1B-performance.md). 1A accepted, full build corrected, 1B accepted.

**[Environmental Dynamics status and owner direction](ENVIRONMENTAL_DYNAMICS.md)** · [ED.1B.1](../docs/ED.1B.1.md) accepted as experimental research · [Compare dry sections and coast symmetry](../docs/evidence/ed.1b.1/atmosphere.html) · [Costs](../docs/ED.1B.1-performance.md).

ED.0 and [ED.1A](../docs/ED.1A.md) accepted with qualifications · [Compare island atmospheres](../docs/evidence/ed.1a/island.html) · [Cost](../docs/ED.1A-performance.md).

**[Environmental Dynamics](FUTURE_RESEARCH.md#environmental-dynamics)** · Independent [ED.0 island](../docs/ED.0.md), [recorded atmosphere](../docs/evidence/ed.0/island.html) and [costs](../docs/ED.0-performance.md).

**[Architecture Review.1A](../docs/Architecture-Review.1A.md)** · Current project boundaries, ownership, consumer call paths, [conversion checks and build qualification](../docs/Architecture-Review.1A-contracts.md) and [provisional experiments](FUTURE_RESEARCH.md#architecture-review). Keep the parallel Windward review status in [HANDOFF](HANDOFF.md).

**[Authority and prepared observations](../SPATIALLAB_DESIGN_REFERENCE.md#6211-authority-and-prepared-observations)** · Observation preparation and retirement preserve authoritative state. Document provider, channel, fidelity, support, age and lifetime. A shared index does not require universal caching or per-read accounting.

**Read first.** The [owner clarification](../SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) keeps the engine independent of game and simulation representation. A spatial index can refer to externally computed observations. Never infer a required numerical mesh, voxel world or universal update cadence from an experiment.

[Current handoff](HANDOFF.md) · [Volume registry](../docs/EF.4A.md) · [Consolidation inventory](../docs/Consolidation.2F-Inventory.md) · [Research index](../docs/RESEARCH.md) · [Earlier handoff notes](HANDOFF-HISTORY.md)

Start with the handoff when resuming work. Project memory records the current implementation, decisions, small test cases and local setup details. The Design Reference describes enduring project direction, the Adaptive Operating Band describes proposed research, and checkpoint reports contain measured evidence. The original project scope is preserved in the v0.5 proposal and its earlier revisions. [Current state and handoff](HANDOFF.md) · [Design Reference](../SPATIALLAB_DESIGN_REFERENCE.md) · [Adaptive Operating Band](../docs/SPATIALLAB_ADAPTIVE_OPERATING_BAND.md) · [v0.5](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md) · [v0.4](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.4.md) · [v0.3](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.3.md)

Sandbox.0 and Sandbox.0-D are accepted. Sandbox.1A completed camera-local terrain preparation for review. WSVT.0 retained Compact. The Design Reference governs the enduring architecture, and the Adaptive Operating Band describes consumer-specific physical specialization. [Development sequence](HANDOFF.md#next-development-sequence) · [Sandbox.1A results](../docs/Sandbox.1A.md) · [Sandbox.0-D results](../docs/Sandbox.0-D.md) · [WSVT.0 results](../docs/WSVT.0.md) · [WSVT specification](../docs/SPATIALLAB_WSVT_RESEARCH_SPEC.md)

</details>

| Note | Purpose |
|---|---|
| [Current state and handoff](HANDOFF.md) | Current checkpoint, verified setup and where to resume |
| [Design decisions](DECISIONS.md) | Settled decisions, their rationale and issues still open |
| [Experiment dispositions](EXPERIMENT_DISPOSITIONS.md) | Supported paths, current controls, deferred ideas and reasons to revisit them |
| [Ideas and experiments](IDEAS.md) | Specific fixtures, performance questions and future consumer experiments |
| [R1.7G evaluation inventory](R1.7G_EVALUATION.md) | Absolute costs, complete workloads, compatibility, planned ablations and acceptance criteria |
| [Future research](FUTURE_RESEARCH.md) | Provisional release, wind-first consumers, integrated simulation, domain composition, structural physics and rendering |
| [Hierarchical arena-backed storage](HIERARCHICAL_ARENA_STORAGE.md) | Optional future storage, allocation, versioning and change-stream feasibility experiments |
| [Context-derived exact spatial encoding](CONTEXT_DERIVED_ENCODING.md) | Relative positions, exact summary widths, axis projections, compact descriptors, boundaries and prepared ranges |
| [Hierarchical component composition](COMPONENT_COMPOSITION.md) | R2/R3 component condensation, relative storage, rebasing and aggregate cache dependencies |
| [Adaptive Hierarchical Flow Field](../docs/ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md) | [AHFF.0 prevailing flow](../docs/AHFF.0.md), [AHFF.1 local operations](../docs/AHFF.1.md), [AHFF.2A exact routing compression](../docs/AHFF.2A.md), [AHFF.2B direct records](../docs/AHFF.2B.md) and [AHFF.3A active flow](../docs/AHFF.3A.md) |

Update these notes after a material decision, completed checkpoint, useful experiment or change in local setup. Preserve the rationale and link to the relevant proposal, fixture, report or commit when available. Label estimates and ideas separately from measurements. If a decision changes, record the reason so the next review can recover the history.

Last updated 2026-12-22.
