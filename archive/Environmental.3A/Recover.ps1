param([string]$Destination='artifacts/ed13b/baseline',[switch]$ExistingVerifiedBase)
$ErrorActionPreference='Stop'
$base="$PSScriptRoot/../Environmental"
if(!$ExistingVerifiedBase){
    # The historical script changes location and process-wide ED variables.
    powershell -NoProfile -ExecutionPolicy Bypass -File "$base/Recover.ps1" -Destination $Destination -Verify
    if($LASTEXITCODE){throw 'historical recovery'}
}
$root=(Resolve-Path -LiteralPath $Destination).Path
foreach($row in Import-Csv "$base/files.csv"){
    if((Get-FileHash -LiteralPath "$root/$($row.path)").Hash -ne $row.sha256){throw $row.path}
}
$generated="$root/experiments/Environmental.Transport/obj/Release/net11.0/Section.g.cs"
if((Get-FileHash $generated).Hash -ne (Get-Content "$base/manifest.json" -Raw|ConvertFrom-Json).generated){throw 'section'}
$zip="$PSScriptRoot/dynamics.zip"
if((Get-FileHash $zip).Hash -ne 'F24E8920EAE62DF769F403070A679E2A2AA1569B605BB1CEFB81F14B5D900735'){throw 'overlay'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory($zip,$root)
dotnet build "$root/experiments/Environmental.Dynamics.Check" -c Release "-p:HistoryRoot=$root/experiments"
if($LASTEXITCODE){throw '3A build'}
"PASS 3A executable baseline"
