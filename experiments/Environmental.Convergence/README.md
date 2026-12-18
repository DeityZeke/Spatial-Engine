# Environmental.Foundation.2B

[Plan](../../docs/EF.2B-plan.md) · [Findings](../../docs/EF.2B.md) · [Open the interactive replay locally](../../docs/evidence/ef.2b/visual.html)

Use Windows PowerShell and the repository SDK from the root.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Convergence/Run.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Convergence/Report.ps1
```

Run produces fresh worker evidence, executes diagnostics separately and calls Verify. Default output artifacts/ef2b/replay. Pass Run a fresh `-Output` and Report matching `-Evidence` for other locations. Open the generated visual.html. View.html needs data injection. To check archived records run Verify.ps1 with `-Evidence docs/evidence/ef.2b`. For report regeneration use Report on a scratch copy of the evidence folder.

For the numerical checks alone run `dotnet run -c Release --project experiments/Environmental.Convergence -- artifacts/ef2b/check check`. The solver has no schedule input. Only after execution does Verify read archived EF.2A aggregate counts. The historical EF.1 class is invoked only in diagnostics. Existing references are linked unchanged. The suite is isolated from production projects.

## Evidence dictionary

* [Schedules](Schedules.cs) declares the fixed stimuli. Index zero begins at 0 seconds. Each trace tick denotes the step's end in tenths of a second. Door digits give widths in units of 0.5 m in order from A to the east. For example 020 is the middle opening alone at full width. Exterior boundaries are sealed. The source room is B only in the reversal trace after the heater moves.
* [Solve](Solve.cs) groups red/black sweeps at open edges. Counts include one initial two-way exchange per open edge per step. tests counts global decisions after a whole sweep or pair. Trigger scans occur only in residual mode at grouped checkpoints. Pair pressure copy bytes count eight bytes per value written in each direction. Shift feedback is counted separately. Local decisions, task dispatch, network, stop reductions and scalar transfer are outside pressure copy bytes.
* [Program](Program.cs) produces results.csv for work and full-run maxima. cells counts relaxation visits to each cell once per sweep. shiftCells counts additional pressure offset updates. A sample is one aperture-adjacent cell residual evaluation. exactSweeps counts fully synchronized sweeps on open steps, excluding disconnected work. structural, recovery and triggers count steps. Their sum is the fallback count. The complete pressure calculation uses one mode on that step even if several edges change. A trigger takes effect immediately after the reported sweep within a step.
* [Audit](Audit.cs) compares the full trajectory at every step, checking paired faces, absolute inventory and room ledgers, velocity components, pressure gradients, local pressure residual consistency, scalar distributions, gross flow and environmental arrivals. Every edge ledger is oriented west to east. exchange.csv uses m³, J relative to ambient and passive tracer units. inventory.csv temperatures are K above 20 °C. Arrival or reversal tick zero means unreached. Hash comparisons cover interior cells in physical order. A different signature is allowed within the numerical screen. Divergence, convergence, conservation or stability failures throw.
* trace.csv has work, trigger status, first door signed upper flow and gross rates, first edge cumulative transfer, B inventory and step errors. impulse is the isolated velocity increment in m/s. peakResidual is an intermediate post-group residual and is zero when unsampled. div is final maximum absolute divergence in 1/s. The dashboard uses a subset of this file. It compares candidate and exact traces even where the curves visually coincide.
* Each worker's cost.csv is one run per schedule and policy. createUs and createB measure that instance's construction before disposable warmup. stepB is managed thread allocation across the full replay. Edit costs include the ordinary work on edited steps. Iteration timers and aggregate counters are included. Timing excludes setup, CSV, diagnostic reductions and file writing. Process CPU has coarser resolution than individual wall intervals. summary.csv reports medians across three default process summaries and one separate pinned confirmation. trade and speed are the preregistered coordination and local timing screens. No concurrency or networking is exercised.
