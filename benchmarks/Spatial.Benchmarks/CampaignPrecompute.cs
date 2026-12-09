using System.Numerics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private void Precompute()
    {
        ulong[] morton = Enumerable.Range(0, 64).Select(i => (ulong)Morton(i)).ToArray();
        ulong[] octants = Enumerable.Range(0, 8).Select(SpatialBlock64.OctantMask).ToArray();
        var children = Enumerable.Range(0, 64).Select(i => TreeCoordinates.ChildMin(default, i, 0)).ToArray();
        ulong[] faces = Enumerable.Range(0, 6).Select(FaceMask).ToArray();
        ulong[] widths = Enumerable.Range(0, 31).Select(i => 1UL << i).ToArray();
        ulong[] packed = Enumerable.Range(0, 64).Where(i => (i & 3) == 0).Select(i => (ulong)i + 1).ToArray();
        ulong[] dense = Enumerable.Range(0, 64).Select(i => (i & 3) == 0 ? (ulong)i + 1 : 0).ToArray();
        const ulong presence = 0x1111111111111111;

        int[] random = new int[262_144];
        uint seed = KickoffFixture.Seed;
        for (int i = 0; i < random.Length; i++)
        {
            seed = KickoffFixture.Next(seed);
            random[i] = (int)(seed >> 26);
        }

        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            int index = x + 4 * y + 16 * z;
            Check(morton[index] == (ulong)SpatialBlock64.Index(x, y, z), "Morton table");
            var point = children[(int)morton[index]];
            Check(point == new GridPoint(x, y, z), "child offsets");
            for (int face = 0; face < 6; face++)
            {
                int coordinate = (face / 2) switch { 0 => x, 1 => y, _ => z };
                bool expected = coordinate == ((face & 1) == 0 ? 0 : 3);
                Check(((faces[face] >> (int)morton[index]) & 1) == (expected ? 1UL : 0UL), "face mask");
            }
        }

        foreach (bool shuffled in new[] { false, true })
        {
            int Index(int i) => shuffled ? random[i] : i & 63;
            int axis = shuffled ? 1 : 0;
            Pair("Morton", 64 * sizeof(ulong), i => (ulong)Morton(Index(i)), i => morton[Index(i)]);
            Pair("octant", 8 * sizeof(ulong), i => SpatialBlock64.OctantMask(Index(i) & 7), i => octants[Index(i) & 7]);
            Pair("child", 64 * 3 * sizeof(long), i => Coordinate(TreeCoordinates.ChildMin(default, Index(i), 0)),
                i => Coordinate(children[Index(i)]));
            Pair("faces", 6 * sizeof(ulong), i => FaceMask(Index(i) % 6), i => faces[Index(i) % 6]);
            Pair("depth", 31 * sizeof(ulong), i => 1UL << (Index(i) % 31), i => widths[Index(i) % 31]);

            Measure("rank-packed", axis, random.Length, i =>
            {
                ulong bit = 1UL << Index(i);
                return (presence & bit) == 0 ? 0 : packed[BitOperations.PopCount(presence & (bit - 1))];
            }, new { SlotBytes = packed.Length * sizeof(ulong) });
            Measure("rank-dense", axis, random.Length, i => dense[Index(i)], new { SlotBytes = dense.Length * sizeof(ulong) });
            Check(_results[^1].Checksum == _results[^2].Checksum, "packed/dense witness");

            void Pair(string name, int bytes, Func<int, ulong> arithmetic, Func<int, ulong> lookup)
            {
                Measure(name + "-arithmetic", axis, random.Length, arithmetic, new { LookupBytes = 0 });
                Measure(name + "-table", axis, random.Length, lookup, new { LookupBytes = bytes });
                Check(_results[^1].Checksum == _results[^2].Checksum, name);
            }
        }

        static int Morton(int i) => TreeCoordinates.Morton(i & 3, i >> 2 & 3, i >> 4);
        static ulong Coordinate(GridPoint point) => (ulong)(point.X | point.Y << 2 | point.Z << 4);
        static ulong FaceMask(int face)
        {
            int axis = face >> 1;
            int high = face & 1;
            ulong low = axis switch
            {
                0 => 0x0055005500550055UL,
                1 => 0x0000333300003333UL,
                _ => 0x000000000F0F0F0FUL
            };
            return low << (high * ((1 << axis) + (8 << axis)));
        }
    }
}
