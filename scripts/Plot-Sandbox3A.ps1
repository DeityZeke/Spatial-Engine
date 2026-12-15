param([string]$Directory='docs/evidence/sandbox.3a')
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
        elseif ($name -eq 'profiles') { $area.AxisX.Minimum=-32; $area.AxisX.Maximum=32; $area.AxisX.Interval=8 }
        else { $area.AxisX.Minimum=0; $area.AxisX.Maximum=if ($name -eq 'analytical'){20}else{120} }
        if ($name -eq 'residual') { $area.AxisY.LabelStyle.Format='0.0' }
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
                $line.MarkerSize=6
                if ($i -eq 1) { $line.BorderDashStyle='Dash' }
            }
            $x=$pair.Value.X
            $y=$pair.Value.Y
            if (!$x.Count -or $x.Count -ne $y.Count) { throw "Invalid plot $name" }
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
$heaters=Get-Probe 'heaters'
$moving=$heaters.Where({$_.trace -eq 'moving'})
$equal=Get-Probe 'equalization'
$profiles=Get-Probe 'profiles'
$res=Get-Probe 'resolution'
$summary=Import-Csv "$out/summary.csv"
$ops=Import-Csv "$out/operations.csv"
$window=$moving.Where({$_.t%5 -eq 0})
New-Plot 'energy' 'A 1,000 W heater switches off at 60 s   /   Both curves coincide' 'Simulated seconds' 'Joules above 20 °C' ([ordered]@{
    'Integrated input'=@{X=$moving.t;Y=$moving.expected}
    'Stored'=@{X=$window.t;Y=$window.balance.CurrentJ}
})
New-Plot 'residual' 'Energy balance during movement and retirement' 'Simulated seconds' 'Stored minus expected (pJ)' ([ordered]@{
    'Moving heater'=@{X=$moving.t;Y=@($moving | ForEach-Object {1e12*[double]$_.balance.ResidualJ})}
})
$coarse=$equal.Where({$_.dt -eq 1})
$fine=$equal.Where({$_.dt -eq .125})
New-Plot 'analytical' 'Two insulated cells   /   Hot cell approaches 30 °C' 'Simulated seconds' 'Hot cell (°C)' ([ordered]@{
    'Analytical'=@{X=$fine.t;Y=$fine.exact}
    'Euler 1 s'=@{X=$coarse.t;Y=$coarse.hot}
    'Euler 0.125 s'=@{X=$fine.t;Y=$fine.hot}
}) -Zoom
New-Plot 'movement' 'Heater starts at left, moves at 30 s and switches off at 60 s' 'Simulated seconds' 'Temperature (°C)' ([ordered]@{
    'Left site'=@{X=$moving.t;Y=$moving.a}
    'Right site'=@{X=$moving.t;Y=$moving.b}
}) -Zoom
$curves=[ordered]@{}
$cost=[ordered]@{}
$errorBars=[ordered]@{}
$observation=[ordered]@{}
$labels=@('1 m','2 m','4 m')
foreach ($h in 1,2,4) {
    $p=$profiles.Where({$_.t -eq 64 -and $_.h -eq $h})
    if ($h -eq 1) { $curves['Analytical 1 m means']=@{X=$p.X;Y=$p.exact} }
    $curves["Euler $h m"]=@{X=$p.X;Y=$p.temperature}
}
New-Plot 'profiles' 'Spatial temperature profiles at 64 s   /   0.5 s advances' 'X (m)' 'Cell mean (°C)' $curves -Zoom
foreach ($seconds in 16,64) {
    $errorBars["$seconds s"]=@{X=$labels;Y=$res.Where({$_.t -eq $seconds}).RmsError}
}
New-Plot 'accuracy' 'Error against exact cell averages at matched physical times' 'Cell width' 'RMS error (K)' $errorBars -Columns
foreach ($trace in 'uniform','stationary','moving') {
    $cost[$trace]=@{X=$labels;Y=@(foreach ($h in 1,2,4) {
        Get-Median ($summary.Where({$_.Trace -eq $trace -and $_.Width -eq $h -and $_.PublishEvery -eq 2}).MedianUsSec)
    })}
}
New-Plot 'simulation' 'Complete thermal workload   /   Median of three worker medians' 'Cell width' 'µs per simulated second (log scale)' $cost -Columns -Log
$observation['Publication']=@{X=$labels;Y=@(foreach ($h in 1,2,4) {
    1000*(Get-Median ($summary.Where({$_.Worker -like "$h-moving-2-*"}).PublishUs))
})}
foreach ($op in 'Point','Batch','Average') {
    $observation[$op]=@{X=$labels;Y=@(foreach ($h in 1,2,4) {
        Get-Median ($ops.Where({$_.Worker -like "$h-moving-2-*" -and $_.Operation -eq $op}).MedianNs)
    })}
}
New-Plot 'reads' 'Moving sources   /   One publication, point, 256-point batch or 8 m box' 'Cell width' 'Nanoseconds per call (log scale)' $observation -Columns -Log
