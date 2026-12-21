param([string]$Output='artifacts/ar1c/primary',[switch]$Separate)
# Invoke with a fresh PowerShell process. Settings below apply only to its children.
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory $Output).FullName
$root='artifacts/ar1c/build'
$dll="$root/bin/Release/net11.0/Spatial.Benchmarks.dll"
Copy-Item "$root/sources.csv","$root/release.csv" $dir
git rev-parse HEAD | Set-Content "$dir/revision.txt" -Encoding ascii
Get-CimInstance Win32_Processor | Select-Object Name,NumberOfLogicalProcessors | ConvertTo-Json | Set-Content "$dir/cpu.json" -Encoding ascii
$env:DOTNET_GCHeapHardLimit='80000000'
$env:DOTNET_gcConcurrent='1'
Get-ChildItem Env: | Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|ReadyToRun|GC|Jit)' | Select-Object Name,Value | Export-Csv "$dir/environment.csv" -NoTypeInformation
function Get-OtherWork {
    $times=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$times[$item.Id]=@($item.ProcessName,$item.CPU)}
    }
    return $times
}
$extra=@()
if($Separate){$extra+='separate'}else{
    dotnet $dll | Set-Content "$dir/check.jsonl" -Encoding ascii
    if($LASTEXITCODE){throw 'Thermal checks'}
}
dotnet $dll 0 "$dir/preflight.csv" @extra
if($LASTEXITCODE){throw 'Preflight'}
foreach($i in 1..4){
    if($i -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    $before=Get-OtherWork
    $watch=[Diagnostics.Stopwatch]::StartNew()
    dotnet $dll $i "$dir/w$i.csv" @extra | Set-Content "$dir/w$i.log" -Encoding ascii
    if($LASTEXITCODE){throw "worker $i"}
    $watch.Stop()
    $after=Get-OtherWork
    $others=foreach($key in $before.Keys){
        if($after.ContainsKey($key) -and $before[$key][0] -eq $after[$key][0]){
            $diff=$after[$key][1]-$before[$key][1]
            if($diff -gt 0){[pscustomobject]@{Name=$before[$key][0];CPU=$diff}}
        }
    }
    $duration=$watch.Elapsed.TotalSeconds
    $total=($others|Measure-Object CPU -Sum).Sum
    $max=$others|Sort-Object CPU -Descending|Select-Object -First 1
    [pscustomobject]@{Worker=$i;Seconds=$duration;OtherCoreEq=$total/$duration;Largest=$max.Name;LargestCoreEq=$max.CPU/$duration} |
        Export-Csv "$dir/activity.csv" -NoTypeInformation -Append
    Get-Content "$dir/w$i.log"
    if($duration -gt 300){throw 'Exceeded time limit'}
}
