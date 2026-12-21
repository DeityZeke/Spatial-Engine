# Run from repository root after disconnecting the experimental driver.
$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
git diff --exit-code 138b5e3 -- src games experiments/Environmental.Island docs/evidence/ed.0
if($LASTEXITCODE){throw 'Stock files changed'}
$dir=(New-Item -ItemType Directory -Force artifacts/ar1c/rollback).FullName
@'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <AssemblyName>Spatial.Benchmarks</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="../../../src/Spatial.Thermal/Spatial.Thermal.csproj" />
  </ItemGroup>
</Project>
'@|Set-Content "$dir/Original.csproj" -Encoding ascii
@'
using SpatialLab;
using SpatialLab.Thermal;
var w=new OccupancyWorld(new(4,4,4,4));
w.StageCell(new(7,7,7),true);
var first=w.Publish();
w.StageCell(new(1,1,1),true);
var second=w.Publish();
var h=new RoomHeat(4,default,new(32,32,32),first,finest:4,start:23);
h.Heater(1,new(5,5,5),80);
h.Advance(.125);
h.Replace(second);
h.Advance(.125);
h.Remove(1);
h.Replace(first);
h.Advance(.125);
h.VerifyConnections();
var before=h.Publish();
w.StageRegion(w.Lattice.ResolveFinest(default,2),OccupancyAuthority.Unavailable);
try {h.Replace(w.Publish());throw new Exception("Gap accepted");}
catch(InvalidOperationException e) when(e.Message=="Unknown block"){}
if(!h.Publish().Cells.SequenceEqual(before.Cells) || h.Count!=134 || h.Input!=20 ||
   h.Steps!=3 || Math.Abs(h.Residual)>h.Tolerance) throw new Exception("Rollback");
Console.WriteLine($"{h.Count} cells, {h.Steps} steps, {h.Energy:R} J, input {h.Input:R}, imported {h.Imported:R}, exported {h.Exported:R}, residual {h.Residual:R}");
foreach(var a in AppDomain.CurrentDomain.GetAssemblies().Where(a=>a.GetName().Name!.StartsWith("Spatial")))
{
    Console.WriteLine(a.FullName);
    if(a.GetName().Name is not ("Spatial.Core" or "Spatial.Thermal" or "Spatial.Benchmarks"))
        throw new Exception("Unexpected dependency");
}
'@|Set-Content "$dir/Program.cs" -Encoding ascii
dotnet run --project "$dir/Original.csproj" -c Release
if($LASTEXITCODE){throw 'Historical control'}
$files=Get-ChildItem "$dir/bin/Release/net11.0/*.dll"
if($files.Count -ne 3){throw 'Unexpected rollback dependencies'}
Get-FileHash $files.FullName|ForEach-Object {"$($_.Hash) $([IO.Path]::GetFileName($_.Path))"}
