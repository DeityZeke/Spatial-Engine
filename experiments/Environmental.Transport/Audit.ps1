param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
Set-Location -LiteralPath $OutDir
function Test-RecordCount($rows,$target,$name){
    if($rows.Count -ne $target){throw "$name expected $target, found $($rows.Count)"}
}
$run=@{}
foreach($r in Import-Csv results.csv){
    if($r.stop -or $run.ContainsKey($r.key)){throw $r.key}
    $run[$r.key]=$r
}
Test-RecordCount $run 132 'runs'
$measures=Import-Csv manufactured.csv
Test-RecordCount $measures 126 'manufactured'
$arch=Import-Csv archive.csv
Test-RecordCount $arch 210 'archived'
$hist=Get-Content before.txt
$post=Get-Content after.txt
if(Compare-Object ($hist -notmatch 'Time Elapsed') ($post -notmatch 'Time Elapsed')){throw 'historical drift'}
Test-RecordCount @($post -match 'identical .* frames') 25 'Mixing'
Test-RecordCount @($post -match 'bitwise frames') 24 'Vertical'
$ledger=@{}
foreach($line in Get-Content ledgers.jsonl){
    $a=$line|ConvertFrom-Json
    $ledger[$a.s.Id]=$a
    if($a.WorstDiv -gt 1e-8 -or $a.WorstPressure -gt 1e-8 -or $a.MaxImpulseError -gt 1e-6 -or $a.MaxCfl -gt .85){throw $a.s.Id}
}
Test-RecordCount $ledger 132 'ledgers'
$seen=@{}
$worst=0.0
$background=0.0
$byHeight=@{}
foreach($p in Import-Csv planes.csv){
    $id=$p.key
    $r=$run[$id]
    $h=[int]$p.h
    $j="$id/$h"
    $t=[int]$p.t
    if(($t -eq 0 -and $seen.ContainsKey($j)) -or ($t -gt 0 -and $t -ne 300+$seen[$j])){throw "$id time $t"}
    $seen[$j]=$t
    $u=[double]$p.rise
    $v=[double]$p.sink
    $expected=1.15*1005*.001*[double]$r.slope*($h*($u-$v)-.5*[double]$r.dz*($u+$v))
    $background=[math]::Max($background,[math]::Abs($expected-[double]$p.bg)/[math]::Max(1,$t))
    $actual=[double]$p.bg+[double]$p.anomaly+[double]$p.correction+[double]$p.diffusion
    $input=[double]$r.input*[math]::Min(1.0,$t/[double]$ledger[$id].s.Off)
    $errorJ=[math]::Max([math]::Abs([double]$p.above-$actual),[math]::Abs([double]$p.below+$actual-$input))
    if($errorJ -gt .001*[double]$r.width+1e-8*$input){throw "$j inventory at $t"}
    $worst=[math]::Max($worst,$errorJ)
    $byHeight[$h]=[math]::Max([double]$byHeight[$h],$errorJ)
}
if($background -ge 1e-6){throw "donor discrepancy $background"}
foreach($id in $run.Keys){foreach($h in 300,600,1200){
    if($seen["$id/$h"] -ne [int]$run[$id].seconds){throw "missing $id/$h"}
}}
"PASS $($run.Count) runs. Max cumulative donor background discrepancy divided by elapsed time $background W/m"
"Max slab error with independent forcing $worst J/m. 300/600/1200 m $($byHeight[300]) / $($byHeight[600]) / $($byHeight[1200])"
$timing=Import-Csv (Get-ChildItem timing/worker*.csv).FullName
Test-RecordCount $timing 340 'timing'
foreach($g in $timing|Group-Object worker,id){
    if((($g.Group.rep|ForEach-Object {[int]$_}|Sort-Object) -join ',') -ne '-1,0,1,2,3'){throw $g.Name}
}
foreach($g in $timing|Where-Object {$_.id -in 'Limited','Extent','East','West'}|Group-Object worker){
    if(($g.Group.state|Sort-Object -Unique).Count -ne 1 -or ($g.Group.logical|Sort-Object -Unique).Count -ne 1){throw 'extent'}
}
'PASS archive replay, manufactured count, timing repetitions and translation checks'
