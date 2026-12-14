using System.Numerics;
using SpatialLab;

// Common input only. Linear X-fastest local indices are independent of either writer's layout.
internal readonly record struct StorageFixture(string Name, int Locations, int Density, bool Scattered)
{
    public static StorageFixture Parse(string name) => name switch
    {
        "terrain" => new(name, 8192, 0, false),
        "r8192" or "r81920" or "r819200" or "r409600" or "r204800" => new(name, int.Parse(name.AsSpan(1)), 0, false),
        "c1" or "c64" or "c256" or "c1024" or "c2048" or "c4096" or "s64" or "s256" or "s1024" or "s2048"
            => new(name, 8192, int.Parse(name.AsSpan(1)), name[0] == 's'),
        _ => throw new ArgumentException(nameof(name))
    };

    public GridPoint Key(int i) => Name switch
    {
        "terrain" => new(i % 32 - 16, i / 1024 - 4, i / 32 % 32 - 16),
        _ when Density == 0 => new(512 + 2 * (i % 128), 0, 512 + 4 * (i / 128)),
        _ => new(i % 128 - 64, 0, i / 128 - 32)
    };

    public static GridPoint Cell(GridPoint k, int index) =>
        new(k.X * 16 + (index & 15), k.Y * 16 + ((index >> 4) & 15), k.Z * 16 + (index >> 8));
    public static int Local(GridPoint p) => (int)((p.X & 15) + 16 * (p.Y & 15) + 256 * (p.Z & 15));

    public GridPoint Change(int i) => Name == "terrain"
        ? new(-221 + 64 * (i % 8), -54, -221 + 64 * (i / 8))
        : Cell(Key(i * (Locations / 64) + i % 4), 0x666);

    private static int Wave(int x) => Math.Abs((x & 127) - 64) / 4 - 8;

    public static bool Terrain(int x, int y, int z)
    {
        if (x is < -256 or >= 256 || z is < -256 or >= 256 || y is < -64 or >= 64) return false;
        int height = Wave(x) + Wave(z) + (x < 0 ? -8 : 8);
        if (y <= height)
        {
            if (y is < -48 or > -17) return true;
            int u = (x & 63) - 32, v = (z & 63) - 32, h = y + 32;
            return h * h + Math.Min(u * u, v * v) > 25 && u * u + v * v + h * h > 144;
        }
        if (y is < 32 or > 48 || Math.Abs(x) > 140 || Math.Abs(z) > 140) return false;
        int dx = Math.Abs(((x + 64) & 127) - 64), dz = Math.Abs(((z + 64) & 127) - 64);
        return dx <= 10 && dz <= 10 && (dx == 10 || dz == 10 || y is 32 or 48);
    }

    public void Fill(int i, Span<ulong> words)
    {
        words.Clear();
        if (Name == "terrain")
        {
            var k = Key(i);
            for (int j = 0; j < 4096; j++)
                if (Terrain((int)k.X * 16 + (j & 15), (int)k.Y * 16 + ((j >> 4) & 15), (int)k.Z * 16 + (j >> 8)))
                    Set(words, j);
            return;
        }
        if (Scattered)
        {
            for (int b = 0; b < 64; b++)
                for (int n = 0; n < Density / 64; n++)
                {
                    int t = (37 * n + 13 * b + SandboxExpanded.SeedId) & 63;
                    Set(words, (b & 3) * 4 + (t & 3) + ((b >> 2 & 3) * 4 + (t >> 2 & 3)) * 16 + ((b >> 4) * 4 + (t >> 4)) * 256);
                }
            return;
        }
        int size = (i & 3) switch { 0 => 1, 1 => 3, 2 => 4, _ => 5 };
        var (sx, sy, sz) = Density switch
        {
            0 => (size, size, size),
            1 => (1, 1, 1),
            64 => (4, 4, 4),
            256 => (8, 4, 8),
            1024 => (8, 16, 8),
            2048 => (16, 8, 16),
            4096 => (16, 16, 16),
            _ => throw new ArgumentException(nameof(Density))
        };
        for (int z = 0; z < sz; z++)
            for (int y = 0; y < sy; y++)
                for (int x = 0; x < sx; x++)
                    if (Density != 0 || size != 5 || (x + y + z) % 3 == 0) Set(words, x + 16 * y + 256 * z);
    }

    public static void Set(Span<ulong> words, int index) => words[index >> 6] |= 1UL << (index & 63);
    public static int Count(ReadOnlySpan<ulong> words)
    {
        int count = 0;
        foreach (ulong word in words) count += BitOperations.PopCount(word);
        return count;
    }
}

// Frozen, binary and benchmark-only. An array reference is the whole directory value.
internal sealed class FrozenChunks
{
    public const int SparseLimit = 252;
    internal readonly Dictionary<GridPoint, Array>?[] Buckets = new Dictionary<GridPoint, Array>?[256];
    private static int Index(GridPoint key) => RootPartitioning.Index(key, RootDirectoryMode.Hash256);
    internal Array? Find(GridPoint key) => Buckets[Index(key)]?.GetValueOrDefault(key);

    public FrozenChunks(StorageFixture input)
    {
        Span<ulong> words = stackalloc ulong[64];
        for (int i = 0; i < input.Locations; i++)
        {
            input.Fill(i, words);
            var key = input.Key(i);
            if (Encode(words) is { } data) (Buckets[Index(key)] ??= new()).Add(key, data);
        }
    }

    internal static Array? Encode(ReadOnlySpan<ulong> words)
    {
        int count = StorageFixture.Count(words);
        if (count == 0) return null;
        if (count == 4096) return Array.Empty<ulong>();
        if (count > SparseLimit) return words.ToArray();
        var indices = new ushort[count];
        int offset = 0;
        for (int i = 0; i < 64; i++)
            for (ulong bits = words[i]; bits != 0; bits &= bits - 1)
                indices[offset++] = (ushort)(64 * i + BitOperations.TrailingZeroCount(bits));
        return indices;
    }

    public bool Point(GridPoint p)
    {
        int i = StorageFixture.Local(p);
        return Find(SandboxChunks.Key(p)) switch
        {
            null => false, { Length: 0 } => true,
            ushort[] sparse => Array.BinarySearch(sparse, (ushort)i) >= 0,
            ulong[] dense => (dense[i >> 6] & (1UL << (i & 63))) != 0,
            _ => throw new InvalidOperationException()
        };
    }

    public static int Copy(Array? data, Span<ulong> output)
    {
        output.Clear();
        switch (data)
        {
            case null: return 0;
            case { Length: 0 }: output.Fill(ulong.MaxValue); return 4096;
            case ushort[] sparse:
                foreach (ushort index in sparse) StorageFixture.Set(output, index);
                return sparse.Length;
            case ulong[] dense:
                dense.CopyTo(output);
                return StorageFixture.Count(output);
            default: throw new InvalidOperationException();
        }
    }
}
