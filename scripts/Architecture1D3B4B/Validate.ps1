param([string]$Root='docs/evidence/architecture.1d.3b.4b')
$ErrorActionPreference='Stop'
$base=(Resolve-Path $Root).Path
$out=(New-Item -ItemType Directory -Force "artifacts/b4b-validation-$([guid]::NewGuid())").FullName
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$base/raw.zip",$out)
$plan=Get-Content "$base/check.plan"
if($plan.Count -ne 2050){throw 'plan'}
foreach($worker in 'a','b','c','pinned'){
    $rows=Import-Csv "$out/$worker.csv"
    $actual=foreach($r in $rows){
        if([long]$r.sum -ne [long]$r.calls*[long]$r.checksum -or [long]$r.calls -lt 1){throw 'checksum'}
        if($r.round -eq '-1'){if([double]$r.ms -lt 40){throw 'warmup'}}
        else{"$($r.case),$($r.round),$($r.pos),$($r.id)"}
    }
    if(Compare-Object $plan $actual -SyncWindow 0){throw $worker}
}
$proof=Get-Content "$out/verify.log"
if(@($proof|Where-Object {$_ -like 'PASS fault retry*'}).Count -ne 5){throw 'fault'}
$traces=$proof|Where-Object {$_ -like 'TRACE *'}|Group-Object
if($traces.Count -ne 3 -or ($traces|Where-Object {$_.Count -ne 9})){throw 'rays'}
New-Item -ItemType Directory "$out/capture"|Out-Null
$control=Import-Csv "$out/Next/edits.csv"
foreach($id in 'Next','Fast','Six','Index','S64','S64Six','S64Index','S256','S256Six'){
    Copy-Item "$out/$id" "$out/capture/$id" -Recurse
    $edits=Import-Csv "$out/$id/edits.csv"
    if(Compare-Object $control $edits -Property layout,step,n,roots,transitions,facesAtRisk,facesChanged,supports -SyncWindow 0){throw $id}
    $matches=Import-Csv "$out/$id/matched.csv"
    if($matches.Count -ne 180){throw $id}
    if($id -match 'Six|Index'){
        if($matches|Where-Object {$_.changed -eq '0' -and $_.rescanned -ne '0'}){throw $id}
    }
    if($id -in 'Next','Six','Index','S64Six','S64Index'){
        if(Import-Csv "$out/$id/pressure.csv"|Where-Object {$_.weakAlive -ne 'False' -or $_.emptySlots -ne '0'}){throw 'release'}
    }
}
dotnet run --file "$PSScriptRoot/Reduce.cs" -c Release -- "$out"
if($LASTEXITCODE){throw 'reduction'}
foreach($file in 'summary.csv','tails.csv'){
    if(Compare-Object (Get-Content "$out/$file") (Get-Content "$base/$file") -SyncWindow 0){throw $file}
}
"PASS $($control.Count) frames per build, 9 matched controls, 4 schedules, history release and reductions"
