[CmdletBinding()]
param([string] $Output='docs/evidence/r2.4/geometry-partitions.json')
$ErrorActionPreference='Stop'
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$fixture=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath('artifacts/r2.4-partition-consumer')
$wind=(Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
[IO.Directory]::CreateDirectory($fixture) | Out-Null
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
Copy-Item -LiteralPath examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj -Destination "$fixture/Partition.csproj" -Force
[IO.File]::WriteAllText("$fixture/Program.cs", @'
using System.Diagnostics;
using System.Numerics;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Wind;

const int count = 10_000, steps = 8;
int partition = int.Parse(args[0]);
bool interleaved = args[1] == "interleaved";
var lattice = new DomainLattice(7, 7, 7, 7);
var values = new Vector2[32 * 32];
Vector2[] axes = [new(8, 0), new(0, 8), new(-8, 0), new(0, -8)];
for (int z = 0; z < 32; z++)
for (int x = 0; x < 32; x++)
{
    int a = (x + 31) & 31, b = (z + 31) & 31;
    values[z * 32 + x] = axes[interleaved ? (a + b * 3) % 4 : a / 8] * (1 + (a + b) % 3 * .25f);
}
var field = new WindField(lattice, WindSource.FromTexture(new(32, 32, values), new(32, 32, default), WindInterpolation.Nearest), 7);
var world = new OccupancyWorld(lattice);
for (int y = 0; y < 8; y++)
for (int z = 4; z < 28; z++) world.StageCell(new(7, y, z), true);
var shelter = new WindShelter(field, world.Publish(), new(24, 5, 7), new(.25f));
var steering = new WindDirectional(shelter, new(12, 4, 5, 7, Vertical: true), new(.55f));
int side = 1 << (partition - 2), heights = side / 8;
var coverage = new WindDirectionalCoverage(default, side, heights, side);
var bounds = new DomainBounds(default, new(32, 4, 32));
var start = new DomainPoint[count];
WindAdvection.Initialize(start, bounds, 941);
var expected = start.ToArray();
var positions = start.ToArray();
var cold = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, side * side * heights, WindDirectionBinding.PerCell);
WindDirectionalWork work = default;
for (int step = 0; step < steps; step++)
{
    WindAdvection.AdvanceDirectional(expected, steering, bounds, step / 60d, 1d / 60);
    cold.TryBind(steering, coverage, partition, step / 60d, out _);
    WindAdvection.AdvanceDirectionalTracked(positions, steering, bounds, step / 60d, 1d / 60, cold, ref work);
}
if (!expected.AsSpan().SequenceEqual(positions)) throw new InvalidOperationException("Exact partition proof differs.");
ulong proof = 14695981039346656037UL;
foreach (var p in positions)
{
    proof = (proof ^ (ulong)BitConverter.DoubleToInt64Bits(p.X)) * 1099511628211UL;
    proof = (proof ^ (ulong)BitConverter.DoubleToInt64Bits(p.Y)) * 1099511628211UL;
    proof = (proof ^ (ulong)BitConverter.DoubleToInt64Bits(p.Z)) * 1099511628211UL;
}
var replay = new double[5];
var first = new double[5];
for (int trial = -2; trial < replay.Length; trial++)
{
    start.CopyTo(positions, 0);
    long begin = Stopwatch.GetTimestamp(), firstTicks = 0;
    var cache = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, cold.Capacity, WindDirectionBinding.PerCell);
    for (int step = 0; step < steps; step++)
    {
        cache.TryBind(steering, coverage, partition, step / 60d, out _);
        WindAdvection.AdvanceDirectional(positions, steering, bounds, step / 60d, 1d / 60, cache);
        if (step == 0) firstTicks = Stopwatch.GetTimestamp() - begin;
    }
    long elapsed = Stopwatch.GetTimestamp() - begin;
    if (!expected.AsSpan().SequenceEqual(positions)) throw new InvalidOperationException("Timed partition proof differs.");
    if (trial < 0) continue;
    first[trial] = firstTicks * (1e9 / Stopwatch.Frequency);
    replay[trial] = elapsed * (1e9 / Stopwatch.Frequency) / steps;
}
Console.WriteLine(JsonSerializer.Serialize(new { Scene = args[1], Partition = partition, BackingBytes = cold.BackingBytes,
    cold.PreparedCount, Proof = proof.ToString("X16"), work.Rays, work.DirectionReplacements, work.Hits, FirstNs = first, NsPerStep = replay }));
'@)
dotnet build "$fixture/Partition.csproj" -c Release --nologo "-p:SpatialWindBinaryDirectory=$wind" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable
if ($LASTEXITCODE) { throw 'Partition fixture build failed.' }
$before=$env:DOTNET_TieredCompilation
try {
    $env:DOTNET_TieredCompilation='0'
    $workers=@(for($run=0;$run -lt 3;$run++) {
        foreach($scene in 'coherent','interleaved') {
            $depths=if($run % 2 -eq 0) { 5,7 } else { 7,5 }
            foreach($depth in $depths) {
                $data=& dotnet "$fixture/bin/Release/net11.0/Partition.dll" $depth $scene
                if ($LASTEXITCODE) { throw "Partition worker failed at $scene/$depth." }
                [pscustomobject]@{ Run=$run + 1; Data=($data | ConvertFrom-Json) }
            }
        }
    })
    foreach($group in $workers | Group-Object { $_.Data.Scene }) {
        if (@($group.Group.Data.Proof | Sort-Object -Unique).Count -ne 1) { throw "Unmatched partition proof $($group.Name)." }
    }
    $record=[ordered]@{ RuntimeMode='TieringOff'; CoreSha256=(Get-FileHash -LiteralPath "$wind/Spatial.Core.dll").Hash;
        WindSha256=(Get-FileHash -LiteralPath "$wind/Spatial.Wind.dll").Hash; Workers=$workers }
    [IO.File]::WriteAllText($out, (($record | ConvertTo-Json -Depth 10) + [char]10))
} finally { $env:DOTNET_TieredCompilation=$before }
