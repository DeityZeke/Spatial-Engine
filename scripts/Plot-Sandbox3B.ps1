param([string]$Directory='docs/evidence/sandbox.3b')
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
        foreach ($axis in $area.AxisX,$area.AxisY) {
            $axis.TitleFont=[Drawing.Font]::new('Segoe UI',11)
            $axis.LabelStyle.Font=[Drawing.Font]::new('Segoe UI',10)
        }
        if ($Columns) { $area.AxisX.Interval=1 }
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
$doors=Get-Probe 'doors'
$lines=[ordered]@{}
foreach($case in 'closed','single','wide','full'){
    $d=$doors | Where-Object name -eq $case
    $lines[$case]=Get-Line $d t cold
}
New-Plot 'doors' 'Cold side during two openings (10-20 and 35-45 s)' 'Simulated seconds' 'Region mean (deg C)' $lines -Zoom
$d=$doors | Where-Object name -eq 'wide'
New-Plot 'sides' 'Three open faces during each pulse' 'Simulated seconds' 'Region mean (deg C)' ([ordered]@{
    West=Get-Line $d t hot
    East=Get-Line $d t cold
}) -Zoom
$d=Get-Probe 'transfers'
New-Plot 'ledger' 'Two hundred replacements with a moving heater' 'Simulated seconds' 'Energy (MJ)' ([ordered]@{
    Injected=Get-Line $d SimulationSeconds input 1e-6
    Imported=Get-Line $d SimulationSeconds imported 1e-6
    Exported=Get-Line $d SimulationSeconds exported 1e-6
    Stored=@{X=$d.SimulationSeconds;Y=@($d.Balance.CurrentJ | ForEach-Object {$_/1e6})}
})
New-Plot 'residual' 'Independent reconstruction after every 50 steps' 'Simulated seconds' 'Residual (nJ)' ([ordered]@{
    'Reconstructed minus expected'=Get-Line $d SimulationSeconds sampled 1e9
})
$d=(Get-Probe 'pair') | Where-Object dt -eq 1
New-Plot 'pair' 'Unequal capacities, 1 s Euler step' 'Simulated seconds' 'Temperature (deg C)' ([ordered]@{
    Analytical=Get-Line $d t exact
    Hot=Get-Line $d t hot
    Cold=Get-Line $d t cold
}) -Zoom
$m=Get-Probe 'materials'
$lines=[ordered]@{}
foreach($case in 'synthetic','physical'){
    $d=$m | Where-Object { $_.name -eq $case -and $_.Substeps % 6 -eq 0 }
    $lines[$case]=Get-Line $d Substeps hot
}
New-Plot 'materials' 'Two-cell hot side over 288 s (synthetic) and 48 h (air / concrete)' 'Step number at 1 s synthetic or 600 s physical' 'Temperature (deg C)' $lines -Zoom
$d=Get-Probe 'localized'
New-Plot 'error' 'Matched 4 m source cube at 48 s relative to the 1 m field' 'Cell width (m)' 'Absolute error (K)' ([ordered]@{
    'Local probe'=@{ X=$d.h;Y=@($d.Local | ForEach-Object {[math]::Abs($_-$d[0].Local)}) }
    'Source mean'=@{ X=$d.h;Y=@($d.Mean | ForEach-Object {[math]::Abs($_-$d[0].Mean)}) }
    'Domain RMS'=Get-Line $d h RmsK
}) -Columns
$s=Import-Csv "$out/summary.csv"
$lines=[ordered]@{}
foreach($case in 'homogeneous','static','dynamic','physical'){
    $values=foreach($h in 1,2,4){
        $d=$s | Where-Object { $_.Trace -eq $case -and $_.Width -eq $h -and $_.PublishEvery -eq 2 }
        Get-Median $d.MedianUsSec
    }
    $lines[$case]=@{X=1,2,4;Y=$values}
}
New-Plot 'cost' 'Matched source, 10 Hz advancement and 5 Hz publication' 'Cell width (m)' 'Complete microseconds per simulated second (log)' $lines -Columns -Log
$pub=[ordered]@{}
$gc=[ordered]@{}
foreach($every in 2,4){
    $sizes=@()
    $counts=@()
    foreach($h in 1,2){
        $d=$s | Where-Object { $_.Trace -eq 'static' -and $_.Width -eq $h -and $_.PublishEvery -eq $every }
        $sizes+=(Get-Median $d.PublishBytes)/[int]$d[0].Publications*10/$every/1MB
        $counts+=Get-Median $d.Gen2
    }
    $pub["$(10/$every) Hz"]=@{X=1,2;Y=$sizes}
    $gc["$(10/$every) Hz"]=@{X=1,2;Y=$counts}
}
New-Plot 'allocation' 'Full energy copies at the illustrative cadence' 'Cell width (m)' 'Publication allocation (MiB/s)' $pub -Columns
New-Plot 'collections' 'Unpaced static workers within each width (336 s at 1 m, 1344 s at 2 m)' 'Cell width (m)' 'Median Gen2 count per worker' $gc -Columns
