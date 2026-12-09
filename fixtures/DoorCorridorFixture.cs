namespace SpatialLab;

internal static class DoorCorridorFixture
{
    public static GridPoint DenseMin => new(-12, 0, -4);
    public static VoxelRay ObstructionRay => new(new DomainPoint(-14, 1.5, 1.5), new DomainPoint(1, 0, 0), 28);
    public static GridPoint DenseSize => new(24, 4, 12);

    public static SparseBrickGrid Create(bool closed)
    {
        var grid = new SparseBrickGrid(KickoffFixture.CreateLattice());
        Populate(grid.SetCell, closed);
        grid.Publish();
        return grid;
    }

    public static void Populate(Action<GridPoint, bool> setCell, bool closed)
    {
        for (long x = -11; x <= 10; x++)
        for (long y = 0; y <= 2; y++)
        {
            setCell(new GridPoint(x, y, -3), true);
            setCell(new GridPoint(x, y, 5), true);
        }
        setCell(new GridPoint(7, 0, 2), true);
        SetDoor(setCell, closed);
    }

    public static void SetDoor(SparseBrickGrid grid, bool closed) => SetDoor(grid.SetCell, closed);

    public static void SetDoor(Action<GridPoint, bool> setCell, bool closed)
    {
        for (long z = -2; z <= 4; z++)
        for (long y = 0; y <= 2; y++)
            setCell(new GridPoint(0, y, z), closed);
    }

    // The dense fixture uses a shape predicate independently of the sparse edit sequence.
    public static bool Contains(GridPoint cell, bool closed) =>
        ((cell.Z == -3 || cell.Z == 5) && cell.X >= -11 && cell.X <= 10 && cell.Y >= 0 && cell.Y <= 2)
        || (closed && cell.X == 0 && cell.Y >= 0 && cell.Y <= 2 && cell.Z >= -2 && cell.Z <= 4)
        || cell == new GridPoint(7, 0, 2);
}
