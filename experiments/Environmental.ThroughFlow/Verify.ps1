param([string]$Root='artifacts/ef3b/replay',[switch]$Summary)
$ErrorActionPreference='Stop'
function Require($ok,$reason){if(!$ok){throw $reason}}
function Rows($name,$n){
    $file="$Root/$name.csv"
    $rows=Import-Csv $file
    Require (@($rows).Count -eq $n) "$name expected $n rows"
    Require (!(Select-String -Path $file -Pattern 'NaN|Infinity|,,|,$' -Quiet)) "$name nonfinite or missing"
    $rows
}
$cases=@{}
foreach($r in (Rows results 26)){
    $cases.Add($r.case,$r)
    Require ([double]$r.div -le 1e-7 -and [double]$r.imbalance -le 1e-7 -and
        [double]$r.directError -le 1e-7 -and [double]$r.ledger -le 1e-9 -and
        [double]$r.courant -le .9 -and [double]$r.settledChange -le 1e-8 -and
        [double]$r.settledRate -gt 0 -and [double]$r.first -gt 0 -and
        [math]::Abs([double]$r.input-[double]$r.output-[double]$r.remaining) -le 1e-9) $r.case
}
foreach($r in (Rows plug 14)){
    $q=$cases[$r.case]
    Require ([math]::Abs([double]$q.mean-[double]$r.meanExpected) -le .001 -and
        [math]::Abs([double]$q.sd-[double]$r.sdExpected) -le .001 -and
        [double]$q.output -ge .999999*[double]$q.input -and
        [double]$r.speedError -le 1e-7 -and [double]$r.pressureError -le 1e-7) $r.case
}
foreach($key in 'one','four','points','copies','ports'){
    foreach($f in 'first','mean','sd','input','output','remaining','formationIterations','transportIterations'){
        Require ($cases[$key].$f -eq $cases.line16.$f) "$key $f"
    }
}
$rates=@{}
foreach($r in (Rows ports 558)){
    $rates["$($r.case)/$($r.stage)/$($r.port)"]=[double]$r.endNet
    Require ([double]$r.endGross -ge [math]::Abs([double]$r.endNet)) 'gross transfer'
    if([double]$r.area -eq 0){
        foreach($f in 'forwardVolume','reverseVolume','forwardDye','reverseDye'){
            Require ([double]$r.$f -eq 0) "sealed $f"
        }
    }
}
Require ($rates['loop/0/2'] -gt $rates['loop/1/2'] -and $rates['loop/2/2'] -eq 0 -and
    $rates['loop/2/4'] -gt $rates['loop/0/4'] -and $rates['loop/2/6'] -gt $rates['loop/0/6'] -and
    $rates['loop/3/4'] -lt 0 -and $rates['loop/4/2'] -lt 0) 'loop sequence'
foreach($port in 2,4,6){
    Require ([math]::Abs($rates["lower/0/$port"]*2-$rates["restricted/0/$port"]) -lt 1e-7) 'drive scaling'
}
foreach($r in (Rows local 16)){
    Require ([int]$r.correctionCells -eq 64*[int]$cases[$r.case].transportIterations -and
        [double]$r.speedDelta -gt 0 -and [double]$r.concentrationDelta -gt 0) 'local response'
}
$null=Rows arrival 182
$null=Rows velocity 56
foreach($name in 'profile','history'){
    $rows=Import-Csv "$Root/$name.csv"
    foreach($group in ($rows|Group-Object case)){
        $r=$cases[$group.Name]
        Require ($group.Group[-1].tick -eq [int]$r.steps-1) "$name $($group.Name) end"
        if($name -eq 'profile'){
            Require ($group.Count -eq ([int]$r.steps/10+1)*[int]$r.owners) "$name $($group.Name) size"
        }
    }
    Require (@($rows.case|Sort-Object -Unique).Count -eq 26) "$name coverage"
}
$table=foreach($worker in 'default0','default1','default2','pinned'){
    $machine=Rows "$worker/host" 1
    Require (($machine.tiering -eq '0' -and $machine.pgo -eq '0') -eq ($worker -eq 'pinned')) 'runtime'
    $phases=Rows "$worker/phases" 26
    $run=Rows "$worker/runtime" 79
    Require (@($phases.case|Sort-Object -Unique).Count -eq 26) "$worker coverage"
    foreach($r in $phases){
        $b=@($run|Where-Object {$_.case -eq $r.case -and $_.batch -ne 0})
        Require (($b.batch -join ',') -eq '1,2,3' -and [double]$r.projectMs -ge [double]$r.includedSolveMs) $r.case
        $ms=@($b|ForEach-Object {[double]$_.wallMs/[int]$_.repeats}|Sort-Object)
        [pscustomobject]@{worker=$worker;case=$r.case;medianMs=[math]::Round($ms[1],4)
            usPerTransportTick=[math]::Round(1000*([double]$r.editMs+[double]$r.projectMs+[double]$r.tracerMs+[double]$r.observationMs)/[int]$cases[$r.case].steps,3)
            allocated=[long]$b[0].allocatedBytes/[int]$b[0].repeats}
    }
}
if($Summary){$table|Export-Csv "$Root/summary.csv" -NoTypeInformation -Encoding ascii}
Write-Host 'Verified 26 scenes, analytical controls, transfers, local response and 4 timing workers.'
