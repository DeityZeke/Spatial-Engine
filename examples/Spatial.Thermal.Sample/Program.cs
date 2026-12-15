using SpatialLab;
using SpatialLab.Thermal;

var heat = new ThermalField(new ThermalGrid(new(-2, 0, 0), 2, 1, 1));
var left = new DomainPoint(-1.5, .5, .5);
var right = new DomainPoint(-.5, .5, .5);
heat.RegisterSource(7, left, 1000);
heat.Advance(1);
var warm = heat.Publish();
heat.RemoveSource(7);
heat.Advance(1);
var later = heat.Publish();
double[] readings = new double[2];
later.SamplePositions([left, right], readings);
if (warm.Sample(left) != 21 || readings[0] != 20.9 || readings[1] != 20.1 ||
    later.Average(later.Grid.Bounds) != 20.5 || later.Measure().CurrentJ != 1000)
    throw new InvalidOperationException();

var world = new OccupancyWorld(new DomainLattice(4,4,4,4));
var field = new ThermalField(later.Grid, world.Acquire(), new(1000,100), new(4000,50,22));
field.RegisterSource(1, left, 1000);
field.Advance(1);
var air = field.Publish();
world.StageCell(new(-2,0,0), true);
field.BindGeometry(world.Publish());
field.Publish();
var view = field.Acquire();
if (air.Sample(left) != 21 || view.Sample(left) != 22 || view.Average(view.Grid.Bounds) != 21 ||
    view.ExportedJ != 1000 || view.ImportedJ != 8000 || view.Measure().ResidualJ != 0)
    throw new InvalidOperationException();

var geometry = new ThermalGeometry();
var local = new RefinedThermalField(new ThermalGrid(new(-4,0,0),2,1,1,4),
    geometry.Acquire(), new(1000,100), new(4000,0,22));
var original = local.Acquire();
local.BindGeometry(geometry.Apply([new(new(-1,0,0),true)]));
local.Advance(1);
local.Publish();
var snapshot = local.Acquire();
if (snapshot.Sample(right) != 22 || original.Sample(right) != 20 ||
    snapshot.Average(snapshot.Grid.Bounds) != 20 + 2d/128 || snapshot.Measure().CurrentJ != 8000)
    throw new InvalidOperationException();

Console.WriteLine("PASS independent thermal reader | dense and locally refined | 8000 J stored");
