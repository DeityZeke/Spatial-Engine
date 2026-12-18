param([string]$Evidence='artifacts/ef2d/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$quality=Import-Csv "$root/quality.csv"
$levels=Import-Csv "$root/levels.csv"
$cost=@{}
foreach($tag in 'default0','default1','default2','pinned'){
    foreach($r in Import-Csv "$root/$tag/cost.csv"){$cost[$tag+$r.scene+$r.mode]=$r}
}
function Get-MedianValue($key,$field){
    $list=foreach($id in 0..2){[double]$cost["default$id$key"].$field}
    ($list|Sort-Object)[1]
}
$summary=foreach($q in $quality){
    $key=$q.scene+$q.mode
    $control=if($q.mode -eq 'Tuned'){'Previous'}else{'Tuned'}
    $elapsed=Get-MedianValue $key ms
    $pressure=Get-MedianValue $key pressureMs
    $win=$q.pass -eq 'True'
    foreach($tag in 'default0','default1','default2','pinned'){
        if([double]$cost[$tag+$key].ms -gt .95*[double]$cost[$tag+$q.scene+$control].ms){$win=$false}
    }
    $passes=($levels|Where-Object {$_.scene -eq $q.scene -and $_.mode -eq $q.mode}|Measure-Object visits -Sum).Sum
    $n=[int]$q.cells
    if(!$passes){
        $open=(Import-Csv "$root/open.csv"|Where-Object {$_.scene -eq $q.scene -and $_.mode -eq $q.mode}).open
        $passes=$n*([int]$q.iterations+.5*[int]$open)
    }
    $count=[int]$q.iterations
    $steps=[int]$q.steps
    [pscustomobject]@{
        scene=$q.scene;mode=$q.mode;ms=$elapsed;run0=$cost['default0'+$key].ms;run1=$cost['default1'+$key].ms
        run2=$cost['default2'+$key].ms;pinned=$cost['pinned'+$key].ms;cpuMs=Get-MedianValue $key cpuMs
        pressureMs=$pressure;totalUsPerStep=$elapsed*1000/$steps;usPerSolve=$pressure*1000/$steps
        msPerSimSecond=$elapsed/($steps*[double]$q.dt);p95Us=Get-MedianValue $key p95Us
        iterations=$count;perStep=$count/$steps;usPerIter=1000*$pressure/$count
        passes=$passes/$n;nsPerVisit=1e6*$pressure/$passes;decadesPerUs=[double]$q.decades/(1000*$pressure)
        createUs=Get-MedianValue $key createUs;createB=Get-MedianValue $key createB
        backing=$cost['default0'+$key].backing;control=$control;win=$win
    }
}
$summary|Export-Csv "$root/summary.csv" -NoTypeInformation -Encoding ascii
$sample=foreach($tag in 'default','pinned','first','second','warmed'){
    $dir=if($tag -eq 'default'){$root}else{"$root/$tag"}
    foreach($g in (Import-Csv "$dir/sampling.csv"|Group-Object source,operation)){
        $v=($g.Group|Sort-Object {[double]$_.us})[2]
        [pscustomobject]@{
            runtime=$tag;source=$v.source;operation=$v.operation
            nsPerCall=1000*[double]$v.us/[int]$v.calls
            nsPerSample=if([int]$v.samples){1000*[double]$v.us/[int]$v.samples}else{0}
            bytesPerCall=[int]$v.bytes/[int]$v.calls;payload=$v.payload
        }
    }
}
$sample|Export-Csv "$root/access.csv" -NoTypeInformation -Encoding ascii
$html=Get-Content "$PSScriptRoot/View.html" -Raw -Encoding utf8
foreach($name in 'fields','history','convergence','maintenance','quality','summary','access','stages'){
    $html=$html.Replace("__${name}__",[IO.File]::ReadAllText("$root/$name.csv").Trim().Replace('"',''))
}
[IO.File]::WriteAllText("$root/visual.html",$html)
