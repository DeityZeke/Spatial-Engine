param([Parameter(Mandatory)][string]$Primary,[Parameter(Mandatory)][string]$Output)
# Single diagnostic for mixed Core and Thermal results. Same A DLLs in both load contexts.
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory $Output).FullName
$env:DOTNET_GCHeapHardLimit='80000000'
$env:DOTNET_gcConcurrent='1'
foreach($n in 'A','B'){
    Copy-Item -LiteralPath "$Primary/A" -Destination "$dir/$n" -Recurse
}
$exe="$PSScriptRoot/bin/Release/net11.0/Spatial.Benchmarks.dll"
if((Get-FileHash $exe).Hash -ne (Get-FileHash "$dir/A/Spatial.Benchmarks.dll").Hash){throw 'Preserve host'}
$start=@{}
foreach($item in Get-Process -ErrorAction SilentlyContinue){if($item.Id){$start[$item.Id]=$item.CPU}}
$clock=[Diagnostics.Stopwatch]::StartNew()
dotnet $exe 3 $dir "$dir/identity.csv" | Set-Content "$dir/identity.txt" -Encoding ascii
if($LASTEXITCODE){throw 'diagnostic'}
$clock.Stop()
$cpu=0
foreach($item in Get-Process -ErrorAction SilentlyContinue){if($start.ContainsKey($item.Id)){$cpu+=$item.CPU-$start[$item.Id]}}
"otherCores $($cpu/$clock.Elapsed.TotalSeconds)" |Add-Content "$dir/identity.txt" -Encoding ascii
if($clock.Elapsed.TotalSeconds -gt 300){throw 'timeout'}
