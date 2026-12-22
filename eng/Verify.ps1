param(
    [switch]$Full,
    [string]$Output='artifacts/ordinary',
    [ValidateSet('Spatial','Supported','Research','Compatibility','Archive','Complete')]
    [string]$Selection='Compatibility'
)
$ErrorActionPreference='Stop'
Push-Location "$PSScriptRoot/.."
try{
    $dest=(New-Item -ItemType Directory -Force $Output).FullName
    function Invoke-RequiredDotnet([string[]]$Arguments){
        dotnet @Arguments
        if($LASTEXITCODE){throw ($Arguments -join ' ')}
    }
    if($Full -and $PSBoundParameters.ContainsKey('Selection')){throw 'Choose -Full or -Selection'}
    if($Selection -eq 'Complete'){
        & "$PSScriptRoot/Verify.ps1" -Full -Output $dest
        & "$PSScriptRoot/Verify.ps1" -Selection Supported -Output $dest
        & "$PSScriptRoot/Verify.ps1" -Selection Research -Output $dest
        & "$PSScriptRoot/Verify.ps1" -Selection Archive -Output $dest
        return
    }
    if($Selection -eq 'Archive'){
        & ./archive/Foundation/Recover.ps1 -Destination "$dest/foundation"
        & ./experiments/Environmental.Dynamics/Verify.ps1 -History -Output "$dest/history"
        return
    }
    if($Selection -eq 'Research'){
        Invoke-RequiredDotnet @('build','experiments/Environmental.Dynamics.Next','-c','Release')
        & ./experiments/Environmental.Dynamics/Verify.ps1 -Output "$dest/ed-$([guid]::NewGuid())"
        return
    }
    if($Selection -in 'Spatial','Supported'){
        $solution=if($Selection -eq 'Spatial'){'Foundation'}else{'Supported'}
        Invoke-RequiredDotnet @('build',"eng/SpatialLab.$solution.slnx",'-c','Release')
        Invoke-RequiredDotnet @('build','tests/Next.Tests','-c','Release')
        foreach($lane in 'proof','concurrent'){
            Invoke-RequiredDotnet @('tests/Next.Tests/bin/Release/net11.0/Next.Tests.dll',$lane)
        }
        foreach($sample in 'Next.Sample','Spatial.Volumes.Sample','Spatial.Voxel.Sample','Spatial.Panels.Sample'){
            Invoke-RequiredDotnet @('run','--project',"examples/$sample",'-c','Release')
        }
        if($Selection -eq 'Supported'){& "$PSScriptRoot/Verify-Dynamics.ps1"}
        return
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
