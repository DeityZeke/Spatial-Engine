using System.Runtime.CompilerServices;

namespace SpatialLab;

// The coordinates and query share the lattice's range, scaled by at most eight.
// A full-range delta is below 2^55 and the sum of three squares fits UInt128.
internal readonly struct LatticeDistance
{
    public readonly GridPoint Query;
    public readonly int Scale;
    private readonly bool _narrow;

    public LatticeDistance(GridPoint query, int scale, GridBounds represented)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)scale, 3u);
        long exclusive = DomainLattice.MaxFinestCoordinateExclusive << scale;
        if (!Inside(query, exclusive))
            throw new ArgumentOutOfRangeException(nameof(query), "Distance query exceeds the scaled lattice.");
        Query = query;
        Scale = scale;
        const long narrow = 1L << 30;
        _narrow = Inside(query, narrow) && Inside(TreeCoordinates.RootMin(represented.Min, scale), narrow)
            && Inside(TreeCoordinates.RootMin(represented.Max, scale), narrow);
    }

    private static bool Inside(GridPoint point, long max) => point.X >= -max && point.X < max
        && point.Y >= -max && point.Y < max && point.Z >= -max && point.Z < max;

    public GridPoint Closest(GridPoint min, int shift)
    {
        long width = (1L << (shift + Scale)) - 1;
        long x = min.X << Scale, y = min.Y << Scale, z = min.Z << Scale;
        return new(Math.Clamp(Query.X, x, x + width), Math.Clamp(Query.Y, y, y + width), Math.Clamp(Query.Z, z, z + width));
    }

    public UInt128 Lower(GridPoint min, int shift) => Point(Closest(min, shift));

    public UInt128 Lower(GridBounds bounds)
    {
        var min = TreeCoordinates.RootMin(bounds.Min, Scale);
        var max = TreeCoordinates.RootMin(bounds.Max, Scale);
        return Point(new(Math.Clamp(Query.X, min.X, max.X - 1), Math.Clamp(Query.Y, min.Y, max.Y - 1),
            Math.Clamp(Query.Z, min.Z, max.Z - 1)));
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public UInt128 Point(GridPoint point)
    {
        long x = Query.X - point.X, y = Query.Y - point.Y, z = Query.Z - point.Z;
        // When narrow the three squares fit UInt64, including loose nominal child endpoints.
        if (_narrow && (Math.Abs(x) | Math.Abs(y) | Math.Abs(z)) < (1L << 31))
            return (ulong)(x * x) + (ulong)(y * y) + (ulong)(z * z);
        return Square(x) + Square(y) + Square(z);
    }

    public void ChildAxes(GridPoint min, int shift, int step, Span<UInt128> axes)
    {
        long width = 1L << (shift + Scale);
        for (int i = 0; i < 1 << step; i++)
        {
            long x = (min.X << Scale) + i * width;
            long y = (min.Y << Scale) + i * width;
            long z = (min.Z << Scale) + i * width;
            axes[i] = Square(Query.X - Math.Clamp(Query.X, x, x + width - 1));
            axes[4 + i] = Square(Query.Y - Math.Clamp(Query.Y, y, y + width - 1));
            axes[8 + i] = Square(Query.Z - Math.Clamp(Query.Z, z, z + width - 1));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static UInt128 ChildLower(int key, ReadOnlySpan<UInt128> axes) =>
        axes[(key & 1) | ((key >> 2) & 2)] + axes[4 + (((key >> 1) & 1) | ((key >> 3) & 2))]
        + axes[8 + (((key >> 2) & 1) | ((key >> 4) & 2))];

    private static UInt128 Square(long value)
    {
        ulong magnitude = (ulong)Math.Abs(value);
        return (UInt128)magnitude * magnitude;
    }

    public GridBounds Envelope(UInt128 cutoff)
    {
        if (cutoff >= UInt128.One << 112)
            return new(new(DomainLattice.MinFinestCoordinate, DomainLattice.MinFinestCoordinate, DomainLattice.MinFinestCoordinate),
                new(DomainLattice.MaxFinestCoordinateExclusive, DomainLattice.MaxFinestCoordinateExclusive, DomainLattice.MaxFinestCoordinateExclusive));
        ulong radius = (ulong)Math.Sqrt((double)cutoff);
        while ((UInt128)radius * radius < cutoff)
            radius++;
        long r = (long)radius;
        return new(new((Query.X - r) >> Scale, (Query.Y - r) >> Scale, (Query.Z - r) >> Scale),
            new(((Query.X + r) >> Scale) + 1, ((Query.Y + r) >> Scale) + 1, ((Query.Z + r) >> Scale) + 1));
    }
}
