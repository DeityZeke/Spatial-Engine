param([Parameter(Mandatory=$true)][string]$Output)
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory -Force "$Output/verify").FullName
function Invoke-Check([string]$Log,[string[]]$Arguments){
    dotnet @Arguments *> "$dest/$Log"
    if($LASTEXITCODE){Get-Content "$dest/$Log" -Tail 12;throw $Log}
}
foreach($item in 'SpatialLab.slnx','scripts/Consolidation2A','scripts/Consolidation1G','scripts/Consolidation1B',
    'scripts/Consolidation2B','scripts/Consolidation2C','scripts/Consolidation2D','experiments/HeatRoom/Simulation',
    'examples/Spatial.Scaling.Sample','examples/Spatial.Draft.Sample','tests/Next.Tests','experiments/Spatial.Activity',
    'scripts/Consolidation2E/Batch','scripts/Consolidation2E/Cases','scripts/Consolidation2E/Room','scripts/Consolidation2E/Report'){
    Invoke-Check "$(Split-Path $item -Leaf).txt" @('build',$item,'-c','Release','--nologo')
}
Invoke-Check 'viewer.txt' @('build','tools/Spatial.Viewer','-c','Debug','-p:Optimize=true')
Invoke-Check 'tests.log' @('tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll')
foreach($id in 'proof','concurrent'){
    Invoke-Check "next-$id.log" @('tests/Next.Tests/bin/Release/net11.0/Next.Tests.dll',$id)
}
Invoke-Check 'Activity.log' @('run','-c','Release','--project','examples/Activity.Sample')
& "$PSScriptRoot/Public.ps1" -Output $Output
