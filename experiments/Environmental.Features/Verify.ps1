param([string]$Evidence='artifacts/ef2e/replay')
$ErrorActionPreference='Stop'
[Threading.Thread]::CurrentThread.CurrentCulture=[Globalization.CultureInfo]::InvariantCulture
$dir=(Resolve-Path $Evidence).Path
function Assert-Result($ok,$name){if(!$ok){throw "EF.2E failed $name"}}
function Test-Close([double]$value,[double]$expected,[double]$limit=1e-8){
    Assert-Result ([Math]::Abs($value-$expected) -le $limit) "$value versus $expected"
}
$all=Import-Csv "$dir/quality.csv"
$original=Import-Csv "$dir/local/quality.csv"
Assert-Result ($all.Count -eq 24 -and $original.Count -eq 5) 'case count'
$q=@{}
foreach($r in ($all+$original)){
    $id=$r.scene+$r.model
    if($q.ContainsKey($id)){Assert-Result (($q[$id]|ConvertTo-Json) -ceq ($r|ConvertTo-Json)) $id}
    $q[$id]=$r
    Test-Close $r.ledgerJ 0 .00001
    Test-Close $r.ledgerM 0 1e-9
    Test-Close $r.net 0 1e-6
    Test-Close $r.div 0 .00001
    Assert-Result ($r.model -eq 'Tuned' -or ($r.transport -ne 'True' -and $r.regional -eq 'False')) "Review changed conclusion $id"
}
foreach($scene in 'liner','original','reversal','weaker','moved','higher','late'){
    foreach($model in 'Tuned','Layers','Feature'){Assert-Result ($q.ContainsKey($scene+$model)) "$scene $model"}
}
Test-Close $q.linerTuned.far90 3.6401380464058772
Assert-Result ($q.originalTuned.hash -eq '03E41BE7C5C4E807' -and $q.reversalTuned.hash -eq '330FD837DA74F810') 'tuned historical anchors'
Test-Close $q.originalTuned.lower 76.4
Test-Close $q.originalTuned.arrival 41.3
Test-Close $q.originalFloor.lower 48.6
Test-Close $q.originalFeature.lower 42.5
Test-Close $q.originalHybrid.lower 40.8
Test-Close $q.originalHybrid.mass $q.originalFeature.mass
Test-Close $q.originalHybrid.energy $q.originalFeature.energy
$interface=Import-Csv "$dir/local/interface.csv"
Test-Close $interface[-1].remoteMass .39679403875047176
Test-Close $interface[2].smokeMAE $interface[4].smokeMAE
Assert-Result ([double]$interface[5].smokeMAE -lt [double]$interface[3].smokeMAE) 'local error'
$clocks=Import-Csv "$dir/cadence.csv"
$failed=@($clocks|Where-Object flag -ne 'ok')
Assert-Result ($clocks.Count -eq 24 -and $failed.Count -eq 1 -and $failed[0].mode -eq 'Warm' -and $failed[0].dt -eq '0.2' -and $failed[0].flag -eq 'momentum stability') 'expected unstable case'
$world=Import-Csv "$dir/world.csv"
Assert-Result ($world.Count -eq 5 -and ($world.hash|Select-Object -Unique).Count -eq 1) 'world'
foreach($r in $world){
    Test-Close $r.check $world[0].check
    Test-Close $r.advances (500*[int]$r.active)
    Test-Close $r.publications (50*[int]$r.active)
}
$history=Import-Csv "$dir/transition.csv"
Assert-Result ($history.Count -eq 72 -and $history[1].rounds -eq 16) 'retention'
foreach($r in $history){
    Test-Close $r.energyDelta 0 1e-6
    Test-Close $r.massDelta 0 1e-10
}
foreach($r in Import-Csv "$dir/channels.csv"){Test-Close $r.inventory (10*[int]$r.passives)}
Assert-Result ((Import-Csv "$dir/knots.csv").Count -eq 10) 'full comparison'
$control=@{}
foreach($tag in 'default0','default1','default2','pinned'){
    $base="$dir/$tag"
    Assert-Result ((Get-Content "$base/runtime.txt") -eq (Get-Content "$base/localRuntime.txt")) $tag
    $cost=(Import-Csv "$base/cost.csv") + @(Import-Csv "$base/localCost.csv")
    Assert-Result ($cost.Count -eq 5) 'models'
    foreach($r in $cost){
        Test-Close $r.inventoryA (10-[double]$q['original'+$r.mode].mass)
        Assert-Result ([long]$r.payload -lt 128MB -and [double]$r.us -gt 0) 'model bounds'
    }
    $demand=(Import-Csv "$base/demand.csv") + @(Import-Csv "$base/localDemand.csv")
    Assert-Result ($demand.Count -eq 48) 'demand count'
    foreach($n in 0,1,100,1000,10000,100000){
        $rows=@($demand|Where-Object demand -eq "$n")
        Assert-Result (($rows.mode|Select-Object -Unique).Count -eq 8) 'coverage'
        $expected=($rows|Where-Object mode -eq Virtual).check
        foreach($r in $rows){
            $key=$r.mode+$n
            if($r.mode -in 'Baked','Cached'){Test-Close $r.check $expected .00001}
            if($tag -eq 'default0'){$control[$key]=$r}
            Test-Close $r.inventoryA $control[$key].inventoryA
            Test-Close $r.check $control[$key].check .00001
            Test-Close $r.reads ($n*10)
            Test-Close $r.updates (10*[int]($n -gt 0))
            if(!$n){Test-Close $r.publishedB 0}
        }
    }
}
'EF.2E verified 25 distinct cases, 24 clock trials including the expected stop, transition, residency and 192 complete workloads.'
