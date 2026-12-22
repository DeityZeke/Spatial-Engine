param([string]$Root='artifacts/b4c',[string]$Output='docs/evidence/architecture.1d.3b.4c')
$ErrorActionPreference='Stop'
$base=(Resolve-Path $Root).Path
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$out=(New-Item -ItemType Directory "$base/proof-$([guid]::NewGuid())").FullName
foreach($name in 'summary.csv','host.txt','tails.csv','screen.csv','freeze.txt','check.plan','pilot.csv'){Copy-Item "$base/$name" $dest}
Copy-Item "$base/paired.csv","$base/check.csv","$base/workers.log","$base/audit/hashes.txt" $out
foreach($worker in 'a','b','c','pinned'){
    if((Get-FileHash "$base/$worker.plan").Hash -ne (Get-FileHash "$base/check.plan").Hash){throw 'order'}
    Copy-Item "$base/$worker.csv","$base/$worker.prime" $out
}
Copy-Item "$base/capture" $out -Recurse
Copy-Item "$base/prior" $out -Recurse
foreach($file in 'work.csv','layouts.csv'){
    if(Compare-Object (Get-Content "$base/prior/$file") (Get-Content "docs/evidence/architecture.1d.3b.1/$file") -SyncWindow 0){throw $file}
    "3B.1 $file PASS $((Get-FileHash "$base/prior/$file").Hash)"|Add-Content "$out/verification.txt" -Encoding ascii
}
foreach($f in 'post/times.txt','post/game.csv','post/Replay.log','post/Full.log','post/Ordinary.log','post/Dynamics.log','faults.log','spatial.log','numbers.log','verify.log','inspection.log'){
    $log=(Get-Content "$base/$f" -Raw).Replace($pwd.Path,'<repo>').Replace($env:TEMP,'<temp>').Replace($env:USERPROFILE,'<user>')
    $log|Set-Content "$out/$(Split-Path $f -Leaf)" -Encoding utf8
}
if(Test-Path "$base/first-inspection.log"){
    (Get-Content "$base/first-inspection.log" -Raw).Replace($pwd.Path,'<repo>').Replace($env:TEMP,'<temp>').Replace($env:USERPROFILE,'<user>') | Set-Content "$out/first-inspection.log" -Encoding utf8
    Copy-Item "$base/first-diagnostics" $out -Recurse
}
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::Open("$dest/raw.zip",[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($p in Get-ChildItem $out -Recurse -File){
        $entry=$p.FullName.Substring($out.Length+1).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$p.FullName,$entry)
    }
}finally{$zip.Dispose()}
if((Get-Item "$dest/raw.zip").Length -gt 95MB){throw 'evidence cap'}
