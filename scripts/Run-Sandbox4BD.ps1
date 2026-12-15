param([string]$Output='artifacts/replay-4bd',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','World','Diagnostics','Render','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Downstream.Sample/bin/Release/net11.0/Spatial.Downstream.Sample.dll'
function Invoke-LocalHost($Name,$Settings,$Options,$Pattern) {
    if(Test-Path "$out/$Name.json"){throw "Already recorded $Name"}
    & $Godot --path tools/Spatial.Viewer @Settings -- @Options *> "$out/$Name.log"
    if($LASTEXITCODE -or !(Select-String "$out/$Name.log" -Quiet -Pattern $Pattern)){
        Get-Content "$out/$Name.log" -Tail 8
        throw "Failed $Name"
    }
    Get-Content "$out/$Name.log" -Tail 1
}
function Invoke-WorldStudy($Name){
    Invoke-LocalHost $Name @('--headless','res://Sandbox.tscn') @("--sandbox-wind-study=$Name","--sandbox-output=$out/$Name.json") 'WIND STUDY PASS'
}
if($Phase -in 'Verify','All'){
    git rev-parse HEAD |Set-Content -Encoding ascii "$out/revision.txt"
    dotnet build SpatialLab.slnx -c Release --nologo > "$out/build.txt"
    if($LASTEXITCODE){throw 'Build'}
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Viewer'}
    dotnet $bin $out local > "$out/checks.txt"
    if($LASTEXITCODE){throw 'Local gates'}
    Invoke-WorldStudy local-check
}
if($Phase -in 'World','All'){
    foreach($name in 'matrix','round1','round2','round3'){Invoke-WorldStudy $name}
}
if($Phase -in 'Diagnostics','All'){
    dotnet $bin $out stalls > "$out/stalls.txt"
    if($LASTEXITCODE){throw 'Attribution'}
    $argsLocal=@('--continuity','--local-wind','--check-recovery',"--wind-output=$out")
    Invoke-LocalHost headless @('--headless','--quit-after','240') $argsLocal 'RECOVERY PASS'
    Invoke-LocalHost rendered @('--resolution','1440x930','--quit-after','240') $argsLocal 'RECOVERY PASS'
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
    $dir=(New-Item -ItemType Directory -Force "$out/batched").FullName
    & $Godot --path tools/Spatial.Viewer --resolution 1440x930 --quit-after 240 -- --continuity --check-recovery --batch-trails "--wind-output=$dir" *> "$dir/rendered.log"
    if($LASTEXITCODE -or (Get-FileHash "$dir/rendered.json").Hash -ne (Get-FileHash "docs/evidence/sandbox.4b/rendered.json").Hash){throw 'Batched replay changed'}
}
if($Phase -in 'Render','All'){
    foreach($name in 'capped','free','replay'){
        Invoke-LocalHost $name @('--resolution','1440x930','--disable-vsync','--max-fps',$(if($name -eq 'free'){'0'}else{'60'}),'--quit-after','2400') @('--continuity',"--isolate=$name","--wind-output=$out") 'ISOLATION PASS'
    }
    Invoke-LocalHost batched @('--resolution','1440x930','--disable-vsync','--max-fps','60','--quit-after','2400') @('--continuity','--batch-trails','--isolate=batched',"--wind-output=$out") 'ISOLATION PASS'
}
