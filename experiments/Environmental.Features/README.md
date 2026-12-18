# EF.2E · Environmental features

[Decision and results](../../docs/EF.2E.md) · [Frozen plan and review](../../docs/EF.2E-plan.md) · [Interactive evidence](../../docs/evidence/ef.2e/visual.html)

Run Windows PowerShell from the repository root with the repository SDK. Use a fresh output directory. Keep the checked-in evidence intact.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Features/Verify.ps1 -Evidence docs/evidence/ef.2e
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Features/Run.ps1 -Root artifacts/ef2e/new
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Features/Report.ps1 -Evidence artifacts/ef2e/new
```

Report verifies the run, generates two median tables and embeds CSV data in a self-contained visual.html. Open it locally. For the original wall-contact screen, use the source at aa7c2eb in a separate checkout and run `dotnet run -c Release --project experiments/Environmental.Features -- artifacts/ef2e/raw screen`. Current screen mode includes the common wall condition. Keep the historical failure as screen.csv.

* Scenario links existing controls directly and supplies deterministic inputs. Sections owns the independent approximations. Observation snapshots never retain mutable solver buffers. Patch is restricted to the original receiving room. Study accumulates decisions and physical ledgers. An invalid state fails the worker. The cadence sweep records stopped cases separately.
* Run executes base and local phases serially. Each has an independent diagnostic process or processes, three ordinary timing processes and one confirmation process with tiering and PGO disabled. Use -Stage base or -Stage local to split the two phases. Report requires both. The patch has its own timing files. Numerical correctness is checked independently of timing. The verifier deliberately flags changed historical outcomes, including improvements that would require a new interpretation.
* quality.csv is the full 10 Hz score, exchange.csv has integrated signed components, trace.csv and slices.csv are display samples. local/ repeats the original pair with the patch. Zero time means no crossing in that trace. NA means unavailable. Model Tuned in the liner denotes the original HeatRoom solver. The primary peak is the largest speed among the 16 probes. Positive counts use the reference decision. Local T is excess over ambient. C is tracer units per cubic metre.
* cost.csv covers advancement of the original 180 s replay. active counts ticks from heater activation, including cooldown. All slots are processed every tick. links counts sectional transfer calls. demand.csv covers the separate 40–50 s active interval. Features count spatial field evaluations including virtual corners and table builds. Times are elapsed microseconds. worker0–2 are independent defaults, worker3 is the confirmation. Summary columns are marginal medians. Do not sum them. Working arrays are included in payload. Allocation deltas use the current managed thread.
* queries.csv is a single process access diagnostic. Native reads published entries directly. Cached here constructs a virtual view. Its actual reuse policy runs in the demand worker. The batch diagnostic fills all 2,048 slots on each pass. Sparse and knots measure reconstruction accuracy separately. Transition errors compare against uninterrupted advancement. A zero settling time means the sustained criterion was never achieved.
* No external data, runtime integration or changes to linked projects are needed. This standalone research executable is outside the production solution.
