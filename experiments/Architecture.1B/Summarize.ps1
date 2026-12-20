param([string]$Timing='artifacts/ar1b/timing')
$ErrorActionPreference='Stop'
$observations=foreach($file in Get-ChildItem -File "$Timing/*.csv" | Where-Object BaseName -match '^[A-E][1-4]$'){
    $run=$file.BaseName
    foreach($g in (Import-Csv $file.FullName|Group-Object op)){
        $a=$g.Group|Sort-Object {[double]$_.nsPerOp}
        $median=[double]$a[1].nsPerOp
        $spread=([double]$a[2].nsPerOp-[double]$a[0].nsPerOp)/$median
        if($a.Count -ne 3 -or @($a.check|Select-Object -Unique).Count -ne 1){throw "Invalid $run $($g.Name)"}
        $short=($a|Where-Object {[double]$_.ms -lt 10}).Count -gt 0
        [pscustomobject]@{
            Worker=$run;Op=$g.Name;ns=[Math]::Round($median,4)
            batchUs=[Math]::Round($median*[int]$a[1].count/1000,4)
            spreadPct=[Math]::Round(100*$spread,2)
            unstable=($short -or $spread -gt .15)
            bytesPerBatch=([long]$a[1].threadB/[int]$a[1].batches)
            check=$a[1].check
        }
    }
}
$observations | Export-Csv "$Timing/medians.csv" -NoTypeInformation
$summary=foreach($g in ($observations|Group-Object Op)){
    if(@($g.Group.check | Select-Object -Unique).Count -ne 1){throw "cross-build mismatch $($g.Name)"}
    foreach($v in ($g.Group | Group-Object {$_.Worker[0]})){
        $rows=$v.Group
        if($rows.Count -ne 4){throw 'missing worker'}
        [pscustomobject]@{Op=$g.Name;Variant=$v.Name;W1=$rows[0].ns;W2=$rows[1].ns;W3=$rows[2].ns
            Median=($rows[0..2].ns|Sort-Object)[1];Pinned=$rows[3].ns
            Flag=($rows|Where-Object unstable|ForEach-Object {$_.Worker}) -join ' '}
    }
}
$summary|Export-Csv "$Timing/summary.csv" -NoTypeInformation
