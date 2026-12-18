param([string]$Evidence='artifacts/ef2c/replay')
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Evidence).Path
$all=Import-Csv "$root/quality.csv"
$past=Import-Csv "$PSScriptRoot/../../docs/evidence/ef.2b/results.csv"
if($all.Count -ne 30){throw 'Incomplete diagnostics'}
foreach($scene in 'original','impulse','grid2','grid4','grid8'){
    $rows=$all|Where-Object scene -eq $scene
    $previous=$rows|Where-Object mode -eq Previous
    $fast=$rows|Where-Object mode -eq Fast
    if($rows.Count -ne 6 -or $previous.hash -ne $fast.hash -or $previous.iterations -ne $fast.iterations){throw "$scene control"}
    if($scene -in 'original','impulse'){
        $old=$past|Where-Object {$_.scene -eq $scene -and $_.mode -eq 'Exact'}
        if($old.hash -ne $previous.hash -or $old.sweeps -ne $previous.iterations){throw "$scene EF.2B mismatch"}
    }
    foreach($mode in 'Previous','Zero','Fast','Check4','Tuned','PCG'){
        $r=@($rows|Where-Object mode -eq $mode)
        if($r.Count -ne 1){throw "$scene missing $mode"}
        $r=$r[0]
        if($r.pass -ne 'True' -or [double]$r.div -gt 1e-5 -or [double]$r.gap -ge 1e-11 -or
            [double]$r.net -gt 1e-6 -or [double]$r.maxK -gt 1e-4 -or [double]$r.maxMass -gt 1e-4 -or
            [double]$r.maxRate -gt 1e-5 -or [int]$r.delay -gt 1 -or [int]$r.peak -gt 1200){throw "$scene $mode numerical"}
        $expect=switch($mode){
            'Check4' {[int]$r.iterations/4}
            'PCG' {[int]$r.iterations+[int]$r.steps}
            default {[int]$r.iterations}
        }
        if([int]$r.tests -ne $expect){throw "$scene $mode tests"}
    }
}
foreach($tag in 'default0','default1','default2','pinned'){
    $cost=Import-Csv "$root/$tag/cost.csv"
    if($cost.Count -ne 30){throw "Missing $tag costs"}
    foreach($test in $all){
        $row=@($cost|Where-Object {$_.mode -eq $test.mode -and $_.scene -eq $test.scene})
        if($row.Count -ne 1){throw "Duplicate or missing $tag timing"}
        $row=$row[0]
        foreach($key in 'iterations','tests','hash'){
            if($test.$key -ne $row.$key){throw "$tag $($test.scene) $($test.mode) $key"}
        }
        if([double]$row.pressureMs -gt [double]$row.ms -or [double]$row.pressureMs -le 0 -or
            [int]$row.createB -ge 64MB){throw "$tag timing or memory"}
    }
}
$trace=Import-Csv "$root/trace.csv" | Group-Object scene,mode
if($trace.Count -ne 30){throw 'Trace coverage'}
foreach($series in $trace){
    $first=$series.Group[0]
    $row=$all|Where-Object {$_.scene -eq $first.scene -and $_.mode -eq $first.mode}
    if($series.Count -ne [int]$row.steps -or ($series.Group|Measure-Object iterations -Sum).Sum -ne [int]$row.iterations){
        throw "Trace mismatch $($series.Name)"
    }
}
Write-Output '30 numerical cases passed, four workers match independent diagnostics and two archived EF.2B controls.'
