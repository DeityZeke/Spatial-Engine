param([string]$Out='artifacts/reg1-check')
$ErrorActionPreference='Stop'
$root=(Get-Item $Out).FullName
foreach($id in 'H0','H2','P'){
    $dir=(New-Item -ItemType Directory -Force "$root/$id/proof").FullName
    Copy-Item "$PSScriptRoot/Proof.cs" $dir
    @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><OutputType>Exe</OutputType></PropertyGroup>
  <ItemGroup>
    <Reference Include="Spatial.Smoke"><HintPath>../scripts/Consolidation1B/bin/Release/net11.0/Spatial.Smoke.dll</HintPath></Reference>
    <Reference Include="Spatial.Core"><HintPath>../scripts/Consolidation1B/bin/Release/net11.0/Spatial.Core.dll</HintPath></Reference>
  </ItemGroup>
</Project>
'@|Set-Content "$dir/Proof.csproj"
    dotnet build $dir -c Release --nologo > "$dir/build.log"
    if($LASTEXITCODE){Get-Content "$dir/build.log" -Tail 10;throw $id}
    dotnet "$dir/bin/Release/net11.0/Proof.dll" | Set-Content "$root/$id-proof.csv" -Encoding ASCII
    if($LASTEXITCODE -or (Get-Content "$root/$id-proof.csv").Count -ne 120){throw $id}
    if((Get-FileHash "$root/$id-proof.csv").Hash -ne (Get-FileHash "$root/H0-proof.csv").Hash){throw "Different $id"}
}
'PASS 120 per-step checks and seven ordered face scans on H0, H2 and P'
