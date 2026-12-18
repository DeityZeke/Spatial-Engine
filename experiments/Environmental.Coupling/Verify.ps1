param([string]$Evidence='artifacts/ef2a/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$root=(Resolve-Path $Evidence).Path
$before="$PSScriptRoot/../../docs/evidence/ef.1"
$old=@(Import-Csv "$before/default0/updates.csv"|Where-Object mode -eq split)
$reference=Import-Csv "$root/reference.csv"
if($reference.Count -ne 1800){throw 'Incomplete reference'}
for($i=0;$i -lt 1800;$i++){
    if($old[$i].sweeps -ne $reference[$i].sweeps){throw "Historical sweep mismatch at $i"}
}
$baseline=Import-Csv "$before/history.csv"|Where-Object {$_.mode -eq 'split' -and $_.mirror -eq 'False' -and $_.second -eq 180}
$all=Import-Csv "$root/outcomes.csv"
$main=$all|Where-Object scenario -eq main
$control=$main|Where-Object policy -eq P1
foreach($name in 'P1','Thin'){
    $case=$main | Where-Object policy -eq $name
    if($case.signatureMiss -ne '0' -or [math]::Abs([double]$baseline.totalNetHeat-[double]$case.netJ) -gt 1e-8 -or
       [math]::Abs([double]$baseline.massB-[double]$case.netMass) -gt 1e-10 -or
       [math]::Abs([double]$baseline.totalAB-[double]$case.AB) -gt 1e-10){throw "Historical mismatch $name"}
}
if($control.events -ne 66152 -or $control.copyB -ne 31538688){throw 'Historical traffic'}
foreach($tag in 'default0','default1','default2','pinned'){
    $cost=Import-Csv "$root/$tag/cost.csv"
    foreach($row in $cost){
        if($row.policy -in 'P0','P1','Thin','continuous' -and $row.signature -ne $reference[-1].fullHash){throw "Worker $tag $($row.policy)"}
    }
}
foreach($name in 'P1','P2'){
    $large=$all | Where-Object {$_.scenario -eq 'large' -and $_.policy -eq $name}
    $four=$all | Where-Object {$_.scenario -eq 'line' -and $_.rooms -eq 4 -and $_.policy -eq $name}
    foreach($key in 'netJ','netMass','arrayB','events','sweeps','pairs','copyB','divMax'){
        if($four.$key -ne $large.$key){throw "Extent $key"}
    }
}
foreach($name in 'P2','P4','Q2'){
    $normal=$main|Where-Object policy -eq $name
    $backward=$all|Where-Object {$_.policy -eq $name -and $_.scenario -eq 'order'}
    foreach($key in 'netJ','netMass','firstB','firstLowB','divMax','maxUerr','maxRateErr'){
        if($normal.$key -ne $backward.$key){throw "Order $key"}
    }
}
$byPhase=Import-Csv "$root/phase.csv"
foreach($case in $main){
    $segments=$byPhase|Where-Object policy -eq $case.policy
    if($segments.Count -ne 10){throw 'Phase count'}
    foreach($field in 'events','sweeps','pairs','copyB','steps'){
        if(($segments | Measure-Object $field -Sum).Sum -ne [double]$case.$field){throw $field}
    }
}
Write-Output 'EF.1 sweep trace, endpoints, worker signatures, order, extent and phase sums passed.'
