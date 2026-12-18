# Architecture, public boundaries and ownership

[First example](../README.md) · [Principles](../SPATIALLAB_DESIGN_REFERENCE.md) · [Lifecycle and capability matrix](Consolidation.2F-Inventory.md) · [Project graph](evidence/consolidation.2f/projects.csv) · [Observed DLLs](evidence/consolidation.2f/full-api.csv)

## Which reference belongs in an application?

Arrows point from consumer to dependency. Each arrow from the first four owners is separate. No runtime library references Godot, the benchmark host, an experiment project or another environmental solver.

```text
Spatial.Wind     ─┐
Spatial.Flow     ─┤
Spatial.Thermal  ─┼──> Spatial.Core     signed lattice and installed occupancy
Spatial.Smoke    ─┘
Spatial.Reference ───> Spatial.Core     comparison assembly outside runtime solution

Spatial.Core.Next                       independent ordinary occupancy
Spatial.Objects                         independent bounds
Spatial.Carrier                         independent face flux

Spatial.Activity ────> Spatial.Core.Next     experimental sparse smoke
HeatRoom simulation ─> Spatial.Core.Next     separate enclosure reference
Godot viewer ────────> runtime + references + experimental projects + linked fixtures
```

The [actual staged binary checks](evidence/consolidation.2f/verify/) exercise the public DLLs in isolation. Core and Next own spatial addressing, visibility and traversal. Neither advances an environmental field. The two occupancy contracts deliberately have different namespaces and types. Loading a second occupancy DLL does not convert observations.

| Need | Entry point | Contract and limit |
|---|---|---|
| Installed world | [SpatialLab.OccupancyWorld](../src/Spatial.Core/OccupancyWorld.cs) | Compact by default. Lean and Uniform are explicit profiles. Check capability flags before requesting regional operations. |
| Ordinary pilot | [Spatial.Next](../src/Spatial.Core.Next/Contracts.cs) · [runnable program](../examples/Next.Sample/Program.cs) | Create a writer, Set or Replace, Publish, keep the old view, Resolve, Mask, Count and Cast. Respect alignment, signed bounds, missing bits and proof. Reacquire local handles after revisions. Direct traversal is the control. |
| Moving bounds | [ObjectIndex](../src/Spatial.Objects/ObjectIndex.cs) | Stable ordered AABB IDs. Preserve richer private discovery separately. |
| Velocity | [Wind](Wind-Integration.md) · [Flow](AHFF-QuickStart.md) | Analytical or prepared velocity and separate evolving overrides. Sample published state. Neither proves balanced volume flux. |
| Heat | [Thermal](Thermal-QuickStart.md) | Independent materials, exchange and energy. Wind can be absent. Preserve source and wall accounting. |
| Smoke | [Smoke](Smoke-QuickStart.md) | Independent mass, accumulation and ventilation. Wind and thermal effects are optional. Activity requires its own support checks. |
| Conservative delivery | [Face and BalancedFlux](../src/Spatial.Carrier/Carrier.cs) | A prescribed transfer may have a net imbalance. A compatible carrier requires shared signed faces, valid support and boundary accounting. Pressure-corrected circulation additionally solves for feedback. |
| Combining owners | [Modules example](../examples/Modules.Sample/Room.cs) | The application chooses providers, overlap, unit conversion, validity interval and delivery age. A simulation owns the effects it commits. |

**Vocabulary.** Authority survives cache invalidation. A view is a reader's immutable observation at one publication. A gap identifies unavailable support. A proof states what the query established within its bounds and budget. Resident means stored, active means requiring a named operation. Condensation shares a representation while preserving its declared semantics. Releasing history means dropping the last retained reference.

## Actual exceptions to simple dependency diagrams

* [Flow](../src/Spatial.Flow/Spatial.Flow.csproj) compiles Wind's HorizontalShelter source into its own assembly. This is a shared source dependency despite independent DLL loading. Keep one source and verify both builds after edits. Do not introduce an environmental base package for this helper.
* [Friend grants](evidence/consolidation.2f/full-api.csv) allow Tests, Viewer, Benchmarks, Scaling, Smoke.Sample, Draft.Sample and Activity.Bench specific internal access. Several separate research projects emit the name Spatial.Benchmarks. Never infer independence from a project folder. [Files](evidence/consolidation.2f/files.csv) resolves shared sources. [Project rows](evidence/consolidation.2f/projects.csv) expose explicit references, build commands and aliases. The expanded checks use private fixtures deliberately.
* Viewer and tests share Sandbox source. The viewer links chunk and layout writers, ordinary adapters and scaling fixtures and embeds saved smoke evidence. The 1B timing source supplies generated hosts. 2D extracts a pinned Activity copy. Experimental public types, diagnostic counters and policy flags remain accessible for compatibility. A public type alone does not imply a supported deployment path.
* [Adapted heat](../scripts/Consolidation2A/Thermal.cs) and converted occupancy calls are benchmark copies. Minimize conversion at a real caller before considering replacement. Keep DenseVoxelGrid, independent oblique evaluation, balanced ports, full contact regeneration and HeatRoom separate as falsifiers.
* Stable source-level project references form an acyclic graph. This does not prove temporal consistency. An absent, disabled, stale, invalidated or unresolved provider cannot silently substitute known zero. Bind by observation revision, physical overlap and time. Avoid circular same-step reads.

## Final bounded simplification review

[2E inventory and rejection tests](Consolidation.2E-Selection.md#simplification-inventory-update) remain applicable. Prefer direct masks and an ordered scan before adding interfaces or indexes. Preserve inherited authority for homogeneous volumes. Prefer analytical velocity for an occasional sample, headers and immutable pages for reusable outputs, implicit faces for a fixed enclosure, dense local arrays for loaded smoke and operation-specific inactive guards when proven safe. A carrier must retain its independent balance checks. Retain public adapters and the simple scan until a measured replacement covers their exact outputs. No generic scheduler, new indirection, research branches or solver changes were needed. The verified simplifications are build selection and navigation.

For migration see [contract mismatches](Consolidation.2A-Compatibility.md). Start by shadowing one read-only consumer. Check signed addresses, unavailable coverage, regional orientation, proof, old views, output order and conversion cost before changing its source of truth.
