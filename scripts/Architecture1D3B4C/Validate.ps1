param([string]$Root='docs/evidence/architecture.1d.3b.4c')
$ErrorActionPreference='Stop'
$base=(Resolve-Path $Root).Path
$out=(New-Item -ItemType Directory -Force "artifacts/b4c-validation-$([guid]::NewGuid())").FullName
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$base/raw.zip",$out)
$plan=Get-Content "$base/check.plan"
if($plan.Count -ne 3042){throw 'plan'}
foreach($worker in 'a','b','c','pinned'){
    $rows=Import-Csv "$out/$worker.csv"
    $actual=foreach($r in $rows){
        if([long]$r.sum -ne [long]$r.calls*[long]$r.checksum -or [long]$r.calls -lt 1){throw 'checksum'}
        if([int]$r.round -lt 0){if([double]$r.ms -lt 80){throw 'warmup'}}
        else{"$($r.case),$($r.round),$($r.pos),$($r.id)"}
    }
    if(Compare-Object $plan $actual -SyncWindow 0){throw $worker}
    $primed=Get-Content "$out/$worker.prime"
    if($primed.Count -ne 35 -or ($primed|Where-Object {[double]($_.Split(',')[-1]) -lt 450})){throw 'priming'}
}
$proof=Get-Content "$out/verify.log"
if(@($proof|Where-Object {$_ -like 'PASS summary failure*'}).Count -ne 5){throw 'fault'}
$traces=$proof|Where-Object {$_ -like 'TRACE *'}|Group-Object
if($traces.Count -ne 3 -or ($traces|Where-Object {$_.Count -ne 7})){throw 'rays'}
$group=$proof|Where-Object {$_ -like 'GROUP *'}|Group-Object
if($group.Count -ne 8 -or @($proof|Where-Object {$_ -like 'GEOMETRY *'}).Count -ne 9){throw 'geometry'}
foreach($f in 'work.csv','layouts.csv'){
    if(Compare-Object (Get-Content "$out/prior/$f") (Get-Content "docs/evidence/architecture.1d.3b.1/$f") -SyncWindow 0){throw $f}
}
$control=Import-Csv "$out/capture/Next/rays.csv"
$fields='scene','length','budget','proof','stop','gap','hitX','enter','exit'
foreach($id in 'Next','S64Six','Set','Count','Key','Mask','Policy'){
    $folder="$out/capture/$id"
    foreach($set in (Import-Csv "$folder/rays.csv"|Group-Object policy)){
        if($set.Name -in 'Coarse','W64','Logical'){
            if(Compare-Object $control $set.Group -Property $fields -SyncWindow 0){throw "budget $id $($set.Name)"}
        }else{
            $unlimited=@($control|Where-Object {$_.budget -eq '9223372036854775807'})
            $test=@($set.Group|Where-Object {$_.budget -eq '9223372036854775807'})
            if(Compare-Object $unlimited $test -Property $fields -SyncWindow 0){throw "geometry $id $($set.Name)"}
        }
    }
    if($id -eq 'Policy'){continue}
    if(Import-Csv "$folder/life.csv"|Where-Object {$_.weakAlive -ne 'False'}){throw 'release'}
    if($id -ne 'Next'){
        $truth=Import-Csv "$out/capture/S64Six/life.csv"
        if(Compare-Object $truth (Import-Csv "$folder/life.csv") -Property shape,n,held,primary,primaryUnion,payload,coverage -SyncWindow 0){throw 'directory'}
    }
}
foreach($tool in 'Reduce','Events'){
    dotnet run --file "$PSScriptRoot/$tool.cs" -c Release -- "$out"
    if($LASTEXITCODE){throw $tool}
}
foreach($file in 'summary.csv','tails.csv'){
    if(Compare-Object (Get-Content "$out/$file") (Get-Content "$base/$file") -SyncWindow 0){throw $file}
}
"PASS schedules, warmups, work, retries, traces, historical controls, release and reductions"
