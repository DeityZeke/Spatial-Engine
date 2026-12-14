using SpatialLab;
using static StorageFixture;

internal static class StorageTests
{
    public static void Adaptive()
    {
        var words = new ulong[64];
        var copy = new ulong[64];
        foreach (int n in new[] { 0, 1, 251, 252, 253, 255, 256, 257, 4095, 4096 })
        {
            Array.Clear(words);
            for (int j = 0; j < n; j++) Set(words, (j * 37 + 4095) & 4095);
            var payload = FrozenChunks.Encode(words);
            Check.Equal(n == 0, payload is null);
            Check.Equal(n == 4096, payload?.Length == 0);
            Check.Equal(n is > 0 and <= 252, payload is ushort[]);
            Check.Equal(n, FrozenChunks.Copy(payload, copy));
            Check.Equal(true, words.SequenceEqual(copy));
        }
        foreach (var shape in new[] { "c1", "c64", "s64", "c256", "s256", "c1024", "s1024", "c2048", "s2048", "c4096" })
        {
            var f = Parse(shape) with { Locations = 1 };
            var storage = new FrozenChunks(f);
            var key = f.Key(0);
            Check.Equal(f.Density, FrozenChunks.Copy(storage.Find(key), copy));
            var bricks = new int[64];
            for (int j = 0; j < 4096; j++)
            {
                var p = Cell(key, j);
                Check.Equal(j, Local(p));
                Check.Equal(key, SandboxChunks.Key(p));
                Check.Equal((copy[j >> 6] & (1UL << (j & 63))) != 0, storage.Point(p));
                if (storage.Point(p)) bricks[(j >> 2 & 3) + 4 * (j >> 6 & 3) + 16 * (j >> 10)]++;
            }
            if (f.Scattered) Check.Equal(true, bricks.All(n => n == f.Density / 64));
            else if (f.Density != 1) Check.Equal(true, bricks.All(n => n is 0 or 64));
            Check.Equal(false, storage.Point(Cell(key, 0) with { X = 0 }));
        }
    }

    public static void Fixtures()
    {
        var f = Parse("r819200");
        var words = new ulong[64];
        var bounds = SandboxExpanded.Bounds(1000);
        for (int i = 0; i < f.Locations; i++)
        {
            var k = f.Key(i);
            Check.Equal(i, (int)((k.X - 512) / 2 + (k.Z - 512) / 4 * 128));
            Check.Equal(true, SandboxWorld.Inside(Cell(k, 4095), bounds));
        }
        var original = SandboxExpanded.Generate(true, 8192).ToHashSet();
        for (int i = 0; i < 8192; i++)
        {
            f.Fill(i, words);
            Check.Equal(new[] { 1, 27, 64, 41 }[i % 4], Count(words));
            foreach (var (bits, index) in words.Select((w, n) => (w, n)))
                for (ulong b = bits; b != 0; b &= b - 1)
                    Check.Equal(true, original.Remove(Cell(f.Key(i), 64 * index + System.Numerics.BitOperations.TrailingZeroCount(b))));
        }
        Check.Equal(true, original.SetEquals(SandboxExpanded.Generate(true, 0)));
        Check.Equal(true, Terrain(-1, -54, -1));
        Check.Equal(false, Terrain(32, -32, 32));
        Check.Equal(false, Terrain(0, 40, 0));
        Check.Equal(true, Terrain(0, 48, 0));
        Check.Equal(false, Terrain(0, 49, 0));
        Check.Equal(false, Terrain(-1, 10, 0));
        Check.Equal(true, Terrain(0, 10, 0));
    }

    public static void Partitions()
    {
        foreach (bool legacy in new[] { true, false })
        {
            ExpandedTests.CheckPublication(legacy);
            var writer = new SandboxChunks(true, legacy);
            var sites = SandboxExpanded.Remote(8192);
            foreach (var cell in sites) writer.Set(cell, PointOccupancy.Occupied);
            var saved = writer.Publish();
            Check.Equal(legacy ? 128 : 256, saved.Buckets.Count(t => t != null));
            foreach (var p in sites)
            {
                var k = SandboxChunks.Key(p);
                Check.Equal(legacy ? k.GetHashCode() & 255 : RootPartitioning.Index(k, RootDirectoryMode.Hash256), saved.Index(k));
                writer.Set(p, PointOccupancy.Empty);
            }
            writer.Discard();
            Check.Equal(saved, writer.Publish());
            foreach (var p in sites) writer.Set(p, PointOccupancy.Empty);
            var empty = writer.Publish();
            foreach (var p in sites)
            {
                Check.Equal(null, empty.Find(SandboxChunks.Key(p)));
                Check.Equal(PointOccupancy.Occupied, SandboxChunks.Point(saved.Find(SandboxChunks.Key(p)), p));
            }
        }
    }
}
