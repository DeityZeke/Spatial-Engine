# SpatialLab local directional wind quick start

Use `WindDirectional` when a consumer needs local horizontal or vertical steering in addition to the underlying wind and `WindShelter`. Acquire an occupancy publication once for the batch. Own any preparation in the consumer.

```csharp
using System;
using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

var lattice = new DomainLattice(7, 7, 7, 7);
var occupancy = new OccupancyWorld(lattice);
var source = WindSource.Constant(new Vector3(8, 1, 0));
var field = new WindField(lattice, source, evaluationDepth: 3);
for (int z = 4; z < 20; z++) occupancy.StageCell(new GridPoint(7, 2, z), true);
var closed = occupancy.Publish();

var shelterGeometry = new WindShelterGeometry(24, EvaluationDepth: 7, InspectionDepth: 7);
var localGeometry = new WindDirectionalGeometry(12, Offset: 4, EvaluationDepth: 7, InspectionDepth: 7);
WindDirectional Build(OccupancyView view) => new(
    new WindShelter(field, view, shelterGeometry, new WindShelterPolicy(.25f)),
    localGeometry, new WindDirectionalPolicy(.5f));

DomainPoint point = new(12.5, 2.5, 13.5);
var oldModel = Build(closed);
Console.WriteLine(oldModel.Sample(point, 0).Correction == Vector3.Zero);
for (int z = 16; z < 20; z++) occupancy.StageCell(new GridPoint(7, 2, z), false);
Console.WriteLine(occupancy.Acquire().SharesPublicationWith(closed));
var current = Build(occupancy.Publish());
var sample = current.Sample(point, 0);
Console.WriteLine(sample.Clear == WindCandidate.Right);
Console.WriteLine(sample.Velocity == new Vector3(2, 1, -2.5f));
Console.WriteLine(oldModel.Sample(point, 0).Correction == Vector3.Zero);

var region = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, capacity: 8);
var coverage = new WindDirectionalCoverage(new GridPoint(12, 2, 12), Width: 2, Height: 1, Depth: 4);
bool bound = region.TryBind(current, coverage, logicalDepth: 7, sample.Shelter.BaseVelocity, time: 0, out _);
Console.WriteLine(bound && region.SampleVelocity(current, point, 0) == sample.Velocity);
```

`WindDirectional.Sample` reports the base and sheltered velocity, the final velocity, barrier status and masks for clear, blocked and unresolved candidates. `Inspect` writes the actual directional rays and each occupancy result into a caller-owned span of at least `WindDirectional.MaxDirectionalRays` entries. Use `WindShelter.Inspect` for the upstream shelter ray. Tests of a two-segment path qualify local geometric clearance under the occupancy ray contract. Steering from that clearance is a heuristic.

Set `WindDirectionalGeometry.Vertical` to enable above and below candidates. Strength and radius bound steering and its falloff. At strength zero the result follows shelter alone. Openings publish independently of wind. An unresolved candidate on either side cancels steering on that axis. Tracers can cross solid geometry.

Prepared modes use the same signed XYZ partition for both quantized origins. Final velocities additionally require a partition at least as fine as discrete base wind for a spatially varying source. Use an independent buffer per reader. Direction, occupancy publication, depth, and ray settings determine geometric validity. Final samples also depend on the source, time, and policies. A new time can refill final velocities using retained geometry. Out-of-coverage or incompatible observations use direct evaluation. A caller can explicitly hold wind time or acquire and retain an older geometry view.

For repeated samples under different exact directions, use `WindDirectionBinding.PerCell` and bind coverage without a representative velocity. See the [integrated consumer and selection guide](Wind-Integration.md).
