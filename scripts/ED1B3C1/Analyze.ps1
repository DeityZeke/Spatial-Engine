param([string]$Dir='artifacts/ed3c1/measure')
$ErrorActionPreference='Stop'
function Get-EDMedian($list){
    if($list.Count -ne 3){throw "expected three rows"}
    [double]($list|Sort-Object {[double]$_})[1]
}
$raw=foreach($w in 1..4){Import-Csv "$Dir/w$w.csv"}
$summary=foreach($g in ($raw|Group-Object job,lane,worker)){
    $v=@($g.Group|Where-Object {[int]$_.rep -gt 0})
    $r=[ordered]@{job=$v[0].job;lane=$v[0].lane;worker=$v[0].worker}
    foreach($m in $v[0].PSObject.Properties.Name|Select-Object -Skip 5){
        $r[$m]=Get-EDMedian $v.$m
        if($m -in 'totalMs','hotMs'){
            $x=$v|Measure-Object -Property $m -Minimum -Maximum
            $r[$m+'Noise']=$x.Maximum -gt 1.25*$x.Minimum
        }
    }
    [pscustomobject]$r
}
$summary|Export-Csv "$Dir/medians.csv" -NoTypeInformation -Encoding ascii
$result=foreach($g in $summary|Group-Object job){
    foreach($pair in 'BareOld Bare','Old New'){
        $a,$b=$pair.Split(' ')
        $old=@($g.Group|Where-Object lane -eq $a|Sort-Object worker)
        $now=@($g.Group|Where-Object lane -eq $b|Sort-Object worker)
        if(!$old.Count -or !$now.Count){continue}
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
                $spread=$lane[0..2]|Measure-Object $m -Minimum -Maximum
                if($spread.Maximum -gt 1.15*$spread.Minimum -or $lane.($m+'Noise') -contains $true){$tag+='-unstable';break}
            }
            $l=Get-EDMedian $x[0..2];$r=Get-EDMedian $y[0..2]
            [pscustomobject]@{job=$g.Name;before=$a;after=$b;metric=$m;old=$l;current=$r;delta=$r-$l;pct=100*($r/$l-1)
                w1=$delta[0];w2=$delta[1];w3=$delta[2];pinned=$delta[3];flag=$tag}
        }
    }
}
$result|Export-Csv "$Dir/pairs.csv" -NoTypeInformation -Encoding ascii
