namespace SpatialLab;

/// <summary>Voxel ray in the query coordinate frame, evaluated as Origin + Direction * t over [0, MaxParameter).</summary>
public readonly record struct VoxelRay(DomainPoint Origin, DomainPoint Direction, double MaxParameter)
{
    public const double MaxOriginMagnitude = 1 << 20;

    public DomainPoint At(double parameter) => new(
        Math.FusedMultiplyAdd(Direction.X, parameter, Origin.X),
        Math.FusedMultiplyAdd(Direction.Y, parameter, Origin.Y),
        Math.FusedMultiplyAdd(Direction.Z, parameter, Origin.Z));
}

public readonly record struct VoxelCell(int X, int Y, int Z);

public readonly record struct RayInterval(double Enter, double Exit);

public readonly record struct VoxelHit(VoxelCell Cell, RayInterval Interval);
