[CmdletBinding()]
param([string] $Directory='docs/evidence/r2.3')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $x, $y, $points, [switch]$Log) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200; $chart.Height = 500; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Results')
        $area.AxisX.Title = $x; $area.AxisY.Title = $y
        $area.AxisX.TitleFont = $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI', 12)
        $area.AxisX.MajorGrid.Enabled = $false; $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        if ($Log) {
            $area.AxisX.IsLogarithmic = $area.AxisY.IsLogarithmic = $true
            $area.AxisX.Minimum = 10; $area.AxisX.Interval = 1; $area.AxisX.LabelStyle.Format = 'N0'
            $area.AxisY.IsStartedFromZero = $false
        } else { $area.AxisX.Interval = 1 }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI', 17, [Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking = 'Bottom'
        $colors = '#217D91','#BD602B','#36845E','#8B53A5','#A44C68'
        $i = 0
        foreach ($group in $points | Group-Object { $_.Series }) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = if ($Log) { 'Line' } else { 'Column' }
            $series.IsXValueIndexed = !$Log
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i % $colors.Length])
            $series.MarkerStyle = @('Circle','Square','Diamond','Triangle','Cross')[$i % 5]
            $series.MarkerSize = 7; $series.BorderWidth = 2; $i++
            foreach ($p in $group.Group) {
                if ($Log) { [void]$series.Points.AddXY([double]$p.X, [double]$p.Y) }
                else { [void]$series.Points.AddXY([string]$p.X, [double]$p.Y) }
            }
        }
        $chart.SaveImage((Join-Path $out "$file.png"),'Png')
    } finally { $chart.Dispose() }
}

$timing = Import-Csv (Join-Path $out 'summary.csv')
$names = @{ 'vertical-5'='Direct'; 'evidence-5'='Prepared evidence'; 'correction-5'='Prepared correction'; 'final-5'='Prepared final velocity' }
Plot 'directional-particle-scaling' 'Exact directional model with single-height reuse' 'Particles' 'Median milliseconds per complete step' -Log @(
    foreach ($r in $timing | Where-Object { $_.Scene -eq 'uniform' -and $names.ContainsKey($_.Profile) } | Sort-Object Profile,{ [int]$_.Size }) {
        @{ Series=$names[$r.Profile]; X=$r.Size; Y=([double]$r.Ns/1e6) }
    }
)
$fidelity = Import-Csv (Join-Path $out 'spatial-fidelity.csv')
Plot 'directional-spatial-error' 'Directional fidelity against the depth-7 vertical model' 'Configuration' 'RMS velocity difference (domain units/s)' @(
    foreach ($profile in '3','5','6','7','horizontal') {
        $row = $fidelity | Where-Object { $_.Run -eq '1' -and $_.Profile -eq $profile }
        $label = if ($profile -eq 'horizontal') { 'Depth 7, horizontal' } else { "Depth $profile, vertical" }
        @{ Series='Velocity RMS'; X=$label; Y=[double]$row.Rms }
    }
)
$temporal = Import-Csv (Join-Path $out 'temporal-fidelity.csv')
Plot 'directional-temporal-error' 'Held time and held geometry at 60 Hz integration' 'Policy and fixture' 'RMS velocity difference (domain units/s)' @(
    foreach ($change in @(@('rotate-slow', 'Wind: slow rotation'), @('rotate-fast', 'Wind: fast rotation'),
        @('door', 'Geometry: door'), @('frequent', 'Geometry: frequent edits'))) {
        $row = $temporal | Where-Object { $_.Run -eq '1' -and $_.Scene -eq $change[0] }
        @{ Series='Velocity RMS'; X=$change[1]; Y=[double]$row.Rms }
    }
)
