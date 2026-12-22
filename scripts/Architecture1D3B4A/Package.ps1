param([string]$Root='artifacts/b4a',[string]$Capture='capture',[string]$Output='docs/evidence/architecture.1d.3b.4a')
Set-Location "$PSScriptRoot/../.."
$ErrorActionPreference='Stop'
$base=(Resolve-Path $Root).Path
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$out=(New-Item -ItemType Directory "$base/proof-$([guid]::NewGuid())").FullName
Copy-Item "$base/data/summary.csv","$base/data/host.txt" $dest
Copy-Item "$base/data/a.plan","$base/data/*.log","$base/data/workers.csv","$base/$Capture/phases.csv","$base/$Capture/reorganization.csv" $out
foreach($w in 'a','b','c','pinned'){
    Copy-Item "$base/data/$w.csv" $out
    if((Get-FileHash "$base/data/$w.plan").Hash -ne (Get-FileHash "$base/data/a.plan").Hash){throw 'different schedules'}
}
foreach($id in 'Next','S64','S256'){
    Copy-Item "$base/$Capture/$id" $out -Recurse
    $binary=Get-Item "$base/final/$id/tree/src/Spatial.Core.Next/bin/Release/net11.0/Spatial.Core.Next.dll"
    "$id $($binary.Length) $((Get-FileHash $binary.FullName).Hash)"|Add-Content "$out/libraries.txt" -Encoding ascii
}
$details=foreach($id in 'Next','S64','S256'){
    Import-Csv "$out/$id/tails.csv"|Group-Object shape|ForEach-Object {
        $group=$_.Group
        foreach($field in 'stage','publish','acquire','first','repeat','bytes'){
            $a=@($group|ForEach-Object {[double]$_.$field}|Sort-Object)
            if($a.Length -ne 4096){throw 'missing tail rows'}
            [pscustomobject]@{id=$id;shape=$group[0].shape;metric=$field;median=$a[2047];p95=$a[3891];p99=$a[4055];worst=$a[4095];g0=($group|Measure-Object g0 -Sum).Sum;g1=($group|Measure-Object g1 -Sum).Sum;g2=($group|Measure-Object g2 -Sum).Sum}
        }
    }
}
$details|Export-Csv "$dest/tails.csv" -NoTypeInformation
foreach($file in 'work.csv','layouts.csv'){
    if(Compare-Object (Get-Content "$base/prior/$file") (Get-Content "docs/evidence/architecture.1d.3b.1/$file") -SyncWindow 0){throw $file}
    "3B.1 $file PASS $((Get-FileHash "$base/prior/$file").Hash)"|Add-Content "$out/verification.txt" -Encoding ascii
}
foreach($inputFile in 'post/times.txt','post/game.csv','post/Replay.log','post/Full.log','post/Ordinary.log','post/Dynamics.log','faults.log','spatial.log','numbers.log'){
    $log=(Get-Content "$base/$inputFile" -Raw).Replace($pwd.Path,'<repo>').Replace($env:TEMP,'<temp>').Replace($env:USERPROFILE,'<user>')
    $log|Set-Content "$out/$(Split-Path $inputFile -Leaf)" -Encoding utf8
}
Add-Type -AssemblyName System.IO.Compression,System.IO.Compression.FileSystem
$zip=[IO.Compression.ZipFile]::Open("$dest/raw.zip",[IO.Compression.ZipArchiveMode]::Create)
try{
    foreach($p in Get-ChildItem $out -Recurse -File){
        $entry=$p.FullName.Substring($out.Length+1).Replace('\','/')
        [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$p.FullName,$entry)
    }
}finally{$zip.Dispose()}
