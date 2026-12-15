param([string]$Output='artifacts/sandbox.3a',
    [string]$Godot='D:/Program Files/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe')
$ErrorActionPreference='Stop'
$out=(New-Item -ItemType Directory -Force $Output).FullName
$dir=(New-Item -ItemType Directory -Force "$out/independent").FullName
$sample='examples/Spatial.Thermal.Sample'
$guide=Get-Content docs/Thermal-QuickStart.md -Raw -Encoding utf8
$code=[regex]::Match($guide,'(?s)```csharp\r?\n(.*?)\r?\n```').Groups[1].Value
if ($code.Replace("`r","") -cne (Get-Content "$sample/Program.cs" -Raw).Replace("`r","").TrimEnd()) { throw 'Listing mismatch' }
[IO.File]::WriteAllText("$dir/Program.cs",$code)
Copy-Item "$sample/Spatial.Thermal.Sample.csproj" "$dir/ThermalExample.csproj" -Force
$project=@(dotnet run --project $sample -c Release)
if ($LASTEXITCODE -or $project[-1] -notlike 'PASS independent thermal*') { throw 'Project check' }
$lib=(Resolve-Path src/Spatial.Thermal/bin/Release/net11.0).Path
dotnet build "$dir/ThermalExample.csproj" -c Release --nologo "-p:ThermalBinaryDirectory=$lib" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable -p:Nullable=enable
if ($LASTEXITCODE) { throw 'Independent build' }
$assembly="$dir/bin/Release/net11.0/ThermalExample"
$binary=@(dotnet "$assembly.dll")
if ($LASTEXITCODE -or $binary[-1] -cne $project[-1]) { throw 'Independent binary mismatch' }
$deps=(Get-Content "$assembly.deps.json" -Raw | ConvertFrom-Json).libraries.PSObject.Properties.Name
if ($deps.Count -ne 3 -or ($deps -notmatch '^(ThermalExample|Spatial.Core|Spatial.Thermal)/')) { throw 'Unexpected dependency' }
[IO.File]::WriteAllText("$out/independent-thermal.json",([ordered]@{Source=$project; Binary=$binary; Dependencies=$deps}|ConvertTo-Json))
$binary
dotnet build tools/Spatial.Viewer/Spatial.Viewer.csproj -c Debug -p:Optimize=true --nologo
if ($LASTEXITCODE) { throw 'Managed viewer' }
foreach ($mode in 'headless','rendered') {
    $options=@('--resolution','1440x930')
    if ($mode -eq 'headless') { $options=@('--headless') }
    & $Godot --path tools/Spatial.Viewer @options --quit-after 300 -- --verify-thermal "--thermal-output=$out/thermal" *> "$out/thermal-$mode.log"
    if ($LASTEXITCODE -or !(Select-String -Quiet -Path "$out/thermal-$mode.log" -Pattern 'THERMAL PASS')) { throw "Viewer $mode" }
    Get-Content "$out/thermal-$mode.log" -Tail 3
}
if ((Get-FileHash "$out/thermal/rendered.json").Hash -ne (Get-FileHash "$out/thermal/headless.json").Hash) { throw 'Thermal replay mismatch' }
