[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.8')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$matched = Import-Csv (Join-Path $out 'boundary-matched.csv') | Where-Object Suite -eq Application
$colors = @{ Lean='#245886'; Compact='#16816f'; Uniform='#a54c24' }
$cases = 'point-local','point-coherent','point-shuffled','point-missing-root','snapshot-acquire','any-short','closest-short','regional-count','regional-copy-bounded'

$chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
try {
    $chart.Width = 1420
    $chart.Height = 620
    $chart.AntiAliasing = 'All'
    $area = $chart.ChartAreas.Add('Results')
    $area.AxisX.Interval = 1
    $area.AxisX.LabelStyle.Angle = -25
    $area.AxisX.MajorGrid.Enabled = $false
    $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
    $area.AxisY.Title = 'Public median minus direct median (ns)'
    $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
    $chart.Titles.Add('Provisional occupancy boundary cost on warmed queries').Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
    $chart.Legends.Add('Profiles').Docking = 'Bottom'
    foreach ($name in 'Lean','Compact','Uniform') {
        $series = $chart.Series.Add($name)
        $series.ChartType = 'Column'
        $series.IsXValueIndexed = $true
        $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$name])
        foreach ($case in $cases) {
            $row = $matched | Where-Object { $_.Profile -eq $name -and $_.Case -eq $case }
            $value = if ($row) { [double]$row.DeltaNs } else { 0 }
            $index = $series.Points.AddXY($case, $value)
            if (!$row) { $series.Points[$index].IsEmpty = $true }
        }
    }
    $chart.SaveImage((Join-Path $out 'boundary-cost.png'),'Png')
} finally { $chart.Dispose() }
