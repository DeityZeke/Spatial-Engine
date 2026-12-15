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

Console.WriteLine("PASS independent thermal reader | 20.9 and 20.1 C | mean 20.5 C | 1000 J retained");
