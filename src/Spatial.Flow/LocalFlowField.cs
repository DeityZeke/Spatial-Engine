using System.Numerics;

namespace SpatialLab.Flow;

/// <summary>An immutable prevailing configuration and its sparse, owner-local velocity operations.</summary>
public sealed class LocalFlowField
{
    private readonly LocalFlowDirectory? _owners;
    private readonly LatticeQuantizer _quantizer;
    private readonly int _pathBits;

    public LocalFlowField(FlowField prevailing) : this(prevailing, null) { }

    private LocalFlowField(FlowField prevailing, LocalFlowDirectory? owners)
    {
        Prevailing = prevailing;
        _owners = owners;
        _pathBits = prevailing.MaximumResidualDepth - prevailing.OwnershipDepth;
        if (owners is not null) _quantizer = prevailing.Source.Lattice.PrepareQuantization(prevailing.MaximumResidualDepth);
        else _ = prevailing.Source;
    }

    public FlowField Prevailing { get; }
    public int OwnerCount => _owners?.Count ?? 0;

    public LocalFlowField SetDelta(CellAddress address, Vector3 delta) => Apply([new(address, FlowEditKind.SetDelta, delta)]);
    public LocalFlowField SetAbsolute(CellAddress address, Vector3 value) => Apply([new(address, FlowEditKind.SetAbsolute, value)]);
    public LocalFlowField RemoveOperation(CellAddress address) => Apply([new(address, FlowEditKind.RemoveOperation)]);
    public LocalFlowField ClearSubtree(CellAddress address) => Apply([new(address, FlowEditKind.ClearSubtree)]);

    /// <summary>Applies edits in order and validates each changed owner's final hierarchy before returning a view.</summary>
    public LocalFlowField Apply(ReadOnlySpan<FlowEdit> edits)
    {
        if (edits.IsEmpty) return this;
        var staged = new Dictionary<GridPoint, LocalFlowNode?>();
        foreach (var edit in edits)
        {
            var owner = Prevailing.ResolveResidualOwner(edit.Address);
            ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)edit.Kind, (uint)FlowEditKind.ClearSubtree);
            if (edit.Kind is FlowEditKind.SetDelta or FlowEditKind.SetAbsolute) FlowVectorCodec.ValidateVector(edit.Value);
            else if (edit.Value != default) throw new ArgumentException("Removal edits do not carry a velocity.", nameof(edits));
            var key = OwnerKey(owner);
            var original = _owners?.Get(key);
            if (!staged.TryGetValue(key, out var before)) before = original;
            var after = LocalFlowNode.Edit(before, edit.Address.Local, edit.Address.Depth - owner.Depth - 1, edit.Kind, edit.Value);
            if (ReferenceEquals(original, after)) staged.Remove(key);
            else staged[key] = after;
        }
        if (staged.Count == 0) return this;
        foreach (var (key, root) in staged)
            if (root is not null) ValidateOwner(Prevailing, key, root);
        return new(Prevailing, LocalFlowDirectory.Replace(_owners, staged));
    }

    public LocalFlowField WithSamplingDepth(int depth) => depth == Prevailing.SamplingDepth ? this : new(Prevailing.WithSamplingDepth(depth), _owners);

    /// <summary>Shares existing operations when the replacement covers their owners, preserves their partition and resolves finite velocities.</summary>
    public LocalFlowField WithPrevailing(FlowField replacement)
    {
        bool sameSource = ReferenceEquals(Prevailing.Source, replacement.Source);
        if (!ReferenceEquals(Prevailing.Source.Lattice, replacement.Source.Lattice))
            throw new ArgumentException("Replacement must use the same domain lattice.", nameof(replacement));
        if (sameSource && replacement.OwnershipDepth == Prevailing.OwnershipDepth &&
            replacement.MaximumResidualDepth == Prevailing.MaximumResidualDepth)
            return WithSamplingDepth(replacement.SamplingDepth);
        if (_owners is not null)
        {
            if (replacement.OwnershipDepth != Prevailing.OwnershipDepth)
                throw new ArgumentException("A different ownership partition requires migration.", nameof(replacement));
            foreach (var bucket in _owners.Buckets)
            foreach (var entry in bucket)
                ValidateOwner(replacement, entry.Key, entry.Root);
        }
        return new(replacement, _owners);
    }

    public Vector3 Sample(DomainPoint position) => _owners is null ? Prevailing.Sample(position) : SampleLocal(position);
    public Vector3 SampleAtCenter(CellAddress address) => _owners is null ? Prevailing.SampleAtCenter(address)
        : SampleLocal(Prevailing.Source.Lattice.GetCenter(address));

    /// <summary>Samples the consumer-cell center. Both the original point and the center must be covered.</summary>
    public Vector3 Evaluate(DomainPoint position)
    {
        if (_owners is null) return Prevailing.Evaluate(position);
        var source = Prevailing.Source;
        if (source.Region is not null) _ = Prevailing.ResolveOwnership(position);
        return SampleLocal(source.Lattice.QuantizeToCenter(position, Prevailing.SamplingDepth));
    }

    /// <summary>Establishes a reusable resolved sample. Relocate when a point changes applicable cells or views.</summary>
    public LocalFlowIndex Locate(DomainPoint position) => new(this, Sample(position));

    public Vector3 SampleIndex(LocalFlowIndex index)
    {
        if (!ReferenceEquals(index.View, this)) throw new ArgumentException("The index belongs to a different local flow view.", nameof(index));
        return index.Velocity;
    }

    /// <summary>Writes in order. Short output is rejected before writing. Invalid points may leave a completed prefix.</summary>
    public void SamplePositions(ReadOnlySpan<DomainPoint> input, Span<Vector3> output)
    {
        CheckCapacity(input.Length, output.Length);
        if (_owners is null) { Prevailing.Source.SamplePositions(input, output); return; }
        for (int i = 0; i < input.Length; i++) output[i] = SampleLocal(input[i]);
    }

    public void SampleAddresses(ReadOnlySpan<CellAddress> input, Span<Vector3> output)
    {
        CheckCapacity(input.Length, output.Length);
        if (_owners is null) { Prevailing.Source.SampleAddresses(input, output); return; }
        var lattice = Prevailing.Source.Lattice;
        for (int i = 0; i < input.Length; i++) output[i] = SampleLocal(lattice.GetCenter(input[i]));
    }

    public void SampleIndices(ReadOnlySpan<LocalFlowIndex> input, Span<Vector3> output)
    {
        CheckCapacity(input.Length, output.Length);
        for (int i = 0; i < input.Length; i++) output[i] = SampleIndex(input[i]);
    }

    /// <summary>Writes the root-to-leaf operation prefix that fits, and returns full depth and velocity evidence.</summary>
    public LocalFlowObservation Inspect(DomainPoint position, Span<FlowStep> steps = default)
    {
        var basis = Prevailing.Sample(position);
        var velocity = basis;
        var owner = Prevailing.ResolveOwnership(position);
        if (_owners is null) return new(owner, basis, velocity, false, 0, 0);
        var cell = _quantizer.GetCellIndices(position);
        var node = _owners.Get(OwnerKey(owner));
        bool hasBacking = node is not null;
        int total = 0;
        for (int bit = _pathBits - 1; node is not null; bit--)
        {
            if (node is LocalFlowValue operation)
            {
                var incoming = velocity;
                velocity = operation.Compose(velocity);
                if (total < steps.Length)
                    steps[total] = new(Prevailing.MaximumResidualDepth - bit - 1, operation.Kind, operation.Value, incoming, velocity);
                total++;
            }
            node = bit < 0 ? null : node.Child(LocalFlowNode.Octant(cell, bit));
        }
        return new(owner, basis, velocity, hasBacking, Math.Min(total, steps.Length), total);
    }

    /// <summary>Counts shared directories, buckets and hierarchy records once across retained views.</summary>
    public static LocalFlowStorage MeasureStorage(ReadOnlySpan<LocalFlowField> views)
    {
        var unique = new HashSet<object>(ReferenceEqualityComparer.Instance);
        int fields = 0, directories = 0, buckets = 0, bucketReferences = 0;
        long entries = 0, routing = 0, values = 0, arrays = 0, references = 0;
        foreach (var view in views)
        {
            ArgumentNullException.ThrowIfNull(view);
            if (!unique.Add(view)) continue;
            fields++;
            if (view._owners is not { } directory || !unique.Add(directory)) continue;
            directories++;
            bucketReferences = checked(bucketReferences + directory.Buckets.Length);
            foreach (var bucket in directory.Buckets)
            {
                if (!unique.Add(bucket)) continue;
                buckets++;
                entries += bucket.Length;
                foreach (var entry in bucket) Count(entry.Root);
            }
        }
        return new(fields, directories, buckets, bucketReferences, entries, routing, values, arrays, references);

        void Count(LocalFlowNode node)
        {
            if (!unique.Add(node)) return;
            if (node is LocalFlowValue) values++;
            else routing++;
            if (node.Children is not { } children || !unique.Add(children)) return;
            arrays++;
            references += children.Length;
            foreach (var child in children) Count(child);
        }
    }

    private Vector3 SampleLocal(DomainPoint position)
    {
        var cell = _quantizer.GetCellIndices(position);
        var key = Shift(cell, _pathBits);
        var source = Prevailing.Source;
        if (source.Region is not null) source.RequireOwnershipCoverage(OwnerAddress(key, Prevailing.OwnershipDepth));
        var node = _owners!.Get(key);
        var velocity = node is LocalFlowValue { Kind: FlowOperationKind.Absolute } absolute ? absolute.Value : source.Sample(position);
        for (int bit = _pathBits - 1; node is not null; bit--)
        {
            if (node is LocalFlowValue operation) velocity = operation.Compose(velocity);
            node = bit < 0 ? null : node.Child(LocalFlowNode.Octant(cell, bit));
        }
        return velocity;
    }

    private static void ValidateOwner(FlowField prevailing, GridPoint key, LocalFlowNode root)
    {
        var owner = OwnerAddress(key, prevailing.OwnershipDepth);
        prevailing.Source.RequireOwnershipCoverage(owner);
        var velocity = prevailing.SampleAtCenter(owner);
        CheckNode(root, velocity, prevailing.MaximumResidualDepth - owner.Depth);

        static void CheckNode(LocalFlowNode node, Vector3 inherited, int remaining)
        {
            if (remaining < 0) throw new ArgumentException("The residual depth limit excludes an existing operation.");
            if (node is LocalFlowValue operation)
            {
                inherited = operation.Compose(inherited);
                if (!(float.IsFinite(inherited.X) && float.IsFinite(inherited.Y) && float.IsFinite(inherited.Z)))
                    throw new OverflowException("A local flow operation produces a nonfinite Float3 component.");
            }
            if (node.Children is { } children)
                foreach (var child in children) CheckNode(child, inherited, remaining - 1);
        }
    }

    private static GridPoint OwnerKey(CellAddress owner) => new((owner.Root.X << owner.Depth) + owner.Local.X,
        (owner.Root.Y << owner.Depth) + owner.Local.Y, (owner.Root.Z << owner.Depth) + owner.Local.Z);

    private static CellAddress OwnerAddress(GridPoint key, int depth)
    {
        long mask = (1L << depth) - 1;
        return new(Shift(key, depth), new(key.X & mask, key.Y & mask, key.Z & mask), depth);
    }

    private static GridPoint Shift(GridPoint value, int bits) => new(value.X >> bits, value.Y >> bits, value.Z >> bits);

    private static void CheckCapacity(int input, int output)
    {
        if (output < input) throw new ArgumentException("Output must fit all samples.", "output");
    }
}
