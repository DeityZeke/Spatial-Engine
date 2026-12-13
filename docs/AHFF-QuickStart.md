# Sample a prevailing flow with Spatial.Flow

Use .NET 11 and reference `src/Spatial.Flow/Spatial.Flow.csproj`. Binary consumers can reference `Spatial.Flow.dll` and `Spatial.Core.dll` from the Release output together. The headless prevailing component runs with those two assemblies. AHFF.0 supports static prevailing sources and validates how a future residual would attach to a logical owner. Residual storage, local overrides and flow evolution are later checkpoints.

The lattice below uses root edge lengths 32 × 16 × 64 in domain units. The negative X root spans X from −32 inclusive to zero exclusive. An active Y axis stores two three-component contributions, added to the baseline. The higher band reverses the X component.

```csharp
using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

var lattice = new DomainLattice(30, 5, 4, 6);
var region = new CellAddress(new(-1, 0, 0), default, 0);
var point = new DomainPoint(-24, 12, 8);
var uniform = FlowSource.Uniform(lattice, new(5, 0, 0));
var field = new FlowField(uniform, ownershipDepth: 2, maximumResidualDepth: 30, samplingDepth: 6);

var altitude = FlowSource.Factorized(lattice, region, new(5, 0, 0),
    y: new FlowAxisSamples(1, [new(2, 0, 0), new(-7, 0, 0)]));
var revised = field.WithSource(altitude).WithOwnershipDepth(10);
var address = lattice.Resolve(point, 6);
var residual = lattice.Resolve(point, 16);
Span<Vector3> output = stackalloc Vector3[2];
altitude.SamplePositions([point, new(-24, 1, 8)], output);

Console.WriteLine(field.Sample(point) == new Vector3(5, 0, 0));
Console.WriteLine(revised.Sample(point) == new Vector3(-2, 0, 0));
Console.WriteLine(revised.SampleAtCenter(address) == revised.Evaluate(point));
Console.WriteLine(revised.ResolveResidualOwner(residual) == revised.ResolveOwnership(point));
Console.WriteLine(output[0] == new Vector3(-2, 0, 0) && output[1] == new Vector3(7, 0, 0));
Console.WriteLine(altitude.SampleIndex(altitude.Locate(point)) == output[0] && altitude.RawBackingBytes == 36);
```

- Use `Sample` to read at a position, `SampleAtCenter` for an existing logical address, and `Evaluate` to read at the configured consumer-cell center. A bounded source requires the original and evaluated points to lie in its half-open region. The global uniform source covers the supported lattice.
- Use `WithOwnershipDepth` to change logical partitioning without allocating cells. Minimum ownership depth for a bounded source is the deepest active backing axis or the region depth, whichever is deeper. The ownership depth can advance independently of backing and consumer depth.
- The bulk methods write one output per input in order. An undersized destination is rejected before writing, and an invalid input can leave a completed prefix. A contextual `FlowIndex` is reusable within its immutable source for its selected cell. Use `Locate` again when a point changes backing cells or a source is replaced.
- For compact axis contributions, pass `format: new(FlowEncoding.Signed18)` to `Factorized`. This preserves Float32 speed with approximate direction. Use the default Float3 format for exact input records. `Full` accepts absolute records in X-fastest order followed by Y and Z, within one bounded region.

Run the independent example or compile this exact listing against the Release assemblies with the integration script. [Independent example](../examples/Spatial.Flow.Sample/Program.cs) · [Integration check](../scripts/Check-AHFF0Integration.ps1)
