# 3B.4C reproduction

[Plan](../../docs/Architecture-Review.1D.3B.4C-plan.md) · [Screen](../../docs/evidence/architecture.1d.3b.4c/screen.csv)

Pre-integration disposition. Replayed 3B.1 work.csv and layouts.csv from 8d61ad7. The sparse case copied 15 primary rows without a scan. Its 214,016 B Coarse increment matches the 4,861-slot dictionary allocation. The screen clones equivalent containers, verifies membership and held pages, and checks the net-zero dictionary shortcut. At 4,096 groups the sorted array allocates 98,328 B per removal, a replacement set 175,112 B, and the dictionary 214,016 B. The net shortcut saves the clone on balanced swaps but still needs one on supported removal. Keep flat sorting and that dictionary change as recoverable controls. Integrate full replacement sets to isolate ownership. Carry segmented keys and counts, since one leaves writer counts private and the other avoids duplicate counts. Carry masks for local clustering and a bounded upper stepper. A single concentrated leaf still copied 99,152 B for keys. Retain that adversary. Single-operation allocations include any cold setup. Page live sizes use object identity and aligned x64 backing.

## Run in the primary checkout

Windows PowerShell, SDK 11.0.101, full Git history. Use a fresh ignored output directory. Close other heavy workloads. Check each exit code and stop on error. Use the original scripts as committed. [Timing supplement](../../docs/Architecture-Review.1D.3B.4C-freeze.md) records the one pilot. Skip timing entirely to audit the [published evidence](../../docs/evidence/architecture.1d.3b.4c) using Validate.ps1. It replays reductions in a unique artifacts directory.

```powershell
$b='artifacts/b4c'
$s='scripts/Architecture1D3B4C'
$d='docs/evidence/architecture.1d.3b.4c'
$rev='8d61ad7'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Snapshot.ps1 -Revision $rev -Output "$b/post" -Full
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Qualify.ps1 -Root $b -Lane post
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Distribution.ps1 -Revision $rev -Output "$b/post/spatial" -Baseline "$b/post/dll" > "$b/spatial.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B2/Distribution.ps1 -Revision $rev -Output "$b/post/numbers" > "$b/numbers.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Test-Archive.ps1 -Output "$b/faults" > "$b/faults.log"
$lib=(Resolve-Path "$b/post/dll").Path
dotnet run -c Release --project scripts/Architecture1D3B1/Structure "-p:Library=$lib" -- "$b/prior"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Prepare.ps1" -Screen
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Prepare.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Build.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Verify.ps1" *> "$b/verify.log"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1" -Pilot
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1" -Check
foreach($f in 'freeze.txt','check.plan'){
    if(Compare-Object (Get-Content "$b/$f") (Get-Content "$d/$f") -SyncWindow 0){throw $f}
}
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Inspect.ps1" *> "$b/inspection.log"
dotnet run --file "$s/Reduce.cs" -c Release -- "$b"
dotnet run --file "$s/Events.cs" -c Release -- "$b"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Package.ps1" -Output "$b/repacked"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Explorer.ps1" -Root "$b/repacked"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Validate.ps1" -Root "$b/repacked"
```

The isolated full snapshot excludes old evidence. Prepare reads the pinned 4B input manifest through Git and compares Next and S64Six inputs rebuilt through the unchanged 4B generator. That generator checks 4A kernel hashes. Build imports the two assemblies' source inputs and changes only generated experimental copies. It exposes the predecessor proof entry point internally for reuse. There are no new project references in ordinary clients. Canonical binaries are rebuilt from the published source hashes. Generated projects are disposable.

* Cases.cs defines group/operation/population or distance/extra demand. Numbers after rays, width and skip operations are lengths in original groups. Batch demand denotes pairs or roots. Direct and Clip select S64Six without the Coarse dictionary. W values, Parent and Logical use the same separate Policy assembly. Original spatial workload shapes come from pinned 3B.1 and 4A/B. Workload.cs reuses prior retirement, tunnel, following-ray and moving-window code. A streaming unit is a complete tick even with several publications.
* Four process CSVs keep rounds −1 and −2 for warmups. Duration is ms, ns and current-thread allocated bytes are per unit. Checksum covers one invocation of the indicated units. Multiply calls by units for work and by checksum for the sum. *.prime logs each assembly, preparatory case, calls, sum and duration. The runner specializes 4B's balanced rotations and reversals. check.plan is the common measured order. Reduction produces paired.csv per worker and summary.csv for every ordered comparison in case list order. Percentages use median paired slot ratios. Spread is the range divided by the median.
* Audit builds alone use Marks.ps1. All times in capture are ns. phases.csv includes exclusive timer marks for staging, change discovery, merge, delta aggregation, count decisions, summary replacement, envelope and cleanup, release through first read. Content, replacement and packed shapes deliberately exercise distinct P and D. Scratch includes managed aggregate and change buffers in the marked interval. Stack space is excluded. events.csv records single publications and full streaming ticks. Counts use actual final occupancy. K is effective changes, P presence transitions, T affected groups, D final flips. visible includes staging through first read. Aggregated tails repeat subsets of the same samples. No summation across subsets. The first slot of a new region may allocate while another reuses capacity.
* scale.csv reports current backing and sampled managed storage with source points allocated first. peakProcessB is process high water. life.csv deduplicates arrays and summaries by reference and reports additional live memory after collection relative to the empty writer, ring and source array. Primary includes payload. Duplicate fields count revisits, excluded from unions. Writer private bytes include the extra field. Tables estimate 80 B dictionary and 64 B set headers plus 24 B per backing array, 8-byte alignment, 4-byte bucket and 40/32-byte entry capacities. Page objects are modeled at 32 B plus arrays. No allocation claim follows from these estimates alone.
* rays.csv separates total geometrically intersected groups in the clipped span from actual visits before termination. Distances use unit grid cells. Charged includes logical group and root/cell work, plus physical parents only for Parent. Logical bypasses empty parent spans for unlimited demand. For finite budgets it steps child intervals even inside empty parents. widths.csv combines per-width construction and 256 point removals/restorations with a 32-view ring. extent.csv fixes the local probe while varying remote content. Frames reconstruct signed group membership from fixed physical cells and record actual stepper visits and outcomes.
* Open index.html locally. With `?check`, inspect the document element for `data-checked="passed"` after all scene and comparison controls have been exercised. No network or server is required.
