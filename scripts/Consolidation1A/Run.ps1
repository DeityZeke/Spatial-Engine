# Run in a separate checkout at the audit commit, from the repository root.
param([string]$Output='artifacts/audit1a/replay')
$baseline='2f6fc2d0e301d2c1921acf84c81de940ab390b9a'
$ErrorActionPreference='Stop'
foreach($project in 'SpatialLab.slnx','examples/Spatial.Fire.Sample','tools/Spatial.Viewer'){
    $config=if($project -eq 'tools/Spatial.Viewer'){'Debug'}else{'Release'}
    dotnet build $project -c $config --nologo |Select-Object -Last 6
    if($LASTEXITCODE){throw $project}
}
dotnet tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll |Select-Object -Last 4
if($LASTEXITCODE){throw 'Tests'}
$dest=(New-Item -ItemType Directory -Force -Path $Output).FullName
if(Get-ChildItem -LiteralPath $dest){throw 'Select a fresh output directory'}
git diff --exit-code $baseline -- src fixtures examples tools tests benchmarks Directory.Build.props SpatialLab.slnx
if($LASTEXITCODE){throw 'Baseline has changed'}
$tree=Join-Path (Resolve-Path artifacts) 'audit1a-tree.txt'
git -c core.quotepath=false ls-tree -rl $baseline | Set-Content $tree -Encoding UTF8
dotnet build "$PSScriptRoot/Inventory" -c Release --nologo
if($LASTEXITCODE){throw 'Inventory build'}
dotnet "$PSScriptRoot/Inventory/bin/Release/net11.0/Inventory.dll" $tree $dest
if($LASTEXITCODE){throw 'Inventory'}
& "$PSScriptRoot/Archive.ps1" -Output $dest
& "$PSScriptRoot/Clients.ps1" -Output $dest
