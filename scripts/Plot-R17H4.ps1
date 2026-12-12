[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h4')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$results = Import-Csv (Join-Path $out 'native/summary.csv') | Where-Object Suite -eq Application
$work = Import-Csv (Join-Path $out 'publication-work.csv')
$h16 = Import-Csv (Join-Path $out 'h16-streaming.csv')
$names = @{ flat='Native flat'; hash64='Native Hash64'; hash256='Native Hash256'; explicit256='Explicit Hash256' }
$colors = '#245886','#af5526','#16816f','#6d569c','#6d761e','#a8436d','#575b66','#3c7690'
$us = [string][char]0xB5 + 's'

function Plot($file,$title,$unit,$xTitle,$points,[switch]$Log,[switch]$Line,[switch]$Categories) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200
        $chart.Height = 580
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('data')
        $area.AxisX.Title = $xTitle
        $area.AxisY.Title = $unit
        $area.AxisX.TitleFont = $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisY.IsLogarithmic = $Log.IsPresent
        if ($Log) { $area.AxisY.IsStartedFromZero = $false }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',18,[Drawing.FontStyle]::Bold)
        if (!$Categories) { $chart.Legends.Add('series').Docking = 'Bottom' }
        else { $area.AxisX.LabelStyle.Angle = -24 }
        $index = 0
        foreach ($g in ($points | Group-Object { $_.Series })) {
            $label = if ($names.ContainsKey($g.Name)) { $names[$g.Name] } else { $g.Name }
            $series = $chart.Series.Add($label)
            $series.ChartType = if ($Line) { 'Line' } elseif ($Log) { 'Point' } else { 'Column' }
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$index % $colors.Count])
            if ($Log -or $Line) {
                $series.MarkerStyle = @('Circle','Diamond','Triangle','Square','Cross')[$index % 5]
                $series.MarkerSize = 9 + $index % 3
                $series.BorderWidth = 2
            }
            $index++
            foreach ($p in $g.Group) { [void]$series.Points.AddXY([string]$p.Label, [double]$p.Value) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"), 'Png')
    } finally { $chart.Dispose() }
}

Plot 'local-scaling' 'Fixed native edit with eight retained views' "Median $us per cycle (log scale)" 'Resident roots' -Log -Line @(
    foreach ($r in ($results | Where-Object { $_.Scene -eq 'scale' -and $_.Case -eq 'fixed-local-history-8' -and $_.Profile -in 'flat','hash64','hash256' } |
        Sort-Object Profile,{[int]$_.Size})) {
        @{ Series=$r.Profile; Label='{0:N0}' -f [int]$r.Size; Value=[double]$r.Ns/1000 }
    }
)
Plot 'entries-copied' 'Directory entries copied by one fixed local edit' 'Copied entries (log scale)' 'Resident roots' -Log -Line @(
    foreach ($r in ($work | Where-Object { $_.Scene -eq 'scale' -and $_.Case -eq 'fixed-local-history-8' -and $_.Run -eq 1 -and $_.Profile -in 'flat','hash64','hash256' } |
        Sort-Object Profile,{[int]$_.Size})) {
        @{ Series=$r.Profile; Label='{0:N0}' -f [int]$r.Size; Value=[long]$r.EntriesCopied }
    }
)
Plot 'history' 'Historical backing at 10,000 resident native roots' 'Additional tracked KiB (log scale)' 'Held revisions' -Log -Line @(
    foreach ($r in ($work | Where-Object { $_.Scene -eq 'scale' -and $_.Size -eq 10000 -and $_.Run -eq 1 -and [int]$_.Held -gt 0 } |
        Sort-Object Profile,{[int]$_.Held})) {
        @{ Series=$r.Profile; Label=$r.Held; Value=[double]$r.AdditionalHistory/1024 }
    }
)
Plot 'density' 'Root replacements at 4,096 resident native roots' "Median $us per publication (log scale)" 'Changed roots' -Log -Line @(
    foreach ($r in ($results | Where-Object { $_.Scene -eq 'density' -and $_.Case -like 'distributed-*' } |
        Sort-Object Profile,{[int]($_.Case -replace '^distributed-','')})) {
        @{ Series=$r.Profile; Label=$r.Case -replace '^distributed-',''; Value=[double]$r.Ns/1000 }
    }
)
Plot 'complete' 'Complete local publication and point workload at 10,000 roots' "Median $us per cycle (log scale)" 'Point requests after publication' -Log -Line @(
    foreach ($r in ($results | Where-Object { $_.Scene -eq 'mixed' -and $_.Size -eq 10000 -and $_.Case -like 'point-per-publish-*' } |
        Sort-Object Profile,{[int]($_.Case -replace '^point-per-publish-','')})) {
        @{ Series=$r.Profile; Label=$r.Case -replace '^point-per-publish-',''; Value=[double]$r.Ns/1000 }
    }
)

$short = @{ 'frozen-native-regions'='Frozen H3 native'; 'native-regions'='Native flat'; 'native-hash64-regions'='Native Hash64'
    'native-hash256-regions'='Native Hash256'; 'compact-pages-regions'='Explicit flat'; 'hash64-pages-regions'='Explicit Hash64'
    'hashed-pages-regions'='Explicit Hash256'; 'brick-grid'='Brick grid'; pruned='Pruned immediate' }
Plot 'h16' 'H16 streaming two roots amid 10,000 resident roots' "Median $us per cycle (log scale)" 'Representation' -Log -Categories @(
    foreach ($r in ($h16 | Sort-Object {[double]$_.Ns})) {
        @{ Series='H16'; Label=$short[$r.Profile]; Value=[double]$r.Ns/1000 }
    }
)
