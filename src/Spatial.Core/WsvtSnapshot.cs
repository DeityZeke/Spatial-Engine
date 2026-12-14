namespace SpatialLab;

internal sealed partial class WsvtSnapshot(DomainLattice lattice,
    PartitionedRootDirectory<WsvtRegion, WsvtRegion> directory, long revision, bool summaries)
{
    public DomainLattice Lattice { get; } = lattice;
    public long Revision { get; } = revision;
    internal PartitionedRootDirectory<WsvtRegion, WsvtRegion> Directory { get; } = directory;
    public bool Summaries { get; } = summaries;
    public GridBounds Bounds => Directory.Summary.Bounds;

    public PointOccupancy GetCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        return Directory.TryGet(WsvtAddress.Key(cell), out var region)
            ? region.Word(WsvtAddress.Word(cell)).At(1UL << WsvtAddress.Bit(cell)) : PointOccupancy.Empty;
    }

    public RegionResult Classify(CellAddress address, int? cap = null, int maxWork = int.MaxValue)
    {
        ValidateDepth(cap);
        var bounds = Lattice.GetFinestBounds(address);
        RegionCount visitor = default;
        var result = ReadRegion(bounds, ref visitor, maxWork);
        if (result.Stop == RegionStop.WorkBudget) return new(RegionOccupancy.Unresolved, QueryStop.WorkBudget);
        if (result.HasUnavailable) return new(RegionOccupancy.Unresolved, QueryStop.Nonresident);
        var edge = (UInt128)(bounds.Max.X - bounds.Min.X);
        return new(visitor.Cells == 0 ? RegionOccupancy.Empty : visitor.Cells == edge * edge * edge
            ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    }

    public RegionReadResult ReadRegion<T>(GridBounds bounds, ref T visitor, int maxWork)
        where T : IRegionVisitor, allows ref struct
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxWork);
        RegionGeometry.Validate(bounds);
        var clip = RegionGeometry.Clip(bounds, Bounds);
        if (RegionGeometry.Empty(clip)) return default;
        bool unavailable = false;
        if (RegionGeometry.ScanResidents(clip, 5, Directory.Summary.Memory.Roots, RegionRoots.Adaptive))
        {
            foreach (var (_, region) in Directory.Entries())
            {
                if (!BrickCoordinates.Overlaps(clip, region.Bounds)) continue;
                var stop = Visit(region, clip, ref visitor, ref maxWork, ref unavailable);
                if (stop != RegionStop.Complete) return new(stop, unavailable);
            }
        }
        else
        {
            var min = WsvtAddress.Key(clip.Min);
            var last = RegionGeometry.RootEnd(clip, 5);
            for (long z = min.Z; z <= last.Z; z++)
            for (long y = min.Y; y <= last.Y; y++)
            for (long x = min.X; x <= last.X; x++)
            {
                if (maxWork-- == 0) return new(RegionStop.WorkBudget, unavailable);
                if (!Directory.TryGet(new(x, y, z), out var region)) continue;
                var stop = Visit(region, clip, ref visitor, ref maxWork, ref unavailable);
                if (stop != RegionStop.Complete) return new(stop, unavailable);
            }
        }
        return new(RegionStop.Complete, unavailable);
    }

    private static RegionStop Visit<T>(WsvtRegion region, GridBounds query, ref T visitor, ref int work, ref bool unavailable)
        where T : IRegionVisitor, allows ref struct
    {
        if (work-- == 0) return RegionStop.WorkBudget;
        var clip = RegionGeometry.Clip(query, region.Bounds);
        if (region.Authority is { } uniform)
        {
            if (uniform == OccupancyAuthority.Occupied) return visitor.Solid(clip, PointOccupancy.Occupied);
            unavailable = true;
            return visitor.Solid(clip, PointOccupancy.Nonresident);
        }

        for (long z = clip.Min.Z & -4L; z < clip.Max.Z; z += 4)
        for (long y = clip.Min.Y & -4L; y < clip.Max.Y; y += 4)
        for (long x = clip.Min.X & -4L; x < clip.Max.X; x += 4)
        {
            if (work-- == 0) return RegionStop.WorkBudget;
            var min = new GridPoint(x, y, z);
            var word = region.Word(WsvtAddress.Word(min));
            if (word.Inspect == 0) continue;
            ulong mask = RegionGeometry.RowMask(clip, min);
            ulong unknown = ~word.Known & mask;
            unavailable |= unknown != 0;
            var stop = visitor.Bits(min, word.Occupied & mask, unknown);
            if (stop != RegionStop.Complete) return stop;
        }
        return RegionStop.Complete;
    }

    public static WsvtStorage Measure(params ReadOnlySpan<WsvtSnapshot> views)
    {
        var storage = new WsvtStorage();
        foreach (var view in views) view.Directory.Account(storage.Directory, region => region.Account(storage));
        return storage;
    }

    private void ValidateDepth(int? cap)
    {
        if (cap is not { } value) return;
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)value, (uint)Lattice.MaxDepth, nameof(cap));
        if (value != Lattice.MaxDepth) throw new NotSupportedException("WSVT.0 supports exact finest inspection.");
    }
}
