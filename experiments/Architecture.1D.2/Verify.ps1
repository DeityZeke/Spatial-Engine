param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
if((git -C $Control rev-parse HEAD) -ne (git rev-parse ef0e627) -or (git -C $Control status --porcelain)){throw 'control'}
$dir=(New-Item -ItemType Directory $Output).FullName
$bin='bin/Release/net11.0'
function Invoke-LabCheck([string]$name,[string[]]$argv){
    if($name -in 'ordinary','full'){
        powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify.ps1 @argv *> "$dir/$name.log"
    }else{
        dotnet @argv *> "$dir/$name.log"
    }
    if($LASTEXITCODE){Get-Content "$dir/$name.log" -Tail 14;throw $name}
    "PASS $name"
}
Invoke-LabCheck original @('build',"$Control/eng/SpatialLab.Runtime.slnx",'-c','Release')
Invoke-LabCheck runtime @('build','eng/SpatialLab.Runtime.slnx','-c','Release')
Invoke-LabCheck solution @('build','SpatialLab.slnx','-c','Release')
Invoke-LabCheck ordinary @('-Output',"$dir/ordinary")
Invoke-LabCheck full @('-Full','-Output',"$dir/full")
if(!(Test-Path "$dir/full/verify/controls.log") -or
    !(Select-String "$dir/full.log" -Pattern 'PASS quarter differential') -or
    !(Select-String "$dir/full.log" -Pattern 'PASS inherited 4096 m')){throw 'Incomplete full verification'}
Invoke-LabCheck contracts @('run','--project','tests/Architecture.Review','-c','Release')
Invoke-LabCheck math @('run','--project','experiments/Architecture.1B/Check','-c','Release')
Invoke-LabCheck core @('build','examples/Spatial.Occupancy.Sample','-c','Release',
    "-p:SpatialCoreAssembly=$((Resolve-Path "src/Spatial.Core/$bin/Spatial.Core.dll").Path)",'-o',"$dir/client")
foreach($lane in 'old','new'){
    $root=if($lane -eq 'old'){$Control}else{'.'}
    $path=(New-Item -ItemType Directory "$dir/$lane").FullName
    Copy-Item "tests/PrivateMath/$bin/Spatial.Benchmarks.*" $path
    foreach($lib in 'Core','Core.Next','Thermal','Smoke'){
        Copy-Item "$root/src/Spatial.$lib/$bin/Spatial.$lib.dll" $path
    }
    Invoke-LabCheck "$lane-inventory" @("$path/Spatial.Benchmarks.dll",'--inventory')
    if(!(Select-String "$dir/$lane-inventory.log" -Pattern '^stepper ')){throw 'Missing inventory'}
    Invoke-LabCheck "$lane-proof" @("$path/Spatial.Benchmarks.dll")
    Copy-Item "$path/Spatial.Core.dll" "$dir/client" -Force
    Invoke-LabCheck "$lane-client" @("$dir/client/Spatial.Occupancy.Sample.dll",'--quick-start')
    $env:DOTNET_TieredCompilation='0'
    $env:DOTNET_ReadyToRun='0'
    $env:DOTNET_JitDisasm='*CellRayStepper:*'
    $env:DOTNET_JitStdOutFile="$dir/$lane-jit.txt"
    Invoke-LabCheck "$lane-pinned" @("$path/Spatial.Benchmarks.dll")
    foreach($key in 'DOTNET_TieredCompilation','DOTNET_ReadyToRun','DOTNET_JitDisasm','DOTNET_JitStdOutFile'){
        Remove-Item -LiteralPath "Env:$key"
    }
}
foreach($id in 'proof','pinned','inventory'){
    if((Get-FileHash "$dir/old-$id.log").Hash -ne (Get-FileHash "$dir/new-$id.log").Hash){throw "difference $id"}
}
Get-ChildItem "$dir/client" -Filter '*.dll' |Select-Object Name,Length
"PASS binary crossover and independent rollback"
