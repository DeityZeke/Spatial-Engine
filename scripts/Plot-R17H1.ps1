[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h1')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$app = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$diagnostics = Import-Csv (Join-Path $out 'diagnostics.csv')
$regions = Import-Csv (Join-Path $out 'regions/summary.csv') | Where-Object Suite -eq Application
$names = @{
    loose='Loose octree'; 'frozen-item-bins'='Original bins'; 'region-columns'='Retained columns'; 'region-pages'='Retained pages'
    'item-bins'='Original bins'; 'frozen-compact-pages'='Original compact pages'; 'compact-pages-regions'='Retained compact pages'
    pruned='Pruned + loose'; 'region-shape'='Shape-aware columns'; contained='Adaptive + containment'
    nominal='Nominal roots'; resident='Resident root scan'; present='Present children'; mask='Footprint masks'
}
$palette = '#23699c','#ac552a','#137967','#7458a1','#52616c'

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
            if ($Log) {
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

$us = [string][char]0xB5 + 's'
Graph 'box-scale' 'Exact box query by object population' "Median $us/query (log scale)" -Log -Sweep @(foreach ($r in $app |
    Where-Object { $_.Scene -eq 'objects' -and $_.Case -eq 'box-32' -and $_.Profile -in 'loose','frozen-item-bins','region-columns' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{ Series=$r.Profile; Label=$r.Size; Value=[double]$r.Ns/1000 }
})
Graph 'radius-selectivity' 'Exact radius queries at 10,000 objects' "Median $us/query" @(foreach ($r in $app |
    Where-Object { $_.Scene -eq 'objects' -and $_.Size -eq 10000 -and $_.Job -eq 'H03' -and $_.Profile -in 'loose','region-columns','region-shape' } |
    Sort-Object Profile,{ [int]($_.Case -replace 'radius-','') }) {
    @{ Series=$r.Profile; Label="$($r.Case)  ($($r.Results) exact)"; Value=[double]$r.Ns/1000 }
})
Graph 'collision-work' 'Collision subset discovery at 10,000 objects' 'Visits or probes (log scale)' -Log @(foreach ($d in $diagnostics |
    Where-Object { $_.Job -eq 'H07' -and $_.Profile -in 'item-bins','region-columns','region-pages' } | Sort-Object Profile) {
    @{ Series=$d.Profile; Label='Root directory'; Value=[double]$d.RootProbes }
    @{ Series=$d.Profile; Label='Branches'; Value=[double]$d.PhysicalBranches }
    @{ Series=$d.Profile; Label='Terminals'; Value=[double]$d.TerminalLoads }
})
Graph 'collision-time' 'Collision broad phase and complete exact workload' 'Elapsed ms per subset (log scale)' -Log @(foreach ($d in $diagnostics |
    Where-Object { $_.Job -eq 'H07' -and $_.Profile -in 'item-bins','region-columns','region-pages' } | Sort-Object Profile) {
    $p = if($d.Profile -eq 'item-bins') { 'frozen-item-bins' } else { $d.Profile }
    $cycle = $app | Where-Object { $_.Size -eq 10000 -and $_.Job -eq 'H07' -and $_.Profile -eq $p }
    @{ Series=$d.Profile; Label='Instrumented discovery'; Value=[double]$d.DiscoveryNs/1e6 }
    @{ Series=$d.Profile; Label='Complete uninstrumented'; Value=[double]$cycle.Ns/1e6 }
})
Graph 'root-discovery' 'Fixed local versus broad count at 10,000 sparse roots' "Median $us/query (log scale)" -Log @(foreach ($r in $regions |
    Where-Object { $_.Scene -eq 'sparse' -and $_.Size -eq 10000 -and $_.Case -in 'fixed-local-count','wide-root-scan-count' -and $_.Profile -in 'contained','nominal','resident' } |
    Sort-Object Profile,Case) {
    @{ Series=$r.Profile; Label=$r.Case; Value=[double]$r.Ns/1000 }
})
Graph 'output-volume' 'Count versus materialized cells on dense terrain' "Median $us/query (log scale)" -Log -Sweep @(foreach ($r in $regions |
    Where-Object { $_.Scene -eq 'dense' -and $_.Profile -eq 'contained' -and $_.Case -notlike 'outside*' } |
    Sort-Object { [int]$_.Results },Case) {
    @{ Series=$(if ($r.Case.EndsWith('-cells')) { 'Write cells and hash output' } else { 'Count only' }); Label="$($r.Results) occupied cells"; Value=[double]$r.Ns/1000 }
})
Graph 'mixed' 'Complete mixed cycle with edits, relocation and 48 rays' "Median $us/cycle" @(foreach ($r in $app |
    Where-Object { $_.Job -eq 'H18' -and $_.Profile -in 'frozen-compact-pages','compact-pages-regions','pruned' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{ Series=$r.Profile; Label="$($r.Size) sparse control setting"; Value=[double]$r.Ns/1000 }
})
