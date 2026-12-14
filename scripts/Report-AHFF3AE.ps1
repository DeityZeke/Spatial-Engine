[CmdletBinding()]
param(
    [string] $Cross='artifacts/ahff.3a-e/cross.json',
    [string] $Sustained='artifacts/ahff.3a-e/sustained.json',
    [string] $Frozen='artifacts/ahff.3a-e/frozen.json',
    [string] $Output='docs/evidence/ahff.3a-e',
    [string] $Scratch='artifacts/ahff.3a-e-report'
)
$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
[IO.Directory]::CreateDirectory($out) | Out-Null
$frozenOutput = Join-Path $Scratch 'frozen'
& "$PSScriptRoot/Report-R17H.ps1" -Workers $Frozen -OutputDirectory $frozenOutput | Out-Host

function Open-Archive($path, $name) {
    $absolute = (Resolve-Path -LiteralPath $path).Path
    $target = Join-Path $out $name
    if ($path.EndsWith('.gz')) {
        if ($absolute -ne $target) { Copy-Item -LiteralPath $absolute -Destination $target -Force }
    } else {
        $sourceStream = [IO.File]::OpenRead($absolute)
        try {
            $destination = [IO.File]::Create($target)
            $gzip = [IO.Compression.GZipStream]::new($destination,[IO.Compression.CompressionLevel]::Optimal)
            try { $sourceStream.CopyTo($gzip) } finally { $gzip.Dispose() }
        } finally { $sourceStream.Dispose() }
    }
    $stream = [IO.Compression.GZipStream]::new([IO.File]::OpenRead($target),[IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($stream)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Write-Table($rows, $name) {
    $csv = ($rows | ConvertTo-Csv -NoTypeInformation) -join [char]10
    [IO.File]::WriteAllText((Join-Path $out "$name.csv"), ($csv + [char]10), [Text.UTF8Encoding]::new($false))
}

function Median($values) {
    $sorted = @($values | Sort-Object)
    $i = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { $sorted[$i] } else { ($sorted[$i-1] + $sorted[$i]) / 2 }
}

function Percentile($values, $percentile) {
    $sorted = @($values | Sort-Object)
    $sorted[[int][Math]::Ceiling($sorted.Count * $percentile)-1]
}

$short = Open-Archive $Cross 'cross.json.gz'
$long = Open-Archive $Sustained 'sustained.json.gz'
$frozenRaw = Open-Archive $Frozen 'frozen.json.gz'
$manifest = $short.Metadata.Manifest
if ($short.Metadata.ManifestSHA256 -ne $long.Metadata.ManifestSHA256 -or $short.Metadata.Commit -ne $long.Metadata.Commit -or
    $manifest.ImplementationBaseline -ne $frozenRaw.Metadata.Baseline -or $short.Metadata.CaseFilter -or $long.Metadata.CaseFilter -or
    $long.Metadata.SecondsOverride -or $short.Metadata.Runs -ne $manifest.Trials -or $long.Metadata.Runs -ne $manifest.Trials) {
    throw 'Inputs must use the same complete canonical protocol and frozen lineage.'
}
$expectedCross = @($manifest.Cross | ForEach-Object { $_.Profiles }).Count * $manifest.Trials
$expectedSustained = @($manifest.Sustained).Count * $manifest.Trials
if (@($short.Workers).Count -ne $expectedCross -or @($long.Workers).Count -ne $expectedSustained) { throw 'Incomplete evidence.' }
foreach ($group in ($short.Workers | Group-Object Case)) {
    if (@($group.Group.Data.Proof | Select-Object -Unique).Count -ne 1) { throw "Source proof mismatch at $($group.Name)." }
}
$fixedLocal = @($short.Workers | Where-Object { $_.Case -in 'local-4096','unrelated-1024','unrelated-10000' })
if (@($fixedLocal | Select-Object -ExpandProperty Case -Unique).Count -ne 3 -or
    @($fixedLocal.Data.Proof | Select-Object -Unique).Count -ne 1) { throw 'The unrelated-residency cases changed local outputs.' }
foreach ($group in ($short.Workers | Group-Object Case,Profile)) {
    if (@($group.Group.Run | Select-Object -Unique).Count -ne $manifest.Trials) { throw "Missing trials for $($group.Name)." }
}
foreach ($group in ($long.Workers | Group-Object Case)) {
    if (@($group.Group.Run | Select-Object -Unique).Count -ne $manifest.Trials) { throw "Missing sustained trials for $($group.Name)." }
}
if (@($frozenRaw.Workers | Where-Object Status -ne 'Passed').Count) { throw 'Invalid frozen comparison workers.' }

$crossRows = foreach ($worker in $short.Workers) {
    $d = $worker.Data
    $r = $d.Replay
    $s = $d.Spatial
    $m = $d.Memory
    [pscustomobject][ordered]@{ Case=$worker.Case; Profile=$worker.Profile; Trial=$worker.Run; Proof=$d.Proof
        Population=$d.Case.Population; ActiveAtStart=$d.Case.Active; FinalSources=$s.Sources; FinalActive=$s.Active
        RelatedCells=$s.Cells; RelatedOwners=$s.Owners; DynamicOperations=$s.MaterializedDynamicOperations
        Cadence=$d.Case.PublishEvery; QueriesPerStep=$d.BatchQueries; QueriesBetweenPublications=$d.QueriesBetweenPublications; Order=$d.Case.Order
        ReplayMs=Median $r.TotalMs; ConstructionMs=Median $r.ConstructionMs; EvolutionAndStagingMs=Median $r.UpdateMs
        PublicationMs=Median $r.PublishMs; BulkSampleMs=Median $r.BulkMs; TracerMs=Median $r.TracersMs
        PointNs=(Median $d.Point.SampleMs)*1000000/$d.Point.Reads
        AllocatedBytes=Median $r.AllocatedBytes; ActualPublications=Median $r.ActualPublications
        MeanCandidateCells=$s.MeanCandidateCells; MeanSourcesInCandidateCells=$s.MeanSourcesInCandidateCells
        MeanApplicableSources=$s.MeanApplicableSources; MaximumApplicableSources=$s.MaximumApplicableSources
        MeanDynamicNodes=$s.MeanDynamicNodes; Probes=$s.Probes
        ManagedLiveBytes=$m.InitialLiveBytesPerWriter; EightHeldExtraBytes=$m.EightHeldLiveDeltaBytesPerWriter
        PeakWorkerBytes=$worker.PeakBytes }
}
Write-Table $crossRows 'cross-trials'

$crossSummary = foreach ($group in ($crossRows | Group-Object Case,Profile)) {
    $rows = $group.Group
    $range = $rows | Measure-Object ReplayMs -Minimum -Maximum
    [pscustomobject][ordered]@{ Case=$rows[0].Case; Profile=$rows[0].Profile; Trials=$rows.Count
        ReplayMs=Median $rows.ReplayMs; MinMs=$range.Minimum; MaxMs=$range.Maximum; BuildMs=Median $rows.ConstructionMs
        AdvanceMs=Median $rows.EvolutionAndStagingMs; PublishMs=Median $rows.PublicationMs; BulkMs=Median $rows.BulkSampleMs
        PointNs=Median $rows.PointNs; TracerMs=Median $rows.TracerMs; AllocatedBytes=Median $rows.AllocatedBytes
        ManagedLiveBytes=Median $rows.ManagedLiveBytes; EightHeldExtraBytes=Median $rows.EightHeldExtraBytes }
}
Write-Table $crossSummary 'cross-summary'

$phaseRows = foreach ($worker in $short.Workers) {
    $row = [ordered]@{ Case=$worker.Case; Profile=$worker.Profile; Trial=$worker.Run }
    foreach ($property in $worker.Data.Diagnostic.PSObject.Properties) { $row[$property.Name] = $property.Value }
    [pscustomobject]$row
}
Write-Table $phaseRows 'cross-phases'

$fidelity = foreach ($group in ($short.Workers | Group-Object Case)) {
    $worker = $group.Group[0].Data
    [pscustomobject][ordered]@{ Case=$group.Name; Cadence=$worker.Case.PublishEvery; Tracers=$worker.Case.Tracers
        Samples=$worker.Fidelity.ComparedPointSamples; RmsVelocity=$worker.Fidelity.RmsVelocity
        MaximumVelocity=$worker.Fidelity.MaximumVelocity; RmsDisplacement=$worker.Fidelity.RmsDisplacement
        MaximumDisplacement=$worker.Fidelity.MaximumDisplacement; Proof=$worker.Proof }
}
Write-Table $fidelity 'fidelity'

$runs = foreach ($worker in $long.Workers) {
    $d = $worker.Data
    $g = $d.Garbage
    $screen = $d.Screen
    $retire = $d.Retirement
    $first = $d.Memory[[int]($d.MeasuredSeconds / 2)]
    $last = $d.EndMemory
    $slow = @($d.Updates | Where-Object { $_.ServiceMs -gt $screen.ServiceP99LimitMs })
    $overlap = $null
    if ($g.Trace.Enabled) {
        $overlap = 0
        $intervals = @($g.Trace.Pauses | Sort-Object StartedMs)
        $next = 0
        foreach ($tick in $slow) {
            $start = $tick.ScheduledMs + $tick.DelayMs
            while ($next -lt $intervals.Count -and ($intervals[$next].StartedMs + $intervals[$next].DurationMs) -le $start) { $next++ }
            if ($next -lt $intervals.Count -and $intervals[$next].StartedMs -lt $tick.FinishMs) { $overlap++ }
        }
    }
    [pscustomobject][ordered]@{ Case=$worker.Case; Trial=$worker.Run; Hz=$d.Case.Hz; History=$d.Case.History; Trace=$d.Case.Trace
        Samples=$d.Service.Samples; ElapsedMs=$d.ElapsedMs; CpuMs=$d.CpuMs; MedianMs=$d.Service.Median; P95Ms=$d.Service.P95
        P99Ms=$d.Service.P99; MaxMs=$d.Service.Max; AdvanceP99Ms=$d.Advance.P99; PublishP99Ms=$d.Publish.P99
        DelayP99Ms=$d.ScheduleDelay.P99; WorkOverPeriod=$d.WorkOverPeriod; FinishAfterDeadline=$d.FinishAfterDeadline
        SlowServiceSamples=$slow.Count; SlowServiceWithGcOverlap=$overlap
        ReaderSamples=$d.Consumer.Samples; ReaderMedianMs=$d.Consumer.Median; ReaderP95Ms=$d.Consumer.P95
        ReaderP99Ms=$d.Consumer.P99; ReaderMaxMs=$d.Consumer.Max; ReaderLate=$d.ReaderFinishAfterDeadline
        Examined=($d.Updates | Measure-Object Examined -Sum).Sum; Evolved=($d.Updates | Measure-Object Evolved -Sum).Sum
        NaturalRetired=($d.Updates | Measure-Object Retired -Sum).Sum; FinalEditCount=($d.Updates | Measure-Object Edits -Sum).Sum
        BytesPerUpdate=$d.Allocations.WriterBytesPerUpdate; ProcessBytesPerSecond=$d.Allocations.ProcessBytesPerSecond
        Gen0=$g.Gen0; Gen1=$g.Gen1; Gen2=$g.Gen2; TotalPauseMs=$g.TotalPauseMs; MaximumPauseMs=$g.MaximumPauseMs
        BlockingIntervals=$g.Trace.Pauses.Count
        OverBudgetPauses=$(if ($g.Trace.Enabled) { @($g.Trace.Pauses | Where-Object { $_.DurationMs -gt $screen.PauseLimitMs }).Count })
        TracedTotalMs=$g.TracedTotalMs; TraceMinusTotalMs=$g.DifferenceMs
        DroppedPauseEvents=$g.Trace.Dropped; UnpairedPauseEvents=$g.Trace.Unpaired
        MidManagedBytes=$first.ManagedEstimatedBytes; EndManagedBytes=$last.ManagedEstimatedBytes; EndHeapBytes=$last.HeapBytes
        EndCommittedBytes=$last.CommittedBytes; EndWorkingSetBytes=$last.WorkingSetBytes
        MaxSampledWorkingSetBytes=($d.Memory | Measure-Object WorkingSetBytes -Maximum).Maximum; PeakWorkerBytes=$worker.PeakBytes
        SlopeBytesPerMinute=$screen.Slope.BytesPerMinute; SlopeLimitBytesPerMinute=$screen.SlopeLimitBytesPerMinute
        SlopeSamples=$screen.Slope.DistinctCollections; SlopeSpanMs=$screen.Slope.SpanMs
        CurrentPayloadBytes=$d.Retention.CurrentPayloadBytes; HeldExtraPayloadBytes=$d.Retention.UniqueAdditionalPayloadBytes
        HeldPredecessors=$d.Retention.HeldPredecessors; RetirementCleanupMs=$retire.CleanupMs
        RetirementEdits=$retire.CleanupEdits; PostRetirementDynamicOwners=$retire.DynamicOwners; SubsequentWork=$retire.SubsequentSourceWork
        RetiredExtraGen0=$retire.ExtraGen0; RetiredExtraGen1=$retire.ExtraGen1; RetiredExtraGen2=$retire.ExtraGen2
        PostRetirementManagedDeltaBytes=$retire.FinalMinusPreSeedManagedBytes; SourceCapacity=$retire.Sources
        ActiveCapacity=$retire.Active; CellCapacity=$retire.Cells; UndoSourceCapacity=$retire.UndoSources; UndoCellCapacity=$retire.UndoCells
        P99Over=$screen.ServiceP99Over; PauseOver=$screen.PauseOver; SlopeOver=$screen.SlopeOver
        RetirementOver=$screen.RetirementOver; RetirementConditional=$screen.RetirementConditional }
}
Write-Table $runs 'sustained-trials'

$overhead = foreach ($off in ($long.Workers | Where-Object Case -eq 'full-held-trace-off')) {
    $on = $long.Workers | Where-Object { $_.Case -eq 'full-held-60' -and $_.Run -eq $off.Run }
    $onTicks = @($on.Data.Updates | Select-Object -First $off.Data.Updates.Count)
    $offTicks = $off.Data.Updates
    [pscustomobject][ordered]@{ Trial=$off.Run; Seconds=$off.Data.MeasuredSeconds; Samples=$onTicks.Count
        TracedMedianMs=Median $onTicks.ServiceMs; UntracedMedianMs=Median $offTicks.ServiceMs
        TracedP99Ms=Percentile $onTicks.ServiceMs .99; UntracedP99Ms=Percentile $offTicks.ServiceMs .99
        TracedWriterBytes=($onTicks | Measure-Object AllocatedBytes -Sum).Sum
        UntracedWriterBytes=($offTicks | Measure-Object AllocatedBytes -Sum).Sum }
}
Write-Table $overhead 'trace-overhead'

$frozenPairs = foreach ($group in (Import-Csv (Join-Path $frozenOutput 'summary.csv') | Group-Object Track,Scene,Size,Job,Case)) {
    foreach ($old in $group.Group | Where-Object Profile -like 'frozen-*') {
        $new = @($group.Group | Where-Object Profile -eq $old.Profile.Substring(7))
        if ($new.Count -ne 1 -or $new[0].Checksum -ne $old.Checksum) { throw "Frozen proof mismatch at $($group.Name)." }
        [pscustomobject][ordered]@{ Track=$old.Track; Scene=$old.Scene; Profile=$new[0].Profile; Case=$old.Case
            FrozenNs=$old.Ns; CurrentNs=$new[0].Ns; Ratio=[double]$new[0].Ns/[double]$old.Ns
            FrozenMinNs=$old.MinWorkerNs; FrozenMaxNs=$old.MaxWorkerNs; CurrentMinNs=$new[0].MinWorkerNs
            CurrentMaxNs=$new[0].MaxWorkerNs; Proof=$old.Checksum }
    }
}
Write-Table $frozenPairs 'frozen-controls'

$validation = [ordered]@{ StartingCommit=$short.Metadata.Commit; ImplementationBaseline=$manifest.ImplementationBaseline
    ProtocolSHA256=$short.Metadata.ManifestSHA256; Sdk=$short.Metadata.Sdk; CPU=$short.Metadata.Cpu.Trim(); OS=$short.Metadata.OS
    Thresholds=$manifest.Thresholds; Runtime=$manifest.Runtime; CrossWorkers=$short.Workers.Count
    CrossoverCases=$short.DistinctProofs; SustainedWorkers=$long.Workers.Count
    PrimarySustainedWorkers=@($long.Workers | Where-Object { $_.Data.Case.Trace }).Count
    FrozenWorkers=$frozenRaw.Workers.Count; FrozenPairs=@($frozenPairs).Count
    CrossoverBinary=$short.Metadata.BinarySha256; SustainedBinary=$long.Metadata.BinarySha256 }
$json = ($validation | ConvertTo-Json -Depth 6).Replace([string][char]13+[char]10,[string][char]10)
[IO.File]::WriteAllText((Join-Path $out 'validation.json'), ($json + [char]10), [Text.UTF8Encoding]::new($false))
$validation
