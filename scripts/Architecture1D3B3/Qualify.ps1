param([ValidateSet('pre','post')]$Lane,[string]$Root='artifacts/b3')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(Resolve-Path "$Root/$Lane").Path
Push-Location "$out/tree"
try{
    function Invoke-Gate($name,[string[]]$options,[switch]$Script){
        $watch=[Diagnostics.Stopwatch]::StartNew()
        if($Script){powershell -NoProfile -ExecutionPolicy Bypass -File @options *> "$out/$name.log"}
        else{dotnet @options *> "$out/$name.log"}
        if($LASTEXITCODE){Get-Content "$out/$name.log" -Tail 10;throw $name}
        "PASS $name $($watch.Elapsed.TotalSeconds) s"|Tee-Object -FilePath "$out/times.txt" -Append
    }
    foreach($n in 'Foundation','Supported','Runtime'){
        Invoke-Gate $n @('build',"eng/SpatialLab.$n.slnx",'-c','Release')
    }
    Invoke-Gate Lab @('build','SpatialLab.slnx','-c','Release')
    Invoke-Gate Windward @('build','games/Spatial.PlayableWorld','-c','Debug')
    Invoke-Gate Replay @('run','-c','Release','--project','tests/Windward.Replay','--','games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug')
    Invoke-Gate Ordinary @('eng/Verify.ps1') -Script
    Invoke-Gate Full @('eng/Verify.ps1','-Full') -Script
    Invoke-Gate Dynamics @('eng/Verify-Dynamics.ps1') -Script
    foreach($n in 'Voxel','Panels'){
        Invoke-Gate $n @('run','-c','Release','--project',"examples/Spatial.$n.Sample")
    }
    if($Lane -eq 'post'){
        Invoke-Gate Current @('eng/Verify.ps1','-Selection','Supported') -Script
        Invoke-Gate Research @('eng/Verify.ps1','-Selection','Research') -Script
    }
    Get-ChildItem games/Spatial.PlayableWorld/.godot/mono/temp/bin/Debug -Filter *.dll |Select-Object Name,Length|Export-Csv "$out/game.csv" -NoTypeInformation
}finally{Pop-Location}
