namespace SpatialLab;

/// <summary>A candidate is occupied evidence. Only a Hit on a Closest query proves it is closest.</summary>
public readonly struct OccupancyRayResult
{
    private readonly BrickRayResult _result;
    internal OccupancyRayResult(BrickRayResult result) => _result = result;

    public RayProof Proof => _result.Proof;
    public QueryStop Stop => _result.Stop;
    public WorldVoxelHit? Candidate => _result.Candidate;
    public QueryStop EarlierGap => _result.EarlierGap;
    internal BrickRayResult Backing => _result;
}

public enum OccupancyRegionStop : byte
{
    Complete = (byte)RegionStop.Complete,
    OutputCapacity = (byte)RegionStop.OutputCapacity,
    EvidenceSatisfied = (byte)RegionStop.CallerStopped,
    WorkBudget = (byte)RegionStop.WorkBudget
}

/// <summary>Known occupied count accumulated before the reported stop.</summary>
public readonly record struct OccupiedCount(UInt128 KnownOccupied, OccupancyRegionStop Stop, bool SawUnavailable)
{
    public bool IsExact => Stop == OccupancyRegionStop.Complete && !SawUnavailable;
}

/// <summary>Number of occupied coordinates written to the caller's buffer.</summary>
public readonly record struct OccupiedCells(int Written, OccupancyRegionStop Stop, bool SawUnavailable)
{
    public bool IsExact => Stop == OccupancyRegionStop.Complete && !SawUnavailable;
}

/// <summary>Positive evidence is exact even if the rest of the region has not been resolved.</summary>
public readonly record struct OccupiedPresence(bool Found, OccupancyRegionStop Stop, bool SawUnavailable)
{
    public bool IsExact => Found || (Stop == OccupancyRegionStop.Complete && !SawUnavailable);
}

/// <summary>Thread-safe managed view of a single published occupancy revision. Acquire it from an OccupancyWorld.</summary>
public readonly struct OccupancyView
{
    private readonly object? _snapshot;
    internal OccupancyView(object snapshot) => _snapshot = snapshot;
    internal object Backing => _snapshot ?? throw new InvalidOperationException("Acquire a published occupancy view first.");

    public long Revision => Backing switch
    {
        TreeSnapshot compact => compact.Revision,
        UniformSnapshot uniform => uniform.Revision,
        WsvtSnapshot wide => wide.Revision,
        OccupancyRayRecording recording => recording.Source.Revision,
        _ => ((BrickGridSnapshot)Backing).Revision
    };

    public DomainLattice Lattice => Backing switch
    {
        TreeSnapshot compact => compact.Lattice,
        UniformSnapshot uniform => uniform.Lattice,
        WsvtSnapshot wide => wide.Lattice,
        OccupancyRayRecording recording => recording.Source.Lattice,
        _ => ((BrickGridSnapshot)Backing).Lattice
    };

    public OccupancyProfile Profile => Backing switch
    {
        TreeSnapshot => OccupancyProfile.Compact,
        UniformSnapshot => OccupancyProfile.Uniform,
        WsvtSnapshot => throw new NotSupportedException("Experimental WSVT observations have no public profile."),
        OccupancyRayRecording recording => recording.Source.Profile,
        _ => OccupancyProfile.Lean
    };

    public bool SupportsRegionalCells => Backing switch
    {
        OccupancyRayRecording recording => recording.Source.SupportsRegionalCells,
        BrickGridSnapshot => false,
        _ => true
    };

    /// <summary>Whether both acquired views refer to the same immutable publication.</summary>
    public bool SharesPublicationWith(OccupancyView other) => _snapshot is not null && ReferenceEquals(_snapshot, other._snapshot);

    public PointOccupancy GetCell(GridPoint cell) => Backing switch
    {
        TreeSnapshot compact => compact.GetCell(cell),
        UniformSnapshot uniform => uniform.GetCell(cell),
        WsvtSnapshot wide => wide.GetCell(cell),
        OccupancyRayRecording recording => recording.Source.GetCell(cell),
        _ => ((BrickGridSnapshot)Backing).GetCell(cell)
    };

    public RegionResult Classify(CellAddress region, int? maxInspectionDepth = null, int maxWork = int.MaxValue) => Backing switch
    {
        TreeSnapshot compact => compact.Classify(region, maxInspectionDepth, maxWork),
        UniformSnapshot uniform => uniform.Classify(region, maxInspectionDepth, maxWork),
        WsvtSnapshot wide => wide.Classify(region, maxInspectionDepth, maxWork),
        OccupancyRayRecording recording => recording.Source.Classify(region, maxInspectionDepth, maxWork),
        _ => ((BrickGridSnapshot)Backing).Classify(region, maxInspectionDepth, maxWork)
    };

    /// <summary>Casts in finest-grid units. A finite work limit can stop a query before it has proof.</summary>
    public OccupancyRayResult Cast(VoxelRay ray, RayQuery query, int? maxInspectionDepth = null, int maxWork = int.MaxValue)
    {
        var hit = Backing switch
        {
            TreeSnapshot compact => TreeRayTraversal.Query(compact, ray, query, maxInspectionDepth, maxWork),
            UniformSnapshot uniform => uniform.Query(ray, query, maxInspectionDepth, maxWork),
            WsvtSnapshot wide => wide.Cast(ray, query, maxInspectionDepth: maxInspectionDepth, maxWork: maxWork),
            OccupancyRayRecording recording => recording.Cast(ray, query, maxInspectionDepth, maxWork).Backing,
            _ => BrickRayTraversal.Query((BrickGridSnapshot)Backing, ray, query, maxInspectionDepth, maxWork)
        };
        return new(hit);
    }

    public OccupiedCount CountOccupied(CellAddress region, int maxWork = int.MaxValue)
    {
        RegionCount visitor = default;
        var result = ReadRegion(region, ref visitor, maxWork);
        return new(visitor.Cells, (OccupancyRegionStop)result.Stop, result.HasUnavailable);
    }

    /// <summary>Writes an unordered completed set or a representation-dependent prefix of occupied cells.</summary>
    public OccupiedCells CopyOccupied(CellAddress region, Span<GridPoint> output, int maxWork = int.MaxValue)
    {
        // Select the copy visitor against the source's word layout.
        if (_snapshot is OccupancyRayRecording recording)
            return recording.Source.CopyOccupied(region, output, maxWork);
        RegionCells visitor = new(output, _snapshot is WsvtSnapshot);
        var result = ReadRegion(region, ref visitor, maxWork);
        return new(visitor.Written, (OccupancyRegionStop)result.Stop, result.HasUnavailable);
    }

    public OccupiedPresence HasOccupied(CellAddress region, int maxWork = int.MaxValue)
    {
        RegionAny visitor = default;
        var result = ReadRegion(region, ref visitor, maxWork);
        return new(result.Stop == RegionStop.CallerStopped, (OccupancyRegionStop)result.Stop, result.HasUnavailable);
    }

    private RegionReadResult ReadRegion<TVisitor>(CellAddress region, ref TVisitor visitor, int maxWork)
        where TVisitor : IRegionVisitor, allows ref struct => Backing switch
    {
        TreeSnapshot compact => compact.ReadRegion(compact.Lattice.GetFinestBounds(region), ref visitor, new RegionBox(), maxWork: maxWork),
        UniformSnapshot uniform => uniform.ReadRegion(uniform.Lattice.GetFinestBounds(region), ref visitor, new RegionBox(), maxWork: maxWork),
        WsvtSnapshot wide => wide.ReadRegion(wide.Lattice.GetFinestBounds(region), ref visitor, maxWork),
        OccupancyRayRecording recording => recording.Source.ReadRegion(region, ref visitor, maxWork),
        _ => throw new NotSupportedException("Lean supports Classify. CountOccupied, CopyOccupied and HasOccupied require Compact or Uniform.")
    };
}

// Attached only when recording the existing application's directed query inputs.
internal sealed record OccupancyRayRecording(OccupancyView Source,
    Action<VoxelRay, RayQuery, int?, int, long, OccupancyRayResult> Record)
{
    public OccupancyRayResult Cast(VoxelRay ray, RayQuery query, int? depth, int work)
    {
        var result = Source.Cast(ray, query, depth, work);
        Record(ray, query, depth, work, Source.Revision, result);
        return result;
    }
}
