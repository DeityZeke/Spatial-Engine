[CmdletBinding()]
param(
    [string] $Application = 'artifacts/r1.7h4-app-workers.json',
    [string] $Native = 'artifacts/r1.7h4-native-workers.json',
    [string] $Diagnostics = 'artifacts/r1.7h4-baseline',
    [string] $Protected = 'artifacts/r1.7h4-controls',
    [string] $Output = 'docs/evidence/r1.7h4'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$nativeOut = Join-Path $out 'native'
$frozen = @(Get-ChildItem -LiteralPath $Protected -Filter 'frozen-*.json' | ForEach-Object FullName)
if ($frozen.Count -ne 8) { throw 'Expected all eight protected reports.' }
$applicationRaw = Get-Content -LiteralPath $Application -Raw | ConvertFrom-Json
$nativeRaw = Get-Content -LiteralPath $Native -Raw | ConvertFrom-Json
$invalid = @(@($applicationRaw.Workers) + @($nativeRaw.Workers) | Where-Object Status -ne Passed)
if ($invalid.Count) { throw "Worker campaign has $($invalid.Count) incomplete records." }
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Application -OutputDirectory $out -Frozen $frozen -FrozenLabel R17H3 -CurrentLabel R17H4
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Native -OutputDirectory $nativeOut

function Write-Table($rows,$name) {
    $lines = $rows | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), (($lines -join [char]10) + [char]10), [Text.UTF8Encoding]::new($false))
}

function Archive($path) {
    $path = (Resolve-Path -LiteralPath $path).Path
    $destination = Join-Path $out ([IO.Path]::GetFileName($path) + '.gz')
    $input = [IO.File]::OpenRead($path)
    $output = [IO.File]::Create($destination)
    $gzip = [IO.Compression.GZipStream]::new($output, [IO.Compression.CompressionLevel]::Optimal)
    try { $input.CopyTo($gzip) } finally { $gzip.Dispose(); $input.Dispose() }
    $gzip = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($destination), [IO.Compression.CompressionMode]::Decompress)
    try {
        if ((Get-FileHash -InputStream $gzip).Hash -ne (Get-FileHash -LiteralPath $path).Hash) { throw "Archive failed for $path." }
    } finally { $gzip.Dispose() }
}

function Median($samples) {
    $values = [double[]]@($samples | Sort-Object)
    if (!$values.Length) { return }
    $mid = [int][Math]::Floor($values.Length / 2)
    if ($values.Length % 2) { $values[$mid] } else { ($values[$mid - 1] + $values[$mid]) / 2 }
}

$baseline = @(Get-ChildItem -LiteralPath $Diagnostics -Filter 'flat-*.json' | ForEach-Object {
    Archive $_.FullName
    Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json
})
if ($baseline.Count -ne 8) { throw 'Expected eight flat attribution scales.' }
foreach ($mode in 'flat','hash256','probes') { Archive (Join-Path $Diagnostics "native-$mode.asm") }
Write-Table @($baseline | Sort-Object Roots | Select-Object -Property * -ExcludeProperty LastStages) 'flat-attribution'

$app = @(Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application)
$nativeRows = @(Import-Csv (Join-Path $nativeOut 'summary.csv') | Where-Object Suite -eq Application)

function Get-MatchedRows($rows,[string[]]$reference) {
    foreach ($g in ($rows | Group-Object Track,Scene,Size,Job,Case)) {
        foreach ($a in ($g.Group | Where-Object Profile -notin $reference)) {
            foreach ($b in ($g.Group | Where-Object Profile -in $reference)) {
                if ($a.Checksum -ne $b.Checksum -or $a.Operations -ne $b.Operations) { throw "Unmatched proof $($g.Name)." }
                [pscustomobject]@{
                    Track=$a.Track; Scene=$a.Scene; Size=$a.Size; Job=$a.Job; Case=$a.Case; Profile=$a.Profile; Control=$b.Profile
                    Ns=$a.Ns; ControlNs=$b.Ns; TimeRatio=[double]$a.Ns/[double]$b.Ns
                    AllocatedBytes=$a.AllocatedBytes; ControlAllocatedBytes=$b.AllocatedBytes
                    StructuralBytes=$a.StructuralBytes; ControlStructuralBytes=$b.StructuralBytes
                    P99Ns=$a.P99Ns; ControlP99Ns=$b.P99Ns; Operations=$a.Operations; Checksum=$a.Checksum
                }
            }
        }
    }
}

$appMatches = @(Get-MatchedRows $app @($app.Profile | Where-Object { $_ -like 'frozen-*' } | Sort-Object -Unique))
$nativeMatches = @(Get-MatchedRows $nativeRows @('flat','flat-slots','explicit256'))
if (!$appMatches.Count -or !$nativeMatches.Count) { throw 'Missing matched evidence.' }
Write-Table $appMatches 'frozen-application'
Write-Table $nativeMatches 'native/ablation-matched'

$entries = @(foreach ($worker in $nativeRaw.Workers | Where-Object Suite -eq Application) {
    foreach ($case in $worker.Data.Cases) {
        [pscustomobject]@{ Profile=$worker.Profile; Scene=$worker.Scene; Size=$worker.Size; Run=$worker.Run; Memory=$case.Memory; Work=$case.Work
            Case=$case.Case; Ns=Median $case.NsPerOp; Allocated=Median $case.AllocatedBytesPerOp; PeakWorkerBytes=$worker.Data.PeakWorkingSet }
    }
})
Write-Table @(foreach ($row in $entries | Where-Object { $_.Work.Publication -or $_.Work.InsertOrReplace }) {
    $w = if ($row.Work.Publication) { $row.Work.Publication } else { $row.Work.InsertOrReplace }
    $p = $row.Work.Phases
    $m = $row.Memory
    [pscustomobject]@{ Profile=$row.Profile; Scene=$row.Scene; Size=$row.Size; Case=$row.Case; Run=$row.Run; Ns=$row.Ns; AllocatedBytes=$row.Allocated
        EditedRoots=$w.RootsChanged; Inserted=$w.RootsInserted; Retired=$row.Work.Retire.RootsRetired
        EntriesCopied=$w.DirectoryEntriesCopied; ChangedPartitions=$w.Directory.PartitionsChanged; SharedPartitions=$w.Directory.PartitionsShared
        CopiedEntryBytes=$w.Directory.EntrySlotBytesCopied; TableReferences=$w.Directory.ReferencesCopied
        BoundsRoots=$w.Directory.PartitionRootsScanned; BoundsPartitions=$w.Directory.GlobalPartitionSummariesScanned
        RetireBoundsRoots=$row.Work.Retire.Directory.PartitionRootsScanned
        RetireBoundsPartitions=$row.Work.Retire.Directory.GlobalPartitionSummariesScanned
        EditedBranches=$w.BranchesWritten; ReusedChildren=$w.ReusedChildren; EditedTerminals=$w.TerminalsWritten; NativeSummaries=$w.Summaries
        ResolveNs=$p.ResolveNs; CopyNs=$p.CopyNs; ReplaceNs=$p.ReplaceNs; ReductionNs=$p.ReductionNs; RootsScanned=$p.Inspected
        DirectoryInclusiveNs=$p.DirectoryInclusiveNs; WriterScratchBytes=$w.RetainedScratchBytes
        Current=$m.StructuralBytes; Directory=$m.DirectoryBytes; NativeBacking=$m.KernelBackingBytes; Table=$m.PartitionTableBytes
        DirectorySummaries=$m.PartitionSummaryBytes; Capacity=$m.Capacity; Held=$m.Held; AdditionalHistory=$m.AdditionalHistoryBytes
        HistoryDirectory=$m.AdditionalHistoryDirectoryBytes; HistoryNativeBacking=$m.AdditionalHistoryKernelBytes; PeakWorkerBytes=$row.PeakWorkerBytes }
}) 'publication-work'
Write-Table @(foreach ($g in ($entries | Where-Object { $_.Scene -in 'scale','concentrated','density','grid','mixed' -and $_.Run -eq 1 } |
    Group-Object Profile,Scene,Size)) {
    $r = $g.Group[0]
    $m = $r.Memory
    [pscustomobject]@{ Profile=$r.Profile; Scene=$r.Scene; Size=$r.Size; Active=$m.ActivePartitions
        Smallest=$m.MinPartition; Median=$m.MedianPartition; Largest=$m.MaxPartition; LargestShare=$m.MaxPartition/[double]$r.Size
        Capacity=$m.Capacity; FixedTableBytes=$m.PartitionTableBytes; Counts=$m.PartitionOccupants -join '/' }
}) 'partition-population'
Write-Table @(foreach ($row in ($entries | Where-Object {$_.Scene -eq 'read' -and $_.Work})) {
    [pscustomobject]@{ Profile=$row.Profile; Size=$row.Size; Case=$row.Case; Run=$row.Run; Ns=$row.Ns; AllocatedBytes=$row.Allocated
        ResidentScan=$row.Work.ScannedResidents; Probes=if($null -ne $row.Work.RootProbes){$row.Work.RootProbes}else{$row.Work.DirectoryProbes}
        ResidentRoots=$row.Work.ResidentRoots; EnteredRoots=$row.Work.RootsEntered; Branches=$row.Work.Branches; Terminals=$row.Work.Terminals }
}) 'native/read-work'
Write-Table @(foreach ($row in ($entries | Where-Object Case -like 'regional-processing-*')) {
    [pscustomobject]@{ Profile=$row.Profile; Size=$row.Size; Policy=$row.Case -replace '^regional-processing-',''
        Run=$row.Run; Ns=$row.Ns; AllocatedBytes=$row.Allocated; CacheEntries=$row.Work.Cache.Entries
        CachePayload=$row.Work.Cache.PayloadBytes; CacheIndex=$row.Work.Cache.IndexBytes; Checks=$row.Work.Checks
        Hits=$row.Work.Hits; Misses=$row.Work.Misses; Computations=$row.Work.Computations }
}) 'native/observations'
Write-Table @(foreach ($row in ($entries | Where-Object Scene -like 'concurrent*')) {
    $props = [ordered]@{ Profile=$row.Profile; Scene=$row.Scene; Size=$row.Size; Run=$row.Run
        Current=$row.Memory.StructuralBytes; AdditionalHistory=$row.Memory.AdditionalHistoryBytes; PeakWorkerBytes=$row.PeakWorkerBytes }
    foreach ($property in $row.Work.PSObject.Properties) {
        $props[$property.Name] = if ($property.Value -is [array]) { $property.Value -join '/' } else { $property.Value }
    }
    [pscustomobject]$props
}) 'native/concurrent'
Write-Table @(foreach ($g in ($applicationRaw.Workers | Where-Object Track -eq voxels | Group-Object Profile)) {
    $cases = @($g.Group | ForEach-Object { $_.Data.Cases | Where-Object Job -eq H16 })
    if (!$cases.Count) { throw "Missing H16 for $($g.Name)." }
    $work = $cases[0].Work
    [pscustomobject]@{ Profile=$g.Name; Workers=$cases.Count
        Ns=Median @($cases | ForEach-Object { Median $_.NsPerOp }); P99Ns=Median $cases.SampledP99Ns
        AllocatedBytes=Median @($cases | ForEach-Object { Median $_.AllocatedBytesPerOp })
        StageNs=Median $cases.Work.StageDiagnosticNs; PublishNs=Median $cases.Work.PublishDiagnosticNs
        CurrentBytes=$cases[0].Memory.StructuralBytes; AdditionalHistoryBytes=$work.AdditionalHistoryBytes
        HeldViews=$work.HeldViews; Inserted=$work.EditedNative.RootsInserted; Retired=$work.RestoredNative.RootsRetired
        InsertPartitions=$work.EditedNative.Directory.PartitionsChanged; InsertEntriesCopied=$work.EditedNative.DirectoryEntriesCopied
        RetireEntriesCopied=$work.RestoredNative.DirectoryEntriesCopied; RetireBoundsRoots=$work.RestoredNative.Directory.PartitionRootsScanned
        RetireBoundsPartitions=$work.RestoredNative.Directory.GlobalPartitionSummariesScanned; Checksum=$cases[0].Checksum }
}) 'h16-streaming'
