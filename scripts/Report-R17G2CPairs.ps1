[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $SummaryPath,
    [Parameter(Mandatory)] [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
$metrics = 'CompleteNs','RunMinNs','RunMaxNs','AllocatedBytes','SetupNs','InitStageNs','InitPublishNs','StageNs',
    'PublishNs','EditToVisibleNs','LifetimeNs','P95VisibleNs','P99VisibleNs','QueryNsPerProbe','AggregateNs','BackingBytes',
    'SharedBytes','HistoricalBytes','RetainedScratchBytes','StagingPeak','PublishPeak','ReclaimedBytes','PeakProcessMiB',
    'ManagedLiveBytes','BranchSummaryBytes','MixedReferences','PackedTerminals','PackedWordBytes','ArrayHeaders',
    'CarveCompactPayloadBytes','DiagnosticSummaryNs','DiagnosticReconstructNs','NativeChildResolutions',
    'NativeMixedReferences','NativePackedTerminals','ChildTests','NodeVisits','TerminalLoads','CacheBytes',
    'AggregateComputations','AggregateChildHits','ObservationWorkChildHits','IdentitySharedChildBacking'
$pairs = foreach ($fixture in (Import-Csv -LiteralPath $SummaryPath | Group-Object Group,Case,Axis)) {
    $index = @{}
    foreach ($row in $fixture.Group) { $index[$row.Backend] = $row }
    foreach ($candidate in $fixture.Group) {
        $comparisons = [ordered]@{}
        if ($candidate.Writer -match 'Compact') {
            $comparisons.Branch = $candidate.Backend -replace 'Compact',''
            $comparisons.Branch = $comparisons.Branch -replace '^Overlay\+', 'OverlayGrouped+'
        }
        if ($candidate.Writer -match 'Packed') {
            $comparisons.Terminals = $candidate.Backend -replace 'Packed','Compact'
            $comparisons.CompactAndTerminals = ($candidate.Backend -replace 'Packed','') -replace '^Overlay\+', 'OverlayGrouped+'
        }
        if ($candidate.Traversal -ne 'Scalar') {
            $comparisons.Traversal = $candidate.Backend -replace '\+(Rows|Combined)\+','+Scalar+'
        }
        if ($candidate.Writer -in 'OverlayMaskSummary','OverlayCompactMaskSummary','OverlayPackedMaskSummary') {
            $plain = $candidate.Backend -replace 'MaskSummary',''
            $comparisons.MaskBounds = $plain -replace '^Overlay\+', 'OverlayGrouped+'
        }
        if ($candidate.Writer -in 'OctreeIncremental','WideSibling','WideSoa','WideCompressedSoa','WidePagesFlat' -and
            $candidate.Case -notmatch '-(capped|budget)$') {
            $comparisons.ExplicitAuthority = 'OverlayMaskSummary+Scalar+None+1024'
        }
        foreach ($factor in $comparisons.Keys) {
            $control = $index[$comparisons[$factor]]
            if (!$control) { continue }
            if ($control.Checksum -ne $candidate.Checksum -or $control.Operations -ne $candidate.Operations) {
                throw "Mismatched workload $($fixture.Name)/$($control.Backend)/$($candidate.Backend)"
            }
            $pair = [ordered]@{
                Group = $candidate.Group; Case = $candidate.Case; Axis = $candidate.Axis; Operations = $candidate.Operations
                Checksum = $candidate.Checksum; Factor = $factor; Baseline = $control.Backend; Candidate = $candidate.Backend
            }
            foreach ($metric in $metrics) {
                $pair["Baseline$metric"] = $control.$metric
                $pair["Candidate$metric"] = $candidate.$metric
                $pair["Delta$metric"] = if ($control.$metric -ne '' -and $candidate.$metric -ne '' -and
                    $null -ne $control.$metric -and $null -ne $candidate.$metric) {
                    [double]$candidate.$metric - [double]$control.$metric
                }
            }
            $pair.DeltaTimePercent = if ([double]$control.CompleteNs -gt 0) {
                100 * $pair.DeltaCompleteNs / [double]$control.CompleteNs
            }
            [pscustomobject]$pair
        }
    }
}
$pairs | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
