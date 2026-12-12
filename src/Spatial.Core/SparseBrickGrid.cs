using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

public enum PointOccupancy { Empty, Occupied, Nonresident }
internal enum BrickKind { Empty, Resident, Nonresident }

internal readonly record struct BrickEntry(BrickKind Kind, SpatialBlock64 Block)
{
    public bool Nonresident => Kind == BrickKind.Nonresident;

    public static BrickEntry FromBlock(SpatialBlock64 block) =>
        block.IsEmpty ? default : new BrickEntry(BrickKind.Resident, block);
}

internal readonly record struct BrickMemory(
    int DirectoryEntries, int ResidentBricks, int NonresidentBricks, long OccupiedVoxels,
    int DirectoryCapacity, long OccupancyPayloadBytes, long ReservedKeyAndValueBytes);

/// <summary>One writer stages changes. Readers hold immutable published views.</summary>
internal sealed class SparseBrickGrid
{
    private BrickDirectoryShard[] _publishedShards = new BrickDirectoryShard[BrickCoordinates.ShardCount];
    private BrickGridSnapshot _published;
    private Dictionary<GridPoint, BrickEntry>?[]? _pending;
    private ulong _dirty;

    public SparseBrickGrid(DomainLattice lattice)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        _published = new BrickGridSnapshot(lattice, _publishedShards, 0);
    }

    public BrickGridSnapshot Published => Volatile.Read(ref _published);

    internal void Discard()
    {
        _pending = null;
        _dirty = 0;
    }

    public void SetCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        var brick = BrickCoordinates.OfCell(cell);
        int index = BrickCoordinates.LocalIndex(cell);
        BrickEntry previous = ReadStaged(brick);
        if (previous.Nonresident)
            throw new InvalidOperationException("Load the brick before editing a nonresident cell.");
        var next = occupied ? previous.Block.WithOccupied(index) : previous.Block.WithoutOccupied(index);
        Stage(brick, BrickEntry.FromBlock(next), previous);
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, BrickEntry.FromBlock(block), ReadStaged(brick));
    }

    public void SetNonresident(GridPoint brick)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, new BrickEntry(BrickKind.Nonresident, default), ReadStaged(brick));
    }

    public BrickGridSnapshot Publish()
    {
        if (_pending is null)
            return Published;

        var shards = (BrickDirectoryShard[])_publishedShards.Clone();
        ulong dirty = _dirty;
        while (dirty != 0)
        {
            int index = BitOperations.TrailingZeroCount(dirty);
            shards[index] = BrickDirectoryShard.Create(_pending[index]!);
            dirty &= dirty - 1;
        }

        var snapshot = new BrickGridSnapshot(Published.Lattice, shards, Published.Revision + 1);
        _pending = null;
        _dirty = 0;
        _publishedShards = shards;
        Volatile.Write(ref _published, snapshot);
        return snapshot;
    }

    private BrickEntry ReadStaged(GridPoint brick)
    {
        int index = BrickCoordinates.Shard(brick);
        var entries = _pending?[index] ?? _publishedShards[index].Entries;
        return entries is not null && entries.TryGetValue(brick, out var entry) ? entry : default;
    }

    private void Stage(GridPoint brick, BrickEntry next, BrickEntry previous)
    {
        if (next == previous)
            return;

        int index = BrickCoordinates.Shard(brick);
        _pending ??= new Dictionary<GridPoint, BrickEntry>?[BrickCoordinates.ShardCount];
        var entries = _pending[index] ??= _publishedShards[index].Entries is { } published
            ? new Dictionary<GridPoint, BrickEntry>(published)
            : new Dictionary<GridPoint, BrickEntry>();
        if (next.Kind == BrickKind.Empty)
            entries.Remove(brick);
        else
            entries[brick] = next;
        _dirty |= 1UL << index;
    }
}

internal readonly record struct BrickDirectoryShard(
    Dictionary<GridPoint, BrickEntry>? Entries, GridBounds Bounds, BrickMemory Memory)
{
    public static BrickDirectoryShard Create(Dictionary<GridPoint, BrickEntry> entries)
    {
        if (entries.Count == 0)
            return default;

        var bounds = BrickCoordinates.EmptyBounds;
        int resident = 0;
        long voxels = 0;
        foreach (var (brick, entry) in entries)
        {
            bounds = BrickCoordinates.Union(bounds, BrickCoordinates.BoundsOf(brick));
            if (entry.Nonresident)
                continue;

            resident++;
            voxels += entry.Block.Count;
        }

        int capacity = entries.EnsureCapacity(0);
        var memory = new BrickMemory(entries.Count, resident, entries.Count - resident, voxels, capacity,
            resident * (long)sizeof(ulong), capacity * (long)(Unsafe.SizeOf<GridPoint>() + Unsafe.SizeOf<BrickEntry>()));
        return new BrickDirectoryShard(entries, bounds, memory);
    }
}

internal static class BrickCoordinates
{
    public const int ShardCount = 64;
    private const long MinBrick = DomainLattice.MinFinestCoordinate >> 2;
    private const long MaxBrickExclusive = DomainLattice.MaxFinestCoordinateExclusive >> 2;

    public static GridBounds EmptyBounds => new(
        new GridPoint(long.MaxValue, long.MaxValue, long.MaxValue),
        new GridPoint(long.MinValue, long.MinValue, long.MinValue));

    public static GridPoint OfCell(GridPoint cell) => new(cell.X >> 2, cell.Y >> 2, cell.Z >> 2);

    public static int LocalIndex(GridPoint cell) => SpatialBlock64.Index(
        (int)(cell.X & 3), (int)(cell.Y & 3), (int)(cell.Z & 3));

    public static GridPoint MinCell(GridPoint brick) => new(brick.X << 2, brick.Y << 2, brick.Z << 2);

    public static GridBounds BoundsOf(GridPoint brick)
    {
        var min = MinCell(brick);
        return new GridBounds(min, new GridPoint(min.X + 4, min.Y + 4, min.Z + 4));
    }

    public static int Shard(GridPoint brick) => (int)(unchecked((uint)brick.GetHashCode() * 0x9E3779B9u) >> 26);

    public static GridBounds Union(GridBounds a, GridBounds b) => new(
        new GridPoint(Math.Min(a.Min.X, b.Min.X), Math.Min(a.Min.Y, b.Min.Y), Math.Min(a.Min.Z, b.Min.Z)),
        new GridPoint(Math.Max(a.Max.X, b.Max.X), Math.Max(a.Max.Y, b.Max.Y), Math.Max(a.Max.Z, b.Max.Z)));

    public static bool Overlaps(GridBounds a, GridBounds b) =>
        a.Min.X < b.Max.X && a.Max.X > b.Min.X &&
        a.Min.Y < b.Max.Y && a.Max.Y > b.Min.Y &&
        a.Min.Z < b.Max.Z && a.Max.Z > b.Min.Z;

    public static void ValidateBrick(GridPoint brick)
    {
        if (!InRange(brick, MinBrick, MaxBrickExclusive))
            throw new ArgumentOutOfRangeException(nameof(brick));
    }

    public static void ValidateCell(GridPoint cell)
    {
        if (!InRange(cell, DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive))
            throw new ArgumentOutOfRangeException(nameof(cell));
    }

    private static bool InRange(GridPoint point, long min, long max) =>
        point.X >= min && point.X < max && point.Y >= min && point.Y < max && point.Z >= min && point.Z < max;

    public static int CountInside(SpatialBlock64 block, GridBounds brick, GridBounds region)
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
            if (block.IsOccupied(LocalIndex(new GridPoint(x, y, z))))
                count++;
        }

        return count;
    }
}
