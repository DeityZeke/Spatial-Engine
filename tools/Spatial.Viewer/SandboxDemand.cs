using SpatialLab;
using static SandboxWorld;

// The previous box represents every retained key, including empty and enclosed regions.
internal sealed class SandboxDemand
{
    public const int Radius = 7, VerticalRadius = 4;
    public GridBounds Window { get; private set; }
    public int Count { get; private set; }
    public int Entered { get; private set; }
    public List<GridPoint> Prepare { get; } = [];
    public List<GridPoint> Leave { get; } = [];

    public static GridBounds Around(DomainPoint camera, GridBounds bounds)
    {
        var center = RegionOf(new(checked((long)Math.Floor(camera.X)), checked((long)Math.Floor(camera.Y)),
            checked((long)Math.Floor(camera.Z))));
        var min = new GridPoint(Limit(center.X, -Radius, bounds.Min.X, bounds.Max.X),
            Limit(center.Y, -VerticalRadius, bounds.Min.Y, bounds.Max.Y),
            Limit(center.Z, -Radius, bounds.Min.Z, bounds.Max.Z));
        var max = new GridPoint(Limit(center.X, Radius + 1, bounds.Min.X, bounds.Max.X),
            Limit(center.Y, VerticalRadius + 1, bounds.Min.Y, bounds.Max.Y),
            Limit(center.Z, Radius + 1, bounds.Min.Z, bounds.Max.Z));
        return min.X == max.X || min.Y == max.Y || min.Z == max.Z ? default : new(min, max);

        static long Limit(long origin, int offset, long low, long high) =>
            (long)Int128.Clamp((Int128)origin + offset * RegionEdge, low, high);
    }

    public void Reconcile(GridBounds next, IReadOnlyCollection<GridPoint> dirty)
    {
        Prepare.Clear();
        Leave.Clear();
        if (Window != next)
        {
            Difference(Window, next, Leave);
            Difference(next, Window, Prepare);
        }
        Entered = Prepare.Count;
        Count += Entered - Leave.Count;
        // Incoming keys already read the latest publication. Only retained keys need repair.
        if (dirty.Count != 0)
            foreach (var key in dirty)
                if (Inside(key, next) && Inside(key, Window)) Prepare.Add(key);
        Window = next;
    }

    private static void Difference(GridBounds box, GridBounds exclude, List<GridPoint> result)
    {
        for (long z = box.Min.Z; z < box.Max.Z; z += RegionEdge)
        for (long y = box.Min.Y; y < box.Max.Y; y += RegionEdge)
        for (long x = box.Min.X; x < box.Max.X; x += RegionEdge)
        {
            GridPoint key = new(x, y, z);
            if (!Inside(key, exclude)) result.Add(key);
        }
    }
}
