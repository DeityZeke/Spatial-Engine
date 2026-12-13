[CmdletBinding()]
param([string] $Directory='docs/evidence/ahff.0')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $y, $data) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1120; $chart.Height = 480; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Results')
        $area.AxisX.Interval=1; $area.AxisX.MajorGrid.Enabled=$false
        $area.AxisY.Title=$y; $area.AxisY.TitleFont=[Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking='Bottom'
        $colors='#217D91','#BB5B31','#674BA1','#36845E'
        $i=0
        foreach ($group in $data | Group-Object Series) {
            $series=$chart.Series.Add($group.Name)
            $series.ChartType='Column'; $series.IsXValueIndexed=$true
            $series.Color=[Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Length])
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.X, [double]$p.Y) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"), 'Png')
    } finally { $chart.Dispose() }
}

$encoding = Import-Csv (Join-Path $out 'encoding-fidelity.csv')
Plot 'encoding-angle' 'Direction error across 16,384 authored velocities' 'Degrees' @(
    foreach ($row in $encoding) {
        [pscustomobject]@{ Series='Median'; X=$row.Format; Y=$row.AngleP50Degrees }
        [pscustomobject]@{ Series='95th percentile'; X=$row.Format; Y=$row.AngleP95Degrees }
        [pscustomobject]@{ Series='Maximum'; X=$row.Format; Y=$row.AngleMaxDegrees }
    }
)

$timing = Import-Csv (Join-Path $out 'canonical.csv')
Plot 'sampling-paths' 'Equivalent 32 x 64 x 32 field, 10,000 requests' 'Nanoseconds per result, including proof' @(
    foreach ($profile in 'xyz','full') {
        $name = if ($profile -eq 'xyz') { 'Factorized' } else { 'Full backing' }
        foreach ($path in 'position','address','context','bulk-position','bulk-context','bulk-build-and-context') {
            $row = $timing | Where-Object { $_.Scene -eq 'matched-large' -and $_.Size -eq 10000 -and $_.Profile -eq $profile -and $_.Case -eq $path }
            $requests = if ($row.Unit -eq 'batch') { 10000 } else { 1 }
            [pscustomobject]@{ Series=$name; X=$path; Y=[double]$row.MedianNs/$requests }
        }
    }
)

Plot 'tracer-controls' 'Exact 10,000-tracer controls, including observation and integration' 'Milliseconds per integration step' @(
    foreach ($profile in 'AHFF','R2.4') {
        foreach ($scene in 'constant','nearest') {
            $selected = if ($profile -eq 'R2.4') { 'r24' } elseif ($scene -eq 'constant') { 'uniform' } else { 'xyz' }
            $row = $timing | Where-Object { $_.Scene -eq $scene -and $_.Size -eq 10000 -and $_.Profile -eq $selected -and $_.Case -eq 'tracer-step' }
            [pscustomobject]@{ Series=$profile; X=$scene; Y=[double]$row.MedianNs/8e6 }
        }
    }
)
