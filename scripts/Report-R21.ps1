[CmdletBinding()]
param([string] $Workers='artifacts/r2.1-workers.json', [string] $Controls='artifacts/r2.1-controls',
    [string] $Integration='artifacts/r2.1-integration/independent-wind.json', [string] $Output='docs/evidence/r2.1')
$ErrorActionPreference='Stop'
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$frozenWind=Join-Path $Controls 'frozen-wind.json'
$frozenOccupancy=Join-Path $Controls 'frozen-occupancy.json'
$resident=Join-Path $Controls 'frozen-resident.json'
$raw=Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$old=Get-Content -LiteralPath $frozenWind -Raw | ConvertFrom-Json
$occupancy=Get-Content -LiteralPath $frozenOccupancy -Raw | ConvertFrom-Json
if (@(@($raw.Workers) + @($old.Workers) + @($occupancy.Workers) | Where-Object Status -ne Passed).Count) {
    throw 'Incomplete worker results.'
}
$report="$PSScriptRoot/Report-R17H.ps1"
& $report -Workers $Workers -OutputDirectory $out
$windDir=Join-Path $out 'frozen-wind'
$occupiedDir=Join-Path $out 'occupancy'
& $report -Workers $frozenWind -OutputDirectory $windDir
& $report -Workers $frozenOccupancy -OutputDirectory $occupiedDir -Frozen $resident -FrozenLabel R20 -CurrentLabel R21

function Median($values) {
    $sorted=@($values | Where-Object { $null -ne $_ } | Sort-Object)
    if (!$sorted.Count) { return }
    $middle=[int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    ($sorted[$middle - 1] + $sorted[$middle]) / 2
}
function Write-Table($list,$path) {
    $data=@($list)
    if (!$data.Count) { throw "Cannot write empty table $path." }
    $lines=$data | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText($path, (($lines -join [char]10) + [char]10))
}
function Frozen-Pairs($dir) {
    $rows=@(Import-Csv (Join-Path $dir 'summary.csv'))
    $pairs=@(foreach($r in $rows | Where-Object Profile -notlike 'frozen-*') {
        $b=@($rows | Where-Object { $_.Profile -eq ('frozen-' + $r.Profile) -and $_.Track -eq $r.Track -and
            $_.Scene -eq $r.Scene -and $_.Size -eq $r.Size -and $_.Case -eq $r.Case })
        if ($b.Count -ne 1 -or $b[0].Checksum -ne $r.Checksum) { throw "Unmatched frozen proof $($r.Profile)/$($r.Case)." }
        [pscustomobject][ordered]@{ Track=$r.Track; Scene=$r.Scene; Profile=$r.Profile; Size=$r.Size; Case=$r.Case
            FrozenNs=$b[0].Ns; CurrentNs=$r.Ns; FrozenMin=$b[0].MinWorkerNs; FrozenMax=$b[0].MaxWorkerNs
            CurrentMin=$r.MinWorkerNs; CurrentMax=$r.MaxWorkerNs; FrozenBytes=$b[0].AllocatedBytes
            CurrentBytes=$r.AllocatedBytes; Checksum=$r.Checksum }
    })
    Write-Table $pairs (Join-Path $dir 'proof-matched.csv')
    $pairs.Count
}
$windPairs=Frozen-Pairs $windDir
$occupiedPairs=Frozen-Pairs $occupiedDir
$base=Import-Csv (Join-Path $out 'summary.csv')
$complete=@($base | Where-Object { $_.Case -like 'exact-complete-step-*' -and $_.Suite -eq 'Application' })
$observations=@(foreach ($worker in $raw.Workers) {
    foreach ($c in $worker.Data.Cases) {
        $w=$c.Work
        $d=$w.Diagnostics
        $m=$c.Memory
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Case=$c.Case; Run=$worker.Run
            Suite=$worker.Suite; Mode=$worker.RuntimeMode; MedianNs=(Median $c.NsPerOp); MinWindowNs=($c.NsPerOp | Measure-Object -Minimum).Minimum
            MaxWindowNs=($c.NsPerOp | Measure-Object -Maximum).Maximum; AllocatedBytes=(Median $c.AllocatedBytesPerOp)
            BackingBytes=$m.StructuralBytes; SourceBytes=if ($m.RawSourcePayload) { $m.RawSourcePayload } else { $m.SourceBytes }
            BackingAllocation=if ($m.BufferCreationBytes) { $m.BufferCreationBytes } else { $m.CapacityAllocation }
            PreparedVelocityBytes=$m.VelocityBytes; ValidityBytes=$m.ValidityBytes; KeyBytes=$m.KeyBytes
            ParticleBytes=$m.ActiveParticleBytes; QuantizerBytes=$m.QuantizerBytes; PreparedCount=if ($d) { $d.PreparedCount } else { $w.PreparedCount }
            Unique=if ($d) { $d.UniqueSum } else { $w.Unique }; Samples=$d.Samples; Reuse=$d.Reuse
            Hits=if ($d) { $d.Hits } else { $w.Hits }; Misses=if ($d) { $d.Misses } else { $w.Misses }
            Fallbacks=if ($d) { $d.Fallbacks } else { $w.Fallbacks }; Probes=if ($d) { $d.Probes } else { $w.Probes }
            Collisions=if ($d) { $d.Collisions } else { $w.Collisions }; Refreshes=if ($d) { $d.Refreshes } else { $w.Refreshes -join '/' }
            SourceEvaluations=if ($d) { $d.SourceEvaluations } else { $w.SourceEvaluations }
            PreparationNs=$(if ($w.PreparationNs) { Median $w.PreparationNs })
            IntegrationNs=$(if ($w.IntegrationNs) { Median $w.IntegrationNs })
            ExplicitWarmSteps=$w.ExplicitWarmSteps; PeakWorkerBytes=$worker.Data.PeakWorkingSet; Proof=$c.Checksum }
    }
})
Write-Table $observations (Join-Path $out 'work-and-memory.csv')

$matched=@(foreach ($r in $complete | Where-Object Profile -notlike 'direct-*') {
    $d=@($complete | Where-Object { $_.Size -eq $r.Size -and $_.Scene -eq $r.Scene -and $_.Case -eq $r.Case -and
        $_.Profile -eq ('direct-' + ($r.Case -replace '^.*-','')) })
    if ($d.Count -ne 1 -or $d[0].Checksum -ne $r.Checksum) { throw "Unmatched exact replay $($r.Scene)/$($r.Profile)." }
    $cold=@($base | Where-Object { $_.Suite -eq 'Application' -and $_.Scene -eq $r.Scene -and $_.Size -eq $r.Size -and
        $_.Case -eq ($r.Case -replace 'complete','cold') -and $_.Profile -eq $r.Profile })[0]
    $t=@($observations | Where-Object { $_.Suite -eq 'Application' -and $_.Scene -eq $r.Scene -and $_.Case -eq $r.Case -and
        $_.Size -eq $r.Size -and $_.Profile -eq $r.Profile })
    [pscustomobject][ordered]@{ Scene=$r.Scene; Size=$r.Size; Depth=($r.Case -replace '^.*-',''); Profile=$r.Profile
        CompleteNs=$r.Ns; DirectNs=$d[0].Ns; ColdNs=$cold.Ns; ColdBytes=$cold.AllocatedBytes; WarmBytes=$r.AllocatedBytes
        WorkerMin=$r.MinWorkerNs; WorkerMax=$r.MaxWorkerNs; DirectMin=$d[0].MinWorkerNs; DirectMax=$d[0].MaxWorkerNs
        BackingBytes=$t[0].BackingBytes; SourceEvaluations=$t[0].SourceEvaluations; Samples=$t[0].Samples; Reuse=$t[0].Reuse
        Unique=$t[0].Unique; Hits=$t[0].Hits; Misses=$t[0].Misses; Fallbacks=$t[0].Fallbacks; Refreshes=$t[0].Refreshes
        PreparationNs=(Median $t.PreparationNs); IntegrationNs=(Median $t.IntegrationNs); Checksum=$r.Checksum }
})
Write-Table $matched (Join-Path $out 'exact-particle-pairs.csv')

$model=@(foreach($g in $base | Where-Object { $_.Scene -eq 'regional' -and $_.Suite -eq 'Application' -and $_.Profile -in 'dense','packed' } |
    Group-Object Size,Profile) {
    $direct=[double]($g.Group | Where-Object Case -eq 'direct-discrete').Ns
    $lookup=[double]($g.Group | Where-Object Case -eq 'positional-lookup').Ns
    $refresh=[double]($g.Group | Where-Object Case -eq 'refresh-and-first-read').Ns
    [pscustomobject][ordered]@{ Depth=$g.Group[0].Size; Storage=$g.Group[0].Profile; DirectNs=$direct; LookupNs=$lookup
        FixedRefreshNs=($refresh-$lookup); CalculatedRequests=if ($direct -gt $lookup) { [Math]::Ceiling(($refresh-$lookup)/($direct-$lookup)) } }
})
Write-Table $model (Join-Path $out 'calculated-break-even.csv')

$fidelity=@(foreach ($worker in $raw.Workers | Where-Object Scene -eq temporal) {
    foreach ($c in $worker.Data.Cases) {
        $w=$c.Work
        [pscustomobject][ordered]@{ Source=$worker.Profile; Run=$worker.Run; IntegrationHz=$w.IntegrationHz; RefreshHz=$w.RefreshHz
            StepNs=(Median $c.NsPerOp); Refreshes=$w.Refreshes; SourceEvaluations=$w.SourceEvaluations; MeanAge=$w.MeanAge
            MaxAge=$w.MaxAge; MeanVelocityError=$w.MeanVelocityError; RmsVelocityError=$w.RmsVelocityError
            MaxVelocityError=$w.MaxVelocityError; MeanWrappedDisplacement=$w.MeanWrappedDisplacement
            MaxWrappedDisplacement=$w.MaxWrappedDisplacement; Checksum=$c.Checksum }
    }
})
Write-Table $fidelity (Join-Path $out 'temporal-fidelity.csv')

$readers=@(foreach ($worker in $raw.Workers | Where-Object Scene -eq concurrent) {
    $c=$worker.Data.Cases[0]
    $w=$c.Work
    [pscustomobject][ordered]@{ Profile=$worker.Profile; Run=$worker.Run; Fidelity=$w.Fidelity; Readers=$w.Readers
        WallNs=$w.WallNs; CpuMs=$c.CpuMs[0]; Requests=$c.Operations; RequestsPerSecond=$c.EstimateThroughput
        ThreadNs=$w.ThreadNs -join '/'; PreparationNs=$w.PreparationNs -join '/'; Allocation=$w.Allocations -join '/'
        Refreshes=$w.Refreshes -join '/'; BackingBytes=$c.Memory.StructuralBytes; Checksum=$c.Checksum }
})
Write-Table $readers (Join-Path $out 'independent-readers.csv')
$heldDirect=@($readers | Where-Object Profile -eq 'held-direct-4' | Select-Object -ExpandProperty Checksum -Unique)
$heldPrepared=@($readers | Where-Object Profile -eq 'prepared-4' | Select-Object -ExpandProperty Checksum -Unique)
if ($heldDirect.Count -ne 1 -or $heldPrepared.Count -ne 1 -or $heldDirect[0] -ne $heldPrepared[0]) {
    throw 'Independent prepared and direct readers differ at identical held times.'
}
Copy-Item -LiteralPath $Integration -Destination $out -Force
$r=Get-Content -LiteralPath (Join-Path $occupiedDir 'validation.json') -Raw | ConvertFrom-Json
$totals=[ordered]@{ WindWorkers=$raw.Workers.Count; CanonicalWorkers=@($raw.Workers | Where-Object Suite -eq Application).Count
    RuntimeWorkers=@($raw.Workers | Where-Object Suite -eq Runtime).Count; WindProofs=$raw.DistinctProofs; ExactParticlePairs=$matched.Count
    FrozenWindWorkers=$old.Workers.Count; FrozenWindPairs=$windPairs; FrozenOccupancyWorkers=$occupancy.Workers.Count
    FrozenOccupancyPairs=$occupiedPairs; ResidentWorkers=$r.ProtectedWorkers; ResidentProofs=$r.ProtectedRows }
[IO.File]::WriteAllText((Join-Path $out 'totals.json'), (($totals | ConvertTo-Json) + [char]10))
[pscustomobject]$totals
