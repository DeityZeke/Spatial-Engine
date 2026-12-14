param([string]$Directory='docs/evidence/sandbox.1b-m')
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
        if($Log){$area.AxisY.IsLogarithmic=$true;$area.AxisY.Minimum=.1}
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
$timings=Import-Csv "$out/edits.csv"
$memory=Import-Csv "$out/memory.csv"|Where-Object Round -eq 1
$history=Import-Csv "$out/history.csv"|Where-Object Round -eq 1
$values=[ordered]@{}
foreach($p in 'legacy','mixed'){
    $r=Get-Content "$out/workers/edit-8192-$p-1.json" -Raw|ConvertFrom-Json
    $sizes=$r.Results.Before.Sizes
    $values[$p]=@(0..9|ForEach-Object {
        $lo=8*$_
        @($sizes | Where-Object {$_ -ge $lo -and $_ -lt $lo+8}).Count
    })
}
New-Chart 'hash' '8,292 occupied locations   /   Directory entries per partition' 'Partitions out of 256' @(
    0..9|ForEach-Object {"$($_*8)-$($_*8+7)"}) $values
$labels=@(foreach($edit in 'interior','seam','group'){foreach($n in 64,1024,8192){"$edit $n"}})
$values=[ordered]@{}
foreach($p in 'compact','legacy','mixed'){
    $values[$p]=@(foreach($edit in 'interior','seam','group'){
        foreach($n in 64,1024,8192){$timings.Where({$_.Profile -eq $p -and $_.Edit -eq $edit -and $_.Sites -eq $n}).Us}
    })
}
New-Chart 'edits' 'Local edits including publication   /   Increasing remote residency' 'Microseconds per operation' $labels $values
function Get-Amount($case,$p,$field){
    $r=$memory.Where({$_.Fixture -eq $case -and $_.Profile -eq $p})
    if($r.Count -ne 1){throw "Missing $case $p"}
    [double]$r[0].$field
}
$profiles='compact','fixed','adaptive'
foreach($metric in 'Tracked','Reader'){
    $values=[ordered]@{}
    foreach($p in $profiles){
        $values[$p]=@(foreach($n in 8192,81920,819200){(Get-Amount "r$n" $p $metric)/1e6})
    }
    $title=if($metric -eq 'Tracked'){'Tracked backing'}else{'Live managed reader'}
    New-Chart "residency-$metric" "$title   /   100-fold sparse residency growth" 'MB, decimal (log scale)' @('8,192','81,920','819,200') $values -Lines -Log
}
$cluster='c1','c64','c256','c1024','c2048','c4096'
$scatter='c1','s64','s256','s1024','s2048','c4096'
$labels='1','64','256','1,024','2,048','4,096'
foreach($metric in 'TrackedPerSite','ReaderPerSite'){
    $values=[ordered]@{}
    $values['Compact clustered']=@(foreach($case in $cluster){Get-Amount $case compact $metric})
    $values['Fixed']=@(foreach($case in $cluster){Get-Amount $case fixed $metric})
    $values['Adaptive']=@(foreach($case in $cluster){Get-Amount $case adaptive $metric})
    $values['Compact scattered']=@(foreach($case in $scatter){Get-Amount $case compact $metric})
    $title=if($metric -eq 'TrackedPerSite'){'Tracked bytes'}else{'Live managed reader bytes'}
    New-Chart "density-$metric" "$title per location   /   Occupied cells per 16-cube" 'Bytes per occupied location' $labels $values
}
$values=[ordered]@{}
foreach($p in 'fixed','adaptive'){
    $values[$p]=@(foreach($case in 'r8192','c1','c64','c256','c4096','terrain'){Get-Amount $case $p ReaderPerSite})
}
New-Chart 'conventional' 'Conventional frozen readers   /   Sparse mix, density samples and terrain' 'Live managed bytes per location' @('Remote mix','1 cell','64 cells','256 cells','4,096 cells','Terrain') $values
$values=[ordered]@{}
foreach($p in $profiles){
    $values[$p]=@(foreach($field in 'Directory','Payload','Gap','Reader'){(Get-Amount terrain $p $field)/1e6})
}
New-Chart 'terrain' 'Terrain   /   Tracked directory + payload + residual = live reader' 'MB, decimal' @('Directory','Payload','Residual','Reader total') $values
$values=[ordered]@{}
foreach($p in 'compact','fixed'){
    $values[$p]=@(foreach($case in 'r819200','terrain'){
        foreach($field in 'DirectoryExtra','PayloadExtra','ExtraLive'){
            $r=$history.Where({$_.Fixture -eq $case -and $_.Profile -eq $p})
            [double]$r[0].$field/1000
        }
    })
}
New-Chart 'history' 'Eight predecessors   /   Additional unique backing and live memory' 'kB, decimal (log scale)' @(
    'Sparse directory','Sparse payload','Sparse live','Terrain directory','Terrain payload','Terrain live') $values -Log
