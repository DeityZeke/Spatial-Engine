# 2D · Ownership and proposed maintained components

[Overview](Consolidation.2D.md) · [2B opportunities](Consolidation.2B-Simplification.md) · [2C inventory](Consolidation.2C-Architecture.md) · [Decision](Consolidation.2D-Decision.md)

## Before, 2C

```text
Compact in Spatial.Core ──> historical Smoke ──> gather + generate every mixed contact
                         └> independent historical Wind and Thermal owners
Next publication ──> experimental Activity ──> point reads per face and ceiling
                                            └> donors → full brick apply → copy changed view
```

## Implemented alternatives, 2D

```text
Next publication → Activity local handle → coverage words or prepared air bits
                  Activity plume → staged face amounts → selected slots or native layers
                                      ↓
                  immutable mapping + independent value pages → retained reader → optional export

Core → historical Smoke → ordered Full / Patch / Hybrid → existing transfer and supply rules
Core → independent Wind and Thermal observations ────────→ application-owned workshop inputs
Optional Carrier → prescribed compatible duct ───────────→ application-owned ledger
Objects → independent discovery
                                Simulation outputs → optional Godot and measurement hosts
```

Arrows describe data flow. The two smoke tracks remain separate. The [public example](../examples/Activity.Sample/Program.cs) replaces missing geometry, publishes a source, removes it and transports retained inventory with an optional input. A held dry view remains unavailable and the old source view keeps 0.05 units. [Only Activity and Next load](evidence/consolidation.2d/verifyQuick/activity.log). The [historical owner](../src/Spatial.Smoke/Spatial.Smoke.csproj) still references Core. Research hosts restore historical streams and select experimental contact modes. No new common runtime dependency. The carrier does not simulate the room's wind.

Measured against 0d52f51, C# additions/deletions are 254/33 in Activity, 186/22 in historical Smoke, 174/11 in the viewer, 739/0 in comparison sources and 27/0 in the example. These counts include alternate policies and proof code. The simplification is in acquisition, ownership and per-step work. Source size grew. Both core source trees are unchanged. [Objects](evidence/consolidation.2d/verifyQuick/Objects1.log) and [Carrier](evidence/consolidation.2d/verifyQuick/Carrier1.log) each load alone. [Smoke](evidence/consolidation.2d/verifyQuick/Smoke1.log) and [Thermal](evidence/consolidation.2d/verifyQuick/Thermal1.log) each still load Core.

## Maintained selection and simplification register

Confidence applies only to the named service. Measurements and counterexamples are in [geometry](Consolidation.2D-Connectivity.md), [activity](Consolidation.2D-Activity.md) and [publication](Consolidation.2D-Performance.md).

| Existing → proposed owner | Removed work and measured return | Obligations, limit and next test | Disposition |
|---|---|---|---|
| Compact → Next ordinary | Native readings remove any need for a smoke-specific legacy translation in Activity. No kernel change | Preserve signed uncertainty, ordered rays, writer limits and retention. Repeat matched 2A and fixed chunks | High for common capability, keep Compact installed |
| S3 point → Activity neighborhood | 46,950 repeated-path accesses served by 1,377 preparation reads, 63.9% paired saving | Carries stencil bits, validates and flushes resident support on replacement. Retest edit-heavy and many-root scenes | High for 4³ at four cells/m. Keep point fallback and resolved access |
| Full C3 → ordered Patch | Avoid 21,591 reconstructions. Wet repeat saves 16.4% | Still copies ranges, checks families, restores roof flags and doubles capacity. Test low edit rates, changed family rules and first-bind tails | Medium, optional within existing bounded owner |
| Explicit → Hybrid | Lower heap, worse traversal | Direction codes and special iterator persist. Revisit only under hard storage constraint | Research control, archival candidate |
| Full application → endpoint mask | 65% fewer visits | Mark both ends, add fading, preserve donor clock and account source edits. Test full histories and density extremes | Medium for work, elapsed inconclusive. Keep dense fallback |
| Expanded S4 → native uniform and layers | 512 avoided expansions without transfer | Verify uniform staged changes, source veto and movement. Test representative persistent strata | Optional specialization |
| Copy → unchanged identity and immutable pages | Nine localized publications cut traffic by 2.31 MB | Retain old mapping and geometry, invalidate changed payload, rebuild on membership change. Test high churn and many readers | High for localized writes. Keep explicit copy/export |
| Exact support → D1 cutoff | Bounded trace shrank support but delayed arrival | Error budget, repeated loss and outlet fidelity fail | Reject for exact use. Keep labeled diagnostic |
| Eager exterior → S2 | Earlier dry work avoidance preserved | Prove retirement after real wet closure and reactivation | Keep opt-in, retain Fine and C3 |

Proposed libraries are Next for ordinary occupancy, independent Uniform for bulk replacement, Objects for registration and discovery, Carrier for compatible signed rates, and separate Wind, Flow, Thermal and Smoke owners. Keep Activity as the candidate for sparse sealed smoke until a supported public service earns migration. Keep comparison switches, frozen code generation and instrumentation in research builds when narrowing the maintained surface. Index lists, fixed half-full switches and redundant reader modes are first archival candidates after 2E. Deprecate legacy adapters only after a replacement covers every exercised call and deployment. No deletion here.

## Remaining integration boundaries

* Historical C3 requires mixed family identity, area order, sub-meter ports, external inventory and supply. A meter occupancy mask alone cannot encode those. Keep the old numerical owner. An independent explicit port and family description would be a substantial rewrite requiring the ordered histories again.
* Historical wind rays and thermal material and boundary data use Core. A small replacement can consume signed known masks for binary obstruction only. Preserving response, materials, coverage and cadence requires separate observation contracts and solver comparisons. Keep direct analytical background and [2C interval shelter](Consolidation.2C-Activity.md) restricted to binary visibility. Reuse unchanged exposure by geometry, direction and support. Dirty upstream intervals require downstream revalidation.
* Objects needs identity and motion independently of occupancy. Reuse unchanged registration and discovery indices only with identical population and filter revisions. Retain old bounds for held readers. Benchmark maintenance and churn before merging indices. Carrier remains optional. A prescribed duct cannot stand in for pressure correction or general flow.
* [Thermal diagnostic](evidence/consolidation.2d/secondary/secondary1.jsonl) found 0, 3 then 12 conducting interfaces of 1,344. The switched-off heater leaves 1,200 J and evolving gradients. Reusing unchanged material observations needs material and geometry revisions. A uniform interior can use a direct capacity-weighted update only with compatible boundary and source terms. [Regions](THERMAL_REGION_RESEARCH.md) remain proposed.
* For light and interest discovery investigate demand-specific visibility and stable candidate sets. Water and connected reservoirs require explicit flux and split proofs. Humidity and weather need independent source, transport and validity clocks. Moving domains require transform-aware lookup and old-frame retention. None earns a universal work manager.

## Proposed 2E inventory

Reacquire the [1B workloads](Consolidation.1B-Benchmark-Inventory.md) with [original dispositions](evidence/consolidation.1b/coverage.csv). This is a mapping for review. Freeze a new matrix before execution.

| 1B IDs | Current comparison and boundary |
|---|---|
| 01–05 | Production Compact, Next, ordinary finalists and writable fixed chunks on signed conversion, owner construction, point/coherent reads, region counts, enumeration and common ray order. Split coverage, offset, clipping and output differences |
| 06–09 | Wide and virtual traversal as explicit controls. Uniform nearest and replacement separately. Objects vs historical associations, hash and loose indices on identical motion, discovery, filtering and ordering |
| 10–11 | Replay membership edits with 0/1/2/4/8 readers, sparse and dense residency, unrelated geometry and directory collisions. Compare equivalent ownership and release |
| 12–14 | Preserve correctness-only aggregate cases. Private layouts and H5 applications remain deferred unless selection needs their unique service |
| 15 | Repeat ordinary door and expanded mesh preparations on common support. Separate rendered and consumer-only costs |
| 16–18 | Direct and prepared wind, Flow encoding correctness and active flow timings. Keep no input, known zero and missing cases distinct |
| 19–21 | Responsive geometry, forest and heading reuse. Split binary intervals, scalar E3/E16 and directional approximations from independent responses |
| 22–24 | Heater, pulse, balanced airflow preparation and prescribed Carrier, adaptive heat and lifting. Match energy, boundary and correction service separately |
| 25–26 | Fine and C3 accumulation, ventilation and repair, S2 dry/wet and Full/Patch. Compare S3/S4 and frozen 2C on sealed support. Separate layout, geometry, application and publishing contributions |
| 27–28 | Historical draft and combined workshop. Repeat wind-only, heat-only, combined, source changes and door events with equal clocks. Separate slower publication and approximate significance |
| 29 | Correctness-only external clients including Activity, public access and expected private failures. Compare package closure, source size, public surface, branches, retained test obligations and rollback cost |

Across supported groups separate startup, steady state, disabled and idle ownership, scaling, sustained and paced tails, peak and historical memory, updates, publication, first sample and repeated reads. Include a conventional control where semantics intersect. Verify outputs before costs. Keep specialist fine traversal and missing contracts outside ordinary rankings. No 2E timings collected.
