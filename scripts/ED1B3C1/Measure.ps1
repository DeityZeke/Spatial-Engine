param([string]$Output='artifacts/ed3c1/measure',[string]$Revision='HEAD',[switch]$BuildOnly, [int]$Limit=1800)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$run=(New-Item -ItemType Directory $Output).FullName
$owner='experiments/Environmental.Dynamics'
Add-Type -AssemblyName System.IO.Compression.FileSystem
foreach($name in 'before','current'){
    $rev=if($name -eq 'before'){'5ab4c61'}else{$Revision}
    git rev-parse $rev|Add-Content "$run/revisions.txt" -Encoding ascii
    git archive --format=zip --output "$run/$name.zip" $rev -- Directory.Build.props global.json $owner
    if($LASTEXITCODE){throw 'export'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$run/$name.zip","$run/$name")
}
foreach($class in 'Control','Candidate'){
    $prefix=if($class -eq 'Control'){"extern alias previous;`nnamespace Control;`n"}else{"namespace Candidate;`n"}
    if($class -eq 'Control'){
        foreach($symbol in 'SectionGrid','Movement','Scalar','Scheme','Inventory','InventoryProfile','Episode','ExchangeKind'){
            $prefix+="using $symbol = previous::$symbol;`n"
        }
    }
    [IO.File]::WriteAllText("$run/$class.cs",$prefix+[IO.File]::ReadAllText("$PSScriptRoot/Lane.cs"))
}
# Isolated aliases allow both commits in one process. No new project in the source tree.
Copy-Item "$run/current/global.json","$run/current/Directory.Build.props","$PSScriptRoot/Measure.cs" -Destination $run
[IO.File]::WriteAllText("$run/before/$owner/Dynamics.csproj",@'
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><AssemblyName>Previous</AssemblyName></PropertyGroup>
<ItemGroup><InternalsVisibleTo Include="Comparison"/></ItemGroup>
</Project>
'@)
[IO.File]::WriteAllText("$run/Comparison.csproj",@'
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><InvariantGlobalization>true</InvariantGlobalization></PropertyGroup>
<ItemGroup>
<Compile Include="Measure.cs;Candidate.cs;Control.cs"/>
<ProjectReference Include="before/experiments/Environmental.Dynamics/Dynamics.csproj" Aliases="previous"/>
<ProjectReference Include="current/experiments/Environmental.Dynamics/Dynamics.csproj"/>
</ItemGroup>
</Project>
'@)
dotnet build "$run/Comparison.csproj" -c Release
if($LASTEXITCODE){throw 'build'}
dotnet "$run/bin/Release/net11.0/Comparison.dll" --check-order |Set-Content "$run/order.txt" -Encoding ascii
if($LASTEXITCODE){throw 'rotation'}
if($BuildOnly){return}
$env:DOTNET_GCHeapHardLimit='80000000'
$clock=[Diagnostics.Stopwatch]::StartNew()
function Get-EDActivity {
    $m=@{}
    foreach($p in Get-Process){if($p.Id -and $p.CPU){$m[$p.Id]=$p.CPU}}
    return $m
}
for($i=1;$i -le 4;$i++){
    if($i -eq 4){
        $env:DOTNET_TieredCompilation='0'
        $env:DOTNET_TieredPGO='0'
        $env:DOTNET_ReadyToRun='0'
    }
    $before=Get-EDActivity
    $start=$clock.Elapsed.TotalSeconds
    $log="$run/w$i.txt"
    "CPU=$((Get-CimInstance Win32_Processor).Name.Trim())"|Set-Content $log -Encoding ascii
    Get-ChildItem Env:|Where-Object Name -Match '^(DOTNET|COMPlus)_(Tiered|ReadyToRun|GC|Jit)'|ForEach-Object {"$($_.Name)=$($_.Value)"}|Add-Content $log -Encoding ascii
    dotnet "$run/bin/Release/net11.0/Comparison.dll" $i "$run/w$i.csv" |Add-Content $log -Encoding ascii
    if($LASTEXITCODE){throw "worker $i"}
    $elapsed=$clock.Elapsed.TotalSeconds-$start
    $after=Get-EDActivity
    $other=0
    foreach($id in $before.Keys){if($after.ContainsKey($id)){$other+=$after[$id]-$before[$id]}}
    "worker $i seconds $elapsed otherCores $($other/$elapsed)"|Tee-Object -Variable activity
    $activity|Add-Content $log -Encoding ascii
    if($clock.Elapsed.TotalSeconds -gt $Limit){throw 'time limit'}
}
