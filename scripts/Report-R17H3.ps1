[CmdletBinding()]
param(
    [string] $Application = 'artifacts/r1.7h3-app-workers.json',
    [string] $Associations = 'artifacts/r1.7h3-association-workers.json',
    [string] $Diagnostics = 'artifacts/r1.7h3-baseline',
    [string] $Protected = 'artifacts/r1.7h3-controls',
    [string] $Output = 'docs/evidence/r1.7h3'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$controls = @(Get-ChildItem -LiteralPath $Protected -Filter 'frozen-*.json' | ForEach-Object FullName)
if ($controls.Count -ne 7) { throw 'Expected seven frozen control reports.' }
$applicationData = Get-Content -LiteralPath $Application -Raw | ConvertFrom-Json
$associationData = Get-Content -LiteralPath $Associations -Raw | ConvertFrom-Json
$invalid = @(@($applicationData.Workers) + @($associationData.Workers) | Where-Object Status -ne Passed)
if ($invalid.Count) { throw "Campaign has $($invalid.Count) unsuccessful workers." }

& "$PSScriptRoot/Report-R17H.ps1" -Workers $Application -OutputDirectory $out -Frozen $controls -FrozenLabel R17H2 -CurrentLabel R17H3
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Associations -OutputDirectory (Join-Path $out associations)

function Table($rows,$path) {
    $lines = $rows | ConvertTo-Csv -NoTypeInformation
    [IO.File]::WriteAllText((Join-Path $out $path), (($lines -join [char]10) + [char]10))
}

function Archive($path) {
    $leaf = [IO.Path]::GetFileName($path)
    $input = [IO.File]::OpenRead($path)
    $output = [IO.File]::Create((Join-Path $out "$leaf.gz"))
    $gzip = [IO.Compression.GZipStream]::new($output, [IO.Compression.CompressionLevel]::Optimal)
    try { $input.CopyTo($gzip) } finally { $gzip.Dispose(); $input.Dispose() }
}

function Median($samples) {
    $values = @($samples | Sort-Object)
    if (!$values.Count) { return $null }
    $mid = [int][Math]::Floor($values.Count / 2)
    if ($values.Count % 2) { return $values[$mid] }
    ($values[$mid - 1] + $values[$mid]) / 2
}

$baseline = @(Get-ChildItem -LiteralPath $Diagnostics -Filter 'baseline-*.json' | ForEach-Object {
    Archive $_.FullName
    Get-Content -LiteralPath $_.FullName -Raw | ConvertFrom-Json
})
if ($baseline.Count -ne 8) { throw 'Expected eight baseline diagnostic scenes.' }
Archive (Join-Path (Resolve-Path -LiteralPath $Diagnostics).Path 'association-reader.asm')

Table @(foreach ($row in $baseline) {
    $p = $row.Population
    $m = $row.Movement
    $q = $row.Nearest
    $ticksToNs = 1e9 / $row.StopwatchFrequency
    $managedLists = $p.Bins * 56 + $p.ReservedOccupants * 4
    [pscustomobject]@{
        Scene=$row.Scene; Size=$row.Size; Bins=$p.Bins; Singletons=$p.Singletons; MaxOccupants=$p.MaxOccupants
        Terminals=$p.Terminals; Parents=$p.Parents; Roots=$p.Roots; ReservedOccupants=$p.ReservedOccupants
        BinDirectoryBytes=$p.DirectoryCapacity * 44; ManagedListsBytes=$managedLists; SpatialBytes=$p.SpatialBytes
        PayloadBytes=32 * $row.Size + 24; UnusedOccupantArraySlots=$p.ReservedOccupants - $row.Size
        MovementOperations=$row.Moves; SameBin=$m.SameBin; CrossBin=$m.CrossBin; CrossTerminal=$m.CrossTerminal
        CrossParent=$m.CrossParent; CrossRoot=$m.CrossRoot; FirstArrivals=$m.First; LastDepartures=$m.Last
        ClassifyNs=$m.Classify * $ticksToNs / $row.Moves; LookupAndTraceNs=$m.Lookup * $ticksToNs / $row.Moves
        RemoveNs=$m.Remove * $ticksToNs / $row.Moves; InsertNs=$m.Insert * $ticksToNs / $row.Moves
        PayloadWriteNs=$m.Payload * $ticksToNs / $row.Moves; StageNs=$m.Stage * $ticksToNs / $row.Moves
        PublishNs=$m.Publish * $ticksToNs / $row.Moves; AllocatedBytesPerMove=$row.Allocation / $row.Moves
        NearestBinLookups=$q.Associations; NearestDistances=$q.ExactDistances; TraversalInclusiveNs=$q.TraversalTicks * $ticksToNs
        BinLookupNs=$q.SidecarTicks * $ticksToNs; RankAndDistanceNs=$q.RankTicks * $ticksToNs; OutputNs=$q.OutputTicks * $ticksToNs
    }
}) 'baseline-attribution.csv'

Table @(foreach ($row in $baseline) {
    foreach ($slot in $row.Population.Histogram.PSObject.Properties) {
        [pscustomobject]@{ Scene=$row.Scene; Size=$row.Size; Occupants=[int]$slot.Name; Bins=$slot.Value }
    }
}) 'occupant-histogram.csv'

$app = @(Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application)
$supplement = @(Import-Csv (Join-Path $out 'associations/summary.csv') | Where-Object Suite -eq Application)
function Compare($rows,$baselineProfiles) {
    foreach ($group in ($rows | Group-Object Track,Scene,Size,Job,Case)) {
        $controls = @($group.Group | Where-Object Profile -in $baselineProfiles)
        foreach ($a in ($group.Group | Where-Object Profile -notin $baselineProfiles)) {
            foreach ($b in $controls) {
                if ($a.Checksum -ne $b.Checksum -or $a.Operations -ne $b.Operations) { throw "Incomplete proof for $($group.Name)." }
                [pscustomobject]@{
                    Track=$a.Track; Scene=$a.Scene; Size=$a.Size; Job=$a.Job; Case=$a.Case; Profile=$a.Profile
                    Reference=$b.Profile; Ns=[double]$a.Ns; ReferenceNs=[double]$b.Ns; TimeRatio=[double]$a.Ns/[double]$b.Ns
                    P99Ns=$a.P99Ns; ReferenceP99Ns=$b.P99Ns; AllocatedBytes=$a.AllocatedBytes; ReferenceAllocatedBytes=$b.AllocatedBytes
                    StructuralBytes=$a.StructuralBytes; ReferenceStructuralBytes=$b.StructuralBytes; Checksum=$a.Checksum
                }
            }
        }
    }
}
Table @(Compare $app (@($app.Profile | Where-Object { $_ -like 'frozen-*' } | Sort-Object -Unique))) 'frozen-application.csv'
Table @(Compare $supplement @('distance-mask','cow-full')) 'associations/ablation-matched.csv'

$cases = @(foreach ($worker in $associationData.Workers | Where-Object Suite -eq Application) {
    foreach ($case in $worker.Data.Cases) {
        [pscustomobject]@{ Size=$worker.Size; Scene=$worker.Scene; Profile=$worker.Profile; Run=$worker.Run
            Case=$case.Case; Work=$case.Work; Memory=$case.Memory; Ns=Median $case.NsPerOp; Allocated=Median $case.AllocatedBytesPerOp }
    }
})
Table @(foreach ($row in $cases | Where-Object Scene -eq retained) {
    $m = $row.Memory
    $w = $row.Work
    [pscustomobject]@{ Size=$row.Size; Profile=$row.Profile; Run=$row.Run; Case=$row.Case; Ns=$row.Ns; AllocatedBytes=$row.Allocated
        CurrentBytes=if($null -ne $m.Current) { $m.Current } else { $m.Total }
        AdditionalHistoryBytes=$m.AdditionalHistory; AssociationHistoryBytes=$m.HistoryAssociation
        PayloadHistoryBytes=$m.HistoryPayload; SpatialHistoryBytes=$m.HistorySpatial
        SameBinPages=$w.SameBin.PayloadPages; SameBinTerminals=$w.SameBin.Terminals; SameBinPresenceWrites=$w.SameBin.PresenceWrites
        AcrossPages=$w.AcrossBin.PayloadPages; AcrossTerminals=$w.AcrossBin.Terminals; AcrossPresenceWrites=$w.AcrossBin.PresenceWrites
        BatchObjects=$w.Copy.Objects; BatchPages=$w.Copy.PayloadPages; BatchTerminals=$w.Copy.Terminals; BatchPartitions=$w.Copy.AssociationPartitions
        BatchPayloadCopiedBytes=$w.Copy.PayloadCopiedBytes; BatchDirectoryCopiedBytes=$w.Copy.DirectoryCopiedBytes
        BatchAssociationRebuiltBytes=$w.Copy.AssociationRebuiltBytes; BatchPresenceNs=$w.TwoPublications.PresenceNs
        SetupNs=$m.SetupNs; SetupAllocation=$m.SetupAllocation; SetupPayloadBytes=$m.Payload; SetupAssociationBytes=$m.Associations
    }
}) 'publication-history.csv'
Table @(foreach ($row in $cases | Where-Object Scene -in matrix,clustered,coincident,sparse) {
    $m = $row.Memory
    $w = $row.Work
    [pscustomobject]@{ Size=$row.Size; Scene=$row.Scene; Profile=$row.Profile; Run=$row.Run; Case=$row.Case; Ns=$row.Ns; SetupNs=$m.SetupNs
        AllocatedBytes=$row.Allocated; AssociationBytes=$m.AssociationBytes; StructuralBytes=$m.StructuralBytes; PayloadBytes=$m.ExactPayloadBytes
        Submitted=$w.MovedOrSubmitted; QueryDemand=$w.QueryDemand; NoChange=$w.NoChange; SameBin=$w.SameBin
        CrossBin=$w.CrossBin; CrossTerminal=$w.CrossTerminal; CrossParent=$w.CrossParent; CrossRoot=$w.CrossRoot
        FirstArrivalsPerCycle=$w.FirstArrivalsPerCycle; LastDeparturesPerCycle=$w.LastDeparturesPerCycle; PresenceWritesPerCycle=$w.PresenceWritesPerCycle
    }
}) 'movement-work.csv'
Table @(foreach ($row in $cases | Where-Object Scene -eq concurrent) {
    $props = [ordered]@{ Profile=$row.Profile; Size=$row.Size; Run=$row.Run }
    foreach ($property in $row.Work.PSObject.Properties) {
        $props[$property.Name] = if ($property.Value -is [array]) { $property.Value -join '/' } else { $property.Value }
    }
    [pscustomobject]$props
}) 'concurrent.csv'
