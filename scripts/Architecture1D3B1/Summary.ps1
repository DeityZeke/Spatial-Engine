param([string]$InputPath='artifacts/b1/measure')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
function Get-Middle($values){
    $a=@($values|Sort-Object)
    ($a[[math]::Floor(($a.Count-1)/2)]+$a[[math]::Floor($a.Count/2)])/2
}
function Get-Spread($values){
    $m=$values|Measure-Object -Minimum -Maximum
    $m.Maximum/$m.Minimum
}
$medians=foreach($i in 1..4){
    $rows=Import-Csv "$InputPath/worker$i.csv"|Where-Object phase -eq run
    if($InputPath -match 'corrected' -and @($rows|Where-Object {[long]$_.ticks -lt 120000}).Count){throw 'short window'}
    $plan=Get-Content "$InputPath/worker$i.plan"
    $order=$rows|ForEach-Object {"$($_.round),$($_.slot),$($_.job),$($_.lane)"}
    if($rows.Count -ne 252 -or (Compare-Object $plan $order -SyncWindow 0)){throw 'schedule'}
    foreach($group in $rows|Group-Object job,lane){
        $r=$group.Group
        if($r.Count -ne 6 -or @($r|Where-Object slot -eq 0).Count -ne 3){throw 'unbalanced'}
        $ns=$r|ForEach-Object {100.0*[double]$_.ticks/[double]$_.n}
        $bytes=$r|ForEach-Object {[double]$_.bytes/[double]$_.n}
        [pscustomobject]@{worker=$i;job=$r[0].job;lane=$r[0].lane;ns=Get-Middle $ns
            spread=Get-Spread $ns;bytes=Get-Middle $bytes;maxBytes=($bytes|Measure-Object -Maximum).Maximum
            cpuNs=100.0*($r|Measure-Object cpu100ns -Sum).Sum/($r|Measure-Object n -Sum).Sum}
    }
}
$medians|Export-Csv "$InputPath/medians.csv" -NoTypeInformation
$results=foreach($group in $medians|Group-Object job){
    $a=@($group.Group|Where-Object lane -eq A)
    $b=@($group.Group|Where-Object lane -eq B)
    $x=Get-Middle $a[0..2].ns
    $y=Get-Middle $b[0..2].ns
    $repeat=@(0..2|Where-Object {$b[$_].ns -gt $a[$_].ns}).Count
    $unstable=(Get-Spread $a[0..2].ns) -gt 1.15 -or (Get-Spread $b[0..2].ns) -gt 1.15 -or
        ($group.Group.spread|Measure-Object -Maximum).Maximum -gt 1.25
    $flag=$y -gt 1.05*$x -and ($x -ge 100 -or $y-$x -gt 2)
    $pin=$b[3].ns -gt 1.05*$a[3].ns -and ($a[3].ns -ge 100 -or $b[3].ns-$a[3].ns -gt 2)
    $status=if($unstable){'unstable'}elseif(!$flag){'within'}elseif($pin -and $repeat -eq 3){'investigate'}else{'mixed'}
    [pscustomobject]@{job=$group.Name;before=[math]::Round($x,2);after=[math]::Round($y,2)
        pct=[math]::Round(100*($y/$x-1),2);pinnedPct=[math]::Round(100*($b[3].ns/$a[3].ns-1),2)
        slower=$repeat;bytesA=[math]::Round((Get-Middle $a[0..2].bytes),2);bytesB=[math]::Round((Get-Middle $b[0..2].bytes),2)
        status=$status}
}
$results|Export-Csv "$InputPath/summary.csv" -NoTypeInformation
$results|Format-Table -AutoSize
