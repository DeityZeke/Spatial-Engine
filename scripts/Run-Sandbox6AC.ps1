param([string]$Output='artifacts/replay-6ac',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Bench','Lab','Report','All')][string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Smoke.Sample/bin/Release/net11.0/Spatial.Smoke.Sample.dll'
function Invoke-LayerWorker([string]$Name) {
    if((Test-Path "$out/$Name.json") -or (Test-Path "$out/$Name.log")){throw "Use a fresh output directory for $Name"}
    dotnet $bin $out $Name | Tee-Object -FilePath "$out/$Name.log"
    if($LASTEXITCODE){throw "Failed $Name"}
}
if($Phase -in 'All','Verify'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6A.ps1 -Phase Verify -Output $out -Godot $Godot
    if($LASTEXITCODE){throw 'Historical build or tests failed'}
    $reg=(New-Item -ItemType Directory -Force "$out/history").FullName
    foreach($name in 'checks','symmetry','consumer','room'){
        dotnet $bin $reg $name | Tee-Object -FilePath "$out/history.log" -Append
        if($LASTEXITCODE){throw $name}
    }
    $expected=(Get-Content -Raw docs/evidence/sandbox.6a/room.json|ConvertFrom-Json).data.rows
    $actual=(Get-Content -Raw "$reg/room.json"|ConvertFrom-Json).data.rows
    if($actual.Count -ne $expected.Count){throw '6A rows'}
    for($i=0;$i -lt $actual.Count;$i++){
        foreach($row in $actual[$i],$expected[$i]){$row.PSObject.Properties.Remove('ticks')}
        if(($actual[$i]|ConvertTo-Json -Depth 6 -Compress) -cne ($expected[$i]|ConvertTo-Json -Depth 6 -Compress)){throw "6A row $i"}
    }
    "6A room matched $($actual.Count) rows excluding phase timers" | Tee-Object -FilePath "$out/history.log" -Append
    $scale='examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll'
    foreach($name in 'geometryD','heatCheck','portChecks','roomChecks','roomFaces','roomSlab','localExact','transferChecks','transferReader'){
        $available=[long](Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory * 1024
        dotnet $scale $reg $name $available | Tee-Object -FilePath "$out/history.log" -Append
        if($LASTEXITCODE){throw $name}
    }
}
if($Phase -in 'All','Bench'){
    if(Test-Path "$out/controls.tmp"){throw 'Use fresh scratch storage'}
    foreach($name in 'controls','alternatives','shapes3','disturb','transitions','tail','owner1','owner2','cost1','cost2','cost3'){
        Invoke-LayerWorker $name
        if($name -eq 'alternatives'){Remove-Item -LiteralPath "$out/controls.tmp"}
    }
}
if($Phase -in 'All','Lab'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Lab build'}
    foreach($mode in 'headless','rendered'){
        if(Test-Path "$out/$mode.json"){throw 'Use fresh capture directory'}
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 4000 -- --smoke "--layers-check=$out" *> "$out/$mode.log"
        $log=Get-Content "$out/$mode.log" -Raw
        if($LASTEXITCODE -or $log -notmatch "LAYERS PASS $mode" -or $log -notmatch 'SMOKE EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    }
    if((Get-FileHash "$out/headless.json").Hash -ne (Get-FileHash "$out/rendered.json").Hash){throw 'Lab mismatch'}
}
if($Phase -in 'All','Report'){
    dotnet $bin $out layerReport
    if($LASTEXITCODE){throw 'Report failure'}
}
