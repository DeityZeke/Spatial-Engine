param([Parameter(Mandatory)][string]$OutDir)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$out=(New-Item -ItemType Directory $OutDir).FullName
$env:DOTNET_GCHeapHardLimit='80000000'
function Get-ActivitySample {
    $map=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$map[$item.Id]=$item.CPU}
    }
    return $map
}
$cumulative=0
foreach($i in 1..4){
    if($i -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    $before=Get-ActivitySample
    "CPU=$((Get-CimInstance Win32_Processor).Name.Trim())" | Set-Content "$out/w$i.txt" -Encoding ascii
    $clock=[Diagnostics.Stopwatch]::StartNew()
    Get-ChildItem Env:|Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|ReadyToRun|GC|Jit)'|ForEach-Object {"$($_.Name)=$($_.Value)"}|Add-Content "$out/w$i.txt" -Encoding ascii
    dotnet "$PSScriptRoot/bin/Release/net11.0/Comparison.dll" timing $out $i | Add-Content "$out/w$i.txt" -Encoding ascii
    if($LASTEXITCODE){throw "worker $i"}
    $clock.Stop()
    $after=Get-ActivitySample
    $total=0
    foreach($key in $before.Keys){if($after.ContainsKey($key)){$total+=$after[$key]-$before[$key]}}
    $duration=$clock.Elapsed.TotalSeconds
    [pscustomobject]@{worker=$i;seconds=$duration;otherCores=$total/$duration} |
        Export-Csv "$out/activity.csv" -NoTypeInformation -Append
    "worker $i $duration"
    $cumulative+=$duration
    if($duration -gt 899 -or $cumulative -gt 1800){throw 'limit'}
}
