[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h5')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$app = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$evaluation = Import-Csv (Join-Path $out 'evaluation/summary.csv') | Where-Object Suite -eq Application
$best = Import-Csv (Join-Path $out 'matrix-b-h01-h18.csv')
$memory = Import-Csv (Join-Path $out 'memory-allocation-history.csv')
$palette = '#245886','#a54c24','#16816f','#7653a0','#676c36','#a3406b','#3e5e64'
$us = [string][char]0xB5 + 's'

function Plot($name,$title,$x,$y,$points,[switch]$Log,[switch]$Connect,[switch]$Parity) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200
        $chart.Height = 560
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Data')
        $area.AxisX.Title = $x
        $area.AxisY.Title = $y
        $area.AxisX.TitleFont = $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisY.IsLogarithmic = $Log.IsPresent
        if ($Log) { $area.AxisY.IsStartedFromZero = $false }
        if ($Parity) {
            $mark = [Windows.Forms.DataVisualization.Charting.StripLine]::new()
            $mark.IntervalOffset = 0
            $mark.BorderColor = [Drawing.Color]::Gray
            $mark.BorderDashStyle = 'Dash'
            $mark.BorderWidth = 2
            $area.AxisY.StripLines.Add($mark)
        }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $groups = @($points | Group-Object { $_.Series })
        if ($groups.Count -gt 1) { $chart.Legends.Add('Profiles').Docking = 'Bottom' }
        $i = 0
        foreach ($group in $groups) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = if ($Connect) { 'Line' } else { 'Point' }
            $series.Color = [Drawing.ColorTranslator]::FromHtml($palette[$i % $palette.Length])
            $series.IsXValueIndexed = $true
            $series.MarkerStyle = @('Circle','Diamond','Triangle','Square','Cross')[$i % 5]
            $series.MarkerSize = 9
            $series.BorderWidth = 2
            $i++
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.Label, [double]$p.Value) }
        }
        $chart.SaveImage((Join-Path $out "$name.png"), 'Png')
    } finally { $chart.Dispose() }
}
Plot 'capability' 'Per-job measured capability envelope' 'Representative application job' 'SpatialLab time / conventional time (log scale)' -Log -Parity @(
    foreach ($r in $best) { @{ Series='Matched case'; Label=$r.Job; Value=$r.Ratio } }
)
Plot 'nearest-k' 'Exact nearest at 10,000 ordinary objects' 'Requested neighbors' "Median $us per query" -Connect @(
    foreach ($r in ($app | Where-Object { $_.Job -eq 'H04' -and $_.Scene -eq 'objects' -and $_.Size -eq 10000 -and
        $_.Profile -in 'loose','assoc-coord','distance-sorted','distance-best','distance-mask' } |
        Sort-Object Profile,{[int]($_.Case -replace '^nearest-','')})) {
        @{ Series=$r.Profile; Label=$r.Case -replace '^nearest-',''; Value=[double]$r.Ns/1000 }
    }
)
Plot 'selectivity' 'Exact box materialization at 100,000 objects' 'Exact output count' "Median $us per query (log scale)" -Log -Connect @(
    foreach ($r in ($evaluation | Where-Object { $_.Scene -eq 'selectivity' -and $_.Size -eq 100000 } | Sort-Object Profile,{[int]$_.Results})) {
        @{ Series=$r.Profile; Label=$r.Results; Value=[double]$r.Ns/1000 }
    }
)
Plot 'ownership-history' 'Matched point and ray cycle with independent history' 'Held views (10,000 roots)' "Median $us per cycle (log scale)" -Log -Connect @(
    foreach ($r in ($evaluation | Where-Object { $_.Scene -eq 'occupancy-ownership' -and $_.Size -eq 10000 -and $_.Case -like 'occupancy-query-history-*' -and
        $_.Profile -in 'compact-pages','hashed-pages','native-hash256','pruned-cow' } | Sort-Object Profile,{[int]($_.Case -replace '^.*-','')})) {
        @{ Series=$r.Profile; Label=$r.Case -replace '^.*-',''; Value=[double]$r.Ns/1000 }
    }
)
Plot 'payload-table' 'Fixed local object edit as page-reference capacity grows' 'Configured object slots, two active' 'Allocated KiB per publication (log scale)' -Log -Connect @(
    foreach ($r in ($memory | Where-Object { $_.Case -eq 'payload-local-history-8' -and $_.Run -eq 1 } | Sort-Object Profile,{[int]$_.Size})) {
        @{ Series=$r.Profile; Label='{0:N0}' -f [int]$r.Size; Value=[double]$r.Allocation/1024 }
    }
)
