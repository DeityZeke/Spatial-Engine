[CmdletBinding()]
param([string] $Workers='artifacts/r2.4-integrated-workers.json', [string] $Controls='artifacts/r2.4-controls',
    [string] $Integration='artifacts/r2.4-integration/independent-integrated.json', [string] $Output='docs/evidence/r2.4')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$raw = Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$publicFile = Join-Path $Controls 'frozen-public.json'
$residentFile = Join-Path $Controls 'frozen-resident.json'
$old = Get-Content -LiteralPath $publicFile -Raw | ConvertFrom-Json
$resident = Get-Content -LiteralPath $residentFile -Raw | ConvertFrom-Json
if (@(@($raw.Workers) + @($old.Workers) | Where-Object Status -ne Passed).Count) { throw 'Incomplete R2.4 worker results.' }
$report = "$PSScriptRoot/Report-R17H.ps1"
& $report -Workers $Workers -OutputDirectory $out
$protected = Join-Path $out 'frozen'
& $report -Workers $publicFile -OutputDirectory $protected -Frozen $residentFile -FrozenLabel R23 -CurrentLabel R24

function Median($values) {
    $sorted = @($values | Where-Object { $null -ne $_ } | Sort-Object)
    if (!$sorted.Count) { return }
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    ($sorted[$middle - 1] + $sorted[$middle]) / 2
}
function Write-Table($rows, $path) {
    if (!@($rows).Count) { throw "No rows for $path." }
    [IO.File]::WriteAllText($path, ((($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10) + [char]10))
}

$detail = @(foreach ($worker in $raw.Workers) {
    foreach ($row in $worker.Data.Cases) {
        $d = $row.Work; $w = $d.Counters; $f = $d.Fidelity; $m = $row.Memory
        [pscustomobject][ordered]@{ Job=$row.Job; Case=$row.Case; Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size
            Suite=$worker.Suite; Mode=$worker.RuntimeMode; Run=$worker.Run; MedianNs=(Median $row.NsPerOp)
            MinWindowNs=($row.NsPerOp | Measure-Object -Minimum).Minimum; MaxWindowNs=($row.NsPerOp | Measure-Object -Maximum).Maximum
            CpuMs=(Median $row.CpuMs); AllocBytes=(Median $row.AllocatedBytesPerOp); ColdNs=(Median $d.ColdNs); ColdBytes=(Median $d.ColdBytes)
            WarmStepNs=(Median $d.WarmStepNs); BindNs=(Median $d.BindNs); PublicationNs=(Median $d.PublicationNs); WriterNs=(Median $d.WriterNs)
            WriterBytes=(Median $d.WriterBytes); Publications=$(if ($w) { $w.Publications } else { $d.Publications }); Steps=$d.Steps
            WindSamples=$w.WindSamples; Rays=$w.Rays; PointProbes=$w.PointProbes; Hits=$w.Hits; FinalHits=$w.FinalHits; Misses=$w.Misses
            Fallbacks=$w.Fallbacks; DirectionMismatch=$w.DirectionMismatches; CoverageMismatch=$w.CoverageMismatches; ContextMismatch=$w.ContextMismatches
            Replaced=$w.DirectionReplacements; Invalidated=$w.Invalidated; FinalInvalidated=$w.FinalInvalidated; Unresolved=$w.Unresolved; Outside=$w.OutOfDomain
            BaseDepth=$d.BaseDepth; PartitionDepth=$d.PartitionDepth; Heights=$d.Heights; CoverageCells=$d.CoverageCells
            Rms=$f.Rms; MaxError=$f.Max; Angle=$f.AngleDegrees; MaxAge=$f.MaxAge; ChangedClassification=$f.Classification
            UnresolvedFidelity=$f.Unresolved; TrajectoryRms=$f.TrajectoryRms; RawBacking=$m.StructuralBytes; DirectionBytes=$m.DirectionBytes
            AllocatedCells=$m.AllocatedCells; StoredCells=$m.StoredCells; ComposedCells=$m.ComposedCells; ContextCount=$m.ContextCount
            BufferAlloc=$m.BufferAllocation; SourceBytes=$m.SourceBytes; ParticleBytes=$m.ParticleBytes; RetainedContexts=$m.RetainedContexts
            Readers=$d.Readers; Batches=$d.Batches; Requests=$row.Operations; PeakWorkerBytes=$worker.Data.PeakWorkingSet; Checksum=$row.Checksum }
    }
})
Write-Table $detail (Join-Path $out 'work-and-memory.csv')
Write-Table @($detail | Where-Object Profile -like 'hold*') (Join-Path $out 'temporal-fidelity.csv')

$cases = Import-Csv (Join-Path $out 'summary.csv')
$pairs = @(foreach ($row in $cases | Where-Object { $_.Job -eq 'I01' -and $_.Profile -match '^(baseprep|shelterprep|single|correction|final|multi|cell)' }) {
    $control = switch ($row.Profile) { 'baseprep' {'base'} 'shelterprep' {'binary'} default {'direct'} }
    $b = @($cases | Where-Object { $_.Scene -eq $row.Scene -and $_.Size -eq $row.Size -and $_.Profile -eq $control -and
        $_.Suite -eq $row.Suite -and $_.Mode -eq $row.Mode -and $_.Case -eq $row.Case })
    if (!$b.Count) { continue }
    if ($b.Count -ne 1 -or $b[0].Checksum -ne $row.Checksum) { throw "Unmatched integrated proof $($row.Profile)/$($row.Scene)." }
    $work = @($detail | Where-Object { $_.Scene -eq $row.Scene -and $_.Size -eq $row.Size -and $_.Profile -eq $row.Profile -and
        $_.Suite -eq $row.Suite -and $_.Mode -eq $row.Mode })
    $d = $b[0]
    [pscustomobject][ordered]@{ Scene=$row.Scene; Size=$row.Size; Profile=$row.Profile; Mode=$row.Mode; Suite=$row.Suite
        Control=$control; ControlNs=$d.Ns; PreparedNs=$row.Ns; ColdNs=(Median $work.ColdNs); WarmStepNs=(Median $work.WarmStepNs)
        BindNs=(Median $work.BindNs); PreparedMin=$row.MinWorkerNs; PreparedMax=$row.MaxWorkerNs; DirectMin=$d.MinWorkerNs; DirectMax=$d.MaxWorkerNs
        Rays=$work[0].Rays; PointProbes=$work[0].PointProbes; WindSamples=$work[0].WindSamples; Hits=$work[0].Hits; FinalHits=$work[0].FinalHits
        DirectionMismatch=$work[0].DirectionMismatch; CoverageMismatch=$work[0].CoverageMismatch; Replaced=$work[0].Replaced
        Fallback=$work[0].Fallbacks; Invalidated=$work[0].Invalidated; StorageBytes=$row.StructuralBytes; DirectionBytes=$work[0].DirectionBytes
        WarmAlloc=$row.AllocatedBytes; ColdAlloc=(Median $work.ColdBytes); Checksum=$row.Checksum }
})
Write-Table $pairs (Join-Path $out 'exact-comparisons.csv')

$frozenRows = Import-Csv (Join-Path $protected 'summary.csv')
$frozenPairs = @(foreach ($row in $frozenRows | Where-Object Profile -notlike 'frozen-*') {
    $b = @($frozenRows | Where-Object { $_.Scene -eq $row.Scene -and $_.Track -eq $row.Track -and $_.Case -eq $row.Case -and
        $_.Size -eq $row.Size -and $_.Profile -eq ('frozen-' + $row.Profile) })
    if ($b.Count -ne 1 -or $b[0].Checksum -ne $row.Checksum) { throw "Unmatched frozen proof $($row.Case)." }
    $d = $b[0]
    [pscustomobject][ordered]@{ Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Case=$row.Case; Profile=$row.Profile
        FrozenNs=$d.Ns; CurrentNs=$row.Ns; FrozenMin=$d.MinWorkerNs; FrozenMax=$d.MaxWorkerNs
        CurrentMin=$row.MinWorkerNs; CurrentMax=$row.MaxWorkerNs; Checksum=$row.Checksum }
})
Write-Table $frozenPairs (Join-Path $protected 'proof-matched.csv')

$corpus = @($cases | Where-Object { $_.Suite -eq 'Application' -and $_.Scene -in 'open','building','opening','fixed',
    'coherent4','interleaved8','smooth-discrete','smooth-continuous','mixed','door','rotate-fast','broad','concurrent' })
Write-Table $corpus (Join-Path $out 'ahff-corpus-index.csv')
Copy-Item -LiteralPath $Integration -Destination $out -Force
$totals = [ordered]@{ PrimaryWorkers=$raw.Workers.Count; CanonicalWorkers=@($raw.Workers | Where-Object Suite -eq Application).Count
    RuntimeWorkers=@($raw.Workers | Where-Object Suite -eq Runtime).Count; ProofKeys=$raw.DistinctProofs; ExactComparisons=$pairs.Count
    FrozenWorkers=$old.Workers.Count; FrozenPairs=$frozenPairs.Count; ResidentWorkers=$resident.Trials.Count; ResidentProofs=$resident.DistinctCases
    CuratedCases=$corpus.Count }
[IO.File]::WriteAllText((Join-Path $out 'totals.json'), (($totals | ConvertTo-Json) + [char]10))
[pscustomobject]$totals
