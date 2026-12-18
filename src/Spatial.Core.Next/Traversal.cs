namespace Spatial.Next;

internal struct CellRayStepper
{
    private readonly VoxelRay _ray;
    private readonly int _shift;
    private readonly int _sx;
    private readonly int _sy;
    private readonly int _sz;
    private readonly double _exit;
    private long _x, _y, _z;
    private double _tx, _ty, _tz, _enter;

    public CellRayStepper(VoxelRay ray, GridBounds alignedBounds, int shift, RayInterval interval)
    {
        _ray = ray;
        _shift = shift;
        _enter = interval.Enter;
        _exit = interval.Exit;
        _sx = Math.Sign(ray.Direction.X);
        _sy = Math.Sign(ray.Direction.Y);
        _sz = Math.Sign(ray.Direction.Z);
        _x = Initial(alignedBounds.Min.X, alignedBounds.Max.X, ray.Origin.X, ray.Direction.X, shift, _enter);
        _y = Initial(alignedBounds.Min.Y, alignedBounds.Max.Y, ray.Origin.Y, ray.Direction.Y, shift, _enter);
        _z = Initial(alignedBounds.Min.Z, alignedBounds.Max.Z, ray.Origin.Z, ray.Direction.Z, shift, _enter);
        _tx = Exit(_x, _sx, _shift, ray.Origin.X, ray.Direction.X);
        _ty = Exit(_y, _sy, _shift, ray.Origin.Y, ray.Direction.Y);
        _tz = Exit(_z, _sz, _shift, ray.Origin.Z, ray.Direction.Z);
    }

    public bool MoveNext(out GridPoint key, out RayInterval interval)
    {
        if (_enter >= _exit)
        {
            key = default;
            interval = default;
            return false;
        }

        double next = Math.Min(_exit, Math.Min(_tx, Math.Min(_ty, _tz)));
        key = new GridPoint(_x, _y, _z);
        interval = new RayInterval(_enter, next);
        _enter = next;
        if (next == _exit)
            return true;

        if (_tx == next)
        {
            _x += _sx;
            _tx = Exit(_x, _sx, _shift, _ray.Origin.X, _ray.Direction.X);
        }
        if (_ty == next)
        {
            _y += _sy;
            _ty = Exit(_y, _sy, _shift, _ray.Origin.Y, _ray.Direction.Y);
        }
        if (_tz == next)
        {
            _z += _sz;
            _tz = Exit(_z, _sz, _shift, _ray.Origin.Z, _ray.Direction.Z);
        }
        return true;
    }

    public static bool Clip(VoxelRay ray, GridBounds bounds, out RayInterval interval)
    {
        double enter = 0, exit = ray.MaxParameter;
        bool overlaps = enter < exit
            && ClipAxis(bounds.Min.X, bounds.Max.X, ray.Origin.X, ray.Direction.X, ref enter, ref exit)
            && ClipAxis(bounds.Min.Y, bounds.Max.Y, ray.Origin.Y, ray.Direction.Y, ref enter, ref exit)
            && ClipAxis(bounds.Min.Z, bounds.Max.Z, ray.Origin.Z, ray.Direction.Z, ref enter, ref exit);
        interval = overlaps ? new RayInterval(enter, exit) : default;
        return overlaps;
    }

    internal static bool ClipAxis(long min, long max, double origin, double direction, ref double enter, ref double exit)
    {
        if (direction == 0)
            return origin >= min && origin < max;

        double a = (min - origin) / direction;
        double b = (max - origin) / direction;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter < exit;
    }

    internal static long Initial(long min, long max, double origin, double direction, int shift, double enter)
    {
        long first = min >> shift;
        long last = (max >> shift) - 1;
        double atEntry = Math.FusedMultiplyAdd(direction, enter, origin);
        long index = Math.Clamp((long)Math.Floor(atEntry / (1L << shift)), first, last);
        if (direction > 0)
        {
            while (index > first && ((index << shift) - origin) / direction > enter)
                index--;
            while (index < last && (((index + 1) << shift) - origin) / direction <= enter)
                index++;
        }
        else if (direction < 0)
        {
            while (index > first && ((index << shift) - origin) / direction <= enter)
                index--;
            while (index < last && (((index + 1) << shift) - origin) / direction > enter)
                index++;
        }

        return index;
    }

    private static double Exit(long index, int step, int shift, double origin, double direction) =>
        step == 0 ? double.PositiveInfinity : (((index + (step > 0 ? 1 : 0)) << shift) - origin) / direction;
}

internal static class BrickRayTraversal
{
    internal static void ValidateRay(VoxelRay ray)
    {
        const double limit = GridPoint.Limit;
        if (!(Math.Abs(ray.Origin.X) <= limit && Math.Abs(ray.Origin.Y) <= limit && Math.Abs(ray.Origin.Z) <= limit)
            || !double.IsFinite(ray.Direction.X) || !double.IsFinite(ray.Direction.Y) || !double.IsFinite(ray.Direction.Z)
            || ray.Direction == default || !double.IsFinite(ray.MaxParameter) || ray.MaxParameter < 0)
            throw new ArgumentOutOfRangeException(nameof(ray), "Use finest-grid domain units, finite parameters and a nonzero direction.");
    }
}

public sealed partial class OccupancyView
{
    // World is an aligned query envelope. Budget is physical probes, including cell tests.
    public RayResult Cast(GridBounds world, VoxelRay ray, RayQuery query = RayQuery.Closest,
        long budget = long.MaxValue, int inspectionDepth = 4)
    {
        BrickRayTraversal.ValidateRay(ray);
        if ((uint)inspectionDepth > 4) throw new ArgumentOutOfRangeException(nameof(inspectionDepth));
        if ((uint)query > 1) throw new ArgumentOutOfRangeException(nameof(query));
        world.Min.Validate();
        world.Max.Validate(0);
        if (world.Min.X >= world.Max.X || world.Min.Y >= world.Max.Y || world.Min.Z >= world.Max.Z)
            throw new ArgumentException("Empty or inverted bounds");
        if (budget < 0) throw new ArgumentOutOfRangeException(nameof(budget));
        if (((world.Min.X | world.Min.Y | world.Min.Z | world.Max.X | world.Max.Y | world.Max.Z) & 15) != 0)
            throw new ArgumentException("Expected aligned world");
        if (!CellRayStepper.Clip(ray, world, out var span)) return default;
        if (Mode != Travel.Direct)
        {
            if (Envelope is not GridBounds box || !CellRayStepper.Clip(ray, box, out var extent)) return default;
            span = new(Math.Max(span.Enter, extent.Enter), Math.Min(span.Exit, extent.Exit));
            if (span.Enter >= span.Exit) return default;
        }
        bool gap = false;
        if (Mode != Travel.Coarse)
            return Scan(world, ray, query, span, ref gap, ref budget, inspectionDepth) ?? End(gap);

        // Coarse grid may extend beyond world. Only the clipped interval is traversed.
        const long max = GridPoint.Limit;
        var regions = new CellRayStepper(ray, new(new(-max, -max, -max), new(max, max, max)), 10, span);
        while (regions.MoveNext(out var key, out var segment))
        {
            if (budget-- == 0) return Exhausted(gap);
            if (!Summary!.ContainsKey(key))
            {
                continue;
            }
            var result = Scan(world, ray, query, segment, ref gap, ref budget, inspectionDepth);
            if (result.HasValue) return result.Value;
        }
        return End(gap);
    }

    private static RayResult End(bool gap) => gap ? new(RayProof.Unresolved, QueryStop.Nonresident) : default;
    private static RayResult Exhausted(bool gap) => new(RayProof.Unresolved, QueryStop.WorkBudget, null,
        gap ? QueryStop.Nonresident : QueryStop.Complete);

    private RayResult? Scan(GridBounds world, VoxelRay ray, RayQuery query, RayInterval interval,
        ref bool gap, ref long budget, int inspectionDepth)
    {
        var chunks = new CellRayStepper(ray, world, 4, interval);
        while (chunks.MoveNext(out var key, out var segment))
        {
            if (budget-- == 0) return Exhausted(gap);
            var b = Find(key);
            if (!b.Present) continue;
            if (inspectionDepth < 4) return new(RayProof.Unresolved, QueryStop.InspectionDepth, null,
                gap ? QueryStop.Nonresident : QueryStop.Complete);
            var p = new GridPoint(key.X << 4, key.Y << 4, key.Z << 4);
            var cells = new CellRayStepper(ray, new(p, new(p.X + 16, p.Y + 16, p.Z + 16)), 0, segment);
            while (cells.MoveNext(out var cell, out var hit))
            {
                if (budget-- == 0) return Exhausted(gap);
                switch (b.Point(Address.Encode(cell)))
                {
                    case PointOccupancy.Nonresident: gap = true; break;
                    case PointOccupancy.Occupied:
                        if (query == RayQuery.Any) return new(RayProof.Hit, QueryStop.Complete);
                        return gap ? new(RayProof.Unresolved, QueryStop.Nonresident, new(cell, hit)) :
                            new(RayProof.Hit, QueryStop.Complete, new(cell, hit));
                }
            }
        }
        return null;
    }
}
