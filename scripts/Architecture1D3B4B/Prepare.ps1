param([string]$Root='artifacts/b4b',[switch]$ScreenOnly)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dest=(New-Item -ItemType Directory -Force $Root).FullName
$base="$dest/base"
Add-Type -AssemblyName System.IO.Compression.FileSystem
if(!(Test-Path "$base/src")){
    git archive -o "$dest/base.zip" 061d091 -- src/Spatial.Core.Next src/Shared scripts/Architecture1D3B4A global.json Directory.Build.props tests/Next.Tests examples/Spatial.Voxel.Sample
    if($LASTEXITCODE){throw 'base'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$dest/base.zip",$base)
}
$prior="$base/scripts/Architecture1D3B4A"
if($ScreenOnly){
    $stage=(New-Item -ItemType Directory -Force "$dest/study").FullName
    Copy-Item "$base/global.json","$base/Directory.Build.props","$base/src/Spatial.Core.Next/Contracts.cs","$prior/Layouts.cs","$PSScriptRoot/Scene.cs","$PSScriptRoot/Faces.cs","$PSScriptRoot/Screen.cs" $stage
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>'|Set-Content "$stage/Study.csproj"
    dotnet run -c Release --project $stage -- "$dest/screen.csv" "$dest/motion.csv"
    if($LASTEXITCODE){throw 'screen'}
    return
}
# Reuse the 4A transformation verbatim, with no 4A timing or separate branch.
if(!(Test-Path "$dest/priorBuild/Runner/bin/Release/net11.0/Runner.dll")){
    powershell -ExecutionPolicy Bypass -NoProfile -File scripts/Architecture1D3B4A/Build.ps1 -Root "$dest/priorBuild" -Final > "$dest/input.log"
    if($LASTEXITCODE){throw '4A build'}
}
foreach($line in Get-Content docs/evidence/architecture.1d.3b.4a/input.txt){
    if($line -notin (Get-Content "$dest/input.log")){throw $line}
}
& "$PSScriptRoot/Generate.ps1" $dest
