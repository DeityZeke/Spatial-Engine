param([Parameter(Mandatory)][string]$Dir,[switch]$Focus)
$cases=if($Focus){9}else{54}
$ErrorActionPreference='Stop'
function Get-Median3($a){
    if($a.Count -ne 3){throw 'Expected three'}
    ($a|Sort-Object)[1]
}
function Get-Total($a,$field){($a|Measure-Object -Property $field -Sum).Sum}
$raw=foreach($i in 1..4){
    if(!(Select-String -Path "$Dir/w$i.txt" -Pattern 'clock 10000000')){throw 'clock'}
    $data=Import-Csv "$Dir/w$i.csv"
    if($data.Count -ne $cases*2*30){throw "incomplete w$i"}
    $data
}
$samples=foreach($g in ($raw|Where-Object {[int]$_.rep -gt 0}|Group-Object worker,id,lane,rep)){
    $a=$g.Group[0]
    $n=Get-Total $g.Group n
    if($g.Count -ne 8 -or ($g.Group.part|Sort-Object -Unique).Count -ne 8){throw 'window'}
    [pscustomobject]@{worker=$a.worker;id=$a.id;lane=$a.lane;repeat=$a.rep;ops=$n
        ns=100*(Get-Total $g.Group ticks)/$n;bytes=(Get-Total $g.Group bytes)/$n;answer=$a.answer}
}
$samples|Export-Csv "$Dir/samples.csv" -NoTypeInformation
$medians=foreach($g in ($samples|Group-Object worker,id,lane)){
    $a=$g.Group[0]
    $ms=$g.Group.ns|Sort-Object
    [pscustomobject]@{worker=$a.worker;id=$a.id;lane=$a.lane
        ns=Get-Median3 $ms;bytes=Get-Median3 $g.Group.bytes;spread=$ms[2]/$ms[0]}
}
$medians|Export-Csv "$Dir/medians.csv" -NoTypeInformation
$results=foreach($g in ($medians|Group-Object id)){
    $m=$g.Group
    $a=@($m|Where-Object lane -eq 'A'|Sort-Object worker)
    $b=@($m|Where-Object lane -eq 'B'|Sort-Object worker)
    if($a.Count -ne 4 -or $b.Count -ne 4){throw 'workers'}
    $answers=@($raw|Where-Object id -eq $g.Name|Select-Object -ExpandProperty answer -Unique)
    if($answers.Count -ne 1 -and $g.Name -notlike "Defect.*"){throw "answer $($g.Name)"}
    $ord=0..2
    $x=$a[$ord].ns|Sort-Object
    $y=$b[$ord].ns|Sort-Object
    $between=[math]::Max($x[2]/$x[0],$y[2]/$y[0])
    $inside=($m.spread|Measure-Object -Maximum).Maximum
    $ratio=0..3|ForEach-Object {$b[$_].ns/$a[$_].ns}
    $direction=0..3|ForEach-Object {
        $diff=$b[$_].ns-$a[$_].ns
        if([math]::Abs($diff) -le (.05*$a[$_].ns) -or ($a[$_].ns -lt 100 -and [math]::Abs($diff) -le 2)){0}else{[math]::Sign($diff)}
    }
    $sum=($direction|Measure-Object -Sum).Sum
    $status=if($g.Name -like "Defect.*"){'changed-answer'}
        elseif($between -gt 1.15 -or $inside -gt 1.25){'unstable'}
        elseif($sum -eq 4){'regression'}elseif($sum -eq -4){'faster'}
        elseif(($direction|Where-Object {$_ -ne 0} |Measure-Object).Count){'mixed'}else{'within'}
    [pscustomobject]@{id=$g.Name;oldNs=$x[1];newNs=$y[1];deltaNs=$y[1]-$x[1];pct=100*($y[1]/$x[1]-1)
        allocA=Get-Median3 $a[$ord].bytes;allocB=Get-Median3 $b[$ord].bytes
        r1=$ratio[0];r2=$ratio[1];r3=$ratio[2];pinned=$ratio[3];pinnedA=$a[3].ns;pinnedB=$b[3].ns
        between=$between;inside=$inside;screen=$status}
}
$results|Export-Csv "$Dir/results.csv" -NoTypeInformation
$results|Group-Object screen|Select-Object Name,Count
if($Focus){return}
$scale=foreach($model in 'Core','Next'){
    foreach($lane in 'A','B'){
        $a=$medians|Where-Object {$_.lane -eq $lane -and $_.id -eq "$model.axis"}|Sort-Object worker
        foreach($kind in 'double','extent','east','west','remote','longer'){
            $b=$medians|Where-Object {$_.lane -eq $lane -and $_.id -eq "$model.$kind"}|Sort-Object worker
            $r=0..3|ForEach-Object {$b[$_].ns/$a[$_].ns}
            [pscustomobject]@{model=$model;lane=$lane;case=$kind;r1=$r[0];r2=$r[1];r3=$r[2];pinned=$r[3]}
        }
    }
}
$scale|Export-Csv "$Dir/scale.csv" -NoTypeInformation
