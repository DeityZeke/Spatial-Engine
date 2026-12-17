param([string]$Output='artifacts/replay-5b',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','Screen','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase Verify -Godot $Godot -Output $out
    if($LASTEXITCODE){throw 'Release verification'}
}
function Invoke-OpeningWorker([string]$Name){
    if(Test-Path "$out/$Name.json"){throw "Use a fresh output directory for $Name"}
    dotnet $bin $out $Name | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Worker failed $Name"}
}
if($Phase -in 'Screen','All'){
    # Replay only the corrected controls. The original aborted attempts remain archived.
    if(Test-Path "$out/portChecks.json"){throw 'Use a fresh screen directory'}
    Invoke-OpeningWorker portAccuracy
    Invoke-OpeningWorker portFinal
}
if($Phase -in 'Bench','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/timing-revision.txt"
    foreach($name in 'portTime1','portTime2','portTime3'){Invoke-OpeningWorker $name}
}
if($Phase -in 'Lab','All'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true -t:Rebuild --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Godot build'}
foreach($mode in 'headless','rendered'){
    if(Test-Path "$out/$mode.json"){throw "Use fresh lab output"}
    [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
    & $Godot --path tools/Spatial.Viewer @flags --quit-after 1200 -- --thermal --advection --opening "--opening-check=$out" *> "$out/$mode.log"
    $exitCode=$LASTEXITCODE
    "Process exit $exitCode" >> "$out/$mode.log"
    $log=Get-Content "$out/$mode.log" -Raw
    if($exitCode -or $log -notmatch "OPENING PASS $mode" -or $log -notmatch 'OPENING EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    Write-Output $log
}
if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
}
if($Phase -in 'Report','All'){
    dotnet $bin $out portReport
    if($LASTEXITCODE){throw '5B report'}
}
