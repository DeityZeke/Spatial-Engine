# EF.2D · Choosing environmental representations

[Owner clarification](../SPATIALLAB_DESIGN_REFERENCE.md#6210-representation-independence) · [EF.2D observations](EF.2D.md#independent-observations) · [Earlier ownership assessment](EF.0-Architecture.md)

The physical question comes first. A velocity for a moving probe, a closed energy budget and a coupled pressure solution require different evidence. The following are design hypotheses unless linked to experiments. Storage describes the amount of state to retain and excludes indexes and history.

| Candidate and possible use | What survives and how to sample | State and interaction | Loss or failure to test |
|---|---|---|---|
| Analytical wind or heat source | Evaluate the declared function at a point or integrate over a support | Parameters per source, discover by bounds | No automatic obstacle response, history or global balance |
| [Factorized wind](AHFF.0.md) | Sample baseline plus axis terms | Sum of axis lengths, prepared point batches | Cross-axis correlation and coupled recirculation need other terms |
| [Sparse exceptions](AHFF.1.md) | Resolve inherited value and local overrides along an address | Records per changed region with local invalidation | Broad updates can erase sparsity. Missing coverage must stay explicit |
| Reservoir or compartment | Preserve inventory, sample a volume mean and integrate contacts | One state per region and oriented edge transfers | Mixed boxes in [EF.1](EF.1.md) lost stratification and exposure timing |
| Layered air | Preserve vertical inventory and profile by sampling a layer | Per-layer state and interface flux | Coarse layers missed arrival. Horizontal short circuits and moving interfaces need checks |
| Pressure or acoustic network | Sample zone potential and signed flows on paths | Nodes plus ports, exchange through shared edges | A single net flow loses counterflow. Loops require compatible constraints |
| Plume or circulation features | Evaluate centreline, width and signed return branches | Parameters per feature and affected region | Superposition can violate walls, entrainment and continuity |
| Velocity control points | Interpolate vectors within connected support | Points and weights per region, prepared positions for animation | Sparse samples miss jets and can create false divergence or leakage |
| Particles | Follow path histories or reconstruct density using a kernel | Per-particle position and optional carried quantity | Sampling noise, thin barriers and missing conservative deposition |
| River spline | Project onto a reach and evaluate cross-section or surface | Knots and section state with network junctions | Ambiguous crossings, overhangs and rapidly changing cross-sections |
| Heightfield or surface water | Query free-surface height and integrated depth | Horizontal samples or triangles with contact queries | Stacked water, overturning and subsurface circulation need more detail |
| Uniform numerical grid | Fine face exchange and cell inventories with point reconstruction | Volume divided by cell volume, retained field publication | High refinement cost, numerical diffusion, grid alignment |
| Adaptive numerical grid | Resolve selected regions and aggregate interface transfer | Active cells, transitions, flux history and remapping | Topology churn, lost subcell paths, interface leakage or double counting |
| Irregular mesh | Locate containing element and interpolate over fitted boundaries | Vertices, elements, adjacency and search structure | Sliver conditioning, moving boundaries, expensive remeshing |
| Hybrid local patch | Combine a regional background and independently solved exception | Parameters plus patch storage, transition rules and shared boundary budget | Overlap, stale boundaries, duplicate sources and unbalanced transitions |

## Smallest proposed EF.2E

Start with one replay and one observational question. Use the original heated workshop, one anchored plume plus a return branch, and one sparse set of velocity controls as a comparison. Fit on a declared early interval and test on later held-out door phases. Use the same moving probes, signed upper flow and wall tests. Measure evaluation, data production, storage, observation age, setup and transition costs against both direct grid reads and the retained grid view. If a model depends on continuous dense simulation for fitting, charge it as compression. Require independently predicted behaviour before treating it as a substitute for computation.

A cheap model may serve visual motion while failing exposure timing. Require independent ledgers, counterflow, closure and the EF.1 arrival gates before any transport claim. Keep a detailed solver available for reference, calibration or a demanding local event. Defer mixed numerical ownership until single-model evidence warrants it. This is a proposal only.
