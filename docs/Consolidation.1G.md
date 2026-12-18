# Consolidation.1G | Adaptive fine-detail promotion and traversal

17 December 2026 · **Stopped for independent review** · [Frozen plan](Consolidation.1G-plan.md) · [Component selection and complete consumers](Consolidation.1G-Decision.md) · [Design](Consolidation.1G-Architecture.md) · [Storage](Consolidation.1G-Storage.md) · [Traversal](Consolidation.1G-Traversal.md) · [Interactive dashboard](evidence/consolidation.1g/index.html) · [Godot lab](../scripts/Consolidation1G/README.md)

**Take accepted F2 into ordinary compatibility testing after review. Keep Compact installed.** Fine detail can coexist with the unchanged ordinary row, but routing ordinary queries through the combined reader fails the overhead target. With one distant exception, a 4,096 m ray grew from 46.31 to 125.77 µs. Keep fine support optional.

For fine editing, start with fixed packed metre groups. For repeated quarter-metre masks, fixed word pages won the workshop. Fold exact uniform siblings. Automatic switching at five records per page lost to the best simple representation in both workloads. The 4,096-entry plane saved 43.2% complete storage with words. Equal count within one metre saved 86.2%. One isolated tick favored Flat at +224 B. Per-edit publication allocation fell 98.4% with words, compared with only about 11% for one batch. A maintained parent took about 59 ns versus 59.38 ms on historical C. Older views continued to read the old geometry.

![Godot lab with the aperture, inherited solid wall and mixed-scale path](evidence/consolidation.1g/visual/scene-4.png)

Launch the optimized Debug viewer from the repository root in PowerShell

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://DetailLab.tscn
```

Use arrows for presets, B on scene 11 for promotion, H for history and R or N on scene 12 for ray playback. [Captures](evidence/consolidation.1g/visual) · [Controls and reproduction](../scripts/Consolidation1G/README.md)

## Research answers

| # | Question | Finding |
| --- | --- | --- |
| 1 | Unchanged ordinary entry | **Supported.** Unmodified 48 B F2 row, nullable second directory on a view. |
| 2 | ≤5% overhead without detail | **Unsupported.** Point 46.6 to 49.6 ns (+5.4% paired), classification 50.7 to 129.9 ns. Both ordinary distance pairs drifted. |
| 3 | Low overhead elsewhere | **Unsupported.** Distant point +27.7% paired, mask 47.9 to 3,169.1 ns and long ray +169.7%. |
| 4 | Cheapest deep exception | **Supported.** Flat 3,464 B total versus Grouped 3,608 and Words 3,632. |
| 5 | What determines ownership | **Partially supported.** Count, occupied prefixes and group distribution dominate. d6 and d14 singletons use one entry. Exact impact of depth in arbitrary nested content is unresolved. |
| 6 | Grouping versus flat | **Supported.** At plane 64 the last sample is 62.5 versus 152.4 ns. At 4,096 the visible edit is 1.17 versus 68.46 µs. No universal crossover. |
| 7 | Dense local alternative | **Supported.** Words ties Grouped at four stored quarter cells and saves beyond four in a single page. At 16 writes dense bytes cost +488 B versus +520 Flat and +392 Words. |
| 8 | Promotion and return | **Partially supported.** Five up and four down for one prefix are measured switches. Complete live crossover versus Flat lies between 8 and 12 first-layer writes. Condensation changes that relation. |
| 9 | Hysteresis | **Unsupported.** Delaying return to two raised paired oscillation time 8–9%. |
| 10 | Reusable masks | **Supported within profile.** Same 64 positions verified at each d6–14. Depth 5 has a partial page. Generic requests and fast paths have different costs. |
| 11 | Virtual hierarchy | **Supported.** A single tick can skip nine strict intermediate depths below d4. |
| 12 | Broad classification | **Supported for summarized support.** One root delta and zero descendant visits on the 4K plane. A partial d1 can still require 512 group probes. |
| 13 | Local mutation | **Partially supported.** One plane edit shared 255 groups. A concentrated metre still reconstructed 4,096 entries. |
| 14 | Construction allocation | **Supported conditionally.** Historical C 671.62 MB to staged Flat 0.59 MB. Matched Words 0.53 MB misses the batch goal. Individual 626.24 to 10.13 MB clears 90%, misses 99%. |
| 15 | Compact recovery | **Supported on tested sequences.** No fine directory after removals, 3,240 B empty or 3,312 B occupied settled brick test. |
| 16 | Coherent publication | **Supported for single writer.** 32 mixed publications with retained rings and separate discard checks. Concurrent stress outside tested scope. |
| 17 | Retained cost | **Supported.** Releasing eight readers freed 673,696 B Flat, 25,880 Grouped and 26,032 Words. |
| 18 | Selective refinement | **Partially supported.** One fine step for a tick hit, 1,024 for a displaced tick in the same metre. |
| 19 | Return to coarse | **Supported.** Three returns after 12 equal-depth or 28 mixed-depth steps. |
| 20 | Oblique proof | **Supported within tested bounds.** Zero unexplained discrepancies in 3,000 box comparisons including obliques. Extreme precision and exhaustive mixed-depth coverage remain inconclusive. |
| 21 | Opening and obstruction | **Supported.** A four-step opening passes, offset aperture blocks, tick hit 0.370 µs versus 40.91 µs forced uniform. |
| 22 | Unrelated long rays | **Unsupported as a zero-cost claim.** Distant detail costs an extra 79.46 µs on the 4,096 m path. |
| 23 | Empty extent independence | **Supported.** Doubling x bounds kept 4,096 root intervals and four fine steps at 256, 4,096 and 65,536 ordinary slots. |
| 24 | Resolved access | **Partially supported.** Four ordinary reads 167.5 to 58.5 ns including resolution. Random single probes remain an issue. |
| 25 | Independent consumption | **Supported.** d4 mixed, d6 exact aperture and d8 obstruction. Word aperture 79.3 ns versus 4,779.3 ns for 64 samples. |
| 26 | Transfer | **Supported for evaluation.** Carry accepted F2 sorted partitions, immutable observations, adaptive L2 and XYZ masks into compatibility work. |
| 27 | Optional components | **Supported.** Words workshop 21.26 µs, Grouped construction 62.02 µs versus Flat 110.04 and 125.96 µs. Expanded 332–340 µs in band. Keep resolved access and fine traversal optional. |
| 28 | References | **Supported.** Preserve C's distinct writer and proof restrictions, Flat isolation, G4, Sticky, Dense and earlier 1F controls for their counterexamples. |
| 29 | Production readiness | **Outside tested scope.** Contract, range, budget, concurrency, persistence and consumer parity remain open. Automatic fine dispatch has demonstrated blockers. |
| 30 | Need another architectural checkpoint | **Unsupported as a prerequisite.** No new ordinary blocker. Propose Consolidation.2A after independent review with optional fine work isolated. |

## Revisions and launch accounting

Start 8296ba4ce8178754957b59135d9b6e8cf1aa707c on main. Plan 17fd416 preceded implementation and measurement. Each directory under [raw evidence](evidence/consolidation.1g) records source, command, status and machine. The budgets below include every failed launch.

| Category | Charged / cap | Measured revisions |
| --- | --- | --- |
| Ordinary, optional | 6 / 6 | 5ff2ca2 |
| Detail, scale | 6 / 6 | 5ff2ca2 |
| Edits, build | 6 / 6 | 3c56441 |
| Rays, distance | 6 / 6 | 3c56441, ba01293 |
| Material, successful play in combined | 6 / 6 | ba01293, ee2b33f |
| Ownership, lifetime, construction | 6 / 6 | 3c56441 |
| Extent and historical controls | 3 / 3 | 3c56441, cbd2e87 |
| Local | 3 / 3 | 5ff2ca2 |
| Visual | 4 / 4 | 0020d1a, cbd2e87 |
| Checks, proofs, verified, client, failed play, recheck | 6 / 6 | 357daf1, c49a4c0, 8627b9f, 3c56441, ba01293, ee2b33f |

**52 / 52 charged, 48 successful.** The failed pre-timing play setup is charged to targeted corrections, leaving exactly three completed workers per integrated family. Four failed launches are retained. [Checks](evidence/consolidation.1g/checks/checks1.err) targeted the wrong assembly. [Proofs](evidence/consolidation.1g/proofs/checks1.err) exposed incorrect XYZ slot ordering, corrected before timing. [Play](evidence/consolidation.1g/play/play1.err) exposed stale parent restoration when a complete sibling set folded back to its inherited value. ee2b33f removes the previous parent, adds incremental two-polarity round trips to the suite and supplies all three integrated play timings. [First render](evidence/consolidation.1g/projection/visual2.err) produced frustum errors and blank geometry. The final camera uses a local clipping range independent of the query. Exclude both old visual outputs from the visual verdict.

Earlier workloads remain explicitly tied to their revisions. The stale-parent case requires a surviving explicit parent and complete descendant fold to the inherited value. Plane builds, independent brick seeds, single toggles, seeded histories and the aperture control do not exercise that sequence. Keep their original timings as measured, without implying an identical post-fix retiming. Machine files reporting a tracked viewer project edit reflect the pending laboratory reference outside console dependencies. Final verified implementation cbd2e87a808a5ee72c231fce599dc4d2ba2f32b8. Evidence 82c8a5a. Resolve the closing documentation commit and checkpoint HEAD with `git log -1 --format=%H -- PROJECT_MEMORY/HANDOFF.md` at handoff. The pre-existing untracked OrdinaryAdapter.cs.uid is excluded. No push.

## Verification and limits

[Host](evidence/consolidation.1g/visual/machine.json) Ryzen 7 7800X3D, Windows 10, .NET SDK 11.0.101, runtime 11.0.1. Workstation concurrent GC, tiering and PGO disabled. Rotating and reversed scalar jobs, duplicate controls, two warmups, 10 ms pilot and five ≥15 ms windows. Median within worker then across workers. Paired percentages can differ from ratios of medians. Stable gains require consistent direction, >10%, >2× duplicate noise, timer floor and absolute cost per [plan](Consolidation.1G-plan.md). Exclude 50 unstable primary rows out of 940. Timed CPU, GC and pauses cover whole windows including resets even when isolated elapsed time excludes them. No per-event pause claims. The largest launcher sample was 109,625,344 B. Polling can miss peaks and the Godot console process does not establish child renderer memory. No resource cutoff. No FPS extrapolation.

* Clean Release solution and optimized Debug viewer builds. [176/176 groups](evidence/consolidation.1g/verify/tests.log) including occupancy, thermal geometry and retention. [Eleven client routes](evidence/consolidation.1g/verify/clients.txt) passed with the expected two negative access probes. [38 historical controls](evidence/consolidation.1g/controls/controls.json) matched frozen 6C data. No historical implementation or evidence rewritten.
* [Corrected proof suite](evidence/consolidation.1g/recheck/checks1.jsonl) passed 1,152 recursive edit groups, 3,000 ray cases and supplemental boundary, mask, fold and history checks. [Public consumer](evidence/consolidation.1g/client/client1.log) exercised compiled assemblies through a separate project before the fold correction. The regression suite protects subsequent changes. No new thermal physics or integrated thermal speed claim.
* [Headless](evidence/consolidation.1g/visual/headless.json) and [rendered](evidence/consolidation.1g/visual/rendered.json) produced 14 byte-identical observations across 12 presets. The separately rendered captures are diagnostic.
* [Machine summary](evidence/consolidation.1g/baseline.json), [summary CSV](evidence/consolidation.1g/summary.csv), [workers](evidence/consolidation.1g/workers.csv), [pairs](evidence/consolidation.1g/pairs.csv), [screens](evidence/consolidation.1g/screens.csv) and dashboard regenerated identically. 1,880 rows with duplicates, 5,640 worker rows, 3,348 additional screens. Logical and physical counters are scoped to the instrumented operations. Internal dictionary partitions, exact total bytes moved, per-phase transient peaks and exclusive traversal timings remain unmeasured.
