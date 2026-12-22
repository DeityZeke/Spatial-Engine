param([Parameter(Mandatory)][string]$Dir,[switch]$Actual)
$ErrorActionPreference='Stop'
$plan=@(Import-Csv "$Dir/schedule.csv")
if($Actual){
    $rows=@(foreach($w in 1..4){Import-Csv "$Dir/w$w.csv"})
    if($rows.Count -ne $plan.Count){throw 'row count'}
    for($i=0;$i -lt $plan.Count;$i++){
        foreach($p in 'worker','rep','order','job','lane'){
            if($plan[$i].$p -cne $rows[$i].$p){throw "execution order $i $p"}
        }
    }
    "PASS execution matches all $($rows.Count) planned positions"
}
$jobs=@('fixed1','sparse1','fixed2','sparse2','fixed4','sparse4','fixed8','sparse8','swap1','dense','observe','coarse','audit','profile','retain','empty','near','cycles','collect','mixed')
if(($plan|Group-Object job).Count -ne $jobs.Count -or ($plan|Group-Object worker).Count -ne 4){throw 'jobs'}
foreach($w in 1..4){
    $worker=@($plan|Where-Object worker -eq $w)
    foreach($job in $jobs){
        $lanes=@('C','C1','C2')
        if($job -match '^(fixed|coarse)'){$lanes+='Bare'}
        $n=$lanes.Count
        $all=@($worker|Where-Object job -eq $job)
        if($all.Count -ne (2+2*$n)*$n){throw $job}
        $positions=@{};$pairs=@{}
        foreach($rep in -1..(2*$n)){
            $run=@($all|Where-Object rep -eq $rep)
            if($run.Count -ne $n -or (Compare-Object $lanes $run.lane)){throw "lanes $w $job $rep"}
            for($i=0;$i -lt $n;$i++){
                if([int]$run[$i].order -ne $i){throw 'ordinal'}
                if($rep -le 0){continue}
                $positions["$($run[$i].lane) $i"]++
                for($j=$i+1;$j -lt $n;$j++){$pairs["$($run[$i].lane) $($run[$j].lane)"]++}
            }
        }
        foreach($x in $lanes){
            for($i=0;$i -lt $n;$i++){if($positions["$x $i"] -ne 2){throw "$w $job $x at $i"}}
            foreach($y in $lanes){if($x -ne $y -and $pairs["$x $y"] -ne $n){throw "$w $job $x before $y"}}
        }
    }
    "PASS worker $w all 20 jobs, each position twice per lane, every ordered pair 3/3 or 4/4, cold and warm excluded"
}
foreach($w in 1..4){
    $modes='Plain','Checked','Stable','Both'
    if($Actual){$probe=@(Import-Csv "$Dir/w$w.csv.probe"|Where-Object {[int]$_.rep -gt 0})}
    $counts=@{};$first=@{}
    foreach($rep in 1..8){
        $offset=$w+[Math]::Floor(($rep-1)/2)
        $sequence=foreach($i in 0..3){$modes[($offset+$(if($rep%2){$i}else{3-$i}))%4]}
        for($i=0;$i -lt 4;$i++){
            if($Actual -and $probe[4*($rep-1)+$i].mode -ne $sequence[$i]){throw 'probe order'}
            $first["$($sequence[$i]) $i"]++
            for($j=$i+1;$j -lt 4;$j++){$counts["$($sequence[$i]) $($sequence[$j])"]++}
        }
    }
    if($first.Count -ne 16 -or $counts.Count -ne 12 -or @($first.Values|Where-Object {$_ -ne 2}).Count -or @($counts.Values|Where-Object {$_ -ne 4}).Count){throw 'probe imbalance'}
}
"PASS isolated diagnostics, every position twice per mode, every pair 4/4 per worker"
# Reconstruct both inherited expressions using the 14-job traversal,
# including the separate bare reference pair. Old=2 and New=3 on fixed1.
foreach($mode in 'measured','patched'){
    $first=@(0,0,0,0);$prior=0
    foreach($w in 1..4){foreach($rep in 1..3){
        $index=(14-$w-$rep)%14
        $shift=if($mode -eq 'measured'){($w+$rep+$index)%4}else{($w+$rep)%4}
        $first[$shift]++
        if(((6-$shift)%4) -lt ((7-$shift)%4)){$prior++}
    }}
    "fixed1 $mode first counts $first Old before New $prior/12"
    if($mode -eq 'patched' -and ($prior -ne 9 -or ($first -ne 3))){throw 'rotation prediction'}
}
$raw=foreach($w in 1..4){Import-Csv "$PSScriptRoot/../../docs/evidence/ed.1b.3c1/rerun/w$w.csv"}
foreach($job in 'fixed1','dense'){
    $prior=0
    foreach($g in ($raw|Where-Object {$_.job -eq $job -and [int]$_.rep -gt 0}|Group-Object worker,rep)){
        if(($g.Group|Where-Object lane -eq 'Old').order -lt ($g.Group|Where-Object lane -eq 'New').order){$prior++}
    }
    "3C.1 stored $job Old before New $prior/12"
}
