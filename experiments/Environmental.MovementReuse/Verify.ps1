param([string]$Root='artifacts/ef3c/replay',[switch]$Summary)
$ErrorActionPreference='Stop'
function Require($ok,$reason){if(!$ok){throw $reason}}
function Rows($file,$count){
    $path="$Root/$file.csv"
    $lines=Import-Csv $path
    Require (@($lines).Count -eq $count) "$file expected $count rows"
    Require (!(Select-String -Path $path -Pattern 'NaN|Infinity|,,|,$' -Quiet)) "$file invalid data"
    $lines
}
$q=@{}
foreach($r in (Rows quality 133)){
    $key="$($r.trial)/$($r.policy)"
    $q.Add($key,$r)
    Require ([int]$r.projected+[int]$r.reused -eq [int]$r.steps -and [double]$r.ledger -le 1e-9) "$key ledger or cadence"
    if($r.policy -in 'Combined','Flux','Weights','Full'){
        Require ($r.pass -eq 'True' -and [int]$r.misses -eq 0 -and [double]$r.speedError -le 1e-7 -and
            [double]$r.pressureError -le 1e-7 -and [double]$r.inletError -le 1e-7 -and [double]$r.dyeError -le 1e-7 -and
            [double]$r.volumeError -le 1e-6 -and [double]$r.stockError -le 1e-6 -and [double]$r.deliveryError -le 1e-6 -and
            [int]$r.arrivalTicks -le 1) $key
    }
    if($r.policy -in 'Weights','Flux'){
        $ref=$q["$($r.trial)/Combined"]
        foreach($f in 'dyeError','deliveryError','reused','ledger','stockError'){Require ($r.$f -eq $ref.$f) "$key $f"}
    }
}
foreach($name in 'doors/Fixed','drive/Dependency','drift/Convergence','fan/Convergence'){
    Require ($q[$name].pass -eq 'False') "$name negative control"
}
Require ($q['exact/Combined'].exact -eq 'True' -and $q['hold/Combined'].exact -eq 'False' -and
    [int]$q['readers/Combined'].projected -eq 0) 'fixed point or observations'
foreach($r in (Rows channels 231)){
    Require ([math]::Abs([double]$r.input-[double]$r.output-[double]$r.held) -lt 1e-9) 'channel balance'
}
foreach($r in (Rows events 6552)){
    if($r.policy -in 'Combined','Flux','Weights'){
        Require ($r.changed -ne $r.skipped) "$($r.trial) event $($r.tick)"
    }
}
foreach($r in (Rows feedback 6)){
    Require (($r.exact -eq 'True') -eq ($r.policy -eq 'Certified' -or $r.scene -eq 'still')) 'feedback'
    Require ([double]$r.ledger -lt 1e-8) 'feedback balance'
}
$workers='default0','default1','default2','pinned'
$series=@{}
$table=foreach($worker in $workers){
    $machine=Rows "$worker/host" 1
    Require (($machine.tiering -eq '0' -and $machine.pgo -eq '0') -eq ($worker -eq 'pinned')) 'runtime'
    $phase=@{}
    foreach($r in (Rows "$worker/phases" 48)){
        $key="$($r.trial)/$($r.policy)"
        Require ($r.uses -eq $q[$key].reused -and $r.builds -eq $q[$key].preparations) "$key counters"
        $phase.Add($key,$r)
    }
    $run=Rows "$worker/runtime" 178
    $groups=$run|Where-Object {$_.batch -ne 0}|Group-Object trial,policy
    Require ($groups.Count -eq 59) "$worker coverage"
    foreach($g in $groups){
        $b=$g.Group
        $name=$b[0].trial
        $policy=$b[0].policy
        $key="$name/$policy"
        Require (($b.batch -join ',') -eq '1,2,3') "$worker $key batches"
        $ms=@($b|ForEach-Object {[double]$_.wallMs/[int]$_.repeats}|Sort-Object)
        if(!$series.ContainsKey($key)){$series[$key]=@()}
        $series[$key]+=$ms[1]
        $p=$phase[$key]
        $r=$q[$key]
        if($policy -eq 'Historical'){$r=$q["$name/Full"]}
        if($name -match '^(line|equal)(\d+)$'){$rooms=[int]$Matches[2]}
        elseif($name -in 'four','eight','fan'){$rooms=8}
        elseif($name -eq 'doors'){$rooms=5}else{$rooms=4}
        $cells=64*$rooms
        if($name -eq 'doors'){$cells=272}
        $n=128+[int]$r.steps
        $dt=.2
        if(!$r){$rooms=2;$cells=1920;$n=220;$dt=.1}
        $us=1000*$ms[1]/$n
        $volume=[double]$r.forward+[double]$r.reverse
        $post=[double]$p.decisionMs+[double]$p.projectionMs+[double]$p.prepareMs+[double]$p.transferMs+[double]$p.observeMs
        [pscustomobject]@{worker=$worker;trial=$name;policy=$policy;medianMs=[math]::Round($ms[1],5)
            allocated=[long]$b[0].bytes/[int]$b[0].repeats;updates=$n;rooms=$rooms;cells=$cells
            usPerUpdate=$us;msPerSimSecond=$us/1000/$dt;usPerRoomStep=$us/$rooms;nsPerCellStep=1000*$us/$cells
            postUsPerTick=$(if($p){$post*1000/[int]$r.steps})
            postUsPerM3=$(if($p -and $volume -gt 0){$post*1000/$volume})
            completeUsPerPostM3=$(if($volume -gt 0){$ms[1]*1000/$volume})}
    }
}
function Spread($v){
    $stats=$v[0..2]|Measure-Object -Minimum -Maximum
    $stats.Maximum/$stats.Minimum
}
$comparisons=foreach($key in ($series.Keys|Sort-Object)){
    $name,$policy=$key.Split('/')
    if($policy -eq 'Full'){continue}
    $against=@('Full')
    if($policy -in 'Weights','Flux'){$against+='Combined'}
    if($policy -eq 'Weights'){$against+='Flux'}
    foreach($baseline in $against){
        $b=$series["$name/$baseline"]
        $v=$series[$key]
        Require ($v.Count -eq 4 -and $b.Count -eq 4) "$key workers"
        $ratios=0..3|ForEach-Object {$v[$_]/$b[$_]}
        $ok=($ratios|Measure-Object -Maximum).Maximum -le .95 -and (Spread $b) -le 1.15 -and (Spread $v) -le 1.15
        [pscustomobject]@{trial=$name;baseline=$baseline;candidate=$policy;gain=$ok
            pct0=100*(1-$ratios[0]);pct1=100*(1-$ratios[1]);pct2=100*(1-$ratios[2]);pctPinned=100*(1-$ratios[3])
            baselineSpread=(Spread $b);candidateSpread=(Spread $v)}
    }
}
if($Summary){
    $table|Export-Csv "$Root/summary.csv" -NoTypeInformation -Encoding ascii
    $comparisons|Export-Csv "$Root/comparisons.csv" -NoTypeInformation -Encoding ascii
}
Write-Host 'Verified 133 numerical runs, 231 channels, 6 feedback comparisons and four timing workers.'
