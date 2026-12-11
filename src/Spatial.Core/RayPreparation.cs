using System.Runtime.CompilerServices;

namespace SpatialLab;

[Flags]
internal enum RayOptions
{
    Scalar = 0,
    PreparedSigns = 1,
    MovingMorton = 2,
    AxisRows = 4,
    OctantCull = 8,
    ChildTables = 16,
    HierarchyAxis = 32,
    FullClosest = 64
}

internal readonly record struct RaySigns(int X, int Y, int Z, int Axis)
{
    public static RaySigns From(DomainPoint direction)
    {
        int x = Math.Sign(direction.X), y = Math.Sign(direction.Y), z = Math.Sign(direction.Z);
        int axis = x != 0 && y == 0 && z == 0 ? 0 : y != 0 && x == 0 && z == 0 ? 1 : z != 0 && x == 0 && y == 0 ? 2 : -1;
        return new RaySigns(x, y, z, axis);
    }
}

// Stores only signs and axis classification. Plane parameters retain their original divisions.
internal readonly struct RayPreparation
{
    public readonly RayOptions Options;
    public readonly RaySigns Signs;

    public RayPreparation(RayOptions options, DomainPoint direction)
        : this(options, (options & (RayOptions.PreparedSigns | RayOptions.AxisRows | RayOptions.MovingMorton)) != 0
            ? RaySigns.From(direction) : default)
    {
    }

    private RayPreparation(RayOptions options, RaySigns signs)
    {
        Options = options;
        Signs = signs;
    }

    public static RayPreparation ForTree(RayOptions options, DomainPoint direction) =>
        (options & (RayOptions.HierarchyAxis | RayOptions.FullClosest)) != 0
            ? new(options, RaySigns.From(direction)) : new(options, direction);

    public bool TerminalExperiment => (Options & (RayOptions.MovingMorton | RayOptions.AxisRows | RayOptions.OctantCull)) != 0;
    public bool UsesHierarchyAxis => (Options & RayOptions.HierarchyAxis) != 0 && Signs.Axis >= 0;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CellRayStepper Stepper(VoxelRay ray, GridBounds bounds, int shift, RayInterval range) =>
        (Options & RayOptions.PreparedSigns) == 0 ? new CellRayStepper(ray, bounds, shift, range)
            : new CellRayStepper(ray, bounds, shift, range, Signs.X, Signs.Y, Signs.Z);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public CellRayStepper TreeStepper(VoxelRay ray, GridBounds bounds, int shift, RayInterval range) =>
        UsesHierarchyAxis ? CellRayStepper.AlongAxis(ray, bounds, shift, range, Signs) : Stepper(ray, bounds, shift, range);
}

internal static class RayChildTables
{
    private static readonly byte[] Morton;
    private static readonly byte[] Offsets;

    static RayChildTables() => (Morton, Offsets) = Build();

    public const int PayloadBytes = 128;

    public static (byte[] Morton, byte[] Offsets) Build()
    {
        var morton = new byte[64];
        var offsets = new byte[64];
        for (int i = 0; i < 64; i++)
        {
            int key = TreeCoordinates.Morton(i & 3, (i >> 2) & 3, i >> 4);
            morton[i] = (byte)key;
            offsets[key] = (byte)i;
        }
        return (morton, offsets);
    }

    public static int Key(int x, int y, int z) => Morton[x | (y << 2) | (z << 4)];
    public static GridPoint Min(GridPoint origin, int key, int shift)
    {
        int offset = Offsets[key];
        return new GridPoint(origin.X + ((offset & 3L) << shift), origin.Y + (((offset >> 2) & 3L) << shift),
            origin.Z + ((long)(offset >> 4) << shift));
    }
}
