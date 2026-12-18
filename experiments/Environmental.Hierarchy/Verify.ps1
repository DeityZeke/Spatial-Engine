param([string]$Evidence='artifacts/ef2d/replay')
$ErrorActionPreference='Stop'
$root=(Resolve-Path $Evidence).Path
function Require-Row($rows,$scene,$mode){
    $found=@($rows|Where-Object {$_.scene -eq $scene -and $_.mode -eq $mode})
    if($found.Count -ne 1){throw "Missing or duplicate $scene $mode"}
    $found[0]
}
$quality=Import-Csv "$root/quality.csv"
$past=Import-Csv "$PSScriptRoot/../../docs/evidence/ef.2c/quality.csv"
$older=Import-Csv "$PSScriptRoot/../../docs/evidence/ef.2b/results.csv"
$reference=Import-Csv "$PSScriptRoot/../../docs/evidence/ef.2b/exchange.csv"
$expected=Require-Row $reference original Exact
$cost=@{}
foreach($tag in 'default0','default1','default2','pinned'){
    $cost[$tag]=Import-Csv "$root/$tag/cost.csv"
    if($cost[$tag].Count -ne 24){throw "$tag coverage"}
}
foreach($scene in 'original','impulse','grid2','grid4','grid8','reversal'){
    foreach($mode in 'Previous','Tuned','Warm','Cold'){
        $r=Require-Row $quality $scene $mode
        if($r.pass -ne 'True' -or [double]$r.div -gt 1e-5 -or [double]$r.gap -ge 1e-11 -or
            [double]$r.net -gt 1e-6 -or [double]$r.maxK -gt 1e-4 -or [double]$r.maxMass -gt 1e-4 -or
            [double]$r.maxRate -gt 1e-5 -or [int]$r.delay -gt 1){throw "$scene $mode quality"}
        foreach($tag in $cost.Keys){
            $row=Require-Row $cost[$tag] $scene $mode
            foreach($key in 'iterations','tests','hash'){
                if($r.$key -ne $row.$key){throw "$tag $scene $mode $key"}
            }
            if([double]$row.pressureMs -gt [double]$row.ms -or [double]$row.pressureMs -le 0 -or
                [int]$row.backing -ge 128MB){throw "$tag timing or memory"}
        }
        if($mode -in 'Previous','Tuned' -and $scene -ne 'reversal'){
            $old=Require-Row $past $scene $mode
            if($old.hash -ne $r.hash -or $old.iterations -ne $r.iterations){throw "EF.2C $scene $mode"}
        }
        if($mode -eq 'Previous' -and $scene -in 'original','impulse','reversal'){
            $old=Require-Row $older $scene Exact
            if($old.hash -ne $r.hash -or $old.sweeps -ne $r.iterations){throw "EF.2B $scene"}
        }
        if($scene -eq 'original' -and $mode -eq 'Previous'){
            $energy=[double]$expected.heatAB-[double]$expected.heatBA+[double]$expected.diffusion
            if($r.ab -ne $expected.ab -or $r.ba -ne $expected.ba -or [Math]::Abs([double]$r.energy-$energy) -gt 1e-9 -or
                [Math]::Abs([double]$r.mass-([double]$expected.massAB-[double]$expected.massBA)) -gt 1e-12 -or
                $r.arrivalB -ne '413' -or $r.lowerB -ne '764'){throw 'Historical exchange'}
        }
    }
}
$extra=Import-Csv "$root/open.csv"
if($extra.Count -ne 12){throw 'Shift coverage'}
foreach($v in $extra){
    $q=Require-Row $quality $v.scene $v.mode
    if($q.hash -ne $v.hash -or $q.iterations -ne $v.iterations){throw 'Shift control'}
}
$agreement=Import-Csv "$root/agreement.csv"
if($agreement.Count -ne 2){throw 'Missing interpolation checks'}
foreach($v in $agreement){
    if([double]$v.velocityError -gt 1e-5 -or [double]$v.pressureError -gt 1e-12){throw 'Observation error'}
}
$geometry=Import-Csv "$root/geometry.csv"
if(($geometry|Group-Object shape).Count -ne 8 -or !($geometry|Where-Object {$_.shape -eq 'Slit' -and $_.binaryArea -eq '0'})){throw 'Fixture coverage'}
foreach($g in $geometry){
    if($g.fineArea -ne $g.weightedArea -or $g.isolatedPeak -ne '0' -or [double]$g.faceDifference -gt 1e-5){throw 'Connectivity'}
}
foreach($dir in $root,"$root/pinned","$root/first","$root/second","$root/warmed"){
    $world=Import-Csv "$dir/world.csv"
    if($world.Count -ne 2 -or $world[0].exponent -eq $world[1].exponent){throw 'World coverage'}
    foreach($k in 'cells','steps','iterations','levelsB','modelB','hash','checksum'){
        if($world[0].$k -ne $world[1].$k){throw "Expanded world $k"}
    }
    $samples=Import-Csv "$dir/sampling.csv"
    if($samples.Count -ne 100){throw 'Observation coverage'}
    foreach($kind in 'Tuned','Warm','AHFF'){
        $checksums=$samples|Where-Object {$_.source -eq $kind -and $_.operation -in 'batch','prepared','discovered'}|Group-Object checksum
        if(@($checksums).Count -ne 1){throw "$kind path mismatch"}
    }
}
Write-Output '24 cases and four timed processes matched. Historical, geometry, sampling and world checks passed.'
