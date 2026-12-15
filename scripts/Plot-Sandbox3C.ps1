param([string]$Directory='docs/evidence/sandbox.3c')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out=(Resolve-Path $Directory).Path
function New-Plot($name,$title,$xlabel,$ylabel,$series,[switch]$Columns,[switch]$Log,[switch]$Zoom) {
    $chart=[Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width=1120
        $chart.Height=540
        $area=$chart.ChartAreas.Add('Data')
        $area.AxisX.Title=$xlabel
        $area.AxisY.Title=$ylabel
        $area.AxisX.MajorGrid.Enabled=$false
        $area.AxisX.IsStartedFromZero=$false
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        $area.AxisY.IsStartedFromZero=!$Zoom
        $area.AxisY.IsLogarithmic=$Log.IsPresent
        if ($name -eq 'mapping') { $area.AxisY.Minimum=.1; $area.AxisY.Maximum=10000; $area.AxisY.Crossing=-1 }
        foreach ($axis in $area.AxisX,$area.AxisY) {
            $axis.TitleFont=[Drawing.Font]::new('Segoe UI',11)
            $axis.LabelStyle.Font=[Drawing.Font]::new('Segoe UI',10)
        }
        if ($Columns) { $area.AxisX.Interval=1 }
        elseif ($name -eq 'profiles') { $area.AxisX.Minimum=-12; $area.AxisX.Maximum=12; $area.AxisX.Interval=2 }
        else { $area.AxisX.Minimum=0 }
        $area.AxisY.LabelStyle.Format='0.####'
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',16,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Legend').Docking='Bottom'
        $colors='#17668D','#D56722','#118775','#734899'
        $i=0
        foreach($pair in $series.GetEnumerator()) {
            $line=$chart.Series.Add($pair.Key)
            $line.Color=[Drawing.ColorTranslator]::FromHtml($colors[$i])
            $line.ChartType=if($Columns){'Column'}else{'Line'}
            $line.BorderWidth=3
            if ($name -eq 'mapping') { $line.IsValueShownAsLabel=$true }
            if (!$Columns) {
                $line.MarkerStyle='Circle'
                $line.MarkerSize=4
                if ($i -eq 1) { $line.BorderDashStyle='Dash' }
            }
            $x=$pair.Value.X
            $y=$pair.Value.Y
            if ($x.Count -lt 2 -or $x.Count -ne $y.Count) { throw "Invalid plot $name" }
            for ($j=0; $j -lt $x.Count; $j++) {
                if ($Columns) { [void]$line.Points.AddXY([string]$x[$j],[double]$y[$j]) }
                else { [void]$line.Points.AddXY([double]$x[$j],[double]$y[$j]) }
            }
            $i++
        }
        $chart.SaveImage("$out/$name.png",'Png')
    } finally { $chart.Dispose() }
}
function Get-Median($values) {
    [double[]]$v=$values
    [array]::Sort($v)
    $v[[math]::Floor($v.Count/2)]
}
function Get-Probe($name) { Get-Content "$out/probes/$name.json" -Raw -Encoding utf8 | ConvertFrom-Json }
function Get-Line($data,$x,$y,$scale=1) {
    @{ X=@($data.$x); Y=@($data.$y | ForEach-Object {$_*$scale}) }
}
$source=(Get-Probe 'patch-source')[0]
$line=$source.line
New-Plot 'profiles' 'Localized 6.4 kW source after 48 s at a common 1 s step' 'X at Y = Z = 1.5 m' 'Temperature (deg C)' ([ordered]@{
    '4 m'=Get-Line $line X Coarse
    '1 m'=Get-Line $line X Fine
    'One patch'=Get-Line $line X Refined
}) -Zoom
$wall=Get-Probe 'patch-wall'
New-Plot 'door' 'East probe at the active opening (offset location after 40 s)' 'Time (s)' 'Temperature (deg C)' ([ordered]@{
    '1 m'=Get-Line $wall Seconds FineEast
    'Refined'=Get-Line $wall Seconds East
}) -Zoom
New-Plot 'flow' 'Heat crossing the east side of the opening' 'Time (s)' 'Cumulative energy (kJ)' ([ordered]@{
    '1 m'=Get-Line $wall Seconds reference .001
    'Refined'=Get-Line $wall Seconds actual .001
})
$seam=Get-Probe 'patch-seams'
New-Plot 'balance' 'Two adjacent patches, 160 unit subfaces in one second' 'Initial condition' 'Signed transfer (kJ)' ([ordered]@{
    'Into fine cells'=Get-Line $seam mode SeamToFineJ .001
    'Coarse side from unit-face oracle'=Get-Line $seam mode flux -.001
}) -Columns
New-Plot 'error' 'A small domain RMS can coexist with a large local error' 'Synthetic source at 48 seconds' 'Temperature error (K)' ([ordered]@{
    'Relative to 1 m'=@{X='Domain RMS','Local RMS','Source mean','Profile max'; Y=$source.GlobalRms,$source.LocalRms,([math]::Abs($source.mean-$source.target)),$source.ProfileMax}
}) -Columns
$m=Get-Probe 'patch-merge'
New-Plot 'merge' 'Cooling after replacement, merge at 49 s' 'Simulation time (s)' 'Temperature (deg C)' ([ordered]@{
    'Heated child or merged parent'=Get-Line $m SimulationSeconds Local
}) -Zoom
$stages=(Get-Content "$out/thermal/rendered.json" -Raw|ConvertFrom-Json)|Select-Object -Last 5
New-Plot 'topology' 'Local detail through the Godot replay' 'Stage' 'Blocks' ([ordered]@{
    'Fine'=@{X='Start','Wall','Gap','Removed','Settled';Y=$stages.FineBlocks}
    'Deferred'=@{X='Start','Wall','Gap','Removed','Settled';Y=$stages.DeferredBlocks}
}) -Columns
$s=Import-Csv "$out/summary.csv"
function Get-Series($cases,$labels,$metric,$scale=1) {
    $ys=foreach($case in $cases){
        $d=$s | Where-Object Case -eq $case
        if ($d.Count -ne 3) { throw "Missing $case" }
        (Get-Median $d.$metric)*$scale
    }
    @{ X=$labels; Y=$ys }
}
New-Plot 'cost' 'Complete operating cost at natural step counts' 'Wall, synthetic slab and air / concrete' 'Microseconds per simulated second (log)' ([ordered]@{
    'Median of three workers'=Get-Series @('wall-fine-0','wall-patch-0','source-coarse-0','source-fine-0','source-patch-1','physical-fine-0','physical-patch-1') @('Wall fine','Wall local','Slab coarse','Slab fine','Slab local','Air fine','Air local') MedianUsSec
}) -Columns -Log
$x='1','8','64','256'
$cases=$x | ForEach-Object {"distributed-patch-$_"}
New-Plot 'population' 'Distributed detail and complete workload cost' 'Refined blocks' 'Microseconds per simulated second' ([ordered]@{
    'Median of three workers'=Get-Series $cases $x MedianUsSec
}) -Columns
New-Plot 'memory' 'Live managed memory and two additional publications' 'Refined blocks' 'Managed MiB' ([ordered]@{
    'Writer plus current'=Get-Series $cases $x Live (1/1MB)
    'Extra for two retained views'=Get-Series $cases $x Extra (1/1MB)
}) -Columns
New-Plot 'mapping' 'One changed occupied cell with and without trusted edit information' 'Refined blocks' 'Parents visited (log)' ([ordered]@{
    'Trusted'=Get-Series $cases $x LocalRegions
    'Fallback'=Get-Series $cases $x FallbackRegions
    'Stability reduction'=Get-Series $cases $x LimitParents
}) -Columns -Log
