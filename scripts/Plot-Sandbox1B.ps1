[CmdletBinding()]
param([string] $Directory='docs/evidence/sandbox.1b')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $yTitle, $points, [switch] $Logarithmic) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1160; $chart.Height = 490; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Results')
        $area.AxisX.Interval = 1; $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.Title = $yTitle; $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        if ($Logarithmic) { $area.AxisY.IsLogarithmic = $true; $area.AxisY.Minimum = .01 }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking = 'Bottom'
        $colors = '#277E8E','#9A5FC0','#BD692F','#4276BC','#417642','#B84255','#444444'
        $i = 0
        foreach ($group in $points | Group-Object Series) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = if ($Logarithmic) { 'Line' } else { 'Column' }
            if ($Logarithmic) {
                $series.MarkerStyle = if ($i -eq 0) { 'Circle' } else { 'Diamond' }
                $series.MarkerSize = 10
                $series.BorderWidth = 2
            }
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Length])
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.X, [double]$p.Y) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"), 'Png')
    } finally { $chart.Dispose() }
}
# Categories are evenly spaced. Log panels use positive microseconds per operation.
$ops = Import-Csv "$out/operations.csv"
$memory = Import-Csv "$out/backing.csv"
$frames = Import-Csv "$out/refresh.csv"
$primary = 'compact','mutable','published'
$profiles = $primary + @('w1-t0','w1-t2','w2-t0','w2-t2')
function New-Point($series,$x,$y) { [pscustomobject]@{ Series=$series; X=$x; Y=$y } }
function Get-Time($job,$level,$profile,$operation) {
    $row = $ops.Where({$_.Job -eq $job -and $_.Level -eq $level -and $_.Profile -eq $profile -and $_.Operation -eq $operation})
    if ($row.Count -ne 1) { throw "$job $level $profile $operation missing" }
    [double]$row[0].Us
}
Plot 'extent' 'A   Full local preparation at fixed residency and surface work' 'Milliseconds per preparation' @(
    foreach ($n in 1,10,100,1000) {
        foreach ($p in $primary) { New-Point $p "$n x per axis" ((Get-Time A $n $p prepare)/1000) }
    }
)
Plot 'distance' 'B   Complete misses across absent chunks, default tiering' 'Microseconds per ray (log)' @(
    foreach ($n in 64,640,6400,64000) {
        foreach ($p in $primary) { New-Point $p "$n m" (Get-Time B 1000 $p "miss$n") }
    }
) -Logarithmic
Plot 'residency' 'C   Local and shuffled reads at increasing remote populations' 'Microseconds per short ray' @(
    foreach ($n in 64,1024,8192) {
        foreach ($op in 'localRay','remoteRay') {
            foreach ($p in $primary) { New-Point $p "$n   $op" (Get-Time C $n $p $op) }
        }
    }
)
Plot 'backing' 'C   Shared storage counted once, 8192 remote sites' 'Backing MiB (log)' @(
    foreach ($p in 'compact','published','w1-t2','w2-t2') {
        $row = $memory.Where({$_.Job -eq 'C' -and $_.Level -eq 8192 -and $_.Profile -eq $p})[0]
        New-Point 'Current' $p ([double]$row.Current/1MB)
        New-Point 'Additional for eight predecessors' $p (([double]$row.Eight-[double]$row.Current)/1MB)
    }
) -Logarithmic
Plot 'edits' 'C   Eight edits per group, current ownership, 8192 remote sites' 'Microseconds per group' @(
    foreach ($p in $profiles) {
        New-Point 'Local edit including publication' $p (Get-Time C 8192 $p group)
        New-Point 'Distributed stage and publish' $p (Get-Time C 8192 $p remoteGroups)
        $pub = $memory.Where({$_.Job -eq 'C' -and $_.Level -eq 8192 -and $_.Profile -eq $p}).PublishedUs
        New-Point 'Distributed publication only (included)' $p (($pub | Sort-Object {[double]$_})[1])
    }
)
Plot 'geometry' 'Expanded terrain   Median refresh by extracted faces and route phase' 'Milliseconds including retirement' @(
    foreach ($stage in 'empty','sparse','island','distant','warmReturn','denseReturn') {
        foreach ($p in $primary) {
            $rows = @($frames.Where({ $_.Name -eq "terrain-$p" -and $_.Stage -eq $stage }) | Sort-Object {[double]$_.Total})
            $r = $rows[[int][math]::Floor(($rows.Count-1)/2)]
            New-Point $p "$stage ($($r.Faces))" $r.Total
        }
    }
)
Plot 'wsvt' 'C   Direct and summary traversal in the same large fixture' 'Microseconds per closest ray (log)' @(
    foreach ($op in 'localRay','remoteRay','represented12','late64000','miss64000') {
        foreach ($p in 'compact','w1-t0','w1-t2','w2-t0','w2-t2') {
            New-Point $p $op (Get-Time C 8192 $p $op)
        }
    }
) -Logarithmic
