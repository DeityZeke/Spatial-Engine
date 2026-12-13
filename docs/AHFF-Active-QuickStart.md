# Try active local flow

`Spatial.Flow` exposes an experimental, optional single-writer `ActiveLocalFlow`. Construct it with an immutable authored `LocalFlowField`. Each reader acquires one immutable observation and may keep it for later sampling independently of the producer.

```csharp
using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

var lattice = new DomainLattice(30, 8, 8, 8);
var config = new FlowField(FlowSource.Uniform(lattice, new(3, 0, 0)), 4, 8, 8);
var point = new DomainPoint(-.5, .5, .5);
var cell = lattice.Resolve(point, 8);
var authored = new LocalFlowField(config, LocalFlowLayout.Compressed).SetAbsolute(cell, Vector3.Zero);
var simulation = new ActiveLocalFlow(authored);
var earlier = simulation.Acquire();
var influence = new FlowDisturbance(cell, Vector3.UnitZ, 2, -1);

simulation.Advance(0, [DisturbanceEdit.Set(1, influence)]);
simulation.Advance(.5);
Console.WriteLine(ReferenceEquals(earlier, simulation.Acquire()));
Console.WriteLine(simulation.Publish().Changed);
var current = simulation.Acquire();
Console.WriteLine(current.Sample(point) == new Vector3(0, 0, 1.5f));
Console.WriteLine(earlier.Sample(point) == Vector3.Zero);

simulation.Advance(1.5);
simulation.Publish();
Console.WriteLine(simulation.Acquire().DynamicOwners == 0);
Console.WriteLine(current.Sample(point) == new Vector3(0, 0, 1.5f));
```

The disturbance occupies one half-open aligned cell. Replacing an ID moves or changes that source. Removing one ID leaves other sources intact. Commands take effect in order and the final state evolves for the requested interval. Zero seconds stages commands without advancing strength. Positive, negative and zero rates strengthen, dissipate and hold respectively. A source retires at zero strength. Advance and publication each have their own call cadence.

The observation adds the transient contribution after resolving authored flow, including authored absolute values and calm. Once the disturbance retires, the persistent authored result is visible again. Use `Sample` for exact point lookup, `Evaluate` for a chosen consumer-cell depth, or `SamplePositions` for caller-owned ordered output. Call `TryGetDisturbance` and inspect the producer counts from the writer thread. Independent readers use `Acquire` once per step or batch.

The Godot **AHFF → Active Flow** tab demonstrates the same component with editable source placement, independent rates, staged publication and current or held views. [Checkpoint and measurements](AHFF.3A.md)
