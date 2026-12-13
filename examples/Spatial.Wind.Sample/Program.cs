using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

var lattice = new DomainLattice(30, 6, 4, 6);
var texture = new WindTexture(2, 2, [new(0, 0), new(8, -4), new(0, 4), new(8, 0)]);
var source = WindSource.FromTexture(texture, new(64, 64, new(1, 0)), WindInterpolation.Bilinear);
var coarse = new WindField(lattice, source, 3);
DomainPoint location = new(-62, 0, 7);
CellAddress address = lattice.Resolve(location, 9);
const double time = 1;

var continuous = coarse.SampleSource(location, time);
var logical = coarse.SampleAtCenter(address, time);
var held = coarse.EvaluateAtCenter(address, time);
Ensure(continuous == new Vector3(.25f, 0, .75f), "authored continuous sample");
Ensure(coarse.Evaluate(location, time) == held && logical != held, "discrete policy on a fine address");

var revised = coarse;
foreach (int depth in new[] { 9, 5, 3 })
{
    revised = revised.WithEvaluationDepth(depth);
    Ensure(ReferenceEquals(revised.Source.TextureBacking, texture), "texture identity");
    Ensure(revised.SampleSource(location, time) == continuous, "independent direct sampling");
    Console.WriteLine($"Depth {depth}, discrete velocity {revised.Evaluate(location, time)}, payload {texture.PayloadBytes} B");
}
Ensure(revised.EvaluateAtCenter(address, time) == held && coarse.EvaluationDepth == 3, "retained configuration");

Span<DomainPoint> points = stackalloc DomainPoint[2] { location, new(3, 0, 7) };
Span<Vector3> results = stackalloc Vector3[2];
revised.SamplePositions(points, time, results, WindSampling.Discrete);
Ensure(results[0] == held && results[1] == revised.Evaluate(points[1], time), "caller-owned bulk output");
Ensure(revised.SampleRootSlice(address.Root, 30, 0, 0, time, results).Total == (1L << 60), "bounded wide slice");

var region = WindRegion.WholeRoot(address.Root.X, address.Root.Z, coarse.EvaluationDepth);
var prepared = new WindRegionSampler(WindPreparationMode.LazyDense, 64, packHorizontal: true);
Ensure(prepared.TryPrepare(coarse, region, time), "bounded preparation");
WindPreparationWork work = default;
Ensure(prepared.SampleTracked(location, ref work) == held, "first requested cell");
Ensure(prepared.SampleTracked(location, ref work) == held && work.Hits == 1 && work.SourceEvaluations == 1, "exact reuse");
var cadence = new WindRefreshCadence(.25);
cadence.Select(time);
var selection = cadence.Select(1.125);
Ensure(selection.IsHeld && selection.SampleTime == time && prepared.Sample(location) == held, "explicit held cadence");
Ensure(prepared.SampleExact(coarse, location, selection.RequestedTime) == coarse.Evaluate(location, selection.RequestedTime),
    "exact reads use the requested time");
var retained = new WindRegionSampler(WindPreparationMode.Sparse, 8, packHorizontal: true);
Ensure(retained.TryPrepare(coarse.WithEvaluationDepth(9), WindRegion.WholeRoot(address.Root.X, address.Root.Z, 9), -3),
    "independent preparation");
Ensure(prepared.SampleTime == 1 && retained.SampleTime == -3, "independent times");

var constant = coarse.WithSource(WindSource.Constant(new(2, 0, -4)));
Span<DomainPoint> particle = stackalloc DomainPoint[1] { new(-4, 0, 2) };
WindAdvection.Advance(particle, constant, new(new(-64, -1, -64), new(64, 1, 64)), time, .5);
Ensure(particle[0] == new DomainPoint(-3, 0, 0), "analytical particle displacement");
var weather = new WindField(lattice, WindSource.Procedural(new(new(4, 0, 1), new(2, 0, 1), .25, .25, 0)), 5);
Ensure(weather.SampleSource(default, -1) == new Vector3(6, 0, 1), "independent earlier time");
Console.WriteLine("PASS independent wind, bounded sampling, exact regional reuse, held cadence and advection.");
if (args is ["--base-only"]) return;

var room = new DomainLattice(7, 7, 7, 7);
var occupancy = new OccupancyWorld(room, OccupancyProfile.Uniform);
var incoming = WindSource.Constant(new(8, 1, 0));
var prevailing = new WindField(room, incoming, 3);
GridPoint doorway = new(7, 2, 2);
occupancy.StageCell(doorway, true);
var closed = occupancy.Publish();
var geometry = new WindShelterGeometry(20, EvaluationDepth: 7, InspectionDepth: 7, Query: RayQuery.Closest);
var policy = new WindShelterPolicy(.25f, WindShelterFalloff.Linear);
var sheltered = new WindShelter(prevailing, closed, geometry, policy);
DomainPoint downwind = new(12.5, 2.5, 2.5);
var closedSample = sheltered.Sample(downwind, time);
Ensure(closedSample.Evidence.ClosestDistance == 4.5 && closedSample.Velocity.Y == 1, "verified distance and vertical wind");
occupancy.StageCell(doorway, false);
Ensure(occupancy.Acquire().SharesPublicationWith(closed), "staged opening remains private");
var opened = new WindShelter(prevailing, occupancy.Publish(), geometry, policy);
var openedSample = opened.Sample(downwind, time);
Ensure(openedSample.Evidence.Proof == RayProof.Miss && openedSample.Velocity == closedSample.BaseVelocity &&
    sheltered.Sample(downwind, time) == closedSample && ReferenceEquals(incoming, opened.Wind.Source), "coherent publication and history");

var openingLayer = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Closest, 16);
Ensure(openingLayer.TryPrepare(sheltered, new(0, 0, 12, 0, 4, 4), 2.5, closedSample.BaseVelocity, out _), "bounded shelter layer");
WindShelterWork shelterWork = default;
Ensure(openingLayer.SampleTracked(sheltered, downwind, time, ref shelterWork) == closedSample, "populate shelter layer");
Ensure(openingLayer.SampleTracked(sheltered, downwind, time + 1, ref shelterWork) == closedSample && shelterWork.Hits == 1,
    "exact geometric reuse across wind times");
Ensure(openingLayer.SampleTracked(opened, downwind, time, ref shelterWork) == openedSample && shelterWork.Fallbacks == 1,
    "new publication bypasses historical evidence");
Console.WriteLine("PASS optional shelter, exact bounded proof reuse, unpublished opening, published miss and historical view.");

{
    var corner = new OccupancyWorld(room);
    for (int z = 4; z < 20; z++) corner.StageCell(new(7, 2, z), true);
    var covered = corner.Publish();
    var shelterGeometry = new WindShelterGeometry(24, 7, 7);
    var directionalGeometry = new WindDirectionalGeometry(12, 4, 7, 7);
    WindDirectional Build(OccupancyView view) => new(new(prevailing, view, shelterGeometry, new(.25f)), directionalGeometry, new(.5f));
    var before = Build(covered);
    DomainPoint doorwayEdge = new(12.5, 2.5, 13.5);
    Ensure(before.Sample(doorwayEdge, 0).Correction == Vector3.Zero, "balanced blocked candidates");
    for (int z = 16; z < 20; z++) corner.StageCell(new(7, 2, z), false);
    Ensure(corner.Acquire().SharesPublicationWith(covered), "door remains staged");
    var after = Build(corner.Publish());
    var local = after.Sample(doorwayEdge, 0);
    Ensure(local.Clear == WindCandidate.Right && local.Velocity == new Vector3(2, 1, -2.5f), "two-segment doorway influence");
    Ensure(before.Sample(doorwayEdge, 0).Correction == Vector3.Zero, "retained directional publication");
    var preparation = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, 8);
    Ensure(preparation.TryBind(after, new(new(12, 2, 12), 2, 1, 4), 7, new(8, 1, 0), 0, out _), "exact final velocity partition");
    Ensure(preparation.SampleVelocity(after, doorwayEdge, 0) == local.Velocity &&
        preparation.SampleVelocity(after, doorwayEdge, 0) == local.Velocity && preparation.VelocityCount == 1, "prepared directional velocity");
    Console.WriteLine("PASS local directional opening, immutable closed view, and exact prepared velocity.");
}

{
    var windMap = new WindTexture(4, 1, [new(8, 0), new(0, 6), new(-4, 0), new(0, -8)]);
    var variable = WindSource.FromTexture(windMap, new(32, 32, new(2, 0)), WindInterpolation.Nearest);
    var wind = new WindField(room, variable, 7);
    var saved = occupancy.Acquire();
    var directionGeometry = new WindDirectionalGeometry(12, 4, 7, 7, Vertical: true);
    WindDirectional Build(WindField field, OccupancyView view, int depth, int inspection) =>
        new(new(field, view, new(20, depth, inspection), new(.25f)), directionGeometry, new(.5f));
    var local = Build(wind, saved, 7, 7);
    var cache = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, 32, WindDirectionBinding.PerCell);
    var coverage = new WindDirectionalCoverage(new(0, 2, 2), 32, 1, 1);
    var exact = new WindRefreshCadence(0);
    var weatherClock = new WindRefreshCadence(.25);
    weatherClock.Select(0);
    var timeChoice = weatherClock.Select(.125);
    Ensure(timeChoice.IsHeld && exact.Select(.125).SampleTime == .125, "independent consumer time selection");
    Ensure(cache.TryBind(local, coverage, 7, timeChoice.SampleTime, out _), "per-cell final binding");
    DomainPoint[] requests = [new(2.5, 2.5, 2.5), new(10.5, 2.5, 2.5), new(17.5, 2.5, 2.5)];
    WindDirectionalWork preparedWork = default;
    foreach (var point in requests) Ensure(cache.SampleVelocity(local, point, 0) == local.SampleVelocity(point, 0), "varying direction exact parity");
    foreach (var point in requests) cache.SampleVelocityTracked(local, point, 0, ref preparedWork);
    Ensure(preparedWork.FinalHits == requests.Length, "multiple directions cached together");

    occupancy.StageCell(doorway, true);
    var withDoor = occupancy.Publish();
    var changed = Build(wind.WithEvaluationDepth(5), withDoor, 6, 5);
    var independent = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, 16, WindDirectionBinding.PerCell);
    Ensure(independent.TryBind(changed, new(new(8, 2, 2), 8, 1, 2), 7, .125, out _), "independent moved coverage and depths");
    var sample = independent.Sample(changed, requests[1], .125);
    Ensure(sample == changed.Sample(requests[1], .125) && ReferenceEquals(windMap, changed.Shelter.Wind.Source.TextureBacking), "runtime change preserves source identity");
    Ensure(cache.SampleVelocity(local, requests[1], 0) == local.SampleVelocity(requests[1], 0) && !withDoor.SharesPublicationWith(saved),
        "separate consumers retain coherent publications");
    independent.Clear();
    cache.Clear();
    Console.WriteLine("PASS integrated wind stages, exact varying directions, independent cadence and retained publications.");
}

static void Ensure(bool condition, string context)
{
    if (!condition) throw new InvalidOperationException(context);
}
