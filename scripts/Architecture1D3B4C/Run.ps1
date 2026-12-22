param([string]$Root='artifacts/b4c',[switch]$Check,[switch]$Pilot)
$ErrorActionPreference='Stop'
$dest=(Resolve-Path $Root).Path
$env:DOTNET_GCHeapHardLimit='100000000'
$dir=(New-Item -ItemType Directory -Force "$dest/runner").FullName
$old="$dest/post/tree/scripts/Architecture1D3B4B"
$runner="$dir/bin/Release/net11.0/Runner.dll"
if($Check -or $Pilot){
    Copy-Item "$dest/post/tree/global.json","$dest/post/tree/Directory.Build.props","$PSScriptRoot/Cases.cs" $dir
    '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType></PropertyGroup></Project>'|Set-Content "$dir/Runner.csproj"
    # Keep the verified balance and measurement loops. Specialize assembly resolution and use two warm phases.
    $t=[IO.File]::ReadAllText("$old/Schedule.cs")
    $i=$t.IndexOf('    static IEnumerable<Case> Cases')
    $t=$t.Remove($i,$t.IndexOf('    static IEnumerable<string> Plan')-$i).Replace('class Schedule','partial class Schedule')
    $t=$t.Replace('Cases().ToArray()', 'Cases(args[1]=="pilot").ToArray()').Replace('.Except(["Direct"])','.Select(AssemblyId)').Replace('GetType("Work")','GetType("Workload")')
    $t=$t.Replace('id=="Direct"?factories["Next"](spec.Replace("/Clip","/Direct")):factories[id](spec)','factories[AssemblyId(id)](id+"/"+spec)')
    $t=$t.Replace('check?0:40','check?0:80').Replace('if(!check)foreach(var row in Plan(c))Record(row,20);',@'
                if(!check){
                    for(int j=c.Ids.Length-1;j>=0;j--)Record($"{c.Name},-2,{j},{c.Ids[j]}",80);
                    foreach(var row in Plan(c))Record(row,20);
                }
'@).Replace('f[1]!="-1"','!f[1].StartsWith("-")')
    $t=$t.Replace('var timer=Stopwatch.StartNew();',@'
            var timer=Stopwatch.StartNew();
            if(!check&&args[1]!="pilot"){
                using var prime=new StreamWriter(dest+".prime");
                foreach(var id in factories.Keys)foreach(var job in new[]{"shared/4096/0","isolated/4096/0","near/4/0","late/32/0","many/4096/32"}){
                    var f=factories[id]((id=="Policy"?"Parent":id)+"/"+job);
                    var clock=Stopwatch.StartNew();
                    long calls=0,total=0;
                    do{total+=f(2);calls++;}while(clock.ElapsedMilliseconds<450);
                    prime.WriteLine($"{id},{job},{calls},{total},{clock.Elapsed.TotalMilliseconds}");
                }
            }
'@)
    [IO.File]::WriteAllText("$dir/Schedule.cs",$t)
    dotnet build $dir -c Release -v:q
    if($LASTEXITCODE){throw 'host'}
    if($Pilot){dotnet $runner $dest pilot;if($LASTEXITCODE){throw 'pilot'};return}
    dotnet $runner $dest check
    if($LASTEXITCODE){throw 'schedule'}
    Copy-Item "$dest/canonical/hashes.txt" "$dest/freeze.txt"
    foreach($f in 'Cases.cs','Schedule.cs','Runner.csproj'){"runner/$f $((Get-FileHash "$dir/$f").Hash)"|Add-Content "$dest/freeze.txt"}
    return
}
if(Test-Path "$dest/a.csv"){throw 'use fresh output'}
$info="$dest/host.txt"
foreach($line in Get-Content "$dest/freeze.txt"){
    $file,$hash=$line.Split(' ')
    $path=if($file.StartsWith('runner')){"$dest/$file"}else{"$dest/canonical/$file"}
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
