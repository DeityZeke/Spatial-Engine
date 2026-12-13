using System.Numerics;
using SpatialLab;
using SpatialLab.Flow;

var lattice = new DomainLattice(30, 5, 4, 6);
var basis = new Vector3(5, 0, 0);
var root = new CellAddress(new(-1, 0, 0), default, 0);
var point = new DomainPoint(-24, 12, 8);
var uniform = FlowSource.Uniform(lattice, basis);
var global = new FlowField(uniform, 24, 30, 8);
Check(global.Sample(new(1048576, -1024, -128)) == basis && global.Source.RawBackingBytes == 12, "implicit uniform");
var bands = new Vector3[] { new(2, 0, 0), new(-7, 0, 0) };
var altitude = FlowSource.Factorized(lattice, root, basis, y: new(1, bands));
bands[1] = Vector3.One;
var older = global.WithSource(altitude).WithOwnershipDepth(2).WithSamplingDepth(6);
var sameSource = older.WithOwnershipDepth(29).WithSamplingDepth(9);
Check(older.Evaluate(point) == new Vector3(-2, 0, 0) && sameSource.Evaluate(point) == older.Evaluate(point) &&
    ReferenceEquals(older.Source, sameSource.Source), "independent immutable ownership and consumer configuration");
Check(sameSource.ResolveOwnership(point).Depth == 29 &&
    sameSource.ResolveResidualOwner(lattice.Resolve(point, 30)) == sameSource.ResolveOwnership(point), "residual depth boundary");

var xs = new Vector3[] { new(0, 2, 0), new(0, 3, 0) };
var zs = new Vector3[] { new(0, 0, 3), new(0, 0, 4), new(0, 0, 5), new(0, 0, 6) };
var axial = FlowSource.Factorized(lattice, root, basis, new(1, xs), z: new(2, zs), format: new(FlowEncoding.Signed18));
var updated = older.WithSource(axial);
Check(axial.Axes == (FlowAxes.X | FlowAxes.Z) && axial.YEntries == 0 && axial.RawBackingBytes == 60 &&
    axial.SampleAtCenter(lattice.Resolve(point, 3)) == new Vector3(5, 2, 3) &&
    older.Sample(point) == new Vector3(-2, 0, 0), "compact signed XZ configuration and held source");

Span<DomainPoint> positions = [point, new(-4, 1, 55), point];
Span<Vector3> output = stackalloc Vector3[4];
Span<FlowIndex> indices = new FlowIndex[positions.Length];
output[^1] = new(99);
updated.Source.SamplePositions(positions, output);
Check(output[0] == new Vector3(5, 2, 3) && output[1] == new Vector3(5, 3, 6) &&
    output[0] == output[2] && output[^1] == new Vector3(99), "ordered bounded bulk output");
for (int i = 0; i < indices.Length; i++) indices[i] = axial.Locate(positions[i]);
Span<Vector3> fromIndices = stackalloc Vector3[3];
axial.SampleIndices(indices, fromIndices);
Check(fromIndices.SequenceEqual(output[..3]), "same-source contextual reuse");

var dense = new Vector3[8];
for (int z = 0; z < 4; z++)
for (int x = 0; x < 2; x++) dense[z * 2 + x] = basis + xs[x] + zs[z];
var full = FlowSource.Full(lattice, root, new(1, 0, 2), dense);
full.SamplePositions(positions, fromIndices);
Check(fromIndices.SequenceEqual(output[..3]), "equivalent full-field backing");
var localConfiguration = new FlowField(uniform, 2, 30, 8);
var local = new LocalFlowField(localConfiguration);
var owner = localConfiguration.ResolveOwnership(point);
var child = lattice.Resolve(point, 4);
var calmPoint = new DomainPoint(-4, 1, 55);
var calmOwner = localConfiguration.ResolveOwnership(calmPoint);
var outside = new DomainPoint(-24, 1, 8);
var authored = local.Apply([
    new(owner, FlowEditKind.SetDelta, new(-2, 0, 0)),
    new(child, FlowEditKind.SetDelta, new(0, 1, 0)),
    new(calmOwner, FlowEditKind.SetAbsolute, Vector3.Zero)
]);
Check(authored.Sample(point) == new Vector3(3, 1, 0) && authored.Sample(calmPoint) == Vector3.Zero &&
    authored.Sample(outside) == basis, "local precedence and explicit calm");
var heldLocal = authored;
var newSource = FlowSource.Uniform(lattice, new(8, 0, 0));
var latest = authored.WithPrevailing(localConfiguration.WithSource(newSource)).WithSamplingDepth(9);
var removed = latest.RemoveOperation(owner);
Check(removed.Sample(point) == new Vector3(8, 1, 0) && latest.Sample(point) == new Vector3(6, 1, 0) &&
    heldLocal.Sample(point) == new Vector3(3, 1, 0), "held and inherited velocity after source and parent edits");
Check(latest.Sample(calmPoint) == Vector3.Zero && latest.Sample(outside) == new Vector3(8, 0, 0) &&
    removed.ClearSubtree(owner).Sample(point) == new Vector3(8, 0, 0), "absolute calm and subtree clearing");
latest.SamplePositions([point, calmPoint, outside], output);
Check(output[0] == new Vector3(6, 1, 0) && output[1] == Vector3.Zero && output[2] == new Vector3(8, 0, 0) &&
    output[3] == new Vector3(99), "local ordered bounded output");
var invalid = lattice.Resolve(point, 1);
try
{
    _ = latest.SetDelta(invalid, Vector3.One);
    throw new InvalidOperationException("A residual above its owner was accepted.");
}
catch (ArgumentOutOfRangeException)
{
    Console.WriteLine("PASS independent local flow | exact delta and calm | held source | bounded sampling | incompatible depth rejected");
}
var deepCell = lattice.Resolve(point, 30);
var deepPoint = lattice.GetCenter(deepCell);
var explicitPath = new LocalFlowField(localConfiguration).SetAbsolute(deepCell, Vector3.Zero);
var compressedPath = new LocalFlowField(localConfiguration, LocalFlowLayout.Compressed).SetAbsolute(deepCell, Vector3.Zero);
Span<FlowRouteStep> route = stackalloc FlowRouteStep[31];
var compressedProof = compressedPath.InspectTraversal(deepPoint, route: route);
Check(explicitPath.Sample(deepPoint) == Vector3.Zero && compressedProof.Observation.Velocity == Vector3.Zero &&
    compressedProof.Work.SkippedLevels == 28 && compressedProof.Work.PhysicalNodes == 2 &&
    route[0].Kind == FlowRouteKind.PrefixHit && route[0].EndDepth == 30, "compressed prefix reaches the same absolute operation");
var mismatched = lattice.GetCenter(deepCell with { Local = deepCell.Local with { Z = deepCell.Local.Z ^ 1 } });
Check(compressedPath.Sample(mismatched) == basis && compressedPath.InspectTraversal(mismatched).Work.PrefixMisses == 1,
    "compressed mismatch inherits");
var splitPath = compressedPath.SetDelta(lattice.Resolve(deepPoint, 11), Vector3.UnitY);
Check(splitPath.Sample(deepPoint) == Vector3.Zero && compressedPath.Inspect(deepPoint).Total == 1 &&
    splitPath.Inspect(deepPoint).Total == 2 && splitPath.RemoveOperation(lattice.Resolve(deepPoint, 11)).Inspect(deepPoint).Total == 1,
    "split, held value and recompression");
Console.WriteLine("PASS independent compressed flow | depth-30 prefix | exact split and recompression | immutable retained view");

var transient = new ActiveLocalFlow(authored, LocalFlowLayout.Compressed);
var oldObservations = transient.Acquire();
var influence = new FlowDisturbance(child, Vector3.UnitZ, 2, -1);
transient.Advance(0, [DisturbanceEdit.Set(10, influence), DisturbanceEdit.Set(20, influence with { Strength = 1, StrengthPerSecond = 0 })]);
transient.Advance(.5);
Check(ReferenceEquals(oldObservations, transient.Acquire()), "simulation and publication are separate");
Check(transient.Publish() == new ActiveFlowPublication(1, 1, true), "coincident contributions share one operation");
var disturbed = transient.Acquire();
Check(disturbed.Sample(point) == new Vector3(3, 1, 2.5f) && oldObservations.Sample(point) == new Vector3(3, 1, 0),
    "layered velocity and retained authored observation");
transient.Advance(1.5, [DisturbanceEdit.Remove(20)]);
transient.Publish();
Check(transient.ActiveCount == 0 && transient.Acquire().DynamicOwners == 0 &&
    transient.Acquire().Sample(point) == oldObservations.Sample(point) && disturbed.Sample(point).Z == 2.5f,
    "retirement and independent retained velocity");
Console.WriteLine("PASS independent active flow | staged evolution | exact overlap and retirement | retained observations");
Console.WriteLine($"PASS independent prevailing flow | {axial.RawBackingBytes} B axial | {full.RawBackingBytes} B full | signed roots | retained configuration");

static void Check(bool passed, string name)
{
    if (!passed) throw new InvalidOperationException(name);
}
