using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SpatialLab;

internal static class CompressedPathTests
{
    [StructLayout(LayoutKind.Sequential)]
    private struct DescriptorAlignment
    {
        public byte Lead;
        public SiblingNode Descriptor;
    }

    public static void Encoding()
    {
        object end = Array.Empty<BrickEntry>();
        Check.Equal(24, Unsafe.SizeOf<SiblingNode>());
        var alignment = new DescriptorAlignment { Lead = 1, Descriptor = default };
        Check.Equal((nint)8, Unsafe.ByteOffset(ref alignment.Lead,
            ref Unsafe.As<SiblingNode, byte>(ref alignment.Descriptor)));
        var slots = new SiblingNode[2];
        Check.Equal((nint)24, Unsafe.ByteOffset(ref slots[0], ref slots[1]));
        for (int length = 1; length <= 28; length++)
        {
            uint max = (1u << length) - 1;
            foreach (uint x in new[] { 0u, 1u, max })
            {
                var prefix = new PathPrefix(x, max, max ^ x, length, true);
                var encoded = prefix.Encode(end);
                Check.Equal(true, PathPrefix.IsEncoded(encoded) && encoded.Presence != 0);
                Check.Equal(prefix, PathPrefix.Decode(encoded));
                Check.Equal(end, encoded.Children);
                var min = new GridPoint(-(1L << 28), -(1L << 28), -(1L << 28));
                var expected = new GridPoint(min.X + ((long)prefix.X << (28 - length)),
                    min.Y + ((long)prefix.Y << (28 - length)), min.Z + ((long)prefix.Z << (28 - length)));
                Check.Equal(expected, prefix.Descendant(min, 28, length));
                Check.Equal(true, prefix.Contains(expected, 28));
            }
        }
        for (int key = 0; key < 64; key++)
        {
            var prefix = PathPrefix.Single(key, 2, false);
            Check.Equal(1UL << key, prefix.HeadBit(2));
            Check.Equal(TreeCoordinates.ChildMin(default, key, 0), prefix.Descendant(default, 2, 2));
            Check.Equal(false, PathPrefix.IsEncoded(prefix.AsBranch(end)));
        }
        Check.Throws<ArgumentOutOfRangeException>(() => new PathPrefix(0, 0, 0, 29, false).Encode(end));
        Check.Throws<ArgumentOutOfRangeException>(() => new PathPrefix(8, 0, 0, 3, false).Encode(end));
    }

    public static void SplitAndRecompress()
    {
        foreach (var layout in Enum.GetValues<TreeLayout>())
        foreach (var pages in layout == TreeLayout.Wide64
            ? new[] { TreePageMode.None, TreePageMode.ParentCompressed, TreePageMode.ParentCompressedSingle }
            : new[] { TreePageMode.None })
        foreach (int depth in new[] { 2, 3, 7, 29, 30 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var writer = new HierarchicalBrickGrid(lattice, layout, pages: pages, compress: pages == TreePageMode.None);
            var flat = new HierarchicalBrickGrid(lattice, layout, incremental: true);
            var rebuild = new HierarchicalBrickGrid(lattice, layout);
            int remaining = depth - 2, step = layout == TreeLayout.Wide64 ? 2 : 1;
            long root = -(1L << remaining);
            var first = new GridPoint(root, 0, 0);
            Set(first, new SpatialBlock64(ulong.MaxValue));
            var old = writer.Publish();
            flat.Publish();
            rebuild.Publish();
            Check.Equal(Math.Max(0, (remaining + step - 1) / step - 1), old.Memory.OmittedNodes);
            Check.Equal(remaining > step ? 1 : 0, old.Memory.CompressedPaths);
            Check.Equal(remaining > step ? remaining : 0, old.Memory.PathLogicalLevels);

            for (int bit = 0; bit < remaining; bit++)
            {
                var second = new GridPoint(root + (1L << bit), 0, 0);
                Set(second, new SpatialBlock64((bit & 1) == 0 ? ulong.MaxValue : 1));
                Compare(second);
                Set(second, default);
                Compare(second);
                foreach (var tree in new[] { writer, flat, rebuild })
                    tree.SetNonresident(second);
                Compare(second);
                Set(second, default);
                Compare(second);
                Check.Equal(old.Memory, writer.Published.Memory);
                Check.Equal(old.Bounds, writer.Published.Bounds);
                Check.Equal(PointOccupancy.Occupied, old.GetCell(new(root * 4, 0, 0)));
                Check.Equal(PointOccupancy.Empty, old.GetCell(new(second.X * 4, 0, 0)));
            }

            Set(first, default);
            Check.Equal(default, writer.Publish().Memory);
            Check.Equal(BrickCoordinates.EmptyBounds, writer.Published.Bounds);

            void Set(GridPoint brick, SpatialBlock64 block)
            {
                writer.SetBrick(brick, block);
                flat.SetBrick(brick, block);
                rebuild.SetBrick(brick, block);
            }

            void Compare(GridPoint second)
            {
                var actual = writer.Publish();
                var expected = flat.Publish();
                var rebuilt = rebuild.Publish();
                Check.Equal(expected.Bounds, actual.Bounds);
                Check.Equal(expected.Memory.Nodes, actual.Memory.Nodes + actual.Memory.OmittedNodes);
                Check.Equal(expected.Memory.Groups, actual.Memory.Groups + actual.Memory.OmittedNodes);
                Check.Equal(expected.Memory.OccupiedVoxels, actual.Memory.OccupiedVoxels);
                var backing = new SnapshotAccounting();
                actual.Account(backing);
                Check.Equal(actual.Memory.NodeBytes, backing.NodeBytes);
                Check.Equal(actual.Memory.TerminalBytes, backing.TerminalBytes);
                if (pages == TreePageMode.None)
                    Check.Equal(24L * actual.Memory.Groups, backing.GroupHeaderEstimateBytes);
                var point = new GridPoint(second.X * 4, 0, 0);
                foreach (var probe in new[] { point, point with { Y = 4 }, new GridPoint(root * 4, 0, 0) })
                    Check.Equal(rebuilt.GetCell(probe), actual.GetCell(probe));

                VoxelRay[] rays = [new(new(point.X + 5, .5, .5), new(-1, 0, 0), (point.X - root * 4) + 8),
                    new(new(root * 4 - .5, .5, .5), new(1, 0, 0), (point.X - root * 4) + 8),
                    new(new(root * 4 - .5, 3.5, 3.5), new(1, -.0625, 0), (point.X - root * 4) + 8)];
                foreach (int cap in new[] { 0, Math.Max(0, depth / 2 - 1), depth / 2, depth - 1, depth })
                foreach (int work in new[] { 0, 1, 4, remaining + 1, int.MaxValue })
                {
                    var address = lattice.ResolveFinest(point, cap);
                    Check.Equal(expected.Classify(address, cap, work), actual.Classify(address, cap, work));
                    foreach (var ray in rays)
                    foreach (var mode in Enum.GetValues<RayQuery>())
                        Check.Equal(TreeRayTraversal.Query(expected, ray, mode, cap, work),
                            TreeRayTraversal.Query(actual, ray, mode, cap, work));
                }
            }
        }
    }

    public static void OracleAndHeldReaders()
    {
        var writer = new HierarchicalBrickGrid(KickoffFixture.CreateLattice(), TreeLayout.Wide64,
            directory: RootDirectoryMode.Hash64, compress: true);
        var oracle = new LabReference();
        writer.SetNonresident(new GridPoint(-1, 0, 0));
        writer.SetCell(new(4097, 0, 0), true);
        oracle.Apply([new LabEdit(LabEditKind.NonresidentBrick, new(-1, 0, 0)),
            new LabEdit(LabEditKind.Occupy, new(4097, 0, 0))]);
        var held = writer.Publish();
        var ray = new VoxelRay(new(-5, .5, .5), new(1, 0, 0), 4105);
        var expected = oracle.Query(ray, RayQuery.Closest);
        Check.Equal(RayProof.Unresolved, expected.Proof);
        Check.Equal(new GridPoint(4097, 0, 0), expected.Candidate!.Value.Cell);
        var trace = new TreeRayTrace(1, 0, expandUniformAny: false);
        Check.Equal(expected, TreeRayTraversal.Query(held, ray, RayQuery.Closest, trace: trace));
        Check.Equal(true, trace.Truncated);
        Check.Equal(true, trace.LogicalPathSteps > trace.Paths);
        FullyOccupiedEndpoint();
        AddressExtremes();

        using var start = new Barrier(3);
        var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 512; i++)
            {
                Check.Equal(expected, TreeRayTraversal.Query(held, ray, RayQuery.Closest));
                Check.Equal(1, held.Memory.NonresidentBricks);
                Check.Equal(2, held.Memory.Roots);
                Check.Equal(PointOccupancy.Empty, held.GetCell(new(4100, 0, 0)));
            }
        })).ToArray();
        start.SignalAndWait();
        for (int i = 0; i < 120; i++)
        {
            writer.SetCell(new(4100, 0, 0), (i & 1) == 0);
            writer.Publish();
        }
        Task.WaitAll(readers);
    }

    private static void FullyOccupiedEndpoint()
    {
        var lattice = new DomainLattice(8, 8, 8, 8);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, compress: true);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            writer.SetBrick(new(x, y, z), new SpatialBlock64(ulong.MaxValue));
        var full = writer.Publish();
        var path = PathPrefix.Decode(full.SiblingRoots![default].Cursor.Branch(0));
        Check.Equal(true, path.EndpointFull);
        Check.Equal(4, path.Length);
        Check.Equal(RegionOccupancy.Full, full.Classify(lattice.ResolveFinest(default, 4), 4).Occupancy);
        Check.Equal(RegionOccupancy.Mixed, full.Classify(lattice.ResolveFinest(default, 0), 4).Occupancy);
        var ray = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 18);
        Check.Equal(RayProof.Hit, TreeRayTraversal.Query(full, ray, RayQuery.Any, 4).Proof);
        writer.SetCell(default, false);
        var mixed = writer.Publish();
        Check.Equal(false, PathPrefix.Decode(mixed.SiblingRoots![default].Cursor.Branch(0)).EndpointFull);
        Check.Equal(QueryStop.InspectionDepth, TreeRayTraversal.Query(mixed, ray, RayQuery.Any, 4).Stop);
        Check.Equal(RayProof.Hit, TreeRayTraversal.Query(full, ray, RayQuery.Any, 4).Proof);

        var regions = new SpatialRegion[32];
        var view = new GridBounds(default, new(16, 16, 16));
        var inspect = full.Inspect(view, 3, false, false, regions, pathPrefixes: true);
        Check.Equal(false, inspect.Truncated);
        Check.Equal(4, inspect.Count);
        Check.Equal(SpatialRegionKind.CompressedPath, regions[0].Kind);
        Check.Equal(24, Unsafe.SizeOf<SiblingNode>());
        for (int i = 1; i < inspect.Count; i++)
        {
            Check.Equal(SpatialRegionKind.PathPrefix, regions[i].Kind);
            Check.Equal(i, regions[i].LogicalDepth);
            Check.Equal(-1, regions[i].PhysicalDepth);
        }
    }

    private static void AddressExtremes()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, compress: true);
        long low = DomainLattice.MinFinestCoordinate, high = DomainLattice.MaxFinestCoordinateExclusive;
        GridPoint[] points = [new(low + 1, low + 1, low + 1), new(high - 2, high - 2, high - 2)];
        var oracle = new LabReference();
        foreach (var cell in points)
        {
            writer.SetCell(cell, true);
            oracle.Apply([new LabEdit(LabEditKind.Occupy, cell)]);
        }
        var snapshot = writer.Publish();
        Check.Equal(new GridBounds(new(low, low, low), new(high, high, high)), snapshot.Bounds);
        Check.Equal(54, snapshot.Memory.OmittedNodes);
        foreach (var cell in points)
        {
            var ray = new VoxelRay(new(cell.X - .5, cell.Y + .5, cell.Z + .5), new(1, 0, 0), 2);
            Check.Equal(PointOccupancy.Occupied, snapshot.GetCell(cell));
            Check.Equal(oracle.Query(ray, RayQuery.Closest), TreeRayTraversal.Query(snapshot, ray, RayQuery.Closest));
        }
    }
}
