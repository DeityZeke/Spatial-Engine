[CmdletBinding()]
param([string] $Directory = 'docs/evidence/r1.7h')

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out = (Resolve-Path -LiteralPath $Directory).Path
$data = Import-Csv (Join-Path $out 'summary.csv') | Where-Object Suite -eq Application
$colors = @{
    loose='#285983'; 'item-bins'='#a4572a'; pruned='#285983'; 'compact-pages'='#a4572a'
    'hashed-pages'='#007b71'; native='#745536'; 'brick-grid'='#75568e'
}
$labels = @{
    loose='Loose octree'; 'item-bins'='Published bins'; pruned='Pruned octree'; 'compact-pages'='Compact pages'
    'hashed-pages'='Hash256 pages'; native='Native packed'; 'brick-grid'='Brick grid'
}

function Save-Chart($name,$title,$unit,$points,[switch]$Log) {
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1200
        $chart.Height = 620
        $chart.AntiAliasing = 'All'
        $area = $chart.ChartAreas.Add('work')
        $area.AxisY.Title = $unit
        $area.AxisY.TitleFont = [Drawing.Font]::new('Segoe UI',12)
        $area.AxisX.Interval = 1
        $area.AxisX.MajorGrid.Enabled = $false
        $area.AxisY.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        $area.AxisY.IsLogarithmic = $Log.IsPresent
        if ($Log) { $area.AxisY.IsStartedFromZero = $false }
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI',18,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('profiles').Docking = 'Bottom'
        foreach ($group in ($points | Group-Object { $_['Profile'] })) {
            $series = $chart.Series.Add($labels[$group.Name])
            $series.ChartType = 'Column'
            $series.IsXValueIndexed = $true
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$group.Name])
            foreach ($row in $group.Group) { [void]$series.Points.AddXY([string]$row.Label, [double]$row.Value) }
        }
        $chart.SaveImage((Join-Path $out "$name.png"), 'Png')
    } finally { $chart.Dispose() }
}

Save-Chart 'object-scale' 'Exact nearest eight by object population' ("Median elapsed ({0}s/query, log scale)" -f [char]0xB5) -Log @(foreach ($r in $data |
    Where-Object { $_.Scene -eq 'objects' -and $_.Case -eq 'nearest-8' -and $_.Profile -in 'loose','item-bins' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{ Profile=$r.Profile; Label=$r.Size; Value=[double]$r.Ns/1000 }
})
Save-Chart 'object-selectivity' 'Box selectivity and candidate volume at 10,000 objects' 'Candidates for representative query' @(foreach ($r in $data |
    Where-Object { $_.Scene -eq 'objects' -and $_.Size -eq 10000 -and $_.Job -eq 'H02' -and $_.Profile -in 'loose','item-bins' } |
    Sort-Object Profile,{ [int]($_.Case -replace 'box-','') }) {
    @{ Profile=$r.Profile; Label="$($r.Case)  ($($r.Results) exact)"; Value=[double]$r.CandidateTests }
})
Save-Chart 'streaming' 'Add or retire two roots and read the result' ("Median elapsed ({0}s/cycle, log scale)" -f [char]0xB5) -Log @(foreach ($r in $data |
    Where-Object { $_.Job -eq 'H16' -and $_.Profile -in 'pruned','compact-pages','hashed-pages','brick-grid' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{ Profile=$r.Profile; Label="$($r.Size) surrounding roots"; Value=[double]$r.Ns/1000 }
})
Save-Chart 'sparse-memory' 'Sparse occupancy index backing by population' 'Estimated KiB (log scale)' -Log @(foreach ($r in $data |
    Where-Object { $_.Case -eq 'sparse-point' -and $_.Profile -in 'pruned','compact-pages','hashed-pages','brick-grid' } |
    Sort-Object Profile,{ [int]$_.Size }) {
    @{ Profile=$r.Profile; Label="$($r.Size) occupied cells / roots"; Value=[double]$r.StructuralBytes/1024 }
})
