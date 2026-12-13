[CmdletBinding()]
param(
    [string] $Workers='artifacts/ahff.0-workers.json',
    [string] $Frozen='artifacts/ahff.0-frozen.json',
    [string] $Independent='artifacts/ahff.0-integration/independent-flow.json',
    [string] $Output='docs/evidence/ahff.0',
    [string] $Scratch='artifacts/ahff.0-report'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$details = Join-Path $Scratch 'primary'
$controls = Join-Path $Scratch 'frozen'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $details | Out-Host
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Frozen -OutputDirectory $controls | Out-Host
Copy-Item -LiteralPath (Join-Path $details 'runtime.csv') -Destination $out -Force
foreach ($source in @(@($Workers,$details),@($Frozen,$controls))) {
    if ($source[0].EndsWith('.gz')) {
        $path = (Resolve-Path -LiteralPath $source[0]).Path
        if ((Split-Path -Parent $path) -ne $out) { Copy-Item -LiteralPath $path -Destination $out -Force }
    }
    else { Copy-Item -LiteralPath (Join-Path $source[1] ([IO.Path]::GetFileName($source[0]) + '.gz')) -Destination $out -Force }
}
$independentPath = (Resolve-Path -LiteralPath $Independent).Path
if ((Split-Path -Parent $independentPath) -ne $out) { Copy-Item -LiteralPath $independentPath -Destination $out -Force }

function Read-Archive($path) {
    if (!$path.EndsWith('.gz')) { return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
    $inputFile = [IO.File]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    $compressed = [IO.Compression.GZipStream]::new($inputFile,[IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($compressed)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Write-Table($rows, $name) {
    $csv = ($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), ($csv + [char]10), [Text.UTF8Encoding]::new($false))
}

$raw = Read-Archive $Workers
$frozenRaw = Read-Archive $Frozen
if ($raw.Metadata.Baseline -ne $frozenRaw.Metadata.Baseline -or
    @($raw.Workers + $frozenRaw.Workers | Where-Object Status -ne 'Passed').Count) { throw 'Invalid AHFF.0 worker corpus.' }
$application = @(Import-Csv (Join-Path $details 'summary.csv') | Where-Object Suite -eq 'Application')
$canonical = foreach ($row in $application) {
    $unit = switch -Wildcard ($row.Case) {
        'tracer-step*' { 'eight-step replay' }
        'immutable-readers*' { 'four-reader replay' }
        'replace-sample-hold*' { 'replacement and two batches' }
        'bulk-*' { 'batch' }
        'nonseparable-*' { 'batch' }
        'first-construction*' { 'first build' }
        'construct-*' { 'build' }
        default { 'operation' }
    }
    [pscustomobject][ordered]@{ Scene=$row.Scene; Size=$row.Size; Profile=$row.Profile; Job=$row.Job; Case=$row.Case
        Unit=$unit; MedianNs=$row.Ns; MinWorkerNs=$row.MinWorkerNs; MaxWorkerNs=$row.MaxWorkerNs
        P95Ns=$row.P95Ns; P99Ns=$row.P99Ns; CpuMsPerTrial=$row.CpuMs; OperationsPerTrial=$row.Operations
        AllocBytesPerOperation=$row.AllocatedBytes; BackingBytes=$row.StructuralBytes; ManagedLiveBytes=$row.ManagedLiveBytes
        ExactChecksum=$row.Checksum; Workers=$row.Samples }
}
Write-Table $canonical 'canonical'

$encoding = foreach ($worker in $raw.Workers | Where-Object { $_.Scene -eq 'encoding' -and $_.Run -eq 1 }) {
    $measure = $worker.Data.Cases | Where-Object Case -like 'encode-*'
    $stats = $measure.Work
    $deg = 180 / [Math]::PI
    $encode = $canonical | Where-Object { $_.Case -eq $measure.Case -and $_.Scene -eq 'encoding' }
    $decode = $canonical | Where-Object { $_.Case -eq ('decode-' + $worker.Profile) -and $_.Scene -eq 'encoding' }
    [pscustomobject][ordered]@{ Format=$worker.Profile; RecordBytes=$measure.Memory.RecordBytes; Candidates=$worker.Size
        FiniteDirections=$stats.FiniteDirections; Exact=$stats.Exact; CalmLosses=$stats.CalmLosses
        AngleMeanDegrees=$stats.Angular.Mean*$deg; AngleRmsDegrees=$stats.Angular.Rms*$deg
        AngleP50Degrees=$stats.Angular.P50*$deg; AngleP95Degrees=$stats.Angular.P95*$deg
        AngleP99Degrees=$stats.Angular.P99*$deg; AngleMaxDegrees=$stats.Angular.Max*$deg
        SpeedMean=$stats.Magnitude.Mean; SpeedRms=$stats.Magnitude.Rms; SpeedP50=$stats.Magnitude.P50
        SpeedP95=$stats.Magnitude.P95; SpeedP99=$stats.Magnitude.P99; SpeedMax=$stats.Magnitude.Max
        VectorMean=$stats.Vector.Mean; VectorRms=$stats.Vector.Rms; VectorP50=$stats.Vector.P50
        VectorP95=$stats.Vector.P95; VectorP99=$stats.Vector.P99; VectorMax=$stats.Vector.Max
        EqualCancellation=$stats.EqualCancellation; NearCancellationResidual=$stats.NearCancellationResidual
        NearCancellationExpected=$stats.NearCancellationExpected; EncodeNs=$encode.MedianNs; CheckedDecodeNs=$decode.MedianNs }
}
Write-Table $encoding 'encoding-fidelity'

$memory = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    foreach ($case in $worker.Data.Cases | Where-Object Case -like 'first-construction-*') {
        $m = $case.Memory
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run
            StoredEntries=$m.StoredEntries; XEntries=$m.XEntries; YEntries=$m.YEntries; ZEntries=$m.ZEntries; FullEntries=$m.FullEntries
            PayloadBytes=$m.StructuralBytes; ConstructionBytes=$m.ConstructionBytes; ManagedLiveBytes=$m.ManagedLiveBytes
            AuthoredInputBytes=$m.InputBytes; ConfigurationValueBytes=$m.ConfigurationBytes; RetainedCopiesMeasured=$m.RetainedCopies
            PointBytes=$m.PointBytes; AddressBytes=$m.AddressBytes; ContextBytes=$m.ContextBytes; OutputBytes=$m.OutputBytes
            LogicalOwnerDepth=$m.OwnerDepth; LogicalOwnersInRoot=$m.OwnershipCellsInRoot; WorkerPeakWorkingSet=$worker.Data.PeakWorkingSet }
    }
}
Write-Table $memory 'backing'

$controlsRows = @(Import-Csv (Join-Path $controls 'summary.csv'))
$matched = foreach ($group in $controlsRows | Group-Object Track,Scene,Size,Job,Case) {
    $base = @($group.Group | Where-Object Profile -like 'frozen-*')
    $current = @($group.Group | Where-Object Profile -notlike 'frozen-*')
    if ($base.Count -ne $current.Count -or !$base.Count) { throw "Missing paired control at $($group.Name)." }
    foreach ($old in $base) {
        $new = $current | Where-Object Profile -eq $old.Profile.Substring(7)
        if (!$new -or $new.Checksum -ne $old.Checksum) { throw "Frozen proof mismatch at $($group.Name)." }
        [pscustomobject][ordered]@{ Track=$old.Track; Scene=$old.Scene; Size=$old.Size; Case=$old.Case; Profile=$new.Profile
            TaggedNs=$old.Ns; CurrentNs=$new.Ns; Ratio=[double]$new.Ns/[double]$old.Ns
            TagMinNs=$old.MinWorkerNs; TagMaxNs=$old.MaxWorkerNs; CurrentMinNs=$new.MinWorkerNs; CurrentMaxNs=$new.MaxWorkerNs
            Checksum=$old.Checksum; RunsPerBuild=$old.Samples }
    }
}
Write-Table $matched 'frozen-controls'
$validation = [ordered]@{
    Baseline=$raw.Metadata.Baseline; Configuration=$raw.Metadata.Configuration; Sdk=$raw.Metadata.Sdk; CPU=$raw.Metadata.Cpu.Trim(); OS=$raw.Metadata.OS
    Primary=@{ Workers=$raw.Workers.Count; Proofs=$raw.DistinctProofs; Groups=@($raw.Workers | Group-Object Suite,RuntimeMode | Select-Object Count,Name) }
    Frozen=@{ Workers=$frozenRaw.Workers.Count; Proofs=$frozenRaw.DistinctProofs; PairedRows=@($matched).Count }
    SourceFiles=$raw.Metadata.SourceSha256.Count
}
$json = ($validation | ConvertTo-Json -Depth 6).Replace("`r`n", "`n")
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
$validation
