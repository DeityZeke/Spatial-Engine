# SpatialLab project memory

Start with [Current state and handoff](HANDOFF.md) when resuming work. These notes preserve design rationale, small test cases, open questions and local setup details across conversations. The [v0.5 proposal](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.5.md) is the current design and scope reference. Earlier revisions are available as [v0.4](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.4.md) and [v0.3](../SPATIAL_ENGINE_PROJECT_PROPOSAL_v0.3.md).

| Note | Purpose |
|---|---|
| [Current state and handoff](HANDOFF.md) | Current checkpoint, verified setup and where to resume |
| [Design decisions](DECISIONS.md) | Settled decisions, their rationale and issues still open |
| [Ideas and experiments](IDEAS.md) | Specific fixtures, performance questions and future consumer experiments |
| [R1.7G evaluation inventory](R1.7G_EVALUATION.md) | Absolute costs, complete workloads, compatibility, planned ablations and acceptance criteria |
| [Future research](FUTURE_RESEARCH.md) | Provisional release, wind-first consumers, integrated simulation, domain composition, structural physics and rendering |
| [Hierarchical arena-backed storage](HIERARCHICAL_ARENA_STORAGE.md) | Optional future storage, allocation, versioning and change-stream feasibility experiments |
| [Context-derived exact spatial encoding](CONTEXT_DERIVED_ENCODING.md) | Relative positions, exact summary widths, axis projections, compact descriptors, boundaries and prepared ranges |
| [Hierarchical component composition](COMPONENT_COMPOSITION.md) | R2/R3 component condensation, relative storage, rebasing and aggregate cache dependencies |
| [Adaptive Hierarchical Flow Field](../docs/ADAPTIVE_HIERARCHICAL_FLOW_FIELD.md) | [AHFF.0 prevailing flow](../docs/AHFF.0.md), [AHFF.1 local operations](../docs/AHFF.1.md) and [AHFF.2A exact routing compression](../docs/AHFF.2A.md) |

Update these notes after a material decision, completed checkpoint, useful experiment or change in local setup. Preserve the rationale and link to the relevant proposal, fixture, report or commit when available. Label estimates and ideas separately from measurements. If a decision changes, record the reason so the next review can recover the history.

Last updated 2026-12-12.
