[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r2.0')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$rows = Import-Csv (Join-Path $out 'wind-timings.csv')
$colors = '#247791','#ad5424','#347d59','#7952a0','#aa4166'

function Plot($name,$title,$x,$y,$points,[switch]$Log) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200
        $chart.Height = 570
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Main')
        $area.AxisX.Title = $x
        $area.AxisY.Title = $y
        $area.AxisX.TitleFont = $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        if ($Log) {
            $area.AxisX.IsLogarithmic = $area.AxisY.IsLogarithmic = $true
            $area.AxisX.Minimum = ($points.At | Measure-Object -Minimum).Minimum
            $area.AxisX.Interval = 1
            $area.AxisX.LabelStyle.Format = 'N0'
            $area.AxisY.IsStartedFromZero = $false
        } else {
            $area.AxisX.Interval = 1
        }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking = 'Bottom'
        $i = 0
        foreach ($group in $points | Group-Object { $_.Series }) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = 'Line'
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i % $colors.Length])
            $series.BorderWidth = 2
            $series.MarkerStyle = @('Circle','Square','Diamond','Triangle','Cross')[$i % 5]
            $series.MarkerSize = 9
            $series.IsXValueIndexed = !$Log
            $i++
            foreach ($p in $group.Group) {
                if ($Log) { [void]$series.Points.AddXY([double]$p.At,[double]$p.Value) }
                else { [void]$series.Points.AddXY([string]$p.At,[double]$p.Value) }
            }
        }
        $chart.SaveImage((Join-Path $out "$name.png"),'Png')
    } finally { $chart.Dispose() }
}

$particleLabels = @{ bilinear='Bilinear'; constant='Constant'; 'direct-control'='Direct control'; discrete='Discrete bilinear'; waves='Procedural' }
Plot 'particle-scaling' 'Complete headless advection by particle count' 'Particles' 'Median milliseconds per step' -Log @(
    foreach ($r in $rows | Where-Object Scene -eq particles | Sort-Object Profile,{[int64]$_.Size}) {
        @{ Series=$particleLabels[$r.Profile]; At=[int64]$r.Size; Value=([double]$r.OperationNs / 1e6) }
    }
)
$depthLabels = @{ 'discrete-position'='Discrete position'; 'direct-address'='Direct cell center'
    'address-conversion'='Resolve and center'; 'discrete-bulk'='Discrete bulk' }
Plot 'depth-sampling' 'Sampling the same 256 x 256 texture at different logical depths' 'Logical depth' 'Median nanoseconds per sample or conversion' @(
    foreach ($group in 'discrete-position','direct-address','address-conversion','discrete-bulk') {
        foreach ($r in $rows | Where-Object { $_.Case -like "$group-*" } | Sort-Object {[int]($_.Case -replace '^.*-')}) {
            @{ Series=$depthLabels[$group]; At=($r.Case -replace '^.*-'); Value=$r.NsPerUnit }
        }
    }
)
