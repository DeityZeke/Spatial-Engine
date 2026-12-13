# SpatialLab wind quick start

Reference [Spatial.Wind.csproj](../src/Spatial.Wind/Spatial.Wind.csproj) from a .NET 11 project. Use `Spatial.Wind.dll` and `Spatial.Core.dll` when consuming compiled assemblies. Construct a lattice for logical sampling. The constant, procedural and texture sources can also sample continuous positions directly through `WindSource.Sample`.

```csharp
using System;
using System.Numerics;
using SpatialLab;
using SpatialLab.Wind;

var lattice = new DomainLattice(30, 6, 4, 6);
var texture = new WindTexture(2, 2, [new(0, 0), new(8, -4), new(0, 4), new(8, 0)]);
var mapping = new WindTextureMapping(64, 64, new(1, 0));
var source = WindSource.FromTexture(texture, mapping, WindInterpolation.Bilinear);
var coarse = new WindField(lattice, source, evaluationDepth: 3);

DomainPoint position = new(-62, 0, 7);
CellAddress address = lattice.Resolve(position, depth: 9);
const double simulationTime = 1.0;
Console.WriteLine(coarse.SampleSource(position, simulationTime));
Console.WriteLine(coarse.SampleAtCenter(address, simulationTime));
Console.WriteLine(coarse.EvaluateAtCenter(address, simulationTime));

var fine = coarse.WithEvaluationDepth(9);
Console.WriteLine(ReferenceEquals(coarse.Source.TextureBacking, fine.Source.TextureBacking));
Span<DomainPoint> positions = stackalloc DomainPoint[2] { position, new(3, 0, 7) };
Span<Vector3> velocities = stackalloc Vector3[2];
fine.SamplePositions(positions, simulationTime, velocities, WindSampling.Discrete);
Console.WriteLine(velocities[0]);

var region = WindRegion.WholeRoot(address.Root.X, address.Root.Z, coarse.EvaluationDepth);
var prepared = new WindRegionSampler(WindPreparationMode.LazyDense, capacity: 64, packHorizontal: true);
if (!prepared.TryPrepare(coarse, region, simulationTime))
    throw new InvalidOperationException("The requested region exceeds preparation support.");
var exact = prepared.SampleExact(coarse, position, simulationTime);
if (exact != coarse.Evaluate(position, simulationTime))
    throw new InvalidOperationException("Expected the same discrete sample.");

var cadence = new WindRefreshCadence(intervalSeconds: .25);
cadence.Select(simulationTime);
WindSampleTime selection = cadence.Select(1.125);
if (!selection.IsHeld || selection.SampleTime != prepared.SampleTime)
    throw new InvalidOperationException("Expected an explicit held sample time.");
_ = prepared.Sample(position); // Evaluate new cells at the same held time.
```

The texture maps its two components to X and Z velocity, with zero Y velocity. The mapping repeats every 64 domain units per horizontal axis. At a drift of one domain unit per second toward +X, advancing time samples the same stored pattern one unit upstream. If the domain uses meters, reported velocity and drift are in meters per second.

| Operation | Position actually sampled |
|---|---|
| `SampleSource(position, t)` | The supplied continuous domain position |
| `SampleAtCenter(address, t)` | The center of the supplied logical cell |
| `Evaluate(position, t)` | The center of the configured evaluation cell containing the supplied position |
| `EvaluateAtCenter(address, t)` | The configured evaluation cell containing the supplied address's center |

`SamplePositions` and `SampleAddresses` write in input order. Supply enough output for the input length. A bad coordinate can stop a batch after a valid prefix. To process a horizontal root slice with bounded work, use `SampleRootSlice` with an output span and a start index. It returns the number written and the theoretical count in that slice.

Time belongs to the caller. Sampling the same configuration and time is repeatable. Keep a `WindField` value to use its original configuration and continue sharing the source. To switch the source, use `WithSource` and share the resulting field on your normal application publication boundary.

`WindRegionSampler` is optional consumer-owned storage. Bind it to a logical rectangle, source, lattice, depth and sample time with `TryPrepare`. Serialize access to each sampler or give each consumer its own. `SampleExact` checks the requested time and configuration and falls back to direct evaluation on a mismatch. `Sample` uses the explicitly bound time, including new cells or out-of-region requests. Use a positive `WindRefreshCadence` interval only when the consumer accepts held-time approximation. Select each step on that consumer's simulation clock and bind to the returned `SampleTime`. [R2.1 contracts](R2.1.md)

Run the [independent executable](../examples/Spatial.Wind.Sample/Program.cs) for the depth-switching, wide slice and particle checks.

```powershell
dotnet run --project examples/Spatial.Wind.Sample -c Release
```

For an integrated consumer with preparation and independently acquired occupancy, see the [wind integration guide](Wind-Integration.md) and the [optional shelter quick start](Wind-Shelter-QuickStart.md).

[R2.0 report](R2.0.md)
