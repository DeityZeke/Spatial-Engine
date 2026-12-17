param([string]$Output='artifacts/replay-5d',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','Screen','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase Verify -Godot $Godot -Output $out
    if($LASTEXITCODE){throw 'Release verification'}
}
function Invoke-TransferWorker([string]$Name){
    if((Test-Path "$out/$Name.json") -or (Test-Path "$out/$Name.log")){throw "Use a fresh output directory for $Name"}
    dotnet $bin $out $Name | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Worker failed $Name"}
}
if($Phase -in 'Screen','All'){
    foreach($name in 'transferChecks','transferReader'){Invoke-TransferWorker $name}
}
if($Phase -in 'Bench','All'){
    foreach($name in 'transferAir1','transferAir2','transferShop','transferTime1','transferTime2','transferTime3','transferMemory1','transferMemory2'){
        Invoke-TransferWorker $name
    }
}
if($Phase -in 'Lab','All'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true -t:Rebuild --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Godot build'}
foreach($mode in 'headless','rendered'){
    if(Test-Path "$out/$mode.json"){throw "Use fresh lab output"}
    [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
    & $Godot --path tools/Spatial.Viewer @flags --quit-after 1200 -- --thermal --advection --opening --transport "--transport-check=$out" *> "$out/$mode.log"
    $exitCode=$LASTEXITCODE
    "Process exit $exitCode" >> "$out/$mode.log"
    $log=Get-Content "$out/$mode.log" -Raw
    if($exitCode -or $log -notmatch "TRANSPORT PASS $mode" -or $log -notmatch 'TRANSPORT EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    Write-Output $log
}
if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
}
if($Phase -in 'Report','All'){
    dotnet $bin $out transferReport
    if($LASTEXITCODE){throw '5D report'}
}
