[CmdletBinding()]
param(
    [string] $EvidenceDirectory = 'docs/evidence',
    [string] $OutputDirectory = 'artifacts/r1.7g3b-report',
    [string] $ResidentBaseline = 'docs/evidence/r1.7g3a-resident.json.gz'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out) | Out-Null

function Read-Record($path) {
    if (!$path.EndsWith('.gz')) { return Get-Content -LiteralPath $path -Raw | ConvertFrom-Json }
    $inputFile = [IO.File]::OpenRead((Resolve-Path -LiteralPath $path).Path)
    $gzip = [IO.Compression.GZipStream]::new($inputFile,[IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($gzip)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Median($samples) {
    if ($null -eq $samples) { return }
    $values = [double[]]@($samples)
    [Array]::Sort($values)
    $middle = [int][Math]::Floor($values.Length / 2)
    if ($values.Length -eq 0) { return }
    if ($values.Length % 2) { return $values[$middle] }
    ($values[$middle - 1] + $values[$middle]) / 2
}

function Add-Case($dataset,$build,$worker,$case) {
    $path = "$dataset/$build/$($worker.Backend)/$($worker.Group)/$($case.Case)/$($case.Axis)"
    if (!$samples.ContainsKey($path)) { $samples[$path] = [Collections.Generic.List[object]]::new() }
    $geometry = $case.Work.Geometry
    $tree = $case.Work.Tree
    $diag = $case.Work.Diagnostic
    $slots = $case.Memory.InternalSlots
    $row = [pscustomobject][ordered]@{
        Dataset=$dataset; Build=$build; Backend=$worker.Backend; Group=$worker.Group; Case=$case.Case; Axis=$case.Axis
        Operations=$case.Operations; Checksum=$case.Checksum; Ns=Median $case.NsPerOp; AllocatedBytes=Median $case.AllocatedBytesPerOp
        StageNs=Median $case.Work.Phases.StageNs; PublishNs=Median $case.Work.Phases.PublishNs
        EditToVisibleNs=Median $case.Work.Phases.EditToVisibleNs; QueryNs=Median $case.Work.Phases.QueryNs
        ResidentBricks=$case.Memory.ResidentBricks; ReservedBytes=$slots.ReservedBytes; ManagedLiveBytes=$case.Memory.ManagedLiveDeltaBytes
        WorkingSetBytes=$case.Memory.WorkingSetBytes; RetainedBytes=$diag.HistoricalExtraReservedBytes
        BranchGroupsWritten=$diag.Incremental.BranchGroupsWritten; GroupsReused=$diag.Incremental.GroupsReused
        ChildTests=$tree.ChildTests; NodeVisits=$tree.NodeVisits; TerminalLoads=$tree.TerminalLoads; Paths=$tree.Paths
        RootTests=$tree.RootTests; ClipTests=$tree.ClipTests; UsedRootIndex=$tree.UsedRootIndex
        AnalyticalFullRegions=$tree.AnalyticalFullRegions; HierarchyAxisStarts=$geometry.HierarchyAxisStarts
        BranchStepperStarts=$geometry.BranchStepperStarts; StationaryInitialCells=$geometry.StationaryInitialCells
        InitialPlaneDivisions=$geometry.OriginalInitialPlaneDivisions; OuterPlanes=$geometry.RedundantAxisOuterPlanes
    }
    $samples[$path].Add($row)
}

$files = @(Get-ChildItem -LiteralPath $EvidenceDirectory -File | Where-Object Name -Match '^r1\.7g3b-[a-z-]+\.json(\.gz)?$')
if (!$files.Count) { throw 'No G3B raw worker data found.' }
$samples = @{}
$workerCount = 0
$caseCount = 0
$integrated = $null
foreach ($file in $files) {
    $dataset = $file.Name -replace '^r1\.7g3b-|\.json(\.gz)?$', ''
    $raw = Read-Record $file.FullName
    if ($dataset -eq 'integrated') { $integrated = $raw; continue }
    $trials = if ($raw.Trials) { $raw.Trials } else { @{ Build='G3B'; Workers=$raw.Workers } }
    $proofs = @{}
    foreach ($trial in $trials) {
        foreach ($worker in $trial.Workers) {
            if ($worker.Status -ne 'Passed' -or !$worker.Data.Cases.Count) { throw "Incomplete $dataset worker $($worker.Backend)." }
            $workerCount++
            foreach ($case in $worker.Data.Cases) {
                $key = "$($worker.Group)/$($case.Case)/$($case.Axis)"
                $signature = "$($case.Operations)/$($case.Checksum)"
                if ($proofs.ContainsKey($key) -and $proofs[$key] -ne $signature) { throw "Unmatched $dataset/$key." }
                $proofs[$key] = $signature
                Add-Case $dataset $trial.Build $worker $case
                $caseCount++
            }
        }
    }
}
if (Test-Path -LiteralPath $ResidentBaseline) {
    $raw = Read-Record $ResidentBaseline
    foreach ($worker in $raw.Workers) {
        foreach ($case in $worker.Data.Cases) { Add-Case 'resident-g3a' 'G3A' $worker $case }
    }
}
$identity = 'Dataset','Build','Backend','Group','Case','Axis','Operations','Checksum'
$index = @{}
$rows = @(foreach ($key in $samples.Keys | Sort-Object) {
    $group = $samples[$key]
    $first = $group[0]
    $row = [ordered]@{ Repeats=$group.Count }
    foreach ($field in $identity) { $row[$field] = $first.$field }
    foreach ($property in $first.PSObject.Properties) {
        $field = $property.Name
        if ($field -notin $identity) {
            $row[$field] = if ($property.Value -is [bool]) { $property.Value }
                elseif ($null -ne $property.Value) { Median $group.$field }
        }
    }
    $row.FastestNs = ($group.Ns | Measure-Object -Minimum).Minimum
    $row.SlowestNs = ($group.Ns | Measure-Object -Maximum).Maximum
    $row.CompleteBatchMs = if ($null -ne $row.EditToVisibleNs) { $row.Ns / 1e6 }
    $index[$key] = [pscustomobject]$row
    $index[$key]
})
$rows | Export-Csv -LiteralPath (Join-Path $out 'summary.csv') -NoTypeInformation -Encoding UTF8

function Pair($kind,$candidate,$control) {
    if (!$control -or ($candidate.Backend -eq $control.Backend -and $candidate.Build -eq $control.Build)) { return }
    if ($control.Operations -ne $candidate.Operations -or $control.Checksum -ne $candidate.Checksum) {
        throw "Unmatched $kind comparison $($candidate.Backend) and $($control.Backend) at $($candidate.Case)/$($candidate.Axis)."
    }
    [pscustomobject][ordered]@{
        Kind=$kind; Dataset=$candidate.Dataset; Group=$candidate.Group; Case=$candidate.Case; Axis=$candidate.Axis
        Backend=$candidate.Backend; Control=$control.Backend; ControlBuild=$control.Build; Checksum=$candidate.Checksum; Operations=$candidate.Operations
        CandidateNs=$candidate.Ns; ControlNs=$control.Ns; DeltaNs=$candidate.Ns-$control.Ns
        DeltaPercent=$((($candidate.Ns/$control.Ns)-1)*100); AllocationDelta=$candidate.AllocatedBytes-$control.AllocatedBytes
        ChildTestsDelta=$candidate.ChildTests-$control.ChildTests; TerminalLoadsDelta=$candidate.TerminalLoads-$control.TerminalLoads
        RetainedDelta=$candidate.RetainedBytes-$control.RetainedBytes
    }
}

$pairs = @(foreach ($row in $rows) {
    $case = "$($row.Group)/$($row.Case)/$($row.Axis)"
    $base = "$($row.Dataset)/$($row.Build)"
    if ($row.Build -ne 'G3B') { continue }
    if ($row.Dataset -like 'frozen-*') {
        Pair 'frozen' $row ($index["$($row.Dataset)/G3A/$($row.Backend)/$case"])
        continue
    }
    if ($row.Dataset -eq 'resident') {
        $prior = $row.Backend -replace '\+Analytical(?=\+|$)','+Scalar'
        Pair 'resident-g3a' $row ($index["resident-g3a/G3A/$prior/$case"])
    }
    if ($row.Backend -match '\+(AxisHierarchy|Analytical|Geometry|Signs|Combined)(?=\+|$)') {
        $control = $row.Backend -replace '\+(AxisHierarchy|Analytical|Geometry|Signs|Combined)(?=\+|$)','+Scalar'
        Pair 'execution' $row ($index["$base/$control/$case"])
    }
    if ($row.Backend.EndsWith('+Handoff')) {
        $control = $row.Backend -replace '\+Handoff$',''
        if ($control -like '*ParentCompressedSingle*') { $control += '+DirectRoots' }
        Pair 'handoff' $row ($index["$base/$control/$case"])
    }
    if ($row.Backend -match '\+Hash256\+|\+Midpoint\+') {
        $control = $row.Backend -replace '\+Hash256\+','+Flat+' -replace '\+Midpoint\+','+Dda+'
        Pair 'directory-or-routing' $row ($index["$base/$control/$case"])
    }
})
$pairs | Export-Csv -LiteralPath (Join-Path $out 'pairs.csv') -NoTypeInformation -Encoding UTF8

$integratedRows = @()
$runtimePairs = @()
if ($integrated) {
    $signatures = @{}
    $trials = @(foreach ($worker in $integrated.Workers) {
        $data = $worker.Data
        $setting = $data.Settings
        $key = "$($setting.Profile)/$($setting.Readers)/$($setting.Batches)/$($setting.Roots)/$($setting.Demand)/$($setting.Held)/$($setting.Hz)"
        $fingerprint = "$($data.Operations)/$($data.Publications)/$($data.OracleHash)"
        if ($signatures.ContainsKey($key) -and $signatures[$key] -ne $fingerprint) { throw "Unmatched integrated trace $key." }
        $signatures[$key] = $fingerprint
        if ($data.RetiredSnapshotCollected -eq $false) { throw "Integrated snapshot remained rooted: $key." }
        [pscustomobject][ordered]@{
            Key=$key; Variant=$data.Variant; Mode=$worker.RuntimeMode; Profile=$setting.Profile; Readers=$setting.Readers
            Batches=$setting.Batches; Roots=$setting.Roots; Demand=$setting.Demand; Held=$setting.Held; Hz=$setting.Hz
            Operations=$data.Operations; Publications=$data.Publications; OracleHash=$data.OracleHash
            Seconds=$data.Seconds; CpuMs=$data.CpuMs; QueriesPerSecond=$data.QueriesPerSecond; PublicationsPerSecond=$data.PublicationsPerSecond
            InitMs=$data.InitMs; InitBytes=$data.InitBytes; FirstBatchNs=Median $data.FirstBatchNs
            EarlyBatchNs=$data.EarlyBatch.MedianNs; LateBatchNs=$data.LateBatch.MedianNs; BatchMedianNs=$data.Batch.MedianNs; BatchP99Ns=$data.Batch.P99Ns
            RequestMedianNs=$data.SampledFirstRequest.MedianNs; RequestP99Ns=$data.SampledFirstRequest.P99Ns
            AcquireMedianNs=$data.Acquire.MedianNs; AcquireP99Ns=$data.Acquire.P99Ns; PublishMedianNs=$data.Publish.MedianNs
            EditP99Ns=$data.EditToVisible.P99Ns; ScheduledP99Ns=$data.ScheduledToVisible.P99Ns; DeadlineMisses=$data.DeadlineMisses
            AllocatedBytes=$data.AllocatedBytes; WriterAllocatedBytes=$data.WriterAllocatedBytes; WriterScratchBytes=$data.WriterScratchBytes
            BackingBytes=$data.CurrentBackingBytes; HistoryBytes=$data.AdditionalHistoryBytes
            ManagedHeldBytes=$data.ManagedWithHistoryBytes; ManagedReleasedBytes=$data.ManagedAfterReleaseBytes
            WorkingSetBytes=$data.PeakWorkingSetBytes; GcPauseMs=$data.GcPauseMs
            Gen0=$data.Collections[0]; Gen1=$data.Collections[1]; Gen2=$data.Collections[2]
        }
    })
    $fixed = 'Key','Variant','Mode','Profile','Readers','Batches','Roots','Demand','Held','Hz','Operations','Publications','OracleHash'
    $integratedRows = @(foreach ($group in $trials | Group-Object Key,Variant,Mode) {
        $row = [ordered]@{ Repeats=$group.Count }
        foreach ($property in $group.Group[0].PSObject.Properties) {
            $row[$property.Name] = if ($property.Name -in $fixed) { $property.Value } else { Median $group.Group.($property.Name) }
        }
        [pscustomobject]$row
    })
    $integratedRows | Export-Csv -LiteralPath (Join-Path $out 'integrated.csv') -NoTypeInformation -Encoding UTF8
    $runtimePairs = @(foreach ($tiered in $integratedRows | Where-Object Mode -eq 'TieredPgo') {
        $disabled = $integratedRows | Where-Object { $_.Key -eq $tiered.Key -and $_.Variant -eq $tiered.Variant -and $_.Mode -eq 'TieringOff' }
        if (!$disabled) { throw "Missing tiering-disabled run $($tiered.Variant)." }
        [pscustomobject]@{
            Variant=$tiered.Variant; Operations=$tiered.Operations; OracleHash=$tiered.OracleHash
            OffQueriesPerSecond=$disabled.QueriesPerSecond; TieredQueriesPerSecond=$tiered.QueriesPerSecond
            OffFirstBatchNs=$disabled.FirstBatchNs; TieredFirstBatchNs=$tiered.FirstBatchNs
            OffLateBatchNs=$disabled.LateBatchNs; TieredLateBatchNs=$tiered.LateBatchNs
            OffAllocatedBytes=$disabled.AllocatedBytes; TieredAllocatedBytes=$tiered.AllocatedBytes
        }
    })
    $runtimePairs | Export-Csv -LiteralPath (Join-Path $out 'runtime-pairs.csv') -NoTypeInformation -Encoding UTF8
}

[pscustomobject]@{ Datasets=$files.Count; Workers=$workerCount; CaseObservations=$caseCount; MatchedPairs=$pairs.Count;
    FrozenPairs=@($pairs | Where-Object Kind -eq 'frozen').Count; ResidentPairs=@($pairs | Where-Object Kind -eq 'resident-g3a').Count;
    IntegratedWorkers=$integrated.Workers.Count; IntegratedConfigurations=$integrated.ValidatedConfigurations; RuntimePairs=$runtimePairs.Count } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding UTF8

Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
function Chart($name,$title,$unit,$points) {
    if (!$points.Count) { return }
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1120
        $chart.Height = 560
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('data')
        $area.AxisY.Title = $unit
        $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('series').Docking = 'Bottom'
        $colors = '#2663a5','#b65d21','#117e66','#7c51a5','#aa465d','#67768c'
        $i = 0
        foreach ($group in ($points | Group-Object { $_['Series'] })) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = 'Column'
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Count])
            foreach ($point in $group.Group) { [void]$series.Points.AddXY([string]$point.Label,[double]$point.Value) }
        }
        $chart.SaveImage((Join-Path $out "$name.png"),'Png')
    } finally { $chart.Dispose() }
}

$axis = $rows | Where-Object { $_.Dataset -eq 'refinements' -and $_.Backend -match '^Wide64\+TwoLevels.*\+(Scalar|Analytical|AxisHierarchy)$' }
Chart 'ray-screen' 'Explicit ray reuse by direction and occupancy' 'Elapsed time (ns/ray)' @(foreach ($row in $axis | Where-Object Case -in 'full-axis','full-diagonal','isolated-full-brick','short-axis' | Sort-Object Backend,Case) {
    @{ Series=($row.Backend -split '\+')[-1]; Label=$row.Case; Value=$row.Ns }
})
Chart 'geometry' 'Initial geometry work for traced compact-page rays' 'Operations per diagnostic ray' @(foreach ($row in $axis | Where-Object { $_.Backend -like '*+Scalar' -and $_.Case -in 'full-axis','long-axis','two-axis','three-axis' } | Sort-Object Case) {
    @{ Series='Moving initial divisions'; Label=$row.Case; Value=$row.InitialPlaneDivisions }
    @{ Series='Stationary coordinates'; Label=$row.Case; Value=$row.StationaryInitialCells }
    @{ Series='Stepper starts'; Label=$row.Case; Value=$row.BranchStepperStarts }
})
$mixed = $rows | Where-Object { $_.Dataset -eq 'compositions' -and $_.Group -eq 'AI' -and $_.Case -eq 'long-scattered-batch16' -and
    $_.Axis -eq 1024 -and $_.Backend -like '*UpperCompressedPages*' }
Chart 'complete-compositions' 'Upper pages with 16 edits and 16,384 rays' 'Elapsed time (ms/publication)' @(foreach ($row in $mixed | Sort-Object { $_.Backend -replace '\+Handoff$','' },Backend) {
    $label = ($row.Backend -replace '^Wide64\+UpperCompressedPages\+|\+Handoff$','') -replace '\+',' '
    @{ Series=$(if ($row.Backend.EndsWith('Handoff')) { 'Handoff' } else { 'Upper pages' }); Label=$label; Value=$row.CompleteBatchMs }
})
Chart 'reader-scaling' 'Immutable reader scaling with occasional publications' 'Million requests per second' @(foreach ($row in $integratedRows | Where-Object Profile -eq 'ReadHeavy' | Sort-Object Variant,Readers) {
    $label = if ($row.Variant.EndsWith('Handoff')) { 'Upper handoff' } else { 'Ordinary pages' }
    @{ Series=$label; Label="$($row.Readers) readers"; Value=$row.QueriesPerSecond / 1e6 }
})
Chart 'runtime' 'Complete mixed workload under two JIT configurations' 'Million requests per second' @(foreach ($row in $runtimePairs | Sort-Object Variant) {
    $label = ($row.Variant -split '\+')[1]
    if ($row.Variant -like 'NativePacked*') { $label = 'NativePacked' }
    @{ Series='Tiering disabled'; Label=$label; Value=$row.OffQueriesPerSecond / 1e6 }
    @{ Series='Tiered JIT with PGO'; Label=$label; Value=$row.TieredQueriesPerSecond / 1e6 }
})
