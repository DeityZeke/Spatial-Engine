param([string]$Output='artifacts/replay-6b',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Bench','Lab','Report','All')][string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Smoke.Sample/bin/Release/net11.0/Spatial.Smoke.Sample.dll'
if($Phase -in 'All','Verify'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6AC.ps1 -Phase Verify -Output $out -Godot $Godot
    if($LASTEXITCODE){throw 'Historical verification failed'}
}
if($Phase -in 'All','Bench'){
    foreach($name in 'starts','deep','ports','ventChecks','supply','price1','price2','price3','live1','live2'){
        if((Test-Path "$out/$name.json") -or (Test-Path "$out/$name.log")){throw "Use fresh storage for $name"}
        dotnet $bin $out $name | Tee-Object -FilePath "$out/$name.log"
        if($LASTEXITCODE){throw $name}
        if($name -eq 'starts'){
            foreach($file in Get-ChildItem "$out/C*-*.br"){
                if((Get-FileHash $file.FullName).Hash -ne (Get-FileHash "docs/evidence/sandbox.6b/$($file.Name)").Hash){
                    throw "Embedded start disagrees with regeneration $file"
                }
            }
        }
    }
}
if($Phase -in 'All','Lab'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Viewer build'}
    foreach($mode in 'headless','rendered'){
        if(Test-Path "$out/$mode.log"){throw 'Use fresh capture directory'}
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 4000 -- --smoke --vents "--vent-check=$out" *> "$out/$mode.log"
        $log=Get-Content "$out/$mode.log" -Raw
        if($LASTEXITCODE -or $log -notmatch "VENT PASS $mode" -or $log -notmatch 'SMOKE EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    }
}
if($Phase -in 'All','Report'){
    dotnet $bin $out ventReport
    if($LASTEXITCODE){throw 'Report failure'}
    if((Get-ChildItem $out -File -Recurse|Measure-Object Length -Sum).Sum -gt 512MB){throw 'Evidence budget exceeded'}
}
