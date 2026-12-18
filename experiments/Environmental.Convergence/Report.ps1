param([string]$Evidence='artifacts/ef2b/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$all=Import-Csv "$root/results.csv"
$cost=@{}
foreach($tag in 'default0','default1','default2','pinned'){
    foreach($row in Import-Csv "$root/$tag/cost.csv"){
        $cost[$tag+$row.scene+$row.mode]=$row
    }
}
function Get-MedianValue($key,$field){
    $list=foreach($id in 0..2){[double]$cost["default$id$key"].$field}
    ($list|Sort-Object)[1]
}
$summary=foreach($r in $all){
    $key=$r.scene+$r.mode
    $control=$r.scene+'Exact'
    $ref=$all | Where-Object {$_.mode -eq 'Exact' -and $_.scene -eq $r.scene}
    $elapsed=Get-MedianValue $key ms
    $relative=$elapsed/(Get-MedianValue $control ms)
    $payload=[double]$r.copyB/[double]$ref.copyB
    $events=[double]$r.events/[double]$ref.events
    $local=$true
    foreach($tag in 'default0','default1','default2','pinned'){
        if([double]$cost[$tag+$key].ms -gt .95*[double]$cost[$tag+$control].ms){$local=$false}
    }
    [pscustomobject]@{
        scene=$r.scene;mode=$r.mode;ms=$elapsed;pinnedMs=$cost['pinned'+$key].ms
        medianUs=Get-MedianValue $key medianUs;p95Us=Get-MedianValue $key p95Us
        deltaPct=100*($relative-1);events=$r.events;eventsSavedPct=100*(1-$events)
        copyB=$r.copyB;copySavedPct=100*(1-$payload);sweeps=$r.sweeps
        workPct=100*([double]$r.sweeps/[double]$ref.sweeps-1)
        tests=$r.tests;fallback=[int]$r.structural+[int]$r.recovery+[int]$r.triggers
        divergence=$r.peakDiv;maxK=$r.maxK;maxMass=$r.maxMass;maxGrossError=$r.maxGrossError
        numerical=$r.numerical
        trade=($r.numerical -eq 'True' -and $events -le .75 -and $relative -le 1.25)
        speed=($local -and $r.numerical -eq 'True')
    }
}
$summary|Export-Csv -NoTypeInformation -Encoding ascii "$root/summary.csv"
$view=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/View.html"
$view=$view.Replace('@summary@',((Get-Content "$root/summary.csv") -join "`n").Replace('"',''))
$trace=foreach($line in Get-Content "$root/trace.csv"|Select-Object -Skip 1){
    $x=$line.Split(',')
    ($x[0,1,2,3,5,6,7,8,9,10,13,16,17,18,19,24,25,26] -join ',')
}
$view=$view.Replace('@trace@',($trace -join "`n"))
[IO.File]::WriteAllText("$root/visual.html",$view)
