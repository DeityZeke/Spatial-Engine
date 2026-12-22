param([string]$Root='docs/evidence/ed.1b.3c1')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$earlier='docs/evidence/ed.1b.3c'
$all=@(Import-Csv "$earlier/measure/medians.csv") + @(Import-Csv "$earlier/audit/medians.csv")
$live=Import-Csv "$Root/rerun/medians.csv"
function Get-OrdinaryMedian($rows,$column){
    if($rows.Count -ne 3){throw "Missing ordinary workers $column"}
    return @($rows|ForEach-Object {[double]$_.$column}|Sort-Object)[1]
}
$table=foreach($pair in Import-Csv "$Root/rerun/pairs.csv" |Where-Object metric -eq totalMs){
    $name=$pair.job
    $job=$name.Replace('sparse','fixed')
    $lane=if($pair.after -eq 'Bare'){'Bare'}elseif($name -match '^(fixed|coarse|audit)'){'Inventory'}else{'Events'}
    $stored=@($all|Where-Object {$_.job -eq $job -and $_.lane -eq $lane -and $_.worker -le 3})
    $old=@($live|Where-Object {$_.job -eq $name -and $_.lane -eq $pair.before -and $_.worker -le 3})
    $new=@($live|Where-Object {$_.job -eq $name -and $_.lane -eq $pair.after -and $_.worker -le 3})
    foreach($key in 'n','fields','steps','motions','events','reads','checksum','stored'){
        if($stored[0].$key -ne $old[0].$key){throw "Historical mismatch $name $key"}
    }
    foreach($key in 'totalMs','hotMs','setupMs','motionMs','integrationMs','releaseMs','collectionMs','transportMs','auditMs','publishMs','readMs','loadMs','allocB','setupB','motionB','hotB','publishB','stateB','scratchB','movementB','heldB','planEventB'){
        [pscustomobject]@{job=$name;lane=$lane;metric=$key;historical=Get-OrdinaryMedian $stored $key
            control=Get-OrdinaryMedian $old $key;corrected=Get-OrdinaryMedian $new $key}
    }
}
$table|Export-Csv "$Root/history.csv" -NoTypeInformation -Encoding ascii
