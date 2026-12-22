# Spatial support and compatibility register

[Current build guide](SPATIAL_FOUNDATION.md) · [Detailed semantic matrix](Architecture-Review.1D.3A-spatial.md) · [Original quick start](SpatialKernel-QuickStart.md)

**CURRENT** covers Spatial.Core.Next and the independent Objects, Volumes and Observations contracts. **COMPATIBILITY** retains supported capabilities and existing consumers, including the original Spatial.Core in namespace SpatialLab. **EXPERIMENTAL** covers private Dynamics research, research hosts and unqualified extensions. **HISTORICAL** covers frozen controls, results and [recovery](../archive/Environmental/README.md). Archival status of an experiment does not determine runtime support.

[1D.3B.2](Architecture-Review.1D.3B.2.md) adds a separate [numerical selection](ENVIRONMENTAL_DYNAMICS.md). Dynamics 1.0.0.0 exports Motion.PrescribedVelocity, Motion.Axes, Energy.HeatPair and Energy.HeatBalance under Dynamics. Check signatures, dependencies and the six retained grants with eng/Verify-Dynamics.ps1. Windward and historical verification still have privileged access. Keep the existing ten-project compatibility selection.

## Original Core obligations

| Capability and consumers | Reason and current Next limit | Eventual destination and release gate |
|---|---|---|
| DomainLattice, CellAddress, centre conversion and relative cells. Occupancy sample, Viewer and legacy environmental geometry | Signed root and local indices plus logical depth. Next provides finest integer coordinates and fixed roots | Optional mapping only after signed, odd-depth, parent/child, centre and boundary round trips |
| Independent logical depth and anisotropic metric. Region tools and thermal refinement | Logical levels through 30 subject to profile, different binary scales per axis with shared depth. No arbitrary axis branching promised. Next has a unit grid | External transform if sufficient. Compare projected rays, origins, resolutions and exact versus covering boxes |
| Variable regions and classification. RoomHeat material queries, tree traversal and Viewer | Core addresses multiple widths. Neither API provides an unrestricted single-call arbitrary rectangular operation. Next admits aligned 4/8/16. | Bounded tiling and fringe masks for suitable clients. Prove partial support, costs and alignment before switching |
| Inherited uniform full, empty and unavailable replacement. Uniform sample, huge regional workloads and regression tests | Next would touch many roots even for one homogeneous span | Preserve optional storage until huge solids, sparse holes, ordered edits and history match with bounded backing |
| Exact hierarchical counts and evidence. Compact/Uniform regional clients | UInt128 lower bound plus coverage and stop. Next has int and gap per admitted cube | Checked disjoint reduction or optional hierarchical reader after exact, incomplete and early-stop tests |
| Sparse long traversal. Viewer, ray and exposure controls | Deep support and tree skips differ from Next Direct, Clip and Coarse. Long misses and changed envelope costs matter | Keep existing traversal until broad sparse, known gaps, clipping, extreme coordinates, budget and repeated removal costs pass |
| Work and output limits. Inspection, discovery and retained readers | Old profile-specific regional WorkBudget and EvidenceSatisfied, partial prefixes and depth limits have no general Next inverse | Keep proof readers. Require named result mapping, earlier gap, exact capacity, independent geometry and historical proofs |
| Storage encoding and coverage. Legacy materials, WSVT and consumer controls | Private interleaved Morton order and historical known planes differ from linear Next gaps. Compact/Lean coverage writes use whole tiles | Translate at a validated boundary only. Compare all 64 basis positions, semantics and cross-root seams |
| Publication identity. Existing readers and adapters | Core value view identifies backing, Next reference identifies publication. No shared clock or atomic cross-world transaction | Hold old observations. Require concurrent acquisition, restore, lifetime and failure equivalence before any switch |

Preserve the [ten-project solution](../eng/SpatialLab.Runtime.slnx). Wind, Flow, Thermal and Smoke require original Core. Flow also compiles Wind's HorizontalShelter.cs, without a binary Wind edge. Carrier is independent. Reference remains a research control on Core. See [assembly references](evidence/architecture.1d.3b.1/references.txt) and [compile lists](evidence/architecture.1d.3b.1/inputs.jsonl).

Keep all assembly names, namespaces, enum values, persisted identities and existing client paths. Future naming changes need separate consumer, serialization and deployment review. No forced conversion, automatic universal adapter or retirement is authorized.

## Environmental obligations

Build SpatialLab.Runtime and run the [Compatibility and Full checks](WORKSPACE.md#verification). Keep current paths and the matching revision of shared sources, profiles, fixtures and independent client tests. Run the named examples and compare stored traces before replacing a mechanism. Recover frozen EF experiments through the [source index](../archive/README.md). That archive covers a historical subset of these inputs. It cannot substitute for maintaining today's clients.

| Library | Purpose and consumers to preserve | Missing equivalent and retirement test |
|---|---|---|
| Spatial.Wind | Wind.Sample, Viewer and shelter controls use geometry-aware steering and prepared fields | Dynamics supplies prescribed inputs only. Match exposed, sealed and opening cases, sampling and preparation costs |
| Spatial.Flow | Flow.Sample, Observations.Sample and the EF reference use hierarchical, factorized and locally active flow | Preserve inherited values, guarded reuse, invalidation, historical views and update cost in active and idle cases. Verify the linked shelter source |
| Spatial.Thermal | Thermal.Sample, Scaling.Sample, Viewer and benchmark controls need geometry-dependent exchange | HeatPair covers two capacities. Require material, connectivity, refinement, regional edit and energy ledger parity for the rest |
| Spatial.Smoke | Smoke.Sample and accumulation and ventilation controls need persistent distribution | No supported successor. Match replenishment, hatch discharge, ledger, obstacle and long-run retention tests |
| Spatial.Carrier | Viewer and conservative transport controls and original EF bridge use shared face exchange | Preserve direction, finite supply, conservation, boundary and timestep checks without pulling in an atmospheric solver |

Retire a component only after identifying and migrating every consumer, qualifying recovery and proving the named contracts, costs and failure behavior. Extract a useful operator into the appropriate owner when a current need or matched measurement justifies it. Preserve attribution, negative cases and differential tests. Keep historical dependency graphs out of current libraries.
