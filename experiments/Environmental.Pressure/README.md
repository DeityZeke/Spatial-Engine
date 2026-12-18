# EF.2C · Pressure experiment

[Plan](../../docs/EF.2C-plan.md) · [Results](../../docs/EF.2C.md) · [Offline dashboard](../../docs/evidence/ef.2c/visual.html)

From the repository root, use Windows PowerShell and the repository SDK.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Pressure/Run.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Pressure/Report.ps1
```

Use a fresh directory for independent repeats via Run's `-Output` and Report's matching `-Evidence`. Default artifacts/ef2c/replay. Open visual.html locally. The template alone has no data. Run builds the isolated Release console, executes four sequential timing processes, invokes the accuracy pass separately and verifies their agreement. The last process disables tiering and PGO. The position column is zero based. Archive check only and separate numerical replay respectively

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Pressure/Verify.ps1 -Evidence docs/evidence/ef.2c
dotnet run --project experiments/Environmental.Pressure -c Release -- artifacts/ef2c/check check
```

## Implementation and records

* [Case](Case.cs) reuses EF.2B's original and impulse inputs. Grid suffixes are cells per metre. [Model](Model.cs) uses the unchanged continuous EF.1 Block and the oriented EF.1 thermal and tracer exchange. [Pressure](Pressure.cs) implements the specialized red-black traversal, modified check schedule, trial factors and diagonal PCG. Additional rows and right hand sides are allocated only for those candidates. The historical stencil remains resident in Block. Compilation on the initial step and every width change is charged to complete elapsed time.
* [Driver](Program.cs) executes EF.1 Resolved independently on the original, checking every Previous signature and sweep count. Fast matches Previous every step in every trace. [Audit](Audit.cs) observes all methods after advancing each model independently. No reference state enters a candidate solve. [Verify](Verify.ps1) checks retained EF.2B hashes and work, completeness, stopping counts, trace totals and agreement of each timed run with the audit.
* Each cost.csv records construction, elapsed, process CPU, nested pressure time from RHS preparation including optional reset through velocity correction, step tails, edit totals and thread allocation in bytes. Edit totals include normal work on edited steps. Timers exclude inputs, warmup, hashes and observations. CPU has coarse resolution. summary.csv reports medians over the three default workers, pinned elapsed separately and ratios of medians. nsPerCellIter charges the whole pressure interval over iterations × cell count. A PCG iteration has multiple vector passes. win requires the full timing screen against Previous.
* quality.csv includes iterations, tests, edit iterations, peak iterations, PCG matrix products including initialization and residual verification, and PCG scalar reductions including component compatibility and gauge work. SOR max tests and shifts are outside PCG counters. coreMs and shiftMs come from separate instrumented diagnostics, including repeated clock reads. PCG core includes compatibility, initialization, gauge and explicit residual verification. These timings cannot be added to worker times.
* div, gap and net are peak absolute divergence (/s), its disagreement with the independent pressure stencil (/s), and net volume flow (m³/s). ledgerJ and ledgerM cover both room and total inventories. maxK covers mean and stratification, maxMass covers room and lower-half tracer, maxRate covers both gross flow directions. cellK, cellMass, velocity and gradient are maximum pointwise differences in K, tracer units, m/s and Pa/m. The gradient uses interior and open faces only. arrivalB, lowerB and reversal use end ticks with zero for absent events. delay is the maximum timing difference over both rooms, their lower halves and first reversal.
* trace.csv tick 1 starts at time zero. doors gives width in half metres. heat is W and impulse is m/s. start, fourth and end give peak absolute continuity residual in /s, after initialization, after iteration four and after the last offset respectively. active and active4 count cells exceeding 1e−5/s. Missing fourth samples use NaN and −1. above and above4 are sums of these counts with cells4 as the eligible fourth-iteration denominator. decades sums log10(start / max(end, 1e−15)) over steps starting above zero. summary.csv divides this sum by total iterations or pressure µs. Cold resets can increase the apparent reduction simply by starting farther from the answer.
* phases.csv totals iterations for the original replay over half-open time intervals in seconds. The source enters after projection. warmBetter and warmWorse count steps where Previous used fewer or more iterations than Zero. All trajectories use the same timestep within a case.
