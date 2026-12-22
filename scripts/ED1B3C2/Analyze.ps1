param([string]$Dir='artifacts/ed3c2/measure')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
& "$PSScriptRoot/Order.ps1" -Dir $Dir -Actual
function Get-Middle($list){
    $v=@($list|ForEach-Object {[double]$_}|Sort-Object)
    if(!$v.Count){throw 'no data'}
    return ($v[[int][Math]::Floor(($v.Count-1)/2)]+$v[[int][Math]::Floor($v.Count/2)])/2
}
$all=foreach($w in 1..4){Import-Csv "$Dir/w$w.csv"}
$rows=@($all|Where-Object {[int]$_.rep -gt 0})
$record=foreach($group in ($rows|Group-Object job,lane,worker)){
    $v=$group.Group
    $r=[ordered]@{job=$v[0].job;lane=$v[0].lane;worker=[int]$v[0].worker}
    foreach($key in $v[0].PSObject.Properties.Name|Select-Object -Skip 5){
        $r[$key]=Get-Middle $v.$key
        if($key -in 'totalMs','hotMs'){
            $span=$v|Measure-Object $key -Minimum -Maximum
            $r[$key+'Min']=$span.Minimum
            $r[$key+'Max']=$span.Maximum
            $r[$key+'Ratio']=$span.Maximum/$span.Minimum
        }
    }
    $r['cpuMeanMs']=($v|Measure-Object cpuMs -Average).Average
    $r['nsPerAdvance']=$r.hotMs*1e6/($r.fields*$r.steps)
    $r['nsPerActive']=if($r.activeEvents){$r.hotMs*1e6/$r.activeEvents}
    $r['maxHotB']=($v|Measure-Object hotB -Maximum).Maximum
    [pscustomobject]$r
}
$record|Export-Csv "$Dir/medians.csv" -NoTypeInformation -Encoding ascii
$history=Import-Csv "$PSScriptRoot/../../docs/evidence/ed.1b.3c1/history.csv"
$summary=foreach($g in ($record|Group-Object job,lane)){
    $v=@($g.Group|Where-Object worker -le 3)
    if($v.Count -ne 3){throw 'ordinary worker missing'}
    $job=$v[0].job;$lane=$v[0].lane
    $r=[ordered]@{job=$job;lane=$lane}
    $prior=$history|Where-Object {$_.job -eq $job -and ($_.lane -eq 'Bare') -eq ($lane -eq 'Bare') -and $_.metric -eq 'totalMs'}
    $r['storedC']=$prior.historical
    $r['storedRebuilt']=$prior.control
    $r['storedC1']=$prior.corrected
    foreach($key in $v[0].PSObject.Properties.Name|Select-Object -Skip 3){
        $r[$key]=if($key -eq 'nsPerActive' -and !$v[0].activeEvents){$null}else{Get-Middle $v.$key}
    }
    $r['cpuMeanMs']=($v|Measure-Object cpuMeanMs -Average).Average
    [pscustomobject]$r
}
$summary|Sort-Object job,lane|Export-Csv "$Dir/summary.csv" -NoTypeInformation -Encoding ascii
$pairs=foreach($g in $record|Group-Object job){
    foreach($pair in 'C C1','C C2','C1 C2'){
        $a,$b=$pair.Split(' ')
        $old=@($g.Group|Where-Object lane -eq $a|Sort-Object worker)
        $now=@($g.Group|Where-Object lane -eq $b|Sort-Object worker)
        if($old.Count -ne 4 -or $now.Count -ne 4){throw 'worker'}
        foreach($m in 'totalMs','hotMs'){
            $x=$old.$m;$y=$now.$m
            $delta=foreach($i in 0..3){100*($y[$i]/$x[$i]-1)}
            $ns=foreach($i in 0..3){($y[$i]-$x[$i])*1e6/($old[$i].fields*$old[$i].steps)}
            $tag=if(($delta|Measure-Object -Minimum).Minimum -gt 5 -and ($ns|Measure-Object -Minimum).Minimum -gt 2){'slower'}
                elseif(($delta|Measure-Object -Maximum).Maximum -lt -5 -and ($ns|Measure-Object -Maximum).Maximum -lt -2){'faster'}
                elseif(($delta|Where-Object {$_ -lt 0}) -and ($delta|Where-Object {$_ -gt 0})){'mixed'}
                else{'below'}
            foreach($lane in $old,$now){
                $span=$lane[0..2]|Measure-Object $m -Minimum -Maximum
                if($span.Maximum -gt 1.15*$span.Minimum -or ($lane|Where-Object {$_."$($m)Ratio" -gt 1.25})){$tag+='-unstable';break}
            }
            $l=Get-Middle $x[0..2];$r=Get-Middle $y[0..2]
            [pscustomobject]@{job=$g.Name;before=$a;after=$b;metric=$m;old=$l;current=$r;delta=$r-$l;pct=100*($r/$l-1)
                w1=$delta[0];w2=$delta[1];w3=$delta[2];pinned=$delta[3];flag=$tag}
        }
    }
}
$pairs|Export-Csv "$Dir/pairs.csv" -NoTypeInformation -Encoding ascii
$probe=foreach($w in 1..4){
    $v=Import-Csv "$Dir/w$w.csv.probe"|Where-Object {[int]$_.rep -gt 0}
    foreach($g in $v|Group-Object mode){
        $span=$g.Group|Measure-Object ms -Minimum -Maximum
        [pscustomobject]@{worker=$w;mode=$g.Name;ms=Get-Middle $g.Group.ms;ratio=$span.Maximum/$span.Minimum}
    }
}
$probe|Export-Csv "$Dir/probe.csv" -NoTypeInformation -Encoding ascii
if(($record|Measure-Object maxHotB -Maximum).Maximum -gt 0){Write-Warning 'nonzero recurring allocation'}
