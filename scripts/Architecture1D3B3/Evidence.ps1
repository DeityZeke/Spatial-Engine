param([string]$Root='artifacts/b3',[string]$Output='docs/evidence/architecture.1d.3b.3')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dest=(New-Item -ItemType Directory $Output -Force).FullName
$base=(Resolve-Path $Root).Path
$folder=(New-Item -ItemType Directory "$base/evidence-$([guid]::NewGuid())").FullName
function Publish-Log($source,$target){
    $content=Get-Content -LiteralPath "$base/$source" -Raw
    if(!$content){throw $source}
    $content=$content.Replace($PWD.Path,'<checkout>').Replace($env:TEMP,'<temp>').Replace($env:USERPROFILE,'<profile>')
    $content.TrimEnd()|Set-Content "$folder/$target" -Encoding utf8
}
foreach($lane in 'pre','post'){
    $dir=(New-Item -ItemType Directory "$folder/$lane").FullName
    foreach($file in 'counts.csv','closure.csv','projects.json','edges.json','workspace.json'){
        Copy-Item "$base/$lane/inventory/$file" $dir
    }
    foreach($file in 'rev.txt','game.csv','times.txt','spatial/selection.csv'){
        Copy-Item "$base/$lane/$file" $dir
    }
    foreach($gate in 'Ordinary','Full','Dynamics','Replay','numbers','spatial','census'){
        Publish-Log "$lane/$gate.log" "$lane/$gate.log"
    }
    $history=if($lane -eq 'pre'){'history'}else{'historyPost'}
    foreach($file in 'sections.csv','islands.csv'){Copy-Item "$base/$history/verified/$file" $dir}
    if(!(Select-String -Quiet "^PASS islands 80" "$base/$history.log")){throw $history}
    Publish-Log "$history.log" "$lane/history.log"
}
foreach($file in 'Current','Research'){Publish-Log "post/$file.log" "post/$file.log"}
foreach($file in 'recoveryB.log','recoveryC.log','final-dev-verify.log','faults-final.log','compare.txt'){Publish-Log $file $file}
foreach($file in 'inputs.jsonl','references.txt','clients.txt'){
    if((Get-FileHash "$base/pre/spatial/$file").Hash -ne (Get-FileHash "$base/post/spatial/$file").Hash){throw $file}
    Copy-Item "$base/post/spatial/$file" $folder
}
foreach($file in 'builds.csv','plan.txt','identity.txt','warm.csv','host.txt'){Copy-Item "$base/builds/$file" $dest}
Get-Content "$base/builds/host.txt"|ForEach-Object {$_.TrimEnd()}|Set-Content "$dest/host.txt" -Encoding ascii
Copy-Item "$base/storage.csv" $dest
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($folder,"$dest/checks.zip")
