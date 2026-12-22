# Environmental Dynamics developer guide

Use **Dynamics** directly for an immutable prescribed velocity field or a pair of thermal capacities. Either operation works in a plain .NET 11 program. No world, pressure grid, scheduler, publication service or game installation is required. [Offline demonstration](evidence/architecture.1d.3b.2/index.html) · [Qualification](Architecture-Review.1D.3B.2.md) · [Every declared public signature](../scripts/Architecture1D3B2/Public.txt)

## Build or distribute

From the repository root with the SDK selected by `global.json` run the following in PowerShell. Choose a new output directory for each export. Export reads committed HEAD.

```powershell
dotnet build experiments/Environmental.Dynamics -c Release
dotnet run -c Release --project examples/Dynamics.Public.Sample -- velocity
dotnet run -c Release --project examples/Dynamics.Public.Sample -- heat
dotnet run -c Release --project examples/Dynamics.Public.Sample -- combined
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Verify-Dynamics.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File eng/Export-Spatial.ps1 -Selection Dynamics -Output ../numbers
dotnet build ../numbers/tree/experiments/Environmental.Dynamics -c Release
```

Keep the tree including nested C# files and root build inputs. To consume from source use `dotnet add MyApp.csproj reference ../numbers/tree/experiments/Environmental.Dynamics/Dynamics.csproj` with paths relative to your application. Alternatively copy **only** `bin/Release/net11.0/Dynamics.dll` from that project to the application's `lib` directory and include this in your net11.0 project.

```xml
<ItemGroup>
  <Reference Include="Dynamics" HintPath="lib/Dynamics.dll" />
</ItemGroup>
```

| Export selection | Build entry under tree | Purpose |
|---|---|---|
| Occupancy | src/Spatial.Core.Next | Ordinary spatial queries |
| Foundation | eng/SpatialLab.Foundation.slnx | Four spatial libraries |
| Dynamics | experiments/Environmental.Dynamics | Standalone numerics |
| Supported | eng/SpatialLab.Supported.slnx | Both selections together, five independent build outputs |
| Compatibility | eng/SpatialLab.Runtime.slnx | Existing ten-library selection |

## Sample a velocity

```csharp
using Dynamics.Motion;
using System.Numerics;

var steady = PrescribedVelocity.Constant(new Vector3(1, 0, -2));
var wind = PrescribedVelocity.Procedural(new(2,0,-1), new(1,0,2), .02, .1, 7);
var point = Axes.WorldPosition(7, 3, 2);
var v = wind.Sample(point.X, point.Y, point.Z, 5);
System.Console.WriteLine(Axes.DomainVelocity(v));
```

`PrescribedVelocity` is a readonly value holding one immutable provider. Copies share it safely across readers. Either factory initializes it. Sampling a default handle throws `InvalidOperationException`. `Sample(x,y,z,seconds)` accepts finite double metres and seconds including negative values. It returns a single-precision `Vector3` in m/s. Constant fields still validate every argument. Sample order, repetition and sampling frequency have no influence on the field.

`Axes.WorldPosition(east,north,up)` returns double (X,Y,Z) = (east,up,−north). `DomainPosition(x,y,z)` reverses it. `WorldVelocity(east,north,up)` and `DomainVelocity(world)` do the same for float velocities. Both bases are right-handed. Axes only permutes and changes signs, with no range checks, origin shift or frame motion. A moving observer must supply transformed positions and account for relative velocity separately.

For `Procedural(mean, amplitude, spatialFrequency, temporalFrequency, seed)` the vectors are finite world m/s and amplitudes are signed component multipliers. Frequencies are finite nonnegative cycles/m and cycles/s. The seed is any Int32. Let p be the unsigned low 32 bits of seed × 2654435761 divided by 2³². Reduce X and Z times spatial frequency and seconds times temporal frequency separately by signed remainder modulo one to get x, z and t. Add the componentwise product of amplitude and the following wave to mean.

```text
(sin(2π(x + z − t + p)), cos(2π(z − x + t + p)), cos(2π(z − x + t + p)))
```

Y has no phase contribution. Invalid inputs, nonfinite phase products and components whose absolute mean plus absolute amplitude in double exceed float.MaxValue throw `ArgumentOutOfRangeException`. Zero amplitude still requires representable products. Large products can lose fractional phase even before overflow. Use locally scaled coordinates where necessary. Expect deterministic repeated reads with the same runtime and math implementation. Cross-platform bit identity and conservative fluid motion are outside the guarantee.

## Advance two temperatures

```csharp
using Dynamics.Energy;

var pair = new HeatPair(100, 200, 15, 10, 5);
var initial = new HeatBalance(290, 295);
var state = initial;
double dt = 2;
while (!pair.SupportsStep(dt)) dt /= 2; // fixed finite example
for (int i = 0; i < 2 / dt; i++)
    state = pair.Step(state, dt, 500, 0, 280);
System.Console.WriteLine(pair.StoredJ(state) - pair.StoredJ(initial));
```

`HeatPair(capacityA, capacityB, between, exteriorA, exteriorB)` is immutable. Capacities in J/K describe energy needed per kelvin. Conductances in W/K convert temperature differences to rates of heat transfer. Capacities must be positive, conductances nonnegative and their combined sum finite. A shared exterior reservoir has prescribed temperature and no finite energy budget here.

`HeatBalance(A,B,SuppliedJ=0,ReservoirJ=0,IntoAJ=0)` is a caller-owned readonly snapshot. A and B are temperatures in K. The three accumulated joule totals track sources, net exterior receipt and internal transfer into A from B respectively. Negative reservoir totals denote loss. The constructor and init accessors simply store doubles. Default means all zeros. Copying, deconstruction in constructor order, `with`, equality, inequality, `Equals`, `GetHashCode` and `ToString` follow normal value record semantics. Formatting and hashes have no persistence guarantee. Retain a prior value for history. Synchronize your own writes when sharing state.

`SupportsStep(seconds)` tests positive finite duration and both rounded double inequalities below. Insulated links impose no further restriction. Test the intended interval directly near a boundary.

```text
seconds × (between + exteriorA) ≤ capacityA × 0.2
seconds × (between + exteriorB) ≤ capacityB × 0.2
```

`Step(s,seconds,wattsA,wattsB,reservoirK)` advances **one** explicit midpoint interval. Rates are evaluated at half-step temperatures estimated with initial rates. Hold conductances, reservoir and powers constant within it. Split at every source or boundary change, even between observations. A 200 ms pulse at 8 kW supplies 1,600 J. Use a new pair for a conductance change and keep the balance. A capacity change requires separate physical accounting.

State and exterior temperatures must be finite and nonnegative. Ledger values must be finite. Source powers in W (J/s) must be nonnegative with finite sum. Invalid parameters, state or interval throw `ArgumentOutOfRangeException`. Invalid updated state or nonfinite updated stored energy throws `ArithmeticException`. Only assign a returned result after success. No substeps, time, publication or rollback buffer are hidden inside the operation. Parallel calls with independent state are safe.

`StoredJ(s)` evaluates capacityA × A + capacityB × B without checking inputs. Validate externally loaded values before use. Use finite representable products, intermediate sums, increments and totals. Stability alone cannot guarantee accuracy. Subnormals, tiny differences below representable resolution, overflow and cancellation in long ledgers can invalidate a calculation. Check refinement and compare stored change against changes in SuppliedJ + ReservoirJ with scale-appropriate tolerance. Internal transfer cancels. For variable inputs bound subdivision and reject intervals that cannot make representable progress.

## Integration and limits

| Status | Responsibilities |
|---|---|
| Supported here | The four names above, their documented members and units. Preserve assembly identity and signatures. Run the manifest gate for every change. |
| Optional spatial client | [Retained observations](../examples/Dynamics.Observation.Sample/Program.cs) advances ten steps under one structural publication. Retain records explicitly and check currency against the latest revision. |
| Application policy | [Independent and combined examples](../examples/Dynamics.Public.Sample/Program.cs) choose clock, bearing, heating schedule and illustrative conductance from speed. This policy has no validated convection model. |
| Experimental | Atmosphere, island, section, pressure, terrain adapters, mixing, conservative transport, inventories, sources, diagnostics and buffers. Private research remains compiled. Friend access is outside the public contract. |
| Future | General coupled exchange, conservation range extensions and lifecycle research require separate review. |

Standalone examples need no spatial DLL. For the observation example add Spatial.Observations, Spatial.Volumes and Spatial.Objects. A registration cannot by itself establish physical coupling.
