namespace SpatialLab;

internal readonly record struct VoxelVisit(VoxelCell Cell, RayInterval Interval, bool Occupied);

internal static class BlockRayTraversal
{
    // Three internal planes per axis, plus the first cell.
    public const int MaxVisits = 10;

    public static bool AnyHit(SpatialBlock64 block, VoxelRay ray)
    {
        Validate(ray);
        if (block.IsEmpty || !Clip(ray, out var interval))
            return false;

        return block.IsFull || Walk(block.Mask, ray, default, interval, default, out _, out _);
    }

    public static bool TryFirstHit(SpatialBlock64 block, VoxelRay ray, out VoxelHit hit)
    {
        Validate(ray);
        hit = default;
        return !block.IsEmpty && Clip(ray, out var interval)
            && Walk(block.Mask, ray, default, interval, default, out hit, out _);
    }

    public static bool TryClip(VoxelRay ray, out RayInterval interval)
    {
        Validate(ray);
        return Clip(ray, out interval);
    }

    /// <summary>Records the visited prefix through the first hit. The block interval describes the whole clipped ray.</summary>
    public static bool Trace(
        SpatialBlock64 block, VoxelRay ray, Span<VoxelVisit> visits,
        out int visitCount, out RayInterval blockInterval, out VoxelHit hit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(visits.Length, MaxVisits, nameof(visits));
        Validate(ray);
        visitCount = 0;
        hit = default;
        return Clip(ray, out blockInterval)
            && Walk(block.Mask, ray, default, blockInterval, visits, out hit, out visitCount);
    }

    // Use domain plane coordinates directly. Translating the origin and restarting t can round a seam differently.
    internal static bool Walk(
        ulong occupancy, VoxelRay ray, GridPoint brickMin, RayInterval interval, Span<VoxelVisit> visits,
        out VoxelHit hit, out int visitCount)
    {
        var origin = ray.Origin;
        var direction = ray.Direction;
        int stepX = Math.Sign(direction.X);
        int stepY = Math.Sign(direction.Y);
        int stepZ = Math.Sign(direction.Z);
        double enter = interval.Enter;
        int x = InitialCell(origin.X, direction.X, enter, brickMin.X);
        int y = InitialCell(origin.Y, direction.Y, enter, brickMin.Y);
        int z = InitialCell(origin.Z, direction.Z, enter, brickMin.Z);
        double nextX = ExitTime(x, stepX, origin.X, direction.X, brickMin.X);
        double nextY = ExitTime(y, stepY, origin.Y, direction.Y, brickMin.Y);
        double nextZ = ExitTime(z, stepZ, origin.Z, direction.Z, brickMin.Z);
        visitCount = 0;

        while (true)
        {
            double next = Math.Min(nextX, Math.Min(nextY, nextZ));
            double exit = Math.Min(next, interval.Exit);
            if (enter < exit)
            {
                bool occupied = (occupancy & (1UL << SpatialBlock64.Index(x, y, z))) != 0;
                if (!visits.IsEmpty)
                    visits[visitCount++] = new VoxelVisit(new VoxelCell(x, y, z), new RayInterval(enter, exit), occupied);

                if (occupied)
                {
                    hit = new VoxelHit(new VoxelCell(x, y, z), new RayInterval(enter, exit));
                    return true;
                }
            }

            if (exit == interval.Exit)
                break;

            // Advance all coincident planes. Side cells touched only at the tie have zero measure.
            if (nextX == next)
            {
                x += stepX;
                nextX = ExitTime(x, stepX, origin.X, direction.X, brickMin.X);
            }
            if (nextY == next)
            {
                y += stepY;
                nextY = ExitTime(y, stepY, origin.Y, direction.Y, brickMin.Y);
            }
            if (nextZ == next)
            {
                z += stepZ;
                nextZ = ExitTime(z, stepZ, origin.Z, direction.Z, brickMin.Z);
            }
            enter = next;
        }

        hit = default;
        return false;
    }

    private static bool Clip(VoxelRay ray, out RayInterval interval)
    {
        double enter = 0;
        double exit = ray.MaxParameter;
        bool intersects = exit > 0
            && ClipAxis(ray.Origin.X, ray.Direction.X, ref enter, ref exit)
            && ClipAxis(ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
            && ClipAxis(ray.Origin.Z, ray.Direction.Z, ref enter, ref exit);
        interval = intersects ? new RayInterval(enter, exit) : default;
        return intersects;
    }

    private static bool ClipAxis(double origin, double direction, ref double enter, ref double exit)
    {
        if (direction == 0)
            return origin >= 0 && origin < 4;

        double atMin = -origin / direction;
        double atMax = (4 - origin) / direction;
        enter = Math.Max(enter, Math.Min(atMin, atMax));
        exit = Math.Min(exit, Math.Max(atMin, atMax));
        return enter < exit;
    }

    internal static int InitialCell(double origin, double direction, double entry, long min)
    {
        // Compare plane parameters directly so setup and stepping use the same rounding.
        if (direction > 0)
        {
            if ((min + 2 - origin) / direction <= entry)
                return (min + 3 - origin) / direction <= entry ? 3 : 2;

            return (min + 1 - origin) / direction <= entry ? 1 : 0;
        }

        if (direction < 0)
        {
            if ((min + 2 - origin) / direction <= entry)
                return (min + 1 - origin) / direction <= entry ? 0 : 1;

            return (min + 3 - origin) / direction <= entry ? 2 : 3;
        }

        // The stationary axis was clipped to [min, min + 4). Translating
        // the double first can round across an interior plane or past cell 3.
        return (int)((long)Math.Floor(origin) - min);
    }

    internal static double ExitTime(int index, int step, double origin, double direction, long min) =>
        step == 0 ? double.PositiveInfinity : (min + index + (step > 0 ? 1 : 0) - origin) / direction;

    internal static void Validate(VoxelRay ray)
    {
        if (!IsLocal(ray.Origin.X) || !IsLocal(ray.Origin.Y) || !IsLocal(ray.Origin.Z)
            || !double.IsFinite(ray.Direction.X) || !double.IsFinite(ray.Direction.Y) || !double.IsFinite(ray.Direction.Z)
            || ray.Direction == default
            || !double.IsFinite(ray.MaxParameter) || ray.MaxParameter < 0)
            throw new ArgumentOutOfRangeException(nameof(ray), "Use a finite local origin, a finite nonzero direction and a finite nonnegative parameter limit.");
    }

    private static bool IsLocal(double value) => Math.Abs(value) <= VoxelRay.MaxOriginMagnitude;
}
