# Capability and dependency catalogue

Applies to every implementation at the [manifest revision](manifest.json). Source paths are relative to the recovered root. Use the project file and its full list of inputs in the manifest together with [individual hashes](files.csv). Builds use Directory.Build.props and global.json. Recovery results and fixtures are described [here](README.md). The disposition concerns the new experiment only. No supported owner changes.

A means direct reuse, B small adaptation, C cheaper optional alternative, D independent control, E newer candidate awaiting verification, F open research and G historical tooling only.

| Path or project | Contract and evidence | Disposition |
|---|---|---|
| src/Spatial.Wind | WindSource, WindTexture, WindField and WindRegionSampler provide constant, procedural or texture motion, quantized and prepared batch sampling. HorizontalShelter, WindShelterLayer and WindDirectional add obstruction and local steering. [R2.4](../../docs/R2.4.md) | C prescribed alternatives. B for sampling. Clearance requires real coverage. No pressure guarantee. |
| src/Spatial.Flow | FlowVectorCodec, DirectFlowField, LocalFlowField and ActiveLocalFlow preserve factorized, anisotropic, compressed sparse overrides and evolving activity. ResponsiveFlow and DownstreamWind provide shelter and directional response. [AHFF](../../docs/AHFF.3A.md) | C or D. Prepared velocity need not conserve face flux. F for durable disturbance and resolution semantics. |
| src/Spatial.Thermal | ThermalField and RefinedExchange own material heat, conduction and sources. RoomHeat, RoomSupply, LayeredAir, PortPatch and SeamTransport cover acquisition, topology, reduced air and conservative seams. [Material review](../../docs/Architecture-Review.1D.2A.md) | B energy and acquisition controls. C layered air. D editable rooms. Anomaly is not material energy. |
| src/Spatial.Smoke | SmokeField, Adaptive, Connectivity, Ventilation, Replenishment and SmokeTemperature own inventory, boundary escape, persistence and retirement | D lifecycle and substance control. F for mixed resolution. A passive scalar cannot replace these semantics. |
| src/Spatial.Carrier | Carrier.cs Face and BalancedFlux define shared rates on a network | B shared exchange pattern. D independent network. Requires compatible volume and conservation laws. |
| src/Spatial.Core, Spatial.Core.Next, Spatial.Reference | Spatial queries, published occupancy and dense reference. [Review](../../docs/Architecture-Review.1B.md) | Core supported, Next successor candidate, dense reference D. B for mask acquisition. Preserve nonresident state. |
| src/Spatial.Objects, Spatial.Volumes, Spatial.Observations | ObjectIndex, VolumeRegistry, ConnectivityView, Observation and Region expose discovery, physical links, channel permissions, independent sampling and retirement. [EF.4C](../../docs/EF.4C.md) | Optional integration B. Independent external owners. No need for these services in numerical advance. |

Wind, Thermal, Smoke, Reference and Flow each use Core. Flow also compiles Wind/HorizontalShelter.cs. Next compiles Core/CellRayStepper.cs with SPATIAL_NEXT_STEPPER, no Core DLL. Observations → Volumes → Objects. Carrier, Core and Objects have no other spatial reference. No reverse environmental dependencies. The recorded Compile directives are required even for independently deployed binaries.

## Experimental inventory

All rows under experiments are research code. Contracts are internal. The outputs and limitations in linked reports remain authoritative. Each Environmental.* project includes its own runner and relevant cases. The manifest lists links, including source-only edges and subprojects. Closing those links transitively within the bundle also supplies EF fixture dependencies.

| Environmental.* suffix | Contract, reference and disposition |
|---|---|
| Foundation, Rooms, Coupling | [EF.0](../../docs/EF.0.md) and [EF.1](../../docs/EF.1.md). Independent domains, door and zone exchanges. B for conservative ownership, D partition controls. |
| Pressure, Convergence, Hierarchy | [EF.2A](../../docs/EF.2A.md) through [EF.2D](../../docs/EF.2D.md). Pressure gauges, synchronized connected solves, schedules, hierarchy and coarse correction. D/F. Solver validity depends on connectivity. |
| Features, Observations | [EF.2E](../../docs/EF.2E.md), [EF.2F](../../docs/EF.2F.md). Feature and prepared observation costs. B selective preparation only after enough compatible reads. |
| Transit, Condensation | [EF.2G](../../docs/EF.2G.md), [EF.2H](../../docs/EF.2H.md). Persistent transfer and pipes. D/F. Condensation can lose future detail. |
| Grouping, ThroughFlow, MovementReuse | [EF.3A](../../docs/EF.3A.md) through [EF.3C](../../docs/EF.3C.md). B proven compatible passive movement. F for changing or feedback-coupled fields. Revalidate work on edits. |
| Island, IslandFidelity and Control | [ED.0](../../docs/ED.0.md), [ED.1A](../../docs/ED.1A.md). A terrain, lid, moisture and surface rules, D original hourly fingerprints, E fidelity configuration. Closed ceiling and wet drift unresolved. |
| VerticalMomentum, Mixing and Control | [ED.1B.1](../../docs/ED.1B.1.md), [ED.1B.2](../../docs/ED.1B.2.md). A section prediction, pressure, donor and explicit mixing. D signed momentum and thermal line tests. Unresolved numerical diffusion. |
| Transport and Reference/History | [ED.1B.3](../../docs/ED.1B.3.md). A scalar limiter, B prescribed tests, D donor and T1. G text generation. Preserve severe vortex and coastal qualifications. |
| HeatRoom/Simulation | [HeatRoom](../../docs/Consolidation.2E-HeatRoom.md). D room geometry, local feedback and occupancy acquisition. Excludes presentation evidence. |

Additional controls include tests/Spatial.Tests, RoomHeat.Materials, Architecture.Review, PrivateMath and Next.Tests, public examples including Fire, Downstream, Draft and Scaling, benchmark definitions, fixtures and consolidation probes. Their role is D. Optional host projects and project-wide scripts are preserved as context and can require separate data or Godot. Refer to [architecture contracts](../../docs/Architecture-Review.1A.md), [acquisition comparison](../../docs/Architecture-Review.1C.md), [consolidation](../../docs/Consolidation.2E.md) and the evidence index for raw performance obligations.
