[CmdletBinding()]
param([string] $Directory='docs/evidence/r2.4')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $x, $y, $points) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1260; $chart.Height = 510; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Results')
        $area.AxisX.Title=$x; $area.AxisY.Title=$y
        $area.AxisX.TitleFont=$area.AxisY.TitleFont=[Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.MajorGrid.Enabled=$false; $area.AxisX.Interval=1
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking='Bottom'
        $colors='#BD602B','#217D91','#36845E','#8B53A5'
        $i=0
        foreach ($group in $points | Group-Object { $_.Series }) {
            $series=$chart.Series.Add($group.Name)
            $series.ChartType='Column'; $series.IsXValueIndexed=$true
            $series.Color=[Drawing.ColorTranslator]::FromHtml($colors[$i % $colors.Length]); $i++
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.X, [double]$p.Y) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"), 'Png')
    } finally { $chart.Dispose() }
}

$timing = Import-Csv (Join-Path $out 'summary.csv')
$profiles = [ordered]@{ direct='Direct'; single='Single direction'; cell='Per-cell evidence'; cellfinal='Per-cell final' }
$scenes = [ordered]@{ 'coherent2'='Two coherent'; 'coherent4'='Four coherent'; 'interleaved8'='Eight interleaved';
    'smooth-discrete'='Smooth discrete' }
Plot 'varying-direction-cost' 'Exact integrated wind at 10,000 particles' 'Direction fixture' 'Median milliseconds per complete step' @(
    foreach ($profile in $profiles.Keys) {
        foreach ($scene in $scenes.Keys) {
            $row = $timing | Where-Object { $_.Scene -eq $scene -and $_.Size -eq '10000' -and $_.Profile -eq $profile }
            if (!$row) { throw "Missing chart row $scene/$profile" }
            @{ Series=$profiles[$profile]; X=$scenes[$scene]; Y=[double]$row.Ns / 1e6 }
        }
    }
)

$fidelity = Import-Csv (Join-Path $out 'temporal-fidelity.csv')
Plot 'held-input-error' 'Explicitly held wind and geometry at 60 Hz integration' 'Source or publication workload' 'RMS velocity difference (domain units/s)' @(
    foreach ($scene in 'magnitude-slow','magnitude-fast','rotate-slow','rotate-fast','door') {
        $row = $fidelity | Where-Object { $_.Run -eq '1' -and $_.Scene -eq $scene }
        @{ Series='Held inputs at 15 Hz'; X=$scene; Y=[double]$row.Rms }
    }
)
