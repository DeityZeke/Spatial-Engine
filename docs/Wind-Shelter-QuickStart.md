# SpatialLab wind shelter quick start

Reference `Spatial.Wind` and `Spatial.Core`. Use the same `DomainLattice` instance for the wind configuration and occupancy world. Acquire occupancy once per coherent batch, then pass the immutable view to `WindShelter`. Ordinary wind remains available from the same `WindField`.

```csharp
using System;
using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

var lattice = new DomainLattice(7, 7, 7, 7);
var world = new OccupancyWorld(lattice);
var wind = new WindField(lattice, WindSource.Constant(new Vector3(8, 1, 0)), evaluationDepth: 3);
GridPoint door = new(7, 2, 2);
world.StageCell(door, true);
var closedView = world.Publish();

var geometry = new WindShelterGeometry(Distance: 20, EvaluationDepth: 7,
    InspectionDepth: 7, Query: RayQuery.Closest);
var policy = new WindShelterPolicy(.25f, WindShelterFalloff.Linear);
var closed = new WindShelter(wind, closedView, geometry, policy);
DomainPoint sampleAt = new(12.5, 2.5, 2.5);
var sheltered = closed.Sample(sampleAt, time: 0);
Console.WriteLine(sheltered.Evidence.ClosestDistance == 4.5);
Console.WriteLine(sheltered.Velocity.X < sheltered.BaseVelocity.X && sheltered.Velocity.Y == 1);

world.StageCell(door, false);
Console.WriteLine(world.Acquire().SharesPublicationWith(closedView));
var opened = new WindShelter(wind, world.Publish(), geometry, policy);
Console.WriteLine(opened.Sample(sampleAt, 0).Evidence.Proof == RayProof.Miss);
Console.WriteLine(closed.Sample(sampleAt, 0) == sheltered);

var layer = new WindShelterLayer(WindShelterPreparation.OnDemand, RayQuery.Closest, capacity: 16);
layer.TryPrepare(closed, new WindRegion(0, 0, 12, 0, 4, 4), height: 2.5, sheltered.BaseVelocity, out _);
Console.WriteLine(layer.Sample(closed, sampleAt, 0) == sheltered);
Console.WriteLine(layer.Sample(opened, sampleAt, 0).Evidence.Proof == RayProof.Miss);
```

Set `EvaluationDepth` to `null` for a continuous shelter origin. A logical shelter depth snaps X, Y and Z to its own cell center. The original position is still used for base wind sampling under the chosen `WindSampling` policy. `InspectionDepth` independently caps how far the occupancy hierarchy can resolve the ray.

`RayQuery.Any` with `WindShelterFalloff.Binary` attenuates on proved positive evidence. `RayQuery.Closest` with `Linear` uses verified closest distance, interpolating from the configured sheltered fraction at the obstacle to 1 at the search limit. Search intervals are half-open. `UnresolvedMultiplier` defaults to preserving base wind. `Evidence` reports the occupancy proof, stop and earlier gap. `Inspect` also exposes the actual ray and any occupancy witness the profile returns. The origin flag indicates proved solid immediately forward at parameter zero. Horizontal calm, zero search distance and a policy with both multipliers at 1 bypass geometry. The vertical component always passes through.

The experimental layer uses a caller-owned bounded rectangle at one logical Y and exact direction. Each consumer serializes access to its own layer. A new publication, differing direction or a position outside coverage takes the direct path. `TryPrepare` explicitly replaces the binding. Wind time advances without invalidating geometry when the applicable upstream direction matches. To hold geometry, pass an earlier `OccupancyView` deliberately. To hold wind, pass the sample time selected by the consumer's `WindRefreshCadence`.

`WindAdvection.AdvanceSheltered` accepts the same shelter and optional layer for periodic tracer integration. Tracers can pass through solid geometry.

Use the [directional wind quick start](Wind-Directional-QuickStart.md) to add bounded steering around wall edges and openings.
