param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force "$Output/verify").FullName
$clients="artifacts/2Eclients-$([guid]::NewGuid().ToString('N'))"
& "$PSScriptRoot/../Consolidation2B/Clients.ps1" -Output $clients
foreach($file in Get-ChildItem $clients -File -Filter '*.log'){Copy-Item -LiteralPath $file.FullName -Destination $dest}
dotnet examples/Spatial.Draft.Sample/bin/Release/net11.0/Spatial.Draft.Sample.dll $dest controls *> "$dest/controls.log"
if($LASTEXITCODE){throw 'Smoke controls'}
dotnet examples/Spatial.Scaling.Sample/bin/Release/net11.0/Spatial.Scaling.Sample.dll $dest transferChecks *> "$dest/transferChecks.log"
if($LASTEXITCODE){throw 'Transfer checks'}
