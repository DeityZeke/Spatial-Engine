[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $SummaryPath,
    [Parameter(Mandatory)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$data = Import-Csv -LiteralPath $SummaryPath
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($output) | Out-Null
$values = @{}
$variants = @($data.Backend | Sort-Object -Unique)
foreach ($row in $data) {
    $key = "$($row.Group)/$($row.Case)/$($row.Axis)"
    if (!$values.ContainsKey($key)) { $values[$key] = @{} }
    $values[$key][$row.Backend] = $row
}

function Make-Comparison($base, $candidate, $offset) {
    $percent = if ([double]$base.MedianNs -gt 0) { 100 * ([double]$candidate.MedianNs / [double]$base.MedianNs - 1) }
    [pscustomobject]@{
        Group = $base.Group; Case = $base.Case; Axis = $base.Axis; Runs = $base.Runs; Checksum = $base.Checksum
        Operations = $base.Operations; Baseline = $base.Backend; Candidate = $candidate.Backend; Changed = $offset
        BaselineNs = [double]$base.MedianNs; CandidateNs = [double]$candidate.MedianNs
        DeltaNs = [double]$candidate.MedianNs - [double]$base.MedianNs
        DeltaPercent = $percent
        BaselineP90Ns = $base.SampleP90Ns; CandidateP90Ns = $candidate.SampleP90Ns
        BaselineMinNs = $base.RunMinNs; BaselineMaxNs = $base.RunMaxNs
        CandidateMinNs = $candidate.RunMinNs; CandidateMaxNs = $candidate.RunMaxNs
        BaselineAllocatedBytes = $base.AllocatedBytesPerOp; CandidateAllocatedBytes = $candidate.AllocatedBytesPerOp
        BaselineTrackedBytes = $base.TrackedBytes; CandidateTrackedBytes = $candidate.TrackedBytes
        BaselineHistoricalBytes = $base.HistoricalTrackedBytes; CandidateHistoricalBytes = $candidate.HistoricalTrackedBytes
    }
}

function Compare-Row($base, $candidate) {
    if (!$candidate -or $candidate.Checksum -ne $base.Checksum -or $candidate.Operations -ne $base.Operations -or $candidate.Runs -ne $base.Runs) {
        throw "Unmatched fixture $($base.Group)/$($base.Case)/$($base.Axis)/$($base.Backend)."
    }
}

$axes = @('Layout', 'Backing', 'Directory', 'Routing', 'Traversal')
$preferred = @('', 'Sibling', 'Flat', 'Dda', 'Scalar')
$one = foreach ($baseline in $variants) {
    $original = $baseline -split '\+'
    foreach ($candidate in $variants) {
        $chosen = $candidate -split '\+'
        $different = @(1..4 | Where-Object { $original[$_] -ne $chosen[$_] })
        if ($original[0] -ne $chosen[0] -or $different.Count -ne 1) { continue }
        $first = $different[0]
        $directoryControl = $first -eq 2 -and $original[2] -eq 'Hash256' -and $chosen[2] -in 'Hash64','Spatial256'
        if ($chosen[$first] -eq $preferred[$first]) { continue }
        if ($original[$first] -ne $preferred[$first] -and $first -ne 1 -and !$directoryControl) { continue }
        if ($first -eq 1 -and $original[1] -ne 'Sibling' -and (
            "$($original[1])/$($chosen[1])" -notin @('ParentPacked/ParentPackedPoints','ParentPacked/ParentPackedFields',
                'ParentHybrid/ParentHybridFields','ParentHybridFields/ParentHybridSingle'))) { continue }
        foreach ($key in $values.Keys | Sort-Object) {
            $base = $values[$key][$baseline]
            if (!$base) { continue }
            $other = $values[$key][$candidate]
            Compare-Row $base $other
            Make-Comparison $base $other $axes[$first]
        }
    }
}
if ($one) { $one | Export-Csv -LiteralPath (Join-Path $output 'one-change.csv') -NoTypeInformation -Encoding UTF8 }

$pairs = foreach ($baseline in $variants) {
    $original = $baseline -split '\+'
    foreach ($both in $variants) {
        $chosen = $both -split '\+'
        $different = @(1..4 | Where-Object { $original[$_] -ne $chosen[$_] })
        if ($original[0] -ne $chosen[0] -or $different.Count -ne 2) { continue }
        $first, $second = $different
        if ($original[$second] -ne $preferred[$second]) { continue }
        if ($original[$first] -ne $preferred[$first] -and (
            $first -ne 1 -or "$($original[1])/$($chosen[1])" -notin @('ParentPacked/ParentPackedPoints',
                'ParentPacked/ParentPackedFields','ParentHybrid/ParentHybridFields','ParentHybridFields/ParentHybridSingle'))) { continue }
        $a = $original.Clone()
        $b = $original.Clone()
        $a[$first] = $chosen[$first]
        $b[$second] = $chosen[$second]
        $a = $a -join '+'
        $b = $b -join '+'
        if ($a -notin $variants -or $b -notin $variants) { continue }
        foreach ($key in $values.Keys | Sort-Object) {
            $base = $values[$key][$baseline]
            if (!$base) { continue }
            $onlyA = $values[$key][$a]
            $onlyB = $values[$key][$b]
            $composed = $values[$key][$both]
            Compare-Row $base $onlyA
            Compare-Row $base $onlyB
            Compare-Row $base $composed
            $t0 = [double]$base.MedianNs
            $ta = [double]$onlyA.MedianNs
            $tb = [double]$onlyB.MedianNs
            $tab = [double]$composed.MedianNs
            $percent = if ($t0 -gt 0) { 100 * ($tab / $t0 - 1) }
            [pscustomobject]@{
                Group = $base.Group; Case = $base.Case; Axis = $base.Axis; Runs = $base.Runs; Checksum = $base.Checksum
                Operations = $base.Operations; FactorA = $axes[$first]; FactorB = $axes[$second]
                Baseline = $baseline; AOnly = $a; BOnly = $b; Both = $both
                BaselineNs = $t0; AOnlyNs = $ta; BOnlyNs = $tb; BothNs = $tab
                CombinedDeltaNs = $tab - $t0
                CombinedDeltaPercent = $percent
                AAddedToBNs = $tab - $tb; BAddedToANs = $tab - $ta; InteractionNs = $tab - $ta - $tb + $t0
                BaselineP90Ns = $base.SampleP90Ns; AOnlyP90Ns = $onlyA.SampleP90Ns; BOnlyP90Ns = $onlyB.SampleP90Ns; BothP90Ns = $composed.SampleP90Ns
                BaselineAllocatedBytes = $base.AllocatedBytesPerOp; AOnlyAllocatedBytes = $onlyA.AllocatedBytesPerOp
                BOnlyAllocatedBytes = $onlyB.AllocatedBytesPerOp; BothAllocatedBytes = $composed.AllocatedBytesPerOp
            }
        }
    }
}
if ($pairs) { $pairs | Export-Csv -LiteralPath (Join-Path $output 'pairs.csv') -NoTypeInformation -Encoding UTF8 }
"$(@($one).Count) one-change comparisons and $(@($pairs).Count) four-way ablations."
