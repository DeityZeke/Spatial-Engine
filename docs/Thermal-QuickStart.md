# Sample a thermal field

Register a heater at a position and advance the field in seconds. Publish once, then use that view to read temperatures in °C at positions or averaged over a box.

```csharp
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
```

The two 1 m cells start at 20 °C. The left cell receives 1,000 J during the first second. After removal, 100 J crosses the shared face in the second interval. Retaining the first view keeps its original reading.

Serialize writer calls. Duplicate registration fails. `MoveSource`, `SetPower` and `RemoveSource` require a registered ID and affect future input only. `Acquire()` returns the last published observation, even during private advances. Bounds include their minimum and exclude their maximum. Boxes must be nonempty and contained, with fractional overlap weighted by volume. Check `Grid.StableSeconds` when choosing an interval. Split requests requiring more than 4,096 substeps. [Model and evidence](Sandbox.3A.md)

Run `dotnet run --project examples/Spatial.Thermal.Sample -c Release` or use [independent binary verification](../scripts/Check-Thermal.ps1).
