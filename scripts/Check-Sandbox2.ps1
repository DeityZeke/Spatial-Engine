param([string]$Output = 'artifacts/sandbox.2',
    [string]$Godot = 'D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe')
$ErrorActionPreference = 'Stop'
$out = (New-Item -ItemType Directory -Force $Output).FullName
foreach($config in 'Release','Debug'){
    dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c $config -p:Optimize=true --nologo *> "$out/viewer-$config.log"
    if($LASTEXITCODE){Get-Content "$out/viewer-$config.log" -Tail 15
    exit $LASTEXITCODE}
}
foreach($size in '64x32x64','48x32x48','128x64x128'){
    & $godot --headless --path tools/Spatial.Viewer res://Sandbox.tscn -- --verify-sandbox --verify-response "--sandbox-size=$size" "--sandbox-output=$out/headless-$size.json" *> "$out/headless-$size.log"
    if($LASTEXITCODE){Get-Content "$out/headless-$size.log" -Tail 15
    exit $LASTEXITCODE}
    Get-Content "$out/headless-$size.log" -Tail 3
}
& $godot --path tools/Spatial.Viewer --resolution 1440x930 -- --sandbox --verify-sandbox-rendered --verify-response "--sandbox-output=$out/rendered.json" "--sandbox-captures=$out/captures" *> "$out/rendered.log"
if($LASTEXITCODE){Get-Content "$out/rendered.log" -Tail 15
exit $LASTEXITCODE}
Get-Content "$out/rendered.log" -Tail 4

& $godot --path tools/Spatial.Viewer --resolution 1440x930 res://Sandbox.tscn -- --verify-sandbox-rendered --verify-response --sandbox-expanded "--sandbox-output=$out/expanded.json" "--sandbox-captures=$out/captures" *> "$out/expanded.log"
Get-Content "$out/expanded.log" -Tail 12; if($LASTEXITCODE){exit $LASTEXITCODE}
dotnet build SpatialLab.slnx -c Release --nologo *> "$out/build.log"
if ($LASTEXITCODE){Get-Content "$out/build.log" -Tail 20
exit $LASTEXITCODE}

$env:SANDBOX2_PROBES="$out/probes"
dotnet run --project tests/Spatial.Tests -c Release --no-build *> "$out/release-tests.txt"
if ($LASTEXITCODE){Get-Content "$out/release-tests.txt" -TotalCount 26
exit $LASTEXITCODE}
Get-Content "$out/release-tests.txt" -Tail 2

foreach($item in 'R18','R24','AHFF0','Response'){
    $options=@()
    if($item -eq 'AHFF0'){$options=@('-Guide','docs/AHFF-Active-QuickStart.md','-GuideChecks','6','-RequiredOutput','PASS independent active flow*')}
    $scriptName = $item
    if ($item -eq 'Response') {
        $scriptName = 'AHFF0'
        $options = @('-Guide','docs/Responsive-QuickStart.md','-GuideChecks','4')
    }
    powershell.exe -NoProfile -ExecutionPolicy Bypass -File "scripts/Check-$($scriptName)Integration.ps1" -Output "$out/$item" @options *> "$out/$item.log"
    if($LASTEXITCODE){Get-Content "$out/$item.log" -Tail 10
    exit $LASTEXITCODE}
    Write-Output "$item PASS"
}
& $godot --headless --path tools/Spatial.Viewer -- --verify *> "$out/lab.log"
if($LASTEXITCODE){exit $LASTEXITCODE}
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF3AViewer.ps1 -SkipCaptures *> "$out/active.log"
Get-Content "$out/lab.log","$out/active.log" -Tail 18
exit $LASTEXITCODE
