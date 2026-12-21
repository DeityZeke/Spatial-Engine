# Architecture Review.1B · Duplication, deployment and identity

[Decision](Architecture-Review.1B.md) · [Inventory](evidence/architecture.1b/inventory.csv) · [Build generator](../experiments/Architecture.1B/Build.ps1) · [Application measurements](evidence/architecture.1b/measured/deploy.csv)

## Where the boundaries moved

```text
A  App + adapters ─┬─ Core                Existing Release binaries
                   └─ Next
B  App + adapters ─── [Core | Next]       Same namespaces and algorithms
C  App ─┬─ Original + port ─┬─ Arithmetic
        └─ Candidate + port ┘              Common P3 at the ports
D  App ─── [Core | Next | ports | math]   Single identity per declared type
E  App + math ─┬─ Original + local math   One source, three compilations
               └─ Candidate + local math
F  [Core | Next | Objects | Volumes | Observations]   Estimate only
```

A and B isolate implementation packaging. The unchanged Core and Next have no mutual calls. A checks hashes against the stock Release DLLs. B recompiles all 57 Core and five Next source files together, with the same namespaces, algorithms, data structures and external consumer. C through E also compile the occupancy sources. **Only the boundary experiments are shared.** No internal point or backing redesign. C and D move the two adapters into implementation projects and accept [P3](../experiments/Architecture.1B/Math.cs) directly. E compiles that file with local namespaces and passes three scalars across the seam. Its caller has a third copy. The test helper types are public to the experiment. Ordinary native entry points remain callable in all five. None of the generated projects enters the supported solutions.

Generated libraries omit the stock Core friend grants, change output identity and use an explicit flat compile list. Published apps are framework dependent, without apphost, symbols, trimming or single-file packaging. Counts include client, dependency DLLs, runtime configuration and deps file. Each narrow executable was run. BothClient makes one call per owner, while Probe carries the complete lab. MathClient calls one checked endpoint operation. A/B/E link the same helper file directly into MathClient. No minimum-size claims for a handwritten one-function app.

| Deployment bytes | Core only | Next only | Both | Math only | Probe | Exported types in direct Probe dependencies |
|---|---:|---:|---:|---:|---:|---|
| A | 378,497 | 50,325 | 422,898 | 12,030 | 447,971 | 28 + 21 |
| B | 412,781 | 412,781 | 412,781 | 12,030 | 437,854 | 49 |
| C | 389,612 | 61,424 | 434,053 | 16,505 | 452,982 | 29 + 22 + 7 |
| D | 418,413 | 418,413 | 418,413 | 417,901 | 437,342 | 58 |
| E | 383,601 | 55,925 | 433,602 | 12,030 | 458,675 | 36 + 29 |

B saves 10,117 B with both and costs 362,456 B extra for Next alone (8.20× total). C adds 11,099 B to Next alone, including 10,752 B Arithmetic. E saves that dependency but duplicates helper metadata. C and D have shared boundary identity. D still has *two* GridPoint types. DLL count predicts neither closure size nor inlining.

F would replace the independent Objects entry point and the Observations → Volumes → Objects chain with an occupancy dependency even for consumers requiring none. The five stock DLLs sum to 486,400 B, including 70,144 B for that chain. Objects alone is 8,192 B. The lexical inventory counts 80 public declarations across five projects, including partial declarations. These are inputs to an estimate. A merged file would have different metadata, loading and client dependencies. Four environmental projects already link Core. Repackaging it also affects those clients. Carrier is independent.

## Implementation inventory

[Inventory.ps1](../experiments/Architecture.1B/Inventory.ps1) counts physical tracked files, approximate lines including comments, lexical type declarations, Floor, checked and GridPoint mentions. Linked source is counted at its physical owner. Counts include research methods. They are search bounds, not removable lines. The following classification uses **A** mechanically identical, **B** same mathematical intent, **C** conditional conversion, **D** different semantics, **E** specialization, **F** research compatibility. These letters are independent of build names. Links point to representative implementations.

| Family | Class | Observed responsibilities and tests |
|---|---|---|
| Integer points and bounds | A/C | [Core](../src/Spatial.Core/SpatialCoordinates.cs) and [Next](../src/Spatial.Core.Next/Contracts.cs) each declare GridPoint, GridBounds and DomainPoint with corresponding triples or pairs. The components match. Next attaches validation, 16-cell root and alignment. Core attaches lattice resolution externally. 351 vs 50 GridPoint mentions. [Owners](../scripts/Consolidation2A/Owners.cs) has nine lines matching XYZ component copies, including Set, GetCell, Classify, Copy and Mask. This includes loops over output and multiple constructions per line. |
| Extent, containment, intersection | B/C | [BrickCoordinates.Overlaps](../src/Spatial.Core/SparseBrickGrid.cs), [region containment](../src/Spatial.Core/RegionTraversal.cs), [Objects.Box](../src/Spatial.Objects/ObjectIndex.cs), [Point.In](../src/Spatial.Observations/Observation.cs). Box.Validate requires positive extents. [VolumeView](../src/Spatial.Volumes/VolumeView.cs) already reuses Box. Point.Bounds builds a checked unit box. A shared algorithm would still require explicit units and separate validation of nonempty input. 1A touches, 1B intersections, EF.4A discovery. |
| Grid depth, centre, origin and sign | B/E | [DomainLattice](../src/Spatial.Core/DomainLattice.cs) Resolve, Encode, ToFinestIndexScaled, GetCellSize, GetCenter, TryGetParent and GetChild combine signed global floor, shifted root, local low bits and depth ≤30. Negative underflow gets a special −1. Next GridPoint.Root and [Address.Encode](../src/Spatial.Core.Next/Block.cs) exploit a fixed chunk and linear low bits. [Region](../src/Spatial.Observations/Region.cs) checks all six mm endpoints for alignment before using nonnegative offsets and a checked product. Binary floor, zero remainder and aligned truncation are three different contracts. |
| Quarter-metre neighbours and child indices | A/C | [Smoke.Site](../src/Spatial.Smoke/SmokeView.cs) Align, Shift and Offset mirror [Thermal.RoomPoint](../src/Spatial.Thermal/RoomObservation.cs) Block, Shift and Index. Two copies each of power-of-two alignment, signed axis stepping and X-fastest child arithmetic. Smoke's Meter uses shift, [RoomHeat.MaterialMask](../src/Spatial.Thermal/RoomHeat.cs) divides **aligned** roots by four. Truncation on −1 would break unrestricted reuse. Shapes, active sets, mass, heat and publication remain different. [Smoke connectivity](../src/Spatial.Smoke/Connectivity.cs) and RoomHeat descent are recurring users. |
| Rays, interval clipping and limits | A/E | Two VoxelRay and RayInterval declarations. [Core CellRayStepper lines 81–164](../src/Spatial.Core/CellRayStepper.cs#L81) and [Next lines 31–114](../src/Spatial.Core.Next/Traversal.cs#L31) are an **84-line identical suffix** verified by script, including MoveNext, Clip, ClipAxis, Initial and Exit. FMA entry correction, parallel slabs and advancing all tied axes must stay together. Core has extra prepared constructors. BrickRayTraversal.ValidateRay and Next Cast separately guard finite ranges and work. Do not share the complete traversal or equate budgets. 3,000 independent rays, earlier-gap proof and [1A](Architecture-Review.1A-contracts.md) cover differing query behavior. |
| Masks, signs and enum mapping | C/D/F | [Core index](../src/Spatial.Core/SpatialBlock64.cs), [Next Mask](../src/Spatial.Core.Next/OccupancyView.cs), [WSVT](../src/Spatial.Core/WsvtWorld.cs) and Owners.PointMask. Two bit orders, two coverage polarities. Check both masks, orientation, little-index convention and complete region proof. 1A checks named overlaps and two unsupported reverse stops. No direct cast by name alone. |
| Vector and per-axis support | C/E | [WindField](../src/Spatial.Wind/WindField.cs) uses lattice centres, source time and float Vector3. [FlowSource](../src/Spatial.Flow/FlowSource.cs) uses independent FlowDepths, source-bound indices and [vector codec](../src/Spatial.Flow/FlowVectorCodec.cs). Orientation, normalization, rate and units belong to the operation. [Wind and Flow already link one shelter file](../src/Spatial.Flow/Spatial.Flow.csproj). 1B exercises translated centre, edge and axial support. |
| Ownership, validation and historical lookup | D/E | Core SharesPublicationWith, Next immutable view reference, [VolumeRegistry](../src/Spatial.Volumes/VolumeRegistry.cs), Observation.Check and FlowIndex.Owner have different lifetimes and rejection policies. Arbitrary [port directions](../src/Spatial.Volumes/Connectivity.cs) express channel permissions. [Carrier.Face](../src/Spatial.Carrier/Carrier.cs) uses indexed endpoints and signed flux with exterior −1. Neither is a compass axis or global GridPoint. EF.4A–C and 1A held-view checks apply. |
| Construction and weather | C/D/E | [Kit](../games/Spatial.PlayableWorld/Kit.cs) stores island mm and tenths of degrees. [WorkshopHeat.Clear](../games/Spatial.PlayableWorld/WorkshopHeat.cs) tests transformed shape coverage in local float metres. [Survey](../games/Spatial.PlayableWorld/Survey.cs) selects a display grid. [ED.0 Scene.Index](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Terrain.cs) floors translated horizontal metres. [Frame.Sample](https://github.com/DeityZeke/Spatial-Engine/blob/f9c155b5ad21ea423f250481c6542aee11847956/experiments/Environmental.Island/Observation.cs) uses exact seconds and height above sea level. Frame, terrain and presentation conversions survive any packaging. No game or ED code executed for these observations. |

The [Flow AirState](../src/Spatial.Flow/DownstreamWind.cs) enum versus [Thermal AirState](../src/Spatial.Thermal/LayeredAir.cs) temperature record is D. The compiler exposed a naming collision at three consumers. Combining the DLLs while retaining namespaces would leave the ambiguity intact.

## Maintenance trial and disposition

A representative change in the experiment was adding **CheckedEnd(min,size)** with invalid-size and overflow rejection. [Math.cs](../experiments/Architecture.1B/Math.cs) has one definition, [Deploy](../experiments/Architecture.1B/Deploy.cs) exercises a narrow success and [Check](../experiments/Architecture.1B/Check/Program.cs) rejects upper overflow. Separately considered propagation into both occupancy owners. Edit counts below are derived from the project graph. No supported reader was rewritten.

| Choice | Source sites for a new rule needed by both owners | Retest and delivery consequence |
|---|---|---|
| A/B, keep both implementations independent | Two if copied into each, one if only the external adapter needs it | Both native suites, double migration risk. B can deliver one package while retaining both definitions. |
| C | One arithmetic definition, two call sites | Test helper and both bindings, version a third assembly. Changes in a port still need its owning project. |
| D | One definition, two call sites | All occupants rebuild and deploy together. Still two native tests and contracts. |
| E | One linked definition, two call sites | Rebuild and check both copies and the client if linked there. No common CLR type. |
| F | One only after actual code factoring | Wider rebuild and review scope, unmeasured. |

Currently the 84 lines and the quarter-metre pairs remain in **every** build. E's linking model could directly remove a second maintained body. C's shared type permits a single physical-input signature, while the two output constructors and unit checks in OriginalPort and NextPort remain. A genuinely common native point would further remove same-index triple reconstruction and possibly the extra copy-out span in Owners. That requires API changes and equivalent copy guarantees. There is no evidence that the duplicated declarations themselves dominate execution.

Prefer one conformance suite and one short discoverable internal source for identical scalar math if adoption is later approved. A shared assembly is most useful when multiple independent producers need binary type identity. Sharing source can hide which build owns emitted code, so keep explicit project links and independent tests. Recompiling a namespace into another assembly changes assembly-qualified identity, friend access and potentially reflection or serializer binding. Old binaries could require forwarding shims or rebuilds. Never reinterpret structured save data through matching names. No old binary, archive or cross-version serializer compatibility was claimed.
