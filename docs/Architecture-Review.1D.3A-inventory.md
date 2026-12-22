# Inventory at ddd5f937a47553d8f921bc8e059f761b6a583322

[Assessment](Architecture-Review.1D.3A.md) · [Offline explorer](evidence/architecture.1d.3a/index.html) · [Proposed gates](Architecture-Review.1D.3A-migration.md)

Clean local main, synchronized at inspection. All figures exclude subsequent review files. [Tracked manifest](evidence/architecture.1d.3a/files.tsv) enumerates every path, classification, logical bytes, code and Markdown lines and Git blob identity. [Evaluated projects](evidence/architecture.1d.3a/projects.json) list all inputs, configuration and target paths. [Components](evidence/architecture.1d.3a/components.json) give compiled surface and reverse project consumers. [Typed edges](evidence/architecture.1d.3a/edges.json), [declared methods](evidence/architecture.1d.3a/types.tsv) and [source signals](evidence/architecture.1d.3a/signals.tsv) distinguish different kinds of dependency. Use project paths as keys. Short names like Comparison can collide.

## Reconciliation

[Audit](evidence/architecture.1d.3a/audit.txt) checked the exact ordered tree, all 89 project names, 1,622 evaluated Compile entries, tracked or recovered paths, and all ten [runtime solution](../eng/SpatialLab.Runtime.slnx) binaries against spatial references. There are 233 direct project references, 10 explicit assembly inputs, 26 friendship grants, six package items, 758 cross-directory compile inputs, 35 recovery links and 507 observed assembly references including framework dependencies. These sets overlap. Of 112 repeated compile paths, two shared inside the supported set are CellRayStepper (176 lines, 7,245 B) and HorizontalShelter (25 lines, 969 B). The 758 occurrences include 576 fixture inputs, 109 experiment, 39 tool, 26 script, three example, three src and two game paths.

Evaluated Debug for the Godot projects and Release elsewhere on SDK 11.0.101 with recovered HistoryRoot. PE metadata available for 58 projects. For others, counts of zero mean unmeasured. Type counts exclude names beginning with angle brackets, include nested types according to enclosing visibility and count accessors among declared public methods. These measures are not API compatibility proofs. Evaluation precedes build targets. The audit identifies 24 generated obj inputs including 16 absent, and 29 tracked C# files outside evaluated Compile (eight experimental, thirteen tooling, eight tmp). Inspect script-created projects, imported generators and conditional inputs before moving any. Heuristic signals include reflection and assembly configuration checks in benchmark code, generation, #if, extraction and build references. They cannot exhaust dynamic loads or establish runtime use. Friends grant access in the opposite direction to a normal consumer reference.

## Significant owners

Counts are compiled tracked C# lines including each project's linked inputs, visible/other named types and number of direct project referrers. See explorer for exact identities, incl. examples, historical controls and tooling. Binary-only clients are additional. Dispositions below are proposals.

| Component | Lines | Types | Users | Function, limit and disposition |
|---|---:|---:|---:|---|
| Core | 11,670 | 28/228 | 30 | Compact, Lean, Uniform and experimental readers. MIGRATE ordinary clients, RETAIN deep/inherited coverage and proof controls. |
| Core.Next | 863 | 21/7 | 28 | Rooted occupancy and proof rays used by Windward, samples, adapter and comparisons. PROMOTE ordinary after isolation. |
| Objects | 69 | 3/0 | 12 | Independent box discovery, linear cost. RETAIN. |
| Volumes | 795 | 16/3 | 14 | Registration, paths, persistence and structural publications. RETAIN, monitor high-churn copying. |
| Observations | 151 | 7/0 | 14 | Typed field acquisition and clipping, caller checks currency. RETAIN. |
| Wind | 1,808 | 40/11 | 15 | Older directional sampling and shelter. EXTRACT selected controls. |
| Flow | 3,823 | 45/36 | 21 | Sparse, active and obstacle responses. EXTRACT after locality and quality checks. |
| Thermal | 2,704 | 15/25 | 20 | Material heat, seams and RoomHeat. RETAIN until equivalent callers and tests. |
| Smoke | 1,558 | 21/6 | 17 | Adaptive ventilation and drift. RETAIN independent behavioural controls. |
| Carrier | 123 | 2/0 | 12 | Standalone graph balance. RETAIN independent comparison. |
| Reference | 129 | 1/0 | 13 | Dense oracle on Core. RETAIN outside ordinary runtime. |
| Dynamics | 2,264 | 0/48 | 5 | One living experimental owner, friend consumers. CONSOLIDATE numerical development here subject to validity gates. |
| Dynamics.Next | 93 | 0/2 | Comparison | Geometry boundary, limited column support. RESEARCH. |
| Windward | 8,641 | 4/66 | Application | Independent active game with authored panel authority and persistence. RETAIN. |
| Viewer | 29,284 | 67/319 | Application | Research visualization with mixed dependencies. ARCHIVE only superseded scenarios after unique debug coverage is secured. |

## Six dependency views

Arrows point to required inputs. The [explorer](evidence/architecture.1d.3a/index.html) resolves projects and consumers and distinguishes compile links, grants and binary dependencies.

```text
1 Supported
  Wind, Flow, Thermal, Smoke -> Core
  Flow -> Wind/HorizontalShelter.cs (source only)
  Next -> Core/CellRayStepper.cs (source only)
  Observations -> Volumes -> Objects
  Carrier -> framework
2 Active development
  Windward -> Next, Volumes, Observations, Dynamics
  ED adapter -> Next, Dynamics
  material controls -> Thermal -> Core
  Spatial.Viewer -> both cores, Carrier, Wind, Flow, Thermal, Smoke,
                    Reference, Activity, Detail, Hybrids, Micro, Ordinary
3 Numerical
  sample, tests, game, Replay, adapter -> Dynamics -> framework
  Comparison -> recovered controls, tests and adapter -> Dynamics (via tests and adapter)
4 Game
  Godot .NET -> Spatial.PlayableWorld -> Next, Dynamics, Volumes, Observations
  deployed assembly closure also includes Objects
  Windward.Replay -> linked EnvironmentRun.cs and SourceReplay.cs
5 Verification and history
  eng/Verify -> runtime + independent examples and full suite when selected
  ED Verify -History -> 3A overlay -> Environmental capsule -> generated inputs
                     -> Comparison + prior evidence tables -> ReplayAudit
6 Proposed
  games -> selected public spatial and numerical owners
  optional geometry adapter -> Next + Dynamics
  Next -> private shared source, Dynamics -> framework
  Observations -> Volumes -> Objects
  compatibility controls -> pinned historical owners
```

**Deployment.** Next exports a working independent binary. With SDK defaults but only its own source directory it fails [CS2001](evidence/architecture.1d.3a/isolation.txt) until the sibling stepper compiled with SPATIAL_NEXT_STEPPER is present. Flow similarly needs the shelter source in addition to Core. Thermal, Smoke, Wind and Reference require Core. Carrier, Objects and Dynamics have no project runtime dependency. Volumes needs Objects and Observations transitively needs it. This is closure evidence, not a clean standalone build of every possible subset. Next.Sample, Modules.Sample, Activity.Sample, Fire.Sample and a consolidation client rely on prebuilt DLL paths. Comparison takes recovered binaries. PrivateMath and architecture tests must retain private math and bit-order witnesses.

**Game.** Both game and viewer evaluate net11.0 with Godot.SourceGenerators, GodotSharp and GodotSharpEditor 4.7.2 in Debug. The [deployment evidence](evidence/architecture.1d.3a/windward.txt) confirms no old Core, Wind, Flow, Thermal or Smoke. [PW × ED](PWED.0A.md) uses construction stamps, hinges and room transforms. Its game-owned schedule, prescribed vane, heat pair, Survey and journal are a real counterexample to requiring a regional atmosphere. Geometry invalidation can matter even when an occupancy bit stays unchanged. Friend access weakens the external API test. Replay compiles linked code and inspects deployment. No current gameplay, editor import, graphics, interactive save or foreign platform tests were performed. The viewer's 13 direct references are unrelated to this game's deployment.

**History.** [Capsule](../archive/Environmental/README.md) ad49eb1 stores 1,283 files (7,861,927 B uncompressed, 2,883,646 B zip). [Overlay](../archive/Environmental.3A/README.md) pins 37 files at f9c155b. Recovery validated hashes, generated section sources, executable baseline and 73 island fingerprints. [Verification](evidence/architecture.1d.3a/verification.txt) includes earlier parity and 132 section and 80 island rows. Source recovery is independent of Git. Current retrospective verification additionally reads earlier result files. Initial full export omitted the Sandbox.6B Draft fixture. History later required ED.1A and ED.1B.1/2 CSVs beyond 3/3A. Full verification passed after restoring that fixture. History resumed at prior after adding the pinned evidence, then completed island, section and audit commands. The corrected export script consolidates those inputs. No second uninterrupted end-to-end run claimed.

## Workspace accounting

[Machine table](evidence/architecture.1d.3a/workspace.json) groups each tracked blob path once. Lines include comments and blanks in C#, PowerShell, GDScript, Python, JS, shaders and Analysis.txt where applicable. Documentation counts Markdown separately. Path categories are reproducible ownership proxies. They do not certify every line as maintained. Research projects mix drivers and algorithms. No inflated precision for generated reports whose provenance lacks markers.

| Group | Paths | Logical B | Code lines |
|---|---:|---:|---:|
| Installed Core | 58 | 511,827 | 11,670 |
| Next own folder | 7 | 33,865 | 687 |
| Three spatial options | 11 | 43,065 | 1,015 |
| Five installed environmental projects | 73 | 435,542 | 9,991 |
| Reference | 2 | 4,991 | 129 |
| Active ED plus adapter and script | 30 | 106,355 | 2,400 |
| Activity prototype | 6 | 21,851 | 586 |
| Other experiment folders including historical controls | 268 | 2,238,232 | 20,425 |
| Research tooling and benchmarks | 496 | 2,872,738 | 46,505 |
| Verification | 108 | 856,130 | 15,847 |
| Examples | 151 | 893,339 | 16,892 |
| Viewer | 162 | 1,017,124 | 20,918 |
| Game source and assets | 120 | 4,053,322 | 8,910 |
| Fixtures | 60 | 311,337 | 7,624 |
| Documentation | 360 | 5,371,478 | 34,590 Markdown |
| Evidence notes including generated tables | 5 | 28,025 | 313 Markdown |
| Evidence data | 8,108 | 991,900,754 | excluded |
| Interactive evidence | 43 | 247,794,730 | excluded |
| Recovery | 24 | 3,465,566 | 112 |
| Tracked tmp | 58 | 75,486,970 | 422 |
| Build/navigation | 5 | 2,191 | 0 |

All 10,155 tracked paths total 1,337,449,432 B, 164,133 code lines and 36,283 Markdown lines including colocated notes. [Ignored snapshot](evidence/architecture.1d.3a/ignored.json) is volatile, including `16.9 GB in artifacts and this review's exports. Git at start reported 805.17 MiB packed and 7.52 MiB loose. Removing paths from an ordinary solution, relocating them or adding recovery bundles does not reclaim historical Git storage.

| Distinct compiled C# footprint at this revision | Projects | Files | B | Lines |
|---|---:|---:|---:|---:|
| Current supported solution | 10 | 138 | 1,018,035 | 23,363 |
| Proposed ordinary spatial selection including shared input | 4 | 14 | 79,460 | 1,878 |
| Same plus current numerical owner | 5 | 39 | 175,399 | 4,142 |

These are selection scenarios, excluding new API or migration work. Numerical owner presently sits outside the ten. Compatibility would retain legacy code. No actual deletions or projected speedup. Offer a short current reference, one build and per-capability sample index, linked research map, separate frozen index, and one current handoff linking durable decisions instead of repeating reports. Keep raw failures and control data addressable by hash. Regenerate derived pages from manifests, preserve unique offline demonstrations, keep transient outputs ignored. No external storage or history rewrite.

## Reading register and reproduction

* **Fully inspected for this purpose** — the request, repository instructions, review plan, new characterization and inventory sources, Next project and shared link, standalone verification entry points, selected owner files including SectionGrid, and new raw control results.
* **Partial, targeted implementation and report reading** — [design principles](../SpatialLab-Design-Principles.pdf) including the eight rules, [navigation](../README.md), [design](../SPATIALLAB_DESIGN_REFERENCE.md), [method](../SpatialLab-Experiment-Method.md), project memory and decisions, Architecture Reviews [1A](Architecture-Review.1A.md), [1B](Architecture-Review.1B.md), [1C](Architecture-Review.1C.md), [1D.1](Architecture-Review.1D.1.md), [1D.2](Architecture-Review.1D.2.md), [1D.2A](Architecture-Review.1D.2A.md), consolidation and regression evidence, EF.4A–C, Windward deployment and adapters, selected Core, Next, Wind, Flow, Thermal, Smoke, Carrier and Dynamics source. Read ED.0, 1A, vertical momentum, mixing, transport, compatibility, refactor and 3C through 3C.2 for ownership, ranges, measurements and negative findings.
* **Automatically inventoried** — every tracked path, evaluated projects, selected build outputs, evidence metadata, conditional and generation signals. **Historical reference only** — earlier R1, AHFF, WSVT, Sandbox and EF worker populations outside the cited controls, historical proposals and recovered sources beyond replay checks.
* **Unexamined in depth** — exhaustive PDF and asset contents, every raw measurement and generated page, third-party internals, unsampled build conditions, all historical compilers and live gameplay. No review of personal data. No runtime or historical changes.

From local main with Git, Windows PowerShell, .NET SDK 11.0.101, Godot .NET 4.7.2 build dependencies and package restore available, use fresh ignored outputs. Run from repository root, with script execution enabled for the process. The probe writes Directory.csv and Precision.csv under its output. The latter is stored as precision.txt here. Machine timing and ignored bytes vary.

```powershell
$s = 'scripts/Architecture1D3A'
$r = 'artifacts/review-replay'
$d = "$r/index"
& "$s/Verify.ps1" -Output $r
& "$s/Probes.ps1" -Output "$r/probes"
& "$s/Evaluate.ps1" -Root $r -Output $d
dotnet run -c Release --project $s -- "$r/base" $d
& "$s/Audit.ps1" -Root $r -Output $d
& experiments/Environmental.Dynamics/Verify.ps1 -CleanExport -Output "$r/clean"
```

Rebuild the offline explorer with `powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3A/Explorer.ps1` from the checkout. It embeds the committed inventory and both comparison matrices, with no network calls. Open index.html locally with `?check` appended for its self-test. A fresh headless Edge profile returned “PASS offline architecture explorer” after all graph views, supported filtering, project search, neighbour selection and tables. Project and report links need the surrounding checkout.

The inventory program reads the pinned Git tree. Subsequent code changes need a separately pinned study. The standalone ED clean export uses HEAD, verified here with identical numerical inputs.
