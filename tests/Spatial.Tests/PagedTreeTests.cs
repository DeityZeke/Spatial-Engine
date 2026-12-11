using System.Runtime.CompilerServices;
using SpatialLab;

internal static class PagedTreeTests
{
    public static void RolloverBoundsAndAvailability()
    {
        Check.Equal(ushort.MaxValue, TreePage.CheckedOffset(ushort.MaxValue));
        Check.Throws<OverflowException>(() => TreePage.CheckedOffset(ushort.MaxValue + 1));
        Check.Throws<OverflowException>(() => TreePage.CheckedOffset(-1));

        foreach (var mode in new[] { TreePageMode.OneLevel, TreePageMode.TwoLevels, TreePageMode.TwoLevelsEntries, TreePageMode.UpperCompressedPages })
        {
            var lattice = new DomainLattice(8, 8, 8, 8);
            var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: mode);
            var reference = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64);
            var full = new SpatialBlock64(ulong.MaxValue);
            for (int z = 0; z < 16; z++)
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                Set(new GridPoint(x, y, z), full);
            var nextPage = new GridPoint(16, 0, 0);
            Set(nextPage, new SpatialBlock64(1));
            writer.SetNonresident(new GridPoint(-1, 0, 0));
            reference.SetNonresident(new GridPoint(-1, 0, 0));
            var first = writer.Publish();
            var expected = reference.Publish();
            Check.Equal(expected.Bounds, first.Bounds);
            Check.Equal(expected.Memory.OccupiedVoxels, first.Memory.OccupiedVoxels);
            Check.Equal(4097, first.Memory.ResidentBricks);
            Check.Equal(mode == TreePageMode.OneLevel ? 66 : 3, first.Memory.Pages);

            var inside = lattice.ResolveFinest(default, 2);
            Check.Equal(RegionOccupancy.Full, first.Classify(inside, 2).Occupancy);
            var near = new VoxelRay(new(-7, 0.5, 0.5), new(1, 0, 0), 75);
            Check.Equal(TreeRayTraversal.Query(expected, near, RayQuery.Closest), TreeRayTraversal.Query(first, near, RayQuery.Closest));

            // Removing the first slot shifts packed offsets in that page. The far slot and next page must remain addressable.
            Set(default, default);
            writer.SetNonresident(new GridPoint(15, 15, 15));
            reference.SetNonresident(new GridPoint(15, 15, 15));
            var changed = writer.Publish();
            expected = reference.Publish();
            Check.Equal(expected.Bounds, changed.Bounds);
            Check.Equal(expected.Classify(inside), changed.Classify(inside));
            Check.Equal(expected.GetBrick(nextPage), changed.GetBrick(nextPage));
            Check.Equal(PointOccupancy.Occupied, first.GetCell(default));
            Check.Equal(PointOccupancy.Empty, changed.GetCell(default));
            Check.Equal(PointOccupancy.Nonresident, changed.GetCell(new(60, 60, 60)));
            var gap = TreeRayTraversal.Query(changed, near, RayQuery.Closest);
            Check.Equal(new GridPoint(4, 0, 0), gap.Candidate!.Value.Cell);
            foreach (var query in Enum.GetValues<RayQuery>())
            foreach (int cap in new[] { 2, 3, 7, 8 })
            foreach (int work in new[] { 0, 5, 50, int.MaxValue })
                Check.Equal(TreeRayTraversal.Query(expected, near, query, cap, work), TreeRayTraversal.Query(changed, near, query, cap, work));

            Set(nextPage, default);
            var retired = writer.Publish();
            expected = reference.Publish();
            Check.Equal(changed.Memory.Pages - 1, retired.Memory.Pages);
            Check.Equal(expected.Bounds, retired.Bounds);
            Check.Equal(PointOccupancy.Occupied, changed.GetCell(new(64, 0, 0)));
            Check.Equal(PointOccupancy.Empty, retired.GetCell(new(64, 0, 0)));
            var accounting = new SnapshotAccounting();
            retired.Account(accounting);
            Check.Equal(retired.Memory.Pages, accounting.Pages);
            Check.Equal(retired.Memory.NodeBytes, accounting.NodeBytes);
            Check.Equal(retired.Memory.TerminalBytes, accounting.TerminalBytes);

            void Set(GridPoint point, SpatialBlock64 block)
            {
                writer.SetBrick(point, block);
                reference.SetBrick(point, block);
            }
        }
    }

    public static void PayloadOnlyCopyAndRelease()
    {
        var (writer, obsolete) = ReplacePage();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, blocking: true);
        Check.Equal(false, obsolete.IsAlive);
        Check.Equal(PointOccupancy.Occupied, writer.Published.GetCell(new(1, 0, 0)));
        GC.KeepAlive(writer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid Writer, WeakReference Obsolete) ReplacePage()
    {
        var lattice = new DomainLattice(6, 6, 6, 6);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.TwoLevels);
        writer.SetCell(default, true);
        writer.SetCell(new GridPoint(63, 63, 63), true);
        writer.SetNonresident(new GridPoint(0, 1, 0));
        var before = writer.Publish();
        var oldPage = before.SiblingRoots!.Values.Single().Cursor.Branch(0).Children;
        var weak = new WeakReference(oldPage);
        writer.SetCell(new(1, 0, 0), true);
        var next = writer.Publish();
        var work = next.Publication.Incremental;
        Check.Equal(1, work.PagesWritten);
        Check.Equal(3 * sizeof(ulong), (int)work.PageBytesWritten);
        Check.Equal(3, work.PageArraysReused);
        Check.Equal(0, work.ChangedMasks);
        Check.Equal(PointOccupancy.Empty, before.GetCell(new(1, 0, 0)));
        Check.Equal(PointOccupancy.Nonresident, before.GetCell(new(0, 4, 0)));
        var accounting = new SnapshotAccounting();
        next.Account(accounting);
        long bytes = accounting.PageBackingBytes;
        before.Account(accounting);
        Check.Equal(3L * sizeof(ulong), accounting.PageBackingBytes - bytes);
        Check.Equal(true, weak.IsAlive);
        return (writer, weak);
    }
}
