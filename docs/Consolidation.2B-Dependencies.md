# Consolidation.2B | Independent use and dependencies

[Review](Consolidation.2B.md) · [Ownership](Consolidation.2B-Ownership.md) · [Compiled inventory](evidence/consolidation.2b/projects.tsv) · [Source membership](evidence/consolidation.2b/sources.tsv) · [Types](evidence/consolidation.2b/types.tsv) · [Runtime clients](evidence/consolidation.2b/clients/launches.csv)

## Before

Arrows point from a caller to a requirement. Dotted lines indicate fixture or source access. The installed references below remain in place.

```mermaid
flowchart LR
    Wind & Flow & Thermal & Smoke --> Core
    Scaling --> Flow & Thermal
    Draft --> Scaling & Smoke
    Scaling -.-> PortProjection
    Viewer -.-> PortProjection
    Tests & Benchmarks & Viewer -.-> AssociationItemIndex
    Viewer --> GodotSharp
    Viewer --> Next & Core & Wind & Thermal & Smoke & Flow
```

[1A](Consolidation.1A-Dependencies.md) found that an external caller needed fixture access to run object and balance examples. [Existing probes](evidence/consolidation.2b/verifyQuick/clients.txt) still fail as expected with CS0122 for both names. Reflection diagnostics in the old suite exercise implementation details. They cannot establish public usability.

## Added routes

```mermaid
flowchart LR
    ObjectClient --> Objects
    FaceClient --> Carrier
    OrdinaryClient --> Next
    WindClient --> Wind
    FlowClient --> Flow
    HeatClient --> Thermal
    SmokeClient --> Smoke
    Wind & Flow & Thermal & Smoke --> Core
    RoomExample --> Core & Thermal & Smoke & Wind & Carrier
    ModuleLab -.-> RoomExample
    ModuleLab --> GodotSharp
```

[Program](../examples/Modules.Sample/Program.cs) compiles seven ordinary console applications against Release DLLs by path, with separate output directories. Each checks both the entire local DLL list and loaded Spatial or Godot assemblies. Mandatory runtime libraries below exclude .NET. The selected external clients have no friend grants, reflection into internals, fixture links or project references. The room application is compiled separately into the test host and viewer.

| Client | Local and loaded Spatial DLLs | Exercised |
| --- | --- | --- |
| [Next](evidence/consolidation.2b/clients/Next1.log) | Core.Next | Batched signed writes, mask, retained empty view |
| [Objects](evidence/consolidation.2b/clients/Objects1.log) | Objects | Registration, overlap, sorted prefix, movement, removal, publication and history |
| [Carrier](evidence/consolidation.2b/clients/Carrier1.log) | Carrier | Prescribed input, disjoint components, inaccessible raw mutation, incompatible boundaries |
| [Wind](evidence/consolidation.2b/clients/Wind1.log) | Core, Wind | Uniform authored wind without geometry or environment |
| [Flow](evidence/consolidation.2b/clients/Flow1.log) | Core, Flow | Authored vector field without Wind |
| [Heat](evidence/consolidation.2b/clients/Thermal1.log) | Core, Thermal | Source, evolution, removal, temperature and ledger |
| [Smoke](evidence/consolidation.2b/clients/Smoke1.log) | Core, Smoke | Adaptive injection, source removal, intrinsic transport, held and current mass |

The clients establish independence for those operations. The active-flow and downstream paths have separate earlier [validation](AHFF.3A.md) and [consumer tests](Sandbox.2.md). The carrier has no Wind or Thermal assembly edge. Wind-derived balancing is application composition. The host intentionally loads several modules. Its behavior switches do not prove unloading. Next cannot replace a concrete SpatialLab.OccupancyView argument. The live room therefore keeps public Compact. The exposure comparison consumes Next directly.

## Complexity and remaining edges

| Assembly | Files | Nonblank C# | Public / other types | Interfaces | Public methods | Direct application reference |
| --- | --- | --- | --- | --- | --- | --- |
| Core | 57 | 10,515 | 29 / 227 | 11 | 104 | None |
| Core.Next | 5 | 754 | 21 / 7 | 0 | 73 | None |
| Objects | 1 | 60 | 3 / 0 | 0 | 10 | None |
| Carrier | 1 | 119 | 2 / 0 | 0 | 5 | None |
| Wind | 11 | 1,603 | 40 / 11 | 0 | 124 | Core |
| Flow | 24 | 3,496 | 45 / 36 | 0 | 181 | Core |
| Thermal | 19 | 2,444 | 12 / 25 | 0 | 53 | Core |
| Smoke | 12 | 1,311 | 20 / 4 | 0 | 59 | Core |

[Inventory](../scripts/Consolidation2BReport/Inventory.cs) covers 40 compiled configurations across source, tests, samples, experiments, viewer, benchmarks and the new comparison host. Declared project closure, optional or conditional DLL entries and emitted references are separate. Project declarations include alternatives. All seven client rows list all possible binary options. Only the emitted and runtime columns identify the selected path. Compiled samples outside the solution use local outputs. No claim that every historical sample was freshly executed. PDB counts exclude generated obj and Godot files. Type counts omit compiler names starting with angle brackets. Visibility counts use metadata flags, including nested flags, and methods exclude special names but include generated record methods. Friend grants are declarations in sources and project items. They do not imply access on every path.

* Core still grants Tests, Benchmarks and Viewer access. Flow also grants Scaling. Thermal grants Benchmarks, Scaling and Viewer. Wind grants Benchmarks. Smoke grants its sample, Draft and Viewer. Scaling grants Draft. None of those historical grants were removed. Wind and Flow compile separate copies of HorizontalShelter. Several Flow classes own wind-specific policy. The active and authored representations do not require a downstream solver conceptually.
* The historical draft host depends transitively on Core, Flow and Thermal through Scaling and directly on Smoke. Fire.Sample takes binary references. The ordinary regression assembly does not reference Smoke. Separate smoke checks are mandatory. Viewer links 63 outside files. These include controls and presentation conveniences that a runtime consumer does not need.
* [AssociationItemIndex](../fixtures/OctreeWorkloads/AssociationItemIndex.cs) depends on workload records, staged fixture membership, layouts, query work and specialized predicates. The new object client needs only signed half-open AABBs. ObjectIndex.Set updates bounds by stable ID and Query returns ordered IDs with a total even on truncation. Registration is logarithmic, materialization and queries linear. Keep radius, frustum, nearest and large dynamic workloads on their historical controls. No claim that the scan replaces those capabilities.
* [PortProjection](../fixtures/Scaling/PortProjection.cs) lived behind an internal executable boundary with mutable links. The new owner copies typed face input, validates endpoints and runs the existing correction without the optional imposed cell term. It retains solver code independently. Compare against the original on each change. The public boundary removes Scaling and solver internals from the client. The repository now has an additional copy of the mathematics. The numerical reference also remains in [ThermalTransport](../src/Spatial.Thermal/ThermalTransport.cs).
* The experiment host compiles 655 hand-written lines including the shared 179-line workshop application. Generated timing and comparison code remain additional build inputs. The client selection file contains 81 lines. The lab is presentation code. The app owns adapters for face support, temperature conversion, source lifetime and freshness. None of this is a net repository line reduction. The measured benefit is narrower client dependencies and less repeated work.

Keep the independent scan and face boundary small. New configuration is a box and ID, or cell count and explicit links. No manager, graph service, universal sampler or mandatory provider registry is needed for these paths.
