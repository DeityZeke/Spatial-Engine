[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h2')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$app = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$dist = Import-Csv (Join-Path $out 'distances/summary.csv')
$diagnostics = Import-Csv (Join-Path $out 'diagnostics.csv')
$names = @{
    loose='Loose octree'; 'frozen-region-columns'='Frozen H1 expanding boxes'; 'region-columns'='H1 expanding boxes'
    'distance-sorted'='Near-first sorted children'; 'distance-best'='Best-first frontier'; 'distance-mask'='Seeded frontier with masks'
    'distance-axes'='Seeded frontier, parent axes'; 'distance-binary'='Binary tree'; 'distance-pages'='Compact pages'
    'root-scan'='Resident scan'; 'root-seed'='Local seed'; midpoint='Existing midpoint index'
}
$palette = '#23699c','#ac552a','#137967','#7458a1','#52616c'
$us = [string][char]0xB5 + 's'

function Graph($name,$title,$unit,$points,[switch]$Log,[switch]$Sweep) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1170
        $chart.Height = 560
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('data')
        $area.AxisY.Title = $unit
        $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisY.IsLogarithmic = $Log.IsPresent
        if ($Log) { $area.AxisY.IsStartedFromZero = $false }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',18,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('series').Docking = 'Bottom'
        $i = 0
        foreach ($g in ($points | Group-Object { $_['Series'] })) {
            $label = if($names.ContainsKey($g.Name)) { $names[$g.Name] } else { $g.Name }
            $series = $chart.Series.Add($label)
            $series.ChartType = if ($Sweep) { 'Line' } elseif ($Log) { 'Point' } else { 'Column' }
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($palette[$i % $palette.Count])
            if ($Log -or $Sweep) {
                $series.MarkerStyle = @('Circle','Diamond','Triangle','Square')[$i % 4]
                $series.MarkerSize = 14 - 2 * $i
                $series.BorderWidth = 2
            }
            $i++
            foreach ($row in $g.Group) { [void]$series.Points.AddXY([string]$row.Label,[double]$row.Value) }
        }
        $chart.SaveImage((Join-Path $out "$name.png"),'Png')
    } finally { $chart.Dispose() }
}

Graph 'nearest-by-k' 'Exact nearest by requested count at 10,000 objects' "Median $us/query (log scale)" -Log -Sweep @(foreach ($r in $app |
    Where-Object { $_.Scene -eq 'objects' -and $_.Size -eq 10000 -and $_.Job -eq 'H04' -and $_.Profile -in 'loose','frozen-region-columns','distance-sorted','distance-best','distance-mask' } |
    Sort-Object Profile,{ [int]($_.Case -replace 'nearest-','') }) {
    @{Series=$r.Profile; Label=($_.Case -replace 'nearest-',''); Value=[double]$r.Ns/1000}
})
Graph 'nearest-scale' 'Exact nearest eight by object population' "Median $us/query (log scale)" -Log -Sweep @(foreach ($r in $app |
    Where-Object { $_.Scene -eq 'objects' -and $_.Case -eq 'nearest-8' -and $_.Profile -in 'loose','frozen-region-columns','distance-sorted','distance-best','distance-mask' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{Series=$r.Profile; Label=$r.Size; Value=[double]$r.Ns/1000}
})
Graph 'nearest-surface' 'Exact nearest eight on noisy surface points' "Median $us/query" -Sweep @(foreach ($r in @($app)+@($dist) |
    Where-Object { $_.Scene -eq 'surface' -and $_.Case -eq 'nearest-8' -and $_.Profile -in 'loose','distance-sorted','distance-best' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{Series=$r.Profile; Label=$r.Size; Value=[double]$r.Ns/1000}
})
Graph 'payload-work' 'Exact distance calculations across eight nearest-eight queries' 'Exact distances (log scale)' -Log @(foreach ($g in ($diagnostics |
    Where-Object { $_.K -eq 8 -and $_.Profile -in 'loose','region-columns','distance-sorted','distance-best','distance-mask' } |
    Group-Object Scene,Profile | Sort-Object Name)) {
    $first=$g.Group[0]
    @{Series=$first.Profile; Label="$($first.Size) $($first.Scene)"; Value=($g.Group.Payloads | Measure-Object -Sum).Sum}
})
Graph 'sparse-roots' 'Distance discovery at 10,000 sparse roots' "Median $us/query (log scale)" -Log @(foreach ($r in $dist |
    Where-Object { $_.Scene -eq 'roots' -and $_.Size -eq 10000 -and $_.Case -ne 'root-churn-publication' } |
    Sort-Object Profile,Case) {
    @{Series=$r.Profile; Label=$r.Case; Value=[double]$r.Ns/1000}
})
Graph 'mixed' 'Point, box, radius, nearest, line of sight and relocation' "Median $us/cycle" @(foreach ($r in $dist |
    Where-Object { $_.Scene -eq 'mixed' -and $_.Profile -in 'loose','region-columns','distance-sorted','distance-best','distance-mask' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{Series=$r.Profile; Label="$($r.Size) objects"; Value=[double]$r.Ns/1000}
})
Graph 'frontier' 'Best-first frontier peak across eight exact nearest-eight queries' 'Peak queued regions' @(foreach ($g in ($diagnostics |
    Where-Object { $_.K -eq 8 -and $_.Profile -in 'loose','distance-best','distance-axes','distance-mask' } |
    Group-Object Scene,Profile | Sort-Object Name)) {
    $first=$g.Group[0]
    @{Series=$first.Profile; Label="$($first.Size) $($first.Scene)"; Value=($g.Group.PeakFrontier | Measure-Object -Maximum).Maximum}
})
