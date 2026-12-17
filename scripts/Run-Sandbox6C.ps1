param([string]$Output='artifacts/replay-6c',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Bench','Lab','Report','All')][string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Draft.Sample/bin/Release/net11.0/Spatial.Draft.Sample.dll'
if($Phase -in 'All','Verify'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6B.ps1 -Phase Verify -Output $out -Godot $Godot
    if($LASTEXITCODE){throw 'Historical verification failed'}
    $old='examples/Spatial.Smoke.Sample/bin/Release/net11.0/Spatial.Smoke.Sample.dll'
    $history=(New-Item -ItemType Directory -Force "$out/legacy").FullName
    foreach($name in 'starts','deep','ports','ventChecks','supply'){
        dotnet $old $history $name | Tee-Object -FilePath "$out/legacy.log" -Append
        if($LASTEXITCODE){throw "Historical $name"}
    }
    foreach($file in Get-ChildItem "$history/C*-*.br"){
        if((Get-FileHash $file.FullName).Hash -ne (Get-FileHash "docs/evidence/sandbox.6b/$($file.Name)").Hash){
            throw "Legacy start $file"
        }
    }
    foreach($name in 'deep','ports','supply'){
        $expected=(Get-Content -Raw "docs/evidence/sandbox.6b/$name.json"|ConvertFrom-Json).data.rows
        $actual=(Get-Content -Raw "$history/$name.json"|ConvertFrom-Json).data.rows
        if($actual.Count -ne $expected.Count){throw "History count $name"}
        for($i=0;$i -lt $expected.Count;$i++){
            foreach($row in $actual[$i],$expected[$i]){
                $row.PSObject.Properties.Remove('advance')
                $row.PSObject.Properties.Remove('worst')
            }
            if(($expected[$i]|ConvertTo-Json -Depth 10 -Compress) -cne ($actual[$i]|ConvertTo-Json -Depth 10 -Compress)){throw "$name mismatch $i"}
        }
        "Matched $name $($actual.Count) rows excluding timers" | Tee-Object -FilePath "$out/legacy.log" -Append
    }
}
if($Phase -in 'All','Bench'){
    foreach($name in 'controls','room','outdoor','meter','host1','host2','host3','cost1','cost2','cost3','live1','live2','roles'){
        if((Test-Path "$out/$name.json") -or (Test-Path "$out/$name.log")){throw "Use fresh storage for $name"}
        git rev-parse HEAD | Out-File "$out/$name.rev" -Encoding ascii
        dotnet $bin $out $name | Tee-Object -FilePath "$out/$name.log"
        if($LASTEXITCODE){throw $name}
    }
}
if($Phase -in 'All','Lab'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true --nologo > "$out/lab-build.txt"
    if($LASTEXITCODE){throw 'Viewer build'}
    foreach($mode in 'headless','rendered'){
        if(Test-Path "$out/$mode.log"){throw 'Use fresh capture directory'}
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 4000 -- --smoke --draft "--draft-check=$out" *> "$out/$mode.log"
        $log=Get-Content "$out/$mode.log" -Raw
        if($LASTEXITCODE -or $log -notmatch "DRAFT PASS $mode" -or $log -notmatch 'SMOKE EXIT' -or $log -match 'ERROR|Exception'){throw $log}
    }
}
if($Phase -in 'All','Report'){
    dotnet $bin $out report
    if($LASTEXITCODE){throw 'Report failure'}
    if((Get-ChildItem $out -File -Recurse|Measure-Object Length -Sum).Sum -gt 512MB){throw 'Evidence budget exceeded'}
}
