[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $InputPath,
    [string] $OutputDirectory = 'artifacts/r1.7g0-interleaved-report'
)

$ErrorActionPreference = 'Stop'
$inputFile = (Resolve-Path -LiteralPath $InputPath).Path
if ($inputFile.EndsWith('.gz', [StringComparison]::OrdinalIgnoreCase)) {
    $source = [IO.File]::OpenRead($inputFile)
    $zip = [IO.Compression.GZipStream]::new($source, [IO.Compression.CompressionMode]::Decompress)
    $reader = [IO.StreamReader]::new($zip)
    try { $data = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
} else {
    $data = Get-Content -LiteralPath $inputFile -Raw | ConvertFrom-Json
}
$directory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($directory) | Out-Null

function Median($values) {
    $sorted = @($values | Sort-Object)
    $middle = [int][Math]::Floor($sorted.Count / 2)
    if ($sorted.Count % 2) { return $sorted[$middle] }
    return ($sorted[$middle - 1] + $sorted[$middle]) / 2.0
}

$points = foreach ($trial in $data.Trials) {
    foreach ($worker in $trial.Workers) {
        foreach ($case in $worker.Data.Cases) {
            [pscustomobject]@{ Trial = $trial.Run; Position = $trial.Position; Build = $trial.Build; Group = $worker.Group
                Case = $case.Case; Axis = $case.Axis; Operations = $case.Operations; Checksum = $case.Checksum
                MedianNs = Median $case.NsPerOp; AllocatedBytes = Median $case.AllocatedBytesPerOp; Samples = $case.NsPerOp
                EditToVisibleNs = $(if ($null -ne $case.Work.EditToVisibleNs) { Median $case.Work.EditToVisibleNs })
                StageNs = $(if ($null -ne $case.Work.StageNs) { Median $case.Work.StageNs })
                PublishNs = $(if ($null -ne $case.Work.PublishNs) { Median $case.Work.PublishNs })
                TerminalDiagnosticNs = $case.Work.Profile.TerminalNs
                SummaryDiagnosticNs = $case.Work.Profile.SummaryNs }
        }
    }
}
$baseline = @{}
foreach ($point in $points | Where-Object Build -eq $data.Labels[0]) {
    $baseline["$($point.Trial)/$($point.Group)/$($point.Case)/$($point.Axis)"] = $point
}
$pairs = foreach ($point in $points | Where-Object Build -ne $data.Labels[0]) {
    $prior = $baseline["$($point.Trial)/$($point.Group)/$($point.Case)/$($point.Axis)"]
    if (!$prior -or $prior.Checksum -ne $point.Checksum -or $prior.Operations -ne $point.Operations) {
        throw "Mismatched pair for $($point.Build)/$($point.Group)/$($point.Case)/$($point.Axis)."
    }
    $delta = $point.MedianNs - $prior.MedianNs
    $percent = if ($prior.MedianNs -ne 0) { 100 * $delta / $prior.MedianNs }
    [pscustomobject]@{ Trial = $point.Trial; Position = $point.Position; Baseline = $prior.Build; Build = $point.Build
        Group = $point.Group; Case = $point.Case; Axis = $point.Axis; Operations = $point.Operations; Checksum = $point.Checksum
        FrozenNs = $prior.MedianNs; CurrentNs = $point.MedianNs; DeltaNs = $delta; DeltaPercent = $percent
        FrozenAllocatedBytes = $prior.AllocatedBytes; CurrentAllocatedBytes = $point.AllocatedBytes
        FrozenVisibleNs = $prior.EditToVisibleNs; CurrentVisibleNs = $point.EditToVisibleNs
        FrozenStageNs = $prior.StageNs; CurrentStageNs = $point.StageNs
        FrozenPublishNs = $prior.PublishNs; CurrentPublishNs = $point.PublishNs
        FrozenTerminalDiagnosticNs = $prior.TerminalDiagnosticNs; CurrentTerminalDiagnosticNs = $point.TerminalDiagnosticNs
        FrozenSummaryDiagnosticNs = $prior.SummaryDiagnosticNs; CurrentSummaryDiagnosticNs = $point.SummaryDiagnosticNs }
}
if ($pairs.Count -ne $baseline.Count * ($data.Labels.Count - 1)) {
    throw 'Frozen fixture count mismatch.'
}
$pairs | Export-Csv -LiteralPath (Join-Path $directory 'pairs.csv') -NoTypeInformation -Encoding UTF8
$summary = foreach ($group in $points | Group-Object Build,Group,Case,Axis) {
    $first = $group.Group[0]
    $samples = @($group.Group | ForEach-Object { $_.Samples } | Sort-Object)
    $range = $group.Group | Measure-Object -Property MedianNs -Minimum -Maximum
    [pscustomobject]@{ Build = $first.Build; Group = $first.Group; Case = $first.Case; Axis = $first.Axis
        Count = $group.Count; Operations = $first.Operations; Checksum = $first.Checksum; MedianNs = Median $group.Group.MedianNs
        ProcessMinNs = $range.Minimum; ProcessMaxNs = $range.Maximum; SampleP90Ns = $samples[[int][Math]::Ceiling($samples.Count * .9) - 1]
        AllocatedBytes = Median $group.Group.AllocatedBytes
        EditToVisibleNs = $(if ($null -ne $first.EditToVisibleNs) { Median $group.Group.EditToVisibleNs })
        StageNs = $(if ($null -ne $first.StageNs) { Median $group.Group.StageNs })
        PublishNs = $(if ($null -ne $first.PublishNs) { Median $group.Group.PublishNs }) }
}
$summary | Export-Csv -LiteralPath (Join-Path $directory 'summary.csv') -NoTypeInformation -Encoding UTF8
Write-Output "$($pairs.Count) paired checksums matched."
