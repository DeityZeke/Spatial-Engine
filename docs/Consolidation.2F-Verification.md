# 2F · Verification and cost record

[Plan](Consolidation.2F-plan.md) · [Evidence directory](evidence/consolidation.2f/) · [Clean restoration commands](Consolidation.2F-Archival.md)

## Reproduce on Windows

Use the root of a full clone, SDK 11.0.101 and Godot 4.7.2 Mono. Use Windows PowerShell with process execution policy Bypass if needed. The historical restoration scripts print temporary directories. Supply the printed base path as Historical. They retain the clones so the output can be inspected.

```powershell
./eng/Verify.ps1
./eng/Verify.ps1 -Full -Output artifacts/full
./scripts/Consolidation2F/Build.ps1 -Lane base -Output artifacts/compare
./scripts/Consolidation2F/Build.ps1 -Lane runtime -Revision e918b02 -Output artifacts/compare
./scripts/Consolidation2F/Build.ps1 -Lane full -Revision 261c47e -Output artifacts/compare
./scripts/Consolidation2F/Labs.ps1 -Historical '<printed base checkout>' -Output artifacts/labs
./scripts/Update-DesignPrinciples.ps1
./scripts/Consolidation2D/Inspect.ps1 -Out artifacts/principles
./scripts/Consolidation2F/Check.ps1
```

[Build](../scripts/Consolidation2F/Build.ps1) uses sequential clean local clones with no shared objects, empty package destinations, Release, one MSBuild node and disabled build servers. Path mapping and disabled SCM version stamping make assembly comparisons meaningful. Compare MSBuild's own elapsed field in every lane. Clone, audit and other job overhead are separate. The runtime and full JSON files additionally record outer timing. The baseline log supplies the build duration before the first audit failed. Host is the [same Windows machine as 2E](evidence/consolidation.2e/machine.json).

| Check | Original | After |
|---|---|---|
| Clean full build | [23.92 s](evidence/consolidation.2f/base-build.log) | [23.90 s](evidence/consolidation.2f/full-build.log) |
| Ordinary library build | Same 20-project solution previously documented | [7.84 s](evidence/consolidation.2f/runtime-build.log) for eight projects |
| Existing 176 checks, direct DLL | [10.703 s](evidence/consolidation.2f/base-tests.log) | [10.354 s](evidence/consolidation.2f/full-tests.log) |
| Main launch to capture and process exit | [1.902 s](evidence/consolidation.2f/base-home-seconds.txt) | [1.077 s](evidence/consolidation.2f/labs/labs.log) |

Single observations. Startup used the same Godot path, 60 FPS cap, disabled vsync and --capture on the main project. The baseline was captured afterward from the isolated base and includes first-use overhead. See [before](evidence/consolidation.2f/base-home.png) and [after](evidence/consolidation.2f/labs/capture/rendered/home.png). Build and startup comparisons do not establish repeatable speed changes. The [ordinary verification command](evidence/consolidation.2f/ordinary.log) took 13.79 s with warm outputs. [Full verification](evidence/consolidation.2f/complete.log) took 42.34 s after the clean solution build. They cover different work.

## Gates

* [Original](evidence/consolidation.2f/base-api.csv) and [final](evidence/consolidation.2f/full-api.csv) match all nine implementation and public reference SHA-256 pairs. 173 exported types, 2,841 declared public reflection members including accessors. [Runtime](evidence/consolidation.2f/runtime-api.csv) matches all eight shared outputs exactly, 172 types and 2,828 members. Only Spatial.Reference belongs exclusively to the broader build. No public API, friend, library or project configuration change.
* Unchanged kernel and solver inputs, consumer/fixture sources and benchmark paths allow reuse of the [regression screen](PERFORMANCE.md) for random points, aligned masks, batch and ordinary publication, history, local and long rays, material acquisition, sparse and full smoke and workshop. No new performance claim for those paths. The viewer menu was the only executable product change. No repeatable loss over 5% was identified. Small timing changes remain unresolved.
* Both pre and post [tests](evidence/consolidation.2f/verify/tests.log) passed. [Next proofs](evidence/consolidation.2f/verify/next-proof.log) cover 2,847 groups, 3,000 rays and 9,216 offset masks. [Four publication trials](evidence/consolidation.2f/verify/next-concurrent.log) passed 6,000 revisions each. Independent clients loaded Next, Objects, Carrier, Flow, Wind, Thermal, Smoke and Activity with only declared owners. See [DLL and build logs](evidence/consolidation.2f/verify/). 38 smoke controls and 134 transfer checks passed. The full path includes the fine-detail sample. The README example independently printed occupied then empty, exact count one and a hit.
* [Restoration](Consolidation.2F-Archival.md) passed from clean clones with no inherited build outputs. Frozen Activity, 1G and historical core and environment were recovered. [Viewer](evidence/consolidation.2f/verify/viewer.txt) built clean. [Main](evidence/consolidation.2f/labs/home/) reported the same occupancy fixture both ways. Ordinary 33-state JSON matched 2E both ways. The historical [HeatRoom player](evidence/consolidation.2f/labs/player/) processed 837 snapshots and 261 frames per mode. Its headless text summary has one trailing blank line trimmed. Windows PowerShell returned blank process exit fields in the first seven lab log entries. Success is supported by explicit log markers, captures, empty error streams and state comparison. The runner now requires markers and retains the process handle. Separate launches validated representative targets. Every interactive button was not individually exercised.
* [PDF](../SpatialLab-Design-Principles.pdf) regenerated identically twice. Windows.Data.Pdf rendered all [17 pages](evidence/consolidation.2f/principles.png). Checked added text, clipping and numbering. The original ten-page input stays hash-guarded. [Offline checks](../scripts/Consolidation2F/Check.ps1) compare registry exports, local link targets in changed Markdown, proof files, PDF hash and previous evidence against Git. External destinations and arbitrary historical anchors are outside this check. All nine 2E offline products matched.

## Accounting and failures

| Category | Charged / ceiling | Work |
|---|---:|---|
| Core and environmental timing | 0 / 6 each | Matched artifacts |
| Build measurements | 3 / 4 | Base, runtime, full |
| Historical restoration | 2 / 5 | Audit and 1G plus frozen control batch |
| Compatibility | 4 / 5 | Three successful assembly audits and one failed file-based compilation |
| Laboratory | 8 / 8 | HeatRoom pair, main pair, ordinary pair and two main captures |
| Targeted investigations | 1 / 4 | Failed initial cross-drive clone setup |
| Total | 18 / 38 | No timing rerolls |

The first local clone could not create a hard link between D and C. All subsequent clones explicitly disabled hard links. File-based reflection initially triggered IL2026 and IL2075 trim analysis. Disabling native AOT only for the inspection script recovered the existing baseline outputs without another build measurement. The first [viewer edit](evidence/consolidation.2f/viewer.log) misplaced local functions. Corrected before any lab launch, [clean rebuild](evidence/consolidation.2f/viewer-fixed.log). The inventory initially hit Windows wildcard normalization and incomplete owner assignment. Resolve wildcards after path normalization and join owners after graph construction. Frozen S3 uses a generator and the audit scripts have no owning library. The two expected 1A CS0122 probes are negative tests. Routine correctness, compilation, deterministic report, index and PDF work use the plan's exclusions.
