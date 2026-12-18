param([string]$Evidence='artifacts/ef2a/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$cases=Import-Csv "$root/outcomes.csv"
$main=$cases|Where-Object scenario -eq main
$reference=$main|Where-Object policy -eq P1
$cost=@{}
$profile=@{}
$stages=@{}
foreach($tag in 'default0','default1','default2','pinned'){
    foreach($item in 'cost','profile','timing'){
        foreach($row in Import-Csv "$root/$tag/$item.csv"){
            $key=$tag+$row.policy
            if($item -eq 'cost'){$cost[$key]=$row}
            elseif($item -eq 'profile'){$profile[$key]=$row}
            else{$stages[$key+$row.phase]=$row}
        }
    }
}
function Get-MiddleValue($table,$key,$field){
    if(!$table.ContainsKey("default0$key")){return ''}
    $sorted=foreach($id in 0..2){[double]$table["default$id$key"].$field}
    ($sorted|Sort-Object)[1]
}
$results=foreach($policy in @('continuous','P0')+$main.policy){
    $m=if($policy -in 'continuous','P0'){$reference}else{$main|Where-Object policy -eq $policy}
    $total=Get-MiddleValue $cost $policy elapsedMs
    $events=if($policy -eq 'continuous'){0}else{[int]$m.events}
    $copied=if($policy -eq 'continuous'){0}else{[int]$m.copyB}
    $screen=if($m.signatureMiss -eq 0){'exact'}elseif([double]$m.divMax -gt 1e-5){'failed'}elseif(
        [double]$m.maxRateErr -le 1e-5 -and [double]$m.maxRoomKerr -le 1e-4 -and [double]$m.maxRoomMassErr -le 1e-4 -and
        [double]$m.maxLowErr -le 1e-4 -and [math]::Abs([double]$m.firstB-41.3) -le .1000001 -and [math]::Abs([double]$m.firstLowB-76.4) -le .1000001){'numerical'}else{'review'}
    [pscustomobject]@{
        policy=$policy;events=$events;copyB=$copied;sweeps=$m.sweeps;ms=$total
        medianUs=Get-MiddleValue $cost $policy medianUs
        p95Us=Get-MiddleValue $cost $policy p95Us
        pinnedMs=$cost["pinned$policy"].elapsedMs
        instrumentedMs=Get-MiddleValue $profile $policy elapsedMs
        innerMs=Get-MiddleValue $profile $policy interiorMs
        refreshMs=Get-MiddleValue $profile $policy copyMs
        shiftMs=Get-MiddleValue $profile $policy shiftMs
        div=$m.divMax;maxUerr=$m.maxUerr;firstB=$m.firstB;lowB=$m.firstLowB
        netJ=$m.netJ;errorJ=[double]$m.netJ-[double]$reference.netJ
        netMass=$m.netMass;massError=[double]$m.netMass-[double]$reference.netMass
        screen=$screen
    }
}
$results|Export-Csv -NoTypeInformation -Encoding ascii "$root/comparison.csv"
$byPhase=foreach($p in Import-Csv "$root/phase.csv"){
    $p|Add-Member -NotePropertyName medianTotalUs -NotePropertyValue (Get-MiddleValue $stages ($p.policy+$p.phase) elapsedUs)
    $p
}
$byPhase|Export-Csv -NoTypeInformation -Encoding ascii "$root/by-phase.csv"
$time=Import-Csv "$root/screen.csv"
$scale=foreach($r in $cases){
    if($r.scenario -eq 'main'){continue}
    $test=$time|Where-Object {$_.scenario -eq $r.scenario -and $_.policy -eq $r.policy -and $_.rooms -eq $r.rooms}
    [pscustomobject]@{scenario=$r.scenario;rooms=$r.rooms;policy=$r.policy;ms=$test.ms;perRoomMs=[double]$test.ms/[int]$r.rooms;events=$r.events;sweeps=$r.sweeps;div=$r.divMax;firstB=$r.firstB;firstLowB=$r.firstLowB;firstReversal=$r.firstReversal;maxUerr=$r.maxUerr;maxKerr=$r.maxRoomKerr;maxMassErr=$r.maxRoomMassErr}
}
$scale|Export-Csv -NoTypeInformation -Encoding ascii "$root/scenarios.csv"
$html=Get-Content -Raw -Encoding UTF8 "$PSScriptRoot/View.html"
foreach($file in 'comparison','scenarios','map','steps'){
    $lines=Get-Content "$root/$file.csv"
    if($file -eq 'map'){$lines=$lines -match '^(policy|P1|P2|P4|P16|Q2|S1|S8),'}
    if($file -eq 'steps'){$lines=$lines -match '^(policy|P1|P2|P4|P16|Q2|S1|S8),'}
    $html=$html.Replace("@$file@",($lines -join "`n").Replace('"',''))
}
[IO.File]::WriteAllText("$root/visual.html",$html)
