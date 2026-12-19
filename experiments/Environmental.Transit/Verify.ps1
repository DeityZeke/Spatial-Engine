param([string]$Evidence='artifacts/ef2g/replay')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
function Assert-Transit($Condition,$Why){if(!$Condition){throw $Why}}
function Compare-Number([double]$X,[double]$Y,[double]$Tolerance=1e-8){
    Assert-Transit ([math]::Abs($X-$Y) -le $Tolerance) "Mismatch $X vs $Y"
}
function Read-Rows($File,[int]$Count){
    $rows=@(Import-Csv "$Evidence/$File.csv")
    Assert-Transit ($rows.Length -eq $Count) "Row count $File"
    $rows
}
$duct=Read-Rows duct 116
foreach($r in $duct){
    Compare-Number $r.residual 0
    Compare-Number $r.receiverError 0
    Compare-Number $r.supplied ([double]$r.recovered+[double]$r.remaining)
    if($r.model -ne 'Plug'){continue}
    $match=@($duct|Where-Object {$_.model -eq 'Exact' -and $_.event -eq $r.event -and $_.volume -eq $r.volume -and $_.dt -eq $r.dt})
    Assert-Transit ($match.Length -eq 1) 'Oracle missing'
    foreach($k in 'arrival','p10','p50','p90','mean','sd','recovered','peak','exposure'){
        $tol=if($k -in 'p10','p50','p90'){[double]$r.dt+1e-8}else{1e-8}
        Compare-Number $r.$k $match[0].$k $tol
    }
}
$quality=Read-Rows quality 9
$held=Read-Rows held 22
$expected=@{Tuned=76.4;Feature=42.5;Floor=48.6;Profile=51.7;Staged=56.4}
foreach($r in ($quality+$held)){
    if($r.scene -eq 'original'){Compare-Number $r.lower $expected[$r.model]}
    Compare-Number $r.residualM 0
    Compare-Number $r.residualJ 0
    Compare-Number $r.netAir 0 1e-6
    Compare-Number $r.airAB $r.airBA
    Compare-Number $r.netMass ([double]$r.smokeAB-[double]$r.smokeBA)
    if($r.model -eq 'Staged'){
        Assert-Transit ([double]$r.weight -gt 0 -and [double]$r.weight -le 1) 'CFL'
        if($r.scene -ne 'liner'){Assert-Transit ($r.transport -eq 'False') 'Review changed gate'}
    }
}
$profiles=Read-Rows isolation 13
foreach($r in $profiles){
    if($r.receiver -eq $r.input){Compare-Number $r.lower $expected[$r.receiver]}
}
$last=@{}
Import-Csv "$Evidence/room.csv"|ForEach-Object {
    $id=$_.scene+$_.model
    if($_.width -eq 0){
        Compare-Number $_.airAB 0
        Compare-Number $_.airBA 0
        if($last.ContainsKey($id)){
            Compare-Number $_.ab $last[$id].ab
            Compare-Number $_.ba $last[$id].ba
        }
    }
    $last[$id]=$_
}
foreach($r in (Read-Rows bridge 26)){
    Compare-Number ([double]$r.a+[double]$r.b+[double]$r.pipe+[double]$r.withdrawn+[double]$r.lost) 1020
    Compare-Number ([double]$r.markA+[double]$r.markB+[double]$r.markPipe+[double]$r.drainedMark+[double]$r.lostMark) 500
    if($r.state -ne 'open'){Compare-Number $r.flow 0}
}
foreach($g in ((Read-Rows contention 6)|Group-Object order)){
    Compare-Number ($g.Group|Measure-Object committed -Sum).Sum 100
}
foreach($g in ((Read-Rows journey 283)|Group-Object case)){
    $arrival=@{reverse=80;stop=3701;steady=101}
    Compare-Number $g.Group[-1].time $arrival[$g.Name]
    Compare-Number $g.Group[-1].escaped 10
}
foreach($r in (Read-Rows history 36)){Assert-Transit ([int]$r.high -le [int]$r.capacity) 'record growth'}
foreach($r in (Read-Rows chain 40)){
    Compare-Number $r.travel (3.2*[int]$r.room) 1e-5
    Compare-Number $r.residual 0
    Compare-Number $r.recovered 1
    if($r.model -in 'Exact','Plug'){Compare-Number $r.frontError 0}
}
$seen=@{}
foreach($worker in 'default0','default1','default2','pinned'){
    foreach($r in (Read-Rows "$worker/runtime" 15)){
        if($seen.ContainsKey($r.model)){Compare-Number $seen[$r.model] $r.checksum}
        $seen[$r.model]=$r.checksum
        Assert-Transit ([double]$r.advanceMs -gt 0 -and [double]$r.completeMs -gt 0) 'Unmeasured'
    }
    foreach($r in (Read-Rows "$worker/world" 72)){
        Compare-Number $r.visits (8192*[int]$r.active)
        $density=if($r.rich -eq 'True'){16}else{32}
        Compare-Number $r.checksum ([int]$r.demand*64*$density)
        $id=$r.count+'-'+$r.active+'-'+$r.demand+'-'+$r.rich
        if($seen.ContainsKey($id)){Compare-Number $seen[$id] $r.bytes}
        $seen[$id]=$r.bytes
    }
    foreach($r in (Read-Rows "$worker/pipes" 72)){Assert-Transit ([double]$r.ns -gt 0) 'Pipe timing'}
}
$page=Get-Content "$Evidence/visual.html" -Raw -Encoding utf8
Assert-Transit ($page -notmatch '__[a-z-]+__' -and $page.Contains('Work per tick')) 'Incomplete visualization'
'PASS EF.2G | 116 duct rows, 31 environmental rows, 13 isolation controls, lifecycle, histories, 40 serial outlets, four workers and dashboard'
