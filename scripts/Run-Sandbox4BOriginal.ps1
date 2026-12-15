param([string]$Output='artifacts/4b-original',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [switch]$VerifyOnly)
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$modes=if($VerifyOnly){'check'}else{'check','forward','reverse','trace'}
foreach($mode in $modes){
    if(Test-Path "$out/$mode.json"){throw "Choose a fresh output directory, $mode exists."}
}
dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo
if($LASTEXITCODE){throw 'Viewer build'}
git rev-parse HEAD | Set-Content -Encoding ascii "$out/revision.txt"
foreach($mode in $modes){
    $log = & $Godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- "--sandbox-wind-study=$mode" "--sandbox-output=$out/$mode.json" 2>&1
    $log | Set-Content -Encoding utf8 "$out/$mode.log"
    $log
    if($LASTEXITCODE -or !($log -match "WIND STUDY PASS $mode")){throw "Failed $mode"}
}
if(!$VerifyOnly){ & "$PSScriptRoot/Report-Sandbox4BOriginal.ps1" -Directory $out }
