[CmdletBinding()]
param([string] $Workers = 'artifacts/r2.0-wind-workers.json',
    [string] $Controls = 'artifacts/r2.0-controls',
    [string] $Integration = 'artifacts/r2.0-integration/independent-wind.json',
    [string] $Output = 'docs/evidence/r2.0')
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$protectedOut = Join-Path $out 'occupancy'
[IO.Directory]::CreateDirectory($out) | Out-Null
$frozen = Join-Path $Controls 'frozen-resident.json'
$reference = Join-Path $Controls 'r2.0-occupancy-workers.json'
$wind = Get-Content -LiteralPath $Workers -Raw | ConvertFrom-Json
$occupancy = Get-Content -LiteralPath $reference -Raw | ConvertFrom-Json
if (@(@($wind.Workers) + @($occupancy.Workers) | Where-Object Status -ne Passed).Count) { throw 'Incomplete R2.0 worker.' }
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $out
& "$PSScriptRoot/Report-R17H.ps1" -Workers $reference -OutputDirectory $protectedOut -Frozen $frozen -FrozenLabel R18 -CurrentLabel R20

function Write-Table($rows,$directory,$name) {
    $records = @($rows)
    if (!$records.Count) { throw "No rows for $name." }
    [IO.File]::WriteAllText((Join-Path $directory "$name.csv"), ((($records | ConvertTo-Csv -NoTypeInformation) -join [char]10) + [char]10))
}
function Median($samples) {
    $ordered = @($samples | Sort-Object)
    $ordered[[int][Math]::Floor($ordered.Count/2)]
}
$canonical = @(Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application)
$summary = @(foreach ($r in $canonical) {
    $units = if ($r.Scene -eq 'readers') { 1 } elseif ($r.Scene -in 'bulk','particles' -or $r.Case -match '^(discrete-bulk|bounded-slice)-') { [int64]$r.WorkItems } else { 1 }
    $label = if ($r.Scene -eq 'particles') { 'particles' } elseif ($r.Case -match '^(copy-source|change-|address-conversion)') { 'operations' } else { 'samples' }
    [pscustomobject][ordered]@{ Scene=$r.Scene; Profile=$r.Profile; Size=$r.Size; Case=$r.Case
        MeasuredUnit=$label; UnitsPerOperation=$units; OperationNs=$r.Ns; NsPerUnit=([double]$r.Ns/$units)
        UnitsPerSecond=(1e9*$units/[double]$r.Ns); BytesPerOperation=$r.AllocatedBytes
        MinWorkerNs=$r.MinWorkerNs; MaxWorkerNs=$r.MaxWorkerNs; P95Ns=$r.P95Ns; P99Ns=$r.P99Ns; Checksum=$r.Checksum }
})
Write-Table $summary $out 'wind-timings'
$detail = @(foreach ($worker in $wind.Workers) {
    foreach ($case in $worker.Data.Cases) {
        $bytes = Median $case.AllocatedBytesPerOp
        [pscustomobject][ordered]@{
            Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Mode=$worker.RuntimeMode; Suite=$worker.Suite; Run=$worker.Run
            Case=$case.Case; BytesPerOperation=$bytes; RawSourcePayload=$case.Memory.StructuralBytes; SourceCreationBytes=$case.Memory.CreationAllocatedBytes
            SourceSetupNs=$case.Memory.SetupNs; FieldValueBytes=$case.Memory.FieldBytes; PossibleHorizontalCells=$case.Memory.HorizontalCells
            PositionBytes=$case.Memory.PositionBufferBytes; AddressBytes=$case.Memory.AddressBufferBytes; OutputBytes=$case.Memory.OutputBytes
            ParticleBytes=$case.Memory.ActiveParticleBytes; ParticleResetBytes=$case.Memory.BenchmarkResetBytes; ReaderPositionBytes=$case.Memory.Positions
            ReaderAllocation=$case.Work.ReaderAllocation -join '/'; PeakWorkingSet=$worker.Data.PeakWorkingSet
        }
    }
})
Write-Table $detail $out 'memory-and-allocation'
$readers = @(foreach ($worker in $wind.Workers | Where-Object Scene -eq readers) {
    $r = $worker.Data.Cases[0]
    [pscustomobject][ordered]@{ Run=$worker.Run; Readers=$r.Work.Readers; Samples=$r.Operations; PerReader=$r.Work.PerReader
        WallNs=$r.Work.WallNs; CpuMs=$r.CpuMs[0]; SamplesPerSecond=$r.EstimateThroughput
        MinReaderNs=($r.Work.ReaderNs | Measure-Object -Minimum).Minimum
        MaxReaderNs=($r.Work.ReaderNs | Measure-Object -Maximum).Maximum
        ReaderNs=$r.Work.ReaderNs -join '/'; ReaderAllocation=$r.Work.ReaderAllocation -join '/'
        SharedSourceBytes=$r.Memory.StructuralBytes; Checksum=$r.Checksum }
})
Write-Table $readers $out 'concurrent-readers'
$protected = @(Import-Csv (Join-Path $protectedOut 'summary.csv'))
$pairs = @(foreach ($r in $protected | Where-Object Profile -notlike 'frozen-*') {
    $referenceRow = @($protected | Where-Object { $_.Scene -eq $r.Scene -and $_.Case -eq $r.Case -and $_.Size -eq $r.Size -and
        $_.Profile -eq ('frozen-' + $r.Profile) })
    if ($referenceRow.Count -ne 1 -or $referenceRow[0].Checksum -ne $r.Checksum) {
        throw "Missing frozen proof for $($r.Profile)/$($r.Case)."
    }
    $b = $referenceRow[0]
    [pscustomobject][ordered]@{ Track=$r.Track; Scene=$r.Scene; Profile=$r.Profile; Case=$r.Case; Size=$r.Size
        R18Ns=$b.Ns; R20Ns=$r.Ns; R18Min=$b.MinWorkerNs; R18Max=$b.MaxWorkerNs; R20Min=$r.MinWorkerNs; R20Max=$r.MaxWorkerNs
        R18Allocation=$b.AllocatedBytes; R20Allocation=$r.AllocatedBytes; Checksum=$r.Checksum }
})
Write-Table $pairs $protectedOut 'matched-regressions'
Copy-Item -LiteralPath $Integration -Destination $out -Force
$v = Get-Content -LiteralPath (Join-Path $protectedOut 'validation.json') -Raw | ConvertFrom-Json
$totals = [ordered]@{ WindWorkers=$wind.Workers.Count; CanonicalWorkers=@($wind.Workers | Where-Object Suite -eq Application).Count
    RuntimeWorkers=@($wind.Workers | Where-Object Suite -eq Runtime).Count; WindProofs=$wind.DistinctProofs
    ConcurrentWorkers=$readers.Count; ProtectedWorkers=$occupancy.Workers.Count; ProtectedPairs=$pairs.Count
    FrozenResidentWorkers=$v.ProtectedWorkers; FrozenResidentProofs=$v.ProtectedRows
    WarmAllocationRows=@($detail | Where-Object { $_.Case -notin 'copy-source-texture','change-drift-share-texture' -and $_.BytesPerOperation -ne 0 }).Count }
[IO.File]::WriteAllText((Join-Path $out 'totals.json'), (($totals | ConvertTo-Json) + [char]10))
[pscustomobject]$totals
