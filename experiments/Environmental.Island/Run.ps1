param([switch]$CheckReplay)
$ErrorActionPreference='Stop'
$dest=Join-Path $PSScriptRoot ('../../artifacts/ed0/'+(Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
$null=New-Item -ItemType Directory -Path $dest
$project=Join-Path $PSScriptRoot 'Island.csproj'
$dll=Join-Path $PSScriptRoot 'bin/Release/net11.0/Island.dll'
dotnet build $project -c Release
if($LASTEXITCODE){throw 'Build failed'}
function Invoke-IslandLane([string]$Lane,[string]$Extra){
    dotnet $dll $Lane $dest $Extra | Tee-Object -FilePath (Join-Path $dest "$Lane.log") -Append
    if($LASTEXITCODE){throw "Failure in $Lane"}
}
foreach($laneName in 'dry','water','readers','series'){Invoke-IslandLane $laneName}
foreach($worker in 1,2,3){Invoke-IslandLane 'cost' "$worker"}
$file=Join-Path $dest 'island.html'
Invoke-IslandLane 'pack' $file
if($CheckReplay){& (Join-Path $PSScriptRoot 'CheckReplay.ps1') -Replay $file}
Write-Output "Evidence in $dest"
