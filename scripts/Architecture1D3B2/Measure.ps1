param([string]$Root='artifacts/b2',[switch]$Prepare)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base=(Resolve-Path $Root).Path
$dest="$base\measure"
$bin='bin/Release/net11.0'
$env:DOTNET_GCHeapHardLimit='80000000'
$exe="$PSScriptRoot/Timing/$bin/Timing.dll"
if($Prepare){
    dotnet build "$PSScriptRoot/Timing" -c Release
    if($LASTEXITCODE){throw 'timing'}
    $scratch=(New-Item -ItemType Directory (Join-Path ([IO.Path]::GetTempPath()) ("ED-"+[guid]::NewGuid()))).FullName
    $ed='experiments/Environmental.Dynamics'
    foreach($id in 'A','B','C','H'){
        $dir=(New-Item -ItemType Directory "$scratch/$id").FullName
        $lane=(New-Item -ItemType Directory "$dest/$id").FullName
        Copy-Item global.json,Directory.Build.props,"$PSScriptRoot/Payload/Work.cs" $dir
        $name=if($id -eq 'A'){'Comparison'}else{'Consumer'}
        $flag=if($id -eq 'A'){'BEFORE'}elseif($id -eq 'H'){'HISTORY'}else{'PUBLIC'}
        if($id -eq 'B'){
            $refs="<ProjectReference Include='$base/after/tree/$ed/Dynamics.csproj' />"
        }elseif($id -eq 'H'){
            git show 6593d58:src/Spatial.Thermal/LayeredAir.cs | Set-Content "$dir/LayeredAir.cs" -Encoding UTF8
            if($LASTEXITCODE){throw 'LayeredAir'}
            $refs=foreach($lib in 'Spatial.Core','Spatial.Wind'){
                Copy-Item "$base/after/dll/$lib.dll" $dir
                "<Reference Include='$lib' HintPath='$lib.dll' />"
            }
        }else{
            $from=if($id -eq 'A'){'before'}else{'after/tree'}
            Copy-Item "$base/$from/$ed/$bin/Dynamics.dll" $dir
            $refs="<Reference Include='Dynamics' HintPath='Dynamics.dll' />"
        }
        "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><DefineConstants>$flag</DefineConstants></PropertyGroup><ItemGroup>$refs</ItemGroup></Project>"|Set-Content "$dir/$name.csproj"
        dotnet build "$dir/$name.csproj" -c Release
        if($LASTEXITCODE){throw $id}
        Copy-Item "$dir/$bin/*.dll" $lane
    }
    if((Get-FileHash "$dest/B/Dynamics.dll").Hash -ne (Get-FileHash "$dest/C/Dynamics.dll").Hash){throw 'different candidate binaries'}
    dotnet $exe $dest 0
    if($LASTEXITCODE){throw 'preflight'}
    return
}
$watch=[Diagnostics.Stopwatch]::StartNew()
@("CPU $((Get-CimInstance Win32_Processor).Name)";"OS $([Environment]::OSVersion)";"SDK $(dotnet --version)";"Revision $(git rev-parse HEAD)";"before 7908e72 after $(Get-Content $base/after/rev.txt)";"worker4 TieredCompilation=TieredPGO=ReadyToRun=0"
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
    if($watch.Elapsed.TotalSeconds -gt 800){throw 'time cap'}
}
"Total seconds $($watch.Elapsed.TotalSeconds)"|Add-Content "$dest/machine.txt"
