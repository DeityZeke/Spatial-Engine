param([string]$Output='artifacts/replay-4bg1a',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Sampling','Bench','Screen','Replay','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox4BG0.ps1 -Phase Verify -Godot $Godot -Output $out
    if($LASTEXITCODE){throw 'Release verification'}
}
function Invoke-AuthorityWorker([string]$Name){
    $result=if($Name -eq 'fieldsA'){'behavior'}else{$Name}
    if(Test-Path "$out/$result.json"){throw "Use a fresh output directory for $Name"}
    $free=[long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1024
    dotnet $bin $out $Name $free | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Worker failed $Name"}
}
if($Phase -in 'Screen','All'){
    foreach($name in 'thresholdA','perturb','fieldsA','sheets'){Invoke-AuthorityWorker $name}
}
if($Phase -in 'Sampling','All'){
    foreach($name in 'access1','access2'){Invoke-AuthorityWorker $name}
}
if($Phase -in 'Bench','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/timing-revision.txt"
    foreach($name in 'authority1','authority2','authority3'){Invoke-AuthorityWorker $name}
}
if($Phase -in 'Replay','All'){
    if(Test-Path "$out/host1.json"){throw 'Use a fresh replay directory'}
    foreach($i in 1..3){
    & $Godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- "--sandbox-wind-study=authority$i" "--sandbox-output=$out/host$i.json" *> "$out/host$i.log"
    if($LASTEXITCODE -or !(Test-Path "$out/host$i.json")){Get-Content "$out/host$i.log" -Tail 10;throw "host$i"}}
}
if($Phase -in 'Lab','All'){
    if(Test-Path "$out/headless.json"){throw 'Use a fresh lab directory'}
    foreach($mode in 'headless','rendered'){
    [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
    & $Godot --path tools/Spatial.Viewer @flags --quit-after 1200 -- --wind-web --normalized --eligibility "--web-check=$out" *> "$out/$mode.log"
    if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "WEB PASS $mode")){Get-Content "$out/$mode.log" -Tail 14;throw $mode}
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Mismatch'}
}
if($Phase -in 'Report','All'){
    dotnet $bin $out reportA
    if($LASTEXITCODE){throw 'Authority report'}
}
