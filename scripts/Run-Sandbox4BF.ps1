param([string]$Output='artifacts/replay-4bf',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','Screen','Replay','Report','All')] [string]$Phase='All')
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
    dotnet $bin $out filters > "$out/filters.log"
    if($LASTEXITCODE){throw 'Scalar differential tests'}
    Get-Content "$out/verify.txt","$out/filters.log"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Godot build'}
}
function Invoke-ScalingWorker($name){
    $free=[long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1024
    dotnet $bin $out $name $free | Tee-Object -FilePath "$out/$name.log"
    if($LASTEXITCODE){throw "Worker failed $name"}
}
if($Phase -in 'Screen','All'){
    foreach($suite in 'baseline','behavior','fmatrix','long'){Invoke-ScalingWorker $suite}
}
if($Phase -in 'Bench','All'){
    foreach($round in 1..3){
        if(Test-Path "$out/scalar$round.json"){throw 'Use a fresh output directory'}
        Invoke-ScalingWorker "scalar$round"
    }
}
if($Phase -in 'Replay','All'){
    dotnet $bin $out select
    if($LASTEXITCODE){throw 'Selection'}
    $selected=Get-Content -Raw "$out/selection.json" | ConvertFrom-Json
    foreach($round in 1..3){
        if(Test-Path "$out/original$round.json"){throw 'Use a fresh directory'}
        $name="scalar-$round-$($selected.filter)-$($selected.distance)"
        & $Godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- "--sandbox-wind-study=$name" "--sandbox-output=$out/original$round.json" *> "$out/original$round.log"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/original$round.log" -Pattern "WIND STUDY PASS $name")){
            Get-Content "$out/original$round.log" -Tail 14
            throw "Original sandbox replay $round"
        }
        Get-Content "$out/original$round.log" -Tail 1
    }
}
if($Phase -in 'Lab','All'){
    foreach($mode in 'headless','rendered'){
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 3000 -- --scaling --scalar "--scaling-check=$out" *> "$out/$mode.log"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "SCALING PASS $mode")){
            Get-Content "$out/$mode.log" -Tail 16
            throw "Failed $mode"
        }
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
    'PASS scaling laboratory'
}
if($Phase -in 'All','Report'){
    dotnet $bin $out freport
    if($LASTEXITCODE){throw 'Report'}
}
