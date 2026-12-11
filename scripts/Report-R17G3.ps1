[CmdletBinding()]
param(
    [string] $EvidenceDirectory = 'docs/evidence',
    [string] $OutputDirectory = 'artifacts/r1.7g3-report'
)

$ErrorActionPreference = 'Stop'
$out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($OutputDirectory)
[IO.Directory]::CreateDirectory($out) | Out-Null
$tables = @{}
$metrics = 'MedianNs','CompleteNs','LifetimeNs','SetupNs','InitStageNs','InitPublishNs','AllocatedBytesPerOp','AllocatedBytes',
    'RunMinNs','RunMaxNs','SampleP90Ns','EditToVisibleNs','StageNs','PublishNs','BackingBytes','TrackedBytes',
    'ManagedLiveMiB','HistoricalBytes','HistoricalTrackedBytes','RetainedScratchBytes','CacheBytes',
    'NativeMixedReferences','NativePackedTerminals','ReplayedPathSteps','RayLogicalChildTests','RayNodeVisits'

function Comparisons($rows) {
    foreach ($fixture in ($rows | Group-Object Group,Case,Axis)) {
        $index = @{}
        foreach ($row in $fixture.Group) { $index[$row.Backend] = $row }
        foreach ($candidate in $fixture.Group) {
            $name = $candidate.Backend
            $controls = [ordered]@{}
            if ($name -match '\+DirectRoots$') { $controls.DirectColumnRoots = $name -replace '\+DirectRoots$','' }
            if ($name -match '^Overlay(Compact|Packed)Direct') { $controls.DirectNativePoints = $name -replace 'Direct','' }
            if ($name -match '^(Overlay|Split)CompactMaskSummary\+') { $controls.CompactNative = $name -replace 'Compact','' }
            if ($name -match '^(Overlay|Split)PackedMaskSummary\+') { $controls.PackedNative = $name -replace 'Packed','Compact' }
            if ($name -match '\+UpperCompressedPages\+') { $controls.UpperPrefix = $name -replace 'UpperCompressedPages','TwoLevels' }
            if ($name -match '\+ParentCompressedSingle\+' -and $name -notmatch '\+DirectRoots$') {
                $controls.Singleton = $name -replace 'ParentCompressedSingle','ParentCompressed'
                $controls.ComposedColumn = $name -replace 'ParentCompressedSingle','ParentPackedPoints'
            }
            if ($name -match '\+ParentCompressed\+') { $controls.ColumnCompression = $name -replace 'ParentCompressed','ParentPackedPoints' }
            if ($name -match '\+Compressed\+') { $controls.SiblingCompression = $name -replace '\+Compressed\+','+Sibling+' }
            if ($name -match '\+Hash256\+') { $controls.Directory = $name -replace '\+Hash256\+','+Flat+' }
            if ($name -match '\+Midpoint\+') { $controls.Routing = $name -replace '\+Midpoint\+','+Dda+' }
            if ($name -match '\+Combined(\+|$)') { $controls.Traversal = $name -replace '\+Combined(?=\+|$)','+Scalar' }
            if ($name -match '\+Cached\+1024$') { $controls.ObservationIdentity = $name -replace '\+Cached\+','+Snapshot+' }
            foreach ($factor in $controls.Keys) {
                $baseline = $index[$controls[$factor]]
                if (!$baseline) { continue }
                if ($baseline.Checksum -ne $candidate.Checksum -or $baseline.Operations -ne $candidate.Operations) {
                    throw "Mismatched $factor pair at $($fixture.Name): $($baseline.Backend), $name"
                }
                $pair = [ordered]@{ Group=$candidate.Group; Case=$candidate.Case; Axis=$candidate.Axis; Operations=$candidate.Operations
                    Checksum=$candidate.Checksum; Factor=$factor; Baseline=$baseline.Backend; Candidate=$name }
                foreach ($metric in $metrics) {
                    $left = $baseline.$metric
                    $right = $candidate.$metric
                    $pair["Baseline$metric"] = $left
                    $pair["Candidate$metric"] = $right
                    $pair["Delta$metric"] = if ($left -and $right) { [double]$right - [double]$left }
                }
                [pscustomobject]$pair
            }
        }
    }
}

foreach ($file in (Get-ChildItem -LiteralPath $EvidenceDirectory -Filter 'r1.7g3-*.json*' |
    Where-Object Name -match '\.json(\.gz)?$')) {
    $name = $file.Name -replace '^r1.7g3-|\.json(\.gz)?$',''
    $folder = Join-Path $out $name
    if ($name -match '^(frozen-|slot-|upper-screen)') {
        & "$PSScriptRoot/Report-R17G0Interleaved.ps1" -InputPath $file.FullName -OutputDirectory $folder
    } else {
        & "$PSScriptRoot/Report-R16.ps1" -InputPath $file.FullName -OutputDirectory $folder -CsvOnly
    }
    $rows = Import-Csv -LiteralPath (Join-Path $folder 'summary.csv')
    $tables[$name] = $rows
    if ($rows[0].Backend) {
        $pairs = @(Comparisons $rows)
        if ($pairs.Count) { $pairs | Export-Csv -LiteralPath (Join-Path $folder 'pairs.csv') -NoTypeInformation -Encoding UTF8 }
    }
}

Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$colors = '#2662a8','#b95319','#13866a','#8053a5','#ad4553','#65677b','#487a99','#977a21'

function Line($label, $rows, $x, $y, [double] $scale = 1, [switch] $Dashed) {
    $points = @($rows | Where-Object { $_.$y -ne '' -and $null -ne $_.$y } | ForEach-Object {
        [pscustomobject]@{ X = [double]$_.$x; Y = [double]$_.$y / $scale }
    })
    @{ Label = $label; Points = $points; Dashed = $Dashed.IsPresent }
}

function Chart($name, $title, $xTitle, $yTitle, $lines, [switch] $LogX, [switch] $LogY) {
    if (@($lines | Where-Object { $_.Points.Count }).Count -eq 0) { return }
    $chart = [Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width = 1120
        $chart.Height = 600
        $chart.AntiAliasing = 'All'
        $chart.TextAntiAliasingQuality = 'High'
        $area = $chart.ChartAreas.Add('data')
        $area.AxisX.Title = $xTitle
        $area.AxisY.Title = $yTitle
        $area.AxisX.IsLogarithmic = $LogX.IsPresent
        $area.AxisY.IsLogarithmic = $LogY.IsPresent
        foreach ($axis in $area.AxisX,$area.AxisY) {
            $axis.TitleFont = [Drawing.Font]::new('Segoe UI', 12)
            $axis.LabelStyle.Font = [Drawing.Font]::new('Segoe UI', 10)
            $axis.LabelStyle.Format = '0.###'
            $axis.MajorGrid.LineColor = [Drawing.Color]::Gainsboro
        }
        $area.AxisX.MajorGrid.Enabled = $false
        $chart.Titles.Add($title).Font = [Drawing.Font]::new('Segoe UI', 18, [Drawing.FontStyle]::Bold)
        $legend = $chart.Legends.Add('series')
        $legend.Docking = 'Bottom'
        $legend.Font = [Drawing.Font]::new('Segoe UI', 11)
        $i = 0
        foreach ($item in $lines) {
            if (!$item.Points.Count) { continue }
            $series = $chart.Series.Add($item.Label)
            $series.ChartType = 'Line'
            $series.MarkerStyle = 'Circle'
            $series.MarkerSize = 8
            $series.BorderWidth = 3
            if ($item.Dashed) { $series.BorderDashStyle = 'Dash' }
            $series.Color = [Drawing.ColorTranslator]::FromHtml($colors[$i++ % $colors.Count])
            foreach ($point in ($item.Points | Sort-Object X)) { [void]$series.Points.AddXY($point.X, $point.Y) }
        }
        $chart.SaveImage((Join-Path $out "$name.png"), 'Png')
    } finally { $chart.Dispose() }
}

$columns = [ordered]@{
    'ParentPackedPoints'='Packed SoA'; 'ParentCompressedSingle'='Compressed singleton'
    'ParentCompressedSingle+DirectRoots'='Direct roots'; 'Compressed'='Compressed siblings'
}
$pages = [ordered]@{ 'TwoLevels'='Compact pages'; 'UpperCompressedPages'='Upper-compressed pages' }
$native = [ordered]@{ 'OverlayMaskSummary'='Slots'; 'OverlayCompactMaskSummary'='Compact branches'
    'OverlayCompactDirectMaskSummary'='Direct compact points'; 'OverlayPackedMaskSummary'='Packed words'
    'OverlayPackedDirectMaskSummary'='Direct packed points' }

function ExplicitLine($table, $group, $case, $modes, $y, [double] $scale = 1) {
    foreach ($key in $modes.Keys) {
        $parts = $key -split '\+'
        $variant = "Wide64+$($parts[0])+Flat+Dda+Scalar"
        if ($parts.Count -gt 1) { $variant += "+$($parts[1])" }
        Line $modes[$key] @($tables[$table] | Where-Object { $_.Group -eq $group -and $_.Case -eq $case -and $_.Backend -eq $variant }) Axis $y $scale
    }
}

$dense = foreach ($case in 'coherent-point','shuffled-point') {
    $x = if ($case -eq 'coherent-point') { 1 } else { 2 }
    foreach ($item in (ExplicitLine 'dense' I $case $columns MedianNs)) {
        foreach ($point in $item.Points) { $point.X = $x }
        $item
    }
}
$dense = @($dense | Group-Object { $_.Label } | ForEach-Object { @{ Label=$_.Name; Points=@($_.Group | ForEach-Object Points) } })
Chart 'dense-columns' 'Full-resident direct point access' 'Probe order (1 coherent, 2 shuffled)' 'Nanoseconds per point' $dense
Chart 'sparse-depth' 'Sparse resident late hit' 'Logical depth' 'Nanoseconds per ray' (ExplicitLine 'explicit' AO 'resident-late-hit' $columns MedianNs)
Chart 'upper-scattered' 'Complete scattered workload across pages' 'Rays per edit (log)' 'Milliseconds per batch of 16 edits' (ExplicitLine 'explicit' AI 'long-scattered-batch16' $pages MedianNs 1e6) -LogX

if ($tables.ContainsKey('frozen-slot')) {
    $pairs = Import-Csv -LiteralPath (Join-Path $out 'frozen-slot/pairs.csv')
    $slot = foreach ($build in 'G2B','G2C','G3') {
        $runs = if ($build -eq 'G2B') {
            $pairs | Where-Object { $_.Case -eq 'checker-bricks' -and $_.Build -eq 'G2C' }
        } else { $pairs | Where-Object { $_.Case -eq 'checker-bricks' -and $_.Build -eq $build } }
        $y = if ($build -eq 'G2B') { 'FrozenVisibleNs' } else { 'CurrentVisibleNs' }
        Line $build $runs Trial $y 1000
    }
    Chart 'slot-publication' 'Brick-fed checkerboard publication' 'Alternated trial' 'Edit to visible (microseconds)' $slot
}

function NativeLine($table, $pattern, $x, $y, [double] $scale = 1, $limit = $null, $names = $native) {
    foreach ($key in $names.Keys) {
        $variant = "$key+Scalar+None+1024"
        $rows = @($tables[$table] | Where-Object { $_.Backend -eq $variant -and $_.Case -match $pattern -and (!$limit -or (& $limit $_)) })
        Line $names[$key] $rows $x $y $scale
    }
}

Chart 'native-density' 'Shuffled points within a native terminal parent' 'Mixed tiles per parent' 'Nanoseconds per point' (NativeLine 'native-density' '^density-L3-Full-point-shuffled$' Axis CompleteNs)
$nativeBacking = [ordered]@{'OverlayMaskSummary'='Slots'; 'OverlayCompactMaskSummary'='Compact branches'; 'OverlayPackedMaskSummary'='Packed words'}
Chart 'native-backing' 'Backing by native terminal density' 'Mixed tiles per parent' 'Tracked bytes including directory' (NativeLine 'native-density' '^density-L3-Full-point$' Axis BackingBytes 1 $null $nativeBacking)
Chart 'history' 'Unique backing of eight held native publications' 'Logical depth' 'Additional tracked bytes' (NativeLine 'native-mutation' '^single-depth$' Axis HistoricalBytes 1 $null $nativeBacking)

$tunnel = [ordered]@{'OverlayMaskSummary'='Native overlay'; 'WideSibling'='Explicit wide siblings'}
foreach ($case in 'tunnel','cavity') {
    $steady = @(NativeLine 'complete' "^$case-\d+-rays$" Rays CompleteNs 1000 { param($r) $r.Axis -eq 0 -and $r.Rays -gt 0 } $tunnel)
    $lifetime = @(NativeLine 'complete' "^$case-\d+-rays$" Rays LifetimeNs 1000 { param($r) $r.Axis -eq 0 -and $r.Rays -gt 0 } $tunnel)
    foreach ($item in $lifetime) { $item.Label += ' with setup'; $item.Dashed = $true }
    Chart "$case-lifetime" "$case elapsed and 16-publication lifetime" 'Rays per publication (log)' 'Microseconds per publication (log)' ($steady + $lifetime) -LogX -LogY
}

$memory = [ordered]@{'Sibling'='Wide siblings'; 'TwoLevels'='Compact pages'; 'ParentPackedPoints'='Packed SoA';
    'ParentCompressedSingle'='Compressed singleton'; 'ParentCompressedSingle+DirectRoots'='Direct roots'}
$tradeoffs = foreach ($key in $memory.Keys) {
    $parts = $key -split '\+'
    $variant = "Wide64+$($parts[0])+Flat+Dda+Scalar"
    if ($parts.Count -gt 1) { $variant += "+$($parts[1])" }
    $rows = @($tables.dense | Where-Object Backend -eq $variant)
    $live = $rows | Where-Object Case -eq 'local-point'
    $read = $rows | Where-Object Case -eq 'shuffled-point'
    if ($live -and $read) { Line $memory[$key] @([pscustomobject]@{ Live=$live.ManagedLiveMiB; Ns=$read.MedianNs }) Live Ns }
}
Chart 'dense-tradeoff' 'Full-resident memory and shuffled point access' 'Managed live MiB' 'Nanoseconds per point' $tradeoffs
