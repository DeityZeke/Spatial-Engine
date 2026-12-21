param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Output)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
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
    !(Select-String -Path "$dir/full.log" -Pattern 'PASS quarter differential') -or
    !(Select-String -Path "$dir/full.log" -Pattern 'PASS inherited 4096 m')){throw 'Incomplete full verification'}
Invoke-LabCheck contracts @('run','--project','tests/Architecture.Review','-c','Release')
Invoke-LabCheck math @('run','--project','experiments/Architecture.1B/Check','-c','Release')
Invoke-LabCheck core @('build','examples/Spatial.Occupancy.Sample','-c','Release',
    "-p:SpatialCoreAssembly=$((Resolve-Path "src/Spatial.Core/$bin/Spatial.Core.dll").Path)",'-o',"$dir/client")
function Test-Geometry([string]$name,[string]$path){
    if($name.StartsWith('old')){
        dotnet "$path/Spatial.Benchmarks.dll" --diagnose "$dir/$name.csv" | Set-Content "$dir/$name.log" -Encoding ascii
        if($LASTEXITCODE -ne 1 -or !(Select-String -Path "$dir/$name.log" -Pattern 'Geometric and transcript failures 2669')){throw $name}
        "PASS $name rejected"
    }else{
        dotnet "$path/Spatial.Benchmarks.dll" --strict | Set-Content "$dir/$name.log" -Encoding ascii
        if($LASTEXITCODE){throw $name}
        "PASS $name"
    }
}
foreach($lane in 'old','new'){
    $root=if($lane -eq 'old'){$Control}else{'.'}
    $path=(New-Item -ItemType Directory "$dir/$lane").FullName
    Copy-Item "tests/PrivateMath/$bin/Spatial.Benchmarks.*" $path
    foreach($lib in 'Core','Core.Next','Thermal','Smoke'){
        Copy-Item "$root/src/Spatial.$lib/$bin/Spatial.$lib.dll" $path
    }
    Invoke-LabCheck "$lane-inventory" @("$path/Spatial.Benchmarks.dll",'--inventory')
    if(!(Select-String -Path "$dir/$lane-inventory.log" -Pattern '^stepper ')){throw 'Missing inventory'}
    Test-Geometry "$lane-proof" $path
    Copy-Item "$path/Spatial.Core.dll" "$dir/client" -Force
    Invoke-LabCheck "$lane-client" @("$dir/client/Spatial.Occupancy.Sample.dll",'--quick-start')
    $env:DOTNET_TieredCompilation='0'
    $env:DOTNET_ReadyToRun='0'
    $env:DOTNET_JitDisasm='*CellRayStepper:* *BlockRayTraversal:InitialCell *BrickRayTraversal:InitialBrick *RootLine:TryCreate'
    $env:DOTNET_JitStdOutFile="$dir/$lane-jit.txt"
    Test-Geometry "$lane-pinned" $path
    foreach($key in 'DOTNET_TieredCompilation','DOTNET_ReadyToRun','DOTNET_JitDisasm','DOTNET_JitStdOutFile'){
        Remove-Item -LiteralPath "Env:$key"
    }
}
$old=Get-Content "$dir/old-inventory.log"
$new=Get-Content "$dir/new-inventory.log"
if(Compare-Object ($old -notmatch '^(stepper|library) ') ($new -notmatch '^(stepper|library) ') -SyncWindow 0){throw 'public API or references'}
foreach($id in 'proof','pinned'){
    foreach($label in 'steps','queries','quarter'){
        $row=(Select-String -Path "$dir/old-$id.log" -Pattern "^$label raw ").Line.Split(' ')
        if(!(Select-String -Path "$Control/historical.txt" -Pattern "PASS $label differential $($row[2])")){throw 'original transcript'}
        if(!(Select-String -Path "$dir/new-$id.log" -Pattern "^$label raw $($row[4]) oracle $($row[4])")){throw 'unexplained change'}
    }
}
if((Get-FileHash "$dir/old-proof.csv").Hash -ne (Get-FileHash "$dir/old-pinned.csv").Hash){throw 'pinned differences'}
foreach($lane in 'old','new'){
    Get-Content "$dir/$lane-inventory.log" | Where-Object {$_ -match '^(stepper|library|friend|needs) '} | Set-Content "$dir/$lane-api.txt" -Encoding ascii
    Get-Content "$dir/$lane-jit.txt" | Where-Object {$_ -match '^; (Assembly listing|Total bytes)'} | Set-Content "$dir/$lane-code.txt" -Encoding ascii
}
Get-ChildItem "$dir/client" -Filter '*.dll' |Select-Object Name,Length
"PASS binary crossover and independent rollback"
