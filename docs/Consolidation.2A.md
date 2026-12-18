# Consolidation.2A | Production compatibility and migration candidate

**Recommend Spatial.Core.Next for further ordinary integration. Keep Compact installed and Uniform available separately.** The standalone DLL can serve ordinary occupancy users without environmental dependencies. It does not cover all existing contracts. Independent review is next.

[Selection and 35 answers](Consolidation.2A-Decision.md) · [Architecture and diagram](Consolidation.2A-Architecture.md) · [Compatibility](Consolidation.2A-Compatibility.md) · [Performance](Consolidation.2A-Performance.md) · [Local dashboard](evidence/consolidation.2a/index.html)

## Executive findings

* Reused the frozen F2 sorted directory and adaptive local layout. Rewrote the writer, change detection, public values and observation boundary. The ordinary assembly owns five C# files with 754 nonblank lines. Removing experimental choices from this path leaves broader capabilities and conversion work elsewhere.
* All five matched 16-step loops reduced elapsed time by 45–72% versus Compact. Four improved 11–23% versus F2. Dense versus F2 was inconclusive. Four improved against fixed, with distributed burst inside the equivalence band. Ordered copies, burst publication and long direct rays remain reasons to keep controls.
* Sparse live owner at 65,536 sites was 3,154,448 B versus 3,154,464 F2, 26,597,416 Compact and 45,958,640 fixed. Creating it allocated roughly 51 MB. Eight distributed edits took 1.65 µs including publication. Single-edit timing drifted.
* The adapter regressed on terrain loading. In the separate correction experiment the ordinary batch took 260 µs versus 523 µs for direct F2. Recreating the input array brought it to 533 µs. Expanded-world load comparisons remain open.
* Terrain output, doorway edits and heat reconciliation matched. Heat with direct masks took 45.07 µs versus 55.62 µs on the Compact comparison path. The independent wind and smoke tests cover geometry reads. Full solver migration, replacement of production defaults and archival remain deferred.

## Try it

[Standalone guide](../src/Spatial.Core.Next/README.md) · [Binary client](../examples/Next.Sample/Program.cs) · [Tests](../tests/Next.Tests/Program.cs) · [Reproduction, controls and lab keys](../scripts/Consolidation2A/README.md)

From the repository root in PowerShell

```powershell
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true
& 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe' --path tools/Spatial.Viewer --resolution 1440x930 res://ConsolidationLab.tscn
```

Compare held and current observations while stepping the doorway. Select an unavailable region to see how coverage changes the proof. [Coverage capture](evidence/consolidation.2a/visual/scene-8.png) · [Door capture](evidence/consolidation.2a/visual/scene-10.png)

## Experiment ledger

Clean start b8c4e40d210084737203563275ebf2cdec3ef47b. [Plan](Consolidation.2A-plan.md) 2fdb961, candidate 37d30c0. Every family directory records exact commits and process status in launches.csv.

| Measured revision | Charged work | Launches |
| --- | --- | --- |
| 9a69406 | Independent proof and external client, two concurrency runs | 4 |
| 82ea3e0 | Terrain, interactive loops and environmental paths | 9 |
| cefe6c9 | Queries, local reads, edits, construction, memory and lifecycle | 17 |
| a5ff9b3 including f23129f | Traversal, index, extent, historical controls, sustained and visual | 14 |
| f33ce87216837f8771080d02e0723b8df6c1cf78 | Three corrected loading runs after [amendment](Consolidation.2A-bulk.md) 1ba977c | 3 |
| 1b45a73 | One additional ownership diagnostic isolating single and multiple exceptions under the remaining lifetime allowance | 1 |

48/50 charged, zero failed. Two visual slots unused. Limits 360 seconds and 4 GiB, 6 GiB for visual. Polling can miss short-lived processes and Godot child memory. Routine builds, existing tests and offline reporting were separate. Final verified library f33ce87 adds SetCells only to the library. Its targeted tests ran on all three final workers. The earlier differential, concurrent and visual results apply to unchanged paths on the listed revisions. No repeated campaign after this addition.

## Verification and limitations

* [Release solution](evidence/consolidation.2a/finalVerify/build-SpatialLab.slnx.txt) and [optimized Debug viewer](evidence/consolidation.2a/finalVerify/build-Spatial.Viewer.txt) passed with no warnings or errors. [Historical tests](evidence/consolidation.2a/finalVerify/tests.log) passed 176/176. [Eleven client routes](evidence/consolidation.2a/finalVerify/clients.txt) passed with two expected negative access probes. All 38 frozen smoke controls matched.
* Separately the [candidate checks](Consolidation.2A-Compatibility.md#independent-verification) found no unexplained differences on the supported fixtures. [Headless](evidence/consolidation.2a/visual/headless.json) and [rendered](evidence/consolidation.2a/visual/rendered.json) replays agreed on all 33 observations. Twelve rendered captures are retained.
* 45 primary rows excluded for drift. Four-second runs establish no rare GC bound. Raw [archive](evidence/consolidation.2a/) includes launch records and [machine configuration](evidence/consolidation.2a/finalVerify/machine.json). First offline assembly expected structured proof logs. The reporter now derives and checks sidecars from preserved text logs. Offline regeneration reproduced baseline JSON, four CSV summaries and the interactive HTML byte for byte.
* Usage and reporting a1c15a5, evidence 27b6344 and fa9dc78. The [handoff](../PROJECT_MEMORY/HANDOFF.md#next-development-sequence) records the report commit. Identify the closing documentation commit and final checkpoint HEAD with `git log -1 --format=%H -- PROJECT_MEMORY/HANDOFF.md` at handoff. Verify the checkout with `git status --short`. No push.

[Roadmap](POST_SMOKE_CONSOLIDATION.md) · [Experiment dispositions](../PROJECT_MEMORY/EXPERIMENT_DISPOSITIONS.md) · [Design reference](../SPATIALLAB_DESIGN_REFERENCE.md)
