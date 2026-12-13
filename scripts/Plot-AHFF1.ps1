[CmdletBinding()]
param([string] $Directory='docs/evidence/ahff.1')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $yTitle, $points, [switch] $Logarithmic) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1160; $chart.Height = 490; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Results')
        $area.AxisX.Interval = 1; $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.Title = $yTitle; $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        if ($Logarithmic) { $area.AxisY.IsLogarithmic = $true; $area.AxisY.Minimum = .1 }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking = 'Bottom'
        $colors = '#277E8E','#9A5FC0','#BD692F'
        $i = 0
        foreach ($group in $points | Group-Object Series) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = if ($Logarithmic) { 'Line' } else { 'Column' }
            if ($Logarithmic) {
                $series.MarkerStyle = if ($i -eq 0) { 'Circle' } else { 'Diamond' }
                $series.MarkerSize = 10
                $series.BorderWidth = 2
            }
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Length])
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.X, [double]$p.Y) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"), 'Png')
    } finally { $chart.Dispose() }
}

$timing = Import-Csv (Join-Path $out 'canonical.csv')
$samples = [ordered]@{
    'Prevailing'=@('empty','prevailing'); 'Empty layer'=@('empty','empty'); 'Owner miss'=@('miss','local')
    'Owner delta'=@('owner-delta','local'); 'Owner absolute'=@('owner-absolute','local'); 'Fine hit'=@('fine','local')
    'Depth 30'=@('deep','local'); 'Nested'=@('nested','local'); 'Dense nested'=@('nested','dense')
}
Plot 'sample-paths' 'Complete positional samples across 10,000 observations' 'Nanoseconds per observation including proof' @(
    foreach ($label in $samples.Keys) {
        $scene, $profile = $samples[$label]
        $row = $timing | Where-Object { $_.Size -eq 10000 -and $_.Scene -eq $scene -and $_.Profile -eq $profile -and $_.Case -eq 'position' }
        [pscustomobject]@{ Series='Median'; X=$label; Y=$row.MedianNs }
    }
)

Plot 'density-backing' 'Measured live backing for one 4,096-cell owner' 'KiB per live source' @(
    foreach ($count in 1,64,1024,4096) {
        foreach ($profile in 'local','dense') {
            $row = $timing | Where-Object { $_.Scene -eq 'density' -and $_.Size -eq $count -and $_.Profile -eq $profile -and $_.Case -eq 'build-and-read' }
            $label = if ($profile -eq 'local') { 'Sparse operations' } else { 'Dense Float3' }
            [pscustomobject]@{ Series=$label; X="$count operations"; Y=[double]$row.ManagedLiveBytes/1024 }
        }
    }
)

Plot 'localized-edits' 'Immutable edit and read across one or sixteen owners' 'Microseconds per edit and proof (log scale)' @(
    foreach ($size in 64,1024) {
        foreach ($case in 'rebuild-all','rebuild-owner','replace-path','replace-prevailing') {
            $row = $timing | Where-Object { $_.Scene -eq 'replacement' -and $_.Size -eq $size -and $_.Case -eq $case }
            [pscustomobject]@{ Series="$size operations"; X=$case; Y=[double]$row.MedianNs/1000 }
        }
    }
) -Logarithmic
