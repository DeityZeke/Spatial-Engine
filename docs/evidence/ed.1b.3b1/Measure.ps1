# Run from the corrective checkpoint with recovered 3A controls available.
param([string]$Output='artifacts/ed13b1-run',[string]$Base='artifacts/ed13b/baseline')
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../../.."
$run=(New-Item -ItemType Directory -Path $Output).FullName
$owner='experiments/Environmental.Dynamics'
$check=$owner+'.Check'
$history=(Resolve-Path "$Base/experiments").Path
git archive --format=zip --output "$run/control.zip" bb9680a -- $owner
if($LASTEXITCODE){throw 'export'}
Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::ExtractToDirectory("$run/control.zip","$run/control")
$old="$run/control/$owner"

# The original comparison invoked 3A's nested Slice.Field. 3B moved Field
# to assembly scope and made Diffuse private. Expose only this test call.
[IO.File]::WriteAllText("$old/Probe.cs",@'
sealed partial class Slice
{
    internal void MeasureDiffusion(double[] v,Field f,double dt,ref Ledger l)=>Diffuse(v,f,dt,ref l);
}
'@)
$ops=[IO.File]::ReadAllText("$check/OperatorTiming.cs").Replace('Old.Field.','immediate::Field.').Replace('b.Diffuse(','b.MeasureDiffusion(')
[IO.File]::WriteAllText("$run/OperatorTiming.cs",$ops)
[IO.File]::WriteAllText("$run/Probe.targets",@'
<Project>
  <ItemGroup Condition="'$(MSBuildProjectName)' == 'Comparison'">
    <Compile Remove="OperatorTiming.cs" />
    <Compile Include="$(MSBuildThisFileDirectory)OperatorTiming.cs" />
  </ItemGroup>
</Project>
'@)
dotnet build $check -c Release --artifacts-path "$run/build" "-p:D=$old" "-p:HistoryRoot=$history" "-p:CustomAfterMicrosoftCommonTargets=$run/Probe.targets"
if($LASTEXITCODE){throw 'comparison build'}
$exe="$run/build/bin/Comparison/release/Comparison.dll"
$runner=[IO.File]::ReadAllText("$check/Timing.ps1").Replace('$PSScriptRoot/bin/Release/net11.0/Comparison.dll',$exe)
[IO.File]::WriteAllText("$run/Timing.ps1",$runner)
powershell -NoProfile -ExecutionPolicy Bypass -File "$run/Timing.ps1" -OutDir "$run/timing"
if($LASTEXITCODE){throw 'timing'}
dotnet $exe analyze "$run/timing"
if($LASTEXITCODE){throw 'analysis'}
