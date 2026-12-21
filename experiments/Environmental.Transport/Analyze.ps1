param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
Set-Location -LiteralPath $OutDir
if(Test-Path timing/worker4.csv){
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

}
$cases=Import-Csv results.csv
$planes=@{}
foreach($row in Import-Csv planes.csv){$planes["$($row.key)/$($row.t)/$($row.h)"]=$row}
$fields=@{}
foreach($g in (Import-Csv restricted.csv|Group-Object key)){
    $fields[$g.Name]=@($g.Group|ForEach-Object {[double]$_.theta})
}
$rows=@{}
foreach($a in $cases){
    if($a.stop){continue}
    $id=$a.key
    $p=$planes["$id/$($a.seconds)/600"]
    $h=$planes["$id/$($a.seconds)/1200"]
    $fix=$planes["$id/1800/600"]
    $rows[$id]=[pscustomobject]@{
        key=$id; peak=$a.peak;core=$a.half;eq=$a.equivalent;rms=$a.rms;w50=$a.w50;w90=$a.w90
        cells=$a.cells;time=$a.at;reach=$a.reach;after=$a.after;mean=$a.meanW
        q600=[double]$p.rise/$a.seconds;q1200=[double]$h.rise/$a.seconds
        heat600=[double]$p.above/$a.seconds;heat1200=[double]$h.above/$a.seconds
        inputPct=100*[double]$p.above/$a.input;grossPct=100*[double]$p.above/$p.grossDonor
        fixedW=$fix.maxW;fixedCore=$fix.half;fixedEq=$fix.equivalent;fixedRms=$fix.rms;fixedQ=$fix.q
        lateW=$planes["$id/3600/600"].maxW;tagEnd=$p.tagAbove
    }
}
$rows.Values|Sort-Object key|Export-Csv observables.csv -NoTypeInformation
$comparisons=foreach($id in ($rows.Keys|Sort-Object)){
    $other=if($id -match '^(O|N|Tall|S|Sea)[123]-T.M.$'){
        $id -replace '([123])-T',"$([int]$Matches[0].Split('-')[0].Substring($Matches[1].Length)-1)-T"
    }elseif($id -match '(X|Z|Half|Quarter|Dt|Fixed|Wide|Mirror|Seed)$'){
        $id -replace '(X|Z|Half|Quarter|Dt|Fixed|Wide|Mirror|Seed)$',''
    }else{continue}
    if(!$rows.ContainsKey($other)){continue}
    $x=$rows[$other];$y=$rows[$id]
    $r=[ordered]@{from=$other;to=$id}
    foreach($name in $y.PSObject.Properties.Name|Select-Object -Skip 1){
        $floor=switch -Regex ($name){
            '^(peak|after|fixedW|lateW|mean)$'{.01;break}
            '^heat'{10;break}
            '^time$'{30;break}
            '^(q|fixedQ|cells|tagEnd)'{1;break}
            'Pct$'{.001;break}
            default{20}
        }
        $r[$name]=if([math]::Abs([double]$x.$name) -ge $floor -and $y.$name -ne ''){
            100*[math]::Abs(([double]$y.$name-[double]$x.$name)/[double]$x.$name)
        }
    }
    if($fields[$id] -and $fields[$other]){
        $sum=0
        for($j=0;$j -lt 192;$j++){$sum+=[math]::Abs($fields[$id][$j]-$fields[$other][$j])}
        $r['stateL1K']=$sum/192
    }else{$r['stateL1K']=$null}
    [pscustomobject]$r
}
$comparisons|Export-Csv transitions.csv -NoTypeInformation
"Completed $($rows.Count) of $($cases.Count) cases, $($planes.Count) plane observations"
