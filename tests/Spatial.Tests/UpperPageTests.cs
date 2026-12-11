using System.Runtime.CompilerServices;
using SpatialLab;

internal static class UpperPageTests
{
    public static void PageSeams()
    {
        Check.Equal(2 * IntPtr.Size, Unsafe.SizeOf<CompactPageEntrance>());
        foreach (int depth in new[] { 5, 12, 19, 24, 30 })
        {
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var candidate = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages);
            var plain = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels);
            long width = 1L << depth;
            int pageDepth = (depth & 1) == 0 ? 4 : 3;
            int prefixLength = depth - 2 - pageDepth;
            var first = new GridPoint(-width / 4, 0, -width / 4);
            var point = BrickCoordinates.MinCell(first);
            var far = first with { X = first.X + (1L << (pageDepth - 1)) };
            var other = BrickCoordinates.MinCell(far);
            var rootKey = new GridPoint(-1, 0, -1);
            var oracle = new LabReference();
            oracle.Apply([new(LabEditKind.NonresidentBrick, first), new(LabEditKind.Occupy, other)]);
            foreach (var writer in new[] { candidate, plain })
            {
                writer.SetNonresident(first);
                writer.SetBrick(far, new(1));
                writer.Publish();
            }
            var held = candidate.Published;
            var control = plain.Published;
            var entry = Locate(held, rootKey, first);
            Check.Equal(0, entry.Index);
            Check.Equal(2, entry.Page.Branches);
            Check.Equal(2, entry.Page.InternalUnaryBranches);
            Check.Equal(1, entry.Page.Branch(1).ChildBase);
            Check.Equal(0u, entry.Prefix.X);
            Check.Equal(prefixLength, entry.Prefix.Length);
            if (prefixLength > 0)
            {
                Check.Equal(entry.Page, new CompactPageEntrance(entry.Group, 0).Page);
                Check.Throws<ArgumentOutOfRangeException>(() => new CompactPageEntrance(entry.Group, 1));
                Check.Throws<ArgumentException>(() => new CompactPageEntrance(new[] { default(SiblingNode) }, 0));
                Check.Throws<ArgumentException>(() => new CompactPageEntrance([entry.Group[0], entry.Group[0]], 0));
            }
            Check.Throws<IndexOutOfRangeException>(() => entry.Page.Branch(2));
            Check.Throws<IndexOutOfRangeException>(() => entry.Page.Terminal(2));
            int omitted = Math.Max(0, prefixLength / 2 - 1);
            Check.Equal(omitted, held.Memory.OmittedNodes);
            Check.Equal(omitted, control.Memory.Nodes - held.Memory.Nodes);
            Check.Equal(control.Chains().UnarySteps, held.Chains().UnarySteps);
            var compact = Account(held);
            var uncompressed = Account(control);
            Check.Equal(48L * omitted, uncompressed.NodeBytes + uncompressed.GroupHeaderEstimateBytes
                - compact.NodeBytes - compact.GroupHeaderEstimateBytes);
            Check.Equal(2, compact.PageInternalUnaryBranches);

            VoxelRay[] rays =
            [
                new(new(point.X - .5, .5, point.Z + .5), new(1, 0, 0), other.X - point.X + 8),
                new(new(other.X + 7, .5, point.Z + .5), new(-1, 0, 0), other.X - point.X + 12),
                new(new(point.X - .5, 4, point.Z + .5), new(1, 0, 0), other.X - point.X + 8),
                new(new(other.X - .5, -.5, point.Z + .5), new(1, 1, 0), 8)
            ];
            var a = new TreeRayTrace(8, 0, expandUniformAny: false);
            var b = new TreeRayTrace(8, 0, expandUniformAny: false);
            foreach (var ray in rays)
            foreach (var query in Enum.GetValues<RayQuery>())
            {
                var exact = oracle.Query(ray, query);
                var actual = TreeRayTraversal.Query(held, ray, query);
                Check.Equal(exact.Proof, actual.Proof);
                Check.Equal(exact.Stop, actual.Stop);
                if (query == RayQuery.Closest)
                    Check.Equal(exact.Candidate, actual.Candidate);
                foreach (int cap in Enumerable.Range(0, depth + 1))
                foreach (int work in Enumerable.Range(0, depth + 9).Append(int.MaxValue))
                {
                    Check.Equal(TreeRayTraversal.Query(control, ray, query, cap, work, a),
                        TreeRayTraversal.Query(held, ray, query, cap, work, b));
                    Check.Equal(a.RootTests, b.RootTests);
                    Check.Equal(a.ChildTests, b.ChildTests);
                    Check.Equal(a.TerminalLoads, b.TerminalLoads);
                    foreach (var probe in new[] { point, other })
                    {
                        var address = lattice.ResolveFinest(probe, cap);
                        Check.Equal(control.Classify(address, cap, work), held.Classify(address, cap, work));
                    }
                }
            }

            var regions = new SpatialRegion[128];
            var visible = new GridBounds(point, new(other.X + 4, 4, other.Z + 4));
            var report = held.Inspect(visible, depth, false, false, regions, pathPrefixes: true);
            Check.Equal(false, report.Truncated);
            Check.Equal(prefixLength > 0, regions[..report.Count].Any(r => r.Kind == SpatialRegionKind.CompressedPath && r.EvidenceDepth == prefixLength));
            Check.Equal(true, regions[..report.Count].Any(r => r.Kind == SpatialRegionKind.Nonresident));
            candidate.SetBrick(first, default);
            var relocated = candidate.Publish();
            var newer = Locate(relocated, rootKey, far);
            Check.Equal(1, newer.Page.Branches);
            Check.Equal(0, newer.Page.Branch(0).ChildBase);
            Check.Equal(1, entry.Page.Branch(1).ChildBase);
            Check.Equal(PointOccupancy.Occupied, relocated.GetCell(other));
            Check.Equal(PointOccupancy.Nonresident, held.GetCell(point));
            Account(relocated);
        }

        var fullLattice = new DomainLattice(12, 12, 12, 12);
        var filled = new HierarchicalBrickGrid(fullLattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages);
        for (int z = 0; z < 16; z++)
        for (int y = 0; y < 16; y++)
        for (int x = 0; x < 16; x++)
            filled.SetBrick(new GridPoint(x, y, z), new(ulong.MaxValue));
        var fullView = filled.Publish();
        Check.Equal(true, Locate(fullView, default, default).Prefix.EndpointFull);
        var pageAddress = fullLattice.ResolveFinest(default, 6);
        Check.Equal(RegionOccupancy.Full, fullView.Classify(pageAddress, 6, 4).Occupancy);
        var fullRay = new VoxelRay(new(-.5, .5, .5), new(1, 0, 0), 4);
        Check.Equal(RayProof.Hit, TreeRayTraversal.Query(fullView, fullRay, RayQuery.Any, 6, 4).Proof);
        Check.Equal(QueryStop.InspectionDepth, TreeRayTraversal.Query(fullView, fullRay, RayQuery.Closest, 6, 4).Stop);
        filled.SetBrick(default, default);
        Check.Equal(false, Locate(filled.Publish(), default, new(1, 0, 0)).Prefix.EndpointFull);
        Check.Equal(RegionOccupancy.Mixed, filled.Published.Classify(pageAddress).Occupancy);
        Check.Equal(RegionOccupancy.Full, fullView.Classify(pageAddress).Occupancy);
    }

    public static void History()
    {
        var lattice = new DomainLattice(19, 19, 19, 19);
        foreach (var directory in new[] { RootDirectoryMode.Flat, RootDirectoryMode.Hash256 })
        {
            var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages,
                directory: directory, acceleration: RootAccelerationMode.SpatialMidpoint);
            var plain = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels,
                directory: directory, acceleration: RootAccelerationMode.SpatialMidpoint);
            writer.SetBrick(default, new(1));
            plain.SetBrick(default, new(1));
            var baseline = writer.Publish();
            plain.Publish();
            var original = Locate(baseline, default, default);
            using var start = new Barrier(3);
            var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
            {
                start.SignalAndWait();
                var ray = new VoxelRay(new(-.5, .5, .5), new(1, 0, 0), 8);
                for (int i = 0; i < 256; i++)
                {
                    Check.Equal(RayProof.Hit, TreeRayTraversal.Query(baseline, ray, RayQuery.Closest).Proof);
                    Check.Equal(PointOccupancy.Empty, baseline.GetCell(new(1, 0, 0)));
                }
            })).ToArray();
            start.SignalAndWait();
            for (int bit = 3; bit < lattice.MaxDepth - 2; bit++)
            {
                var fork = new GridPoint(1L << bit, 0, 0);
                writer.SetBrick(fork, new(5));
                plain.SetBrick(fork, new(5));
                var split = writer.Publish();
                var control = plain.Publish();
                var preserved = Locate(split, default, default);
                Check.Equal(true, ReferenceEquals(original.Page, preserved.Page));
                Check.Equal(2, split.Memory.Pages);
                Check.Equal(control.Bounds, split.Bounds);
                Check.Equal(control.Memory.Nodes, split.Memory.Nodes + split.Memory.OmittedNodes);
                Check.Equal(bit >= 7 ? 2 : 0, split.Memory.CompressedPaths);
                Check.Equal(control.GetBrick(fork), split.GetBrick(fork));
                Check.Equal(PointOccupancy.Empty, baseline.GetCell(BrickCoordinates.MinCell(fork)));
                Account(split);
                writer.SetBrick(fork, default);
                plain.SetBrick(fork, default);
                var merged = writer.Publish();
                plain.Publish();
                Check.Equal(baseline.Memory, merged.Memory);
                Check.Equal(original.Prefix, Locate(merged, default, default).Prefix);
                Check.Equal(true, ReferenceEquals(original.Page, Locate(merged, default, default).Page));
                Account(merged);
            }
            Task.WaitAll(readers);
            writer.SetBrick(default, new(3));
            writer.SetBrick(default, new(1));
            var canceled = writer.Publish();
            Check.Equal(0, canceled.Publication.Incremental.PagesWritten);
            Check.Equal(true, ReferenceEquals(original.Page, Locate(canceled, default, default).Page));
            writer.SetBrick(default, new(3));
            var replacement = writer.Publish();
            Check.Equal(original.Prefix, Locate(replacement, default, default).Prefix);
            Check.Equal(1, replacement.Publication.Incremental.PagesWritten);
            Check.Equal(8L, replacement.Publication.Incremental.PageBytesWritten);
            Check.Equal(2, replacement.Publication.Incremental.PageArraysReused);
            Check.Equal(PointOccupancy.Empty, baseline.GetCell(new(1, 0, 0)));
            Check.Equal(PointOccupancy.Occupied, replacement.GetCell(new(1, 0, 0)));
            Account(replacement);
        }

        var (recreated, old) = Retire(lattice);
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
        Check.Equal(false, old.IsAlive);
        Check.Equal(1, recreated.Published.Memory.Roots);
        GC.KeepAlive(recreated);
        Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Octree, pages: TreePageMode.UpperCompressedPages));
        Check.Throws<ArgumentException>(() => new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages, compress: true));
        Check.Throws<ArgumentException>(() => new AggregateView(recreated.Published));
    }

    private static (SiblingNode[] Group, int Index, TreePage Page, PathPrefix Prefix) Locate(TreeSnapshot view, GridPoint key, GridPoint brick)
    {
        Check.Equal(true, view.TryGetSibling(key, out var root));
        var cursor = new UpperPageCursor(root.Group);
        int remaining = view.BrickDepth, index = 0;
        PathPrefix prefix = default;
        while (remaining > UpperPageWriter.PageSpan)
        {
            if (cursor.TryPath(index, out prefix, out var endpoint))
            {
                Check.Equal(true, prefix.Contains(brick, remaining));
                index = 0;
                cursor = endpoint;
                remaining -= prefix.Length;
                break;
            }
            remaining -= view.MaxStep;
            var slot = cursor.Branch(index);
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, view.MaxStep);
            Check.Equal(true, (slot.Presence & bit) != 0);
            cursor = cursor.Child(slot, TreeReadStorage.Rank(slot.Presence, bit), out index);
        }
        var group = (SiblingNode[])cursor.Group;
        return (group, index, (TreePage)group[index].Children, prefix);
    }

    private static SnapshotAccounting Account(TreeSnapshot view)
    {
        var memory = new SnapshotAccounting();
        view.Account(memory);
        Check.Equal(view.Memory.NodeBytes, memory.NodeBytes);
        Check.Equal(view.Memory.TerminalBytes, memory.TerminalBytes);
        Check.Equal(view.Memory.Pages, memory.Pages);
        Check.Equal(view.Memory.PageBranches, memory.PageInternalBranches);
        return memory;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid, WeakReference) Retire(DomainLattice lattice)
    {
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages);
        writer.SetBrick(default, new(1));
        var held = writer.Publish();
        var page = new WeakReference(Locate(held, default, default).Page);
        writer.SetBrick(default, default);
        Check.Equal(0, writer.Publish().Memory.Roots);
        writer.SetBrick(default, new(1));
        writer.Publish();
        Check.Equal(PointOccupancy.Occupied, held.GetCell(default));
        return (writer, page);
    }
}
