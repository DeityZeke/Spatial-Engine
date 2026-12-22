param([string]$Root='artifacts/b4a/final',[string]$Output='artifacts/b4a/data',[switch]$ProofOnly)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$dest=(New-Item -ItemType Directory -Force $Output).FullName
$env:DOTNET_GCHeapHardLimit='100000000'
$names='Next','S64','S256'
$runner="$base/Runner/bin/Release/net11.0/Runner.dll"
function Invoke-Check([string]$File,[string[]]$Command){
    dotnet @Command |Tee-Object -FilePath "$dest/$File.log" -Append
    if($LASTEXITCODE){throw "$File failed"}
}
if($ProofOnly){
    foreach($id in $names){
        $bin="$base/$id/tree"
        Invoke-Check $id @("$base/$id/bin/Release/net11.0/$id.dll")
        foreach($mode in 'proof','concurrent'){Invoke-Check $id @("$bin/tests/Next.Tests/bin/Release/net11.0/Next.Tests.dll",$mode)}
        Invoke-Check $id @("$bin/examples/Spatial.Voxel.Sample/bin/Release/net11.0/Spatial.Voxel.Sample.dll")
    }
    Invoke-Check schedule (@($runner,$base,'check')+$names)
    return
}
foreach($id in $names){if(!(Select-String -Quiet 'PASS tunnel' "$dest/$id.log")){throw 'run -ProofOnly first'}}
if(Get-ChildItem "$dest/*.csv"){throw 'choose fresh output for timing'}
$clock=[Diagnostics.Stopwatch]::StartNew()
@("revision $(git rev-parse HEAD)";"SDK $(dotnet --version)";"CPU $((Get-CimInstance Win32_Processor).Name.Trim())";"Windows $([Environment]::OSVersion)";"4 GiB heap cap";"ordinary default tiering and PGO, pinned off")|Set-Content "$dest/host.txt" -Encoding ascii
foreach($worker in 'a','b','c','pinned'){
    if($clock.Elapsed.TotalMinutes -gt 25 -or (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'resource stop'}
    if($worker -eq 'pinned'){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
    }elseif($env:DOTNET_TieredCompilation -or $env:DOTNET_TieredPGO -or $env:COMPlus_TieredCompilation -or $env:COMPlus_TieredPGO){throw 'unexpected runtime override'}
    "$worker $(Get-Date -Format o) GodotCPU $((Get-Process Godot*).CPU)"|Add-Content "$dest/host.txt" -Encoding ascii
    Invoke-Check workers (@($runner,$base,"$dest/$worker")+$names)
    if((Get-FileHash "$dest/$worker.plan").Hash -ne (Get-FileHash "$dest/a.plan").Hash){throw 'schedule'}
}
"Total $($clock.Elapsed.TotalSeconds) seconds"|Add-Content "$dest/host.txt" -Encoding ascii
