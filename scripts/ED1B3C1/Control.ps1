param([string]$Output='artifacts/ed3c1/control',[string]$Revision='5ab4c61')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory $Output).FullName
$owner='experiments/Environmental.Dynamics'
git archive --format=zip --output "$dir/src.zip" $Revision -- Directory.Build.props global.json $owner examples/Environmental.Dynamics.Sample
if($LASTEXITCODE){throw 'export'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$dir/src.zip",$dir)
git rev-parse $Revision
Copy-Item "$owner.Tests/InventoryRegression.cs" $dir
'InventoryRegression.Run(true);'|Set-Content "$dir/Program.cs"
@'
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
<ItemGroup>
<Compile Include="Program.cs;InventoryRegression.cs"/>
<ProjectReference Include="experiments/Environmental.Dynamics/Dynamics.csproj"/>
</ItemGroup>
</Project>
'@|Set-Content "$dir/Comparison.csproj"
dotnet run --project "$dir/Comparison.csproj" -c Release
if($LASTEXITCODE){throw 'control'}
dotnet run --project "$dir/examples/Environmental.Dynamics.Sample" -c Release -- "$dir/frames.json"
if($LASTEXITCODE){throw 'sample'}
