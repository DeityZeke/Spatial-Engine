param([string]$Output='artifacts/pwed0a/exchange')
# Isolated source control only. Nothing here is included by either client.
$ErrorActionPreference='Stop'
$dest=(New-Item -ItemType Directory $Output).FullName
git show 6593d58:src/Spatial.Thermal/LayeredAir.cs | Set-Content "$dest/Old.cs" -Encoding UTF8
if($LASTEXITCODE){throw 'Historical source unavailable'}
Copy-Item experiments/Environmental.Dynamics/HeatPair.cs $dest
'<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net11.0</TargetFramework><ImplicitUsings>enable</ImplicitUsings></PropertyGroup></Project>' | Set-Content "$dest/Compare.csproj"
@'
using SpatialLab.Thermal;
using Dynamics.Energy;
using static System.Diagnostics.Stopwatch;

static HeatBalance History(bool old)
{
    if(old)
    {
        var client=new LayeredAir(new(234,234),new(283.15,283.15));
        for(int i=0;i<36000;i++)client.Advance(100,i<12000?8000:i<18000?3000:0);
        var s=client.State;
        return new(s.LowerK,s.UpperK,s.SuppliedJ,s.AmbientJ,s.ToLowerJ);
    }
    var pair=new HeatPair(282204,282204,160,105,135);
    HeatBalance current=new(283.15,283.15);
    for(int i=0;i<36000;i++)
    {
        double watts=i<12000?8000:i<18000?3000:0;
        current=pair.Step(current,.1,.22*watts,.78*watts,283.15);
    }
    return current;
}
foreach(bool old in new[]{true,false})Console.WriteLine($"old={old} {History(old)}");
if(History(true)!=History(false))throw new InvalidDataException();
for(int i=0;i<12;i++)History(i%2==0);
foreach(bool old in new[]{true,false,false,true,true,false})
{
    long alloc=GC.GetAllocatedBytesForCurrentThread(),start=GetTimestamp();
    double sum=0;
    for(int j=0;j<32;j++)sum+=History(old).A;
    var elapsed=GetElapsedTime(start);
    long bytes=GC.GetAllocatedBytesForCurrentThread()-alloc;
    Console.WriteLine($"old={old} histories=32 ms={elapsed.TotalMilliseconds} nsPerInterval={elapsed.TotalNanoseconds/(32*36000)} bytes={bytes} sum={sum}");
}
'@ | Set-Content "$dest/Program.cs"
dotnet run --project $dest -c Release
if($LASTEXITCODE){throw 'comparison failed'}
