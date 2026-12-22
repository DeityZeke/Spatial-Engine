param([string]$Output='artifacts/ed3c2/measure',[string]$Revision='99140e8',[switch]$BuildOnly,[switch]$Execute, [int]$Limit=1800)
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$run=if($Execute){(Resolve-Path $Output).Path}else{(New-Item -ItemType Directory $Output).FullName}
$owner='experiments/Environmental.Dynamics'
Add-Type -AssemblyName System.IO.Compression.FileSystem

$env:DOTNET_GCHeapHardLimit='80000000'
if(!$Execute){
$paths=[ordered]@{Legacy='6593d58';Previous='b5699e6';Candidate=$Revision}
dotnet --version|Set-Content "$run/sdk.txt" -Encoding ascii
foreach($class in $paths.Keys){
    $rev=$paths[$class]
    $sha=git rev-parse $rev
    if($LASTEXITCODE){throw 'revision'}
    "$class $sha"|Add-Content "$run/revisions.txt" -Encoding ascii
    git ls-tree $sha -- "$owner/Inventory.cs" "$owner/SectionGrid.cs" "$owner/ScalarFlux.cs"|Add-Content "$run/revisions.txt" -Encoding ascii
    git archive --format=zip --output "$run/$class.zip" $sha -- Directory.Build.props global.json $owner
    if($LASTEXITCODE){throw 'export'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$run/$class.zip","$run/$class")
    $alias=$class.ToLowerInvariant()
    $prefix="namespace $class;`n"
    if($class -ne 'Candidate'){
        $prefix="extern alias $alias;`n"+$prefix
        foreach($symbol in 'SectionGrid','Movement','Scalar','Scheme','Inventory','InventoryProfile','Episode','ExchangeKind'){
            $prefix+="using $symbol = ${alias}::$symbol;`n"
        }
        $project="$run/$class/$owner/Dynamics.csproj"
        [IO.File]::WriteAllText($project,([IO.File]::ReadAllText($project).Replace('<ItemGroup>',"<PropertyGroup><AssemblyName>$class</AssemblyName></PropertyGroup><ItemGroup>")))
    }
    [IO.File]::WriteAllText("$run/$class.cs",$prefix+[IO.File]::ReadAllText("$PSScriptRoot/Lane.cs"))
}
# Strip only arithmetic in disposable probes. The actual assemblies and
# every timed Inventory.Advance retain all their authorization checks.
$source=[IO.File]::ReadAllText("$run/Candidate/$owner/Inventory.cs")
function Get-ProbeMethod([string]$Name){
    $match=[regex]::Match($source,"(?ms)^    (?:static double|void) $Name\(.*?^    }")
    if(!$match.Success){throw $Name}
    $match.Value
}
$methods=@((Get-ProbeMethod 'Accumulate'),(Get-ProbeMethod 'Residual'))
foreach($kind in 'Plain','Checked','Stable','Both'){
    $body=(Get-ProbeMethod 'Exchange').Replace('void Exchange(',"void $kind(")
    if($kind -in 'Plain','Stable'){
        $body=$body.Replace('double change=c*Plan.Volume-mass;','').Replace('Residual(e.Release?change:-change,amount);','').Replace('if(finite)Residual(e.Release?store[i]-held:held-store[i],amount);','').Replace('else external=','if(!finite)external=')
        if($body.Contains('Residual(')){throw 'validation probe'}
    }
    if($kind -in 'Plain','Checked'){
        $body=$body.Replace('double grossCarry=0,externalCarry=0;','').Replace('external=Accumulate(external,amount,ref externalCarry);','external+=amount;').Replace('gross=Accumulate(gross,amount,ref grossCarry);','gross+=amount;')
        if($body.Contains('Accumulate(')){throw 'sum probe'}
    }
    $methods+=$body
}
[IO.File]::WriteAllText("$run/Attribution.cs",([IO.File]::ReadAllText("$PSScriptRoot/Attribution.cs").Replace('// GENERATED METHODS',($methods -join "`n"))))
Copy-Item "$run/Candidate/global.json","$run/Candidate/Directory.Build.props","$PSScriptRoot/Measure.cs" -Destination $run
[IO.File]::WriteAllText("$run/Comparison.csproj",@'
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems><InvariantGlobalization>true</InvariantGlobalization></PropertyGroup>
<ItemGroup>
<Compile Include="Attribution.cs;Measure.cs;Legacy.cs;Previous.cs;Candidate.cs"/>
<ProjectReference Include="Legacy/experiments/Environmental.Dynamics/Dynamics.csproj" Aliases="legacy"/>
<ProjectReference Include="Previous/experiments/Environmental.Dynamics/Dynamics.csproj" Aliases="previous"/>
<ProjectReference Include="Candidate/experiments/Environmental.Dynamics/Dynamics.csproj"/>
</ItemGroup>
</Project>
'@)
dotnet build "$run/Comparison.csproj" -c Release
if($LASTEXITCODE){throw 'build'}
dotnet "$run/bin/Release/net11.0/Comparison.dll" schedule|Set-Content "$run/schedule.csv" -Encoding ascii
if($LASTEXITCODE){throw 'schedule'}
& "$PSScriptRoot/Order.ps1" -Dir $run |Tee-Object -Variable order
$order|Set-Content "$run/order.txt" -Encoding ascii
dotnet "$run/bin/Release/net11.0/Comparison.dll" 0|Set-Content "$run/checks.txt" -Encoding ascii
if($LASTEXITCODE){throw 'workload check'}
}
if($BuildOnly){return}
if(Test-Path "$run/w1.csv"){throw 'use a new directory'}
& "$PSScriptRoot/Order.ps1" -Dir $run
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
& "$PSScriptRoot/Order.ps1" -Dir $run -Actual|Set-Content "$run/confirmed.txt" -Encoding ascii
