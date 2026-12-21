param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
$raw=1..4|ForEach-Object {Import-Csv "$OutDir/timing/worker$_.csv"|Where-Object {[int]$_.rep -gt 0}}
function Get-Middle($a,$key){
    $values=@($a|ForEach-Object {[double]$_.$key}|Sort-Object)
    if($values.Count -ne 3){throw "Expected three samples"}
    return $values[1]
}
$med=foreach($g in $raw|Group-Object id,model,worker){
    $item=$g.Group[0]
    $row=[ordered]@{id=$item.id;model=$item.model;worker=$item.worker}
    foreach($key in $item.PSObject.Properties.Name|Select-Object -Skip 4){$row[$key]=Get-Middle $g.Group $key}
    [pscustomobject]$row
}
$med|Export-Csv "$OutDir/timing/medians.csv" -NoTypeInformation
$result=foreach($g in $med|Group-Object id){
    $b=@($g.Group|Where-Object model -eq 'B'|Sort-Object worker)
    $c=@($g.Group|Where-Object model -eq 'C'|Sort-Object worker)
    $ratios=0..3|ForEach-Object {$c[$_].ms/$b[$_].ms}
    foreach($line in 'B','C'){
        $lanes=if($line -eq 'B'){$b}else{$c}
        $ord=$lanes[0..2]
        $time=$ord.ms|Sort-Object
        $row=[ordered]@{id=$g.Name;model=$line;range=$time[2]/$time[0];r1=$ratios[0];r2=$ratios[1];r3=$ratios[2];pinned=$ratios[3]}
        foreach($key in $ord[0].PSObject.Properties.Name|Select-Object -Skip 3){$row[$key]=Get-Middle $ord $key}
        [pscustomobject]$row
    }
}
$result|Export-Csv "$OutDir/timing/cost.csv" -NoTypeInformation
$comparisons=foreach($key in 'Coast','CoastB','Perturb','Mirror','Tiny','Order','Fine'){
    $rows=Import-Csv "$OutDir/coasts/$key.csv"
    $previous=0
    foreach($row in $rows){
        $rms=[Math]::Sqrt([double]$row.wVar)
        if([int]$row.s%3600 -eq 0){
            $rate=if($previous -and $rms){[Math]::Log($rms/$previous)}
            [pscustomobject]@{id=$key;hour=[int]$row.s/3600;wRms=$rms;logGrowthPerHour=$rate;range=$row.maxRange;spacing=$row.spacing;edge=$row.edgeRms;interior=$row.interiorRms}
            $previous=$rms
        }
    }
}
$comparisons|Export-Csv "$OutDir/growth.csv" -NoTypeInformation
