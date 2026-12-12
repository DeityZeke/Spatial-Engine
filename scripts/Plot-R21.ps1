[CmdletBinding()]
param([string] $Directory='docs/evidence/r2.1')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out=(Resolve-Path -LiteralPath $Directory).Path
$timing=@(Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application)
$crossover=Join-Path $out 'crossover/summary.csv'
if (Test-Path -LiteralPath $crossover) { $timing += @(Import-Csv $crossover) }
$fidelity=Import-Csv (Join-Path $out 'temporal-fidelity.csv') | Where-Object Run -eq 1
$palette='#247791','#ac582b','#347e5a','#7c52a0','#ab416f'
function Plot($file,$title,$x,$y,$points,[switch]$Log) {
    $chart=[Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width=1200; $chart.Height=580; $chart.AntiAliasing='All'
        $area=$chart.ChartAreas.Add('Results')
        $area.AxisX.Title=$x; $area.AxisY.Title=$y
        $area.AxisX.TitleFont=$area.AxisY.TitleFont=[Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.MajorGrid.Enabled=$false
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        if ($Log) {
            $area.AxisX.IsLogarithmic=$area.AxisY.IsLogarithmic=$true
            $area.AxisX.Minimum=10
            $area.AxisX.Interval=1
            $area.AxisX.LabelStyle.Format='N0'
            $area.AxisY.IsStartedFromZero=$false
        } else { $area.AxisX.Interval=1 }
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking='Bottom'
        $i=0
        foreach ($g in $points | Group-Object { $_.Series }) {
            $series=$chart.Series.Add($g.Name)
            $series.ChartType='Line'; $series.IsXValueIndexed=!$Log
            $series.Color=[Drawing.ColorTranslator]::FromHtml($palette[$i % $palette.Length])
            $series.MarkerStyle=@('Circle','Square','Diamond','Triangle','Cross')[$i % 5]
            $series.MarkerSize=8; $series.BorderWidth=2; $i++
            foreach ($p in $g.Group) {
                if ($Log) { [void]$series.Points.AddXY([double]$p.X,[double]$p.Y) }
                else { [void]$series.Points.AddXY([string]$p.X,[double]$p.Y) }
            }
        }
        $chart.SaveImage((Join-Path $out "$file.png"),'Png')
    } finally { $chart.Dispose() }
}
$labels=@{ 'direct-5'='Quantized direct'; 'packed-5'='Dense float2'; 'lazy-5'='Lazy dense'; 'sparse-5'='Sparse' }
Plot 'exact-crossover' 'Exact depth-5 particle replay including refresh' 'Particles' 'Median milliseconds per complete step' -Log @(
    foreach ($r in $timing | Where-Object { $_.Scene -eq 'particles-uniform' -and $_.Case -eq 'exact-complete-step-5' -and $labels.ContainsKey($_.Profile) } |
        Sort-Object Profile,{[int]$_.Size}) { @{ Series=$labels[$r.Profile]; X=$r.Size; Y=([double]$r.Ns/1e6) } }
)
$sourceLabels=@{ constant='Constant'; 'wave-slow'='Slow procedural'; 'wave-fast'='Fast procedural'
    'drift-slow'='Slow texture drift'; 'drift-fast'='Fast texture drift' }
Plot 'temporal-error' 'Velocity error from held regional samples at 60 Hz integration' 'Prepared refresh rate (Hz)' 'RMS velocity error (domain units/s)' @(
    foreach ($r in $fidelity | Where-Object { [int]$_.RefreshHz -gt 0 } | Sort-Object Source,{[int]$_.RefreshHz}) {
        @{ Series=$sourceLabels[$r.Source]; X=$r.RefreshHz; Y=$r.RmsVelocityError }
    }
)
