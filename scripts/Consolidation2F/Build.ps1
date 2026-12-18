param([Parameter(Mandatory=$true)][ValidateSet('base','runtime','full')][string]$Lane,
    [Parameter(Mandatory=$true)][string]$Output,[string]$Revision='HEAD')
$ErrorActionPreference='Stop'
if($Lane -eq 'base'){$Revision='d7bc404f03fe2ab70ea648975b10c2de193648b5'}
$rev=git rev-parse $Revision
if($LASTEXITCODE){throw $Revision}
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$work=Join-Path $env:TEMP "SpatialF-$Lane-$([guid]::NewGuid().ToString('N').Substring(0,8))"
git clone -q --local --no-hardlinks --no-checkout . $work
if($LASTEXITCODE){throw 'clone'}
Write-Output $work
Push-Location $work
try{
    git checkout -q --detach $rev
    if($LASTEXITCODE -or (git status --porcelain)){throw 'checkout'}
    $env:NUGET_PACKAGES=Join-Path $work 'artifacts/packages'
    $target=if($Lane -eq 'runtime'){'eng/SpatialLab.Runtime.slnx'}else{'SpatialLab.slnx'}
    $timer=[Diagnostics.Stopwatch]::StartNew()
    dotnet build $target -c Release --nologo --disable-build-servers -m:1 "-p:PathMap=$work=/_/lab" -p:EnableSourceControlManagerQueries=false *> "$dest/$Lane-build.log"
    $elapsed=$timer.Elapsed.TotalSeconds
    if($LASTEXITCODE){Get-Content "$dest/$Lane-build.log" -Tail 10;throw $Lane}
    $audit=Join-Path $PSScriptRoot 'Public.cs'
    dotnet run --file $audit -- "$dest/$Lane-api.csv"
    if($LASTEXITCODE){throw 'surface'}
    [pscustomobject]@{revision=$rev;target=$target;elapsed=$elapsed;sdk=(dotnet --version);projects=([xml](Get-Content $target -Raw)).Solution.Project.Count}|ConvertTo-Json|Set-Content "$dest/$Lane.json"
}finally{Pop-Location}
