param([string]$Path='artifacts/b2/sensitivity')
$ErrorActionPreference='Stop'
if((Get-Item "$Path/errors.txt").Length -or !(Select-String '^PASS 630 windows' "$Path/worker1.log")){throw 'diagnostic incomplete'}
$rows=Import-Csv "$Path/worker1.csv"|Where-Object phase -eq run
$actual=$rows|ForEach-Object {"$($_.round),$($_.slot),$($_.job),$($_.lane)"}
if($rows.Count -ne 630 -or ($rows|Measure-Object ticks -Minimum).Minimum -lt 120000 -or
    (Compare-Object (Get-Content "$Path/worker1.plan") $actual -SyncWindow 0)){throw 'schedule'}
foreach($g in $rows|Group-Object job,round){
    if(($g.Group.answer|Select-Object -Unique).Count -ne 1){throw 'answers'}
}
foreach($g in $rows|Where-Object job -in 'Shuffled4096','Coherent4096','Population100000'|Group-Object job,lane){
    $values=@($g.Group|ForEach-Object {100.0*[double]$_.ticks/[double]$_.n}|Sort-Object)
    "$($g.Name) median ns $(($values[2]+$values[3])/2)"
}
