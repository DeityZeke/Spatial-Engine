[CmdletBinding()]
param([string] $Workers='artifacts/r2.3-directional-final.json', [string] $Frozen='artifacts/r2.3-controls/frozen-public.json',
    [string] $Integration='artifacts/r2.3-integration/independent-directional.json', [string] $Output='docs/evidence/r2.3')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$raw = Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$old = Get-Content -LiteralPath $Frozen -Raw | ConvertFrom-Json
if (@(@($raw.Workers) + @($old.Workers) | Where-Object Status -ne Passed).Count) { throw 'Incomplete R2.3 worker results.' }
$report = "$PSScriptRoot/Report-R17H.ps1"
& $report -Workers $Workers -OutputDirectory $out
$protected = Join-Path $out 'frozen'
& $report -Workers $Frozen -OutputDirectory $protected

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
        $d = $row.Work
        $w = if ($d.Work) { $d.Work } else { $d }
        $m = $row.Memory
        [pscustomobject][ordered]@{ Job=$row.Job; Case=$row.Case; Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size
            Suite=$worker.Suite; Mode=$worker.RuntimeMode; Run=$worker.Run; MedianNs=(Median $row.NsPerOp)
            MinWindowNs=($row.NsPerOp | Measure-Object -Minimum).Minimum; MaxWindowNs=($row.NsPerOp | Measure-Object -Maximum).Maximum
            CpuMs=(Median $row.CpuMs); AllocBytes=(Median $row.AllocatedBytesPerOp); ColdNs=(Median $d.ColdNs); ColdBytes=(Median $d.ColdBytes)
            BindNs=(Median $d.BindNs); PublishNs=(Median $d.PublicationNs); WriterNs=(Median $d.WriterNs); Publications=$d.Publications
            WindSamples=$w.WindSamples; Rays=$w.Rays; ShelterRays=$w.ShelterRays; BarrierRays=$w.BarrierRays; ClearanceRays=$w.ClearanceRays
            PointProbes=$w.PointProbes; Verified=$w.Verified; KnownMisses=$w.KnownMisses; Unresolved=$w.Unresolved; Outside=$w.OutOfDomain
            Hits=$w.Hits; Misses=$w.Misses; Fallbacks=$w.Fallbacks; Invalidated=$w.Invalidated; FinalInvalidated=$w.FinalInvalidated
            Prepared=$w.Prepared; Velocities=$w.Velocities; Unique=$d.Unique; Partition=$d.Partition; Heights=$d.Heights
            Rms=$d.Rms; Max=$d.Max; MeanSpeedError=$d.MeanSpeedError; Angle=$d.Angle; WindAge=$d.MeanWindAge
            TrajectoryRms=$d.TrajectoryRms; TrajectoryMax=$d.TrajectoryMax; ChangedClassification=$d.ChangedClassification
            UnresolvedComparisons=$d.UnresolvedComparisons; RawBacking=$m.StructuralBytes; BufferAlloc=$m.BufferAllocation
            Capacity=$m.Capacity; Particles=$m.Particles; ViewSlots=$m.ViewSlots; PeakWorkerBytes=$worker.Data.PeakWorkingSet; Checksum=$row.Checksum }
    }
})
Write-Table $detail (Join-Path $out 'work-and-memory.csv')
Write-Table @($detail | Where-Object { $_.Profile -match '^hold' }) (Join-Path $out 'temporal-fidelity.csv')
Write-Table @($detail | Where-Object Job -eq 'D03') (Join-Path $out 'spatial-fidelity.csv')

$cases = Import-Csv (Join-Path $out 'summary.csv')
$comparisons = @(foreach ($row in $cases | Where-Object { $_.Job -in 'D01','D02' -and $_.Profile -match '^(evidence|correction|final|single)' }) {
    $controlName = $row.Profile -replace '^(evidence|correction|final|single)', 'vertical'
    $control = @($cases | Where-Object { $_.Scene -eq $row.Scene -and $_.Size -eq $row.Size -and $_.Profile -eq $controlName -and
        $_.Suite -eq $row.Suite -and $_.Mode -eq $row.Mode -and $_.Case -eq $row.Case })
    if ($control.Count -ne 1 -or $control[0].Checksum -ne $row.Checksum) { throw "Unmatched directional proof $($row.Profile)/$($row.Scene)." }
    $work = @($detail | Where-Object { $_.Scene -eq $row.Scene -and $_.Size -eq $row.Size -and $_.Profile -eq $row.Profile -and
        $_.Suite -eq $row.Suite -and $_.Mode -eq $row.Mode })
    $d = $control[0]
    [pscustomobject][ordered]@{ Scene=$row.Scene; Size=$row.Size; Profile=$row.Profile; Mode=$row.Mode; Suite=$row.Suite
        ControlNs=$d.Ns; PreparedNs=$row.Ns; ColdNs=(Median $work.ColdNs); PrepareNs=(Median $work.BindNs)
        PreparedMin=$row.MinWorkerNs; PreparedMax=$row.MaxWorkerNs; DirectMin=$d.MinWorkerNs; DirectMax=$d.MaxWorkerNs
        Rays=$work[0].Rays; WindSamples=$work[0].WindSamples; Unique=$work[0].Unique; Prepared=$work[0].Prepared
        Misses=$work[0].Misses; Hits=$work[0].Hits; Fallbacks=$work[0].Fallbacks; Invalidated=$work[0].Invalidated
        Backing=$row.StructuralBytes; WarmAllocated=$row.AllocatedBytes; ColdAlloc=(Median $work.ColdBytes); Checksum=$row.Checksum }
})
Write-Table $comparisons (Join-Path $out 'exact-comparisons.csv')

$controls = Import-Csv (Join-Path $protected 'summary.csv')
$frozenPairs = @(foreach ($row in $controls | Where-Object Profile -notlike 'frozen-*') {
    $baseline = @($controls | Where-Object { $_.Scene -eq $row.Scene -and $_.Size -eq $row.Size -and $_.Track -eq $row.Track -and
        $_.Case -eq $row.Case -and $_.Profile -eq ('frozen-' + $row.Profile) })
    if ($baseline.Count -ne 1 -or $baseline[0].Checksum -ne $row.Checksum) { throw "Unmatched frozen proof $($row.Case)." }
    $b = $baseline[0]
    [pscustomobject][ordered]@{ Track=$row.Track; Scene=$row.Scene; Size=$row.Size; Case=$row.Case; Profile=$row.Profile
        FrozenNs=$b.Ns; CurrentNs=$row.Ns; FrozenMin=$b.MinWorkerNs; FrozenMax=$b.MaxWorkerNs
        CurrentMin=$row.MinWorkerNs; CurrentMax=$row.MaxWorkerNs; Checksum=$row.Checksum }
})
Write-Table $frozenPairs (Join-Path $protected 'proof-matched.csv')
Copy-Item -LiteralPath $Integration -Destination $out -Force
$totals = [ordered]@{ PrimaryWorkers=$raw.Workers.Count; CanonicalWorkers=@($raw.Workers | Where-Object Suite -eq Application).Count
    RuntimeWorkers=@($raw.Workers | Where-Object Suite -eq Runtime).Count; ProofKeys=$raw.DistinctProofs
    ExactComparisons=$comparisons.Count; FrozenWorkers=$old.Workers.Count; FrozenPairs=$frozenPairs.Count }
[IO.File]::WriteAllText((Join-Path $out 'totals.json'), (($totals | ConvertTo-Json) + [char]10))
[pscustomobject]$totals
