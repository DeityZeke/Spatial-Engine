[CmdletBinding()]
param(
    [Parameter(Mandatory)] [string] $SummaryPath,
    [Parameter(Mandatory)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$rows = Import-Csv -LiteralPath $SummaryPath
$output = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($output) | Out-Null
$cases = @{}
foreach ($row in $rows) {
    $key = "$($row.Group)/$($row.Case)/$($row.Axis)"
    if (!$cases.ContainsKey($key)) { $cases[$key] = @{} }
    if ($cases[$key].ContainsKey($row.Backend)) { throw "Duplicate row $key/$($row.Backend)." }
    $cases[$key][$row.Backend] = $row
}

function Get-Factors($backend) {
    $writer, $traversal, $policy, $capacity = $backend -split '\+'
    if ($writer -match '^(Split|Overlay)(.+)$') {
        return @($Matches[1], $Matches[2], $traversal, $policy, $capacity)
    }
    return @($writer, 'Explicit', $traversal, $policy, $capacity)
}

function Variant($parts) { return "$($parts[0])$($parts[1])+$(($parts[2..4]) -join '+')" }

function Matched($a, $b) {
    if (!$a -or !$b) { return $false }
    if ($a.Group -eq 'AK' -and $a.Case -match '-(capped|budget)$') {
        $fa = Get-Factors $a.Backend
        $fb = Get-Factors $b.Backend
        if ($fa[0] -ne $fb[0]) { return $false }
    }
    if ($a.Checksum -ne $b.Checksum -or $a.Operations -ne $b.Operations -or $a.Runs -ne $b.Runs) {
        throw "Mismatched observational fixture $($a.Group)/$($a.Case)/$($a.Axis) in $($a.Backend) and $($b.Backend)."
    }
    return $true
}

$labels = @('Authority','Writer','Traversal','Policy','Capacity')
$axes = @{
    0 = @('Split','Overlay')
    1 = @('Eager','Runs','Grouped','MaskSummary','Transient')
    2 = @('Scalar','Rows','Octants','Combined')
    3 = @('None','OnDemand','Snapshot','Cached','Batched','Hybrid','Eager')
    4 = @('8','128','1024','4096')
}

$changes = [Collections.Generic.List[object]]::new()
$ablations = [Collections.Generic.List[object]]::new()
foreach ($key in $cases.Keys | Sort-Object) {
    $lookup = $cases[$key]
    $variants = @($lookup.Keys | Sort-Object)
    foreach ($variant in $variants) {
        $base = $lookup[$variant]
        $a = Get-Factors $variant
        foreach ($candidate in $variants) {
            $b = Get-Factors $candidate
            $diff = @(0..4 | Where-Object { $a[$_] -ne $b[$_] })
            if ($diff.Count -eq 1) {
                $i = $diff[0]
                $from = [array]::IndexOf($axes[$i], $a[$i])
                $to = [array]::IndexOf($axes[$i], $b[$i])
                if ($from -lt 0 -or $to -le $from) { continue }
                $next = $lookup[$candidate]
                if (!(Matched $base $next)) { continue }
                $old = [double]$base.CompleteNs
                $new = [double]$next.CompleteNs
                $percent = if ($old -gt 0) { 100 * ($new / $old - 1) }
                $changes.Add([pscustomobject]@{
                    Group = $base.Group; Case = $base.Case; Axis = $base.Axis; Checksum = $base.Checksum
                    Runs = $base.Runs; Operations = $base.Operations; Factor = $labels[$i]; Control = $variant; Candidate = $candidate
                    ControlNs = $old; CandidateNs = $new; DeltaNs = $new - $old; DeltaPercent = $percent
                    ControlP90Ns = $base.SampleP90Ns; CandidateP90Ns = $next.SampleP90Ns
                    ControlLifetimeNs = $base.LifetimeNs; CandidateLifetimeNs = $next.LifetimeNs
                    ControlAllocation = $base.AllocatedBytes; CandidateAllocation = $next.AllocatedBytes
                    ControlHistory = $base.HistoricalBytes; CandidateHistory = $next.HistoricalBytes
                    ControlCache = $base.CacheBytes; CandidateCache = $next.CacheBytes
                })
            } elseif ($diff.Count -eq 2 -and $a[1] -ne 'Explicit' -and $b[1] -ne 'Explicit') {
                $i, $j = $diff
                $fromI = [array]::IndexOf($axes[$i], $a[$i])
                $fromJ = [array]::IndexOf($axes[$j], $a[$j])
                $toI = [array]::IndexOf($axes[$i], $b[$i])
                $toJ = [array]::IndexOf($axes[$j], $b[$j])
                if ($fromI -lt 0 -or $fromJ -lt 0 -or $toI -le $fromI -or $toJ -le $fromJ) { continue }
                $first = $a.Clone()
                $second = $a.Clone()
                $first[$i] = $b[$i]
                $second[$j] = $b[$j]
                $onlyA = $lookup[(Variant $first)]
                $onlyB = $lookup[(Variant $second)]
                $both = $lookup[$candidate]
                if (!(Matched $base $onlyA) -or !(Matched $base $onlyB) -or !(Matched $base $both)) { continue }
                $t0 = [double]$base.CompleteNs
                $ta = [double]$onlyA.CompleteNs
                $tb = [double]$onlyB.CompleteNs
                $tab = [double]$both.CompleteNs
                $percent = if ($t0 -gt 0) { 100 * ($tab / $t0 - 1) }
                $ablations.Add([pscustomobject]@{
                    Group = $base.Group; Case = $base.Case; Axis = $base.Axis; Checksum = $base.Checksum
                    Operations = $base.Operations; FactorA = $labels[$i]; FactorB = $labels[$j]
                    Baseline = $variant; AOnly = $onlyA.Backend; BOnly = $onlyB.Backend; Both = $candidate
                    BaselineNs = $t0; AOnlyNs = $ta; BOnlyNs = $tb; BothNs = $tab
                    CombinedDeltaNs = $tab - $t0; CombinedDeltaPercent = $percent
                    AAddedToBNs = $tab - $tb; BAddedToANs = $tab - $ta; InteractionNs = $tab - $ta - $tb + $t0
                    BaselineP90Ns = $base.SampleP90Ns; AOnlyP90Ns = $onlyA.SampleP90Ns; BOnlyP90Ns = $onlyB.SampleP90Ns; BothP90Ns = $both.SampleP90Ns
                })
            }
        }
    }
}
if ($changes.Count -ne 0) { $changes | Export-Csv -LiteralPath (Join-Path $output 'one-change.csv') -NoTypeInformation -Encoding UTF8 }
if ($ablations.Count -ne 0) { $ablations | Export-Csv -LiteralPath (Join-Path $output 'pairs.csv') -NoTypeInformation -Encoding UTF8 }
"$($changes.Count) one-change comparisons and $($ablations.Count) four-way ablations."
