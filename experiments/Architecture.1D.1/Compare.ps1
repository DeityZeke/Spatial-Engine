param([Parameter(Mandatory)][string]$Control,[Parameter(Mandatory)][string]$Output,[switch]$Measure,[switch]$Confirm)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$Control=(Resolve-Path $Control).Path
$base=git rev-parse c7cff42
if(!$base -or (git -C $Control rev-parse HEAD) -ne $base -or (git -C $Control status --porcelain)){throw 'Require clean pinned 1C worktree'}
git diff --exit-code $base -- src/Spatial.Core src/Spatial.Core.Next experiments/Architecture.1B experiments/Architecture.1C docs/evidence/architecture.1c
if($LASTEXITCODE){throw 'Historical inputs changed'}
$env:DOTNET_GCHeapHardLimit='80000000'
$env:DOTNET_gcConcurrent='1'
$dir=(New-Item -ItemType Directory $Output).FullName
$lab="$Control/artifacts/ar1c/build"
$bin="$PSScriptRoot/bin/Release/net11.0"
$dll="$bin/Spatial.Benchmarks.dll"
function Invoke-Probe([string]$File,[string[]]$Arguments){
    dotnet @Arguments | Set-Content "$dir/$File" -Encoding ascii
    if($LASTEXITCODE){throw $File}
}
# The pinned Build.ps1 produces these sources. Validate original and generated copies.
foreach($row in Import-Csv docs/evidence/architecture.1c/sources.csv){
    if((Get-FileHash "$lab/$($row.file)").Hash -ne $row.generated -or
       (Get-FileHash "$Control/src/Spatial.Thermal/$($row.file)").Hash -ne $row.original){throw $row.file}
}
$trial=[IO.File]::ReadAllText("$Control/experiments/Architecture.1C/Trial.cs")
if([IO.File]::ReadAllText("$lab/Stock.cs") -cne $trial.Replace('class Trial','class Stock').Replace('SpatialLab.Pilot.','SpatialLab.Thermal.').Replace('.ViewArg','.Core')){throw 'Stock driver'}
dotnet build "$PSScriptRoot/Compare.csproj" -c Release "-p:Control=$Control" "-p:Confirm=$($Confirm.IsPresent)"
if($LASTEXITCODE){throw 'Build'}
New-Item -ItemType Directory -Force "$bin/old"|Out-Null
Copy-Item "$lab/bin/Release/net11.0/Spatial.Thermal.dll" "$bin/old"
$release=foreach($name in 'Spatial.Core','Spatial.Core.Next','Spatial.Thermal','old/Spatial.Thermal'){
    $file=Get-Item "$bin/$name.dll"
    $expected=if($name.StartsWith('old/')){"$Control/src/Spatial.Thermal/bin/Release/net11.0/Spatial.Thermal.dll"}
        else{"src/$name/bin/Release/net11.0/$name.dll"}
    $hash=(Get-FileHash $file.FullName).Hash
    if($hash -ne (Get-FileHash $expected).Hash){throw $name}
    [pscustomobject]@{name=$name;bytes=$file.Length;sha256=$hash}
}
$release|Export-Csv "$dir/release.csv" -NoTypeInformation
git rev-parse HEAD|Set-Content "$dir/revision.txt" -Encoding ascii
Get-ChildItem Env:|Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|ReadyToRun|GC|Jit)'|Select-Object Name,Value|Export-Csv "$dir/environment.csv" -NoTypeInformation
Invoke-Probe 'check.jsonl' @($dll)
Invoke-Probe 'preflight.log' @($dll,'0',"$dir/preflight.csv")
Invoke-Probe 'diagnose.log' @($dll,'diagnose',$dir)
if(!$Measure){return}
function Get-OtherWork {
    $map=@{}
    foreach($item in Get-Process -ErrorAction SilentlyContinue){
        if($item.Id -and $null -ne $item.CPU){$map[$item.Id]=@($item.ProcessName,$item.CPU)}
    }
    return $map
}
foreach($i in 1..4){
    if($i -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    $before=Get-OtherWork
    $clock=[Diagnostics.Stopwatch]::StartNew()
    Invoke-Probe "w$i.log" @($dll,"$i","$dir/w$i.csv")
    $clock.Stop()
    $after=Get-OtherWork
    $others=foreach($key in $before.Keys){
        if($after.ContainsKey($key) -and $before[$key][0] -eq $after[$key][0]){
            $diff=$after[$key][1]-$before[$key][1]
            if($diff -gt 0){[pscustomobject]@{Name=$before[$key][0];CPU=$diff}}
        }
    }
    $duration=$clock.Elapsed.TotalSeconds
    $total=($others|Measure-Object CPU -Sum).Sum
    $max=$others|Sort-Object CPU -Descending|Select-Object -First 1
    [pscustomobject]@{Worker=$i;Seconds=$duration;OtherCores=$total/$duration;Largest=$max.Name;MaxCores=$max.CPU/$duration} |
        Export-Csv "$dir/activity.csv" -NoTypeInformation -Append
    Get-Content "$dir/w$i.log" -Tail 1
    if($duration -gt 300){throw 'Exceeded time limit'}
}
# Reuse the exact 1C screens, adding the installed public reader as a baseline.
$summary=[IO.File]::ReadAllText("$Control/experiments/Architecture.1C/Summarize.ps1")
$script=[scriptblock]::Create($summary.Replace("'A','C','D','E','G'","'A','B','PublicCopy'"))
& $script -Output $dir
if(!(Import-Csv "$dir/pairs.csv"|Where-Object {$_.baseline -eq 'B' -and $_.lane -eq 'C'})){throw 'Missing paired comparison'}
