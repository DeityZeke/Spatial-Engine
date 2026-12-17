param([string]$Output='artifacts/replay-6a',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','Screen','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Smoke.Sample/bin/Release/net11.0/Spatial.Smoke.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase Verify -Godot $Godot -Output $out
    if($LASTEXITCODE){throw 'Release verification'}
    dotnet tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll > "$out/tests.txt"
    if($LASTEXITCODE){throw 'Release tests'}
}
function Invoke-SmokeWorker([string]$Name){
    if((Test-Path "$out/$Name.json") -or (Test-Path "$out/$Name.log")){throw "Use a fresh output directory for $Name"}
    dotnet $bin $out $Name | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Worker failed $Name"}
}
if($Phase -in 'Screen','All'){
    foreach($name in 'checks','symmetry','consumer'){Invoke-SmokeWorker $name}
}
if($Phase -in 'Bench','All'){
    foreach($name in 'plume','room','features','time1','time2','time3','scale1','scale2'){
        Invoke-SmokeWorker $name
    }
}
if($Phase -in 'Lab','All'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true -t:Rebuild --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Godot build'}
foreach($mode in 'headless','rendered'){
    if(Test-Path "$out/$mode.json"){throw "Use fresh lab output"}
    [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
    & $Godot --path tools/Spatial.Viewer @flags --quit-after 1200 -- --smoke "--smoke-check=$out" *> "$out/$mode.log"
    $exitCode=$LASTEXITCODE
    "Process exit $exitCode" >> "$out/$mode.log"
    $log=Get-Content "$out/$mode.log" -Raw
    if($exitCode -or $log -notmatch "SMOKE PASS $mode" -or $log -notmatch 'SMOKE EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    Write-Output $log
}
if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
}
if($Phase -in 'Report','All'){
    dotnet $bin $out report
    if($LASTEXITCODE){throw '6A report'}
}
