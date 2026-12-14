using SpatialLab;
using static SandboxWorld;

internal static class SandboxExpanded
{
    public const int SeedId = 71623, Far = 448000;
    public static readonly int[] Distances = [64, 640, 6400, 64000];
    public static readonly string[] Destinations = ["Home", "Settlement", "Basement", "Sparse", "Island", "Distant", "Empty"];
    public static GridBounds Bounds(int scale)
    {
        if (scale is not (1 or 10 or 100 or 1000)) throw new ArgumentOutOfRangeException(nameof(scale));
        return new(new(-512 * scale, -128 * scale, -512 * scale), new(512 * scale, 128 * scale, 512 * scale));
    }

    public static GridPoint[] Remote(int count)
    {
        var sites = new GridPoint[count];
        for (int i = 0; i < count; i++)
            sites[i] = new(8192 + (i % 128) * 32, 0, 8192 + (i / 128) * 64);
        var random = new Random(SeedId);
        for (int i = count - 1; i > 0; i--)
        {
            int j = random.Next(i + 1);
            (sites[i], sites[j]) = (sites[j], sites[i]);
        }
        return sites;
    }

    internal record struct Lane(string Name, int Distance, VoxelRay Ray, GridPoint? Expected);
    public static IEnumerable<Lane> Lanes()
    {
        int y = 64;
        foreach (int d in Distances)
        {
            const int z = -4096;
            yield return new("late", d, new(new(.5, y + .5, z + .5), new(1, 0, 0), d + 1), new(d, y, z));
            yield return new("negative", d, new(new(-.5, y + .5, z + .5), new(-1, 0, 0), d + 1), new(-d - 1, y, z));
            yield return new("boundary", d, new(new(0, y, z), new(1, 0, 0), d + 1), new(d, y, z));
            yield return new("miss", d, new(new(.5, y + .5, z - 64), new(1, 0, 0), d), null);
            yield return new("early", d, new(new(d + .5, y + .5, z + .5), new(1, 0, 0), d), new(d, y, z));
            yield return new("diagonal", d, new(new(.5, y + .5, z + .5), new(1, 0, 1), d + 1), new(d, y, z + d));
            y += 32;
        }
    }

    public static GridPoint[] Generate(bool distant, int population)
    {
        var cells = new HashSet<GridPoint>();
        for (int x = -32; x < 32; x++)
            for (int z = -32; z < 32; z++)
                for (int y = -8; y < 24; y++)
                    if (SandboxWorld.Seed(new(x, y, z))) cells.Add(new(x, y, z));

        // Solid foundation, streets, hollow buildings with doors and windows, and a fragmented scaffold.
        for (int x = -32; x < 32; x++)
            for (int z = -32; z < 32; z++)
            {
                int u = (x + 32) % 16, v = (z + 32) % 16, roof = 9 + ((x + 32) / 16 + (z + 32) / 16) % 3 * 4;
                for (int y = -8; y <= roof; y++)
                    if (y <= 0 || u < 12 && v < 12 && (y == roof || (u is 0 or 11 || v is 0 or 11) &&
                        !(v == 11 && u is 5 or 6 && y <= 3) && !(y % 4 == 3 && (u + v) % 3 != 0)))
                        cells.Add(new(192 + x, y, z));
            }
        for (int x = 0; x < 16; x++)
            for (int z = 0; z < 16; z++)
                for (int y = 0; y < 16; y++)
                {
                    if ((x + y + z) % 2 == 0) cells.Add(new(224 + x, y, z));
                    if (x % 5 == 0 && z % 5 == 0 && y <= x / 2) cells.Add(new(-200 + x, y, z - 8));
                    if (y < 6) cells.Add(new(376 + x, y, z - 8));
                }
        if (distant)
        {
            for (int x = -16; x < 16; x++)
                for (int z = -16; z < 16; z++)
                    for (int y = -3; y <= 8; y++)
                        if (Seed(new(x, y, z))) cells.Add(new(Far + x, y, z));
            cells.Add(new(-500000, -64, -500000));
            cells.Add(new(500000, 256, 500000));
            foreach (var lane in Lanes()) if (lane.Expected is { } hit) cells.Add(hit);
        }
        foreach (var p in Remote(population))
        {
            int kind = (int)((p.X / 32) & 3);
            int size = kind switch { 0 => 1, 1 => 3, 2 => 4, _ => 5 };
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                    for (int z = 0; z < size; z++)
                        if (kind != 3 || (x + y + z) % 3 == 0) cells.Add(Add(p, new(x, y, z)));
        }
        return cells.ToArray();
    }
}
