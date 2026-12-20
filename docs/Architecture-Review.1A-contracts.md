# Architecture Review.1A · Contract and execution record

[Review](Architecture-Review.1A.md) · [Plan before execution](Architecture-Review.1A-plan.md) · [Characterization](../tests/Architecture.Review/Program.cs) · [Recording regression](../tests/Spatial.Tests/RecordingTests.cs) · [Execution extracts](evidence/architecture.1a/checks.txt)

## Baseline and provenance

**Source.** Clean main at e94710f, tracking origin/main. No AGENTS.md found. The applicable local instructions are the [memory guide](../PROJECT_MEMORY/README.md), [experiment method](../SpatialLab-Experiment-Method.md), [build settings](../Directory.Build.props), [SDK lock](../global.json) and [verification entry point](../eng/Verify.ps1). Windows PowerShell, Git 2.56.1.windows.2, .NET SDK 11.0.101 only, net11.0, nullable analysis and warnings as errors. Godot.NET.Sdk 4.7.2 is used for the viewer build. No game execution, player archives or rendering measurements.

| Through revision | Change in evidence |
|---|---|
| b28d1ca | EF.4B endpoint ownership, permissions and adjacency |
| 5880836 and 7daa0dd | PW.0C introduced actual construction registrations. PW.0C.1 added inspection and scheduling. Independently reviewed, with two interaction corrections later in 69f1109. |
| 542b00c | EF.4C typed access and provider freshness, accepted per project memory |
| e94710f | Nine Bridge.0A commits including 0e1dac0 thermal state, 8bcd10c adapter, 38e53df observation interface, 9871dc1 coverage preparation. Implemented for review. No later starting changes. |

## Reproduction and scope of verification

**Executed.** From the repository root, on the final code at 97da881, the ordinary lane built the ten-library Release runtime solution. All 190 groups passed, including 12 volume/topology groups and the new regression. Next passed 2,847 aligned groups, 3,000 independent rays, 9,216 offset masks, transitions, isolation and four concurrent runs of 6,000 revisions. Public clients passed all profiles, Next, volumes and 13 observation groups plus the offline Survey replay. The new characterization is a separate opt-in executable. Its only source link is the internal [SpatialBlock64](../src/Spatial.Core/SpatialBlock64.cs) file to exercise the real formula without another friend grant.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output artifacts/review1a/ordinary
dotnet run -c Release --project tests/Architecture.Review
dotnet build SpatialLab.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Full -Output artifacts/review1a/full
```

**Build issue, outside authorized fixes.** The last two commands share the full solution build. The stock full lane failed there with CS0104. [Flow.AirState](../src/Spatial.Flow/DownstreamWind.cs) is an enum with Solid. [Thermal.AirState](../src/Spatial.Thermal/LayeredAir.cs) is a numerical record added in 0e1dac0. [HeatExperiment.cs](../fixtures/Scaling/HeatExperiment.cs#L118), [PortAir.cs](../fixtures/Scaling/PortAir.cs#L142) and [HeatChecks.cs](../examples/Spatial.Scaling.Sample/HeatChecks.cs#L112) use the short name in contexts importing both. The shared fixture files also fail in Consolidation2A when only the scaling project is disambiguated. This is a compile-time naming collision. It supplies no evidence of a solver interaction. Suggested separate maintenance change is to qualify the Flow enum at the affected use sites, then rerun the stock full lane.

**Qualified verification.** A disposable compiler alias scoped to projects compiling the fixtures allowed the full Release solution, linked historical harnesses, Activity and HeatRoom builds, optimized viewer build, tests, isolated binary clients, transfer and smoke controls, offline report verification, detail and public samples to run. No project, algorithm or fixture was changed for this workaround. Do not count this as an unmodified full solution pass. Reproduce in a fresh PowerShell process with a fresh output folder.

```powershell
$dir = New-Item -ItemType Directory -Force artifacts/review1a
$aliasFile = Join-Path $dir.FullName 'alias.targets'
@'
<Project>
  <Target Name="ReviewFixtureAlias" BeforeTargets="GenerateGlobalUsings"
          Condition="@(Compile->AnyHaveMetadataValue('Filename','HeatExperiment')) Or @(Compile->AnyHaveMetadataValue('Filename','PortAir')) Or '$(MSBuildProjectName)' == 'Spatial.Scaling.Sample'">
    <ItemGroup>
      <Using Include="SpatialLab.Flow.AirState" Alias="AirState" />
    </ItemGroup>
  </Target>
</Project>
'@ | Set-Content -Encoding utf8 $aliasFile
$env:CustomAfterMicrosoftCommonTargets = $aliasFile
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Full -Output artifacts/review1a/qualified
```

## Recorded-view regression

**Executed.** Commit 369d6be added the failing test. The other 189 groups passed. [ResponseWorker](../benchmarks/Spatial.Benchmarks/ResponseWorker.cs) supplies [ResponseQueries.Record](../benchmarks/Spatial.Benchmarks/ResponseQueries.cs) during diagnostic capture. The actual callback retraces a TreeSnapshot and thus expects Compact. The internal recording object is constructible by friend code, never returned by the ordinary public writer. These failures do not demonstrate failed historical ray measurements. The neutral test callback permits independent profile probes.

| Call through recording | Observed before change | Resolution in [OccupancyView](../src/Spatial.Core/OccupancyView.cs) |
|---|---|---|
| Classify | InvalidCastException on all public profiles from the BrickGridSnapshot fallback | 3770276 forwards address, inspection and work limit to the held source |
| CountOccupied, CopyOccupied, HasOccupied | NotSupportedException on Compact and Uniform | Forward the regional visitor and budget |
| SupportsRegionalCells | True on wrapped Lean despite bare false | Ask the source |
| Lean CountOccupied, bare or wrapped | Rejection only said “The Lean profile supports regional classification.” | Name the unavailable operations and available profiles |
| Experimental WSVT copy after first correction | a64ad1c reproduced a false coordinate (0,1,0) for (2,0,0). Visitor construction still inspected the outer wrapper. | 97da881 delegates copy before choosing bit order |

Retain the original snapshot across a writer edit. Check unchanged ray parameters, result and source revision, one callback per cast and none on regional queries. Preserve wrapper reference identity rules and WSVT's lack of public profile. No new backing or trace policy. The WSVT case uses an internal paged world and neutral callback. It is a consequence of the same regional dispatch problem.

## Native contract matrix

**Source unless marked executed.** Read [Core writer](../src/Spatial.Core/OccupancyWorld.cs), [view](../src/Spatial.Core/OccupancyView.cs), [visitors](../src/Spatial.Core/RegionTraversal.cs), [ray traversal](../src/Spatial.Core/TreeRayTraversal.cs) against [Next contracts](../src/Spatial.Core.Next/Contracts.cs), [writer](../src/Spatial.Core.Next/OccupancyWorld.cs), [view](../src/Spatial.Core.Next/OccupancyView.cs), [block](../src/Spatial.Core.Next/Block.cs) and [traversal](../src/Spatial.Core.Next/Traversal.cs).

| Question | Core | Next | Consequence |
|---|---|---|---|
| Ownership | One serialized occupancy writer, staged edits and discard | Same discipline, separate state | Match published observations at a caller-defined boundary |
| Point | GetCell on a signed finest index | GetCell, also Local.GetCell | Executed. Same three state names and values. Missing entry means known empty. Set gaps explicitly. |
| Coverage writes | Compact and Lean replace whole aligned 4³ tiles including unavailable, or known finest cells subject to coverage. Uniform replaces authority at every logical depth. | Set and SetCells support individual gaps. Replace overwrites 4, 8 or 16 per axis even at offsets. | Never expand a single unknown to an entire tile without declaring the coverage loss |
| Classification | Address at any supported depth, optional inspection and work limits. Classify is available on Lean. | Aligned 4, 8, 16 only. No classification budget parameter. | Executed widths 1, 2, 4, 8, 16, 32 on depth-five Compact. Next rejects 1, 2, 32 and misalignment. A point, submask or multi-root reduction would be a different operation. |
| Count | Compact and Uniform UInt128 known lower bound, stop and unavailable flag | int count plus gap on one admitted cube | Require completion and no gap for exact totals. Do not erase a budget stop. |
| Existence | HasOccupied can stop at EvidenceSatisfied | Presence returns a point state | Positive evidence can suffice with incomplete coverage. Negative requires proof. |
| Enumeration | Unordered completed set, backing-dependent partial prefix. Solid and bit visitors can differ. | Copy ordered X fastest then Y then Z. Checks gaps through last examined row. | Compare completed sets. Sorting a truncated result cannot reconstruct the other prefix. |
| Stops | Complete, OutputCapacity, EvidenceSatisfied and WorkBudget | Complete and OutputCapacity | Executed. Last two Core values have no named inverse. A numeric cast alone still compiles. |
| Word | No public direct word on Core. Packed terminal bits interleave XYZ. | Mask returns linear solids and gaps, any valid 4³ origin, even across eight roots | Executed. Consume both planes and the declared order. |
| Resolved access | Retain entire view. No public equivalent of Next.Local. | Resolve retains one immutable 16³ block including historical absence. Contains checks location. | Re-resolve on root or required publication change. A retained block alone cannot validate currency. |
| View shape | readonly struct containing a managed backing. Default invalid. SharesPublicationWith compares backing references. | Sealed reference, immutable to readers. Semantic no-op preserves reference. | Equal revision numbers across worlds prove nothing. No atomic cross-owner commit. Keep old pairs explicitly. |
| Ray | Double origin/direction, half-open parameter, finest units. ToFinestRay scales both, including anisotropic axes. World coverage belongs to the backing. | Same mathematical ray, mandatory finite half-open 16-aligned GridBounds. | Match origin, scale, interval and clipping. A bounded miss cannot certify an exterior. |
| Proof | Closest can return verified occupied candidate behind unknown support. Any can prove existence without witness. | Same on exercised tape | Executed from X −5 through unknown [−4,0) to cell 0. Closest unresolved, stop Nonresident, candidate interval [5,6). Any hit. Compare all fields. |
| EarlierGap | Can carry earlier unresolved evidence separately when stopped by work | Exhausted stores earlier Nonresident when applicable | The candidate case can put the gap in Stop and leave EarlierGap at Complete. Never infer completeness from EarlierGap alone. |
| Effort | int limits for logical inspection and profile-specific traversal work | long physical interval budget. Inspection 0–4, below 4 stops on a present chunk. Coarse skip probes count. | Executed zero-work stops on the fixture. Equal positive numbers do not promise equal visited cells or proof. |

**Executed on finite cases.** Independently enumerated all 64 one-hot positions at (−16,−16,−16) and (−17,−17,−17) for occupied, then unavailable, then emptied cells. Compared every point with Uniform and held views. Core [SpatialBlock64.Index](../src/Spatial.Core/SpatialBlock64.cs) orders low bits x₀ y₀ z₀ x₁ y₁ z₁. Next orders x₀ x₁ y₀ y₁ z₀ z₁. Only eight indexes agree. Internal [WSVT](../src/Spatial.Core/WsvtWorld.cs) is also row-major, but stores Known where Next exposes gaps. Repeated the same local edits, regions and proof workload with one distant positive marker at 64 and 16,777,216 and correspondingly enlarged query bounds. Answers matched. This isolates a correctness question about extent. It measures neither arbitrary coordinate precision nor residency cost.

## Adapters and alternatives

**Source.** [Owners.cs](../scripts/Consolidation2A/Owners.cs) Owner.Set, Observation.GetCell, Classify, CopyOccupied, Cast and Program.PointMask are benchmark code. They reconstruct points and ray intervals by value. There is no ABI contract or unsafe layout reinterpretation here. The checked named subset covers point states both ways, query mode to Next, proof, stops and region classification back, including both Next regional stops. Enum equality only covers the exercised meanings. Never cast authority just because its ordinal resembles occupancy.

The harness binds Program.Grid and World, converts address bounds to origin and width, and assumes the same finest scale and bounded scene. Native.Copy stages a bounded stack span of Next points and loops to copy out. Other paths adapt fixed chunks, fall back to individual points or complement KnownBits. Some alternatives accept only eight-wide enumeration. The existing chunk any-hit branch can derive existence from a closest candidate. These are nonuniform paths. SharesPublicationWith only recognizes the actual Core case. Neither budgets nor general dual-owner identity come for free.

[Prepare.ps1](../scripts/Consolidation2A/Prepare.ps1) rewrites a benchmark host and surface and makes a TestHeat copy of Room sources with a direct mask option, skipping RoomObservation. The [2D preparation](../scripts/Consolidation2D/Prepare.ps1) instead namespaces pinned Activity sources from 0d52f51 and aliases Next types. The [viewer project](../tools/Spatial.Viewer/Spatial.Viewer.csproj) also links Owners and fixtures. Keep revision, generated inputs, build defines and path selection with measurements. None establishes that the installed Thermal binary takes a Next view.

**Inference and proposals.** Keep independent native access as the control. Explicit checked adapters can centralize rounding or status policy at a real seam. Shared arithmetic may remove repeated conversion code if 1B finds identical invariants. Share a capability only after two consumers require the same contract. A single reader would have to expose unsupported cases, weaken the service or synthesize potentially expensive work. A struct-constrained generic cannot take the Next class directly. A readonly struct holding that reference can specialize a narrow path, with null/default, code size and inlining consequences. Interface conversion of a value can box. Measure native, wrapper, specialized, interface and prepared variants only when justified, including allocations, code generation and maintenance. A consumer compiling topology once may avoid recurring dispatch entirely. No result here establishes the cost of a proposed abstraction.
