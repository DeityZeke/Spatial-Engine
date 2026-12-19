param([string]$Evidence='artifacts/ef2h/replay')
$ErrorActionPreference='Stop'
Set-StrictMode -Version Latest
function Assert-Result($Ok,$Why){if(!$Ok){throw $Why}}
function Read-Evidence($Name,$Count){
    $records=@(Import-Csv "$Evidence/$Name.csv")
    Assert-Result ($records.Length -eq $Count) "$Name count"
    $records
}
function Test-Near([double]$X,[double]$Y){
    Assert-Result ([math]::Abs($X-$Y) -le 1e-8*[math]::Max(1,[math]::Abs($Y))) "$X vs $Y"
}
function Test-Arrival([int]$X,[int]$Y,[int]$Margin){
    if($X -lt 0 -or $Y -lt 0){return $X -eq $Y}
    [math]::Abs($X-$Y) -le $Margin
}
$mass=@{}
$twins=@()
foreach($r in (Read-Evidence moments 9)){
    $mass[$r.fill]=[double]$r.marked
    if($r.fill -like 'Twin*'){$twins+=$r}
    Assert-Result (($r.canInherit -eq 'True') -eq ($r.fill -eq 'Clear')) 'background'
}
foreach($k in 'marked','centroid','spatialVariance','first','last','peak'){Test-Near $twins[0].$k $twins[1].$k}
$lossless='Raw','Best','Sparse','Runs'
$pipe=@{}
foreach($r in (Read-Evidence pipe 315)){
    $key="$($r.fill).$($r.schedule).$($r.form)"
    $pipe.Add($key,$r)
    Test-Near ([double]$r.retained+[double]$r.delivered) $mass[$r.fill]
    Test-Near $r.maxBalance 0
    if($r.form -in $lossless){Assert-Result ($r.exact -eq 'True' -and $r.detector -eq 'True') $key}
}
foreach($r in $pipe.Values){
    $ref=$pipe["$($r.fill).$($r.schedule).Raw"]
    $pass=(Test-Arrival $ref.front $r.front 1) -and (Test-Arrival $ref.onePct $r.onePct 1) -and
        [math]::Abs([double]$r.peak-[double]$ref.peak) -le .05000000001 -and
        [double]$r.deliveryL1 -le (.05*$mass[$r.fill]+1e-8) -and $r.wrong -eq '0'
    Assert-Result ($pass -eq ($r.detector -eq 'True')) 'pipe gate'
}
Test-Near $pipe['Outlet.Forward.Best'].initial 1
Test-Near $pipe['Uniform.Forward.Best'].initial .1
Test-Near $pipe['Inlet.Forward.Best'].front 90
Test-Near $pipe['Inlet.Cycles.Buckets'].front 63
Test-Near $pipe['Middle.Pause.Best'].front 3655
Test-Near $pipe['Stripe.Forward.Best'].bytes 6000
Assert-Result ($pipe['Stripe.Forward.Mean'].detector -eq 'True' -and $pipe['Stripe.Forward.Mean'].exact -eq 'False') 'consumer distinction'
$outlets=Read-Evidence outlets 25200
$a=@($outlets|Where-Object {$_.fill -eq 'TwinA' -and $_.schedule -eq 'Forward' -and $_.form -eq 'Best'})
$b=@($outlets|Where-Object {$_.fill -eq 'TwinB' -and $_.schedule -eq 'Forward' -and $_.form -eq 'Best'})
$diff=0
for($j=0;$j -lt 140;$j++){$diff+=[math]::Abs([double]$a[$j].actual-[double]$b[$j].actual)*10}
Test-Near $diff 80
$room=@{}
foreach($r in (Read-Evidence room 65)){
    $key="$($r.fixture).$($r.schedule).$($r.form)"
    $room.Add($key,$r)
    Test-Near $r.massError 0
    Test-Near $r.heatError 0
    Assert-Result ([double]$r.div -le 1e-5) $key
    $pass=(Test-Arrival $r.arrivalTick $r.expectedTick 30) -and (Test-Arrival $r.lowTick $r.expectedLowTick 30) -and
        [double]$r.maxK -le .5 -and [double]$r.maxC -le .05 -and $r.wrong -eq '0' -and
        [double]$r.netL1 -le [math]::Max(1e-8,.05*[double]$r.gross)
    Assert-Result ($pass -eq ($r.detector -eq 'True')) $key
    if($r.form -in $lossless){
        Assert-Result ($pass -and $r.exact -eq 'True') $key
        if($r.fixture -eq 'Original'){Assert-Result ($r.endHash -eq '03E41BE7C5C4E807') $key}
    }
}
Test-Near $room['Near.Once.Best'].arrivalTick 67
Test-Near $room['Far.Once.Best'].arrivalTick -1
Test-Near $room['Near.Once.Skip3s'].arrivalTick 97
Test-Near $room['Original.Once.Still'].lowTick 857
Test-Near $room['Original.Cycles.Best'].lowTick 764
Test-Near $room['Near.Cycles.Best'].peakBytes 92160
Assert-Result ($room['Near.Once.Peaks'].exact -eq 'True' -and $room['Near.Cycles.Peaks'].detector -eq 'False') 'drift'
$null=Read-Evidence trace 3785
$summary=Read-Evidence timing 52
foreach($id in 'default0','default1','default2','pinned'){
    $hostInfo=Get-Content "$Evidence/$id/host.txt" -Raw
    $flags=if($id -eq 'pinned'){'tiering=0 pgo=0'}else{'tiering=default pgo=default'}
    Assert-Result ($hostInfo.Contains($flags)) $id
    $rows=Import-Csv "$Evidence/$id/runtime.csv"
    $groups=$rows|Group-Object -Property caseName -AsHashTable -AsString
    foreach($item in $summary){
        $name=$item.caseName
        $g=$groups[$name]
        $measured=@($g|Where-Object {[int]$_.repeat -ge 0}|Sort-Object {[double]$_.ns})
        Assert-Result ((($measured.repeat|Sort-Object) -join ',') -eq '0,1,2') "$id $name"
        Assert-Result ($g.repeat -contains '-1' -and $g.repeat -contains '-2') "$id first/warm"
        foreach($r in $measured){
            Assert-Result ([double]$r.ms -ge 15 -and [int]$r.batch -gt 0) "$id duration"
            Test-Near $r.ns (1e6*[double]$r.ms/[int]$r.batch)
            if($name -eq 'Path.Keep'){Test-Near $r.allocatedB 0}
        }
        $col=if($id -eq 'pinned'){'pinnedNs'}else{$id.Replace('default','ns')}
        Test-Near $item.$col $measured[1].ns
    }
    foreach($scene in 'Near','Original'){
        $control=[double]$groups["$scene.Keep.Window"][0].checksum
        foreach($kind in 'Raw','Best'){
            foreach($r in $groups["$scene.$kind.Window"]){Test-Near $r.checksum $control}
        }
    }
}
Assert-Result ((Get-Item "$Evidence/visual.html").Length -gt 100000) 'missing dashboard'
Write-Output 'PASS 315 pipe and 65 room comparisons, matched moments, trajectory gates, ledgers, original hash and 624 timed batches'
