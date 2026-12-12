[CmdletBinding()]
param([string] $Output='docs/evidence/r2.1/retained-membership.csv')
$ErrorActionPreference='Stop'
$root=(Get-Location).Path
$scratch=Join-Path $root 'artifacts/r2.1-membership'
[IO.Directory]::CreateDirectory($scratch) | Out-Null
$directory=(Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
$project=Join-Path $scratch 'Spatial.Wind.Sample.csproj'
Copy-Item -LiteralPath 'examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj' -Destination $project -Force
$code=@'
using System.Diagnostics;
using System.Globalization;
using SpatialLab;
using SpatialLab.Wind;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
const int count = 100_000, passes = 16;
var lattice = new DomainLattice(30, 8, 4, 8);
var field = new WindField(lattice, WindSource.Constant(default), 5);
var box = new DomainBounds(new(-256, 0, -256), new(0, 16, 0));
var cache = new WindRegionSampler(WindPreparationMode.Sparse, 1);
cache.TryPrepare(field, WindRegion.WholeRoot(-1, -1, 5), 0);
var initial = new DomainPoint[count];
WindAdvection.Initialize(initial, box, 81);
var keys = initial.Select(Index).ToArray();
var output = new long[count];
Console.WriteLine("Mode,Scenario,Size,FirstPassChanges,KeyBytes,AllocationPerPass,MedianNsPerPosition,MinNsPerPosition,MaxNsPerPosition");
foreach (var (name, offset) in new (string, float)[] { ("stationary", 0), ("small-motion", .2f), ("cross-cell", 12) })
{
    var moved = initial.ToArray();
    WindAdvection.AdvanceUniform(moved, new(offset, 0, -offset), box, 1);
    var expected = moved.Select(Index).ToArray();
    var changes = expected.Where((key, i) => key != keys[i]).Count();
    foreach (bool retain in new[] { false, true })
    {
        var durations = new double[7];
        long allocation = 0;
        for (int sample = -3; sample < durations.Length; sample++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            if (retain)
                for (int pass = 0; pass < passes; pass++)
                for (int i = 0; i < moved.Length; i++)
                {
                    var p = moved[i];
                    long key = keys[i];
                    double x = -256 + (key & 31) * 8, z = -256 + (key >> 5) * 8;
                    output[i] = p.X >= x && p.X < x + 8 && p.Z >= z && p.Z < z + 8 ? key : Index(p);
                }
            else
                for (int pass = 0; pass < passes; pass++)
                for (int i = 0; i < moved.Length; i++) output[i] = Index(moved[i]);
            double ns = Stopwatch.GetElapsedTime(start).TotalNanoseconds / (count * passes);
            long spent = GC.GetAllocatedBytesForCurrentThread() - before;
            if (!output.AsSpan().SequenceEqual(expected)) throw new InvalidOperationException("Membership parity failed.");
            if (sample < 0) continue;
            durations[sample] = ns;
            allocation += spent;
        }
        Array.Sort(durations);
        Console.WriteLine($"{(retain ? "retained" : "recompute")},{name},{count},{changes},{(retain ? 8L * count : 0)},{allocation / (double)(passes * durations.Length)},{durations[3]},{durations[0]},{durations[^1]}");
    }
}
long Index(DomainPoint position) => cache.TryGetLocalIndex(position, out long key)
    ? key : throw new InvalidOperationException("Fixture position left the known root.");
'@
[IO.File]::WriteAllText((Join-Path $scratch 'Program.cs'), $code)
dotnet build $project -c Release --nologo "-p:SpatialWindBinaryDirectory=$directory" -p:TargetFramework=net11.0
if ($LASTEXITCODE) { throw 'Membership diagnostic build failed.' }
$dll=Join-Path $scratch 'bin/Release/net11.0/Spatial.Wind.Sample.dll'
$saved=$env:DOTNET_TieredCompilation
try {
    $env:DOTNET_TieredCompilation='0'
    $records=@(& dotnet $dll)
    if ($LASTEXITCODE -or $records.Count -ne 7) { throw 'Membership diagnostic failed.' }
    $path=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
    [IO.File]::WriteAllText($path, (($records -join [char]10) + [char]10))
} finally { $env:DOTNET_TieredCompilation=$saved }
