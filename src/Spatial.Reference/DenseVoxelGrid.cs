namespace SpatialLab.Reference;

/// <summary>Row-major dense storage and independent per-voxel slab intersections.</summary>
public sealed class DenseVoxelGrid
{
    private readonly bool[] _cells;

    public DenseVoxelGrid(int width, int height, int depth)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(depth);
        Width = width;
        Height = height;
        Depth = depth;
        _cells = new bool[checked(width * height * depth)];
    }

    public int Width { get; }
    public int Height { get; }
    public int Depth { get; }

    public bool this[int x, int y, int z]
    {
        get => _cells[Index(x, y, z)];
        set => _cells[Index(x, y, z)] = value;
    }

    public bool TryFirstHit(VoxelRay ray, out VoxelHit hit)
    {
        Validate(ray);
        hit = default;
        double earliest = ray.MaxParameter;
        for (int z = 0; z < Depth; z++)
        for (int y = 0; y < Height; y++)
        for (int x = 0; x < Width; x++)
        {
            if (!this[x, y, z])
                continue;

            var cell = new VoxelCell(x, y, z);
            if (Intersect(cell, ray, out var interval) && interval.Enter < earliest)
            {
                earliest = interval.Enter;
                hit = new VoxelHit(cell, interval);
            }
        }

        return earliest < ray.MaxParameter;
    }

    public static bool TryIntersectCell(VoxelCell cell, VoxelRay ray, out RayInterval interval)
    {
        Validate(ray);
        return Intersect(cell, ray, out interval);
    }

    private static bool Intersect(VoxelCell cell, VoxelRay ray, out RayInterval interval)
    {
        var x = Slab(cell.X, ray.Origin.X, ray.Direction.X);
        var y = Slab(cell.Y, ray.Origin.Y, ray.Direction.Y);
        var z = Slab(cell.Z, ray.Origin.Z, ray.Direction.Z);
        double begin = Math.Max(0, Math.Max(x.Enter, Math.Max(y.Enter, z.Enter)));
        double end = Math.Min(ray.MaxParameter, Math.Min(x.Exit, Math.Min(y.Exit, z.Exit)));
        interval = begin < end ? new RayInterval(begin, end) : default;
        return begin < end;
    }

    private static RayInterval Slab(int index, double origin, double direction)
    {
        double min = index;
        double max = min + 1;
        if (direction < 0)
            return new RayInterval((max - origin) / direction, (min - origin) / direction);
        if (direction > 0)
            return new RayInterval((min - origin) / direction, (max - origin) / direction);

        return origin >= min && origin < max
            ? new RayInterval(double.NegativeInfinity, double.PositiveInfinity)
            : new RayInterval(double.PositiveInfinity, double.NegativeInfinity);
    }

    private int Index(int x, int y, int z)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)x, (uint)Width, nameof(x));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)y, (uint)Height, nameof(y));
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)z, (uint)Depth, nameof(z));
        return (z * Height + y) * Width + x;
    }

    private static void Validate(VoxelRay ray)
    {
        var origin = ray.Origin;
        var direction = ray.Direction;
        if (!(Math.Abs(origin.X) <= VoxelRay.MaxOriginMagnitude
            && Math.Abs(origin.Y) <= VoxelRay.MaxOriginMagnitude
            && Math.Abs(origin.Z) <= VoxelRay.MaxOriginMagnitude
            && double.IsFinite(direction.X) && double.IsFinite(direction.Y) && double.IsFinite(direction.Z)
            && (direction.X != 0 || direction.Y != 0 || direction.Z != 0)
            && ray.MaxParameter >= 0 && double.IsFinite(ray.MaxParameter)))
            throw new ArgumentOutOfRangeException(nameof(ray));
    }
}
