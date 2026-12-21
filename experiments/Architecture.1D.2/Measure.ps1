param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Output,[switch]$Measure)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
if((git -C $Control rev-parse HEAD) -ne (git rev-parse ef0e627) -or (git -C $Control status --porcelain)){throw 'Require a clean ef0e627'}
foreach($row in Import-Csv docs/evidence/architecture.1d.2/base.csv){
    if((Get-FileHash "$Control/$($row.file)").Hash -ne $row.sha256){throw $row.file}
}
$dir=(New-Item -ItemType Directory $Output).FullName
$env:DOTNET_GCHeapHardLimit='80000000'
$env:DOTNET_gcConcurrent='1'
dotnet build "$Control/eng/SpatialLab.Runtime.slnx" -c Release *> "$dir/control.log"
if($LASTEXITCODE){throw 'control'}
dotnet build "$PSScriptRoot/Compare.csproj" -c Release *> "$dir/build.log"
if($LASTEXITCODE){throw 'client'}
$bin="$PSScriptRoot/bin/Release/net11.0"
$exe="$bin/Spatial.Benchmarks.dll"
foreach($lane in 'A','B'){
    $root=if($lane -eq 'A'){$Control}else{'.'}
    New-Item -ItemType Directory "$dir/$lane" | Out-Null
    Copy-Item -LiteralPath $exe -Destination "$dir/$lane"
    foreach($lib in 'Core','Core.Next','Thermal','Smoke'){
        $source="$root/src/Spatial.$lib/bin/Release/net11.0/Spatial.$lib.dll"
        Copy-Item -LiteralPath $source -Destination "$dir/$lane"
        if((Get-FileHash $source).Hash -ne (Get-FileHash "$dir/$lane/Spatial.$lib.dll").Hash){ throw $lib }
    }
}
git rev-parse HEAD |Set-Content "$dir/revision.txt" -Encoding ascii
dotnet $exe 0 $dir |Set-Content "$dir/audit.txt" -Encoding ascii
if($LASTEXITCODE){throw 'preflight'}
$log=Get-Content "$dir/audit.txt" | Where-Object {$_ -notmatch '^[AB] (load |Spatial\.)'}
$begin=@($log|Select-String '^name '|ForEach-Object {$_.LineNumber})
$end=@($log|Select-String '^Held fixture'|ForEach-Object {$_.LineNumber-2})
if($begin.Count -ne 2 -or $end.Count -ne 2 -or
   (Compare-Object $log[$begin[0]..$end[0]] $log[$begin[1]..$end[1]] -SyncWindow 0)){throw 'work mismatch'}
if(!$Measure){return}

function Get-OtherProcessTimes{
    $m=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$m[$item.Id]=$item.CPU}
    }
    return $m
}
foreach($i in 1..4){
    if($i -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    Get-ChildItem Env: |Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|ReadyToRun|GC|Jit)' |
        ForEach-Object {"$($_.Name)=$($_.Value)"}|Set-Content "$dir/w$i.txt" -Encoding ascii
    $before=Get-OtherProcessTimes
    $clock=[Diagnostics.Stopwatch]::StartNew()
    dotnet $exe $i $dir "$dir/w$i.csv"|Add-Content "$dir/w$i.txt" -Encoding ascii
    if($LASTEXITCODE){throw "Worker $i"}
    $clock.Stop()
    $other=0
    $after=Get-OtherProcessTimes
    foreach($key in $before.Keys){if($after.ContainsKey($key)){$other+=$after[$key]-$before[$key]}}
    $seconds=$clock.Elapsed.TotalSeconds
    [pscustomobject]@{worker=$i;wall=$seconds;otherCores=$other/$seconds}|
        Export-Csv "$dir/activity.csv" -NoTypeInformation -Append
    "worker $i seconds $seconds"
    if($seconds -gt 300){throw 'worker time'}
}
