using System.Runtime.CompilerServices;
using SpatialLab;

internal static class CompactNativeTests
{
    public static void AuthorityAndRanks()
    {
        Check.Equal(16, Unsafe.SizeOf<Coverage>());
        var lattice = new DomainLattice(3, 3, 3, 3);
        var root = new CellAddress(default, default, 0);
        foreach (var basis in new[] { CoverageKind.Empty, CoverageKind.Full, CoverageKind.Unavailable })
        foreach (var layout in Enum.GetValues<UniformLayout>())
        foreach (var backing in new[] { UniformBacking.CompactBranches, UniformBacking.PackedTerminals })
        foreach (bool directPoints in new[] { false, true })
        {
            var subject = new BatchedUniformBrickGrid(lattice, layout, maskSummaries: true, backing: backing, directPoints: directPoints);
            var scalar = new UniformBrickGrid(lattice, layout);
            Assign(root, basis);
            Assign(Address(1), CoverageKind.Empty);
            Assign(Address(2), CoverageKind.Full);
            Assign(Address(5), CoverageKind.Unavailable);
            // Relative brick ranks 0, 1 and 2 have different coverage, including an unavailable bit at rank 1.
            Place(0, 1);
            Place(3, 3);
            Assign(lattice.ResolveFinest(TreeCoordinates.ChildMin(default, 3, 2) with { Y = 5 }, 3), CoverageKind.Unavailable);
            Place(7, 0x101);
            var held = subject.Publish();
            var expected = scalar.Publish();
            Compare(held, expected);
            var branch = (CompactUniformBranch)held.Root(default).Data!;
            Check.Equal(basis, branch.Basis);
            Check.Equal((byte)0x89, branch.Mixed);
            Check.Equal(layout == UniformLayout.Split, (branch.Explicit & (1 << 4)) != 0);
            Check.Equal(backing == UniformBacking.PackedTerminals ? 0 : 3, branch.ReferenceCount);
            Check.Equal(backing == UniformBacking.PackedTerminals ? 6 : 0, branch.WordCount);
            if (backing == UniformBacking.PackedTerminals)
            {
                for (int i = 0; i < 3; i++)
                {
                    var child = branch.Child(new[] { 0, 3, 7 }[i]);
                    Check.Equal((byte)(i + 1), child.TerminalSlot);
                    Check.Equal(true, ReferenceEquals(child.Data, branch));
                }
            }

            var cached = new AggregateReader(AggregateIdentity.Backing, 1024);
            var uncached = new AggregateReader(AggregateIdentity.Backing, 0);
            var heldMoments = cached.Read(new(held), root, AggregateKind.Moments, out _);
            Check.Equal(uncached.Read(new(expected), root, AggregateKind.Moments, out _), heldMoments);
            Place(0, ulong.MaxValue);
            var moved = subject.Publish();
            Compare(moved, scalar.Publish());
            var movedBranch = (CompactUniformBranch)moved.Root(default).Data!;
            Check.Equal(backing == UniformBacking.PackedTerminals ? (byte)1 : (byte)0, movedBranch.Child(3).TerminalSlot);
            Check.Equal(UniformWords.From(branch.Child(3)), UniformWords.From(movedBranch.Child(3)));
            Check.Equal(uncached.Read(new(moved), root, AggregateKind.Moments, out _),
                cached.Read(new(moved), root, AggregateKind.Moments, out _));
            Check.Equal(heldMoments, cached.Read(new(held), root, AggregateKind.Moments, out _));
            Place(7, 1);
            Place(7, 0x101);
            Check.Equal(true, ReferenceEquals(moved, subject.Publish()));

            Assign(Address(3), CoverageKind.Full);
            Assign(root, CoverageKind.Unavailable);
            Check.Equal(CoverageKind.Unavailable, subject.Publish().Root(default).Kind);
            Check.Equal(0L, subject.LastBatch.Writes.PackedTerminalsWritten);
            Check.Equal(true, subject.LastBatch.Superseded > 0);
            var memory = new UniformAccounting();
            held.Account(memory);
            Check.Equal(1L, memory.CompactBranches);
            Check.Equal(3L, memory.Terminals);
            var regions = new UniformRegion[24];
            int described = held.Inspect(new GridBounds(default, new(8, 8, 8)), 1, true, regions).Count;
            Check.Equal(3, regions[..described].Count(region => region.Role == UniformRegionRole.Terminal));

            CellAddress Address(int key) => new(default, TreeCoordinates.ChildMin(default, key, 0), 1);
            void Assign(CellAddress address, CoverageKind kind)
            {
                subject.SetRegion(address, kind);
                scalar.SetRegion(address, kind);
            }
            void Place(int key, ulong occupied)
            {
                var brick = TreeCoordinates.ChildMin(default, key, 0);
                subject.SetBrick(brick, new(occupied));
                scalar.SetBrick(brick, new(occupied));
            }
            void Compare(UniformSnapshot candidate, UniformSnapshot control)
            {
                Check.Equal(control.Bounds, candidate.Bounds);
                Check.Equal(control.OccupiedCells, candidate.OccupiedCells);
                Check.Equal(control.UnavailableCells, candidate.UnavailableCells);
                for (int z = 0; z < 8; z++)
                for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    var point = new GridPoint(x, y, z);
                    Check.Equal(control.GetCell(point), candidate.GetCell(point));
                    if (x == 0)
                    {
                        var ray = new VoxelRay(new(-1, y + .5, z + .5), new(1, 0, 0), 10);
                        foreach (int cap in new[] { 0, 1, 2, 3 })
                        foreach (int work in new[] { 0, 1, 2, 3, int.MaxValue })
                        foreach (var query in Enum.GetValues<RayQuery>())
                        {
                            var a = new TreeRayTrace(0, 0);
                            var b = new TreeRayTrace(0, 0);
                            Check.Equal(control.Query(ray, query, cap, work, a), candidate.Query(ray, query, cap, work, b));
                            Check.Equal(a.ChildTests, b.ChildTests);
                        }
                    }
                }
            }
        }
    }

    public static void DirectPointDensity()
    {
        foreach (int depth in new[] { 2, 3, 7 })
        foreach (var backing in new[] { UniformBacking.CompactBranches, UniformBacking.PackedTerminals })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, backing: backing, directPoints: true);
            var control = new UniformBrickGrid(lattice, UniformLayout.Overlay);
            int width = 1 << depth;
            int tiles = depth == 2 ? 1 : 2;
            for (int z = 0; z < tiles; z++)
            for (int y = 0; y < tiles; y++)
            for (int x = 0; x < tiles; x++)
            {
                var tile = new GridPoint(x - width / 4, y, z);
                var block = new SpatialBlock64((1UL << (x + 2 * y + 4 * z)) | (1UL << 63));
                writer.SetBrick(tile, block);
                control.SetBrick(tile, block);
            }
            var gap = lattice.ResolveFinest(new(-width + 2, 1, 0), depth);
            writer.SetRegion(gap, CoverageKind.Unavailable);
            control.SetRegion(gap, CoverageKind.Unavailable);
            var actual = writer.Publish();
            var expected = control.Publish();
            Check.Equal(true, actual.DirectPoints);
            for (int z = 0; z < 4 * tiles; z++)
            for (int y = 0; y < 4 * tiles; y++)
            for (int x = -width; x < -width + 4 * tiles; x++)
            {
                var point = new GridPoint(x, y, z);
                Check.Equal(expected.GetCell(point), actual.GetCell(point));
            }
        }
        Check.Throws<ArgumentException>(() => new BatchedUniformBrickGrid(new(3, 3, 3, 3), UniformLayout.Split, directPoints: true));
    }
}
