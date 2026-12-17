param([string]$Output='artifacts/replay-6d',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe',
    [ValidateSet('Verify','Bench','Lab','Report','All')][string]$Phase='All')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$bin='examples/Spatial.Draft.Sample/bin/Release/net11.0/Spatial.Draft.Sample.dll'
if($Phase -in 'Verify','All'){
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Run-Sandbox6C.ps1 -Phase Verify -Output $out -Godot $Godot
    if($LASTEXITCODE){throw 'Historical verification'}
    $history=(New-Item -ItemType Directory -Force "$out/draft").FullName
    foreach($name in 'controls','room','outdoor','roles'){
        dotnet $bin $history $name | Tee-Object -FilePath "$out/draft.log" -Append
        if($LASTEXITCODE){throw "Historical $name"}
        $old=(Get-Content "docs/evidence/sandbox.6c/$name.json" -Raw|ConvertFrom-Json).data
        $new=(Get-Content "$history/$name.json" -Raw|ConvertFrom-Json).data
        if($name -in 'room','outdoor'){$old=$old.rows;$new=$new.rows}
        if(($old|ConvertTo-Json -Compress -Depth 20) -cne ($new|ConvertTo-Json -Compress -Depth 20)){throw "History $name mismatch"}
        "Matched 6C $name $($new.Count) rows" | Tee-Object -FilePath "$out/draft.log" -Append
    }
}
dotnet build examples/Spatial.Draft.Sample -c Release --nologo
if($LASTEXITCODE){throw 'Host build'}
if($Phase -in 'Verify','All'){
    dotnet build examples/Spatial.Fire.Sample -c Release --nologo
    if($LASTEXITCODE){throw 'Consumer build'}
    git rev-parse HEAD | Out-File "$out/consumer.rev" -Encoding ascii
    dotnet examples/Spatial.Fire.Sample/bin/Release/net11.0/Spatial.Fire.Sample.dll > "$out/consumer.log"
    if($LASTEXITCODE){throw 'Public references'}
}
if($Phase -in 'Bench','All'){
    # Replay corrected sources. The original aborted fireplace attempt stays archived.
    foreach($name in 'sensitivity','capture','temperatures','fireplace2','shear','price1','price2','price3','room1','room2','room3','memory1','memory2','riseProbe'){
        if(Test-Path "$out/$name.rev"){throw "Use fresh storage for $name"}
        git rev-parse HEAD | Out-File "$out/$name.rev" -Encoding ascii
        dotnet $bin $out $name *> "$out/$name.log"
        if($LASTEXITCODE){throw $name}
    }
}
if($Phase -in 'Lab','All'){
    dotnet build tools/Spatial.Viewer -p:Optimize=true --nologo
    if($LASTEXITCODE){throw 'Lab build'}
    $modes='headless','rendered'
    foreach($mode in $modes){
        if(Test-Path "$out/$mode.log"){throw 'Use fresh capture directory'}
        [string[]]$flags=if($mode -eq 'headless'){'--headless'}else{'--resolution','1440x930','--disable-vsync','--max-fps','60'}
        git rev-parse HEAD | Out-File "$out/$mode.rev" -Encoding ascii
        & $Godot --path tools/Spatial.Viewer @flags --quit-after 4000 -- --smoke --fire "--fire-check=$((Resolve-Path $out).Path)" *> "$out/$mode.log"
        $log=Get-Content "$out/$mode.log" -Raw
        if($LASTEXITCODE -or $log -notmatch "FIRE PASS $mode" -or $log -notmatch 'SMOKE EXIT' -or $log -match 'ERROR|Exception'){throw $log}
        "$mode passed"
    }
}
if($Phase -in 'Report','All'){
    dotnet $bin $out fireReport
    if($LASTEXITCODE){throw 'Report failure'}
    if((Get-ChildItem $out -File -Recurse|Measure-Object Length -Sum).Sum -gt 512MB){throw 'Evidence budget exceeded'}
}
