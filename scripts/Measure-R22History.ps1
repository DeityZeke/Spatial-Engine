[CmdletBinding()]
param([string] $Output='docs/evidence/r2.2/shelter-history.json', [switch] $Directional)
$ErrorActionPreference='Stop'
$assembly=(Resolve-Path 'src/Spatial.Wind/bin/Release/net11.0').Path
$out=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
$fixture=$ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath('artifacts/r2.2-history-consumer')
[IO.Directory]::CreateDirectory($fixture) | Out-Null
[IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out)) | Out-Null
Copy-Item -LiteralPath examples/Spatial.Wind.Sample/Spatial.Wind.Sample.csproj -Destination "$fixture/History.csproj" -Force
[IO.File]::WriteAllText("$fixture/Program.cs", @'
using System.Numerics;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Wind;

Console.WriteLine(JsonSerializer.Serialize(Enum.GetValues<OccupancyProfile>().Select(profile => new
{
    Profile = profile.ToString(),
    Trials = Enumerable.Range(0, 5).Select(_ => Run(profile, args.Contains("--directional"))).ToArray()
}).ToArray()));

static object Run(OccupancyProfile profile, bool directional)
{
    const int publications = 32;
    var lattice = new DomainLattice(9, 7, 7, 7);
    var world = new OccupancyWorld(lattice, profile);
    var wind = new WindField(lattice, WindSource.Constant(Vector3.UnitX), 3);
    var retained = new WindShelter?[publications];
    var steering = directional ? new WindDirectional?[publications] : null;
    var geometry = new WindShelterGeometry(24, 5, 9);
    for (int z = 4; z < 28; z++)
    for (int y = 0; y < 4; y++) Stage(y, z, OccupancyAuthority.Occupied);
    world.Publish();
    long allocated = GC.GetAllocatedBytesForCurrentThread();
    for (int i = 0; i < publications; i++)
    {
        bool closed = i % 2 == 1;
        for (int z = 12; z < 16; z++)
        for (int y = 0; y < 4; y++) Stage(y, z, closed ? OccupancyAuthority.Occupied : OccupancyAuthority.Empty);
        retained[i] = new(wind, world.Publish(), geometry, new(.25f));
        if (steering is not null) steering[i] = new(retained[i]!, new(12, 4, 5, 9, Vertical: true), new(.55f));
    }
    long publicationAndContextAllocBytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
    for (int i = 0; i < publications; i++)
        if ((steering is null ? retained[i]!.Sample(new(12, 2, 14), 0) : steering[i]!.Sample(new(12, 2, 14), 0).Shelter)
            .Evidence.HasObstacle != (i % 2 == 1))
            throw new InvalidOperationException("Historical door sequence differs.");
    long liveWithHistory = GC.GetTotalMemory(true);
    Array.Clear(retained, 0, publications - 1);
    if (steering is not null) Array.Clear(steering, 0, publications - 1);
    long liveCurrent = GC.GetTotalMemory(true);
    GC.KeepAlive(retained);
    GC.KeepAlive(steering);
    GC.KeepAlive(world);
    return new { Publications = publications, HistoricalContextsReleased = publications - 1, DirectionalContexts = steering?.Length ?? 0,
        PublicationAndContextAllocBytes = publicationAndContextAllocBytes, RetainedManagedDeltaBytes = liveWithHistory - liveCurrent };

    void Stage(int y, int z, OccupancyAuthority authority) =>
        world.StageRegion(lattice.ResolveFinest(new(28, 4 * y, 4 * z), 7), authority);
}
'@)
dotnet build "$fixture/History.csproj" -c Release --nologo "-p:SpatialWindBinaryDirectory=$assembly" -p:TargetFramework=net11.0 -p:ImplicitUsings=enable -p:Nullable=enable
if ($LASTEXITCODE) { throw 'History fixture build failed.' }
$argumentList = @()
if ($Directional) { $argumentList += '--directional' }
$record = & dotnet "$fixture/bin/Release/net11.0/History.dll" @argumentList
if ($LASTEXITCODE) { throw 'History fixture failed.' }
$results = $record | ConvertFrom-Json
if ($Directional -and @($results | ForEach-Object Trials | Where-Object DirectionalContexts -ne 32).Count) {
    throw 'The history process did not retain directional contexts.'
}
[IO.File]::WriteAllText($out, ((ConvertTo-Json -InputObject @($results) -Depth 8) + [char]10))
