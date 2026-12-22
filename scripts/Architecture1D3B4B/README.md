# 3B.4B experimental replay

Use PowerShell from the repository root, SDK 11.0.101. Use a fresh ignored artifacts/b4b directory. Run Prepare.ps1 -ScreenOnly first. [Plan](../../docs/Architecture-Review.1D.3B.4B-plan.md).

Screen disposition before integration. All 17 layouts and 4,096 generations agreed. Six handles the common shared faces with 80 writer bytes. Keep sparse unordered counts for the tower (one coordinate visited against 4,096 rows) despite ~707 KB incremental heap for the diagonal. Carry a simple direct scan. Leave immutable ordered maps as a prototype (1,272 allocated bytes for one sheet deletion, 588,672 per 256 steady motion steps, ~48 KB additional live for 32 successive additions, vs 2,560 bytes of inline count copies). Single-shot ordered timings include cold paths. No timing elimination from them. Leave directory approaches at screening. Hash grouping still risks a 4,095-row local rebuild on collision without supports. Even two-level combination reads 128 summaries at 4,096 leaves, with 327,704 bytes of leaf support backing before intermediate summaries. These are structural counts computed from affected groups, full verification scans excluded. Revisit if high-cardinality streaming defeats both alternatives. Heap deltas are indicative.

## Reproduction

[Report](../../docs/Architecture-Review.1D.3B.4B.md) · [Data](../../docs/evidence/architecture.1d.3b.4b). Use the committed scripts and full Git history. The kernel and earlier lab code come from 061d091 and the [4A generator](../Architecture1D3B4A/Generate.ps1). Prepare checks the generated kernel manifest against the 4A evidence. No supported project references this lab. Run from a clean main checkout. Use separate PowerShell invocations to confine the environment overrides. Stop on any nonzero command exit. Keep other builds and timing jobs idle.

```powershell
$s='scripts/Architecture1D3B4B'
$b='artifacts/b4b'
$d='docs/evidence/architecture.1d.3b.4b'
$rev='061d091'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Snapshot.ps1 -Revision $rev -Output "$b/post" -Full
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Qualify.ps1 -Root $b -Lane post
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Distribution.ps1 -Revision $rev -Output "$b/post/spatial" -Baseline "$b/post/dll" > "$b/spatial.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B2/Distribution.ps1 -Revision $rev -Output "$b/post/numbers" > "$b/numbers.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Test-Archive.ps1 -Output "$b/faults" > "$b/faults.log"
$lib=(Resolve-Path "$b/post/dll").Path
dotnet run -c Release --project scripts/Architecture1D3B1/Structure "-p:Library=$lib" -- "$b/prior"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Prepare.ps1" -ScreenOnly
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Prepare.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Verify.ps1" *> "$b/verify.log"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1" -Check
foreach($f in 'freeze.txt','check.plan'){
    if(Compare-Object (Get-Content "$b/$f") (Get-Content "$d/$f") -SyncWindow 0){throw $f}
}
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Inspect.ps1" *> "$b/inspection.log"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Pressure.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Replay.ps1"
dotnet run --file "$s/Reduce.cs" -c Release -- "$b"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Package.ps1" -Output "$b/repacked"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Explorer.ps1" -Root "$b/repacked"
```

Run Validate.ps1 against the published evidence from the repository root to verify ordering, checksums, structural assertions, the five pressure probes and reductions. Open index.html locally. Append `?check` and inspect the root element for `data-checked="passed"` to exercise every layout, step, projection, alternative and workload choice. The generator verifies equivalent edit and envelope data before embedding it. For offline analysis alone, unpack raw.zip to a fresh directory. Copy the nine implementation folders into a capture subfolder there and pass that fresh directory to Reduce.cs. Compare the regenerated summary and tails files against the published ones.

## Reading the files

* freeze.txt lists generated inputs and the runner. Generate.ps1 modifies only the writer for maintenance, wraps the original proof driver, and renames the 4A workload class for reuse. Original Direct, Clip and Coarse logic comes from the selected directory. Separate FAULT builds inject after a removal and before committing writer state. Extra timers, lifetime checks and matched shapes are separate diagnostic builds. Analysis and visualization scripts may be retired with the lab.
* check.plan names every measured slot. In a, b, c and pinned CSVs, round −1 warms each delegate. One case identifies group, operation, nominal population, extra queries per edit and travel. Direct in the id column overrides Clip for the same workload. Units × calls gives operations, sum equals checksum × calls. ns and bytes are per unit. g0–g2 are window totals. paired.csv gives individual worker results. Percentages use paired ratios and absolute changes use paired differences. Within-worker spread is range divided by median. See Schedule.cs and Work.cs for exact cases. For tower, basement and outlier add one root to nominal population. Settlements starts at twice nominal. Ticks include all publications for one move.
* edits.csv records independent face checks, transfers, coordinates and directory work. partitionsScanned gives logical bin count on nonempty rescan, including absent segmented ranges. Unaffected rows exclude final additions. matched.csv uses signed 3B.1 shapes with six presence actions, checking the same geometry across directory layouts. extent.csv varies declared extent, translation and remote population. frames.jsonl drives the viewer. Next/lazy.csv records complete proof category, stop, gap and candidate X. Next/phases.csv splits original intervals in ns, operation 0 removes and 1 restores. No subtraction of timer overhead.
* scale.csv records build, sweep, one removal and retirement. workingSetPeak is cumulative process high water. life.csv deduplicates immutable arrays with the 4A ledger. Use pressure.csv for live deltas and release, relative to an empty writer with input and ring already allocated. buildPeakSample is a sample before collection including temporary garbage. Raw idleHeapDelta and life release readings are confounded by managed local lifetimes. Repeated timing excludes forced collections. GC totals in the tails table repeat across metrics. Tails use nearest ranks for p95 and p99.
