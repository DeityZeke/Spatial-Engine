using System.Numerics;

namespace SpatialLab.Flow;

/// <summary>Independent logical ownership and sampling configuration over an immutable prevailing source.</summary>
public readonly struct FlowField
{
    private readonly FlowSource? _source;

    public FlowField(FlowSource source, int ownershipDepth, int maximumResidualDepth, int samplingDepth)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (ownershipDepth < source.MinimumOwnershipDepth || ownershipDepth > source.Lattice.MaxDepth)
            throw new ArgumentOutOfRangeException(nameof(ownershipDepth));
        if (maximumResidualDepth < ownershipDepth || maximumResidualDepth > source.Lattice.MaxDepth)
            throw new ArgumentOutOfRangeException(nameof(maximumResidualDepth));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)samplingDepth, (uint)source.Lattice.MaxDepth);
        _source = source;
        OwnershipDepth = ownershipDepth;
        MaximumResidualDepth = maximumResidualDepth;
        SamplingDepth = samplingDepth;
    }

    public FlowSource Source => _source ?? throw new InvalidOperationException("Construct a prevailing flow field first.");
    public int OwnershipDepth { get; }
    public int MaximumResidualDepth { get; }
    public int SamplingDepth { get; }
    public UInt128 FinestResidualCellsPerOwner
    {
        get
        {
            _ = Source;
            return (UInt128)1 << (3 * (MaximumResidualDepth - OwnershipDepth));
        }
    }

    public FlowField WithOwnershipDepth(int depth) => new(Source, depth, MaximumResidualDepth, SamplingDepth);
    public FlowField WithSamplingDepth(int depth) => new(Source, OwnershipDepth, MaximumResidualDepth, depth);
    public FlowField WithResidualLimit(int depth) => new(Source, OwnershipDepth, depth, SamplingDepth);
    public FlowField WithSource(FlowSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!ReferenceEquals(source.Lattice, Source.Lattice))
            throw new ArgumentException("Configure a new field to change the domain lattice.", nameof(source));
        return new(source, OwnershipDepth, MaximumResidualDepth, SamplingDepth);
    }

    public Vector3 Sample(DomainPoint position) => Source.Sample(position);
    public Vector3 SampleAtCenter(CellAddress address) => Source.SampleAtCenter(address);

    /// <summary>The original point and its consumer-cell center must both lie in the applicable region.</summary>
    public Vector3 Evaluate(DomainPoint position)
    {
        var source = Source;
        var center = source.Lattice.QuantizeToCenter(position, SamplingDepth);
        if (source.Region is not null) _ = ResolveOwnership(position);
        return source.Sample(center);
    }

    public CellAddress ResolveOwnership(DomainPoint position) => RequireOwner(Source.Lattice.Resolve(position, OwnershipDepth));
    public CellAddress ResolveOwnership(GridPoint finestIndex) => RequireOwner(Source.Lattice.ResolveFinest(finestIndex, OwnershipDepth));
    public CellAddress ResolveOwnership(CellAddress address) => ResolveOwnership(Source.Lattice.GetCenter(address));

    /// <summary>Validates future residual depth and coverage. Returns the prevailing cell that would own the residual.</summary>
    public CellAddress ResolveResidualOwner(CellAddress residual)
    {
        if (residual.Depth < OwnershipDepth || residual.Depth > MaximumResidualDepth)
            throw new ArgumentOutOfRangeException(nameof(residual), "A residual must match or refine its owner within the configured limit.");
        var min = Source.Lattice.GetFinestBounds(residual).Min;
        return ResolveOwnership(min);
    }

    private CellAddress RequireOwner(CellAddress owner)
    {
        Source.RequireOwnershipCoverage(owner);
        return owner;
    }
}
