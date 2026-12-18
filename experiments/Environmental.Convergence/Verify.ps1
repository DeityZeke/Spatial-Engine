param([string]$Evidence='artifacts/ef2b/replay')
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Evidence).Path
$all=Import-Csv "$root/results.csv"
if($all.Count -ne 25){throw 'Missing policy or scenario'}
foreach($tag in 'default0','default1','default2','pinned'){
    $cost=Import-Csv "$root/$tag/cost.csv"
    if($cost.Count -ne 25){throw "Incomplete $tag"}
    foreach($test in $all){
        $row=$cost|Where-Object {$_.mode -eq $test.mode -and $_.scene -eq $test.scene}
        foreach($key in 'sweeps','events','tests','hash'){
            if($test.$key -ne $row.$key){throw "$tag $($test.scene) $($test.mode) $key"}
        }
    }
}
# EF.2A is consulted only after the candidate processes have exited.
$past=Import-Csv "$PSScriptRoot/../../docs/evidence/ef.2a/outcomes.csv" | Where-Object scenario -eq main
foreach($mode in 'Exact','Reduced'){
    $code=if($mode -eq 'Exact'){'P1'}else{'Q2'}
    $ref=$past|Where-Object policy -eq $code
    $case=$all|Where-Object {$_.scene -eq 'original' -and $_.mode -eq $mode}
    foreach($field in 'events','sweeps','copyB'){
        if($ref.$field -ne $case.$field){throw "Mismatch with historical $mode $field"}
    }
}
$triggers=Import-Csv "$root/trace.csv" | Where-Object {[int]$_.triggerAt -gt 0}
foreach($t in $triggers){
    if($t.mode -ne 'Residual' -or [double]$t.peakResidual -le .01 -or
        [int]$t.triggerAt + [int]$t.exactSweeps -ne [int]$t.sweeps){throw 'Invalid residual fallback'}
}
if(!($triggers|Where-Object {$_.scene -eq 'impulse' -and [double]$_.impulse -ne 0})){throw 'Impulse not exercised'}
Write-Output 'Matched four timed processes to independent diagnostics, EF.2A work controls and residual transitions.'
