param([Parameter(Mandatory)][string]$Run)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
foreach($id in 'sections','islands'){
    $prior=Import-Csv "docs/evidence/ed.1b.3a/$id.csv"
    $current=Import-Csv "$Run/$id.csv"
    $columns=$prior[0].PSObject.Properties.Name|Where-Object {$_ -ne 'wall'}
    if($prior.Count -ne $current.Count -or (Compare-Object $prior $current -Property $columns -CaseSensitive -SyncWindow 0)){throw $id}
    if($id -eq 'sections' -and ($current|Measure-Object frames -Sum).Sum -ne 4044){throw 'frames'}
    "PASS $id $($current.Count) rows equal 3A trajectories and hashes"
}
