param([string]$Path='artifacts/b2/measure')
$ErrorActionPreference='Stop'
function Get-Median($values){
    $v=@($values|Sort-Object)
    return ($v[[int][Math]::Floor(($v.Count-1)/2)]+$v[[int][Math]::Floor($v.Count/2)])/2
}
function Get-Spread($values){
    $stats=$values|Measure-Object -Maximum -Minimum
    return $stats.Maximum/$stats.Minimum
}
$all=foreach($w in 1..4){
    if(!(Select-String "^PASS 630 windows" "$Path/worker$w.log")){throw 'worker'}
    $rows=Import-Csv "$Path/worker$w.csv"|Where-Object phase -eq run
    if($rows.Count -ne 630 -or ($rows|Measure-Object ticks -Minimum).Minimum -lt 120000){throw 'duration'}
    $actual=$rows|ForEach-Object {"$($_.round),$($_.slot),$($_.job),$($_.lane)"}
    if(Compare-Object (Get-Content "$Path/worker$w.plan") $actual -SyncWindow 0){throw 'order'}
    foreach($group in $rows|Group-Object job,lane){
        $r=$group.Group
        $ns=@($r|ForEach-Object {100.0*[double]$_.ticks/[double]$_.n})
        $bytes=@($r|ForEach-Object {[double]$_.bytes/[double]$_.n})
        [pscustomobject]@{worker=$w;job=$r[0].job;lane=$r[0].lane;ns=Get-Median $ns
            spread=Get-Spread $ns;bytes=Get-Median $bytes;maxBytes=($bytes|Measure-Object -Maximum).Maximum
            cpuNs=100.0*($r|Measure-Object cpu100ns -Sum).Sum/($r|Measure-Object n -Sum).Sum
            r1=$ns[0];r2=$ns[1];r3=$ns[2];r4=$ns[3];r5=$ns[4];r6=$ns[5];trend=100*($ns[5]/$ns[0]-1)}
    }
}
$all|Export-Csv "$Path/workers.csv" -NoTypeInformation
$pairs=foreach($g in $all|Group-Object job,worker){
    $a=$g.Group|Where-Object lane -eq A
    foreach($v in $g.Group|Where-Object lane -ne A){
        $row=[ordered]@{worker=$v.worker;job=$v.job;lane=$v.lane;deltaNs=$v.ns-$a.ns;pct=100*($v.ns/$a.ns-1)}
        foreach($r in 1..6){$key="r$r";$row[$key]=100*($v.$key/$a.$key-1)}
        [pscustomobject]$row
    }
}
$pairs|Export-Csv "$Path/pairs.csv" -NoTypeInformation
$summary=foreach($g in $all|Group-Object job){
    $a=@($g.Group|Where-Object lane -eq A)
    $x=Get-Median $a[0..2].ns
    $row=[ordered]@{job=$g.Name;A=$x;bytesA=Get-Median $a[0..2].bytes}
    foreach($lane in 'B','C'){
        $v=@($g.Group|Where-Object lane -eq $lane)
        $y=Get-Median $v[0..2].ns
        $unstable=(Get-Spread $a[0..2].ns) -gt 1.15 -or (Get-Spread $v[0..2].ns) -gt 1.15 -or
            (($a+$v)|Measure-Object spread -Maximum).Maximum -gt 1.25
        $slower=@(0..2|Where-Object {$v[$_].ns -gt $a[$_].ns}).Count
        $flag=$y -gt 1.05*$x -and ($x -ge 100 -or $y-$x -gt 2)
        $pin=$v[3].ns -gt 1.05*$a[3].ns -and ($a[3].ns -ge 100 -or $v[3].ns-$a[3].ns -gt 2)
        $status=if($unstable){'unstable'}elseif(!$flag){'within'}elseif($pin -and $slower -eq 3){'investigate'}else{'mixed'}
        $row[$lane]=$y
        $row["pct$lane"]=100*($y/$x-1)
        $row["pin$lane"]=100*($v[3].ns/$a[3].ns-1)
        $row["bytes$lane"]=Get-Median $v[0..2].bytes
        $row["slower$lane"]=$slower
        $row["status$lane"]=$status
    }
    [pscustomobject]$row
}
$summary|Export-Csv "$Path/summary.csv" -NoTypeInformation
foreach($w in 1..4){
    $r=$all|Where-Object {$_.worker -eq $w -and $_.job -notlike 'Legacy*'}
    $drift=foreach($j in 1..6){
        $key="r$j"
        [Math]::Round((Get-Median @($r|ForEach-Object {100*($_.$key/$_.r1-1)})),2)
    }
    "Worker $w final slower $(($r|Where-Object trend -gt 0).Count)/$($r.Count) round drift % $drift"
}
$summary|Where-Object { $_.statusB -eq 'investigate' -or $_.statusC -eq 'investigate' }|Format-Table
