using SpatialLab;

internal static class LatticeTests
{
    private static readonly DomainLattice Rectangular = new(3, 3, 4, 2);

    public static void BoundaryOwnership()
    {
        var left = Rectangular.Resolve(new DomainPoint(Math.BitDecrement(-8), -0.01, 3.99), 3);
        Check.Equal(new CellAddress(new GridPoint(-2, -1, 0), new GridPoint(7, 7, 7), 3), left);
        var seam = Rectangular.Resolve(new DomainPoint(-8, 0, 4), 3);
        Check.Equal(new CellAddress(new GridPoint(-1, 0, 1), default, 3), seam);
        Check.Equal(seam, Rectangular.Resolve(new DomainPoint(Math.BitIncrement(-8), 0, 4), 3));
        Check.Equal(default(CellAddress), Rectangular.Resolve(new DomainPoint(-0.0, 0, 0), 0));

        var coarse = new DomainLattice(0, 30, 30, 30);
        Check.Equal(new GridPoint(-1, 0, 0), coarse.Resolve(new DomainPoint(-double.Epsilon, double.Epsilon, 0), 0).Root);
        Check.Equal(new GridPoint(-1, 0, 1), Rectangular.Resolve(new DomainPoint(-0.5, 0.5, 4.5), 0).Root);
    }

    public static void RoundTrips()
    {
        for (int depth = 0; depth <= Rectangular.MaxDepth; depth++)
        {
            int cellsInRoot = (int)Math.Pow(2, depth);
            int finestPerCell = 8 / cellsInRoot;
            for (int z = -9; z <= 9; z++)
            for (int y = -9; y <= 9; y++)
            for (int x = -9; x <= 9; x++)
            {
                var latticeInput = new GridPoint(x, y, z);
                var address = Rectangular.ResolveFinest(latticeInput, depth);
                var root = new GridPoint(FloorDivide(x, 8), FloorDivide(y, 8), FloorDivide(z, 8));
                var region = new GridPoint(
                    FloorDivide(x, finestPerCell),
                    FloorDivide(y, finestPerCell),
                    FloorDivide(z, finestPerCell));
                var local = new GridPoint(
                    region.X - root.X * cellsInRoot,
                    region.Y - root.Y * cellsInRoot,
                    region.Z - root.Z * cellsInRoot);
                var min = new GridPoint(region.X * finestPerCell, region.Y * finestPerCell, region.Z * finestPerCell);
                var max = new GridPoint(min.X + finestPerCell, min.Y + finestPerCell, min.Z + finestPerCell);

                Check.Equal(new CellAddress(root, local, depth), address);
                Check.Equal(new GridBounds(min, max), Rectangular.GetFinestBounds(address));
                Check.Equal(new DomainBounds(
                    new DomainPoint(min.X, min.Y * 2, min.Z * 0.5),
                    new DomainPoint(max.X, max.Y * 2, max.Z * 0.5)), Rectangular.GetBounds(address));
                Check.Equal(address, Rectangular.Resolve(new DomainPoint(x + 0.25, y * 2 + 0.5, z * 0.5 + 0.125), depth));
                Check.Equal(address, Rectangular.Resolve(Rectangular.GetCenter(address), depth));
            }
        }
    }

    public static void Hierarchy()
    {
        var start = Rectangular.Resolve(new DomainPoint(-8, 0, 4), 0);
        Check.Equal(false, Rectangular.TryGetParent(start, out _));
        WalkChildren(start);
    }

    private static void WalkChildren(CellAddress address)
    {
        if (address.Depth == Rectangular.MaxDepth)
            return;

        var parentBounds = Rectangular.GetBounds(address);
        var center = Rectangular.GetCenter(address);
        for (int octant = 0; octant < 8; octant++)
        {
            var child = Rectangular.GetChild(address, octant);
            Check.Equal(true, Rectangular.TryGetParent(child, out var parent));
            Check.Equal(address, parent);
            Check.Equal(address.Root, child.Root);
            Check.Equal(address.Depth + 1, child.Depth);

            var expected = new DomainBounds(
                new DomainPoint(
                    (octant % 2 == 0) ? parentBounds.Min.X : center.X,
                    (octant / 2 % 2 == 0) ? parentBounds.Min.Y : center.Y,
                    (octant / 4 == 0) ? parentBounds.Min.Z : center.Z),
                new DomainPoint(
                    (octant % 2 == 0) ? center.X : parentBounds.Max.X,
                    (octant / 2 % 2 == 0) ? center.Y : parentBounds.Max.Y,
                    (octant / 4 == 0) ? center.Z : parentBounds.Max.Z));
            Check.Equal(expected, Rectangular.GetBounds(child));
            WalkChildren(child);
        }
    }

    public static void PhysicalSize()
    {
        Check.Equal(new DomainPoint(4, 8, 2), Rectangular.GetCellSize(1));
        CheckDepth(8, SizeRounding.NoCoarser, 1);
        CheckDepth(8, SizeRounding.NoFiner, 1);
        CheckDepth(7, SizeRounding.NoCoarser, 2);
        CheckDepth(7, SizeRounding.NoFiner, 1);
        CheckDepth(7, SizeRounding.Nearest, 1);
        CheckDepth(5.5, SizeRounding.Nearest, 2);
        CheckDepth(6, SizeRounding.Nearest, 2);
        CheckDepth(20, SizeRounding.Nearest, 0);
        CheckDepth(20, SizeRounding.NoCoarser, 0);
        CheckDepth(1, SizeRounding.Nearest, 3);
        CheckDepth(1, SizeRounding.NoFiner, 3);
        Check.Equal(false, Rectangular.TrySelectDepth(20, SizeRounding.NoFiner, out _));
        Check.Equal(false, Rectangular.TrySelectDepth(1, SizeRounding.NoCoarser, out _));
    }

    public static void Limits()
    {
        var deep = new DomainLattice(30, 30, 30, 30);
        long min = -(1L << 51);
        long max = 1L << 51;
        var first = deep.Resolve(new DomainPoint(min, 0, 0), 30);
        var last = deep.Resolve(new DomainPoint(Math.BitDecrement(max), 0, 0), 30);
        Check.Equal(min, deep.GetFinestBounds(first).Min.X);
        Check.Equal(max, deep.GetFinestBounds(last).Max.X);
        Check.Equal(last, deep.Resolve(deep.GetCenter(last), 30));
        Check.Equal(first, deep.Resolve(deep.GetCenter(first), 30));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.Resolve(new DomainPoint(max, 0, 0), 30));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.Resolve(new DomainPoint(Math.BitDecrement(min), 0, 0), 30));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.ResolveFinest(new GridPoint(long.MinValue, 0, 0), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.ResolveFinest(new GridPoint(0, long.MaxValue, 0), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.GetBounds(new CellAddress(new GridPoint(long.MaxValue, 0, 0), default, 0)));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.GetBounds(new CellAddress(default, new GridPoint(0, 0, -1), 1)));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.GetBounds(new CellAddress(default, new GridPoint(2, 0, 0), 1)));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.Resolve(new DomainPoint(0, double.NaN, 0), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.Resolve(new DomainPoint(0, 0, double.NegativeInfinity), 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.Resolve(default, 31));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.GetCellSize(-1));
        Check.Throws<ArgumentOutOfRangeException>(() => new DomainLattice(-1, 0, 0, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => new DomainLattice(1, 31, 0, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => new DomainLattice(1, 0, -21, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.GetChild(default, 8));
        Check.Throws<InvalidOperationException>(() => deep.GetChild(first, 0));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.TrySelectDepth(0, SizeRounding.Nearest, out _));
        Check.Throws<ArgumentOutOfRangeException>(() => deep.TrySelectDepth(1, (SizeRounding)3, out _));
    }

    private static int FloorDivide(int value, int divisor) => (int)Math.Floor((double)value / divisor);

    private static void CheckDepth(double width, SizeRounding rounding, int expected)
    {
        Check.Equal(true, Rectangular.TrySelectDepth(width, rounding, out int actual));
        Check.Equal(expected, actual);
    }
}
