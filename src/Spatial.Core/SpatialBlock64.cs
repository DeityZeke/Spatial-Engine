using System.Numerics;

namespace SpatialLab;

internal enum Occupancy
{
    Empty,
    Mixed,
    Full
}

internal readonly record struct SpatialBlock64(ulong Mask)
{
    public bool IsEmpty => Mask == 0;
    public bool IsFull => Mask == ulong.MaxValue;
    public int Count => BitOperations.PopCount(Mask);

    // Each bit plane packs X, Y, Z in that order, low bits first.
    public static int Index(int x, int y, int z)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)x, 4u, nameof(x));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)y, 4u, nameof(y));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)z, 4u, nameof(z));
        return ((x & 1) | ((y & 1) << 1) | ((z & 1) << 2))
            | (((x >> 1) | ((y >> 1) << 1) | ((z >> 1) << 2)) << 3);
    }

    public bool IsOccupied(int index) => AnyOccupied(BitAt(index));

    public SpatialBlock64 WithOccupied(int index) => new(Mask | BitAt(index));

    public SpatialBlock64 WithoutOccupied(int index) => new(Mask & ~BitAt(index));

    public bool AnyOccupied(ulong regionMask) => (Mask & regionMask) != 0;

    public int CountOccupied(ulong regionMask) => BitOperations.PopCount(Mask & regionMask);

    public static ulong OctantMask(int octant)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)octant, 8u, nameof(octant));
        return 0xFFUL << (octant * 8);
    }

    public Occupancy ClassifyOctant(int octant)
    {
        ulong region = OctantMask(octant);
        ulong occupied = Mask & region;
        if (occupied == 0)
            return Occupancy.Empty;

        return occupied == region ? Occupancy.Full : Occupancy.Mixed;
    }

    private static ulong BitAt(int index)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)index, 64u, nameof(index));
        return 1UL << index;
    }
}
