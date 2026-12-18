param([string]$Source='docs/evidence/consolidation.2e',[string]$Dest='artifacts/report2e')
$ErrorActionPreference='Stop'
dotnet run -c Release --project "$PSScriptRoot/Report" -- $Source $Dest "$PSScriptRoot/Dashboard.html"
if($LASTEXITCODE){throw 'Report failed'}
