# Sample obstacle-responsive flow

Acquire a view and ask for the airflow at one position or a batch of positions.
Each answer gives a velocity and a flag that tells you whether the geometry was conclusive.

```csharp
using SpatialLab;
using SpatialLab.Flow;

var grid = new DomainLattice(4, 4, 4, 4);
var world = new OccupancyWorld(grid);
var source = FlowSource.Uniform(grid, new(2, 0, 0));
var active = new ActiveLocalFlow(new LocalFlowField(new(source, 0, 4, 4)));
ResponsiveFlow Acquire() => new(world.Acquire(), active.Acquire());

var point = new DomainPoint(2.5, .5, .5);
var a = Acquire();
var sample = a.Sample(point);
Console.WriteLine(sample.Resolved && sample.Velocity.X == 2);

world.StageCell(new(0, 0, 0), true);
world.Publish();
var b = Acquire();
var results = new FlowSample[2];
b.SamplePositions([point, new(-1, .5, .5)], results);
Console.WriteLine(results[0].Resolved && results[0].Velocity.X == .5f);
Console.WriteLine(results[1] == sample && a.Sample(point) == sample);

world.StageRegion(grid.ResolveFinest(new(0,0,0), 2), OccupancyAuthority.Unavailable);
world.Publish();
var uncertain = Acquire().Sample(point);
if (!uncertain.Resolved)
    Console.WriteLine(uncertain.Velocity == sample.Velocity);
```

The fallback preserves the unattenuated composed vector. A caller may display it or defer work. Each acquisition pairs independently valid publications. Reuse that value for the whole batch. Retain it only while needed. [Experiment and limitations](Sandbox.2.md)

Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/Check-AHFF0Integration.ps1 -Guide docs/Responsive-QuickStart.md -GuideChecks 4 -Output artifacts/response-integration` for the independent binary check.
