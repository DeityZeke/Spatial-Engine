[CmdletBinding()]
param(
    [string] $EvidenceDirectory = 'docs/evidence',
    [string] $OutputDirectory = 'artifacts/r1.7g3a-report'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out) | Out-Null

function Read-Report($file) {
    if ($file.Extension -ne '.gz') { return Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json }
    $fileStream = [IO.File]::OpenRead($file.FullName)
    $gzip = [IO.Compression.GZipStream]::new($fileStream, [IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($gzip)
    try { $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
}

function Median($values) {
    $sorted = @($values | Where-Object { $null -ne $_ } | Sort-Object)
    if (!$sorted.Count) { return }
    $mid = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$mid] }
    ($sorted[$mid - 1] + $sorted[$mid]) / 2.0
}

function Total-Trace($rays, $field) {
    if (!$rays) { return }
    ($rays | ForEach-Object { $_.Tree.$field } | Measure-Object -Sum).Sum
}

$traceFields = 'AwarePageRoots','OrdinaryPageRoots','AwarePageVisits','OrdinaryPageVisits','SubtreeHandoffs','HandoffChecks',
    'RootTests','ChildTests','NodeVisits','TerminalLoads','Paths','PrefixMisses','ReplayedPathSteps'
$files = @(Get-ChildItem -LiteralPath $EvidenceDirectory -File | Where-Object Name -Match '^r1\.7g3a-(final-screen|distribution|resident|controls|page-scans|column-scans|frozen-[a-z]+)\.json(\.gz)?$')
if (!$files.Count) { throw 'No R1.7G3A worker files found.' }
$workers = 0
$cases = @(foreach ($file in $files) {
    $dataset = $file.Name -replace '^r1\.7g3a-|\.json(\.gz)?$', ''
    $raw = Read-Report $file
    $trials = if ($raw.Trials) { $raw.Trials } else { @{ Build = 'G3A'; Workers = $raw.Workers } }
    $parity = @{}
    foreach ($trial in $trials) {
        foreach ($worker in $trial.Workers) {
            if ($worker.Status -ne 'Passed' -or !$worker.Data.Cases.Count) { throw "Incomplete $dataset worker $($worker.Backend)." }
            $workers++
            foreach ($case in $worker.Data.Cases) {
                $key = "$($worker.Group)/$($case.Case)/$($case.Axis)"
                $fingerprint = "$($case.Operations)/$($case.Checksum)"
                if ($parity.ContainsKey($key) -and $parity[$key] -ne $fingerprint) { throw "Incorrect operation count or checksum $dataset/$key." }
                $parity[$key] = $fingerprint
                $phases = $case.Work.Phases
                $diag = $case.Work.Diagnostic
                $slots = $case.Memory.InternalSlots
                $row = [ordered]@{
                    Dataset = $dataset; Build = $trial.Build; Backend = $worker.Backend; Group = $worker.Group
                    Case = $case.Case; Axis = $case.Axis; Operations = $case.Operations; Checksum = $case.Checksum
                    Ns = Median $case.NsPerOp; BytesPerOperation = Median $case.AllocatedBytesPerOp
                    MinNs = ($case.NsPerOp | Measure-Object -Minimum).Minimum; MaxNs = ($case.NsPerOp | Measure-Object -Maximum).Maximum
                    ResidentBricks = $case.Memory.ResidentBricks; ManagedLiveBytes = $case.Memory.ManagedLiveDeltaBytes
                    ProcessWorkingSetBytes = $case.Memory.WorkingSetBytes; ReservedBytes = $slots.ReservedBytes
                    CompressedPaths = $case.Memory.CompressedPaths; MixedUpperGroups = $slots.MixedUpperGroups
                    CompressionColumnGroups = $slots.CompressionColumnGroups; HistoricalExtraBytes = $diag.HistoricalExtraReservedBytes
                    RemovedStateBytes = $diag.RemovedStateReservedBytes; RestoredStateBytes = $diag.RefilledStateReservedBytes
                    PeakStageExtraManagedBytes = $diag.MaxSampledStageManagedIncreaseBytes; PeakPublishedExtraManagedBytes = $diag.MaxSampledPostPublishManagedIncreaseBytes
                    BranchGroupsWritten = $diag.Incremental.BranchGroupsWritten; GroupsReused = $diag.Incremental.GroupsReused
                    BranchSlotsWritten = $diag.Incremental.BranchSlotsWritten; ScratchBranchSlots = $diag.Incremental.ScratchBranchSlots
                    PageBytesWritten = $diag.Incremental.PageBytesWritten; HeldPublications = $case.Work.Retained
                    StageNs = Median $phases.StageNs; PublishNs = Median $phases.PublishNs; EditToVisibleNs = Median $phases.EditToVisibleNs
                    QueryNs = Median $phases.QueryNs; PublishBytes = Median $phases.PublishBytes
                    RemovalNs = Median $case.Work.RemovalNs; RestorationNs = Median $case.Work.RestorationNs
                }
                foreach ($field in $traceFields) {
                    $row[$field] = if ($case.Work.ReaderRays) { Total-Trace $case.Work.ReaderRays $field } else { $case.Work.Tree.$field }
                }
                [pscustomobject]$row
            }
        }
    }
})
$identity = 'Dataset','Build','Backend','Group','Case','Axis','Operations','Checksum'
$summary = @(foreach ($group in ($cases | Group-Object -Property $identity)) {
    $sample = $group.Group[0]
    $row = [ordered]@{ Runs = $group.Count }
    foreach ($field in $identity) { $row[$field] = $sample.$field }
    foreach ($field in $sample.PSObject.Properties.Name) {
        if ($field -notin $identity) { $row[$field] = Median ($group.Group | ForEach-Object { $_.$field }) }
    }
    $row.MeasuredLoopMs = $row.Ns * $row.Operations / 1e6
    $row.CompleteBatchMs = if ($null -ne $row.EditToVisibleNs) { $row.Ns / 1e6 }
    $row.FastestWorkerNs = ($group.Group.Ns | Measure-Object -Minimum).Minimum
    $row.SlowestWorkerNs = ($group.Group.Ns | Measure-Object -Maximum).Maximum
    [pscustomobject]$row
})
$summary | Export-Csv -LiteralPath (Join-Path $out 'summary.csv') -NoTypeInformation -Encoding UTF8
$index = @{}
foreach ($row in $summary) { $index["$($row.Dataset)/$($row.Build)/$($row.Backend)/$($row.Group)/$($row.Case)/$($row.Axis)"] = $row }
$pairs = @(foreach ($row in $summary) {
    $control = $row.Backend
    $build = $row.Build
    if ($row.Dataset -like 'frozen-*' -and $build -eq 'G3A') { $build = 'G3' }
    elseif ($row.Backend -match '\+(Track|Handoff)$') {
        $control = $row.Backend -replace '\+(Track|Handoff)$', ''
        if ($control -like '*ParentCompressedSingle*') { $control += '+DirectRoots' }
    } else { continue }
    $other = $index["$($row.Dataset)/$build/$control/$($row.Group)/$($row.Case)/$($row.Axis)"]
    if (!$other) { continue }
    [pscustomobject][ordered]@{
        Dataset = $row.Dataset; Backend = $row.Backend; Control = $control; ControlBuild = $build
        Group = $row.Group; Case = $row.Case; Axis = $row.Axis; Operations = $row.Operations; Checksum = $row.Checksum
        ControlNs = $other.Ns; CandidateNs = $row.Ns; DeltaNs = $row.Ns - $other.Ns
        DeltaPercent = $(if ($other.Ns) { ($row.Ns / $other.Ns - 1) * 100 })
        DeltaAllocationBytes = $row.BytesPerOperation - $other.BytesPerOperation
        DeltaReservedBytes = $row.ReservedBytes - $other.ReservedBytes
        DeltaHistoricalBytes = $row.HistoricalExtraBytes - $other.HistoricalExtraBytes
        DeltaPublishNs = $row.PublishNs - $other.PublishNs
        DeltaAwareVisits = $row.AwarePageVisits - $other.AwarePageVisits
        DeltaOrdinaryVisits = $row.OrdinaryPageVisits - $other.OrdinaryPageVisits
    }
})
$pairs | Export-Csv -LiteralPath (Join-Path $out 'pairs.csv') -NoTypeInformation -Encoding UTF8
[pscustomobject]@{ Datasets=$files.Count; Workers=$workers; CaseObservations=$cases.Count; SummaryRows=$summary.Count; MatchedPairs=$pairs.Count } |
    ConvertTo-Json | Set-Content -LiteralPath (Join-Path $out 'validation.json') -Encoding UTF8

Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
function Show-Chart($name, $title, $unit, $items) {
    if (!$items.Count) { return }
    $plot = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $plot.Width = 1120
        $plot.Height = 560
        $plot.AntiAliasing = 'All'
        $area = $plot.ChartAreas.Add('data')
        $area.AxisY.Title = $unit
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisX.LabelStyle.Font = [Drawing.Font]::new('Segoe UI', 10)
        $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI', 12)
        $plot.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI', 17, [Drawing.FontStyle]::Bold)
        $legend = $plot.Legends.Add('series')
        $legend.Docking = 'Bottom'
        $legend.Font = [Drawing.Font]::new('Segoe UI', 11)
        $colors = '#2263a5','#d77c15','#25806b','#8062a7','#b14b5e','#657487'
        $i = 0
        foreach ($item in ($items | Group-Object { $_['Series'] })) {
            $series = $plot.Series.Add($item.Name)
            $series.ChartType = 'Column'
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Count])
            foreach ($point in $item.Group) { [void]$series.Points.AddXY([string]$point.Label, [double]$point.Value) }
        }
        $plot.SaveImage((Join-Path $out "$name.png"), 'Png')
    } finally { $plot.Dispose() }
}

$pageNames = [ordered]@{
    'Wide64+TwoLevels+Flat+Dda+Scalar'='Ordinary pages'
    'Wide64+UpperCompressedPages+Flat+Dda+Scalar'='Upper pages'
    'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Track'='Upper pages (track)'
    'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff'='Upper pages (handoff)'
}
$screen = @($summary | Where-Object { $_.Dataset -eq 'distribution' -or ($_.Dataset -eq 'final-screen' -and $_.Group -eq 'AI') })
$mixed = @($screen | Where-Object { $_.Group -eq 'AI' -and $_.Case -eq 'long-scattered-batch16' -and $pageNames.Contains($_.Backend) })
$tracked = @($mixed | Where-Object { $_.Axis -eq 1024 })
$distribution = @($screen | Where-Object { $_.Case -like '*-ordinary-row-miss' -and $pageNames.Contains($_.Backend) })
Show-Chart 'mixed-workload' 'Scattered edits and long rays' 'Complete batch (ms)' @(foreach ($row in $mixed | Sort-Object Backend,{[int]$_.Axis}) {
    @{ Series=$pageNames[$row.Backend]; Label="$($row.Axis) rays / edit"; Value=$row.CompleteBatchMs }
})
Show-Chart 'physical-visits' 'Reader work on four restored-state rays' 'Count across four diagnostic rays' @(foreach ($row in $tracked) {
    foreach ($series in @{ 'Prefix-aware visits'='AwarePageVisits'; 'Ordinary visits'='OrdinaryPageVisits'; 'Early handoffs'='SubtreeHandoffs' }.GetEnumerator()) {
        @{ Series=$series.Key; Label=$pageNames[$row.Backend]; Value=$row.($series.Value) }
    }
})
Show-Chart 'distribution' 'Long ordinary misses with independently placed prefixes' 'Elapsed time (ns/ray)' @(foreach ($row in $distribution | Sort-Object Backend,{[int]$_.Axis}) {
    @{ Series=$pageNames[$row.Backend]; Label=($row.Case -replace '-ordinary-row-miss$', ''); Value=$row.Ns }
})
$columns = @($screen | Where-Object { $_.Case -like '*-shuffled-point' -and ($_.Backend -match 'ParentPackedPoints|ParentCompressedSingle.*\+(DirectRoots|Track|Handoff)$') })
Show-Chart 'column-points' 'Shuffled points in ordinary and mixed roots' 'Elapsed time (ns/point)' @(foreach ($row in $columns | Sort-Object Backend,{[int]$_.Axis}) {
    $label = if ($row.Backend -like '*PackedPoints*') { 'Packed SoA' } else { ($row.Backend -split '\+')[-1] }
    @{ Series=$label; Label=($row.Case -replace '-shuffled-point$', ''); Value=$row.Ns }
})
$edits = @($screen | Where-Object { $_.Case -eq 'last-prefix' -and $pageNames.Contains($_.Backend) })
Show-Chart 'publication' 'Removal and reinsertion of the last prefix' 'Edit to visible (us)' @(foreach ($row in $edits | Sort-Object Backend,Axis) {
    @{ Series=$pageNames[$row.Backend]; Label="$($row.Axis) held views"; Value=$row.EditToVisibleNs / 1e3 }
})
Show-Chart 'history' 'Backing retained by earlier prefix publications' 'Additional tracked backing (bytes)' @(foreach ($row in $edits | Sort-Object Backend,Axis) {
    @{ Series=$pageNames[$row.Backend]; Label="$($row.Axis) held views"; Value=$row.HistoricalExtraBytes }
})

$readerNames = [ordered]@{
    'Wide64+TwoLevels+Flat+Dda+Scalar'='Ordinary pages'
    'Wide64+UpperCompressedPages+Flat+Dda+Scalar'='Upper pages'
    'Wide64+UpperCompressedPages+Flat+Dda+Scalar+Handoff'='Upper handoff'
    'Wide64+Compressed+Flat+Dda+Scalar'='Compressed siblings'
    'Wide64+ParentPackedPoints+Flat+Dda+Scalar'='Packed SoA'
    'Wide64+ParentCompressedSingle+Flat+Dda+Scalar+DirectRoots'='SoA direct roots'
    'Wide64+ParentCompressedSingle+Flat+Dda+Scalar+Handoff'='SoA subtree points'
}
$deep = @($summary | Where-Object { $_.Dataset -eq 'controls' -and $_.Group -eq 'AO' -and $_.Case -eq 'resident-late-hit' -and
    [int]$_.Axis -in 12,19,30 -and $readerNames.Contains($_.Backend) -and $_.Backend -notlike '*PackedPoints*' })
Show-Chart 'sparse-rays' 'Exact late hits through sparse paths' 'Elapsed time (ns/ray)' @(foreach ($row in $deep | Sort-Object Backend,{[int]$_.Axis}) {
    @{ Series=$readerNames[$row.Backend]; Label="Depth $($row.Axis)"; Value=$row.Ns }
})
$resident = @($summary | Where-Object { $_.Dataset -eq 'resident' -and $_.Case -in 'coherent-point','shuffled-point' -and $readerNames.Contains($_.Backend) })
Show-Chart 'resident-points' 'Coherent and shuffled points at 4.19 million remote bricks' 'Elapsed time (ns/point)' @(foreach ($row in $resident | Sort-Object Backend,Case) {
    @{ Series=$readerNames[$row.Backend]; Label=($row.Case -replace '-point$', ''); Value=$row.Ns }
})
