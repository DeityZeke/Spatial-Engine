# Architecture Review.1B · What needs to be shared?

20 December 2026 · Implemented for independent review

[Minimum contract and precision](Architecture-Review.1B-mathematics.md) · [Implementation inventory and deployment](Architecture-Review.1B-assemblies.md) · [Timing and JIT](Architecture-Review.1B-performance.md) · [Predeclared plan](Architecture-Review.1B-plan.md) · [Evidence](evidence/architecture.1b/)

**Keep Core and Next independently deployable.** Share conventions and differential tests first. There is real duplication in ray stepping and quarter-metre arithmetic. The complete acquisition tests point to a different performance opportunity. When a consumer wants a 4³ material word, reconstructing it with dozens of point queries can cost far more than the boundary between DLLs.

| Candidate | What changed | Aligned Next ns | Checked mm to Next ns | Both-client bytes | Judgment |
|---|---|---:|---:|---:|---|
| A | Stock binaries, app adapters | 17.37 | 17.58 | 422,898 | Keep as control |
| B | Full Core + Next recompiled together | 17.35 | 18.16 | 412,781 | No speed case, expensive narrow closure |
| C | Separate implementations and shared arithmetic DLL | 17.75 | 18.15 | 434,053 | Works for a bounded input type, no current requirement |
| D | Both plus boundary math compiled together | 18.54 | 18.61 | 418,413 | Widest dependency for tiny operations |
| E | Helper source compiled independently | 17.90 | 18.09 | 433,602 | Useful model for private identical formulas |
| F | Add Objects, Volumes and Observations | — | — | — | Conceptual only, loses opt-in structure |

Ordinary worker medians. A and B isolate packaging. C–E include the actual occupancy sources with representative mathematical ports. Native internals remain independent. No measured complete recurring gain passed the 5% paired and pinned rule for a packaging change. This leaves smaller effects and different consumers unresolved.

## Decisions A–M

| Question | Conclusion and strength |
|---|---|
| A · Assembly boundary | **Measured.** In the same/split helper test the final JIT inlined both to 113-byte loops. There was a first-load difference, with no admitted recurring boundary penalty. Core and Next do not call each other directly. |
| B · Types and adapters | **Measured.** Native versus reconstructed triples took 1.111 vs 1.109 ns in the arithmetic control. A generic exact scale conversion inside acquisition took 34.35 vs 17.37 ns for already-native input. Semantics and operations matter. |
| C · Removable conversions | **Inferred.** Equal-scale, equal-frame XYZ copies and matching interval construction can disappear with common types. C and D demonstrate a common port argument. Native point construction still occurs. |
| D · Required conversions | **Verified.** Different units, origins, poses, coverage, cells, bit order, sign conventions, age limits and query proof require matching even if types coincide. |
| E · One DLL | **Measured.** B saves 2.39% with both and expands Next-only from 50,325 to 412,781 B. No compelling deployment or speed benefit overall. |
| F · Shared arithmetic DLL | **Measured and inferred.** Shared implementation and identity are possible with independent occupancy libraries. No speed benefit to reproduce. New bindings and a dependency remain. |
| G · Maintenance | **Source inspection.** B preserves both copies of every overlapping method. Factoring code is a separate decision. E can remove a duplicate body while retaining local types. |
| H · Native APIs | **Retain.** Lattice addressing, direct masks, variable authority and query guarantees still differ. Compiling together would not remove these needs. |
| I · External word | **Conditional.** Document linear X-fastest bits and gaps at a specific 4³ seam. Preserve native reads. Do not require two conversions when the source already emits the requested order. |
| J · Common position | **Defer.** An agreed region and context usually suffice. Preserve explicit support, origin, scale, frame and time. Use existing domain-local units for recurring work. |
| K · 256,000/m | **Verified subset.** Useful exact test and interchange scale for mm plus binary widths and centres through 1/1,024 m. Deeper and arbitrary rational scales or full-range translations can fail. |
| L · First duplication | **Recommendation.** Put signed clipping and initial-cell tests around the two identical stepper tails first. Evaluate private source sharing of ClipAxis, Initial and Exit before any public geometry type. Guard quarter-metre arithmetic separately. |
| M · Reject or defer | **Defer** universal points, a global parent order, permanent merging, general mask adaptation, scheduler and new production dependencies. No current consumer establishes the required common semantics. |

## What belongs in 1C

**Smallest next change, subject to approval.** A shadow material acquisition at the existing [RoomHeat.MaterialMask](../src/Spatial.Thermal/RoomHeat.cs#L75) call site. Keep the original classify/point route and an independent point oracle. Compare a native Next word, explicit conversion only when needed and a conventional direct block. Retain Compact's empty/full shortcut, exact unknown refusal, signed edges, edits, cancellation, publication identity, old views and query budgets. Include setup, topology maintenance, complete heat evolution, allocation and held storage. Reject divergence before timing and compare with the existing [2A](Consolidation.2A.md) and [2E](Consolidation.2E-Decision.md) controls.

The stock Next reader took 4.43 µs for 256 mixed requests versus 220.05 µs for points on the same backing. Compact plus classification took 406.84 µs. These are **acquisition** costs. We have not measured how much of an actual heat run they could save. Prepared masks are promising for repeated reads, with noisy maintenance and no measured reuse crossover. 1D should decide whether any consolidation survives real consumer costs and rollback constraints. [Consolidation](Consolidation.2F-Decision.md) stays closed.

**Other tracks.** [ED.0](ED.0.md) was already committed at entry. Only its source and documentation informed the representative atmosphere. It can keep physical metres, anisotropic cells and authoritative time. [Windward](Bridge.0A.md) can keep construction millimetres, local display coordinates, Next and independently owned LayeredAir. Preserve geometry exclusions, registry/provider lifetime and source age. No change to either project, gameplay, archive, EF.4D/E or Bridge.0B.

## Baseline, correction and reproduction

Clean main c5a0135 tracking origin/main at entry, nine ED.0 commits from 62b1c54 through c5a0135 after the supplied 7aabdce. Historical detached worktrees under artifacts, no other active branch checkout observed. Isolated local branch architecture-review-1b. Windows PowerShell, SDK 11.0.101 only, [global lock](../global.json), [nullable and warnings as errors](../Directory.Build.props), [memory guide](../PROJECT_MEMORY/README.md) and [experiment method](../SpatialLab-Experiment-Method.md). No applicable AGENTS.md found.

[1A](Architecture-Review.1A.md) accepted with its historical qualification. The stock solution reproduced CS0104 at HeatExperiment.cs:118, PortAir.cs:142 and HeatChecks.cs:112. Maintenance 6488ff2 qualified Flow.AirState only. Both stock Release builds and ordinary and full verification then passed with no alias, including 190 groups, 2,847 aligned groups, 3,000 independent rays, 9,216 offset masks, four 6,000-revision concurrency runs, public clients and 13 observation groups. [Execution extracts](evidence/architecture.1b/verification.txt) · [Separate 1A characterization](evidence/architecture.1b/contracts.txt).

6267b15 froze the plan. 50da402 added mathematics, 60f3996 generated projects, 9c0a597 recorded the first worker source and ae98e08 the corrected measurement source. 7353f00 preserves the inventory and both runs. From the repository root use a fresh ignored output directory for each campaign. The scripts below are standalone. The last four use a new PowerShell process for local diagnostic switches.

```powershell
dotnet build eng/SpatialLab.Runtime.slnx -c Release
dotnet build SpatialLab.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output artifacts/ar1b/ordinary
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Full -Output artifacts/ar1b/full
dotnet run --project tests/Architecture.Review -c Release
$p='experiments/Architecture.1B'
dotnet run --project "$p/Check" -c Release
$run='artifacts/ar1b/repro-'+(Get-Date -Format yyyyMMddHHmmss)
powershell -NoProfile -ExecutionPolicy Bypass -File "$p/Build.ps1" -Output "$run/build"
powershell -NoProfile -ExecutionPolicy Bypass -File "$p/Inventory.ps1" -Output "$run/inventory.csv"
powershell -NoProfile -ExecutionPolicy Bypass -File "$p/Measure.ps1" -Build "$run/build" -Output "$run/timing"
powershell -NoProfile -ExecutionPolicy Bypass -File "$p/Summarize.ps1" -Timing "$run/timing"
```

Each letter and worker number identifies a CSV of raw samples and a log of configuration, setup, loaded dependencies, fixture counts and checksums. Worker 4 is diagnostic. JIT listings are separate from timing. Text evidence is normalized to UTF-8 with trailing whitespace removed. The first timed pass is under preliminary and the corrected results under measured. The benchmark gate checks outputs before measurements and the summary checks paired rows. No application deployment, public migration or follow-on checkpoint was performed.
