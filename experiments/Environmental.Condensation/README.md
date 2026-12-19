# Environmental.Foundation.2H

Standalone .NET 11 experiment. [Plan](../../docs/EF.2H-plan.md) · [Decision](../../docs/EF.2H.md) · [Offline comparison](../../docs/evidence/ef.2h/visual.html).

From the repository root in PowerShell, check each exit status before continuing.

```powershell
$lab = 'experiments/Environmental.Condensation'
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Evidence docs/evidence/ef.2h
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Run.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Report.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1"
dotnet build SpatialLab.slnx -c Release
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 -Output artifacts/ef2h/ordinary
```

The default output is artifacts/ef2h/replay. To preserve a run use a new -Root for Run and Report, then the same -Evidence for Verify. Run workers serially on an idle machine. The runner builds separately from the solution, launches deterministic pipe and room checks and runs four timing processes with a five minute watchdog each. Leave COMPlus overrides unset. Open visual.html locally. The archived calibration/ directory preserves the superseded timing pass only.

* Checkpoint.cs owns the codecs and process limits. Pipes.cs links the EF.2G Column. moments.csv describes initial 1 L cells, with zero-based indices and moments about cell centres. pipe.csv gives initial encoded payload, original ring capacity in bytes and whole replay diagnostics. front and onePct use bin starts, including stopped time. initial and peak are discharge fractions. delivered, retained, deliveryL1 and maxBalance use litres of marker. outlets.csv gives active one-second bins for selected forms. Stored is post-step. Pause skips an hour after 40 active bins. Return reverses then. Cycles restarts every 7 s including time zero.
* Rooms.cs links the original Tuned solver. room.csv uses 0.1 s ticks, space-time maxima for temperature rise (K), concentration (units/m³) and face speed (m/s), integrated absolute net flux differences for heat (J) and smoke (units), and reference gross smoke throughput. A missing arrival is −1 in both experiments. Wrong counts disagreeing decisions including the post-restart sample on repeated transitions. trace.csv samples every second immediately before any additional restart. Layout lists the form for A and B in turn for temperature, smoke, pressure and each velocity component. Bytes exclude tags, object headers and work arrays. Peak bytes count the largest single checkpoint.
* Timing.cs records wall time, thread allocations per operation, per-batch GC counts and mean checksum. Each runtime.csv retains first call (−1), secondary calibration and short attempts (−2), then three qualifying batches (0–2). Initial doubling until 20 ms is warmup only. Pinned disables tiering and PGO, with no affinity change. timing.csv gives individual worker medians, their ordinary median and spread and median ordinary allocation. Separate costs overlap the complete measurements. Never sum them.
* Verify.ps1 recomputes consumer gates, checks fixture discriminators, historic hash and timing intervals. Run the executable for all cell, exchange, alias, clock, closure and stability assertions. The deterministic data can be compared directly against this archive on the same build and host.
