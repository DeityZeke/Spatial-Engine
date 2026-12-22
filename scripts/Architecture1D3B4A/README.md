# 3B.4A · Reproducing the directory study

[Decision and results](../../docs/Architecture-Review.1D.3B.4A.md) · [Preregistration](../../docs/Architecture-Review.1D.3B.4A-plan.md) · [Inspector](../../docs/evidence/architecture.1d.3b.4a/index.html)

Use a clean checkout with fb6f075 in history, Windows PowerShell, SDK 11.0.101 and fresh ignored output. No new runtime, game or root solution reference. Inspect and reduce the existing data without retiming first.

```powershell
$s = 'scripts/Architecture1D3B4A'
$b = 'artifacts/b4a'
$d = 'docs/evidence/architecture.1d.3b.4a'
Expand-Archive "$d/raw.zip" "$b/review"
dotnet run --file "$s/Reduce.cs" -c Release -- "$b/review"
Compare-Object (Get-Content "$d/summary.csv") (Get-Content "$b/review/summary.csv") -SyncWindow 0
```

Open index.html locally. Run Explorer.ps1 to regenerate from the portable ZIP and summary. With ?check the page exercises all 78 recorded states across all three directories and verifies ledger sums and timings. The root (0,0,0) has hash zero. The replay bins are grouped by consecutive routing indices. Under a cleared leaf, a marker distinguishes removal even when no records survive.

## Controlled replay

On an idle host with more than 7 GiB available and time for the signed proof suite, run the steps below from the repository root. Keep execution sequential. Stop on any nonzero child status, changed hashes or disagreement. Avoid overlapping the measurement worker with game sessions, builds and other profiling. Use a fresh destination if preserving a previous run. Screen inputs were committed at f9e1fd4. Final timing inputs were committed at 8082854. Later script changes accommodate fresh process generation, diagnostics and packaging. The measured kernel bytes are [pinned](../../docs/evidence/architecture.1d.3b.4a/input.txt).

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Build.ps1"
$env:DOTNET_GCHeapHardLimit='100000000'
dotnet "$b/Screen/bin/Release/net11.0/Screen.dll" "$b/screen.csv"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Build.ps1" -Final -Root "$b/final" > "$b/final.log"
Compare-Object (Get-Content "$d/input.txt") @(Get-Content "$b/final.log" | Where-Object {$_ -match '^src/|^(Next|S64|S256) .*\.cs '})
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1" -ProofOnly
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Run.ps1"
dotnet run --file "$s/Reduce.cs" -c Release -- "$b/data"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Inspect.ps1" -Output "$b/capture"
```

Build.ps1 copies the actual kernel via Git archive. Generate.ps1 requires each transformation target exactly once. The test and tunnel projects reference the standalone libraries. The workload executable in each output binds directly to the corresponding identical kernel source. The runner loads delegates once per case and invokes whole blocks. No runtime dispatch based on directory type inside hot operations. Keep the generated trees out of source control. Screen.cs includes physical splice controls, explicit collapse and collision paths. Reorganization.cs records exceptional insertions and deletions independently. Audit.cs checks current and historical spatial truth. Measure.cs checks effective writes, array identity, large populations, hold and release, and tails. Phases.cs runs against separate marked baseline source. An initial missing import prevented this diagnostic build before collection. The correction did not affect any worker. An adjustment to apply the complete-workload guard to the standalone voxel case left summary.csv byte identical.

### Compatibility gates and optional repackaging

Use the same pinned revision for the original 3B.1 structural fixtures and isolated consumers. The full selection needs the established Godot .NET setup. These operations were separate from candidate timing.

```powershell
$rev='fb6f075'
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Snapshot.ps1 -Revision $rev -Output "$b/post" -Full
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Qualify.ps1 -Root $b -Lane post
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B1/Distribution.ps1 -Revision $rev -Output "$b/post/spatial" -Baseline "$b/post/dll" > "$b/spatial.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B2/Distribution.ps1 -Revision $rev -Output "$b/post/numbers" > "$b/numbers.log"
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B3/Test-Archive.ps1 -Output "$b/faults" > "$b/faults.log"
$lib=(Resolve-Path "$b/post/dll").Path
dotnet run -c Release --project scripts/Architecture1D3B1/Structure "-p:Library=$lib" -- "$b/prior"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Package.ps1" -Output "$b/repacked"
powershell -NoProfile -ExecutionPolicy Bypass -File "$s/Explorer.ps1" -Root "$b/repacked"
```

### Raw data conventions

* a, b, c and pinned CSV files record round −1 warmups followed by actual slots. The common a.plan is retained once after hash comparison. Operations equal units × calls. Time is ns per operation and bytes are thread allocation per operation. The checksum covers one block. Every measured sum must equal checksum × calls. GC counts are differences over each window. See workers.csv for per-process estimates and first/last variation.
* Each slash-separated case names operation, population, layout, demand, batch, retained slots, access order and travel mode. Zero batch selects the probe or full construction path. The extent parameter is a domain half-width. The tunnel uses its own scene. Edit and probe paths are in Work.cs.
* Per-implementation shapes.csv captures one diagnostic build per geometry and operation sequence. Histograms, backing and size describe the initial state. Target and rows refer to the specific edited leaf after each action. edits.csv tracks a separate cumulative replay. Changes group counts include a deletion marker. Shared bytes there refer to one adjacent generation. held.csv deduplicates arrays and records repeated visits separately. Use unique and extra for memory. pressure.csv uses forced collections outside timed work. The GC differences in tails.csv and the corresponding totals in the published percentile file cover the whole sampling loop, never sum them across metrics.
* Raw observations are machine-specific. SDK-generated and untracked outputs under artifacts are disposable. The supported implementation, original controls and archived evidence have separate lifetimes.
