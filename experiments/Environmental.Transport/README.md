# Environmental.Transport · ED.1B.3

[Plan](../../docs/ED.1B.3-plan.md) · [Interpretation](../../docs/ED.1B.3.md) · [Performance](../../docs/ED.1B.3-performance.md) · [Offline replay](../../docs/evidence/ed.1b.3/transport.html)

Experimental scalar CPU section. Use Windows x64, PowerShell, .NET SDK 11, Git, tar and Edge. Run from the repository root. Keep the timing workers separate from other substantial jobs. No third-party runtime dependencies. For a quick check of the retained tables alone run

~~~powershell
powershell -NoProfile -ExecutionPolicy Bypass -File experiments/Environmental.Transport/Audit.ps1 -OutDir docs/evidence/ed.1b.3
~~~

## Reproduce in fresh output

The historical experiment is a frozen tree export at 85f03d4. Control.ps1 checks tracked files against that revision, runs the original control from the export and builds Transport with the independent History assembly compiled against those exported files. The historical script checks the older VerticalMomentum source hashes including LF endings. Current operations still come from this checkout. A bare build defaults to separately compiling the tracked Mixing sources for History. Use the explicit control command below for the frozen comparison. No extra checkout is used.

~~~powershell
$ErrorActionPreference='Stop'
$lab='experiments/Environmental.Transport'
$out='artifacts/ed13-'+[guid]::NewGuid().ToString('N')
$env:DOTNET_GCHeapHardLimit='80000000'
$dll="$lab/bin/Release/net11.0/Transport.dll"
New-Item -ItemType Directory $out | Out-Null
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Control.ps1" -Prepare -OutDir $out > "$out/control.txt"
if($LASTEXITCODE){throw 'control'}
Get-Content "$out/control.txt" | Where-Object {$_ -notmatch ':[\\/]|^ *Determining|^ *All projects|^ *Restored|^ *$'} | ForEach-Object {$_.TrimEnd()} | Set-Content "$out/after.txt" -Encoding ascii
Copy-Item docs/evidence/ed.1b.3/before.txt $out
dotnet $dll test $out
if($LASTEXITCODE){throw 'manufactured'}
dotnet $dll run $out
if($LASTEXITCODE){throw 'campaign'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Timing.ps1" -OutDir "$out/timing"
if($LASTEXITCODE){throw 'timing'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Analyze.ps1" -OutDir $out
if($LASTEXITCODE){throw 'analysis'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Audit.ps1" -OutDir $out
if($LASTEXITCODE){throw 'audit'}
dotnet $dll pack $out
if($LASTEXITCODE){throw 'pack'}
powershell -NoProfile -ExecutionPolicy Bypass -File "$lab/Verify.ps1" -Replay "$out/transport.html"
if($LASTEXITCODE){throw 'offline replay'}
~~~

The pre-candidate capture at 4a180e7 used the same control entry point before any transport hooks, with current Slice and Mixing unchanged. For independent regeneration export that revision via git archive into scratch, build its Transport project there and run its DLL with control and a fresh output directory from this repository root. Keep the historical evidence paths available. The before and after logs omit machine-specific build paths. Numerical lines are compared exactly. Build output may differ by SDK and language. Historical parity compares bit patterns in memory, not rounded display strings.

## Map of the measurements

* IDs start with O ordinary, S stable, N neutral, Tall neutral under the high lid or Sea coastal. Mesh levels 0–3 are 750 × 300 through 93.75 × 37.5 m. T0 donor, T1 limited reference and T2 limited scalar. M0 none, M1 thermal, M2 momentum, M3 both. K suffix changes the active coefficient. B suffix denotes hydrostatic, otherwise C. X and Z halve one pitch. Dt halves the cap. Half and Quarter translate the source by that fraction of a base cell. Width-only Wide heats the whole new land side, Fixed preserves the original footprint. See Campaign.cs for exact cases.
* [archive.csv](../../docs/evidence/ed.1b.3/archive.csv) reads the extended M0 ledger and mixed ledgers. [manufactured.csv](../../docs/evidence/ed.1b.3/manufactured.csv) records prescribed controls. State errors are cell means, RMS and absolute maximum over valid support. Extrema cover all steps. Mass error is the signed difference in scalar sums. Multiply by cell area for integrated error. Moments weight absolute scalar. Centroid drift is distance from start, variance change is radial second central moment change. Effective K uses the separated moving columns. The plane budget is signed scalar × m² with the heat factor divided out. Steps include the solenoidal audit. Timings are descriptive. The initial support failure is retained separately.
* [results.csv](../../docs/evidence/ed.1b.3/results.csv) has the accepted-step maximum and width there. [tracks.csv](../../docs/evidence/ed.1b.3/tracks.csv) has 300 s samples, signed extrema, mean-free pressure range in Pa, inventories, velocities and initial-origin observations. Velocities in m/s. Temperature anomalies in K. Positions in m. Tag inventories in m² for 1 m span. Top residence is integrated fraction in the upper 300 m in s. Negative times denote no crossing. Zero pre/post when a phase is absent is a sentinel. ReturnU measures positive U above 300 m at the right pulse edge. For coast use the regional table.
* [planes.csv](../../docs/evidence/ed.1b.3/planes.csv) carries cumulative rise, sink and net m², instantaneous q/down m²/s, cumulative signed heat J/m, intervalW over the last 300 s in W/m, and independently measured changes in inventories. Initial intervalW=0 is a placeholder. bg and anomaly are donor terms on the evolving state, correction is the signed accepted addition. W50/W90 are central transport spans. Empty crossings are unavailable. [regions.csv](../../docs/evidence/ed.1b.3/regions.csv) uses land-positive local x, low and upper horizontal averages, low convergence in 1/s, gradient in K/m and W distribution on open faces. Runs count contiguous W>0.01 m/s at 600 m, widths delimited by vertical bars.
* [ledgers.jsonl](../../docs/evidence/ed.1b.3/ledgers.jsonl) preserves exact settings, impulse, energy, gross exchanges, solver errors, limiter events and traced cost. External and Work are per horizontal area. Plane and correction energies are per metre span. Logical storage counts numerical arrays. [restricted.csv](../../docs/evidence/ed.1b.3/restricted.csv) averages anomalies onto 32 × 6 common cells at 1800 s. [observables.csv](../../docs/evidence/ed.1b.3/observables.csv) and [transitions.csv](../../docs/evidence/ed.1b.3/transitions.csv) are derived. Changes are unsigned percentages over the coarser or reference case except stateL1K, an absolute K discrepancy. Missing entries include inadequate denominators. Screen weak or changing modes separately.
* The HTML embeds the selected frames from frames.tmp as gzip Float32 arrays in x-major order, then z, in the order anomaly, U, W, pressure, tag. Recording reconstructs no missing times. Open the saved HTML locally in a recent browser with DecompressionStream. The browser check starts an isolated offline headless Edge instance. Choose an unused port with -Port if needed.
