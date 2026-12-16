param([string]$Output='artifacts/replay-4bg0',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Memory','Bench','Screen','Replay','Report','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
if($Phase -in 'Verify','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/revision.txt"
    dotnet --info > "$out/dotnet.txt"
    Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | ConvertTo-Json > "$out/cpu.json"
    dotnet build SpatialLab.slnx -c Release --nologo > "$out/build.txt"
    if($LASTEXITCODE){throw 'Solution'}
    dotnet $bin $out verify > "$out/verify.txt"
    if($LASTEXITCODE){throw 'Gates'}
    dotnet $bin $out check2 > "$out/f2.txt"
    if($LASTEXITCODE){throw "prior scalar suite"}
    dotnet $bin $out renewal2 >> "$out/f2.txt"
    if($LASTEXITCODE){throw "prior renewal suite"}
    Get-Content "$out/verify.txt"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Godot build'}
}
function Invoke-ScalingWorker($name){
    if(Test-Path "$out/$name.json"){throw 'Use a fresh output directory'}
    $free=[long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1024
    dotnet $bin $out $name $free | Tee-Object -FilePath "$out/$name.log"
    if($LASTEXITCODE){throw "Worker failed $name"}
}
if($Phase -in 'Screen','All'){
    foreach($worker in 'webcheck','webstream','webaudit'){Invoke-ScalingWorker $worker}
}
if($Phase -in 'Memory','All'){
    foreach($round in 1..3){Invoke-ScalingWorker "resident$round"}
}
if($Phase -in 'Bench','All'){
    foreach($round in 1..3){Invoke-ScalingWorker "webtime$round"}
}
if($Phase -in 'Replay','All'){
    & $Godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --sandbox-wind-study=web "--sandbox-output=$out/replay.json" *> "$out/replay.log"
    if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/replay.log" -Pattern 'WIND STUDY PASS web')){
        Get-Content "$out/replay.log" -Tail 16
        throw 'Wind web replay'
    }
}
if($Phase -in 'Lab','All'){
    foreach($mode in 'headless','rendered'){
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 3000 -- --wind-web "--web-check=$out" *> "$out/$mode.log"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "WEB PASS $mode")){
            Get-Content "$out/$mode.log" -Tail 16
            throw "Failed $mode"
        }
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
    'PASS web laboratory'
}
if($Phase -in 'All','Report'){
    dotnet $bin $out webreport
    if($LASTEXITCODE){throw 'Report'}
}
