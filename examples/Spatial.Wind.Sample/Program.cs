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

var constant = coarse.WithSource(WindSource.Constant(new(2, 0, -4)));
Span<DomainPoint> particle = stackalloc DomainPoint[1] { new(-4, 0, 2) };
WindAdvection.Advance(particle, constant, new(new(-64, -1, -64), new(64, 1, 64)), time, .5);
Ensure(particle[0] == new DomainPoint(-3, 0, 0), "analytical particle displacement");
var weather = new WindField(lattice, WindSource.Procedural(new(new(4, 0, 1), new(2, 0, 1), .25, .25, 0)), 5);
Ensure(weather.SampleSource(default, -1) == new Vector3(6, 0, 1), "independent earlier time");
Console.WriteLine("PASS independent wind samples, shared depth changes, bounded output and advection.");

static void Ensure(bool condition, string context)
{
    if (!condition) throw new InvalidOperationException(context);
}
