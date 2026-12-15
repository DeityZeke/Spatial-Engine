param([string]$Output='artifacts/replay-4br',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Lab','Bench','All')] [string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Refinement.Sample/bin/Release/net11.0/Spatial.Refinement.Sample.dll'
if($Phase -in 'Verify','All'){
    git rev-parse HEAD | Set-Content -Encoding ascii "$out/revision.txt"
    dotnet --info > "$out/dotnet.txt"
    Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | ConvertTo-Json > "$out/cpu.json"
    dotnet build SpatialLab.slnx -c Release --nologo > "$out/build.txt"
    if($LASTEXITCODE){throw 'Solution'}
    dotnet $bin $out > "$out/structural.txt"
    if($LASTEXITCODE){throw 'Structural gates'}
    Get-Content "$out/structural.txt"
    dotnet build tools/Spatial.Viewer -c Debug -p:Optimize=true --nologo > "$out/viewer.txt"
    if($LASTEXITCODE){throw 'Godot build'}
}
if($Phase -in 'Bench','All'){
    foreach($round in 1..3){
        if(Test-Path "$out/round$round.json"){throw 'Use a fresh output directory'}
        dotnet $bin $out $round > "$out/round$round.log"
        if($LASTEXITCODE){throw "Failed timing $round"}
    }
    dotnet $bin $out diagnose
    if($LASTEXITCODE){throw 'Timing diagnostics'}
}
if($Phase -in 'Lab','All'){
    foreach($mode in 'headless','rendered'){
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 240 -- --refinement "--refinement-check=$out" *> "$out/$mode.log"
        if($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/$mode.log" -Pattern "REFINEMENT PASS $mode")){
            Get-Content "$out/$mode.log" -Tail 16
            throw "Failed $mode"
        }
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Replay mismatch'}
    'PASS refinement laboratory'
}
