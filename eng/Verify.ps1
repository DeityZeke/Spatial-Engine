param([switch]$Full,[string]$Output='artifacts/ordinary')
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try{
    $dest=(New-Item -ItemType Directory -Force $Output).FullName
    function Invoke-RequiredDotnet([string[]]$Arguments){
        dotnet @Arguments
        if($LASTEXITCODE){throw ($Arguments -join ' ')}
    }
    if($Full){
        & ./scripts/Consolidation2E/Verify.ps1 -Output $dest
        Invoke-RequiredDotnet @('run','--project','tests/RoomHeat.Materials','-c','Release')
        Invoke-RequiredDotnet @('run','--project','tests/PrivateMath','-c','Release','--','--strict')
        & ./scripts/Consolidation2E/Report.ps1 -Dest "$dest/offline" -Verify
        Invoke-RequiredDotnet @('run','--project','experiments/Detail.Sample','-c','Release')
    }else{
        Invoke-RequiredDotnet @('build','eng/SpatialLab.Runtime.slnx','-c','Release')
        Invoke-RequiredDotnet @('build','tests/Spatial.Tests','-c','Release')
        Invoke-RequiredDotnet @('build','tests/Next.Tests','-c','Release')
        Invoke-RequiredDotnet @('tests/Spatial.Tests/bin/Release/net11.0/Spatial.Tests.dll')
        foreach($lane in 'proof','concurrent'){
            Invoke-RequiredDotnet @('tests/Next.Tests/bin/Release/net11.0/Next.Tests.dll',$lane)
        }
    }
    Invoke-RequiredDotnet @('run','--project','examples/Spatial.Occupancy.Sample','-c','Release')
    Invoke-RequiredDotnet @('run','--project','examples/Next.Sample','-c','Release')
    Invoke-RequiredDotnet @('run','--project','examples/Spatial.Volumes.Sample','-c','Release')
    Invoke-RequiredDotnet @('run','--project','examples/Spatial.Observations.Sample','-c','Release')
}finally{Pop-Location}
