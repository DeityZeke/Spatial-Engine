namespace SpatialLab;

internal static class MixedVoxelFixture
{
    private static readonly VoxelRay[] Probes =
    [
        DoorCorridorFixture.ObstructionRay, AxisRay(-14, 1.5, .5, 28), AxisRay(-14, .5, 2.5, 28),
        AxisRay(-13, 2.5, 5.5, 25), AxisRay(-128, 3.5, 1.5, 256), new(new(-6.5, .5, -7), new(1, 0, 1), 20)
    ];
    private static readonly VoxelPatch[] StreamIn = [new(new(-16_384, 0, 0), 2), new(new(-16_512, 0, 0), 2)];
    public static GridPoint StreamProbe => StreamIn[1].Min;
    public static readonly GridPoint DoorProbe = new(0, 1, 1);
    public static readonly GridBounds ActiveBox = WorkloadGeometry.Around(default, 24);
    public static readonly GridPoint Relocated = new(12, 0, 0);
    public static ReadOnlySpan<VoxelRay> Sight => Probes;
    public const int SightRays = 48;

    public static VoxelPatch[] Stream(bool admit) => admit ? [.. StreamIn]
        : StreamIn.Select(patch => patch with { State = PointOccupancy.Empty }).ToArray();

    public static VoxelPatch[] Edit(bool open, VoxelPatch[] building) => open
        ? [new(default, 2, PointOccupancy.Empty), .. Stream(true)]
        : [.. building.Where(patch => patch.Min.X >= 0 && patch.Min.X < 4 && patch.Min.Z >= 0 && patch.Min.Z < 4), .. Stream(false)];

    private static VoxelRay AxisRay(double x, double y, double z, double length) => new(new(x, y, z), new(1, 0, 0), length);
}
