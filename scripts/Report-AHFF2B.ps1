[CmdletBinding()]
param(
    [string] $Workers='artifacts/ahff.2b-workers.json',
    [string] $Frozen='artifacts/ahff.2b-frozen.json',
    [string] $Output='docs/evidence/ahff.2b',
    [string] $Scratch='artifacts/ahff.2b-report'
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

function Median($items) {
    $ordered = @($items | Sort-Object)
    if (!$ordered.Count) { return }
    $mid = [int][Math]::Floor($ordered.Count / 2)
    if ($ordered.Count % 2) { $ordered[$mid] } else { ($ordered[$mid-1] + $ordered[$mid]) / 2 }
}

function First-Value($a, $b) { if ($null -ne $a) { $a } else { $b } }

$raw = Read-Workers $Workers $primary
$frozenRaw = Read-Workers $Frozen $controls
if ($raw.Metadata.Baseline -ne $frozenRaw.Metadata.Baseline -or
    @($raw.Workers + $frozenRaw.Workers | Where-Object Status -ne 'Passed').Count) { throw 'Invalid AHFF.2B workers.' }
Copy-Item -LiteralPath (Join-Path $primary 'summary.csv') -Destination (Join-Path $out 'timing.csv') -Force
Copy-Item -LiteralPath (Join-Path $primary 'runtime.csv') -Destination $out -Force

$backing = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    $build = $worker.Data.Cases | Where-Object Case -eq 'first-build'
    $m = $build.Memory
    $s = $m.Storage
    [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run
        PayloadBytes=$m.StructuralBytes; LiveBytes=$m.ManagedLiveBytes; FirstBuildAllocated=$m.ColdAllocatedBytes
        PeakWorkerBytes=$worker.Data.PeakWorkingSet; CallerInputBytes=$m.AuthoredInputBytes; PreparedDenseBytes=$m.CookedDenseBytes
        EntryStride=$(if ($worker.Profile -in 'scan','mask','compact') { $m.DirectEntryStride } elseif ($s) { 32 })
        EntryCount=First-Value $s.OwnerEntries $s.Entries
        DirectoryBytes=$(if ($s.DirectoryBytes) { $s.DirectoryBytes } elseif ($s) { $s.OwnerKeyBytes + $s.DirectoryIndexBytes })
        InlineSlots=$s.InlineSlots; Ranges=$s.Ranges; GeneralRecords=$s.GeneralRecords; CompactRecords=$s.CompactRecords; DepthIndexSlots=$s.IndexSlots
        RoutingNodes=$s.RoutingNodes; ExplicitValueNodes=$s.OperationNodes; Prefixes=$s.CompressedPaths
        RecordStride=$m.GeneralStride; CompactStride=$m.CompactStride }
}
Write-Table $backing 'backing'

$reads = foreach ($worker in $raw.Workers | Where-Object { $_.Suite -eq 'Application' -and $_.Run -eq 1 }) {
    foreach ($case in $worker.Data.Cases | Where-Object { $_.Case -like '*-point' -and $_.Work }) {
        $w = $case.Work
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Case=$case.Case
            Requests=First-Value $w.Requests $w.Samples; DepthLookups=$w.DepthLookups; RejectedDepthLookups=$w.RejectedDepthLookups
            LinearRecordTests=$w.LinearRecordTests; Matched=First-Value $w.Matched $w.Operations; MissingOwners=$w.MissingOwners
            PopulatedDepthsObserved=$w.PopulatedDepthsObserved; PhysicalNodes=$w.PhysicalNodes; PrefixTests=$w.PrefixTests }
    }
}
Write-Table $reads 'read-work'

$edits = foreach ($worker in $raw.Workers | Where-Object Suite -eq 'Application') {
    foreach ($case in $worker.Data.Cases | Where-Object { $_.Work.Diagnostics -or $_.Case -eq 'eight-held-reads' }) {
        $w = $case.Work.Diagnostics
        $m = $case.Memory
        $direct = $worker.Profile -in 'scan','mask','compact'
        [pscustomobject][ordered]@{ Scene=$worker.Scene; Profile=$worker.Profile; Size=$worker.Size; Run=$worker.Run; Case=$case.Case
            FullEditNs=Median $case.NsPerOp; FullEditBytes=Median $case.AllocatedBytesPerOp
            InstrumentedNs=$(if ($direct) { Median $w.TotalNs } else { Median $w.InstrumentedEditNs })
            ValidationNs=Median $w.ValidationNs
            LayoutNs=$(if ($direct) { Median $w.LayoutNs } else { Median $w.HierarchyNs })
            DirectoryNs=Median $w.DirectoryNs
            DirectoryAllocatedBytes=$(if ($direct) { Median $w.DirectoryBytes } else { Median $w.DirectoryAllocatedBytes })
            CopiedEntries=$(if ($direct) { Median $w.CopiedEntries } else { Median $w.ReplacedBucketEntries })
            ValidatedOperations=$(if ($direct) { Median $w.ValidationRecords } else { Median $w.ValidationOperations })
            AncestorProbes=Median $w.AncestorProbes
            OriginalBytes=First-Value $m.Original.StructuralBytes $m.Original.PayloadBytes
            RetainedBytes=First-Value $m.Retained.StructuralBytes $m.Retained.PayloadBytes; RetainedExtraLive=$m.ExtraManagedLiveBytes }
    }
}
Write-Table $edits 'edits-and-retention'

$frozenRows = Import-Csv (Join-Path $controls 'summary.csv')
$pairs = foreach ($group in $frozenRows | Group-Object Track,Scene,Size,Job,Case) {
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
$validation = [ordered]@{
    Baseline=$raw.Metadata.Baseline; RunHead=$raw.Metadata.Commit; Sdk=$raw.Metadata.Sdk; CPU=$raw.Metadata.Cpu.Trim(); OS=$raw.Metadata.OS
    PrimaryWorkers=$raw.Workers.Count; Proofs=$raw.DistinctProofs; FrozenWorkers=$frozenRaw.Workers.Count; FrozenProofs=$frozenRaw.DistinctProofs
    FrozenPairs=@($pairs).Count; SourceFiles=$raw.Metadata.SourceSha256.Count
    Groups=@($raw.Workers | Group-Object Suite,RuntimeMode | Select-Object Count,Name)
}
$json=($validation | ConvertTo-Json -Depth 5).Replace("`r`n","`n")
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
$validation
