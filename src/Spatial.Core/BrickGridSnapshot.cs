namespace SpatialLab;

internal enum QueryStop : byte { Complete, InspectionDepth, WorkBudget, Nonresident }
internal enum RegionOccupancy { Empty, Full, Mixed, Unresolved }
internal readonly record struct RegionResult(RegionOccupancy Occupancy, QueryStop Stop);

internal sealed class BrickGridSnapshot
{
    private readonly BrickDirectoryShard[] _shards;

    internal BrickGridSnapshot(DomainLattice lattice, BrickDirectoryShard[] shards, long revision)
    {
        Lattice = lattice;
        Revision = revision;
        _shards = shards;
        var bounds = BrickCoordinates.EmptyBounds;
        int entries = 0, resident = 0, unavailable = 0, capacity = 0;
        long voxels = 0, payload = 0, reserved = 0;
        foreach (var shard in shards)
        {
            if (shard.Entries is null)
                continue;

            bounds = BrickCoordinates.Union(bounds, shard.Bounds);
            var memory = shard.Memory;
            entries += memory.DirectoryEntries;
            resident += memory.ResidentBricks;
            unavailable += memory.NonresidentBricks;
            voxels += memory.OccupiedVoxels;
            capacity += memory.DirectoryCapacity;
            payload += memory.OccupancyPayloadBytes;
            reserved += memory.ReservedKeyAndValueBytes;
        }

        Bounds = bounds;
        Memory = new BrickMemory(entries, resident, unavailable, voxels, capacity, payload, reserved);
    }

    public DomainLattice Lattice { get; }
    public long Revision { get; }
    public GridBounds Bounds { get; }
    public BrickMemory Memory { get; }

    public PointOccupancy GetCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        var entry = FindBrick(BrickCoordinates.OfCell(cell));
        return entry.Kind == BrickKind.Empty ? PointOccupancy.Empty : entry.Nonresident ? PointOccupancy.Nonresident :
            entry.Block.IsOccupied(BrickCoordinates.LocalIndex(cell)) ? PointOccupancy.Occupied : PointOccupancy.Empty;
    }

    public BrickEntry GetBrick(GridPoint brick)
    {
        BrickCoordinates.ValidateBrick(brick);
        return FindBrick(brick);
    }

    internal BrickEntry FindBrick(GridPoint brick)
    {
        var entries = _shards[BrickCoordinates.Shard(brick)].Entries;
        return entries is not null && entries.TryGetValue(brick, out var entry) ? entry : default;
    }

    public RegionResult Classify(CellAddress address, int? maxInspectionDepth = null, int maxEntries = int.MaxValue)
    {
        int depth = maxInspectionDepth ?? Lattice.MaxDepth;
        ValidateLimits(depth, maxEntries);
        var bounds = Lattice.GetFinestBounds(address);
        if (!BrickCoordinates.Overlaps(bounds, Bounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
        if (depth < Lattice.MaxDepth - 2)
            return new RegionResult(RegionOccupancy.Unresolved, QueryStop.InspectionDepth);

        UInt128 occupied = 0;
        foreach (var shard in _shards)
        {
            if (shard.Entries is null || !BrickCoordinates.Overlaps(bounds, shard.Bounds))
                continue;

            foreach (var (brick, entry) in shard.Entries)
            {
                if (maxEntries-- == 0)
                    return new RegionResult(RegionOccupancy.Unresolved, QueryStop.WorkBudget);

                var brickBounds = BrickCoordinates.BoundsOf(brick);
                if (!BrickCoordinates.Overlaps(bounds, brickBounds))
                    continue;
                if (entry.Nonresident)
                    return new RegionResult(RegionOccupancy.Unresolved, QueryStop.Nonresident);
                if (depth < Lattice.MaxDepth)
                    return new RegionResult(RegionOccupancy.Unresolved, QueryStop.InspectionDepth);

                occupied += (uint)CountInside(entry.Block, brickBounds, bounds);
            }
        }

        UInt128 width = (UInt128)(bounds.Max.X - bounds.Min.X);
        var result = occupied == 0 ? RegionOccupancy.Empty :
            occupied == width * width * width ? RegionOccupancy.Full : RegionOccupancy.Mixed;
        return new RegionResult(result, QueryStop.Complete);
    }

    internal void ValidateLimits(int maxDepth, int budget)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(budget);
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxDepth, Lattice.MaxDepth);
    }

    private static int CountInside(SpatialBlock64 block, GridBounds brick, GridBounds region)
    {
        var min = brick.Min;
        if (region.Min.X <= min.X && region.Min.Y <= min.Y && region.Min.Z <= min.Z
            && region.Max.X >= brick.Max.X && region.Max.Y >= brick.Max.Y && region.Max.Z >= brick.Max.Z)
            return block.Count;

        int count = 0;
        for (long z = Math.Max(min.Z, region.Min.Z); z < Math.Min(brick.Max.Z, region.Max.Z); z++)
        for (long y = Math.Max(min.Y, region.Min.Y); y < Math.Min(brick.Max.Y, region.Max.Y); y++)
        for (long x = Math.Max(min.X, region.Min.X); x < Math.Min(brick.Max.X, region.Max.X); x++)
        {
            if (block.IsOccupied(BrickCoordinates.LocalIndex(new GridPoint(x, y, z))))
                count++;
        }

        return count;
    }
}
