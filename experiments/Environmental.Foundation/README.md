# Environmental.Foundation.0

[Study and conclusions](../../docs/EF.0.md) · [Predeclared screens](../../docs/EF.0-plan.md) · [Committed data](../../docs/evidence/ef.0) · [Open the self-contained comparison locally](../../docs/evidence/ef.0/visual.html)

Isolated .NET 11 scalar experiment. The project compiles unchanged HeatRoom and WindScene files, referencing Next for the existing closed room and Compact for the existing wind control. No production assembly references this project.

From a Windows PowerShell prompt at the repository root, choose the correctness-only command or the six sequential workers and report.

```powershell
dotnet run --project experiments/Environmental.Foundation -c Release -- artifacts/ef0/check check

powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Foundation/Run.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Foundation/Report.ps1
```

Use a fresh output directory via `-Output` and matching `-Evidence` to retain multiple runs. The default is `artifacts/ef0/replay`. For report-only regeneration, copy the evidence tree to a scratch folder and point Report at the copy. Open visual.html in a browser. The template in this directory needs data injection. No server or external dependencies. Do not run multiple drivers concurrently, as they reuse artifacts/ef0/work.

## Evidence guide

* Revision names the benchmark C# code. The original run stopped on an order-only mismatch in the second wind table. Verified both F tables by row, resumed preserving the first two workers and changed the driver to allow that permutation only. Other reference CSVs must match byte for byte. Use the final scripts with the measured revision's model code. No samples discarded. Worker rotations change test order within selected families. The same numerical results are retained once in reference. Storage and activity include per-worker memory readings.
* raw contains run settings and check counts, complete and trajectory for C/D, storage for A, activity for H and cost for the rest. Steps matches totals by numeric mode even when execution order rotates. IDs 0 thermal, 1 shared, 2 duplicate and 3 vertical drift. The movement column is an inclusive component of the first Flow call. The complete timer encloses all 1,200 steps, clock reads and record writes into a preallocated array. Step rows exclude recording. Neither includes later CSV writes or reference diagnostics. Constructor probes are separate. First step starts from rest after the diagnostic replay, so it is not cold process startup. No air-only standalone solver.
* Cost rows give first invocation, batch length, sample count, median and nearest-rank p95 in µs per operation and allocated bytes per operation. First and one warm batch excluded from the distribution. CPU is total process time across measured batches (including loop overhead), elapsed is summed inner intervals in ms. Coarse CPU increments can read zero. Some delegates already ran during correctness checks. Initialization rows and first calls show setup exposure without guaranteeing cold code. No pacing, JIT controls beyond those recorded or disassembly. The six columns of medians-us retain separate runs. Sensitivity aligns one-second observations. Tracer maps sum along depth, other section quantities are means. Pressure and circulation results use separate boundaries.
* A operations include pre-sized construction, full copy, 4,096 deterministic membership probes (seed 157), a full channel scan, a move plus restore and a detach plus restore with a confirming read. H tick cost repeats the heated step on a continually advancing loop. Idle is an empty active-list dispatch. Exact H work counts come from the separate fixed 120 s pulse. Memory probes force collections outside timers. Payload estimates exclude object headers. A uses x64 dictionary slots of 52/28/40 B including bucket for owned/shared/unattached respectively. H tracks 28 B per index slot, 136 B per room for a reference, 12 doubles and four scalar doubles, 16 B per link and two active IDs. Managed deltas include overhead, can be noisy and do not measure RSS or peak scratch.
* Correctness runs throw on ledger, geometry, probe, history, guard or analytical failures. Behavioural and timing screens are research outcomes, never automatic correctness failures. Keep failed screens visible. Runs on a different architecture or runtime may change floating-point order.
