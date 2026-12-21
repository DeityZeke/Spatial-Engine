param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
Set-Location -LiteralPath $OutDir
$raw=1..4|ForEach-Object {Import-Csv "timing/worker$_.csv"|Where-Object {[int]$_.rep -gt 0}}
$med=foreach($g in $raw|Group-Object id,model,mode,worker){
    $a=$g.Group[0]
    if($g.Count -ne 3){throw 'incomplete'}
    $row=[ordered]@{key=$a.model+$a.mode+'-'+$a.id;worker=$a.worker}
    foreach($field in $a.PSObject.Properties.Name|Select-Object -Skip 4){
        $row[$field]=@($g.Group|ForEach-Object {[double]$_.$field}|Sort-Object)[1]
    }
    [pscustomobject]$row
}
$med|Export-Csv timing/medians.csv -NoTypeInformation
$summary=Import-Csv base/summary.csv,mixed/summary.csv
$tracks=Import-Csv base/tracks.csv,mixed/tracks.csv
$planes=Import-Csv base/planes.csv,mixed/planes.csv
$fields=Import-Csv base/restricted.csv,mixed/restricted.csv
$ledger=@{}
Get-Content base/extended.jsonl,mixed/ledgers.jsonl|ForEach-Object {$x=$_|ConvertFrom-Json;$ledger[$x.key]=$x}
$map=@{}
foreach($s in $summary){
    if($s.stop){throw $s.key}
    $entry=[ordered]@{}
    foreach($name in 'peak','t','z','whole','half','equivalent','q600','heat600','anomaly600','ke','meanPeak','reach'){
        $entry[$name]=$s.$name
    }
    $entry['combined600']=[double]$s.heat600+$ledger[$s.key].Diff600/[double]$s.seconds
    $map[$s.key]=$entry
}
foreach($r in $tracks|Where-Object t -in 1800,3600,7200){
    foreach($name in 'peak','sectionRms','ke','tempMax'){$map[$r.key]["$name-$($r.t)"]=$r.$name}
}
foreach($r in $planes|Where-Object {$_.type -eq 'fixed' -and $_.z -in 300,600 -and $_.t -in 1800,3600}){
    foreach($name in 'maxW','whole','half','rms','w50','w90','equivalent','q'){
        $map[$r.key]["$name-$($r.z)-$($r.t)"]=$r.$name
    }
}
$project=@{}
foreach($g in $fields|Group-Object key){$project[$g.Name]=$g.Group}
function Compare-Sequence($prefix,$names){
    for($i=1;$i -lt $names.Count;$i++){
        $a=$prefix+'-'+$names[$i-1];$b=$prefix+'-'+$names[$i]
        if(!$map.ContainsKey($a) -or !$map.ContainsKey($b)){continue}
        $row=[ordered]@{from=$a;to=$b}
        foreach($name in $map[$a].Keys){
            $threshold=switch -Regex ($name){
                '^(peak|meanPeak|maxW)' {.01;break}
                '^ke' {.001;break}
                '^(heat|anomaly|combined)' {10;break}
                '^q' {1;break}
                '^t$' {30;break}
                '^tempMax' {.001;break}
                default {20}
            }
            $u=[double]$map[$a][$name];$v=[double]$map[$b][$name]
            $row[$name]=if([math]::Abs($u) -ge $threshold -and $map[$b][$name] -ne ''){100*($v-$u)/[math]::Abs($u)}
        }
        foreach($field in 'thetaMean','wFace'){
            $row["restrictedRms-$field"]=if($project[$a] -and $project[$b]){
                $sq=0
                for($j=0;$j -lt 192;$j++){
                    $sq+=[math]::Pow(([double]$project[$a][$j].$field-[double]$project[$b][$j].$field),2)
                }
                [math]::Sqrt($sq/192)
            }
        }
        [pscustomobject]$row
    }
}
$changes=foreach($prefix in 'B0','C0','C1','C2','C3'){
    Compare-Sequence $prefix @('Coarse','Pulse','Both','Fine')
    Compare-Sequence $prefix @('X750','Pulse','X187','X93')
    Compare-Sequence $prefix @('Z300','Pulse','Z75','Z37')
    foreach($base in 'Stable','Neutral'){
        Compare-Sequence $prefix @(($base+'Coarse'),$base,($base+'Both'),($base+'Fine'))
    }
    foreach($id in 'Cell','Quarter','Odd','Outer','Step3','High'){Compare-Sequence $prefix @('Pulse',$id)}
    Compare-Sequence $prefix @('Fine','Fine3')
    Compare-Sequence $prefix @('Stable','StableHigh')
}
$changes|Export-Csv changes.csv -NoTypeInformation
