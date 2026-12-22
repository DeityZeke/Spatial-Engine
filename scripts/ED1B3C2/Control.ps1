param([string]$Revision='b5699e6',[string]$Output='artifacts/ed3c2/control')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$dir=(New-Item -ItemType Directory $Output).FullName
git rev-parse $Revision
git archive --format=zip --output "$dir/src.zip" $Revision -- Directory.Build.props global.json experiments/Environmental.Dynamics
if($LASTEXITCODE){throw 'archive'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$dir/src.zip",$dir)
Copy-Item experiments/Environmental.Dynamics.Tests/Depletion.cs $dir
'Depletion.Run(true);'|Set-Content "$dir/Program.cs"
@'
<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><OutputType>Exe</OutputType><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
<ItemGroup>
<Compile Include="Program.cs;Depletion.cs"/>
<ProjectReference Include="experiments/Environmental.Dynamics/Dynamics.csproj"/>
</ItemGroup>
</Project>
'@|Set-Content "$dir/Comparison.csproj"
dotnet run --project "$dir/Comparison.csproj" -c Release
if($LASTEXITCODE){throw 'control'}
