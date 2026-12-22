param([string]$Root='artifacts/b4c',[switch]$Screen)
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$base="$dest/post/tree"
$old="$base/scripts/Architecture1D3B4B"
$env:DOTNET_GCHeapHardLimit='100000000'
if($Screen){
    $dir=(New-Item -ItemType Directory -Force "$dest/study").FullName
    Copy-Item "$base/global.json","$base/Directory.Build.props","$base/src/Spatial.Core.Next/Contracts.cs","$base/scripts/Architecture1D3B4A/Layouts.cs","$old/Scene.cs","$PSScriptRoot/Screen.cs","$PSScriptRoot/Pages.cs" $dir
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>'|Set-Content "$dir/Study.csproj"
    dotnet run -c Release --project $dir -- "$dest/screen.csv"
    if($LASTEXITCODE){throw 'screen'}
    return
}
# The predecessor generator uses git archive in its own checkout. Require its pinned code, including the input hashes.
git diff --exit-code 8d61ad7 -- scripts/Architecture1D3B4A scripts/Architecture1D3B4B
if($LASTEXITCODE){throw 'generator changed'}
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Architecture1D3B4B/Prepare.ps1 -Root "$dest/priorBuild" > "$dest/build.log"
if($LASTEXITCODE){throw '4B rebuild'}
$manifest=git show 8d61ad7:docs/evidence/architecture.1d.3b.4b/freeze.txt
if($LASTEXITCODE -or !$manifest){throw 'manifest'}
foreach($line in $manifest){
    if($line -match '^(Next|S64Six)/' -and $line -notin (Get-Content "$dest/priorBuild/canonical/hashes.txt")){throw $line}
}
