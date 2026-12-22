param([string]$Root='artifacts/b4b',[switch]$Check)
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
$dir="$dest/runner"
$runner="$dir/bin/Release/net11.0/Runner.dll"
if($Check){
    New-Item -ItemType Directory -Force $dir|Out-Null
    Copy-Item "$dest/base/global.json","$dest/base/Directory.Build.props","$PSScriptRoot/Schedule.cs" $dir
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>'|Set-Content "$dir/Runner.csproj"
    dotnet build $dir -c Release -v:q
    if($LASTEXITCODE){throw 'host'}
    dotnet $runner $dest check
    if($LASTEXITCODE){throw 'schedule'}
    Copy-Item "$dest/canonical/hashes.txt" "$dest/freeze.txt"
    "Runner/Schedule.cs $((Get-FileHash "$dir/Schedule.cs").Hash)"|Add-Content "$dest/freeze.txt"
    return
}
if(Test-Path "$dest/a.csv"){throw 'use fresh output'}
$info="$dest/host.txt"
foreach($line in Get-Content "$dest/freeze.txt"){
    $file,$hash=$line.Split(' ')
    $path=if($file.StartsWith('Runner')){"$dest/$file"}else{"$dest/canonical/$file"}
    if((Get-FileHash $path).Hash -ne $hash){throw $file}
}
$clock=[Diagnostics.Stopwatch]::StartNew()
@("revision $(git rev-parse HEAD)";"SDK $(dotnet --version)";"CPU $((Get-CimInstance Win32_Processor).Name.Trim())";"Windows $([Environment]::OSVersion)";"4 GiB managed heap cap";"default tiering and PGO except pinned off")|Set-Content $info -Encoding ascii
foreach($worker in 'a','b','c','pinned'){
    if($clock.Elapsed.TotalMinutes -gt 23 -or (Get-CimInstance Win32_OperatingSystem).FreePhysicalMemory -lt 7340032){throw 'resource stop'}
    if($worker -eq 'pinned'){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
    }elseif($env:DOTNET_TieredCompilation -or $env:DOTNET_TieredPGO -or $env:COMPlus_TieredCompilation -or $env:COMPlus_TieredPGO){throw 'runtime override'}
    "$worker $(Get-Date -Format o) GodotCPU $((Get-Process Godot* -ErrorAction SilentlyContinue).CPU)"|Add-Content $info -Encoding ascii
    dotnet $runner $dest $worker|Tee-Object -FilePath "$dest/workers.log" -Append
    if($LASTEXITCODE -or (Get-FileHash "$dest/$worker.plan").Hash -ne (Get-FileHash "$dest/check.plan").Hash){throw $worker}
}
"Total $($clock.Elapsed.TotalSeconds) seconds"|Add-Content $info -Encoding ascii
