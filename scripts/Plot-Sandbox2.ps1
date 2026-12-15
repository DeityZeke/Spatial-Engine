param([string]$Directory='docs/evidence/sandbox.2')
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Windows.Forms.DataVisualization
Add-Type -AssemblyName System.Drawing
$out=(Resolve-Path -LiteralPath $Directory).Path
function New-Chart($file,$title,$units,$labels,$data,[switch]$Lines,[switch]$Log){
    $chart=[Windows.Forms.DataVisualization.Charting.Chart]::new()
    try {
        $chart.Width=1180
        $chart.Height=530
        $area=$chart.ChartAreas.Add('Results')
        $area.AxisX.Interval=1
        $area.AxisX.MajorGrid.Enabled=$false
        $area.AxisY.Title=$units
        $area.AxisY.TitleFont=[Drawing.Font]::new('Segoe UI',12)
        $area.AxisY.MajorGrid.LineColor=[Drawing.Color]::Gainsboro
        if($Log){$area.AxisY.IsLogarithmic=$true;$area.AxisY.Minimum=1}
        $chart.Titles.Add($title).Font=[Drawing.Font]::new('Segoe UI',16,[Drawing.FontStyle]::Bold)
        $chart.Legends.Add('Profiles').Docking='Bottom'
        $colors='#19679C','#B85B15','#168472','#79469D'
        $i=0
        foreach($entry in $data.GetEnumerator()){
            $series=$chart.Series.Add($entry.Key)
            $series.Color=[Drawing.ColorTranslator]::FromHtml($colors[$i++])
            $series.ChartType=if($Lines){'Line'}else{'Column'}
            if($Lines){$series.MarkerStyle='Circle';$series.MarkerSize=8;$series.BorderWidth=3}
            if($entry.Value.Count -ne $labels.Count){throw "Point count mismatch for $file"}
            for($j=0;$j -lt $labels.Count;$j++){
                [void]$series.Points.AddXY([string]$labels[$j],[double]$entry.Value[$j])
            }
        }
        $chart.SaveImage("$out/$file.png",'Png')
    }finally{$chart.Dispose()}
}

$door = Get-Content "$out/rendered.json.door.json" -Encoding utf8 -Raw | ConvertFrom-Json
New-Chart 'door' 'Workshop doorway  /  Eastward velocity at two adjacent probes' 'Velocity (m/s)' @(
    'Original','Closed','Open','Partial','Disturbed','Moved','Restored') ([ordered]@{
    'Left probe'=$door.Left.X; 'Right probe'=$door.Right.X
})
$rows = Import-Csv "$out/console.csv"
$times = Import-Csv "$out/timing.csv"
$hosts = Import-Csv "$out/host.csv"
$cases = 'stationary','moving','large','stress'
$labels = 'Stationary 192','Moving 192','Moving 1,920','Stress 192'
$costs = [ordered]@{}
foreach ($mode in 'A','C') {
    $costs[$(if ($mode -eq 'A') {'Original'} else {'Responsive'})] = @(foreach ($case in $cases) {
        $values = [double[]]$rows.Where({$_.Trace -eq $case -and $_.Mode -eq $mode}).SampleUs
        [Array]::Sort($values)
        $values[1]
    })
}
New-Chart 'sampling' 'Console  /  Median of three worker medians, short runs include runtime transitions' 'Microseconds per batch' $labels $costs
$queries = foreach ($case in $cases) { $rows.Where({$_.Worker -eq "$case-C-1"}) }
New-Chart 'queries' 'Responsive flow  /  Exact ray reuse within one diagnostic cycle' 'Percent of rays' $labels ([ordered]@{
    'Distinct inputs'=@($queries | ForEach-Object {100.0*$_.Distinct/$_.Queries})
    'Repeated inputs'=@($queries | ForEach-Object {100.0-100.0*$_.Distinct/$_.Queries})
    'Ray hits'=@($queries | ForEach-Object {100.0*$_.Hits/$_.Queries})
})
$phases = [ordered]@{}
foreach ($phase in 'SampleMs','Advance','Publish','PresentationMs') {
    $phases[$phase.Replace('Ms','')] = @(foreach ($row in $hosts) {
        $times.Where({$_.Worker -eq $row.Worker -and $_.Phase -eq $phase}).P95Us
    })
}
$names = @($hosts.Worker -replace 'host-','')
New-Chart 'phases' 'Godot  /  Amber sampling, active writer and amber presentation' 'p95 microseconds per call' $names $phases
New-Chart 'cpu' 'Godot  /  Process CPU during paced work' 'CPU ms per elapsed second' $names ([ordered]@{
    'Whole process'=@($hosts | ForEach-Object {[double]$_.CpuMs/[double]$_.Seconds})
})
New-Chart 'allocation' 'Godot  /  Managed allocation during paced work' 'KiB per elapsed second' $names ([ordered]@{
    'Whole process'=@($hosts | ForEach-Object {[double]$_.BytesSec/1024})
})
