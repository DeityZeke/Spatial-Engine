[CmdletBinding()]
param([string] $Directory='docs/evidence/r2.2')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out=(Resolve-Path -LiteralPath $Directory).Path
$palette='#217D91','#BD602B','#36845E','#8B53A5'
function Plot($file,$title,$x,$y,$points,[switch]$Log) {
    $chart=[Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width=1200; $chart.Height=570; $chart.AntiAliasing='All'
        $area=$chart.ChartAreas.Add('Results')
        $area.AxisX.Title=$x; $area.AxisY.Title=$y
        $area.AxisX.TitleFont=$area.AxisY.TitleFont=[Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.MajorGrid.Enabled=$false; $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        if ($Log) {
            $area.AxisX.IsLogarithmic=$area.AxisY.IsLogarithmic=$true
            $area.AxisX.Minimum=1; $area.AxisX.Interval=1; $area.AxisX.LabelStyle.Format='N0'
            $area.AxisY.IsStartedFromZero=$false
        } else { $area.AxisX.Interval=1 }
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking='Bottom'
        $i=0
        foreach ($g in $points | Group-Object { $_.Series }) {
            $series=$chart.Series.Add($g.Name)
            $series.ChartType=if ($Log) {'Line'} else {'Column'}
            $series.IsXValueIndexed=!$Log
            $series.Color=[Drawing.ColorTranslator]::FromHtml($palette[$i % $palette.Length])
            $series.MarkerStyle=@('Circle','Square','Diamond','Triangle')[$i % 4]; $series.MarkerSize=7; $series.BorderWidth=2; $i++
            foreach ($p in $g.Group) {
                if ($Log) { [void]$series.Points.AddXY([double]$p.X,[double]$p.Y) }
                else { [void]$series.Points.AddXY([string]$p.X,[double]$p.Y) }
            }
        }
        $chart.SaveImage((Join-Path $out "$file.png"),'Png')
    } finally { $chart.Dispose() }
}
$timing=@(Import-Csv (Join-Path $out 'summary.csv')) + @(Import-Csv (Join-Path $out 'crossover/summary.csv'))
$names=@{ 'direct-5-9-Compact'='Direct'; 'dense-5-9-Compact'='Dense'; 'lazy-5-9-Compact'='On-demand' }
Plot 'shelter-crossover' 'Exact depth-5 shelter in a 32-by-32 region' 'Particles' 'Median microseconds per complete step' -Log @(
    foreach ($r in $timing | Where-Object { $_.Scene -eq 'uniform' -and $names.ContainsKey($_.Profile) } | Sort-Object Profile,{[int]$_.Size}) {
        @{ Series=$names[$r.Profile]; X=$r.Size; Y=([double]$r.Ns/1e3) }
    }
)
$work=Import-Csv (Join-Path $out 'work-and-memory.csv')
Plot 'shelter-cold-crossover' 'First exact step with fresh preparation storage' 'Particles' 'Median microseconds for the first step' -Log @(
    foreach ($g in $work | Where-Object { $_.Scene -eq 'uniform' -and [int]$_.Size -le 256 -and $names.ContainsKey($_.Profile) } |
        Group-Object Size,Profile | Sort-Object { [int]$_.Group[0].Size }) {
        $r=$g.Group[0]
        $sorted=@($g.Group.ColdNs | ForEach-Object { [double]$_ } | Sort-Object)
        @{ Series=$names[$r.Profile]; X=$r.Size; Y=$sorted[1]/1e3 }
    }
)
$fidelity=Import-Csv (Join-Path $out 'temporal-fidelity.csv')
$changes=@{ 'magnitude'='Magnitude'; 'rotate-slow'='Slow rotation'; 'rotate-fast'='Fast rotation'; 'independent'='Fast rotation + edits' }
Plot 'shelter-temporal-error' 'Velocity error with wind updated every fourth integration step' 'Source dynamics' 'RMS velocity error (domain units/s)' @(
    foreach ($key in 'magnitude','rotate-slow','rotate-fast','independent') {
        $r=$fidelity | Where-Object { $_.Run -eq '1' -and $_.Scene -eq $key -and $_.Profile -like 'held-wind-*' }
        @{ Series='Held wind'; X=$changes[$key]; Y=[double]$r.VelocityRms }
    }
)
