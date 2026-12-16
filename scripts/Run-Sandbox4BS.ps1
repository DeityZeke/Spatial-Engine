param([string]$Output='artifacts/replay-4bs',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','Screen','Report','All')] [string]$Phase='All')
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
    Get-Content "$out/verify.txt"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Godot build'}
}
function Invoke-ScalingWorker($name){
    $free=[long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1024
    dotnet $bin $out $name $free | Tee-Object -FilePath "$out/$name.log"
    if($LASTEXITCODE){throw "Worker failed $name"}
}
if($Phase -in 'Bench','All'){
    foreach($round in 1..3){
        if(Test-Path "$out/round$round.json"){throw 'Use a fresh output directory'}
        Invoke-ScalingWorker $round
    }
}
if($Phase -in 'Screen','All'){
    foreach($suite in 'fidelity','obstacles','forest','worlds','depth'){Invoke-ScalingWorker $suite}
}
if($Phase -in 'Lab','All'){
    foreach($mode in 'headless','rendered'){
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 1500 -- --scaling "--scaling-check=$out" *> "$out/$mode.log"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "SCALING PASS $mode")){
            Get-Content "$out/$mode.log" -Tail 16
            throw "Failed $mode"
        }
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
    'PASS scaling laboratory'
}
if($Phase -in 'All','Report'){
    dotnet $bin $out report
    if($LASTEXITCODE){throw 'Report'}
}
