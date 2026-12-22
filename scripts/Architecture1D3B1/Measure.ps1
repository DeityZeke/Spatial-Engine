param([string]$Root='artifacts/b1',[string]$Name='measure',[switch]$Prepare)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$dest="$base\$Name"
$bin='bin/Release/net11.0'
$env:DOTNET_GCHeapHardLimit='80000000'
$exe="$PSScriptRoot/Timing/$bin/Timing.dll"
if($Prepare){
    foreach($id in 'Payload','Timing'){
        dotnet build "$PSScriptRoot/$id" -c Release "-p:Library=$base/before/dll"
        if($LASTEXITCODE){throw $id}
    }
    foreach($lane in 'A','B'){
        $which=if($lane -eq 'A'){'before'}else{'after'}
        $dir=(New-Item -ItemType Directory "$dest/$lane").FullName
        foreach($lib in 'Core','Core.Next','Thermal','Smoke'){Copy-Item "$base/$which/dll/Spatial.$lib.dll" $dir}
        foreach($lib in 'Spatial.Benchmarks','Voxel'){
            $source=if($Name -eq 'corrected'){"$base/measure/$lane/$lib.dll"}else{"$PSScriptRoot/Payload/$bin/$lib.dll"}
            Copy-Item $source $dir
        }
    }
    dotnet $exe $dest 0
    if($LASTEXITCODE){throw 'preflight'}
    return
}
$watch=[Diagnostics.Stopwatch]::StartNew()
@("CPU $((Get-CimInstance Win32_Processor).Name)";"OS $([Environment]::OSVersion)";"SDK $(dotnet --version)";"Revision $(git rev-parse HEAD)"
    Get-ChildItem "$dest/*/*.dll"|ForEach-Object {"$($_.Directory.Name) $($_.Name) $((Get-FileHash $_).Hash)"}
    Get-ChildItem Env:|Where-Object Name -match '^(DOTNET|COMPlus)_(Tiered|GCHeap|ReadyToRun)'|ForEach-Object {"$($_.Name) $($_.Value)"}
)|Set-Content "$dest/machine.txt" -Encoding ascii
foreach($worker in 1..4){
    if($worker -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    $file="$dest/worker$worker"
    if(Test-Path "$file.csv"){throw 'already measured'}
    $busy=Get-Process dotnet,MSBuild,godot* -ErrorAction SilentlyContinue|Select-Object Id,CPU,Name
    "worker $worker"|Add-Content "$dest/load.txt"
    Start-Sleep -Milliseconds 500
    foreach($proc in $busy){
        $now=Get-Process -Id $proc.Id -ErrorAction SilentlyContinue
        if($now -and ($now.CPU-$proc.CPU) -gt .05){throw "busy $($proc.Id)"}
    }
    dotnet $exe $dest $worker |Tee-Object -FilePath "$file.log"
    if($LASTEXITCODE){throw $worker}
    $actual=Import-Csv "$file.csv"|Where-Object phase -eq run|ForEach-Object {"$($_.round),$($_.slot),$($_.job),$($_.lane)"}
    if(Compare-Object (Get-Content "$file.plan") $actual -SyncWindow 0){throw 'actual order'}
    if($watch.Elapsed.TotalSeconds -gt 720){throw 'time cap'}
}
"Total seconds $($watch.Elapsed.TotalSeconds)"|Add-Content "$dest/machine.txt"
