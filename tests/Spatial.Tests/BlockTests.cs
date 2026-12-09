using System.Runtime.CompilerServices;
using SpatialLab;

internal static class BlockTests
{
    public static void AllIndices()
    {
        Check.Equal(8, Unsafe.SizeOf<SpatialBlock64>());
        SpatialBlock64 empty = default;
        var full = empty;
        var seen = new HashSet<int>();
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            int index = SpatialBlock64.Index(x, y, z);
            int expected = x % 2 + 2 * (y % 2) + 4 * (z % 2) + 8 * (x / 2) + 16 * (y / 2) + 32 * (z / 2);
            Check.Equal(expected, index);
            Check.Equal(true, seen.Add(index));
            var single = empty.WithOccupied(index);
            Check.Equal(1UL << expected, single.Mask);
            Check.Equal(1, single.Count);
            Check.Equal(empty, single.WithoutOccupied(index));
            Check.Equal(single, single.WithOccupied(index));
            for (int probe = 0; probe < 64; probe++)
                Check.Equal(index == probe, single.IsOccupied(probe));
            full = full.WithOccupied(index);
        }

        Check.Equal(true, empty.IsEmpty);
        Check.Equal(false, empty.IsFull);
        Check.Equal(64, full.Count);
        Check.Equal(true, full.IsFull);
        Check.Equal(false, full.IsEmpty);
        Check.Equal(0, full.CountOccupied(0));
        Check.Equal(false, full.AnyOccupied(0));
        Check.Throws<ArgumentOutOfRangeException>(() => empty.WithOccupied(64));
        Check.Throws<ArgumentOutOfRangeException>(() => empty.WithoutOccupied(-1));
        Check.Throws<ArgumentOutOfRangeException>(() => empty.IsOccupied(int.MaxValue));
        Check.Throws<ArgumentOutOfRangeException>(() => SpatialBlock64.Index(4, 0, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => SpatialBlock64.Index(0, -1, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => SpatialBlock64.Index(0, 0, 4));
    }

    public static void VirtualOctants()
    {
        ulong covered = 0;
        for (int octant = 0; octant < 8; octant++)
        {
            int startX = 2 * (octant % 2);
            int startY = 2 * (octant / 2 % 2);
            int startZ = 2 * (octant / 4);
            var coordinates = new int[8];
            ulong expectedMask = 0;
            for (int local = 0; local < 8; local++)
            {
                int index = SpatialBlock64.Index(startX + local % 2, startY + local / 2 % 2, startZ + local / 4);
                coordinates[local] = index;
                expectedMask |= 1UL << index;
            }

            ulong region = SpatialBlock64.OctantMask(octant);
            Check.Equal(expectedMask, region);
            Check.Equal(0UL, covered & region);
            covered |= region;
            for (int pattern = 0; pattern < 256; pattern++)
            {
                int count = 0;
                ulong mask = ~expectedMask;
                for (int local = 0; local < 8; local++)
                {
                    if ((pattern & (1 << local)) == 0)
                        continue;

                    mask |= 1UL << coordinates[local];
                    count++;
                }

                var block = new SpatialBlock64(mask);
                var classification = count switch { 0 => Occupancy.Empty, 8 => Occupancy.Full, _ => Occupancy.Mixed };
                Check.Equal(classification, block.ClassifyOctant(octant));
                Check.Equal(count, block.CountOccupied(region));
                Check.Equal(count > 0, block.AnyOccupied(region));
            }
        }

        Check.Equal(ulong.MaxValue, covered);
        Check.Throws<ArgumentOutOfRangeException>(() => SpatialBlock64.OctantMask(-1));
        Check.Throws<ArgumentOutOfRangeException>(() => SpatialBlock64.OctantMask(8));
    }

    public static void Fixture()
    {
        var lattice = KickoffFixture.CreateLattice();
        Check.Equal(0x4CBD1164F5BCAE0EUL, KickoffFixture.CreateBlock().Mask);
        var cell = lattice.ResolveFinest(KickoffFixture.BlockMin, 12);
        Check.Equal(new GridPoint(-1, 0, -1), cell.Root);
        Check.Equal(new DomainPoint(-4, 0, -4), lattice.GetBounds(cell).Min);
        Check.Equal(new DomainPoint(4096, 4096, 4096), lattice.GetCellSize(0));
    }
}
