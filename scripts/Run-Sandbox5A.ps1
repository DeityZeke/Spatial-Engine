param([string]$Output='artifacts/replay-5a',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Memory','Bench','Screen','Replay','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase Verify -Godot $Godot -Output $out
    if($LASTEXITCODE){throw 'Release verification'}
}
function Invoke-HeatWorker([string]$Name){
    if(Test-Path "$out/$Name.json"){throw "Use a fresh directory for $Name"}
    dotnet $bin $out $Name | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Worker failed $Name"}
}
if($Phase -in 'Screen','All'){
    foreach($name in 'heatCheck','heatUniform','heatStress','heatAngles','heatShop','heatProfile'){Invoke-HeatWorker $name}
}
if($Phase -in 'Memory','All'){
    foreach($name in 'heatMemory1','heatMemory2'){Invoke-HeatWorker $name}
}
if($Phase -in 'Bench','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/timing-revision.txt"
    foreach($name in 'heatTime1','heatTime2','heatTime3'){Invoke-HeatWorker $name}
}
if($Phase -in 'Replay','Lab','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/host-revision.txt"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true -t:Rebuild --nologo > "$out/optimized.txt"
    if($LASTEXITCODE){throw 'Host build'}
}
if($Phase -in 'Replay','All'){
    if(Test-Path "$out/host1.json"){throw 'Use a fresh replay directory'}
foreach($i in 1..3){
    & $Godot --headless --path tools/Spatial.Viewer -- --thermal --advection "--heat-host=$out/host$i" *> "$out/host$i.log"
    if($LASTEXITCODE -or (Select-String -Path "$out/host$i.log" -Pattern "ERROR") -or !(Test-Path "$out/host$i.json")){Get-Content "$out/host$i.log" -Tail 10;throw "host$i"}
    Get-Content "$out/host$i.log" -Tail 2
}
}
if($Phase -in 'Lab','All'){
    if(Test-Path "$out/headless.json"){throw 'Use a fresh lab directory'}
foreach($mode in 'headless','rendered'){
    [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
    & $Godot --path tools/Spatial.Viewer @flags --quit-after 1200 -- --thermal --advection "--advection-check=$out" *> "$out/$mode.log"
    Get-Content "$out/$mode.log" -Tail 10
    if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "HEAT LAB PASS $mode")){throw $mode}
}
if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Mismatch'}
}
if($Phase -in 'Report','All'){
    dotnet $bin $out heatReport
    if($LASTEXITCODE){throw 'Heat report'}
}
