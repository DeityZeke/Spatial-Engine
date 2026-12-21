$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/../.."
$base='138b5e3eed4973a8909465b5ddb254f3b090a840'
git diff --exit-code $base -- src/Spatial.Core src/Spatial.Core.Next src/Spatial.Thermal experiments/Architecture.1B/Math.cs
if($LASTEXITCODE){throw 'Inputs differ from reviewed sources'}
$dir=(New-Item -Force -ItemType Directory artifacts/ar1c/build).FullName
function Write-Generated([string]$Name,[string]$Body){
    [IO.File]::WriteAllText("$dir/$Name",$Body,[Text.UTF8Encoding]::new($false))
}
$records=foreach($f in Get-ChildItem src/Spatial.Thermal/Room*.cs){
    $s=[IO.File]::ReadAllText($f.FullName).Replace("`r","")
    if($f.Name -eq 'RoomObservation.cs'){
        $s="namespace SpatialLab.Thermal;`n"+$s.Substring($s.IndexOf('internal sealed class RoomFlow')).Split([string[]]@('internal readonly record struct RoomCell'),[StringSplitOptions]::None)[0]
    }
    $s=$s.Replace('namespace SpatialLab.Thermal;', 'namespace SpatialLab.Pilot;').Replace('OccupancyView','Page')
    if($f.Name -eq 'RoomHeat.cs'){
        $s=$s.Replace('var l=view.Lattice;',@'
if(view.Kind!=Lane.A && view.Kind!=Lane.Clone) return view.Read(p).Require();
        return Original(view.Core,p);
    }

    internal ulong Original(OccupancyView view,RoomPoint p)
    {
        var l=view.Lattice;
'@)
        if(!$s.Contains('return Original(')){throw 'Material boundary'}
    }
    Write-Generated $f.Name ("#pragma warning disable CS0649 // optional stock diagnostics`n"+$s)
    [pscustomobject]@{file=$f.Name;gitBlob=(git rev-parse "${base}:src/Spatial.Thermal/$($f.Name)");original=(Get-FileHash $f.FullName).Hash;generated=(Get-FileHash "$dir/$($f.Name)").Hash}
}
$records | Export-Csv -NoTypeInformation "$dir/sources.csv"
# Use the same chronological driver for the unmodified installed binary.
$driver=[IO.File]::ReadAllText("$PSScriptRoot/Trial.cs")
Write-Generated Stock.cs $driver.Replace('class Trial','class Stock').Replace('SpatialLab.Pilot.','SpatialLab.Thermal.').Replace('.ViewArg','.Core')
Write-Generated Pilot.csproj @'
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <!-- Use existing friend grants only inside this private, isolated build. -->
    <AssemblyName>Spatial.Benchmarks</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <Compile Include="../../../experiments/Architecture.1C/*.cs" />
    <Compile Include="../../../experiments/Architecture.1B/Math.cs" />
    <ProjectReference Include="../../../src/Spatial.Thermal/Spatial.Thermal.csproj" />
    <ProjectReference Include="../../../src/Spatial.Core.Next/Spatial.Core.Next.csproj" />
  </ItemGroup>
</Project>
'@
dotnet build "$dir/Pilot.csproj" -c Release
if($LASTEXITCODE){throw 'Build'}
$deploy=foreach($id in 'Spatial.Core','Spatial.Core.Next','Spatial.Thermal'){
    $file="$id.dll"
    $hash=(Get-FileHash "src/$id/bin/Release/net11.0/$file").Hash
    if($hash -ne (Get-FileHash "$dir/bin/Release/net11.0/$file").Hash){throw "Wrong dependency $id"}
    [pscustomobject]@{assembly=$id;sha256=$hash}
}
$deploy | Export-Csv -NoTypeInformation "$dir/release.csv"
