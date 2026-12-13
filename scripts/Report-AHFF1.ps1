[CmdletBinding()]
param(
    [string] $Workers='artifacts/ahff.1-workers.json',
    [string] $Frozen='artifacts/ahff.1-frozen.json',
    [string] $Independent='artifacts/ahff.1-integration/independent-flow.json',
    [string] $Output='docs/evidence/ahff.1',
    [string] $Scratch='artifacts/ahff.1-report'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$details = Join-Path $Scratch 'primary'
$controls = Join-Path $Scratch 'frozen'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Workers -OutputDirectory $details | Out-Host
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Frozen -OutputDirectory $controls | Out-Host
Copy-Item -LiteralPath (Join-Path $details 'runtime.csv') -Destination $out -Force

function Archive($inputPath, $scratchPath) {
    $path = if ($inputPath.EndsWith('.gz')) { (Resolve-Path -LiteralPath $inputPath).Path }
        else { (Resolve-Path -LiteralPath (Join-Path $scratchPath ([IO.Path]::GetFileName($inputPath) + '.gz'))).Path }
    if ((Split-Path -Parent $path) -ne $out) { Copy-Item -LiteralPath $path -Destination $out -Force }
}

function Read-Workers($path) {
    if (!$path.EndsWith('.gz')) { return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
    $file = [IO.File]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    $gzip = [IO.Compression.GZipStream]::new($file,[IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($gzip)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Write-Table($rows, $name) {
    $csv = ($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), ($csv + [char]10), [Text.UTF8Encoding]::new($false))
}

$raw = Read-Workers $Workers
$protected = Read-Workers $Frozen
if ($raw.Metadata.Baseline -ne $protected.Metadata.Baseline -or
    @($raw.Workers + $protected.Workers | Where-Object Status -ne 'Passed').Count) { throw 'Invalid AHFF.1 worker corpus.' }
Archive $Workers $details
Archive $Frozen $controls
$independentPath = (Resolve-Path -LiteralPath $Independent).Path
if ((Split-Path -Parent $independentPath) -ne $out) { Copy-Item -LiteralPath $independentPath -Destination $out -Force }

$app = @(Import-Csv (Join-Path $details 'summary.csv') | Where-Object Suite -eq 'Application')
$timing = foreach ($row in $app) {
    $unit = if ($row.Job -eq 'L02') { 'batch' } elseif ($row.Case -like '*tracers') { 'eight-step replay' }
        elseif ($row.Case -eq 'four-held-readers') { 'four-reader replay' } else { 'operation' }
    [pscustomobject][ordered]@{ Scene=$row.Scene; Profile=$row.Profile; Size=$row.Size; Job=$row.Job; Case=$row.Case; Unit=$unit
        MedianNs=$row.Ns; MinWorkerNs=$row.MinWorkerNs; MaxWorkerNs=$row.MaxWorkerNs; P95Ns=$row.P95Ns; P99Ns=$row.P99Ns
        AllocatedBytesPerOperation=$row.AllocatedBytes; CpuMsPerTrial=$row.CpuMs; OperationsPerTrial=$row.Operations
        BackingBytes=$row.StructuralBytes; ManagedLiveBytes=$row.ManagedLiveBytes; Workers=$row.Samples; Proof=$row.Checksum }
}
Write-Table $timing 'canonical'

$construction = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    foreach ($row in $worker.Data.Cases | Where-Object Case -eq 'first-build') {
        $m = $row.Memory
        $s = $m.Storage
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run
            PayloadBytes=$m.StructuralBytes; LiveBytes=$m.ManagedLiveBytes; ColdAllocatedBytes=$m.ColdAllocatedBytes
            ColdElapsedNs=$row.NsPerOp[0]; PrevailingBytes=$m.PrevailingBytes; AuthoredInputBytes=$m.AuthoredBytes
            DenseInputBytes=$m.DenseInputBytes; Directories=$s.Directories; PackedBucketReferences=$s.BucketReferences
            OwnerEntries=$s.OwnerEntries; Buckets=$s.Buckets; RoutingNodes=$s.RoutingNodes; OperationNodes=$s.OperationNodes
            ChildArrays=$s.ChildArrays; ChildReferences=$s.ChildReferences; KeyBytes=$s.OwnerKeyBytes
            DirectoryIndexBytes=$s.DirectoryIndexBytes; OperationBytes=$s.OperationBytes; ChildMaskBytes=$s.ChildMaskBytes
            ChildReferenceBytes=$s.ChildReferenceBytes; RetainedCopies=$m.LiveProbeCopies; PeakWorkerBytes=$worker.Data.PeakWorkingSet }
    }
}
Write-Table $construction 'backing'

$history = foreach ($worker in $raw.Workers | Where-Object Scene -eq 'replacement') {
    $m = ($worker.Data.Cases | Where-Object Case -eq 'replace-path').Memory
    foreach ($name in 'Before','Current','FullHistory','OwnerHistory','PathHistory','EightHeld') {
        $s = $m.$name
        $bytes = $s.OwnerKeyBytes + $s.DirectoryIndexBytes + $s.OperationBytes + $s.ChildMaskBytes + $s.ChildReferenceBytes
        [pscustomobject][ordered]@{ Size=$worker.Size; Run=$worker.Run; Variants=$name; Views=$s.Views; Directories=$s.Directories
            Buckets=$s.Buckets; BucketReferences=$s.BucketReferences; OwnerEntries=$s.OwnerEntries
            RoutingNodes=$s.RoutingNodes; OperationNodes=$s.OperationNodes; ChildArrays=$s.ChildArrays
            ChildReferences=$s.ChildReferences; UniquePayloadBytes=$bytes
            MeasuredLiveBytesExtra=if ($name -eq 'FullHistory') { $m.ManagedLiveExtraFullCopy }
                elseif ($name -eq 'EightHeld') { $m.ManagedLiveExtraEightPathEdits } }
    }
}
Write-Table $history 'retained-views'

$frozenRows = @(Import-Csv (Join-Path $controls 'summary.csv'))
$matched = foreach ($base in $frozenRows | Where-Object Profile -like 'frozen-*') {
    $name = $base.Profile.Substring(7)
    $current = @($frozenRows | Where-Object { $_.Profile -eq $name -and $_.Track -eq $base.Track -and $_.Scene -eq $base.Scene -and
        $_.Size -eq $base.Size -and $_.Job -eq $base.Job -and $_.Case -eq $base.Case })
    if ($current.Count -ne 1 -or $current[0].Checksum -ne $base.Checksum) { throw "Frozen control failed for $name/$($base.Case)." }
    $row = $current[0]
    [pscustomobject][ordered]@{ Track=$base.Track; Scene=$base.Scene; Size=$base.Size; Case=$base.Case; Profile=$name
        FrozenNs=$base.Ns; CurrentNs=$row.Ns; TimeRatio=[double]$row.Ns/[double]$base.Ns; Proof=$base.Checksum
        FrozenMinNs=$base.MinWorkerNs; FrozenMaxNs=$base.MaxWorkerNs; CurrentMinNs=$row.MinWorkerNs; CurrentMaxNs=$row.MaxWorkerNs; Workers=$row.Samples }
}
Write-Table $matched 'frozen-controls'
$validation = [ordered]@{
    Baseline=$raw.Metadata.Baseline; Configuration=$raw.Metadata.Configuration; Sdk=$raw.Metadata.Sdk; CPU=$raw.Metadata.Cpu.Trim(); OS=$raw.Metadata.OS
    Primary=@{ Workers=$raw.Workers.Count; Proofs=$raw.DistinctProofs; Groups=@($raw.Workers | Group-Object Suite,RuntimeMode | Select-Object Count,Name) }
    Frozen=@{ Workers=$protected.Workers.Count; Proofs=$protected.DistinctProofs; PairedRows=@($matched).Count }
    SourceFiles=$raw.Metadata.SourceSha256.Count
}
$json = ($validation | ConvertTo-Json -Depth 6).Replace("`r`n", "`n")
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
$validation
