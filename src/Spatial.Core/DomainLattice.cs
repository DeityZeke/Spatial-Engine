namespace SpatialLab;

/// <summary>A binary lattice in one domain-local coordinate frame.</summary>
public sealed class DomainLattice
{
    public const int MaximumDepth = 30;
    public const long MinFinestCoordinate = -(1L << 51);
    public const long MaxFinestCoordinateExclusive = 1L << 51;

    private readonly int _finestExponentX;
    private readonly int _finestExponentY;
    private readonly int _finestExponentZ;
    private readonly int _largestRootExponent;
    private readonly long _minRoot;
    private readonly long _maxRootExclusive;

    public DomainLattice(int maxDepth, int rootExponentX, int rootExponentY, int rootExponentZ)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxDepth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxDepth, MaximumDepth);
        ValidateRootExponent(rootExponentX, nameof(rootExponentX));
        ValidateRootExponent(rootExponentY, nameof(rootExponentY));
        ValidateRootExponent(rootExponentZ, nameof(rootExponentZ));

        MaxDepth = maxDepth;
        _finestExponentX = rootExponentX - maxDepth;
        _finestExponentY = rootExponentY - maxDepth;
        _finestExponentZ = rootExponentZ - maxDepth;
        _largestRootExponent = Math.Max(rootExponentX, Math.Max(rootExponentY, rootExponentZ));
        _minRoot = MinFinestCoordinate >> maxDepth;
        _maxRootExclusive = MaxFinestCoordinateExclusive >> maxDepth;
    }

    public int MaxDepth { get; }

    public CellAddress Resolve(DomainPoint position, int depth)
    {
        ValidateDepth(depth);
        return Encode(new GridPoint(
            ToFinestIndex(position.X, _finestExponentX),
            ToFinestIndex(position.Y, _finestExponentY),
            ToFinestIndex(position.Z, _finestExponentZ)), depth);
    }

    /// <summary>Returns the containing logical cell center without constructing an address or its bounds.</summary>
    public DomainPoint QuantizeToCenter(DomainPoint position, int depth)
    {
        ValidateDepth(depth);
        int shift = MaxDepth - depth;
        return new(
            CenterAxis(position.X, _finestExponentX, shift),
            CenterAxis(position.Y, _finestExponentY, shift),
            CenterAxis(position.Z, _finestExponentZ, shift));

        static double CenterAxis(double value, int exponent, int shift) =>
            Math.ScaleB((ToFinestIndex(value, exponent) >> shift) + 0.5, exponent + shift);
    }

    /// <summary>Prepares binary scale factors for repeated operations at one depth.</summary>
    public LatticeQuantizer PrepareQuantization(int depth)
    {
        ValidateDepth(depth);
        return new(this, depth, MaxDepth - depth,
            Scale(1, 1, 1), GetCellSize(depth));
    }

    /// <summary>Converts a domain-local ray to finest-grid units without changing its parameter interval.</summary>
    /// <remarks>A unit domain direction gives domain-local distance as the parameter, even on an anisotropic lattice.</remarks>
    public VoxelRay ToFinestRay(VoxelRay domainRay)
    {
        var origin = domainRay.Origin;
        var direction = domainRay.Direction;
        var result = new VoxelRay(
            new(ScaleOrigin(origin.X, _finestExponentX), ScaleOrigin(origin.Y, _finestExponentY), ScaleOrigin(origin.Z, _finestExponentZ)),
            new(Math.ScaleB(direction.X, -_finestExponentX), Math.ScaleB(direction.Y, -_finestExponentY), Math.ScaleB(direction.Z, -_finestExponentZ)),
            domainRay.MaxParameter);
        BrickRayTraversal.ValidateRay(result);
        return result;

        static double ScaleOrigin(double value, int exponent)
        {
            double scaled = Math.ScaleB(value, -exponent);
            // Preserve the negative half-open side when an origin underflows toward zero.
            return scaled == 0 && value < 0 ? -double.Epsilon : scaled;
        }
    }

    public CellAddress ResolveFinest(GridPoint position, int depth)
    {
        ValidateDepth(depth);
        if (!InRange(position, MinFinestCoordinate, MaxFinestCoordinateExclusive))
            throw new ArgumentOutOfRangeException(nameof(position), "Position is outside the configured lattice.");

        return Encode(position, depth);
    }

    public DomainPoint GetCellSize(int depth)
    {
        ValidateDepth(depth);
        int remaining = MaxDepth - depth;
        return Scale(1L << remaining, 1L << remaining, 1L << remaining);
    }

    public GridBounds GetFinestBounds(CellAddress address)
    {
        ValidateAddress(address);
        int remaining = MaxDepth - address.Depth;
        long width = 1L << remaining;
        var min = new GridPoint(
            ((address.Root.X << address.Depth) + address.Local.X) << remaining,
            ((address.Root.Y << address.Depth) + address.Local.Y) << remaining,
            ((address.Root.Z << address.Depth) + address.Local.Z) << remaining);
        return new GridBounds(min, new GridPoint(min.X + width, min.Y + width, min.Z + width));
    }

    public DomainBounds GetBounds(CellAddress address)
    {
        var (min, max) = GetFinestBounds(address);
        return new DomainBounds(Scale(min.X, min.Y, min.Z), Scale(max.X, max.Y, max.Z));
    }

    public DomainPoint GetCenter(CellAddress address)
    {
        var (min, max) = GetFinestBounds(address);
        double halfWidth = (max.X - min.X) * 0.5;
        return Scale(min.X + halfWidth, min.Y + halfWidth, min.Z + halfWidth);
    }

    public bool TryGetParent(CellAddress address, out CellAddress parent)
    {
        ValidateAddress(address);
        if (address.Depth == 0)
        {
            parent = default;
            return false;
        }

        var local = address.Local;
        parent = new CellAddress(address.Root, new GridPoint(local.X >> 1, local.Y >> 1, local.Z >> 1), address.Depth - 1);
        return true;
    }

    public CellAddress GetChild(CellAddress address, int octant)
    {
        ValidateAddress(address);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)octant, 8u, nameof(octant));
        if (address.Depth == MaxDepth)
            throw new InvalidOperationException("The finest supported cell has no children.");

        var local = address.Local;
        var child = new GridPoint(
            (local.X << 1) + (octant & 1),
            (local.Y << 1) + ((octant >> 1) & 1),
            (local.Z << 1) + ((octant >> 2) & 1));
        return new CellAddress(address.Root, child, address.Depth + 1);
    }

    /// <summary>Matches the largest cell edge. Nearest uses absolute difference and favors the finer cell on a tie.</summary>
    public bool TrySelectDepth(double size, SizeRounding rounding, out int depth)
    {
        if (!double.IsFinite(size) || size <= 0)
            throw new ArgumentOutOfRangeException(nameof(size), "Cell size must be finite and positive.");
        if ((uint)rounding > (uint)SizeRounding.Nearest)
            throw new ArgumentOutOfRangeException(nameof(rounding));

        double rootWidth = Math.ScaleB(1, _largestRootExponent);
        if (size > rootWidth)
        {
            depth = 0;
            return rounding != SizeRounding.NoFiner;
        }

        double finestWidth = Math.ScaleB(1, _largestRootExponent - MaxDepth);
        if (size < finestWidth)
        {
            depth = MaxDepth;
            return rounding != SizeRounding.NoCoarser;
        }

        double width = rootWidth;
        for (depth = 0; width > size; depth++)
            width *= 0.5;

        if (width == size || rounding == SizeRounding.NoCoarser)
            return true;

        if (rounding == SizeRounding.NoFiner || width * 2 - size < size - width)
            depth--;
        return true;
    }

    private CellAddress Encode(GridPoint finest, int depth)
    {
        int shift = MaxDepth - depth;
        long x = finest.X >> shift;
        long y = finest.Y >> shift;
        long z = finest.Z >> shift;
        long mask = (1L << depth) - 1;
        return new CellAddress(
            new GridPoint(x >> depth, y >> depth, z >> depth),
            new GridPoint(x & mask, y & mask, z & mask), depth);
    }

    private DomainPoint Scale(double x, double y, double z) => new(
        Math.ScaleB(x, _finestExponentX),
        Math.ScaleB(y, _finestExponentY),
        Math.ScaleB(z, _finestExponentZ));

    private static long ToFinestIndex(double coordinate, int exponent)
    {
        return ToFinestIndexScaled(coordinate, Math.ScaleB(coordinate, -exponent));
    }

    internal static long ToFinestIndexScaled(double coordinate, double scaled)
    {
        ValidateFinestScale(scaled);
        // A negative subnormal may scale to zero. It still lies below the origin.
        return scaled == 0 && coordinate < 0 ? -1 : (long)Math.Floor(scaled);
    }

    internal static void ValidateFinestScale(double scaled)
    {
        if (!double.IsFinite(scaled) || scaled < MinFinestCoordinate || scaled >= MaxFinestCoordinateExclusive)
            throw new ArgumentOutOfRangeException("coordinate", "Coordinate is nonfinite or outside the lattice.");
    }

    private void ValidateAddress(CellAddress address)
    {
        ValidateDepth(address.Depth);
        if (!InRange(address.Root, _minRoot, _maxRootExclusive)
            || !InRange(address.Local, 0, 1L << address.Depth))
            throw new ArgumentOutOfRangeException(nameof(address), "Root or local index is outside its supported range.");
    }

    private void ValidateDepth(int depth)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(depth);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(depth, MaxDepth);
    }

    private static void ValidateRootExponent(int exponent, string parameter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(exponent, -20, parameter);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(exponent, 30, parameter);
    }

    private static bool InRange(GridPoint point, long min, long max) =>
        point.X >= min && point.X < max &&
        point.Y >= min && point.Y < max &&
        point.Z >= min && point.Z < max;
}
