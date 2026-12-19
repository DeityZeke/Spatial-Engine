param([string]$Root='artifacts/ef3a/replay')
$ErrorActionPreference='Stop'
function Require($condition,$why){if(!$condition){throw $why}}
function Rows($name,$count){
    $all=Import-Csv "$Root/$name.csv"
    Require ($all.Count -eq $count) "$name expected $count"
    foreach($r in $all){
        foreach($field in $r.PSObject.Properties){
            Require ($field.Value -notmatch '^(|NaN|[-+]?Infinity)$') "$name $($field.Name)"
        }
    }
    $all
}
$q=Rows quality 71
$cases='original','reversal','baseline','impulse','chain','building','toggle','independent','diamond','narrow16','wide16','islands8','islands32','wake'
$work=@{}
foreach($r in $q){
    Require ($r.pass -eq 'True' -and [double]$r.div -le 1e-5 -and [double]$r.imbalance -le 1e-6 -and
        [double]$r.heatError -le 1e-8 -and [double]$r.massError -le 1e-8 -and
        [double]$r.meanOrContrast -le 1e-4 -and [double]$r.massOrLower -le 1e-4 -and
        [double]$r.grossRate -le 1e-5 -and [int]$r.arrivalTicks -le 1) "quality $($r.scene)"
    $ref=if($r.scene -eq 'diamond'){'Plain'}else{'Common'}
    $limit=if($r.strategy -eq 'Plain'){20000}else{800}
    Require ($r.reference -eq $ref -and [int]$r.maxSweeps -ge 1 -and [int]$r.maxSweeps -le $limit) 'reference or cap'
    $work["$($r.scene)/$($r.strategy)"]=$r
}
foreach($name in $cases){
    foreach($strategy in 'Common','Aligned','Independent','Sleep','Incremental'){Require $work["$name/$strategy"] "$name $strategy"}
    $s=$work["$name/Sleep"]
    $i=$work["$name/Incremental"]
    foreach($k in 'roomSweeps','slept','joins','splits','alternate','haloBytes','localK','localC','gradient','face'){
        Require ($s.$k -eq $i.$k) "$name disagreement on $k"
    }
}
Require ($work['diamond/Plain'] -and $work['diamond/Sleep'].alternate -eq 1 -and $work['diamond/Sleep'].splits -eq 1) 'loop'
Require ($work['islands8/Sleep'].roomSweeps -eq $work['islands32/Sleep'].roomSweeps) 'unrelated work'
$trace=Import-Csv "$Root/trace.csv"
foreach($name in $cases){
    $ticks=$trace|Where-Object scene -eq $name
    Require ($ticks[0].tick -eq '1' -and $ticks[-1].tick -eq $work["$name/Sleep"].steps) "trace $name"
}
foreach($r in $trace){
    if($r.scene -eq 'diamond' -and $r.tick -eq 41){Require ($r.labels -eq '0-0-0-0') 'alternate route'}
    if($r.scene -eq 'diamond' -and $r.tick -eq 61){Require ($r.labels -eq '0-1-1-1') 'disconnect'}
    if($r.scene -eq 'wake'){
        $visits=$r.sleep.Split('-')
        Require (($visits[2] -eq '0') -eq ([int]$r.tick -lt 56) -and ($visits[31] -eq '0') -eq ([int]$r.tick -lt 81) -and $visits[3] -eq '0') 'wake'
    }
}
foreach($r in (Rows gauges 8)){
    if($r.aligned -eq 'True' -and $r.still -eq 'True'){Require ([double]$r.face -eq 0) 'artificial velocity'}
    $negative=$r.still -eq 'True' -and $r.aligned -eq 'False'
    Require (($r.pass -eq 'False') -eq $negative -and [double]$r.div -le 1e-5) 'gauge sensitivity'
}
$top=Rows topology 24
foreach($g in ($top|Group-Object kind,n)){
    $x,$y=$g.Group
    Require ($g.Count -eq 2 -and $x.local -ne $y.local -and $x.edits -eq 256 -and $x.joins -eq $y.joins -and $x.splits -eq $y.splits -and $x.alternate -eq $y.alternate) 'topology'
}
foreach($worker in 'default0','default1','default2','pinned'){
    $mode=if($worker -eq 'pinned'){'0'}else{'default'}
    Require ((Get-Content "$Root/$worker/host.txt") -match "tiering=$mode pgo=$mode") "mode $worker"
    $graph=Rows "$worker/graph" 96
    $runtime=Rows "$worker/runtime" 204
    $phases=Rows "$worker/phases" 50
    foreach($r in ($runtime+$graph)){Require ([double]$r.ms -ge 15) 'short batch'}
    foreach($g in ($graph|Group-Object kind,n)){
        Require ($g.Count -eq 8 -and ($g.Group.checksum|Sort-Object -Unique).Count -eq 1) "graph checksum $($g.Name)"
    }
    foreach($g in ($runtime|Group-Object scene,strategy)){
        Require (($g.Group.repeat -join ',') -eq '-1,0,1,2') 'order'
        foreach($r in $g.Group){Require ([math]::Abs([double]$r.ms/[int]$r.batch-[double]$r.replayMs) -lt 1e-8) 'normalization'}
    }
    foreach($g in ($runtime|Group-Object scene)){
        $m=$g.Group|Where-Object strategy -in 'Independent','Sleep','Incremental'|Measure-Object checksum -Minimum -Maximum
        Require ($m.Count -eq 12 -and $m.Maximum-$m.Minimum -lt 1e-9) "consumer $($g.Name)"
    }
    foreach($r in $phases){
        Require ($r.steps -eq $work["$($r.scene)/$($r.strategy)"].steps -and [double]$r.p99Us -ge [double]$r.p50Us -and [int]$r.viewPayload -gt 0) 'phase'
    }
}
$summary=Rows summary 64
$html=Get-Content -Raw -Encoding UTF8 "$Root/visual.html"
Require ($html.Contains('A still reaches B') -and !$html.Contains('/*TRACE*/') -and !$html.Contains('/*TIMES*/')) 'visual'
foreach($r in $summary){
    Require ([math]::Abs(100*(1-[double]$r.result/[double]$r.baseline)-[double]$r.savedPct) -le .00501) 'summary'
    if($r.stableGain -eq 'True'){
        foreach($k in 'worker0Pct','worker1Pct','worker2Pct','pinnedPct'){Require ([double]$r.$k -ge 5) 'speed floor'}
        Require ([double]$r.controlSpreadPct -le 15 -and [double]$r.candidateSpreadPct -le 15) 'spread'
    }
}
Write-Host 'EF.3A verified. 14 scenes, 8 gauge challenges including two negative controls, 12 graph cases, four workers.'
