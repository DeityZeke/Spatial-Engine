[CmdletBinding()]
param(
    [string] $Workers='artifacts/ahff.3a-workers.json',
    [string] $Frozen='artifacts/ahff.3a-frozen.json',
    [string] $Output='docs/evidence/ahff.3a',
    [string] $Scratch='artifacts/ahff.3a-report'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$primary = Join-Path $Scratch 'primary'
$controls = Join-Path $Scratch 'frozen'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $primary | Out-Host
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Frozen -OutputDirectory $controls | Out-Host

function Read-Workers($path, $temporary) {
    if (!$path.EndsWith('.gz')) {
        Copy-Item -LiteralPath (Join-Path $temporary ([IO.Path]::GetFileName($path) + '.gz')) -Destination $out -Force
        return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json
    }
    $source = (Resolve-Path -LiteralPath $path).Path
    if ((Split-Path -Parent $source) -ne $out) { Copy-Item -LiteralPath $source -Destination $out -Force }
    $stream = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($source), [IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($stream)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Write-Table($rows, $name) {
    $csv = ($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), ($csv + [char]10), [Text.UTF8Encoding]::new($false))
}

$raw = Read-Workers $Workers $primary
$frozenRaw = Read-Workers $Frozen $controls
if ($raw.Metadata.Baseline -ne $frozenRaw.Metadata.Baseline -or
    @($raw.Workers + $frozenRaw.Workers | Where-Object Status -ne 'Passed').Count) { throw 'Invalid AHFF.3A workers.' }
Copy-Item -LiteralPath (Join-Path $primary 'summary.csv') -Destination (Join-Path $out 'timing.csv') -Force
Copy-Item -LiteralPath (Join-Path $primary 'runtime.csv') -Destination $out -Force

$phases = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    foreach ($case in $worker.Data.Cases) {
        $work = if ($case.Job -eq 'A02') { $case.Work } else { $case.Work.Update }
        if (!$work) { continue }
        $row = [ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run; Case=$case.Case }
        foreach ($property in $work.PSObject.Properties) { $row[$property.Name] = $property.Value }
        [pscustomobject]$row
    }
}
Write-Table $phases 'pipeline'

$memory = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    $case = $worker.Data.Cases | Where-Object Case -eq 'point'
    $row = [ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run; WorkerPeakBytes=$worker.Data.PeakWorkingSet }
    foreach ($property in $case.Memory.PSObject.Properties) { $row[$property.Name] = $property.Value }
    [pscustomobject]$row
}
Write-Table $memory 'memory'

$freshness = foreach ($worker in $raw.Workers | Where-Object { $_.Suite -eq 'Application' -and $_.Run -eq 1 }) {
    foreach ($case in $worker.Data.Cases | Where-Object { $_.Job -eq 'A03' }) {
        $w = $case.Work
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Case=$case.Case
            Cadence=$w.Cadence; Tracers=$w.Tracers; HeldTracers=$w.HeldTracers; Steps=$w.Steps
            PointSamples=$w.error.PointSamples; MaxVelocityError=$w.error.MaxVelocity; RmsVelocityError=$w.error.RmsVelocity
            MaxFinalDisplacement=$w.error.MaxDisplacement; RmsFinalDisplacement=$w.error.RmsDisplacement
            Proof=$case.Checksum }
    }
}
Write-Table $freshness 'freshness'

$pairs = foreach ($group in (Import-Csv (Join-Path $controls 'summary.csv') | Group-Object Track,Scene,Size,Job,Case)) {
    foreach ($old in $group.Group | Where-Object Profile -like 'frozen-*') {
        $new = @($group.Group | Where-Object Profile -eq $old.Profile.Substring(7))
        if ($new.Count -ne 1 -or $new[0].Checksum -ne $old.Checksum) { throw "Frozen proof mismatch at $($group.Name)" }
        [pscustomobject][ordered]@{ Track=$old.Track; Scene=$old.Scene; Size=$old.Size; Case=$old.Case; Profile=$new[0].Profile
            FrozenNs=$old.Ns; CurrentNs=$new[0].Ns; Ratio=[double]$new[0].Ns/[double]$old.Ns
            FrozenMinNs=$old.MinWorkerNs; FrozenMaxNs=$old.MaxWorkerNs; CurrentMinNs=$new[0].MinWorkerNs; CurrentMaxNs=$new[0].MaxWorkerNs
            Proof=$old.Checksum }
    }
}
Write-Table $pairs 'frozen-controls'

$details = [ordered]@{
    Baseline=$raw.Metadata.Baseline; RunHead=$raw.Metadata.Commit; Sdk=$raw.Metadata.Sdk
    CPU=$raw.Metadata.Cpu.Trim(); OS=$raw.Metadata.OS; SourceFiles=$raw.Metadata.SourceSha256.Count
    PrimaryWorkers=$raw.Workers.Count; Proofs=$raw.DistinctProofs; FrozenWorkers=$frozenRaw.Workers.Count
    FrozenProofs=$frozenRaw.DistinctProofs; FrozenPairs=@($pairs).Count
    Groups=@($raw.Workers | Group-Object Suite,RuntimeMode | Select-Object Count,Name)
}
$json = ($details | ConvertTo-Json -Depth 5).Replace("`r`n","`n")
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
$details
