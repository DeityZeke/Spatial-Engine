# Longitudinal smoke check

Run from the repository root in Windows PowerShell on an idle machine. Use SDK 11.0.101 with Git history through the pre-consolidation, 2F and proposed revisions. The candidate is a committed revision, default HEAD. Uncommitted source changes are excluded.

```powershell
# Routine screen, one fresh process per version under the original benchmark settings
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Regression1/Regression.ps1
# Full comparison of a pinned repair
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Regression1/Regression.ps1 -Full -Revision aa931e1
# Regenerate all seven outputs from the archived data without new measurements
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Regression1/Regression.ps1 -Offline
```

The command creates a unique directory under artifacts, or pass -Output with a new path. Allow space for three Release builds. It restores H0 2f6fc2d, H2 2d2f7b1 and P separately. The fixed 2F 1B runner, geometry files, chamber and workshop are acquired from Git. The original room predates the module demonstration, so the unskipped workshop omits a later property initializer there. Keep the control revisions and inputs pinned during migration. Add any new API through a separate adapter with equivalent service, retaining the original path. Changes to the project dependency graph require reviewing the explicit project list in Run.ps1.

Proof.ps1 independently checks the actual assemblies over 120 ticks before any new timings. It hashes each record, requests, geometry samples, ledger, outlet and exterior data and scans ordered Full contacts on seven ticks. An unavailable sample has no valid payload. Proof compares its coverage before attempting to serialize the cell. A held observation spans ventilation, replacement and emitter edits. Timing results never gate these assertions.

Routine uses loaded C3, Fine, idle, ten-step advance, complete reset and publication, openings and fire with duplicates. On this machine the short workers took about 26 seconds each. Full adds the 1,024-second trajectory at both original and normal runtime settings, with the secondary cases after the default trajectory. Three separate processes per version and setting, reversed and rotated. Full includes one extra instrumented pass after all ordinary windows in the first default worker per version. The scripts print review warnings above 5% against either baseline. Treat any single worker as a screen. Check all three versions in summary.csv, the timing screens in pairs.csv, raw JSONL for each process and index.html for interactive filtering. CPU can include reset costs, waiting or compilation. Do not pool runtimes or compare absolute times across hosts. Preserve failed launches.

## Reproduce diagnostic lanes separately

Use a fresh output tree and evidence directory with Run.ps1. These commands are examples for a future authorized replication. They do not alter the maintained implementation.

```powershell
$run = @{Out='artifacts/smoke-study/trees';Evidence='artifacts/smoke-study/results'}
& ./scripts/Regression1/Run.ps1 @run -PrimaryOnly -Build 'H0,H1,T,H2,R1,R2,R3,R4,R6'
& ./scripts/Regression1/Run.ps1 @run -Jobs 'history-H0-accumulation-1,history-H1-accumulation-1,history-T-accumulation-1,history-H2-accumulation-1'
& ./scripts/Regression1/Run.ps1 @run -Jobs 'screen-R1-accumulation-1,screen-R2-accumulation-1,screen-R3-accumulation-1,screen-R4-accumulation-1,screen-R6-accumulation-1'
& ./scripts/Regression1/Run.ps1 @run -Jobs 'asm-H0-jit-1,asm-H2-jit-1,asm-R1-jit-1,asm-R4-jit-1,tier-H2-jit-1'
```

The [launch ledger](../../docs/evidence/regression.1/launches.csv) gives all remaining orders. Build H0, H2 and P without PrimaryOnly in a second directory for the expanded cases. To reproduce the original proposal use -Candidate 2d2f7b1 -Proposal R4, or build -Candidate aa931e1 directly. Each job name is category, revision label, workload, worker number. Jobs named screen-P are fresh confirmations included under history in the report. The retry label belongs to the default series. The failed logging attempt is retained in the original data. Use only successful cases for a new run. Historical and canonical hosts have separate hashes. Report.cs reads the ledger and compares checkpoints before emitting tables. The offline command compares regenerated files after normalizing line endings.
