[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h3')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$app = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$supplement = Import-Csv (Join-Path $out 'associations/summary.csv') | Where-Object Suite -eq Application
$history = Import-Csv (Join-Path $out 'publication-history.csv')
$labels = @{
    loose='Loose octree'; 'frozen-distance-mask'='Frozen H2'; 'distance-mask'='H2 list bins'; 'assoc-fast'='Movement fast path'
    'assoc-coord'='Coordinate singletons'; 'assoc-terminal'='Terminal rank'; 'assoc-hash'='8-tick hash'; 'assoc-hash64'='64-tick hash'
    'cow32'='32-entry pages'; 'cow128'='128-entry pages'; 'cow512'='512-entry pages'; 'cow-full'='Whole-payload copy'
}
$palette = '#23699c','#a24924','#137967','#7458a1','#586b73','#ac3558','#777121'
$us = [string][char]0xB5 + 's'

function Plot($name,$title,$unit,$points,[switch]$Log,[switch]$Line) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200
        $chart.Height = 560
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('data')
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.Title = $unit
        $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisY.IsLogarithmic = $Log.IsPresent
        if ($Log) { $area.AxisY.IsStartedFromZero = $false }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',18,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('series').Docking = 'Bottom'
        $index = 0
        foreach ($g in ($points | Group-Object { $_.Profile })) {
            $label = if ($labels.ContainsKey($g.Name)) { $labels[$g.Name] } else { $g.Name }
            $series = $chart.Series.Add($label)
            $series.ChartType = if ($Line) { 'Line' } elseif ($Log) { 'Point' } else { 'Column' }
            $series.Color = [Drawing.ColorTranslator]::FromHtml($palette[$index % $palette.Count])
            $series.IsXValueIndexed = $true
            if ($Log -or $Line) {
                $series.MarkerStyle = @('Circle','Diamond','Triangle','Square','Cross')[$index % 5]
                $series.MarkerSize = 8 + $index % 3
                $series.BorderWidth = 2
            }
            $index++
            foreach ($row in $g.Group) {
                [void]$series.Points.AddXY([string]$row.Label,[double]$row.Value)
            }
        }
        $chart.SaveImage((Join-Path $out "$name.png"), 'Png')
    } finally { $chart.Dispose() }
}

Plot 'index-scale' 'Object index backing by population' 'Estimated index bytes per object' -Line @(foreach ($r in $supplement |
    Where-Object { $_.Scene -eq 'matrix' -and $_.Case -eq 'same-bin' -and $_.Profile -in 'distance-mask','loose','assoc-terminal','assoc-hash64' } |
    Sort-Object Profile,{[int]$_.Size}) {
    @{ Profile=$r.Profile; Label=$r.Size; Value=[double]$r.StructuralBytes/[double]$r.Size }
})

$moves = [ordered]@{ 'same-bin'='Same bin'; 'existing-to-existing'='Existing bins'; 'cross-terminal'='Cross terminal'; 'cross-root'='Cross root' }
Plot 'movement' 'Single relocation by membership transition at 10,000 objects' "Median $us per move (log scale)" -Log -Line @(
    foreach ($profile in 'distance-mask','assoc-fast','assoc-terminal','assoc-hash64','loose') {
        foreach ($state in $moves.Keys) {
            $r = $supplement | Where-Object { $_.Scene -eq 'matrix' -and $_.Size -eq 10000 -and $_.Profile -eq $profile -and $_.Case -eq $state }
            @{ Profile=$profile; Label=$moves[$state]; Value=[double]$r.Ns/1000 }
        }
    }
)

Plot 'nearest-k' 'Exact nearest by requested count at 10,000 objects' "Median $us per query (log scale)" -Log -Line @(
    foreach ($r in $app | Where-Object { $_.Scene -eq 'objects' -and $_.Size -eq 10000 -and $_.Job -eq 'H04' -and
        $_.Profile -in 'frozen-distance-mask','loose','assoc-terminal','assoc-hash64' } | Sort-Object Profile,{[int]($_.Case -replace 'nearest-','')}) {
        @{ Profile=$r.Profile; Label=$r.Case -replace 'nearest-',''; Value=[double]$r.Ns/1000 }
    }
)

Plot 'mixed' 'Complete H2 workload at 10,000 objects' "Median $us per cycle" @(
    foreach ($r in $app | Where-Object Scene -eq mixed | Sort-Object {[double]$_.Ns}) {
        @{ Profile=$r.Profile; Label='Move, publish, AABB, radius, nearest, point, and LOS'; Value=[double]$r.Ns/1000 }
    }
)

Plot 'history' 'Additional immutable backing at 10,000 objects' 'Additional tracked KiB (log scale)' -Log -Line @(
    foreach ($g in ($history | Where-Object { $_.Size -eq 10000 -and $_.Case -match 'history-(2|8|32)$' } |
        Group-Object Profile,Case | Sort-Object {$_.Group[0].Profile},{[int]($_.Group[0].Case -replace '^.*-','')})) {
        $r = $g.Group[0]
        $values = @($g.Group | ForEach-Object { [double]$_.AdditionalHistoryBytes } | Sort-Object)
        @{ Profile=$r.Profile; Label=$r.Case -replace '^.*-',''; Value=$values[1]/1024 }
    }
)
