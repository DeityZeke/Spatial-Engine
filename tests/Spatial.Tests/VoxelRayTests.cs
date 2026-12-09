using SpatialLab;
using SpatialLab.Reference;

internal static class VoxelRayTests
{
    private const int RandomSeed = 0x11DA2026;

    public static void Analytical()
    {
        var solid = new SpatialBlock64(ulong.MaxValue);
        var single = Set(default, 1, 1, 1);
        AssertHit(single, Ray(new(-1, 1.5, 1.5), new(1, 0, 0)), new(1, 1, 1), 2, 3);
        AssertHit(single, Ray(new(4, 1.5, 1.5), new(-2, 0, 0)), new(1, 1, 1), 1, 1.5);
        AssertHit(single, Ray(new(1.5, 1.5, 1.5), new(0, 2, 0)), new(1, 1, 1), 0, 0.25);
        AssertHit(single, Ray(new(2, 1, 1), new(-1, 0, -0.0)), new(1, 1, 1), 0, 1);
        AssertMiss(single, Ray(new(2, 1, 1), new(1, 0, 0)));
        AssertMiss(single, Ray(new(-1, 2, 1.5), new(1, 0, 0)));
        AssertMiss(single, Ray(new(-1, 1.5, 1.5), new(1, 0, 0), 2));
        AssertHit(single, Ray(new(-1, 1.5, 1.5), new(1, 0, 0), Math.BitIncrement(2)), new(1, 1, 1), 2, Math.BitIncrement(2));
        AssertMiss(single, Ray(new(1.5, 1.5, 1.5), new(1, 0, 0), 0));
        AssertMiss(default, Ray(new(-1, 1.5, 1.5), new(1, 0, 0)));

        AssertHit(solid, Ray(new(4, 0, 1), new(-1, 0, 0)), new(3, 0, 1), 0, 1);
        AssertMiss(solid, Ray(new(4, 0, 1), new(0, 1, 0)));
        AssertMiss(solid, Ray(new(-1, 3, 1), new(1, 1, 0)));
        AssertHit(solid, Ray(new(0, 0, 0), new(1, 0, 0)), new(0, 0, 0), 0, 1);
        AssertHit(single, Ray(new(0, 0, 0), new(1, 1, 1)), new(1, 1, 1), 1, 2);

        var sideOnly = Set(default, 1, 0, 0);
        AssertMiss(sideOnly, Ray(new(0, 0, 0), new(1, 1, 0)));
        AssertMiss(sideOnly, Ray(new(0, 0, 0), new(1, 1, 1)));
        AssertHit(sideOnly, Ray(new(0, 0, 0), new(1, Math.BitDecrement(1), 0)),
            new(1, 0, 0), 1, 1 / Math.BitDecrement(1));
        AssertMiss(solid, Ray(new(-double.Epsilon, 1.5, 1.5), new(0, 1, 0)));
        AssertHit(solid, Ray(new(0, 0, 0), new(double.Epsilon, 1, 0)), new(0, 0, 0), 0, 1);

        // First hit is determined by ray order, even when bit order is reversed.
        var pair = Set(Set(default, 0, 0, 0), 3, 0, 0);
        AssertHit(pair, Ray(new(5, 0.5, 0.5), new(-1, 0, 0)), new(3, 0, 0), 1, 2);
    }

    public static void Exhaustive()
    {
        double[] origins = [-1, 0, 0.5, 1, 1.5, 2, 3.5, 4, 5];
        for (int pattern = 0; pattern < 3; pattern++)
        {
            var dense = new DenseVoxelGrid(4, 4, 4);
            SpatialBlock64 block = default;
            for (int z = 0; z < 4; z++)
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                dense[x, y, z] = pattern == 1 || (pattern == 2 && ((x + y + z) % 2 == 0));
                if (dense[x, y, z])
                    block = Set(block, x, y, z);
            }

            foreach (double z in origins)
            foreach (double y in origins)
            foreach (double x in origins)
            for (int dz = -1; dz <= 1; dz++)
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0 && dz == 0)
                    continue;

                Compare(dense, block, Ray(new(x, y, z), new(dx, dy, dz), 4.5));
            }
        }
    }

    public static void Randomized()
    {
        var random = new Random(RandomSeed);
        var dense = new DenseVoxelGrid(4, 4, 4);
        for (int sample = 0; sample < 25_000; sample++)
        {
            SpatialBlock64 block = default;
            double density = random.NextDouble();
            for (int z = 0; z < 4; z++)
            for (int y = 0; y < 4; y++)
            for (int x = 0; x < 4; x++)
            {
                dense[x, y, z] = random.NextDouble() < density;
                if (dense[x, y, z])
                    block = Set(block, x, y, z);
            }

            DomainPoint origin = new(Origin(), Origin(), Origin());
            DomainPoint direction = new(Direction(), Direction(), Direction());
            if (direction == default)
                direction = new DomainPoint(1, 0, 0);
            double max = (sample % 5 == 0) ? random.Next(0, 9) : random.NextDouble() * 20;
            var ray = Ray(origin, direction, max);
            try
            {
                Compare(dense, block, ray);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Seed 0x{RandomSeed:X8}, sample {sample}, mask 0x{block.Mask:X16}.", ex);
            }
        }

        double Origin() => random.Next(4) == 0 ? random.Next(-2, 7) : random.NextDouble() * 10 - 3;
        double Direction() => random.Next(4) == 0 ? 0 : random.NextDouble() * 6 - 3;
    }

    public static void Diagnostics()
    {
        Span<VoxelVisit> actual = stackalloc VoxelVisit[BlockRayTraversal.MaxVisits];
        var ray = Ray(new(0.1, 0.2, 0.3), new(1, 1, 1));
        Check.Equal(false, BlockRayTraversal.Trace(default, ray, actual, out int count, out var block, out _));
        Check.Equal(10, count);
        Check.Equal(new RayInterval(0, 3.7), block);
        var expected = new List<VoxelVisit>();
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            var cell = new VoxelCell(x, y, z);
            if (DenseVoxelGrid.TryIntersectCell(cell, ray, out var interval))
                expected.Add(new VoxelVisit(cell, interval, false));
        }
        expected.Sort((a, b) => a.Interval.Enter.CompareTo(b.Interval.Enter));
        Check.Equal(expected.Count, count);
        for (int i = 0; i < count; i++)
            Check.Equal(expected[i], actual[i]);

        var cellAtSeven = expected[6].Cell;
        var occupied = Set(default, cellAtSeven.X, cellAtSeven.Y, cellAtSeven.Z);
        Check.Equal(true, BlockRayTraversal.Trace(occupied, ray, actual, out count, out _, out var hit));
        Check.Equal(7, count);
        Check.Equal(new VoxelVisit(hit.Cell, hit.Interval, true), actual[count - 1]);
        Check.Throws<ArgumentOutOfRangeException>(() =>
            BlockRayTraversal.Trace(occupied, ray, new VoxelVisit[9], out _, out _, out _));
    }

    public static void InvalidInputs()
    {
        var solid = new SpatialBlock64(ulong.MaxValue);
        var dense = new DenseVoxelGrid(4, 4, 4);
        VoxelRay[] invalid =
        [
            default,
            Ray(new(double.NaN, 0, 0), new(1, 0, 0)),
            Ray(new(0, double.NegativeInfinity, 0), new(1, 0, 0)),
            Ray(default, new(1, 0, double.PositiveInfinity)),
            Ray(default, new(double.NaN, 1, 0)),
            Ray(default, new(1, 0, 0), -1),
            Ray(default, new(1, 0, 0), double.PositiveInfinity),
            Ray(default, new(1, 0, 0), double.NaN),
            Ray(new(Math.BitIncrement(VoxelRay.MaxOriginMagnitude), 0, 0), new(-1, 0, 0))
        ];

        foreach (var ray in invalid)
        {
            Check.Throws<ArgumentOutOfRangeException>(() => BlockRayTraversal.AnyHit(default, ray));
            Check.Throws<ArgumentOutOfRangeException>(() => BlockRayTraversal.TryFirstHit(solid, ray, out _));
            Check.Throws<ArgumentOutOfRangeException>(() => BlockRayTraversal.TryClip(ray, out _));
            Check.Throws<ArgumentOutOfRangeException>(() => dense.TryFirstHit(ray, out _));
        }

        var rectangle = new DenseVoxelGrid(2, 3, 5);
        rectangle[1, 2, 4] = true;
        Check.Equal(true, rectangle.TryFirstHit(Ray(new(3, 2.5, 4.5), new(-1, 0, 0)), out var hit));
        Check.Equal(new VoxelHit(new(1, 2, 4), new(1, 2)), hit);
        Check.Throws<ArgumentOutOfRangeException>(() => _ = rectangle[2, 0, 0]);
        Check.Throws<OverflowException>(() => new DenseVoxelGrid(int.MaxValue, 2, 1));
    }

    private static void Compare(DenseVoxelGrid dense, SpatialBlock64 block, VoxelRay ray)
    {
        bool expected = dense.TryFirstHit(ray, out var reference);
        bool any = BlockRayTraversal.AnyHit(block, ray);
        bool first = BlockRayTraversal.TryFirstHit(block, ray, out var actual);
        if (expected != any || expected != first || (expected && reference != actual))
            throw new InvalidOperationException($"Ray {ray}. Reference {expected}: {reference}. Any {any}. First {first}: {actual}.");
    }

    private static void AssertHit(SpatialBlock64 block, VoxelRay ray, VoxelCell cell, double enter, double exit)
    {
        Compare(DenseFromBlockForAnalyticalCase(block), block, ray);
        Check.Equal(true, BlockRayTraversal.TryFirstHit(block, ray, out var hit));
        Check.Equal(new VoxelHit(cell, new RayInterval(enter, exit)), hit);
    }

    private static void AssertMiss(SpatialBlock64 block, VoxelRay ray)
    {
        Compare(DenseFromBlockForAnalyticalCase(block), block, ray);
        Check.Equal(false, BlockRayTraversal.AnyHit(block, ray));
    }

    private static DenseVoxelGrid DenseFromBlockForAnalyticalCase(SpatialBlock64 block)
    {
        // Analytical expectations above are hand-written. Exhaustive/random fixtures set the two stores independently.
        var dense = new DenseVoxelGrid(4, 4, 4);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            dense[x, y, z] = block.IsOccupied(SpatialBlock64.Index(x, y, z));
        return dense;
    }

    private static SpatialBlock64 Set(SpatialBlock64 block, int x, int y, int z) =>
        block.WithOccupied(SpatialBlock64.Index(x, y, z));

    private static VoxelRay Ray(DomainPoint origin, DomainPoint direction, double max = 16) =>
        new(origin, direction, max);
}
