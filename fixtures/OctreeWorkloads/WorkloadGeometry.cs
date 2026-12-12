namespace SpatialLab;

internal readonly record struct WorkloadItem(GridPoint Center, int Half)
{
    public GridBounds Bounds => WorkloadGeometry.Around(Center, Half);
}

internal readonly record struct WorkloadFrustum(GridPoint Eye, int Near, int Far)
{
    public GridBounds Envelope => new(new(Eye.X + Near, Eye.Y - Far, Eye.Z - Far), new(Eye.X + Far + 1, Eye.Y + Far + 1, Eye.Z + Far + 1));

    // A square, +X-facing 90-degree frustum. Its cross-section grows monotonically with X.
    public bool Intersects(GridBounds box)
    {
        long nearest = Math.Max(box.Min.X - Eye.X, Near);
        long farthest = Math.Min(box.Max.X - 1 - Eye.X, Far);
        return nearest <= farthest && box.Min.Y <= Eye.Y + farthest && box.Max.Y - 1 >= Eye.Y - farthest
            && box.Min.Z <= Eye.Z + farthest && box.Max.Z - 1 >= Eye.Z - farthest;
    }
}

internal static class WorkloadGeometry
{
    public static GridBounds Around(GridPoint center, int extent) => new(new(center.X - extent, center.Y - extent, center.Z - extent),
        new(center.X + extent + 1, center.Y + extent + 1, center.Z + extent + 1));

    public static GridBounds Expand(GridBounds box, int padding) => new(new(box.Min.X - padding, box.Min.Y - padding, box.Min.Z - padding),
        new(box.Max.X + padding, box.Max.Y + padding, box.Max.Z + padding));

    public static bool Intersects(GridBounds a, GridBounds b) => a.Min.X < b.Max.X && b.Min.X < a.Max.X
        && a.Min.Y < b.Max.Y && b.Min.Y < a.Max.Y && a.Min.Z < b.Max.Z && b.Min.Z < a.Max.Z;

    public static bool Contains(GridBounds a, GridPoint p) => p.X >= a.Min.X && p.X < a.Max.X
        && p.Y >= a.Min.Y && p.Y < a.Max.Y && p.Z >= a.Min.Z && p.Z < a.Max.Z;

    public static bool Contains(GridBounds a, GridBounds b) => Contains(a, b.Min)
        && b.Max.X <= a.Max.X && b.Max.Y <= a.Max.Y && b.Max.Z <= a.Max.Z;

    public static long Distance(GridPoint a, GridPoint b) => Square(a.X - b.X) + Square(a.Y - b.Y) + Square(a.Z - b.Z);
    public static long Distance(GridBounds a, GridPoint b) => Square(b.X - Math.Clamp(b.X, a.Min.X, a.Max.X - 1))
        + Square(b.Y - Math.Clamp(b.Y, a.Min.Y, a.Max.Y - 1)) + Square(b.Z - Math.Clamp(b.Z, a.Min.Z, a.Max.Z - 1));

    private static long Square(long input) => input * input;
}
