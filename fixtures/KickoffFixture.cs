namespace SpatialLab;

internal static class KickoffFixture
{
    public const uint Seed = 0x51A62026;
    public static GridPoint BlockMin => new(-4, 0, -4);

    public static DomainLattice CreateLattice() => new(12, 12, 12, 12);

    public static SpatialBlock64 CreateBlock()
    {
        // Use the same deterministic samples regardless of runtime RNG implementation.
        uint state = Seed;
        var block = new SpatialBlock64(0);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            state = Next(state);
            if ((state >> 30) < 2)
                block = block.WithOccupied(SpatialBlock64.Index(x, y, z));
        }

        return block;
    }

    public static uint Next(uint state) => unchecked(state * 1664525u + 1013904223u);
}
