[CmdletBinding()]
param(
    [string] $InputPath = 'artifacts/r1.6-campaign.json',
    [string] $EditRecheckPath,
    [string] $OutputDirectory = 'artifacts/r1.6-report',
    [string] $FrozenPath,
    [switch] $CsvOnly
)

$ErrorActionPreference = 'Stop'
function Read-Evidence($path) {
    $inputFile = (Resolve-Path -LiteralPath $path).Path
    if (!$inputFile.EndsWith('.gz', [StringComparison]::OrdinalIgnoreCase)) {
        return Get-Content -LiteralPath $inputFile -Raw | ConvertFrom-Json
    }
    $file = [IO.File]::OpenRead($inputFile)
    $stream = [IO.Compression.GZipStream]::new($file, [IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($stream)
    try { return $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

$evidence = Read-Evidence $InputPath
$workers = $evidence.Workers
$g1Study = $evidence.Metadata.Checkpoint -eq 'R1.7G1'
$g3Study = $evidence.Metadata.Checkpoint -eq 'R1.7G3'
$g3NativeStudy = $evidence.Metadata.Checkpoint -eq 'R1.7G3-Native'
$g2bStudy = $g3Study -or $evidence.Metadata.Checkpoint -eq 'R1.7G2B'
$g2aStudy = $g2bStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7G2A'
$pathStudy = $g1Study -or $g2aStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7C'
$rootStudy = $g1Study -or $g2aStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7D'
$uniformStudy = $evidence.Metadata.Checkpoint -eq 'R1.7E'
$traversalStudy = $evidence.Metadata.Checkpoint -eq 'R1.7F'
$aggregateStudy = $evidence.Metadata.Checkpoint -eq 'R1.7F2'
$g2cStudy = $g3NativeStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7G2C'
$g2Study = $g2cStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7G2'
$batchStudy = $g2Study -or $evidence.Metadata.Checkpoint -eq 'R1.7E2'
$g0Study = $evidence.Metadata.Checkpoint -eq 'R1.7G0'
$columnStudy = $g0Study -or $g1Study -or $g2aStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7B3'
$directoryStudy = $g1Study -or $g2aStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7B2'
$pageStudy = $pathStudy -or $directoryStudy -or $columnStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7B'
$publicationStudy = $traversalStudy -or $rootStudy -or $pageStudy -or $evidence.Metadata.Checkpoint -eq 'R1.7A'
if (($publicationStudy -or $uniformStudy) -and !$PSBoundParameters.ContainsKey('OutputDirectory')) {
    $OutputDirectory = if ($traversalStudy) { 'artifacts/r1.7f-report' } elseif ($uniformStudy) { 'artifacts/r1.7e-report' } elseif ($rootStudy) { 'artifacts/r1.7d-report' } elseif ($pathStudy) { 'artifacts/r1.7c-report' } elseif ($directoryStudy) { 'artifacts/r1.7b2-report' } elseif ($pageStudy) { 'artifacts/r1.7b-report' } else { 'artifacts/r1.7a-report' }
}
if ($aggregateStudy -and !$PSBoundParameters.ContainsKey('OutputDirectory')) { $OutputDirectory = 'artifacts/r1.7f2-report' }
if ($batchStudy -and !$PSBoundParameters.ContainsKey('OutputDirectory')) {
    $OutputDirectory = if ($g2cStudy) { 'artifacts/r1.7g2c-report' } elseif ($g2Study) { 'artifacts/r1.7g2-report' } else { 'artifacts/r1.7e2-report' }
}
if ($columnStudy -and !$PSBoundParameters.ContainsKey('OutputDirectory')) {
    $OutputDirectory = if ($g2bStudy) { 'artifacts/r1.7g2b-report' } elseif ($g2aStudy) { 'artifacts/r1.7g2a-report' } elseif ($g1Study) { 'artifacts/r1.7g1-report' } elseif ($g0Study) { 'artifacts/r1.7g0-report' } else { 'artifacts/r1.7b3-report' }
}
if ($EditRecheckPath) {
    $edit = Read-Evidence $EditRecheckPath
    $expected = @($workers | Where-Object Group -in @('E', 'F'))
    if ($edit.Workers.Count -ne $expected.Count) { throw 'Edit recheck worker count mismatch.' }
    foreach ($worker in $edit.Workers) {
        $matching = @($expected | Where-Object { $_.Run -eq $worker.Run -and $_.Group -eq $worker.Group -and $_.Backend -eq $worker.Backend })
        if ($matching.Count -ne 1 -or $worker.Status -ne 'Passed') { throw 'Unexpected edit recheck worker.' }
        if ($worker.Group -eq 'E') {
            $original = $matching[0]
            if ($original.Data.Cases.Count -ne $worker.Data.Cases.Count) { throw 'Edit recheck case count mismatch.' }
            for ($i = 0; $i -lt $original.Data.Cases.Count; $i++) {
                $a = $original.Data.Cases[$i]
                $b = $worker.Data.Cases[$i]
                if ($a.Case -ne $b.Case -or $a.Axis -ne $b.Axis -or $a.Checksum -ne $b.Checksum) {
                    throw "Edit recheck fixture or checksum mismatch at $($a.Case)/$($a.Axis)."
                }
            }
        }
        # The F follow-up adds long rays and cycles the same ray mix at every query rate.
    }
    $workers = @($workers | Where-Object Group -notin @('E', 'F')) + @($edit.Workers)
}
$outputPath = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($outputPath) | Out-Null

function Median($values) {
    $sorted = @($values | Sort-Object)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    return ($sorted[$middle - 1] + $sorted[$middle]) / 2.0
}

if ($FrozenPath) {
    $frozen = Read-Evidence $FrozenPath
    $prior = @{}
    foreach ($worker in $frozen.Workers) {
        if ($worker.Status -ne 'Passed') { throw "Frozen worker $($worker.Backend)/$($worker.Group) did not pass." }
        foreach ($case in $worker.Data.Cases) {
            $prior["$($worker.Run)/$($worker.Group)/$($worker.Backend)/$($case.Case)/$($case.Axis)"] = $case
        }
    }
    $pairsMatched = 0
    $pairs = foreach ($worker in $workers) {
        if ($worker.Status -ne 'Passed') { throw "Current worker $($worker.Backend)/$($worker.Group) did not pass." }
        foreach ($case in $worker.Data.Cases) {
            $key = "$($worker.Run)/$($worker.Group)/$($worker.Backend)/$($case.Case)/$($case.Axis)"
            $old = $prior[$key]
            if (!$old -or $old.Checksum -ne $case.Checksum -or $old.Operations -ne $case.Operations) {
                throw "Frozen fixture mismatch at $key."
            }
            $pairsMatched++
            [pscustomobject]@{ Group = $worker.Group; Backend = $worker.Backend; Case = $case.Case; Axis = $case.Axis
                Checksum = $case.Checksum; FrozenNs = Median $old.NsPerOp; CurrentNs = Median $case.NsPerOp }
        }
    }
    if ($pairsMatched -ne $prior.Count) { throw 'Frozen fixture count mismatch.' }
    $summary = foreach ($group in $pairs | Group-Object Group,Backend,Case,Axis) {
        $first = $group.Group[0]
        $old = Median ($group.Group | Select-Object -ExpandProperty FrozenNs)
        $new = Median ($group.Group | Select-Object -ExpandProperty CurrentNs)
        [pscustomobject]@{ Group = $first.Group; Backend = $first.Backend; Case = $first.Case; Axis = $first.Axis
            Runs = $group.Count; Checksum = $first.Checksum; FrozenNs = $old; CurrentNs = $new; DeltaNs = $new - $old
            DeltaPercent = if ($old -ne 0) { 100 * ($new - $old) / $old } }
    }
    $summary | Export-Csv -LiteralPath (Join-Path $outputPath 'frozen-comparison.csv') -NoTypeInformation -Encoding UTF8
    Write-Output "$pairsMatched frozen checksums matched across $($summary.Count) distinct case rows."
    return
}

$points = foreach ($worker in $workers | Where-Object Status -eq 'Passed') {
    foreach ($case in $worker.Data.Cases) {
        [pscustomobject]@{ Group = $worker.Group; Backend = $worker.Backend; Run = $worker.Run; Case = $case
            PeakWorkingSetBytes = $worker.Data.ProcessPeakWorkingSetBytes }
    }
}
$rows = foreach ($group in $points | Group-Object { "$($_.Group)/$($_.Backend)/$($_.Case.Case)/$($_.Case.Axis)" }) {
    $first = $group.Group[0]
    $case = $first.Case
    $runMedians = @($group.Group | ForEach-Object { Median $_.Case.NsPerOp } | Sort-Object)
    $withinRunRange = $group.Group | ForEach-Object {
        $sample = $_.Case.NsPerOp | Measure-Object -Minimum -Maximum
        $median = Median $_.Case.NsPerOp
        if ($median -gt 0) { [Math]::Round(100 * ($sample.Maximum - $sample.Minimum) / $median, 3) }
    }
    if ($batchStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row = [ordered]@{
            Group = $first.Group; Backend = $first.Backend; Case = $case.Case; Axis = $case.Axis
            Runs = $runMedians.Count; Operations = $case.Operations; Checksum = $case.Checksum
            CompleteNs = Median $runMedians; RunMinNs = $runMedians[0]; RunMaxNs = $runMedians[-1]
            SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * 0.9) - 1]
            MedianWithinRunRangePercent = Median $withinRunRange
            AllocatedBytes = Median ($group.Group | ForEach-Object { Median $_.Case.AllocatedBytesPerOp })
            Depth = $case.Work.MaxDepth; Edits = $case.Work.Edits; Rays = $case.Work.Queries
            HeldRevisions = $case.Work.Retained; Requests = $case.Work.Requests; TerminalRuns = $case.Work.TerminalRuns
            RetainedIdentity = $case.Work.RetainedIdentity
        }
        foreach ($field in 'SetupNs','InitStageNs','SetupBytes','StageBytes','PublishBytes','StageNs','PublishNs','EditToVisibleNs','QueryNsPerRay','AggregateNs') {
            $row[$field] = Median ($group.Group | ForEach-Object { Median $_.Case.Work.$field })
        }
        $row.EditToVisibleUs = $row.EditToVisibleNs / 1000
        $row.CompleteUs = $row.CompleteNs / 1000
        foreach ($field in 'P95VisibleNs','P99VisibleNs') {
            $row[$field] = Median ($group.Group | ForEach-Object { $_.Case.Work.$field })
        }
        foreach ($field in 'Descriptors','Terminals','BackingBytes','SharedBytes','HistoricalBytes','StagingPeak','PublishPeak','ReclaimedBytes','CacheBytes') {
            $row[$field] = Median ($group.Group | ForEach-Object { $_.Case.Memory.$field })
        }
        foreach ($field in 'ResolveNs','TerminalNs','CondenseNs','SummaryNs','ReconstructNs','DirectoryNs') {
            $row["Diagnostic$field"] = if ($case.Work.Profile) { Median ($group.Group | ForEach-Object { $_.Case.Work.Profile.$field }) }
        }
        foreach ($field in 'Authored','Redundant','Superseded','RepaintedCells','DirtyBranches','DirtyTerminals','ChangedFootprints',
            'RestoredTerminals','ReusedChildren','Summaries','StagedNodes','ScratchGrowths','RootsChanged','PeakScratchBytes','RetainedScratchBytes') {
            $row[$field] = if ($case.Work.Profile) { Median ($group.Group | ForEach-Object { $_.Case.Work.Batch.$field }) }
        }
        foreach ($field in 'BranchesWritten','SlotsWritten','TerminalsWritten','Splits','Collapses','RedundantOverridesRemoved','DirectoryEntriesCopied') {
            $row["Carve$field"] = $case.Work.Carve.$field
            $row["Refill$field"] = $case.Work.Refill.$field
        }
        foreach ($field in 'Computations','Inspected','ChildHits','Checks','Hits','Misses','Evictions','DirtyWrites') {
            $row["Aggregate$field"] = Median ($group.Group | ForEach-Object { $_.Case.Work.Aggregate.$field })
        }
        if ($g2Study) {
            $row.Writer, $row.Traversal, $row.Policy, $row.Capacity = $first.Backend -split '\+'
            $row.Points = $case.Work.Points
            $row.PeakProcessMiB = Median ($group.Group | ForEach-Object { $_.PeakWorkingSetBytes / 1MB })
            foreach ($name in 'Entries','IndexBytes','PayloadBytes','CoordinatorScratchBytes') {
                $row[$name] = if ($null -ne $case.Memory.$name) { Median ($group.Group | ForEach-Object { $_.Case.Memory.$name }) }
            }
            foreach ($name in 'InitPublishNs','CoordinatorNs','LifetimeNs','QueryNsPerProbe','CpuNsPerGroup') {
                $row[$name] = if ($null -ne $case.Work.$name) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.$name }) }
            }
            foreach ($name in 'GroupP95Ns','RequestP95Ns') {
                $row[$name] = if ($null -ne $case.Work.$name) { Median ($group.Group | ForEach-Object { $_.Case.Work.$name }) }
            }
            $row.ReferencePreserved = $case.Work.ReferencePreserved
            foreach ($kind in 'Priming','ObservationWork','PublicationMaintenance') {
                foreach ($name in 'Computations','Inspected','ChildHits','Checks','Hits','Misses','Evictions','RelativeReads','ComponentComputations') {
                    $row["$kind$name"] = if ($case.Work.$kind) { Median ($group.Group | ForEach-Object { $_.Case.Work.$kind.$name }) }
                }
            }
            foreach ($name in 'Snapshot','Root','SharedChildBacking') { $row["Identity$name"] = $case.Work.Identity.$name }
            foreach ($name in 'Proof','Stop','EarlierGap','RootTests','RootProbes','ChildTests','NodeVisits','ClipTests',
                'TerminalLoads','LocalSteps','OccupancyTests','AxisCalls','OctantsTested','OctantRejects') {
                $row[$name] = $case.Work.RayWork.$name
            }
            if ($g2cStudy) {
                foreach ($name in 'DirectoryBytes','Branches','CompactBranches','BranchSummaryBytes','MixedReferences',
                    'PackedTerminalGroups','PackedTerminals','PackedWordBytes','ArrayHeaders','NonemptyBases','Overrides','ManagedLiveBytes') {
                    $row[$name] = if ($null -ne $case.Memory.$name) { Median ($group.Group | ForEach-Object { $_.Case.Memory.$name }) }
                }
                $row.ConstructionNs = if ($case.Work.ConstructionNs) { Median ($group.Group | ForEach-Object { $_.Case.Work.ConstructionNs }) }
                foreach ($name in 'MixedReferencesWritten','PackedTerminalsWritten','CompactPayloadBytes') {
                    $row["Carve$name"] = $case.Work.Carve.$name
                    $row["Refill$name"] = $case.Work.Refill.$name
                }
                foreach ($name in 'NativeChildResolutions','NativeMixedReferences','NativePackedTerminals') {
                    $row[$name] = $case.Work.RayWork.$name
                }
            }
        }
        [pscustomobject]$row
        continue
    }
    if ($aggregateStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row = [ordered]@{
            Group = $first.Group; Backend = $first.Backend; Case = $case.Case; Axis = $case.Axis
            Runs = $runMedians.Count; Operations = $case.Operations; Checksum = $case.Checksum
            MedianNs = Median $runMedians; RunMinNs = $runMedians[0]; RunMaxNs = $runMedians[-1]
            SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * 0.9) - 1]
            MedianWithinRunRangePercent = Median $withinRunRange
            CompleteUs = (Median $runMedians) / 1000
            AllocatedBytes = Median ($group.Group | ForEach-Object { Median $_.Case.AllocatedBytesPerOp })
            LifecycleNs = $null; SetupNs = $null; SetupAllocatedBytes = $null; StageNs = $null; PublicationNs = $null
            OperationP50Ns = $null; OperationP95Ns = $null; OperationP99Ns = $null; CpuNsPerGroupIncludingSetup = $null
            Roots = $case.Work.Trace.Roots; BricksPerRoot = $case.Work.Trace.Bricks; Depth = $case.Work.Trace.Depth
            EditsPerPublication = $case.Work.Trace.Edits; Requests = $case.Work.Trace.Requests; CacheCapacity = $case.Work.Trace.Capacity
        }
        foreach ($field in @('CacheEntries', 'CacheBytes', 'PayloadBytes', 'IndexBytes', 'ScratchBytes', 'MandatoryAggregateBytes',
            'BackingBytes', 'HistoricalBytes', 'HeldRevisions')) {
            $row[$field] = if ($null -ne $case.Memory.$field) { Median ($group.Group | ForEach-Object { $_.Case.Memory.$field }) }
        }
        foreach ($field in @('Computations', 'Inspected', 'ChildHits', 'Checks', 'Hits', 'Misses', 'Evictions', 'DirtyWrites',
            'ComponentComputations', 'RelativeReads')) {
            $row[$field] = Median ($group.Group | ForEach-Object { $_.Case.Work.Timed.$field })
            $row["Setup$field"] = if ($first.Group -eq 'Y') { Median ($group.Group | ForEach-Object { $_.Case.Work.Priming.$field }) }
        }
        if ($first.Group -eq 'Y') {
            foreach ($field in @('SetupNs', 'SetupAllocatedBytes', 'StageNs', 'PublicationNs')) {
                $row[$field] = Median ($group.Group | ForEach-Object { Median $_.Case.Work.$field })
            }
            $row.LifecycleNs = Median ($group.Group | ForEach-Object { Median $_.Case.Work.LifetimeNs })
        } else {
            foreach ($pct in @('P50', 'P95', 'P99')) {
                $row["Operation${pct}Ns"] = Median ($group.Group | ForEach-Object { $_.Case.Work.$pct })
            }
            if ($case.Case -like 'parallel-*') {
                $row.CpuNsPerGroupIncludingSetup = Median ($group.Group | ForEach-Object { Median $_.Case.Work.CpuNsPerGroupIncludingSetup })
            }
        }
        [pscustomobject]$row
        continue
    }
    $row = [ordered]@{
        Group = $first.Group; Backend = $first.Backend; Case = $case.Case; Axis = $case.Axis
        Runs = $runMedians.Count; Operations = $case.Operations; Checksum = $case.Checksum
        MedianNs = Median $runMedians; RunMinNs = $runMedians[0]; RunMaxNs = $runMedians[-1]
        MedianWithinRunRangePercent = Median $withinRunRange
        AllocatedBytesPerOp = Median ($group.Group | ForEach-Object { Median $_.Case.AllocatedBytesPerOp })
        ResidentBricks = $case.Memory.ResidentBricks; OccupiedVoxels = $case.Memory.OccupiedVoxels
        ReservedMiB = $case.Memory.InternalSlots.ReservedBytes / 1MB
        WorkingSetMiB = Median ($group.Group | ForEach-Object { $_.Case.Memory.WorkingSetBytes / 1MB })
        ManagedLiveMiB = Median ($group.Group | ForEach-Object { $_.Case.Memory.ManagedLiveDeltaBytes / 1MB })
        BytesPerVoxel = $case.Memory.ReservedBytesPerVoxel
        ProofPercent = $null; VerifiedCandidates = $null; StageNs = $null; PublishNs = $null
        EditToVisibleNs = $null; QueryNsPerRay = $null; StageBytes = $null; PublishBytes = $null
        HistoricKiB = $null; RemovedKiB = $null; RebuiltBricks = $null
    }
    if ($case.Work.Outcomes) {
        $outcomes = $case.Work.Outcomes
        $row.ProofPercent = 100 * @($outcomes | Where-Object Proof -ne 'Unresolved').Count / $outcomes.Count
        $row.VerifiedCandidates = @($outcomes | Where-Object { $_.Proof -eq 'Unresolved' -and $_.Candidate }).Count
    }
    if ($case.Work.Results) {
        $results = $case.Work.Results
        $row.ProofPercent = 100 * @($results | Where-Object Occupancy -ne 'Unresolved').Count / $results.Count
    }
    if ($case.Work.Phases) {
        foreach ($name in @('StageNs', 'PublishNs', 'EditToVisibleNs', 'QueryNsPerRay', 'StageBytes', 'PublishBytes')) {
            $row[$name] = Median ($group.Group | ForEach-Object { Median $_.Case.Work.Phases.$name })
        }
        $row.HistoricKiB = $case.Work.Diagnostic.HistoricalExtraReservedBytes / 1KB
        $row.RemovedKiB = $case.Work.Diagnostic.ReservedBytesRecoveredOnRemoval / 1KB
        $row.RebuiltBricks = $case.Work.Diagnostic.BricksRebuiltPerPublication
    }
    if ($pageStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row.SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * 0.9) - 1]
        $row.Pages = $case.Memory.Pages
        $row.PageBranches = $case.Memory.PageBranches
        $row.CompactTerminals = $case.Memory.CompactTerminals
        $row.AvailabilityBytes = $case.Memory.AvailabilityBytes
        $row.PageBackingKiB = $case.Memory.InternalSlots.PageBackingBytes / 1KB
        $row.PageObjectsKiB = $case.Memory.InternalSlots.PageObjectEstimateBytes / 1KB
        $row.PagesWritten = $case.Work.Diagnostic.Incremental.PagesWritten
        $row.PageBytesWritten = $case.Work.Diagnostic.Incremental.PageBytesWritten
        $row.PageArraysReused = $case.Work.Diagnostic.Incremental.PageArraysReused
        $row.LookupBytes = $case.Work.LookupBytes
        $row.SlotBytes = $case.Work.SlotBytes
    }
    if ($publicationStudy) {
        $row.GroupHeadersKiB = $case.Memory.InternalSlots.GroupHeaderEstimateBytes / 1KB
        $diagnostic = $case.Work.Diagnostic
        foreach ($name in @('TerminalsChanged', 'PathsVisited', 'BranchGroupsWritten', 'TerminalGroupsWritten', 'BranchSlotsWritten',
            'TerminalSlotsWritten', 'ChangedMasks', 'UnchangedMasks', 'GroupsReused', 'BoundsNodesVisited')) {
            $row[$name] = $diagnostic.Incremental.$name
        }
        if ($diagnostic.Instrumented) {
            foreach ($name in $diagnostic.Instrumented.PSObject.Properties.Name) {
                $row[$name] = Median ($group.Group | ForEach-Object { $_.Case.Work.Diagnostic.Instrumented.$name })
            }
        } else {
            foreach ($name in @('StageLookupNs', 'StageTerminalNs', 'StagePendingNs', 'StageRootCopyNs', 'StageBricksCopied',
                'EditOrderingNs', 'LocalUpdateNs', 'SummaryNs', 'RootBoundsNs', 'DirectoryCopyNs', 'SnapshotScanNs',
                'DirectoryRootsCopied', 'GlobalRootsScanned')) {
                $row[$name] = $null
            }
        }
    }
    if ($directoryStudy) {
        $occupancy = $case.Memory.DirectoryOccupancy
        $row.Roots = $case.Memory.Roots
        $row.PartitionSlots = $occupancy.Slots
        $row.NonemptyPartitions = $occupancy.Nonempty
        $row.SmallestPartition = $occupancy.Smallest
        $row.LargestPartition = $occupancy.Largest
        $row.DirectoryTableBytes = $case.Memory.InternalSlots.DirectoryTableBytes
        $row.PartitionEstimateBytes = $case.Memory.InternalSlots.DirectoryPartitionEstimateBytes
        foreach ($name in @('EntriesCopied', 'EntrySlotBytesCopied', 'ReferencesCopied', 'PartitionsChanged',
            'PartitionsShared', 'PartitionRootsScanned', 'GlobalPartitionSummariesScanned')) {
            $row[$name] = $case.Work.Diagnostic.Directory.$name
        }
        foreach ($name in @('RootLookupNs', 'RootReplaceNs', 'DirectorySummaryNs', 'SnapshotCreateNs')) {
            if (!$row.Contains($name)) { $row[$name] = $null }
        }
        $row.RemovalNs = if ($case.Work.RemovalNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RemovalNs }) }
        $row.RestorationNs = if ($case.Work.RestorationNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RestorationNs }) }
        foreach ($name in @('ManagedReclaimedAfterReleaseBytes', 'MaxSampledStageManagedIncreaseBytes',
            'MaxSampledPostPublishManagedIncreaseBytes')) {
            $row[$name] = if ($case.Work.Diagnostic) { Median ($group.Group | ForEach-Object { $_.Case.Work.Diagnostic.$name }) }
        }
    }
    if ($pathStudy) {
        $row.PhysicalNodes = $case.Memory.Nodes
        $row.OmittedNodes = $case.Memory.OmittedNodes
        $row.CompressedPaths = $case.Memory.CompressedPaths
        $row.PathLogicalLevels = $case.Memory.PathLogicalLevels
        $row.PathDescriptorBytes = $case.Memory.PathDescriptorBytes
        $row.ChainLength = $case.Memory.Chains.LongestLogicalRun
        $row.UnarySteps = $case.Memory.Chains.UnarySteps
        $row.CompressibleDescriptors = $case.Memory.Chains.CompressibleDescriptors
        $row.ChainHistogram = if ($case.Memory.Chains) { $case.Memory.Chains.PathsByLogicalLength -join '|' }
        $row.RayNodeVisits = $case.Work.Tree.NodeVisits
        $row.RayLogicalChildTests = $case.Work.Tree.ChildTests
        $row.RayPathDescriptors = $case.Work.Tree.Paths
        $row.RayPathSteps = $case.Work.Tree.LogicalPathSteps
        $row.RayBoxClips = $case.Work.Tree.ClipTests
        $row.PathSplits = $case.Work.Diagnostic.Incremental.PathSplits
        $row.PathMerges = $case.Work.Diagnostic.Incremental.PathMerges
        $row.RemovalNs = if ($case.Work.RemovalNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RemovalNs }) }
        $row.RestorationNs = if ($case.Work.RestorationNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RestorationNs }) }
        foreach ($name in @('ManagedReclaimedAfterReleaseBytes','MaxSampledPostPublishManagedIncreaseBytes')) {
            $row[$name] = if ($case.Work.Diagnostic) { Median ($group.Group | ForEach-Object { $_.Case.Work.Diagnostic.$name }) }
        }
    }
    if ($rootStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row.SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * 0.9) - 1]
        $row.Roots = $case.Memory.Roots
        $row.IndexBytes = $case.Memory.InternalSlots.RootIndexBytes
        $row.IndexHeaders = $case.Memory.InternalSlots.RootIndexHeaders
        $row.TerminalBytes = $case.Memory.InternalSlots.TerminalBytes
        $row.IndexHistoryKiB = if ($case.Work.Diagnostic) { $case.Work.Diagnostic.HistoricalIndexBytes / 1KB }
        $row.QueriesPerPublication = $case.Work.QueriesPerPublication
        $row.RemovalNs = if ($case.Work.RemovalNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RemovalNs }) }
        $row.RestorationNs = if ($case.Work.RestorationNs) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.RestorationNs }) }
        foreach ($name in @('RootIndexNs','RootIndexAllocatedBytes','RootIndexNodesBuilt','RootMembershipChanges')) {
            $row[$name] = if ($case.Work.Construction) { Median ($group.Group | ForEach-Object { $_.Case.Work.Construction.$name }) }
                elseif ($case.Work.Diagnostic) { Median ($group.Group | ForEach-Object { $_.Case.Work.Diagnostic.Instrumented.$name }) }
        }
        foreach ($name in @('RootTests','RootProbes','MissingRoots','IndexVisits','IndexCandidates','SkippedRoots',
            'SkippedParameter','UsedRootIndex','NodeVisits','ChildTests','TerminalLoads','LocalSteps')) { $row[$name] = $case.Work.Tree.$name }
        $row.RootLookupDiagnosticNs = if ($case.Work.Tree) { Median ($group.Group | ForEach-Object { $_.Case.Work.Tree.RootLookupDiagnosticNs }) }
        $row.EmptyParameter = $case.Work.EmptyParameter
        $row.Proof = $case.Work.Result.Proof
        $row.Stop = $case.Work.Result.Stop
        $row.EarlierGap = $case.Work.Result.EarlierGap
        foreach ($name in @('ManagedReclaimedAfterReleaseBytes','MaxSampledStageManagedIncreaseBytes','MaxSampledPostPublishManagedIncreaseBytes')) {
            $row[$name] = if ($case.Work.Diagnostic) { Median ($group.Group | ForEach-Object { $_.Case.Work.Diagnostic.$name }) }
        }
    }
    if ($uniformStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row.SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * .9) - 1]
        foreach ($name in @('OccupiedCells','RepresentedCells','UnavailableCells','Roots','Descriptors','Terminals','UniformSlots',
                'NonemptyBases','Overrides','PhysicalBytes','TheoreticalAllRootPayloadBytes')) { $row[$name] = $case.Memory.$name }
        foreach ($name in @('RootTests','NodeVisits','ChildTests','ClipTests','TerminalLoads','LocalSteps','Queries','Edits','Retained','HistoricalBytes','CurrentBytes')) {
            $row[$name] = $case.Work.$name
        }
        foreach ($name in @('Carve','Refill')) {
            foreach ($counter in @('BranchesWritten','SlotsWritten','TerminalsWritten','Splits','Collapses','RedundantOverridesRemoved','DirectoryEntriesCopied')) {
                $row["$name$counter"] = $case.Work.$name.$counter
            }
        }
        foreach ($name in @('StagingPeakBytes','PostPublishPeakBytes','ReclaimedBytes','FirstNs')) {
            $row[$name] = if ($null -ne $case.Work.$name) { Median ($group.Group | ForEach-Object { $_.Case.Work.$name }) }
        }
        foreach ($name in @('RemovalNs','RestorationNs')) {
            $row[$name] = if ($case.Work.$name) { Median ($group.Group | ForEach-Object { Median $_.Case.Work.$name }) }
        }
        foreach ($name in @('StageNs','PublishNs')) {
            if ($case.Work.$name) { $row[$name] = Median ($group.Group | ForEach-Object { Median $_.Case.Work.$name }) }
        }
        $row.Proof = if ($case.Work.Result) { $case.Work.Result.Proof } else { $case.Work.Proof }
        $row.Stop = if ($case.Work.Result) { $case.Work.Result.Stop } else { $case.Work.Stop }
        $row.CandidatePresent = if ($case.Work.Result) { $null -ne $case.Work.Result.Candidate }
    }
    if ($traversalStudy) {
        $samples = @($group.Group | ForEach-Object { $_.Case.NsPerOp } | Sort-Object)
        $row.SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * .9) - 1]
        $row.RaysPerBatch = $case.Work.RaysPerBatch
        $row.BatchNsPerRay = if ($row.RaysPerBatch) { $row.MedianNs / $row.RaysPerBatch }
        $row.BatchMraysPerSecond = if ($row.BatchNsPerRay -gt 0) { 1000 / $row.BatchNsPerRay }
        $row.WorkingBytes = $case.Work.WorkingBytes
        foreach ($name in @('Strategy','RootTests','RootProbes','IndexVisits','ChildTests','ClipTests','NodeVisits','TerminalLoads','Paths',
            'ActualFine','ScalarFine','OccupancyTests','OctantRejects','OctantsTested','PlaneSteps','AxisCalls','MovingCalls',
            'CandidateMask','RejectedOctants','DirectoryProbes','OccupancyLoads','TableBytes','LookupBytes','SlotBytes',
            'ReciprocalDifferences','IncrementDifferences','EqualDividedTies','LostTies','SignsBytes','PreparedBytes','StepperBytes','RowBytes','ChildBytes')) {
            $row[$name] = $case.Work.$name
        }
        $row.LookupInstrumentedNs = if ($null -ne $case.Work.LookupInstrumentedNs) { Median ($group.Group | ForEach-Object { $_.Case.Work.LookupInstrumentedNs }) }
        $row.Proof = $case.Work.Result.Proof
        $row.Stop = $case.Work.Result.Stop
        $row.CaseIndex = @{ 'axis-first' = 1; 'axis-last' = 2; 'axis-row-miss' = 3; 'diagonal-last' = 4; 'diagonal-octant-miss' = 5 }[$case.Case]
        $row.CaseLabel = @{ 'axis-first' = 'Axis first'; 'axis-last' = 'Axis late'; 'axis-row-miss' = 'Axis miss';
            'diagonal-last' = 'Diagonal late'; 'diagonal-octant-miss' = 'Octant miss' }[$case.Case]
    }
    if ($columnStudy) {
        $record = $case.Memory.InternalSlots
        foreach ($field in 'ParentRecords','ParentRecordBytes','ParentNumericBytes','ParentReferenceBytes','NodeBytes','TerminalBytes',
            'GroupHeaderEstimateBytes','PageObjectEstimateBytes','ReservedBytes') {
            $row[$field] = $record.$field
        }
        foreach ($field in 'PrimaryPayloadBytes','ScratchBytes','MandatoryBytes','DescriptorBytesPerNode','ReservedBytesPerResidentBrick') {
            $row[$field] = $case.Memory.$field
        }
        foreach ($field in 'Roots','Children','Possible','Checked','Refreshed','Reused','CopiedBytes','BytesCopied','BytesRead',
            'NumericBytes','Blocks','ChildHits','Computations','Checks','Evictions','RootsCopied','ChildSlotsCopied','ColumnBytes') {
            $row[$field] = $case.Work.$field
        }
        $row.EstimatedGBPerSecond = if ($case.Work.BytesCopied) { $case.Work.BytesCopied / $row.MedianNs }
            elseif ($case.Work.CopiedBytes) { $case.Work.CopiedBytes / $row.MedianNs }
        $row.ColumnsReused = $case.Work.Diagnostic.Incremental.PageArraysReused
        $row.BackingBytesWritten = $case.Work.Diagnostic.Incremental.PageBytesWritten
        $row.CurrentTrackedBytes = $case.Work.Diagnostic.CurrentReservedBytes
        $row.HistoricalTrackedBytes = $case.Work.Diagnostic.HistoricalExtraReservedBytes
        $row.SampledStagingBytes = $case.Work.Diagnostic.MaxSampledStageManagedIncreaseBytes
        $row.SampledPublishingBytes = $case.Work.Diagnostic.MaxSampledPostPublishManagedIncreaseBytes
        $row.ManagedReclaimedBytes = $case.Work.Diagnostic.ManagedReclaimedAfterReleaseBytes
    }
    if ($g1Study -or $g2aStudy) {
        $row.Roots = $case.Memory.Roots
        $row.PointsPerPublication = $case.Work.PointsPerPublication
        $row.RaysPerPublication = $case.Work.RaysPerPublication
        $row.EditsPerPublication = $case.Work.Edits
        $row.RetainedRevisions = $case.Work.Retained
        $row.TrackedBytes = if ($record) { $record.ReservedBytes + $record.GroupHeaderEstimateBytes + $record.PageObjectEstimateBytes }
        $row.PeakProcessWorkingSetMiB = Median ($group.Group | ForEach-Object { $_.PeakWorkingSetBytes / 1MB })
        foreach ($name in @('RootTests','RootProbes','ChildTests','NodeVisits','ClipTests','TerminalLoads','Paths','LogicalPathSteps',
            'MasksUsed','ActualFine','OccupancyTests','OctantRejects','OctantsTested','AxisCalls','MovingCalls','LookupInstrumentedNs')) {
            $row[$name] = if ($case.Work.Tree) { $case.Work.Tree.$name } else { $case.Work.$name }
        }
        foreach ($name in @('RootIndexNs','RootIndexAllocatedBytes','RootIndexNodesBuilt','RootMembershipChanges')) {
            if ($case.Work.Construction) { $row[$name] = Median ($group.Group | ForEach-Object { $_.Case.Work.Construction.$name }) }
        }
        foreach ($name in @('DirectoryCopyNs','DirectoryReplaceNs','LocalUpdateNs')) {
            if (!$row.Contains($name)) { $row[$name] = $null }
            if ($case.Work.Construction) { $row[$name] = Median ($group.Group | ForEach-Object { $_.Case.Work.Construction.$name }) }
        }
        $row.CacheBytes = $case.Work.Bytes
        $row.Inspected = $case.Work.Inspected
        foreach ($name in @('SetupStageNs','FirstPublishNs','FirstReadNs')) {
            $row[$name] = if ($case.Work.$name) { Median ($group.Group | ForEach-Object { $_.Case.Work.$name }) }
        }
    }
    if ($g2aStudy) {
        $row.TrackedBytes = $case.Memory.InternalSlots.ReservedBytes
        $row.TrackingHeadersEstimateBytes = $case.Memory.InternalSlots.GroupHeaderEstimateBytes
        $row.ColumnPrefixBytes = $case.Memory.InternalSlots.ColumnPrefixBytes
        $row.ParentNumericBytes = $case.Memory.InternalSlots.ParentNumericBytes
        $row.ParentReferenceBytes = $case.Memory.InternalSlots.ParentReferenceBytes
        $row.PeakProcessMiB = Median ($group.Group | ForEach-Object { $_.PeakWorkingSetBytes / 1MB })
        foreach ($name in 'PrefixMisses','ReplayedPathSteps','PathEndpoints') { $row[$name] = $case.Work.Tree.$name }
        foreach ($name in 'VirtualHeadsExpanded','ScratchBranchSlots') { $row[$name] = $case.Work.Diagnostic.Incremental.$name }
    }
    if ($g2bStudy) {
        $row.PageInternalBranches = $case.Memory.InternalSlots.PageInternalBranches
        $row.PageInternalUnaryBranches = $case.Memory.InternalSlots.PageInternalUnaryBranches
        $row.PagePrefixBindings = $case.Work.Diagnostic.Incremental.PagePrefixBindings
        if ($case.Work.Tree) { $row.TerminalLoads = $case.Work.Tree.TerminalLoads }
    }
    [pscustomobject]$row
}
$rows | Export-Csv -LiteralPath (Join-Path $outputPath 'summary.csv') -NoTypeInformation -Encoding UTF8
if ($CsvOnly) { return }

# Windows PowerShell's .NET Framework chart control provides repeatable local PNGs without extra packages.
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$colors = @{ BrickGrid = '#2662a8'; Octree = '#b95319'; Wide64 = '#13866a'
    OctreeIncremental = '#d3830e'; Wide64Incremental = '#6550ad' }
$names = @{ BrickGrid = 'Brick grid'; Octree = 'Octree rebuild'; Wide64 = '64-tree rebuild'
    OctreeIncremental = 'Octree incremental'; Wide64Incremental = '64-tree incremental' }
$plotBackends = @('BrickGrid', 'Octree', 'Wide64')
if ($publicationStudy) { $plotBackends += @('OctreeIncremental', 'Wide64Incremental') }
if ($pageStudy) {
    $plotBackends = @('BrickGrid', 'Wide64', 'Wide64Incremental', 'Wide64Page1', 'Wide64Page2', 'Wide64Page2Entries')
    $colors.Wide64Page1 = '#8c5077'
    $colors.Wide64Page2 = '#c56814'
    $colors.Wide64Page2Entries = '#555e6c'
    $names.Wide64Page1 = '64-tree one level'
    $names.Wide64Page2 = '64-tree two levels'
    $names.Wide64Page2Entries = '64-tree two levels, entries'
}

if ($directoryStudy) {
    $plotBackends = @('BrickGrid','Wide64','Wide64Page2','Wide64Page2Hash64','Wide64Page2Hash256','Wide64Page2Spatial256')
    $colors.Wide64Page2Hash64 = '#7b58a2'
    $colors.Wide64Page2Hash256 = '#c04658'
    $colors.Wide64Page2Spatial256 = '#2b89a2'
    $names.Wide64Page2Hash64 = '64-tree pages, hash 64'
    $names.Wide64Page2Hash256 = '64-tree pages, hash 256'
    $names.Wide64Page2Spatial256 = '64-tree pages, spatial 256'
}

if ($pathStudy) {
    $plotBackends = @('OctreeIncremental','OctreeCompressed','Wide64Incremental','Wide64Compressed')
    $colors.OctreeCompressed = '#a14d57'
    $colors.Wide64Compressed = '#2c8194'
    $names.OctreeIncremental = 'Octree siblings'
    $names.Wide64Incremental = '64-tree siblings'
    $names.OctreeCompressed = 'Octree compressed'
    $names.Wide64Compressed = '64-tree compressed'
}

if ($rootStudy) {
    $plotBackends = @($workers | Select-Object -ExpandProperty Backend -Unique | Sort-Object)
    foreach ($backend in $plotBackends) {
        $mode = if ($backend.EndsWith('Bvh')) { 'Median BVH' } elseif ($backend.EndsWith('Upper')) { 'Spatial midpoint' } else { 'Root DDA' }
        $names[$backend] = $mode
        $colors[$backend] = @{ 'Root DDA' = '#2662a8'; 'Median BVH' = '#a14d57'; 'Spatial midpoint' = '#13866a' }[$mode]
    }
}

if ($uniformStudy) {
    $plotBackends = @('OctreeIncremental','UniformSplit','UniformOverlay')
    $names.OctreeIncremental = 'Explicit octree'
    $names.UniformSplit = 'Split uniform'
    $names.UniformOverlay = 'Inherited overrides'
    $colors.UniformSplit = '#a14d57'
    $colors.UniformOverlay = '#13866a'
}

if ($traversalStudy) {
    $plotBackends = @($workers | Select-Object -ExpandProperty Backend -Unique | Sort-Object)
    $paints = @{ Scalar = '#2662a8'; Signs = '#aa8627'; Bits = '#8053a5'; Rows = '#168671'; Octants = '#a74d58'; Tables = '#625e73'; Combined = '#ce6a2e' }
    $labels = @{ Scalar = 'Scalar'; Signs = 'Prepared signs'; Bits = 'Moving Morton'; Rows = 'Axis rows'; Octants = 'Octant rejection'; Tables = 'Child tables'; Combined = 'Combined' }
    foreach ($variant in $plotBackends) {
        $mode = ($variant -split '\+')[1]
        $names[$variant] = $labels[$mode]
        $colors[$variant] = $paints[$mode]
    }
}

function Save-Plot($name, $title, $xTitle, $yTitle, $series, [switch]$LogX, [switch]$LogY, [switch]$Percent) {
    if (@($series | Where-Object { $_.Rows.Count -gt 0 }).Count -eq 0) { return }
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1080
        $chart.Height = 600
        $chart.AntiAliasing = 'All'
        $chart.TextAntiAliasingQuality = 'High'
        $chart.BackColor = [Drawing.Color]::White
        $area = $chart.ChartAreas.Add('data')
        $area.AxisX.Title = $xTitle
        $area.AxisY.Title = $yTitle
        $area.AxisX.IsLogarithmic = $LogX.IsPresent
        $area.AxisY.IsLogarithmic = $LogY.IsPresent
        if ($aggregateStudy -and $xTitle -eq 'Aggregate requests per publication') {
            $area.AxisX.Minimum = 0
            $area.AxisX.Interval = 4
        }
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        foreach ($axis in @($area.AxisX, $area.AxisY)) {
            $axis.TitleFont = [Drawing.Font]::new('Segoe UI', 12)
            $axis.LabelStyle.Font = [Drawing.Font]::new('Segoe UI', 10)
            $axis.LabelStyle.Format = '0.###'
        }
        if ($Percent) { $area.AxisY.Minimum = 0; $area.AxisY.Maximum = 100 }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI', 18, [Drawing.FontStyle]::Bold)
        $legend = $chart.Legends.Add('series')
        $legend.Docking = 'Bottom'
        $legend.Font = [Drawing.Font]::new('Segoe UI', 11)
        foreach ($item in $series) {
            if (!$item.Rows.Count) { continue }
            $line = $chart.Series.Add($item.Label)
            $line.ChartType = 'Line'
            $line.BorderWidth = 3
            $line.BorderDashStyle = if ($item.Dashed) { 'Dash' } else { 'Solid' }
            $line.MarkerStyle = 'Circle'
            $line.MarkerSize = 7
            $line.Color = [Drawing.ColorTranslator]::FromHtml($colors[$item.Backend])
            foreach ($point in $item.Rows | Sort-Object -Property $item.X) {
                $pos = $line.Points.AddXY([double]$point.($item.X), [double]$point.($item.Y))
                if ($item.LabelField) {
                    $line.Points[$pos].AxisLabel = $point.($item.LabelField)
                    $area.AxisX.Interval = 1
                }
            }
        }
        $chart.SaveImage((Join-Path $outputPath "$name.png"), 'Png')
    } finally {
        $chart.Dispose()
    }
}

function Series($group, $cases, $x, $y) {
    foreach ($backend in $plotBackends) {
        for ($i = 0; $i -lt $cases.Count; $i++) {
            $case = $cases[$i]
            $name = if ($publicationStudy -or $uniformStudy) { $names[$backend] } else { $backend }
            $label = if ($cases.Count -eq 1) { $name } else { "$name $case" }
            @{ Backend = $backend; Label = $label; Dashed = $i -gt 0; X = $x; Y = $y
                Rows = @($rows | Where-Object { $_.Group -eq $group -and $_.Backend -eq $backend -and $_.Case -match ("^(?:" + $case + ")$") }) }
        }
    }
}

if ($g2aStudy) {
    $palette = @('#2662a8','#b95319','#13866a','#8053a5','#ad4553','#65677b','#487a99','#977a21','#575ba6')
    $all = @($workers.Backend | Sort-Object -Unique)
    $labels = @{ Sibling = 'Sibling rows'; Compressed = 'Compressed siblings'; ParentPacked = 'Packed SoA rows'
        ParentPackedPoints = 'Packed SoA direct'; ParentHybridFields = 'Sparse hybrid'; ParentHybridSingle = 'Sparse hybrid singleton'
        ParentCompressed = 'Compressed SoA'; ParentCompressedSingle = 'Compressed SoA singleton'; TwoLevels = 'Compact pages'
        UpperCompressedPages = 'Upper-compressed pages' }
    for ($i = 0; $i -lt $all.Count; $i++) {
        $variant = $all[$i]
        $parts = $variant -split '\+'
        $names[$variant] = (@($labels[$parts[1]]) + @($parts[2..4] | Where-Object { $_ -notin 'Flat','Dda','Scalar' })) -join ' + '
        $colors[$variant] = $palette[$i % $palette.Length]
    }
    $plotBackends = @($all | Where-Object { $_ -match '\+(Sibling|Compressed|ParentPackedPoints|ParentHybridSingle|ParentCompressedSingle|TwoLevels|UpperCompressedPages)\+Flat\+Dda\+Scalar$' })
    Save-Plot 'sparse-depth-point' 'Point access through a one-brick root' 'Logical depth' 'Latency (ns)' (Series AO @('resident-point') Axis MedianNs)
    Save-Plot 'sparse-depth-nodes' 'Allocated descriptors in the sparse-depth fixture' 'Logical depth' 'Physical nodes across two roots' (Series AO @('resident-point') Axis PhysicalNodes)
    Save-Plot 'sparse-depth-ray' 'Exact late hit in a sparse root' 'Logical depth' 'Latency (ns/ray)' (Series AO @('resident-late-hit') Axis MedianNs)
    Save-Plot 'rank-fanout' 'Mask scan at a parent with sparse descendants' 'Populated child slots' 'Latency (ns per scan)' (Series AP @('sparse-scan') Axis MedianNs)
    Save-Plot 'rank-fork' 'Split and re-condense amid mixed child endpoints' 'Populated child slots' 'Latency (ns/publication)' (Series AP @('mixed-fork-complete') Axis MedianNs)
    if ($g2bStudy) {
        Save-Plot 'seam-edit' 'Split and re-condense above the page seam' 'Logical depth' 'Latency (ns/publication)' (Series AQ @('seam-branches64-held8') Axis MedianNs)
        Save-Plot 'seam-history' 'Unique history across eight held views after seam edits' 'Logical depth' 'Tracked bytes' (Series AQ @('seam-branches64-held8') Axis HistoricalTrackedBytes)
        Save-Plot 'bound-page-scan' 'Terminal scan after binding the page' 'Internal branch rows' 'Latency (ns per scan)' (Series AR @('page-terminal-words') Axis MedianNs)
    }
    Save-Plot 'sparse-population' 'Shuffled points across sparse roots' 'Resident roots (log)' 'Latency (ns/point)' (Series AF @('growth-shuffled-point') Axis MedianNs) -LogX
    Save-Plot 'retained-history' 'Additional backing retained across eight published views' 'Resident roots (log)' 'Tracked history bytes' (Series AF @('growth-edit-hold8') Axis HistoricalTrackedBytes) -LogX
    Save-Plot 'complete-scattered' 'Complete scattered edit and ray workload' 'Rays per edit (log)' 'Latency (ns/publication, log)' (Series AI @('long-scattered-batch16') Axis MedianNs) -LogX -LogY
    $dense = @(Series I @('coherent-point|shuffled-point|shuffled-ray') Step MedianNs)
    $probe = @{ 'coherent-point' = @(1,'Coherent point'); 'shuffled-point' = @(2,'Shuffled point'); 'shuffled-ray' = @(3,'Shuffled ray') }
    foreach ($item in $dense) {
        $item.LabelField = 'Caption'
        $item.Rows = @($item.Rows | ForEach-Object { [pscustomobject]@{
            Step = $probe[$_.Case][0]; Caption = $probe[$_.Case][1]; MedianNs = $_.MedianNs
        } })
    }
    Save-Plot 'dense-resident' 'Access across the full resident fixture' 'Access pattern' 'Latency (ns/op)' $dense
    Write-Output $outputPath
    return
}

if ($g1Study) {
    $palette = @('#2662a8','#b95319','#13866a','#8053a5','#ad4553','#65677b','#487a99','#977a21')
    $all = @($workers.Backend | Sort-Object -Unique)
    for ($i = 0; $i -lt $all.Count; $i++) {
        $variant = $all[$i]
        $parts = $variant -split '\+'
        $names[$variant] = ($parts[1..4] | Where-Object { $_ -notin 'Flat','Dda','Scalar' }) -join ' + '
        $colors[$variant] = $palette[$i % $palette.Length]
    }
    $plotBackends = @($all | Where-Object { $_ -match '\+(Sibling|TwoLevels|ParentPackedPoints)\+' })
    Save-Plot 'fixed-edit-growth' 'Fixed local edit and eight held readers' 'Resident roots (log)' 'Latency (ns/publication, log)' (Series AF @('growth-edit-hold8') Axis MedianNs) -LogX -LogY
    $mix = @(Series AF @('growth-mixed-p\d+-r\d+') RaysPerPublication MedianNs)
    foreach ($item in $mix) { $item.Rows = @($item.Rows | Where-Object Axis -eq 1024) }
    Save-Plot 'point-ray-mix' '64 probes per edit at 1,024 roots' 'Rays out of 64 probes' 'Latency (ns/publication, log)' $mix -LogY
    $plotBackends = @($all | Where-Object { $_ -match '\+(Sibling|Compressed)\+' })
    Save-Plot 'routing-composition' 'Late hit across sparse root gaps' 'Nominal root widths (log)' 'Latency (ns/ray, log)' (Series N @('late-hit') Axis MedianNs) -LogX -LogY
    Save-Plot 'membership-composition' 'Membership change with 8 held versions' 'Background roots (log)' 'Latency (ns/publication, log)' (Series P @('single-membership') Axis EditToVisibleNs) -LogX -LogY
    $plotBackends = @($all | Where-Object { $_ -match '\+(TwoLevels|ParentPackedPoints|ParentPackedFields)\+Flat\+Dda\+(Scalar|Combined)$' })
    $rays = @(Series V @('short-miss-Closest|wide-miss-Closest|fragmented-diagonal-Closest|long-root-miss-Closest') ScenarioIndex MedianNs)
    $scenario = @{ 'short-miss-Closest' = @(1,'Short miss'); 'wide-miss-Closest' = @(2,'Wide miss')
        'fragmented-diagonal-Closest' = @(3,'Fragmented diagonal'); 'long-root-miss-Closest' = @(4,'Long miss') }
    foreach ($item in $rays) {
        $item.LabelField = 'Caption'
        $item.Rows = @($item.Rows | ForEach-Object {
            [pscustomobject]@{ ScenarioIndex = $scenario[$_.Case][0]; Caption = $scenario[$_.Case][1]; MedianNs = $_.MedianNs }
        })
    }
    Save-Plot 'traversal-composition' 'Scalar and combined bit traversal by backing' 'Ray case' 'Latency (ns/ray, log)' $rays -LogY
    $plotBackends = @($all | Where-Object { $_ -match '\+(Sibling|ParentHybridFields|ParentHybridSingle)\+' })
    Save-Plot 'sparse-history' 'Sparse or mixed worlds with eight held views' 'Resident roots (log)' 'Tracked history bytes (log)' (Series AF @('growth-edit-hold8') Axis HistoricalTrackedBytes) -LogX -LogY
    $plotBackends = $all
    Save-Plot 'long-scattered-composition' 'Complete trace with 16 scattered edits' 'Rays per edit (log)' 'Latency (ns/publication, log)' (Series AI @('long-scattered-batch16') Axis MedianNs) -LogX -LogY
    Write-Output $outputPath
    return
}

if ($columnStudy) {
    $colors.ColumnsSibling = '#526580'
    $colors.ColumnsSeparate = '#b95319'
    $colors.ColumnsCombined = '#13866a'
    $colors.ColumnsTiled = '#8053a5'
    $colors.ColumnsPage = '#2662a8'
    $colors.ColumnsHybrid = '#b74953'
    $backing = [ordered]@{ Sibling = @('Sibling arrays','ColumnsSibling'); ParentSeparate = @('Separate SoA','ColumnsSeparate');
        ParentPacked = @('Packed SoA','ColumnsCombined'); ParentTiled = @('AoSoA','ColumnsTiled');
        TwoLevels = @('Two-level pages','ColumnsPage'); ParentHybrid = @('Sparse hybrid','ColumnsHybrid') }
    if ($workers[0].Group -eq 'AD') {
        $methods = [ordered]@{ addresses = @('Address resolution','ColumnsSibling'); indexed = @('Parent-local indexed','ColumnsSeparate');
            segmented = @('Direct segmented','ColumnsCombined'); 'copy-one' = @('Copy one block','ColumnsTiled');
            'gather-process' = @('Gather and process','ColumnsPage') }
        $consumers = foreach ($method in $methods.Keys) {
            @{ Backend = $methods[$method][1]; Label = $methods[$method][0]; X = 'Axis'; Y = 'MedianNs'
                Rows = @($rows | Where-Object Case -eq "dense64-$method") }
        }
        Save-Plot 'prepared-processing' 'Complete numeric consumption' 'Prepared 64-sample blocks (log)' 'Latency (ns per pass, log)' $consumers -LogX -LogY
        $refresh = [ordered]@{ 'Snapshot-Stable' = @('Snapshot identity','ColumnsSibling'); 'Parent-Stable' = @('Parent identity','ColumnsSeparate');
            'Child-Stable' = @('Child identity','ColumnsTiled'); 'Column-Stable' = @('Column identity','ColumnsCombined');
            segmented = @('Direct segmented','ColumnsPage') }
        $strategies = foreach ($policy in $refresh.Keys) {
            @{ Backend = $refresh[$policy][1]; Label = $refresh[$policy][0]; X = 'Axis'; Y = 'MedianNs'
                Rows = @($rows | Where-Object Case -eq "refresh-one-$policy") }
        }
        Save-Plot 'selective-refresh' 'One changed column plus reduction' 'Prepared blocks (log)' 'Latency (ns per pass, log)' $strategies -LogX -LogY
    } else {
        function ColumnSeries($match, $metric) {
            foreach ($mode in $backing.Keys) {
                @{ Backend = $backing[$mode][1]; Label = $backing[$mode][0]; X = 'Axis'; Y = $metric
                    Rows = @($rows | Where-Object { $_.Backend -eq "Wide64+$mode" -and $_.Case -eq $match }) }
            }
        }
        Save-Plot 'parent-mask-scan' '64-tree presence-column scan' 'Populated child branches (log)' 'Latency (ns per parent)' (ColumnSeries 'mask-one-r256' MedianNs) -LogX
        Save-Plot 'parent-terminal-reads' '64-tree terminal probes across 256 roots' 'Populated child branches (log)' 'Latency (ns per query)' (ColumnSeries 'terminal-random-r256' MedianNs) -LogX
        Save-Plot 'column-mixed-edits' '64-tree short mixed trace' 'Rays per edit (log)' 'Latency (ns per publication, log)' (ColumnSeries 'local-batch16' MedianNs) -LogX -LogY
        if ($g0Study) {
            $backing = [ordered]@{ Sibling = @('Sibling arrays','ColumnsSibling'); ParentPacked = @('Packed rows','ColumnsCombined');
                ParentPackedFields = @('Packed field reader','ColumnsPage'); ParentPackedPoints = @('Direct points only','ColumnsSeparate');
                ParentTiled = @('Tiled scalar rows','ColumnsTiled'); ParentTiledFields = @('Direct tiled fields','ColumnsHybrid') }
            Save-Plot 'prepared-field-scan' 'Presence masks by reader and layout' 'Populated child branches (log)' 'Latency (ns per parent, log)' (ColumnSeries 'mask-one-r256' MedianNs) -LogX -LogY
            Save-Plot 'direct-point-lookup' 'Terminal probes by reader and layout' 'Populated child branches (log)' 'Latency (ns per probe)' (ColumnSeries 'terminal-random-r256' MedianNs) -LogX
            Save-Plot 'reader-mixed-workload' '64-tree long scattered edit and ray trace' 'Rays per edit (log)' 'Latency (ns per publication, log)' (ColumnSeries 'long-scattered-batch16' MedianNs) -LogX -LogY
        }
    }
    Write-Output $outputPath
    return
}

if ($g2Study) {
    $palette = @('#2662a8','#b95319','#13866a','#8053a5','#ad4553','#65677b','#487a99','#977a21')
    function Native-Series($variants, $pattern, $x, $y, $match = $null) {
        for ($i = 0; $i -lt $variants.Count; $i++) {
            $key = $variants[$i]
            $colors[$key] = $palette[$i % $palette.Length]
            $label = (($key -split '\+')[0..2] | Where-Object { $_ -notin 'Scalar','None' }) -join ' + '
            if ($match) { $label = ($key -split '\+')[2..3] -join ' / ' }
            if ($g2cStudy) {
                $label = $label -replace 'OverlayMaskSummary','Slots' -replace 'OverlayCompactMaskSummary','Compact branch' -replace 'OverlayPackedMaskSummary','Packed terminal'
            }
            @{ Backend = $key; Label = $label; X = $x; Y = $y
                Rows = @($rows | Where-Object { $_.Backend -eq $key -and $_.Case -match $pattern -and (!$match -or (& $match $_)) }) }
        }
    }
    if ($g2cStudy) {
        $core = @('OverlayMaskSummary','OverlayCompactMaskSummary','OverlayPackedMaskSummary' | ForEach-Object { "$_+Scalar+None+1024" })
        $leaders = $core + @('OctreeIncremental+Scalar+None+1024','WideSibling+Scalar+None+1024',
            'WideSoa+Scalar+None+1024','WidePagesFlat+Scalar+None+1024')
        switch ($rows[0].Group) {
            'AJ' {
                Save-Plot 'mutation-scattered' 'Scattered edits' 'Edits per publication (log)' 'Edit to visible (microseconds, log)' (Native-Series $core '^scatter-sweep$' Axis EditToVisibleUs) -LogX -LogY
                Save-Plot 'history-depth' 'Native history across eight held views' 'Lattice depth' 'Unique historical backing (B)' (Native-Series $core '^single-depth$' Axis HistoricalBytes)
            }
            'AK' {
                $series = @(Native-Series $leaders '^(early|late|long-terminal-miss)-Closest$' Order CompleteUs)
                $indices = @{ early = 1; late = 2; 'long-terminal-miss' = 3 }
                foreach ($item in $series) {
                    $item.LabelField = 'Ray'
                    $item.Rows = @($item.Rows | ForEach-Object {
                        $ray = $_.Case -replace '-Closest$',''
                        [pscustomobject]@{ Ray = $ray; Order = $indices[$ray]; CompleteUs = $_.CompleteUs }
                    })
                }
                Save-Plot 'native-traversal' 'Exact closest-hit traversal' 'Ray fixture' 'Microseconds per ray' $series
            }
            'AS' {
                Save-Plot 'native-density' 'One native parent with a full inherited basis' 'Mixed terminal children' 'Tracked backing including directory (B)' (Native-Series $core '^density-L3-Full-point$' Axis BackingBytes)
                Save-Plot 'native-density-probes' 'Mixed native branches at depth 7' 'Mixed root children' 'ns per point' (Native-Series $core '^density-L7-Full-point$' Axis CompleteNs)
            }
            'AN' {
                foreach ($scene in 'tunnel','cavity') {
                    $series = @(Native-Series $leaders "^$scene-\d+-rays$" Rays CompleteUs { param($row) $row.Axis -eq 0 -and $row.Rays -gt 0 })
                    for ($i = 0; $i -lt $series.Count; $i++) {
                        $series[$i].Label = @('Slots','Compact branch','Packed terminal','Explicit octree','Wide siblings','Wide SoA','Compact pages')[$i]
                    }
                    Save-Plot "complete-$scene" "Complete $scene workload" 'Rays per publication (log)' 'Complete latency (microseconds, log)' $series -LogX -LogY
                }
            }
        }
        Write-Output $outputPath
        return
    }
    switch ($rows[0].Group) {
        'AJ' {
            $variants = @('OctreeIncremental','OverlayEager','OverlayRuns','OverlayGrouped','OverlayMaskSummary','OverlayTransient' |
                ForEach-Object { "$_+Scalar+None+1024" })
            Save-Plot 'neighboring-edit' 'Native mutation with shared ancestry' 'Neighboring edits (log)' 'Edit to visible (µs, log)' (Native-Series $variants '^neighbor-sweep$' Axis EditToVisibleUs) -LogX -LogY
            Save-Plot 'scattered-edit' 'Native mutation across scattered cells' 'Scattered edits (log)' 'Edit to visible (µs, log)' (Native-Series $variants '^scatter-sweep$' Axis EditToVisibleUs) -LogX -LogY
            Save-Plot 'native-tunnel' 'Complete native and explicit fine tunnel' 'Rays per publication (log)' 'Complete latency (µs)' (Native-Series $variants '^tunnel-rays$' Axis CompleteUs) -LogX
        }
        'AL' {
            if (@($rows | Where-Object Capacity -eq 8).Count) {
                $variants = @('Snapshot','Cached' | ForEach-Object { "OverlayMaskSummary+Scalar+$_+128" })
                $variants += @('Snapshot','Cached' | ForEach-Object { "OverlayMaskSummary+Scalar+$_+1024" })
                $variants += @('Snapshot','Cached' | ForEach-Object { "OverlayMaskSummary+Scalar+$_+8" })
                $capacity = @(Native-Series $variants '^broad-roots$' Axis CompleteUs { $true })
                Save-Plot 'capacity-demand' 'Broad observation on grouped overlay' 'Requests per publication' 'Complete latency (µs)' $capacity
                $capacity = @(Native-Series $variants '^broad-roots$' Axis CacheBytes { $true })
                Save-Plot 'capacity-memory' 'Cache storage under broad observation' 'Requests per publication' 'Tracked cache storage (B, log)' $capacity -LogY
            } else {
                $variants = @('OnDemand','Snapshot','Cached','Batched','Hybrid' | ForEach-Object { "OverlayMaskSummary+Scalar+$_+1024" })
                Save-Plot 'changing-demand' 'Moment requests on a changing fine tunnel' 'Requests per publication' 'Complete latency (µs)' (Native-Series $variants '^changing-tunnel$' Axis CompleteUs)
                Save-Plot 'canceled-demand' 'Moment requests after a canceled batch' 'Requests per publication' 'Complete latency (µs)' (Native-Series $variants '^canceled-root$' Axis CompleteUs)
            }
        }
        'AM' {
            $variants = @('OnDemand','Snapshot','Cached' | ForEach-Object { "OverlayMaskSummary+Scalar+$_+1024" })
            $series = @(Native-Series $variants '^parallel-(cold|warm|changed|canceled)-different$' Visit CompleteUs)
            $state = @{ cold = 1; warm = 2; changed = 3; canceled = 4 }
            foreach ($item in $series) {
                $item.LabelField = 'State'
                $item.Rows = @($item.Rows | ForEach-Object {
                    $label = ($_.Case -split '-')[1]
                    [pscustomobject]@{ State = $label; Visit = $state[$label]; CompleteUs = $_.CompleteUs }
                })
            }
            Save-Plot 'concurrent-states' 'Eight reads across four native roots' 'Observation state' 'Elapsed time (µs per group)' $series
        }
        'AN' {
            $variants = @('OctreeIncremental+Scalar+None+1024','WideSoa+Scalar+None+1024','WidePagesHash256+Combined+None+1024',
                'OverlayMaskSummary+Scalar+None+1024','OverlayMaskSummary+Combined+None+1024','OverlayMaskSummary+Rows+None+1024')
            $series = @(Native-Series $variants '^tunnel-\d+-rays$' Rays CompleteUs { param($row) $row.Axis -eq 0 -and $row.Rays -gt 0 })
            foreach ($item in $series) {
                $item.Label = (($item.Backend -split '\+')[0..1] -join ' / ')
            }
            Save-Plot 'composed-tunnel' 'Fine tunnel across native and explicit finalists' 'Rays per publication (log)' 'Complete latency (µs, log)' $series -LogX -LogY
        }
    }
    Write-Output $outputPath
    return
}

if ($batchStudy) {
    if ($rows[0].Group -eq 'AA') {
        $variants = [ordered]@{ OctreeIncremental = 'Explicit octree'; OverlayEager = 'Immediate overlay';
            OverlayRuns = 'Terminal runs'; OverlayGrouped = 'Grouped overlay'; OverlayMaskSummary = 'Grouped plus mask bounds' }
        $colors.OctreeIncremental = '#525d68'
        $colors.OverlayEager = '#b95319'
        $colors.OverlayRuns = '#8053a5'
        $colors.OverlayGrouped = '#2662a8'
        $colors.OverlayMaskSummary = '#13866a'
        function BatchSeries($case, $x, $y) {
            foreach ($variant in $variants.Keys) {
                @{ Backend = $variant; Label = $variants[$variant]; X = $x; Y = $y
                    Rows = @($rows | Where-Object { $_.Backend -eq $variant -and $case -contains $_.Case }) }
            }
        }
        Save-Plot 'neighbor-sweep' 'Neighboring excavation' 'Authored edits per publication (log)' 'Edit to visible (microseconds, log)' (BatchSeries 'neighbor-sweep' Axis EditToVisibleUs) -LogX -LogY
        Save-Plot 'scatter-sweep' 'Scattered excavation' 'Authored edits per publication (log)' 'Edit to visible (microseconds, log)' (BatchSeries 'scatter-sweep' Axis EditToVisibleUs) -LogX -LogY
        Save-Plot 'tunnel-rays' 'Fine tunnel with scalar rays' 'Rays per publication (log)' 'Complete latency (microseconds)' (BatchSeries 'tunnel-rays' Axis CompleteUs) -LogX
    }
    Write-Output $outputPath
    return
}

if ($aggregateStudy) {
    $labels = [ordered]@{ Eager = 'Per-edit eager'; Batched = 'Batched eager'; OnDemand = 'Uncached demand';
        CachedSnapshot = 'Snapshot cache'; Cached = 'Backing cache'; Hybrid = 'Hybrid' }
    $paints = @{ Eager = '#b95319'; Batched = '#8053a5'; OnDemand = '#526580'; CachedSnapshot = '#2662a8';
        Cached = '#13866a'; Hybrid = '#9e5062' }
    foreach ($layout in @('OctreeIncremental', 'UniformOverlay')) {
        $caption = if ($layout -eq 'OctreeIncremental') { 'Incremental octree' } else { 'Native overlay' }
        $preset = if ($layout -eq 'OctreeIncremental') { 'octree' } else { 'overlay' }
        $series = foreach ($mode in $labels.Keys) {
            $variant = "$layout+$mode"
            $colors[$variant] = $paints[$mode]
            @{ Backend = $variant; Label = $labels[$mode]; X = 'Axis'; Y = 'CompleteUs'
                Rows = @($rows | Where-Object { $_.Backend -eq $variant -and $_.Case -eq 'request-sweep' }) }
        }
        Save-Plot "$preset-request-sweep" "$caption complete workload" 'Aggregate requests per publication' 'Elapsed (microseconds per trace)' $series
    }
    $order = @{ first = 1; replace = 2; evict = 3; warm = 4; validate = 5 }
    $captions = @{ first = 'Cold'; replace = 'Replaced root'; evict = 'Evicted'; warm = 'Warm'; validate = 'Validation' }
    $phases = foreach ($mode in @('OnDemand', 'CachedSnapshot', 'Cached')) {
        $variant = "OctreeIncremental+$mode"
        @{ Backend = $variant; Label = $labels[$mode]; X = 'Order'; Y = 'MedianNs'; LabelField = 'Caption'
            Rows = @($rows | Where-Object { $_.Backend -eq $variant -and $order.ContainsKey($_.Case) } | ForEach-Object {
                [pscustomobject]@{ Order = $order[$_.Case]; Caption = $captions[$_.Case]; MedianNs = $_.MedianNs }
            }) }
    }
    Save-Plot 'octree-request-phases' 'Incremental octree aggregate requests' 'Cache state' 'Latency (ns per request, log)' $phases -LogY
    Write-Output $outputPath
    return
}

if ($traversalStudy) {
    $caseSeries = @(Series U @('axis-first|axis-last|axis-row-miss|diagonal-last|diagonal-octant-miss') CaseIndex MedianNs)
    foreach ($item in $caseSeries) { $item.LabelField = 'CaseLabel' }
    Save-Plot 'terminal-cases' 'Terminal ray costs by input' 'Authored terminal fixture' 'Latency (ns/ray)' $caseSeries
    Save-Plot 'terminal-batch' 'Serial throughput for preformed ray batches' 'Rays per batch (log)' 'Million rays/s' (Series U @('preformed-batch') Axis BatchMraysPerSecond) -LogX
    Save-Plot 'short-mixed' 'Complete short trace with 16 local edits' 'Queries per edit (log)' 'Latency (ns/publication, log)' (Series F @('local-batch16') Axis MedianNs) -LogX -LogY
    Save-Plot 'long-mixed' 'Complete long trace with 16 scattered edits' 'Queries per edit (log)' 'Latency (ns/publication, log)' (Series F @('long-scattered-batch16') Axis MedianNs) -LogX -LogY
    Write-Output $outputPath
    return
}

if ($uniformStudy) {
    Save-Plot 'solid-construction' 'Solid-region construction and first publication' 'Solid width in finest cells (log)' 'Latency (ns, log)' (Series Q @('solid-build') Axis MedianNs) -LogX -LogY
    Save-Plot 'solid-storage' 'Tracked storage of a solid region' 'Solid width in finest cells (log)' 'Backed bytes (log)' (Series Q @('solid-build') Axis PhysicalBytes) -LogX -LogY
    Save-Plot 'solid-ray' 'Exact closest ray into a solid region' 'Solid width in finest cells' 'Latency (ns/ray)' (Series Q @('solid-closest') Axis MedianNs)
    Save-Plot 'scatter-edits' 'Scattered carve and refill' 'Edited cells (log)' 'Edit-to-visible latency (ns, log)' (Series R @('scattered-excavation') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'tunnel-mixed' 'Complete tunnel carve/refill workloads' 'Queries per publication (log)' 'Latency (ns/publication, log)' (Series R @('tunnel-mixed') Axis MedianNs) -LogX -LogY
    Save-Plot 'cavity-mixed' 'Complete aligned cavity carve/refill workloads' 'Queries per publication (log)' 'Latency (ns/publication, log)' (Series R @('cavity-mixed') Axis MedianNs) -LogX -LogY
    Save-Plot 'large-carve' 'Allocated descriptor slots after one excavation' 'Finest logical depth' 'Physical descriptor slots' (Series S @('large-single-carve') Axis Descriptors)
    Write-Output $outputPath
    return
}

if ($rootStudy) {
    Save-Plot 'root-gap' 'Axis-aligned sparse late-hit rays' 'Distance in nominal root widths (log)' 'Latency (ns/ray, log)' (Series N @('late-hit') Axis MedianNs) -LogX -LogY
    Save-Plot 'root-probes' 'Directory probes on sparse late-hit rays' 'Distance in nominal root widths (log)' 'Actual directory probes (log)' (Series N @('late-hit') Axis RootProbes) -LogX -LogY
    Save-Plot 'root-local' 'Same-root ray fast path' 'Distance to an unrelated root (root widths, log)' 'Latency (ns/ray)' (Series N @('same-root-local') Axis MedianNs) -LogX
    Save-Plot 'root-population' 'Late-hit rays as membership grows' 'Populated roots (log)' 'Latency (ns/ray, log)' (Series O @('dense-row-late','off-axis-late') Axis MedianNs) -LogX -LogY
    Save-Plot 'root-build' 'Initial publication of a populated root cluster' 'Populated roots (log)' 'Latency (ns/publication, log)' (Series O @('clustered-initial-build') Axis MedianNs) -LogX -LogY
    Save-Plot 'root-membership' 'Publication after adding or removing one root' 'Background roots (log)' 'Edit-to-visible latency (ns, log)' (Series P @('single-membership') Axis EditToVisibleNs) -LogX -LogY
    $mixed = @(Series P @('membership-mixed-\d+') QueriesPerPublication MedianNs)
    foreach ($series in $mixed) { $series.Rows = @($series.Rows | Where-Object Axis -eq 4096) }
    Save-Plot 'root-mixed' 'Complete mixed trace with 4,096 background roots' 'Queries per membership edit (log)' 'Latency (ns/publication, log)' $mixed -LogX -LogY
    Write-Output $outputPath
    return
}

if ($pathStudy) {
    Save-Plot 'chain-nodes' 'Allocated descriptors in one-terminal roots' 'Finest logical depth' 'Physical branch descriptors' (Series L @('chain-hit-point') Axis PhysicalNodes)
    Save-Plot 'chain-point' 'Point hit through one-terminal roots' 'Finest logical depth' 'Latency (ns/point)' (Series L @('chain-hit-point') Axis MedianNs)
    Save-Plot 'chain-ray' 'Ray hit through one-terminal roots' 'Finest logical depth' 'Latency (ns/ray)' (Series L @('chain-hit') Axis MedianNs)
    Save-Plot 'prefix-miss' 'Miss outside the encoded descendant' 'Finest logical depth' 'Latency (ns/ray)' (Series L @('chain-prefix-miss') Axis MedianNs)
    Save-Plot 'chain-clips' 'Ray box clipping for a single path' 'Finest logical depth' 'Box clips per ray' (Series L @('chain-hit') Axis RayBoxClips)
    Save-Plot 'scattered-splits' 'Split and recompression across occupied roots' 'Edited roots (log)' 'Edit-to-visible latency (ns, log)' (Series M @('scattered-splits') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'resident-storage' 'Resident storage across working-set sizes' 'Unrelated resident bricks (log)' 'Managed live delta (MiB, log)' (Series B @('local-point') Axis ManagedLiveMiB) -LogX -LogY
    $plotBackends = @('BrickGrid','Wide64','OctreeIncremental','OctreeCompressed','Wide64Incremental','Wide64Compressed')
    Save-Plot 'short-mixed' 'Short mixed trace, 16 local edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('local-batch16') Axis MedianNs) -LogX -LogY
    Save-Plot 'long-mixed' 'Long mixed trace, 16 scattered edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('long-scattered-batch16') Axis MedianNs) -LogX -LogY
    Write-Output $outputPath
    return
}

if ($directoryStudy) {
    Save-Plot 'root-count' 'One fixed edit as the directory grows' 'Populated roots (log)' 'Edit-to-visible latency (ns, log)' (Series G @('populated-roots') Axis EditToVisibleNs) -LogX -LogY
    $plotBackends = @('Wide64Page2','Wide64Page2Hash64','Wide64Page2Hash256','Wide64Page2Spatial256')
    Save-Plot 'entries-copied' 'Root entries copied per fixed edit' 'Populated roots (log)' 'Transferred entries (log)' (Series G @('populated-roots') Axis EntriesCopied) -LogX -LogY
    Save-Plot 'hash-collisions' 'Forced hash partition imbalance' 'Populated roots (log)' 'Edit-to-visible latency (ns, log)' (Series J @('hash-collision') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'spatial-collisions' 'Forced spatial partition imbalance' 'Populated roots (log)' 'Edit-to-visible latency (ns, log)' (Series J @('tile-collision') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'extreme-deletion' 'Deletion of the root setting the maximum bound' 'Background roots (log)' 'Edit-to-visible latency (ns, log)' (Series J @('extreme-retire') Axis RemovalNs) -LogX -LogY
    Save-Plot 'insertion' 'Insertion of the root setting the maximum bound' 'Background roots (log)' 'Edit-to-visible latency (ns, log)' (Series J @('extreme-retire') Axis RestorationNs) -LogX -LogY
    Save-Plot 'missing-root' 'Shuffled points in absent roots' 'Populated roots (log)' 'Point lookup (ns)' (Series K @('missing-root-point') Axis MedianNs) -LogX
    Save-Plot 'shuffled-root' 'Shuffled points in populated roots' 'Populated roots (log)' 'Point lookup (ns)' (Series K @('shuffled-root-point') Axis MedianNs) -LogX
    $plotBackends = @('BrickGrid','Wide64Page2','Wide64Page2Hash64','Wide64Page2Hash256','Wide64Page2Spatial256')
    Save-Plot 'short-mixed' 'Short mixed trace, 16 local edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('local-batch16') Axis MedianNs) -LogX -LogY
    Save-Plot 'long-mixed' 'Long mixed trace, 16 scattered edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('long-scattered-batch16') Axis MedianNs) -LogX -LogY
    Write-Output $outputPath
    return
}

if ($publicationStudy) {
    Save-Plot 'dirty-root' 'One edit as the dirty root grows' 'Occupied bricks in the edited root (log)' 'Edit-to-visible latency (ns, log)' (Series G @('same-root-bricks') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'root-directory' 'One edit as the root directory grows' 'Populated roots (log)' 'Edit-to-visible latency (ns, log)' (Series G @('populated-roots') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'local-batch' 'Local edit batch size' 'Edits per publication (log)' 'Edit-to-visible latency (ns, log)' (Series E @('local') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'scattered-batch' 'Scattered edit batch size' 'Edits per publication (log)' 'Edit-to-visible latency (ns, log)' (Series E @('scattered') Axis EditToVisibleNs) -LogX -LogY
    Save-Plot 'read-regression' 'Late-hit ray as the distance grows' 'Inter-marker separation (bricks, log)' 'Latency (ns/ray, log)' (Series A @('late-Closest') Axis MedianNs) -LogX -LogY
    Save-Plot 'live-storage' 'Managed live heap versus resident data' 'Unrelated resident bricks (log)' 'Managed live delta (MiB, log)' (Series B @('local-point') Axis ManagedLiveMiB) -LogX -LogY
    Save-Plot 'short-mixed' 'Short mixed trace, 16 local edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('local-batch16') Axis MedianNs) -LogX -LogY
    Save-Plot 'long-mixed' 'Long mixed trace, 16 local edits per publication' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('long-local-batch16') Axis MedianNs) -LogX -LogY
    Write-Output $outputPath
    return
}
Save-Plot 'spacing' 'Late hits and misses across empty space' 'Inter-marker separation (four-cell bricks, log)' 'Latency (ns/ray, log)' (Series A @('late-Closest', 'miss-Closest') Axis MedianNs) -LogX -LogY
Save-Plot 'resident-latency' 'Fixed local room and full-dataset shuffled rays' 'Unrelated resident bricks (log)' 'Latency (ns/ray, log)' (Series B @('local-ray', 'shuffled-ray') Axis MedianNs) -LogX -LogY
Save-Plot 'resident-storage' 'Published storage versus occupied voxels' 'Occupied voxels (log)' 'Calculated reserved backing slots (MiB, log)' (Series B @('local-point') OccupiedVoxels ReservedMiB) -LogX -LogY
Save-Plot 'density' 'Fixed 256-brick occupancy sweep' 'Occupied voxels (log)' 'Calculated reserved bytes per occupied voxel (log)' (Series C @('single-Closest|random-5pct-Closest|checker-Closest|full-Closest') OccupiedVoxels BytesPerVoxel) -LogX -LogY
Save-Plot 'inspection' 'Closest-hit cost by inspection cap' 'Maximum logical inspection depth' 'Latency (ns/ray)' (Series D @('ray-cap-Closest') Axis MedianNs)
Save-Plot 'budget' 'Closest-hit proof coverage by work cap' 'Backend-specific work cap' 'Proven hit or miss (%)' (Series D @('ray-budget-Closest') Axis ProofPercent) -Percent
Save-Plot 'publication' 'Publication phase by batch size and locality' 'Edits per publication (log)' 'Publication-only latency (ns/publication, log)' (Series E @('local', 'scattered') Axis PublishNs) -LogX -LogY
Save-Plot 'mixed-local' 'Mixed workload with local 16-edit batches' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('local-batch16') Axis MedianNs) -LogX -LogY
Save-Plot 'mixed-scattered' 'Mixed workload with scattered 16-edit batches' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('scattered-batch16') Axis MedianNs) -LogX -LogY
Save-Plot 'mixed-long' 'Mixed workload with long rays and local 16-edit batches' 'Queries per edit (log)' 'Complete latency (ns/publication, log)' (Series F @('long-local-batch16') Axis MedianNs) -LogX -LogY
Write-Output $outputPath
