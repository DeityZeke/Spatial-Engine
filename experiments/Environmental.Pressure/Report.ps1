param([string]$Evidence='artifacts/ef2c/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$all=Import-Csv "$root/quality.csv"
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
    $control=$r.scene+'Previous'
    $elapsed=Get-MedianValue $key ms
    $pressure=Get-MedianValue $key pressureMs
    $relative=$elapsed/(Get-MedianValue $control ms)
    $seconds=[double]$r.dt*[int]$r.steps
    $iterations=[double]$r.iterations
    $win=$r.pass -eq 'True'
    foreach($tag in 'default0','default1','default2','pinned'){
        if([double]$cost[$tag+$key].ms -gt .95*[double]$cost[$tag+$control].ms){$win=$false}
    }
    [pscustomobject]@{
        scene=$r.scene;mode=$r.mode;ms=$elapsed;pinnedMs=$cost['pinned'+$key].ms
        cpuMs=Get-MedianValue $key cpuMs;pressureMs=$pressure;pctPressure=100*$pressure/$elapsed
        deltaPct=100*($relative-1);win=$win
        msPerSimSecond=$elapsed/$seconds;pressurePerSecond=$pressure/$seconds
        iterations=$iterations;perStep=$iterations/[int]$r.steps;peak=$r.peak
        usPerIter=1000*$pressure/$iterations;nsPerCellIter=1e6*$pressure/($iterations*[int]$r.cells)
        decadesPerIter=[double]$r.decades/$iterations;decadesPerUs=[double]$r.decades/($pressure*1000)
        setupUs=Get-MedianValue $key createUs;createB=Get-MedianValue $key createB
        addedB=(Get-MedianValue $key createB)-(Get-MedianValue $control createB)
        stepB=Get-MedianValue $key stepB;p95Us=Get-MedianValue $key p95Us
        tests=$r.tests;divergence=$r.div;pass=$r.pass
    }
}
$summary|Export-Csv "$root/summary.csv" -NoTypeInformation -Encoding ascii
$trace=Import-Csv "$root/trace.csv" | Where-Object scene -eq original
$series=@{}
foreach($g in $trace|Group-Object mode){$series[$g.Name]=$g.Group}
$cuts=0,50,51,200,350,351,550,551,700,701,850,1000,1001,1800
$names='rest','heat-on','developing','sealed heating','open','full','narrow','partial','close','sealed','cooling','reopen','decay'
$phases=for($p=0;$p -lt $names.Count;$p++){
    $sum=@{Previous=0;Zero=0;Fast=0;Check4=0;Tuned=0;PCG=0}
    $worse=$better=0
    for($i=$cuts[$p];$i -lt $cuts[$p+1];$i++){
        foreach($m in $series.Keys){$sum[$m]+=[int]$series[$m][$i].iterations}
        $diff=[int]$series.Previous[$i].iterations-[int]$series.Zero[$i].iterations
        if($diff -gt 0){$worse++}
        if($diff -lt 0){$better++}
    }
    [pscustomobject]@{
        phase=$names[$p];from=$cuts[$p]/10;until=$cuts[$p+1]/10
        previous=$sum.Previous;zero=$sum.Zero;fast=$sum.Fast;check4=$sum.Check4;tuned=$sum.Tuned;pcg=$sum.PCG
        warmBetter=$better;warmWorse=$worse
    }
}
$phases|Export-Csv "$root/phases.csv" -NoTypeInformation -Encoding ascii
$template=Get-Content "$PSScriptRoot/View.html" -Raw -Encoding utf8
$out=$template.Replace('__SUMMARY__',($summary|ConvertTo-Json -Compress)).Replace('__TRACE__',[IO.File]::ReadAllText("$root/trace.csv").Trim())
[IO.File]::WriteAllText("$root/visual.html",$out)
