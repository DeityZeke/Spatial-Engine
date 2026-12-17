# Consolidation.1A | Dependencies and independent use

[Audit](Consolidation.1A.md) · [Competing approaches](Consolidation.1A-Simplification.md) · [Benchmark inventory](Consolidation.1B-Benchmark-Inventory.md)

## What the build actually contains

The population is the 19 project files at 2f6fc2d, before audit tooling. [Project graph](evidence/consolidation.1a/projects.tsv) lists direct and transitive project references, optional binary references, emitted non-System assembly references and explicit friend grants. [Sources](evidence/consolidation.1a/sources.tsv) maps each physical file to all containing portable PDBs. [Types](evidence/consolidation.1a/types.tsv) gives top-level declarations in each compiled assembly and [imports](evidence/consolidation.1a/imports.tsv) shows directly scoped project member references. These are static edges, including compiler-generated calls. Generic TypeSpec parents, nested references and dynamic dispatch are outside the import count. A friend grant establishes access, not utilization. No reachability claim follows from a zero count.

Arrows below point from a build consumer to its dependencies. Omit the Spatial prefix. Solid arrows are default project references. Dotted arrows are direct binary references.

```mermaid
flowchart LR
    Wind & Flow & Thermal & Smoke & Reference --> Core
    Occupancy.Sample & Refinement.Sample --> Core
    Downstream.Sample & Flow.Sample --> Flow
    Wind.Sample --> Wind
    Thermal.Sample --> Thermal
    Smoke.Sample --> Smoke
    Scaling.Sample --> Flow & Thermal
    Draft.Sample --> Scaling.Sample & Smoke
    Fire.Sample -.-> Core & Thermal & Smoke
    Tests & Benchmarks & Viewer --> Core & Reference & Flow & Thermal & Wind
    Viewer --> Smoke
    Viewer --> GodotSharp
```

* [Solution](../SpatialLab.slnx) includes 17. [Fire](../examples/Spatial.Fire.Sample/Spatial.Fire.Sample.csproj) expects previously built Release DLLs. [Viewer](../tools/Spatial.Viewer/Spatial.Viewer.csproj) uses Godot.NET.Sdk 4.7.2, a custom output path and six embedded 6B starts. Both build separately. Occupancy and Flow samples also have switchable binary reference paths. No DLL cycle.
* 90,543 physical C# lines become 104,190 lines counting shared compilations. This measures source duplication in builds, not duplicated heap or machine code. Viewer includes 57 files outside its own directory, Tests 36, Benchmarks 37 and Scaling 28. [HorizontalShelter](../src/Spatial.Wind/HorizontalShelter.cs) compiles into Wind and Flow, avoiding a DLL edge. The internal types have separate assembly identities. Tests, benchmarks and Viewer compile the object fixtures. Five Sandbox files go back from Viewer to both test and benchmark hosts. [SandboxSurface](../tools/Spatial.Viewer/SandboxSurface.cs) gates Godot-specific code with GODOT.
* Scaling and Viewer each compile [PortProjection](../fixtures/Scaling/PortProjection.cs). [Draft](../examples/Spatial.Draft.Sample/Spatial.Draft.Sample.csproj) consumes Scaling as an executable assembly via friendship. Both Draft and Viewer compile Atmosphere and Fire. Source-linked code may differ with symbols or build settings. Do not pass its nominal types between these assemblies.
* Core grants Tests, Benchmarks and Viewer access to internal readers and writers. Flow also grants Scaling. Thermal grants Benchmarks, Scaling and Viewer. Smoke has assembly attributes for Smoke.Sample, Draft.Sample and Viewer in SmokeFixtures, SmokeDrift and SmokeStart. Wind grants Benchmarks. Example consequences include direct tree experiments, internal room heat, prepared flow instrumentation and loaded smoke states. Tests and Benchmarks currently have **no Smoke reference**. Their passing status cannot verify smoke.
* [Member imports](evidence/consolidation.1a/imports.tsv) include Draft → Scaling DirectionCache.Bind and PortProjection.Balance, Scaling → Thermal and Viewer → Core. Cross-file source calls in a single assembly have no corresponding assembly import. Inspect [SandboxEnvironment](../tools/Spatial.Viewer/SandboxEnvironment.cs), [OpeningTransport](../tools/Spatial.Viewer/OpeningTransport.cs), [SmokeDraftLab](../tools/Spatial.Viewer/SmokeDraftLab.cs) and [SmokeFireLab](../tools/Spatial.Viewer/SmokeFireLab.cs) for real consumers.

## Who knows what at runtime

Arrows here carry information, reversing some dependency arrows. Dashed inputs are optional. Several arrows are alternatives across different labs. The published room simulation has no universal world transaction.

```mermaid
flowchart TD
  lattice[DomainLattice] --> occ[OccupancyWorld]
  occ --> geom[OccupancyView]
  geom --> shelter[Wind shelter or ResponsiveFlow]
  field[WindField] --> shelter
  flow[FlowSource to FlowField to local and active contributions] --> shelter
  geom --> sweep[Downstream sweep or prepared response]
  flow --> sweep
  sweep --> sample[Velocity observation]
  sample -.-> adapter[Consumer adapter]
  sample -.-> balance[Boundary conditions and signed face balance]
  geom --> balance
  balance --> rates[Signed area rates and coverage]
  rates --> mapping[Thermal support mapping]
  mapping --> heat[Energy owner]
  balance -.-> lift[Smoke normal lift]
  lift -.-> smoke[Smoke owner]
  adapter -.-> smoke
  geom -.-> heat & smoke
  fire[Fire controller] --> heat & smoke
  heat -.-> temp[Celsius observation]
  temp -.-> smoke
  heat & smoke & sample --> lab[Readers and presentation]
```

| Owner | Required substrate and input | Optional input or consumer | Lab coupling, historical dependency and lifetime |
|---|---|---|---|
| Wind | Core math, authored constant, waves or texture, explicit time | Discrete policy, regional preparation and geometry shelter | R2 controls, CPU sample clients, cyan lab. Prepared regional buffers are mutable and reusable under binding rules. |
| Flow | Core and uniform, factorized or explicit source configuration | Authored local residuals, dynamic disturbances, occupancy for responsive or downstream cases | Active updates stage source membership, maintain an active set, sorted contribution maps and undo state. Acquire holds an immutable observation. Amber lab and standalone clients. |
| Downstream | Occupancy, compatible active flow, supported box, options | Traces, prepared normalized or directional fixtures | Public DownstreamWind binds a dense view. Research G0 graph, G1A cache, G2 blending and alternate support live largely in fixtures. No thermal producer needed. |
| Balanced air | Logically cells, signed oriented faces, boundary conditions and solvable components | Wind-derived or prescribed targets, consumer resolution | PortAir construction requires ThermalGrid, aligned 1 m inputs and a research scene. Projection kernel uses graph arrays. Thermal and smoke adapters differ. |
| Thermal | Core coordinates, ThermalGrid, capacities, conductances, initial energy | Material occupancy, heat sources, fixed patches, experimental carrier | Dense or refined observations can be held. RoomHeat and AirFlux are internal, with friend consumers. Heater UI unnecessary. |
| Smoke | Core DLL, own quarter-meter Site and topology, local law | Geometry, apertures, drift, Celsius, sources, probe instrumentation | No required air or heat owner. Writer returns SmokeView copies. Caller holds and coordinates these. Historical load/seed and diagnostics in the library. |
| Integration | Caller-supplied schedules, common coordinate convention, compatible observations | Fire controller, masks, balancing, publication cohorts | Draft and Scaling fixtures, Sandbox and lab-specific orchestration. No independent generic adapter package. |

**Static and temporal coupling.** The lattice has no scene registry. Static lookup tables exist in RayPreparation, RegionTraversal and BlockRayExperiment. WSVT shares full/gap words. AggregateProvider issues process-local interlocked identities. These are not per-domain schedulers. ActiveFlow uses explicit Advance and Publish. Temperature and drift virtual calls run inside smoke's transfer loop. Work counters, tracing and AirWork.Transfer callbacks can therefore affect cost. No background environmental worker or startup registry was found in these paths. Host frame processing, input, clocks and replay scripts drive them. Numerical owners depend on explicit dt. Producer code does not call back into a global consumer list.

A conceptual loop exists in adaptive transport. A heat split changes the support that a producer mapping has to serve. The provider consults thermal pitch, then the receiver rebuilds relationships using the result. [RoomSupply](../src/Spatial.Thermal/RoomSupply.cs) checks support and retains directed contributions. [PortMovement](../fixtures/Scaling/PortMovement.cs) knows about local receiver demand. The compatible air solution can survive this loop. Introducing a two-way force from smoke would introduce a new physical and scheduling loop. Neither the 6D heat sample nor registering two sources creates one.

## Air and carrier lineage

| Step | Actual owner and evidence | Constraint to preserve |
|---|---|---|
| Prevailing input | [WindSource](../src/Spatial.Wind/WindSource.cs) and WindField for R2. [FlowSource](../src/Spatial.Flow/FlowSource.cs), FlowField, LocalFlowField and [ActiveLocalFlow](../src/Spatial.Flow/ActiveLocalFlow.cs) for AHFF | Time and position, direct versus held policy, authored and additive source identity. The two pipelines answer different requests. |
| Shelter | [WindShelter](../src/Spatial.Wind/WindShelter.cs), WindDirectional and prepared layers. [ResponsiveFlow](../src/Spatial.Flow/ResponsiveFlow.cs) pairs exact lattice identity, occupancy and active observation | Preserve missing evidence, explicit ray limits and timestamps. ResponsiveFlow may return the unattenuated input with Resolved false. |
| Sweep and storage | [DownstreamWind](../src/Spatial.Flow/DownstreamWind.cs), WindSweep, WindLocal, WindFiltering, WindWindows, WindExpansion. [WeatherResponse](../fixtures/Scaling/Weather.cs) and [DirectionCache](../fixtures/Scaling/Directional.cs) in research | Dense view binds geometry identity, active observation, box/options. Direction slots rebind on publication, extent, restriction or recovery-distance change. Weights change with heading. Hits avoid rebuilding occupied slots. Preserve zero, unresolved, solid, modified and exposed states. |
| Geometric response | [WindWeb](../fixtures/Scaling/WindWeb.cs), Eligibility, Sampling and Oblique in Scaling fixtures | Persistent graph and independent oblique controls have different accuracy and memory from cardinal response reuse. A cached uniform-direction response is not a spatially variable inlet solution. |
| Volume and face law | [ThermalTransport](../src/Spatial.Thermal/ThermalTransport.cs) owns internal AirFace, AirFlux, simple projection and energy transport. [PortAir](../fixtures/Scaling/PortAir.cs) builds leaves, dense owner map, signed connection targets, imbalance and boundary conditions | Separate velocity m/s, oriented volume rate m³/s and upstream scalar rate. Count area once. Choose clean inflow, outflow, walls and any adjustable ports explicitly. |
| Compatibility and correction | [PortProjection.Balance](../fixtures/Scaling/PortProjection.cs) checks components, prescribed flux and solvability, iterates to a residual bound and fixes the gauge. PortAir solves globally and in eligible 64-cell patches | B = −1 denotes exterior. Zero conductance fixes the rate. Do not cancel prescribed net imbalance in closed components. Projected topology and boundary data belong together. |
| Thermal consumption | [PortConsumer](../fixtures/Scaling/PortConsumer.cs), PortMovement, [HeaterRoom](../fixtures/Scaling/HeaterRoom.cs) and RoomSupply. [ThermalGeometry](../src/Spatial.Thermal/ThermalGeometry.cs), ThermalMaterials, RefinedThermalField and RoomLocal handle edits and remapping | Patch selection follows receiver demand. Preserve opposite donor directions even if their net volume is zero. Reconcile removed energy, entering materials, seam conductance and stability locally to heat. |
| Smoke consumption | [Atmosphere.Grid and Lift](../fixtures/Draft/Atmosphere.cs) construct independent 512-cell wall support and sample staggered normals. [SmokeDrift](../src/Spatial.Smoke/SmokeDrift.cs) validates support and bounds. Dense and Adaptive stage shared transfers. Ventilation handles outlets | W1 raw velocity can corrupt a constant scalar. W2 uses the graph solver with prescribed ports and a different interpolation path. Smoke's rise, diffusion, predictor and mass book remain local. |
| Lifetime | [Fire](../fixtures/Draft/Fire.cs) publishes immutable reads. SmokeTemperature provides a maximum and nullable Celsius. Geometry Replace and Bind invalidate drift. Smoke views copy cells and aperture arrays | A drift token proves the same smoke support, not independent producer freshness. Temperature has no revision handshake. The client owns frame, time, validity and validation of supplied samples. Heat can be independent of a smoke aperture. |

**Ten ownership decisions**

1. Air movement works without active thermal evolution. Public Flow and prescribed smoke demonstrate this.
2. The solver math ran without a loaded Thermal assembly in the two-cell probe. Its supported static consumption without thermal research is **unavailable**. The type is internal, its containing host references Thermal, the source imports Thermal and PortAir takes ThermalGrid. Runtime lazy loading cannot establish a standalone package.
3. Heat works without wind, including energy registration and publication.
4. Smoke works without either. All four influence combinations ran with only Core and Smoke libraries.
5. Units and constraints are clearer inside individual algorithms than across their boundaries. SmokeDrift accepts normal speeds without a continuity proof. Preserve an explicit capability difference between a sample and a validated face set.
6. Yes. Atmosphere rebuilds a shell, velocity samples, support and signed rates. HeaterRoom adapts rate lists. Thermal mappings recalculate demand. Some duplication is necessary where resolution, wall conditions or identity differ.
7. Graph compatibility, projection and generic geometric lifting are candidates for shared ownership. The consumer-specific stability law and quantity ledger are not. There is insufficient evidence for shared mutable transport.
8. After baseline, isolate a bounded pure face-balance operation and its tests first. Establish whether both consumers can supply the same signed observations without adopting each other's backing.
9. Retain source lifetime, unit conversion, heat capacity, donor selection, smoke resistance, buoyancy preference, aperture law, refinement choice and acceptable age with the consumer or its host.
10. Smallest useful independent air service would accept caller-owned cell identities, once-oriented faces, areas, prescribed or adjustable boundary data, target rates and compatible geometry identity. Return immutable signed rates, unresolved/unsolvable status, residual and iteration count for that revision. A purely analytical velocity sampler needs none of this machinery.

After 1B and review, freeze both existing numerics and malformed cases, isolate the solve, isolate the geometric face description, compare each current lift independently, move any genuinely common mapping, then change adapters one at a time and repeat end-to-end tests. Reject the extraction if it forces a dense field, active consumer or weaker proof. No new assembly is implied.

## Binary verification and usability

[Client code](../scripts/Consolidation1A/Client/Program.cs) · [Build options](../scripts/Consolidation1A/Client/Client.csproj) · [Exact results](evidence/consolidation.1a/clients.txt)

Each positive row compiled, loaded and executed in a fresh output directory. Core is present throughout. The last two rows used assembly reflection against existing binaries. The single negative compilation referenced both hosts explicitly. Scoped current-thread byte counts include diagnostic logging, exception and first-use effects and exclude the lattice construction. They are neither comparable timings nor evidence of zero cost. Loaded assembly names were sampled at the beginning and end. Source inspection supplements that bounded evidence.

| Trial | Additional project assemblies observed | Owner and work | Interface and unwanted initialization |
|---|---|---|---|
| ADDRESS | None | Odd depth, unequal axes, signed edge, rejected upper bound, own dictionary | Public. No occupancy object needed. |
| OCC | None | All three writers, old and new point values | Public. No environment. |
| WIND / FLOW | Wind / Flow separately | Constant time sample / configured field sample | Public. No heat or scene. |
| HEAT | Thermal | Source, advancement, energy balance, stable old read | Public. No wind. |
| SMOKE | Smoke | 764 records after .25 s | Public. Zero drift and temperature calls and zero exterior cells. |
| SMOKEW | Smoke | 14,197 wind calls, zero temperature calls | Public local adapter. Wall ports created 16,384 exterior slots. |
| SMOKET | Smoke | 1,745 Celsius calls and zero wind calls | Public synthetic provider. No thermal assembly. |
| SMOKEBOTH | Smoke | 6,598 temperature and 24,494 wind calls | Public independent adapters. No wind or thermal assembly. Real heat is covered by the [6D binary client](../examples/Spatial.Fire.Sample/Program.cs). |
| OBJECTS | Tests | Two IDs, terminal presence, exact nearest returned ID 1 | Reflection into compiled fixture, with no environmental DLL loaded. No ordinary public owner. |
| BALANCE | Scaling.Sample | Two cells, fixed ±2 rates and an adjustable interior, imbalance 2 → 0 in one iteration | Reflection. No heat owner. Full room preparation was not exercised by this probe. |
| PRIVATE | Compilation rejected | AssociationItemIndex and PortProjection both CS0122 | Neither can be named publicly, even with the containing assembly referenced. No runtime attempt. |

All were Godot-free. Lack of an observed assembly excludes an active ordinary managed owner from that DLL in these processes. This does not prove all options avoid allocation. A null smoke influence skips provider work but leaves counters and conditionals. Creating ActiveLocalFlow allocates its member and undo collections. Constructing a field, opening walls and requesting snapshots are separate costs.

### Small existing public patterns

Independent snippets use SpatialLab and the corresponding module namespace. [Compilable variants](../scripts/Consolidation1A/Client/Program.cs) are authoritative.

```csharp
var grid = new DomainLattice(5, 5, 5, 5);
var address = grid.Resolve(new(-.01, 1, 2), 3);
var myField = new Dictionary<CellAddress, float> { [address] = 4 };
var bounds = grid.GetBounds(address);
var world = new OccupancyWorld(grid);
world.StageCell(new(-1, 1, 2), true);
var view = world.Publish();
var point = view.GetCell(new(-1, 1, 2));
var region = view.Classify(address);
var total = view.CountOccupied(address); // inspect IsExact
```

CellAddress carries root, local and depth. Scope keys by lattice/domain in multi-world code. A pointID is a logical concept. There is no general frame registry in the value. Use SupportsRegionEdit and SupportsRegionalCells for optional capabilities. Check EarlierGap, Candidate, Proof and Stop before treating a ray result as an exact closest hit.

```csharp
var wind = new WindField(grid, WindSource.Constant(Vector3.UnitX), 3);
var velocity = wind.Evaluate(new(0, 1, 0), 0);
var heat = new ThermalField(new ThermalGrid(new(-4, 0, -4), 8, 8, 8));
heat.RegisterSource(1, new(.125, .375, .125), 40000);
heat.Advance(.1);
var observation = heat.Publish();
var smoke = new SmokeField(SmokeMode.Adaptive, policy: Condensation.Profile);
smoke.Set(1, new Site(0, 1, 0), 2);
smoke.Advance(.025);
var state = smoke.Publish();
```

ObserveTemperature accepts a small reader and Acquire accepts a support-bound drift. The [client](../scripts/Consolidation1A/Client/Program.cs) shows both. Ambient and missing samples can have the same effect with different diagnostics. An application can use only the owners required, store its own field, avoid Godot and discard every prior view. The occupancy contract still requires publication for a staged edit to become readable. Dropping a reference does not remove publication cost. A new field needs no knowledge of occupancy internals. For ordinary editing, clarify supported depth and availability at selection time. For smoke document quarter-meter Site, modes, clean-inlet rules and observation lifetime before adding another wrapper. The provisional public recommendation is much easier to find for [occupancy](SpatialKernel-QuickStart.md) than for multiple wind families. Use the [audit inventory](Consolidation.1A.md) for that distinction.
