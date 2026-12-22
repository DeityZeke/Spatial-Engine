param([string]$Output='artifacts/ar1d3a/probes')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$env:DOTNET_GCHeapHardLimit='80000000'
$dest=(New-Item -ItemType Directory $Output).FullName
$timer=[Diagnostics.Stopwatch]::StartNew()
Add-Type -AssemblyName System.IO.Compression.FileSystem
git archive --format zip -o "$dest/control.zip" ddd5f93 -- global.json Directory.Build.props src/Spatial.Core.Next experiments/Environmental.Dynamics
if($LASTEXITCODE){throw 'export'}
[IO.Compression.ZipFile]::ExtractToDirectory("$dest/control.zip",$dest)
Push-Location $dest
try{
    $project='src/Spatial.Core.Next'
    dotnet build $project -c Release > missing.log
    if(!$LASTEXITCODE -or !(Select-String 'CS2001.*CellRayStepper.cs' missing.log)){throw 'unexpected Next build result'}
    git -C "$PSScriptRoot/../.." archive --format zip -o "$dest/stepper.zip" ddd5f93 -- src/Spatial.Core/CellRayStepper.cs
    if($LASTEXITCODE){throw 'stepper export'}
    [IO.Compression.ZipFile]::ExtractToDirectory("$dest/stepper.zip",$dest)
    dotnet build $project -c Release > isolated.log
    if($LASTEXITCODE){throw 'Next with stepper'}
    foreach($name in 'Directory','Precision'){
        New-Item -ItemType Directory $name|Out-Null
        Copy-Item "$PSScriptRoot/$name.cs" "$name/Program.cs"
        $link=if($name -eq 'Directory'){
            Copy-Item "$project/bin/Release/net11.0/Spatial.Core.Next.dll" $name
            '<Reference Include="Spatial.Core.Next"><HintPath>Spatial.Core.Next.dll</HintPath></Reference>'
        }else{'<ProjectReference Include="../experiments/Environmental.Dynamics/Dynamics.csproj"/>'}
        "<Project Sdk='Microsoft.NET.Sdk'><PropertyGroup><OutputType>Exe</OutputType><AssemblyName>Comparison</AssemblyName></PropertyGroup><ItemGroup>$link</ItemGroup></Project>"|Set-Content "$name/Comparison.csproj"
        dotnet build $name -c Release > "$name.log"
        if($LASTEXITCODE){throw "$name build"}
        dotnet "$name/bin/Release/net11.0/Comparison.dll" |Set-Content "$name.csv" -Encoding ascii
        if($LASTEXITCODE){throw "$name probe"}
    }
    "Expected CS2001 Next alone. Linked source build and Next-only binary client passed. Precision client ran against unchanged ED. Capped at 2 GiB. Elapsed seconds $($timer.Elapsed.TotalSeconds)"|Set-Content probes.txt -Encoding ascii
}finally{Pop-Location}
