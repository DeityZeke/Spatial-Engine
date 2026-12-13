# Integrating SpatialLab wind

`Spatial.Wind` builds headlessly on `Spatial.Core`. A consumer can select independent source sampling, optional regional preparation, shelter from an acquired occupancy view, and local directional steering. The influence models are bounded geometric heuristics. Particle integration advances periodic velocity tracers that can cross occupied geometry. Fluid mass transport, pressure, turbulence and physical collision belong to other models.

## A complete consumer

The example starts with independent sampling and opens a door in a separately owned occupancy world. It uses a second prepared consumer that retains the closed publication and its own held wind time.

```csharp
using System;
using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

var lattice = new DomainLattice(7, 7, 7, 7);
var constant = new WindField(lattice, WindSource.Constant(new Vector3(8, 1, 0)), 3);
DomainPoint point = new(12.5, 2.5, 2.5);
Console.WriteLine(constant.SampleSource(point, 0) == new Vector3(8, 1, 0));

var texture = new WindTexture(4, 1, new Vector2[] { new(8, 0), new(0, 6), new(-4, 0), new(0, -8) });
var source = WindSource.FromTexture(texture, new WindTextureMapping(32, 32, new Vector2(2, 0)), WindInterpolation.Nearest);
var wind = new WindField(lattice, source, 3);
var restored = wind.WithEvaluationDepth(7).WithEvaluationDepth(5).WithEvaluationDepth(3);
Console.WriteLine(ReferenceEquals(restored.Source.TextureBacking, texture) && wind.Evaluate(point, 0) == restored.Evaluate(point, 0));
Span<Vector3> bulk = stackalloc Vector3[2];
DomainPoint[] positions = [point, new(3.5, 2.5, 2.5)];
wind.SamplePositions(positions, 0, bulk, WindSampling.Discrete);
Console.WriteLine(bulk[0] == wind.Evaluate(point, 0));

var preparedBase = new WindRegionSampler(WindPreparationMode.Dense, 64, packHorizontal: true);
bool baseBound = preparedBase.TryPrepare(wind, WindRegion.WholeRoot(0, 0, 3), 0);
Console.WriteLine(baseBound && preparedBase.SampleExact(wind, point, 0) == bulk[0]);

var world = new OccupancyWorld(lattice);
GridPoint door = new(7, 2, 2);
world.StageCell(door, true);
var closed = world.Publish();
var geometry = new WindShelterGeometry(20, EvaluationDepth: 7, InspectionDepth: 7, Query: RayQuery.Closest);
var attenuation = new WindShelterPolicy(.25f, WindShelterFalloff.Linear);
var sheltered = new WindShelter(constant, closed, geometry, attenuation);
world.StageCell(door, false);
Console.WriteLine(world.Acquire().SharesPublicationWith(closed) && sheltered.Sample(point, 0).Evidence.ClosestDistance == 4.5);
var opened = world.Publish();
Console.WriteLine(new WindShelter(constant, opened, geometry, attenuation).Sample(point, 0).Evidence.Proof == RayProof.Miss
    && sheltered.Sample(point, 0).Evidence.HasObstacle);

var directionGeometry = new WindDirectionalGeometry(12, 4, 7, 7, Vertical: true);
var live = new WindDirectional(new WindShelter(wind.WithEvaluationDepth(7), opened, geometry, attenuation), directionGeometry, new(.5f));
var coverage = new WindDirectionalCoverage(new GridPoint(0, 2, 2), Width: 32, Height: 1, Depth: 1);
var preparedLocal = new WindDirectionalRegion(WindDirectionalPreparation.FinalVelocity, 32, WindDirectionBinding.PerCell);
bool localBound = preparedLocal.TryBind(live, coverage, 7, 0, out _);
Console.WriteLine(localBound && preparedLocal.SampleVelocity(live, point, 0) == live.SampleVelocity(point, 0)
    && preparedLocal.SampleVelocity(live, positions[1], 0) == live.SampleVelocity(positions[1], 0));

var weather = new WindRefreshCadence(.25);
weather.Select(0);
var held = weather.Select(.125);
var history = new WindDirectional(new WindShelter(wind, closed, geometry, attenuation), directionGeometry, new(.5f));
var independent = new WindDirectionalRegion(WindDirectionalPreparation.Evidence, 32, WindDirectionBinding.PerCell);
bool olderBound = independent.TryBind(history, coverage, 7, held.SampleTime, out _);
Console.WriteLine(olderBound && held.IsHeld && independent.Sample(history, point, held.SampleTime) == history.Sample(point, 0)
    && history.Shelter.Occupancy.SharesPublicationWith(closed));
```

Use `WindSource.Procedural(WindWaves)` for deterministic spatial and temporal waves. See the dedicated guides for bulk output, direct ray inspection and full particle integration. [Base wind](Wind-QuickStart.md) · [Shelter](Wind-Shelter-QuickStart.md) · [Directional influence](Wind-Directional-QuickStart.md)

## Choose a processing level

| Demand | Starting choice |
|---|---|
| Few observations or inexpensive constant wind | Direct continuous or discrete evaluation |
| Repeated requests to a compact XZ footprint at one time | Dense prepared base wind. Lazy dense can avoid eagerly evaluating unused cells |
| Very fine logical depth and sparse demand | Direct sampling or bounded sparse base preparation after measuring reuse |
| Basic obstacle attenuation | Binary shelter for presence. Closest shelter for distance-dependent attenuation |
| Repeated shelter samples with stable geometry and direction | One bounded prepared shelter layer at the applicable height |
| Local steering near finite-height structures and openings | Direct steering for sparse demand. Enable vertical probes where they influence the result |
| Repeated steering queries with one exact direction | Single-direction directional region |
| Distinct or smoothly varying directions in a repeated discrete region | Per-cell exact evidence or final velocity with the proven common partition |
| Continuously changing direction or limited spatial coverage | Start direct and measure replacement or fallback before reserving more storage |
| A consumer tolerates older environmental inputs | Explicit held wind time or a retained occupancy publication |

Independent source sampling, dense/lazy/sparse base preparation, direct shelter, prepared shelter proof, direct steering, and exact single-direction evidence and final velocity have provisional consumer contracts. Exact per-cell preparation is a bounded consumer option. Prepared correction and coherent consecutive-cell base reuse remain experimental. Replicated direction-context banks are benchmark-only. Model choice, capacity, depth and temporal fidelity remain consumer decisions. [Measured strategy dispositions](R2.4.md)

## Ownership and validity

| State | Ownership and active dependencies |
|---|---|
| Source and field | Immutable source copies texture values. The field references that source and a shared lattice with an independently chosen depth |
| Open batch | Acquire a single immutable occupancy view. Shelter and steering configurations retain the selected view across reads |
| Preparation | A consumer owns each mutable buffer. Serialize binding, sampling, and explicit clearing through that owner |
| Geometry | Wind magnitude can change while its normalized direction and shelter state remain equivalent. Mode, geometric settings, sampled XYZ and acquired occupancy distinguish observations |
| Final velocity | Source identity, sampling policy, depth, time bits, resolved geometry and attenuation/steering policies must match. A time change can retain exact geometry |
| Coverage and local indices | Indices describe the current region and partition. Recompute them after rebinding. Off-coverage samples use direct evaluation from the requested context |
| View lifetime | A publication remains alive through any retained view, shelter, directional model or prepared context. Clearing a directional region releases its reference while preserving capacity |

Limited capacity or an incompatible binding returns `false` and preserves the previous binding. Exact sampling validates that binding before reuse. Base `WindRegionSampler.Sample` intentionally uses its still-bound time and `SampleExact` verifies the time and field supplied by the caller. If eager base or shelter filling throws after replacement begins, the filler marks the affected binding unreadable. Lazy slots become valid after a successful fill. The directional region validates coverage before replacement and fills on demand.

For directional preparation, the logical partition must be at least as fine as the two discrete geometry origins. Final velocity for a spatially varying source also needs the discrete base evaluation depth. A constant source can establish an equivalent final value with continuous sampling when both geometric origins qualify. Evidence or correction can accept continuous wind and retain one exact direction per cell. A different direction in the same cell replaces the previous evidence, so repeated variation can make direct sampling cheaper.

## Numerical and proof contracts

Choose one unit convention for positions, distance, velocity and time. Continuous wind accepts finite domain-local coordinates. Discrete evaluation uses the lattice's half-open signed range. Nonfinite inputs and unrepresentable source phase or pattern travel are rejected. The cadence selects explicit current or held time. A backward seek resets the selection. Periodic integration retains half-open ownership through rounding and rejects nonfinite displacement.

Shelter rays use finest-grid occupancy units. Domain directions are normalized before independently scaling the axes, which preserves ray parameter distance even on anisotropic lattices. The search interval excludes its maximum endpoint. Any-hit establishes presence, closest-hit establishes the relevant nearest distance, and known miss establishes proved clearance. Unavailable coverage, work exhaustion and inspection exhaustion can leave a result unresolved. The compact result and direct inspection preserve those distinctions. Directional inspection also flags a miss that leaves the supported lattice as domain-limited. The geometric probe can establish clearance for the two tested segments. The resulting steering stays a local heuristic.
