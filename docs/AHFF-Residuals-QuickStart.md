# Author and sample local flow

Use .NET 11 and reference `Spatial.Flow` with its `Spatial.Core` dependency. A `LocalFlowField` adds exact sparse velocity operations to an AHFF.0 `FlowField`. The prevailing source supplies flow wherever local information is absent.

```csharp
using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

var lattice = new DomainLattice(30, 5, 4, 6);
var source = FlowSource.Uniform(lattice, new(10, 0, 0));
var configuration = new FlowField(source, ownershipDepth: 2, maximumResidualDepth: 30, samplingDepth: 6);
var point = new DomainPoint(-22, 10, 9);
var owner = configuration.ResolveOwnership(point);
var detail = lattice.Resolve(point, 5);
var calmPoint = new DomainPoint(-4, 1, 51);
var calm = configuration.ResolveOwnership(calmPoint);
var outside = new DomainPoint(-22, 1, 9);
var held = new LocalFlowField(configuration, LocalFlowLayout.Compressed).Apply([
    new(owner, FlowEditKind.SetDelta, new(-2, 0, 0)),
    new(detail, FlowEditKind.SetDelta, new(0, 1, 0)),
    new(calm, FlowEditKind.SetAbsolute, Vector3.Zero)
]);
var revised = held.WithPrevailing(configuration.WithSource(FlowSource.Uniform(lattice, new(15, 0, 0))));
var removed = revised.RemoveOperation(owner);
var cleared = revised.ClearSubtree(owner);
Span<Vector3> output = stackalloc Vector3[3];
revised.SamplePositions([point, calmPoint, outside], output);
Span<FlowStep> steps = stackalloc FlowStep[31];
var result = revised.Inspect(point, steps);

Console.WriteLine(held.Sample(point) == new Vector3(8, 1, 0));
Console.WriteLine(output[0] == new Vector3(13, 1, 0) && output[1] == Vector3.Zero && output[2] == new Vector3(15, 0, 0));
Console.WriteLine(removed.Sample(point) == new Vector3(15, 1, 0));
Console.WriteLine(cleared.Sample(point) == new Vector3(15, 0, 0));
Console.WriteLine(result.Total == 2 && steps[0].Kind == FlowOperationKind.Additive);
Console.WriteLine(revised.SampleIndex(revised.Locate(point)) == result.Velocity);

try
{
    _ = revised.SetDelta(lattice.Resolve(point, 1), new(1, 0, 0));
    Console.WriteLine(false);
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine(true);
}
```

- Edits can match or refine the prevailing owner depth, up to the configured residual limit. Each affected cell is entirely inside its owner. Global and bounded prevailing sources retain their half-open coverage rules.
- Additions apply from coarse to fine and round to Float32 per component at each step. An absolute operation replaces the incoming velocity, including an explicit calm vector. Every materialized intermediate velocity must be finite. A batch applies edits in input order and validates the final affected owner trees before returning a view.
- Use `RemoveOperation` to restore inheritance at one address while preserving finer operations. Use `ClearSubtree` to remove the selected operation and all descendants. A set replaces the operation at the same address.
- A replacement must use the same lattice instance, cover all populated owners, preserve their ownership partition and allow their existing depths. Additive residuals follow the new inherited value. Absolute values stay fixed. Earlier views retain their own prevailing and local backing.
- `Sample` reads at a point. `SampleAtCenter` reads an address center and `Evaluate` uses the configured consumer depth. A sample is a point observation. `Inspect` returns the full count and writes the operation prefix that fits. Bulk sampling writes caller-owned spans in input order and rejects a short output before writing. Established `LocalFlowIndex` values are optional and valid only for their original immutable view and applicable location.
- `LocalFlowLayout.Compressed` is an optional exact layout for deep sparse operations. It stores an owner-local prefix for each run of routing-only levels with one child. It preserves authored depths, operation order and all edit rules. The single-argument constructor selects the explicit AHFF.1 reference. `InspectTraversal` accepts optional operation and physical-route spans and reports complete work even when those spans fill. [AHFF.2A checkpoint](AHFF.2A.md)

This component supplies static authored velocity. Fluid presence and volume belong to other providers. [AHFF.1 checkpoint](AHFF.1.md) · [Independent example](../examples/Spatial.Flow.Sample/Program.cs)
