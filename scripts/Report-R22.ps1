[CmdletBinding()]
param([string] $Workers='artifacts/r2.2-shelter-workers.json', [string] $Crossover='artifacts/r2.2-crossover-workers.json', [string] $Controls='artifacts/r2.2-controls',
    [string] $Integration='artifacts/r2.2-integration/independent-shelter.json', [string] $Output='docs/evidence/r2.2')
$ErrorActionPreference='Stop'
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$frozen=Join-Path $Controls 'frozen-public.json'
$resident=Join-Path $Controls 'frozen-resident.json'
$raw=Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$lowDemand=Get-Content -LiteralPath $Crossover -Raw | ConvertFrom-Json
$baseline=Get-Content -LiteralPath $frozen -Raw | ConvertFrom-Json
if (@(@($raw.Workers) + @($lowDemand.Workers) + @($baseline.Workers) | Where-Object Status -ne Passed).Count) { throw 'Incomplete R2.2 workers.' }

$report="$PSScriptRoot/Report-R17H.ps1"
& $report -Workers $Workers -OutputDirectory $out
$crossoverOut=Join-Path $out 'crossover'
& $report -Workers $Crossover -OutputDirectory $crossoverOut
$protected=Join-Path $out 'frozen'
& $report -Workers $frozen -OutputDirectory $protected -Frozen $resident -FrozenLabel R21 -CurrentLabel R22

function Median($values) {
    $sorted=@($values | Where-Object { $null -ne $_ } | Sort-Object)
    if (!$sorted.Count) { return }
    $middle=[int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    ($sorted[$middle - 1] + $sorted[$middle]) / 2
}
function Write-Table($rows,$path) {
    if (!@($rows).Count) { throw "No rows for $path." }
    [IO.File]::WriteAllText($path, ((($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10) + [char]10))
}
$detail=@(foreach($worker in @($raw.Workers) + @($lowDemand.Workers)) {
    foreach($c in $worker.Data.Cases) {
        $w=$c.Work; $m=$c.Memory
        [pscustomobject][ordered]@{ Job=$c.Job; Case=$c.Case; Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size
            Suite=$worker.Suite; Mode=$worker.RuntimeMode; Run=$worker.Run; MedianNs=(Median $c.NsPerOp)
            MinWindowNs=($c.NsPerOp | Measure-Object -Minimum).Minimum; MaxWindowNs=($c.NsPerOp | Measure-Object -Maximum).Maximum
            AllocBytes=(Median $c.AllocatedBytesPerOp); CpuMs=(Median $c.CpuMs); ColdNs=(Median $w.ColdNs); ColdAlloc=(Median $w.ColdAllocatedBytes)
            BindNs=(Median $w.BindNsPerStep); PublishNs=(Median $w.PublishNsPerStep); Publications=$w.Publications
            Steps=$w.Steps; WindSamples=$w.WindSamples; Rays=$w.RayQueries; Hits=$w.Hits; Unresolved=$w.Unresolved
            Misses=$w.Misses; Fallbacks=$w.Fallbacks; Invalidated=$w.Invalidated; Prepared=$w.Prepared
            Obstacles=$w.Obstacles; Closest=$w.Closest; KnownMisses=$w.KnownMisses; Unique=$w.UniqueTotal; UniqueSum=$w.UniquePerStepSum
            WindTimeAge=$w.WindTimeAgeMeanSeconds; VelocityRms=$w.VelocityRms; VelocityMax=$w.VelocityMax; AttenuationError=$w.MeanAttenuationError
            TrajectoryRms=$w.TrajectoryRms; TrajectoryMax=$w.TrajectoryMax; FalseSheltered=$w.FalseSheltered; FalseClear=$w.FalseClear
            UnresolvedCompared=$w.UnresolvedCompared; Backing=$m.StructuralBytes; LayerAllocation=$m.BufferAllocation; SourcePayload=$m.SourcePayload
            ParticleBytes=$m.Particles; RetainedPublications=$m.RetainedPublications; PeakWorkerBytes=$worker.Data.PeakWorkingSet
            WriterNs=(Median $w.WriterNs); ReaderCount=$w.Readers; Checksum=$c.Checksum }
    }
})
Write-Table $detail (Join-Path $out 'work-and-memory.csv')
$bench=@(Import-Csv (Join-Path $out 'summary.csv')) + @(Import-Csv (Join-Path $crossoverOut 'summary.csv'))
$canonical=@($bench | Where-Object Suite -eq Application)
$pairs=@(foreach ($r in $canonical | Where-Object { $_.Job -eq 'S02' -and $_.Profile -match '^(lazy|dense|geometry|final)-' }) {
    $control=if ($r.Profile -like 'geometry-*') { 'linear' } else { 'direct' }
    $comparisons=@($canonical | Where-Object { $_.Case -eq $r.Case -and $_.Size -eq $r.Size -and $_.Scene -eq $r.Scene -and
        $_.Profile -eq ($r.Profile -replace '^[^-]+-',"$control-") })
    if (!$comparisons.Count) { continue }
    if ($comparisons.Count -ne 1 -or $comparisons[0].Checksum -ne $r.Checksum) { throw "Unmatched exact shelter replay $($r.Profile)/$($r.Size)." }
    $d=$comparisons[0]
    $rows=@($detail | Where-Object { $_.Scene -eq $r.Scene -and $_.Size -eq $r.Size -and $_.Profile -eq $r.Profile -and $_.Suite -eq 'Application' })
    [pscustomobject][ordered]@{ Scene=$r.Scene; Size=$r.Size; Profile=$r.Profile; ExactControl=$d.Profile
        CompleteNs=$r.Ns; DirectNs=$d.Ns; ColdNs=(Median $rows.ColdNs); BindNs=(Median $rows.BindNs)
        PublishNs=(Median $rows.PublishNs); AllocBytes=$r.AllocatedBytes; ColdAlloc=(Median $rows.ColdAlloc)
        Backing=$rows[0].Backing; Unique=$rows[0].Unique; Prepared=$rows[0].Prepared; WindSamples=$rows[0].WindSamples
        Rays=$rows[0].Rays; Hits=$rows[0].Hits; Fallbacks=$rows[0].Fallbacks; Invalidated=$rows[0].Invalidated; Unresolved=$rows[0].Unresolved
        MinWorkerNs=$r.MinWorkerNs; MaxWorkerNs=$r.MaxWorkerNs; Checksum=$r.Checksum }
})
Write-Table $pairs (Join-Path $out 'exact-particle-pairs.csv')
Write-Table @($detail | Where-Object { $_.Profile -like 'held-*' }) (Join-Path $out 'temporal-fidelity.csv')
Write-Table @($detail | Where-Object Job -eq 'S04') (Join-Path $out 'spatial-fidelity.csv')
$frozenRows=Import-Csv (Join-Path $protected 'summary.csv')
$frozenPairs=@(foreach ($r in $frozenRows | Where-Object Profile -notlike 'frozen-*') {
    $match=@($frozenRows | Where-Object { $_.Track -eq $r.Track -and $_.Scene -eq $r.Scene -and $_.Size -eq $r.Size -and
        $_.Case -eq $r.Case -and $_.Profile -eq ('frozen-' + $r.Profile) })
    if ($match.Count -ne 1 -or $match[0].Checksum -ne $r.Checksum) { throw "Unmatched frozen shelter control $($r.Profile)/$($r.Case)." }
    $d=$match[0]
    [pscustomobject][ordered]@{ Track=$r.Track; Scene=$r.Scene; Size=$r.Size; Case=$r.Case; Profile=$r.Profile
        FrozenNs=$d.Ns; CurrentNs=$r.Ns; FrozenMin=$d.MinWorkerNs; FrozenMax=$d.MaxWorkerNs
        CurrentMin=$r.MinWorkerNs; CurrentMax=$r.MaxWorkerNs; Checksum=$r.Checksum }
})
Write-Table $frozenPairs (Join-Path $protected 'proof-matched.csv')
Copy-Item -LiteralPath $Integration -Destination $out -Force
$totals=[ordered]@{ PrimaryWorkers=$raw.Workers.Count; CanonicalWorkers=@($raw.Workers | Where-Object Suite -eq Application).Count
    RuntimeWorkers=@($raw.Workers | Where-Object Suite -eq Runtime).Count; ProofKeys=$raw.DistinctProofs
    CrossoverWorkers=$lowDemand.Workers.Count; CrossoverProofKeys=$lowDemand.DistinctProofs
    ExactParticlePairs=$pairs.Count; FrozenWorkers=$baseline.Workers.Count; FrozenPairs=$frozenPairs.Count }
[IO.File]::WriteAllText((Join-Path $out 'totals.json'), (($totals | ConvertTo-Json) + [char]10))
[pscustomobject]$totals
