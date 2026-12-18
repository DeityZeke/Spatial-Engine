using System.Numerics;
using System.Diagnostics;
using System.Text.Json;
#if Next
using Spatial.Next;
#elif Objects
using Spatial.Objects;
#elif Carrier
using Spatial.Carrier;
#else
using SpatialLab;
#endif

long start = Stopwatch.GetTimestamp();
void Require(bool success)
{
    if (!success) throw new InvalidOperationException("Client invariant");
}
#if Next
var world = new OccupancyWorld();
var before = world.Acquire();
world.SetCells([default, new(-1,0,0)], PointOccupancy.Occupied);
Require(world.Publish().Mask(default).bits == 1 && before.GetCell(default) == PointOccupancy.Empty);
#elif Objects
var index = new ObjectIndex();
Box zone = new(-8,0,0,0,2,2);
index.Set(13, zone);
index.Set(-1, new(-1,0,1,2,1,3));
index.Set(8, new(0,0,0,1,1,1));
var initial = index.Publish();
long[] ids = new long[2];
Require(initial.Query(zone,ids.AsSpan(0,1)) == 2 && ids[0] == -1);
index.Set(13,new(1,1,1,3,3,3));
Require(index.Acquire() == initial && index.Publish().Query(zone,ids) == 1);
Require(index.Remove(-1) && index.Publish().Query(zone,ids) == 0);
Require(initial.Query(zone,ids) == 2 && ids[1] == 13);
#elif Carrier
Face[] faces = [new(0,-1,0,-2),new(1,-1,0,2),new(0,1,1,0)];
var air = new BalancedFlux(3, faces);
faces[2] = default;
Require(air.Components == 2 && air.Faces[2].Rate == 2 && air.Residual <= 1e-9);
try { _ = new BalancedFlux(2,[new(0,-1,0,-2),new(1,-1,0,2)]); Require(false); }
catch (InvalidOperationException ex) when (ex.Message.Contains("Incompatible")) {}
#else
var grid = new DomainLattice(5,5,5,5);
#if Wind
var wind = new SpatialLab.Wind.WindField(grid,SpatialLab.Wind.WindSource.Constant(Vector3.UnitX),3);
Require(wind.Evaluate(new(-.5,1,1),0) == Vector3.UnitX);
#elif Flow
var flow = new SpatialLab.Flow.FlowField(SpatialLab.Flow.FlowSource.Uniform(grid, Vector3.UnitZ),3,5,4);
Require(flow.Sample(new(-2,1,1)) == Vector3.UnitZ);
#elif Thermal
var heat = new SpatialLab.Thermal.ThermalField(new SpatialLab.Thermal.ThermalGrid(new(-4,0,-4),8,8,8));
var cold = heat.Acquire();
DomainPoint p = new(.5,1,.5);
heat.RegisterSource(8,p,1000);
heat.Advance(.1);
heat.RemoveSource(8);
var hot = heat.Publish();
Require(hot.Sample(p)>cold.Sample(p) && hot.Measure().AbsoluteErrorJ<1e-8);
#elif Smoke
var smoke = new SpatialLab.Smoke.SmokeField(SpatialLab.Smoke.SmokeMode.Adaptive);
var clear = smoke.Publish();
smoke.Set(8,new(0,1,0),2);
smoke.Advance(.25);
smoke.Remove(8);
smoke.Advance(.1);
var plume = smoke.Publish();
Require(plume.Ledger.Current>0 && clear.Ledger.Current==0 && Math.Abs(plume.Ledger.Residual)<1e-9);
#else
#error Unknown client
#endif
#endif
var expected = args[0].Split(',').Order().ToArray();
var files = Directory.GetFiles(AppContext.BaseDirectory,"*.dll").Select(Path.GetFileNameWithoutExtension)
    .Where(s=>!s!.StartsWith("Client.")).Order().ToArray();
var loaded = AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetName().Name!)
    .Where(n=>n.StartsWith("Spatial.") || n.Contains("Godot")).Order().ToArray();
Require(expected.SequenceEqual(files) && files.SequenceEqual(loaded));
Console.WriteLine(JsonSerializer.Serialize(new {files,loaded,elapsedMs=Stopwatch.GetElapsedTime(start).TotalMilliseconds}));
Console.WriteLine("PASS public binary");
