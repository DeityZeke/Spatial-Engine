[CmdletBinding()]
param([string] $Directory='docs/evidence/ahff.2a')
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path

function Plot($file, $title, $metric, $points, [switch] $Logarithmic) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1180; $chart.Height = 470; $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('Data')
        $area.AxisX.Interval = 1; $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.Title = $metric; $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        if ($Logarithmic) { $area.AxisY.IsLogarithmic = $true; $area.AxisY.Minimum = .1 }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',17,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Series').Docking = 'Bottom'
        $i = 0
        $colors = '#356586','#2c846c','#9A5FC0'
        foreach ($group in $points | Group-Object Label) {
            $series = $chart.Series.Add($group.Name)
            $series.ChartType = if ($Logarithmic) { 'Line' } else { 'Column' }
            if ($Logarithmic) {
                $series.MarkerStyle = if ($i -eq 0) { 'Circle' } else { 'Diamond' }
                $series.MarkerSize = 9
                $series.BorderWidth = 2
            }
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Length])
            foreach ($p in $group.Group) { [void]$series.Points.AddXY([string]$p.X,[double]$p.Y) }
        }
        $chart.SaveImage((Join-Path $out "$file.png"),'Png')
    } finally { $chart.Dispose() }
}

$canonical = Import-Csv (Join-Path $out 'canonical.csv')
$profiles = [ordered]@{ local='Explicit'; compressed='Compressed' }
Plot 'depth-lookups' 'Matched positional hits along isolated paths' 'Nanoseconds per sample including proof' @(
    foreach ($depth in 0,1,3,8,15,20,30) {
        foreach ($profile in $profiles.Keys) {
            $row = $canonical | Where-Object { $_.Scene -eq "path-$depth" -and $_.Size -eq 10000 -and $_.Profile -eq $profile -and $_.Case -eq 'hit' }
            [pscustomobject]@{ Label=$profiles[$profile]; X="Depth $depth"; Y=$row.MedianNs }
        }
    }
)

$scenes = [ordered]@{ 'clustered'='65,536 clustered'; 'scattered'='65,536 scattered'; 'density'='4,096 dense local' }
Plot 'live-backing' 'Measured managed backing across operation distributions' 'MiB per view' @(
    foreach ($scene in $scenes.Keys) {
        $size = if ($scene -eq 'density') { 4096 } else { 65536 }
        foreach ($profile in $profiles.Keys) {
            $row = $canonical | Where-Object { $_.Scene -eq $scene -and $_.Size -eq $size -and $_.Profile -eq $profile -and $_.Case -eq 'build-and-read' }
            [pscustomobject]@{ Label=$profiles[$profile]; X=$scenes[$scene]; Y=[double]$row.ManagedLiveBytes/1MB }
        }
    }
)

$cases = [ordered]@{ 'replace-destination'='Replace value'; 'ancestor-insertion'='Insert ancestor'; 'early-divergent-insertion'='Early fork'
    'late-divergent-insertion'='Late fork'; 'branch-to-singleton'='Recompress'; 'clear-compressed-interior'='Clear interior' }
Plot 'split-edits' 'Depth-30 edits with current and held value checks' 'Microseconds per edit and proof (log scale)' @(
    foreach ($case in $cases.Keys) {
        foreach ($profile in $profiles.Keys) {
            $row = $canonical | Where-Object { $_.Scene -eq 'split-edits' -and $_.Profile -eq $profile -and $_.Case -eq $case }
            [pscustomobject]@{ Label=$profiles[$profile]; X=$cases[$case]; Y=[double]$row.MedianNs/1000 }
        }
    }
) -Logarithmic
