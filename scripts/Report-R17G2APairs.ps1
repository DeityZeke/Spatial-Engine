[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $SummaryPath,
    [Parameter(Mandatory)] [string] $OutputPath
)

$ErrorActionPreference = 'Stop'
$factors = 'Backing','Directory','Routing','Traversal'
$order = 'Sibling','Compressed','ParentPacked','ParentPackedPoints','ParentHybridFields','ParentHybridSingle',
    'TwoLevels','ParentCompressed','ParentCompressedSingle','UpperCompressedPages'
$rows = Import-Csv -LiteralPath $SummaryPath
$pairs = foreach ($fixture in $rows | Group-Object Group,Case,Axis) {
    $ordered = @($fixture.Group | Sort-Object @{ Expression = { [Array]::IndexOf($order, ($_.Backend -split '\+')[1]) } },Backend)
    for ($left = 0; $left -lt $ordered.Count; $left++) {
        $a = $ordered[$left]
        $partsA = $a.Backend -split '\+'
        for ($right = $left + 1; $right -lt $ordered.Count; $right++) {
            $b = $ordered[$right]
            $partsB = $b.Backend -split '\+'
            $changes = @(1..4 | Where-Object { $partsA[$_] -ne $partsB[$_] })
            if ($changes.Count -ne 1 -or $partsA[0] -ne $partsB[0]) { continue }
            if ($a.Checksum -ne $b.Checksum -or $a.Operations -ne $b.Operations) {
                throw "Mismatched workload $($fixture.Name)/$($a.Backend)/$($b.Backend)"
            }
            $row = [ordered]@{ Group=$a.Group; Case=$a.Case; Axis=$a.Axis; Operations=$a.Operations; Checksum=$a.Checksum
                Factor=$factors[$changes[0]-1]; Baseline=$a.Backend; Candidate=$b.Backend }
            foreach ($metric in 'MedianNs','SampleP90Ns','AllocatedBytesPerOp','EditToVisibleNs','ManagedLiveMiB',
                'TrackedBytes','TrackingHeadersEstimateBytes','HistoricalTrackedBytes','PhysicalNodes','RayNodeVisits','RayLogicalChildTests',
                'PageBackingKiB','PageBytesWritten','PageArraysReused','ReplayedPathSteps') {
                $row["Baseline$metric"] = $a.$metric
                $row["Candidate$metric"] = $b.$metric
                $row["Delta$metric"] = if ($null -ne $a.$metric -and $null -ne $b.$metric -and $a.$metric -ne '' -and $b.$metric -ne '') {
                    [double]$b.$metric - [double]$a.$metric
                }
            }
            $row.DeltaTimePercent = if ([double]$a.MedianNs -gt 0) {
                100.0 * $row.DeltaMedianNs / [double]$a.MedianNs
            }
            [pscustomobject]$row
        }
    }
}
$pairs | Export-Csv -LiteralPath $OutputPath -NoTypeInformation -Encoding UTF8
