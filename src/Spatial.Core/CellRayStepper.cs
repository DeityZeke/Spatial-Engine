// Linked into both occupancy libraries. Each compilation uses its own ray and grid types.
#if SPATIAL_NEXT_STEPPER
namespace Spatial.Next;
#else
namespace SpatialLab;
#endif

/// <summary>Traverses regular, globally aligned boxes over an already clipped parameter interval.</summary>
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

#if !SPATIAL_NEXT_STEPPER
    public CellRayStepper(VoxelRay ray, GridBounds alignedBounds, int shift, RayInterval interval, int sx, int sy, int sz)
    {
        _ray = ray;
        _shift = shift;
        _enter = interval.Enter;
        _exit = interval.Exit;
        _sx = sx;
        _sy = sy;
        _sz = sz;
        _x = Initial(alignedBounds.Min.X, alignedBounds.Max.X, ray.Origin.X, ray.Direction.X, shift, _enter);
        _y = Initial(alignedBounds.Min.Y, alignedBounds.Max.Y, ray.Origin.Y, ray.Direction.Y, shift, _enter);
        _z = Initial(alignedBounds.Min.Z, alignedBounds.Max.Z, ray.Origin.Z, ray.Direction.Z, shift, _enter);
        _tx = Exit(_x, _sx, _shift, ray.Origin.X, ray.Direction.X);
        _ty = Exit(_y, _sy, _shift, ray.Origin.Y, ray.Direction.Y);
        _tz = Exit(_z, _sz, _shift, ray.Origin.Z, ray.Direction.Z);
    }

    private CellRayStepper(VoxelRay ray, GridBounds bounds, int shift, RayInterval interval, RaySigns signs)
    {
        _ray = ray;
        _shift = shift;
        _enter = interval.Enter;
        _exit = interval.Exit;
        _sx = signs.X;
        _sy = signs.Y;
        _sz = signs.Z;
        (_x, _tx) = BeginAxis(bounds.Min.X, bounds.Max.X, ray.Origin.X, ray.Direction.X, _sx, shift, interval);
        (_y, _ty) = BeginAxis(bounds.Min.Y, bounds.Max.Y, ray.Origin.Y, ray.Direction.Y, _sy, shift, interval);
        (_z, _tz) = BeginAxis(bounds.Min.Z, bounds.Max.Z, ray.Origin.Z, ray.Direction.Z, _sz, shift, interval);
    }

    public static CellRayStepper AlongAxis(VoxelRay ray, GridBounds bounds, int shift, RayInterval interval, RaySigns signs) =>
        new(ray, bounds, shift, interval, signs);

    private static (long Index, double Crossing) BeginAxis(long min, long max, double origin, double direction,
        int step, int shift, RayInterval interval)
    {
        if (step == 0)
            return (Stationary(origin, shift), double.PositiveInfinity);

        long index = Initial(min, max, origin, direction, shift, interval.Enter);
        long far = step > 0 ? (max >> shift) - 1 : min >> shift;
        // The caller has already clipped to this volume. Its exit dominates the outer plane.
        return (index, index == far ? interval.Exit : Exit(index, step, shift, origin, direction));
    }
#endif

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

    // Clipping already proved containment. Floor before scaling so even the
    // smallest negative double stays in the slab below zero. Signed shift
    // implements floor division on the validated integral world coordinate.
    internal static long Stationary(double origin, int shift) => (long)Math.Floor(origin) >> shift;

    internal static long Initial(long min, long max, double origin, double direction, int shift, double enter)
    {
        if (direction == 0)
            return Stationary(origin, shift);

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
