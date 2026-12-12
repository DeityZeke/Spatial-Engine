using System.Runtime.CompilerServices;
using SpatialLab;

internal static class RegionReaderTests
{
    public static void Geometry()
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var reference = new LabReference();
        var entries = new Dictionary<GridPoint, SpatialBlock64>();
        var random = new Random(7181);
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
            entries.Add(new(x, y, z), new((x ^ y ^ z) % 3 == 0 ? ulong.MaxValue : 0x9090505A5A0F0101UL));
        entries.Add(new(-1, 0, 0), new(1UL << 63));
        entries.Add(new(32, 0, 0), new(1));
        entries.Add(new(-600, 11, 300), new(0x700));
        var gap = new GridPoint(4, 0, 0);
        reference.Apply([new(LabEditKind.NonresidentBrick, gap)]);
        foreach (var (key, entry) in entries)
        for (int bit = 0; bit < 64; bit++)
            if (entry.IsOccupied(bit))
                reference.Apply([new(LabEditKind.Occupy, TreeCoordinates.ChildMin(BrickCoordinates.MinCell(key), bit, 0))]);

        var boxes = new List<GridBounds> { new(new(-4, 0, 0), new(0, 4, 4)), new(new(-1, 0, 0), new(20, 16, 16)),
            new(new(15, 0, 0), new(16, 8, 8)), new(new(16, 0, 0), new(20, 4, 4)), new(new(127, 0, 0), new(129, 4, 4)),
            new(default, default), new(new(20, 0, 0), new(21, 4, 4)), new(new(120, 12, 13), new(134, 19, 32)) };
        for (int i = 0; i < 20; i++)
        {
            var min = new GridPoint(random.Next(-5, 18), random.Next(-5, 18), random.Next(-5, 18));
            var max = new GridPoint(min.X + random.Next(1, 15), min.Y + random.Next(1, 15), min.Z + random.Next(1, 15));
            boxes.Add(new(min, max));
        }
        foreach (var box in boxes)
        {
            var expected = GridCells(box).Where(p => reference.GetCell(p) == PointOccupancy.Occupied).ToHashSet();
            bool unavailable = GridCells(box).Any(p => reference.GetCell(p) == PointOccupancy.Nonresident);
            foreach (var snapshot in MakeViews())
            foreach (var selection in Enum.GetValues<RegionSelection>())
            {
                var storage = new GridPoint[expected.Count];
                var visitor = new RegionCells(storage);
                var output = snapshot.ReadRegion(box, ref visitor, default(RegionBox), selection);
                Check.Equal(new RegionReadResult(RegionStop.Complete, unavailable), output);
                Check.Equal(expected.Count, visitor.Written);
                Check.Equal(true, storage.Distinct().Count() == storage.Length && expected.SetEquals(storage));
                var count = new RegionCount();
                Check.Equal(output, snapshot.ReadRegion(box, ref count, default(RegionBox), selection));
                Check.Equal((UInt128)expected.Count, count.Cells);
            }
        }

        foreach (var snapshot in MakeViews())
        {
            var storage = new GridPoint[2];
            var visitor = new RegionCells(storage);
            var box = new GridBounds(default, new(16, 16, 16));
            Check.Equal(RegionStop.OutputCapacity, snapshot.ReadRegion(box, ref visitor, default(RegionBox)).Stop);
            Check.Equal(2, visitor.Written);
            var any = new RegionAny();
            Check.Equal(RegionStop.CallerStopped, snapshot.ReadRegion(box, ref any, default(RegionBox)).Stop);
            Check.Equal(new RegionReadResult(RegionStop.Complete, true),
                snapshot.ReadRegion(TreeCoordinates.Box(new(16, 0, 0), 4), ref any, default(RegionBox)));
            var count = new RegionCount();
            Check.Equal(RegionStop.WorkBudget, snapshot.ReadRegion(box, ref count, default(RegionBox), maxWork: 0).Stop);
            bool rejected = false;
            try { snapshot.ReadRegion(new(new(1, 0, 0), default), ref count, default(RegionBox)); }
            catch (ArgumentException) { rejected = true; }
            Check.Equal(true, rejected);

            var lod = new RegionLod(32768);
            var output = new List<RegionLodTile>();
            var oracle = new VoxelWorkload();
            foreach (int size in new[] { 0, 1, 4, 5 })
            foreach (int stop in Enumerable.Range(0, size + 1))
            {
                var stage = lod.Begin(size, stop);
                var query = TreeCoordinates.Box(default, 1L << size);
                var found = snapshot.ReadRegion(query, ref stage, default(RegionBox));
                Check.Equal(RegionStop.Complete, lod.Write(default, output, 32768, found).Stop);
                oracle.Select(address => reference.Classify(lattice.GetFinestBounds(address)), lattice, default, size, stop);
                Check.Equal(true, output.SequenceEqual(oracle.Lod.Select(r => new RegionLodTile(r.Min, r.Shift, r.Occupancy))));
            }
        }
        return;

        IEnumerable<TreeSnapshot> MakeViews()
        {
            yield return Build(TreeLayout.Octree, false, TreePageMode.None);
            yield return Build(TreeLayout.Octree, true, TreePageMode.None);
            yield return Build(TreeLayout.Wide64, true, TreePageMode.None, true);
            yield return Build(TreeLayout.Wide64, true, TreePageMode.TwoLevels);
            yield return Build(TreeLayout.Wide64, true, TreePageMode.ParentPackedPoints);
            yield return Build(TreeLayout.Wide64, true, TreePageMode.ParentCompressedSingle);
            yield return Build(TreeLayout.Wide64, true, TreePageMode.UpperCompressedPages);
        }

        TreeSnapshot Build(TreeLayout layout, bool incremental, TreePageMode pages, bool compress = false)
        {
            var writer = new HierarchicalBrickGrid(lattice, layout, incremental, pages, RootDirectoryMode.Hash256,
                compress: compress, awareness: pages == TreePageMode.UpperCompressedPages ? CompressionAwareness.Handoff : CompressionAwareness.Disabled);
            foreach (var (point, entry) in entries)
                writer.SetBrick(point, entry);
            writer.SetNonresident(gap);
            return writer.Publish();
        }
    }

    public static void NativeAndLimits()
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var lattice = new DomainLattice(30, 30, 30, 30);
                var root = new GridPoint(DomainLattice.MinFinestCoordinate, 0, 0);
                var hole = new GridPoint(root.X + 1, 0, 0);
                var unknown = new GridPoint(root.X + 2, 0, 0);
                var whole = TreeCoordinates.Box(root, 1L << 30);
                Span<GridPoint> buffer = stackalloc GridPoint[4];
                foreach (var backing in new[] { UniformBacking.Slots, UniformBacking.PackedTerminals })
                foreach (var layout in Enum.GetValues<UniformLayout>())
                {
                    var native = new BatchedUniformBrickGrid(lattice, layout, backing: backing);
                    native.SetRegion(lattice.ResolveFinest(root, 0), CoverageKind.Full);
                    native.SetRegion(lattice.ResolveFinest(hole, 30), CoverageKind.Empty);
                    native.SetRegion(lattice.ResolveFinest(unknown, 30), CoverageKind.Unavailable);
                    var view = native.Publish();
                    var count = new RegionCount();
                    var trace = new RegionReadTrace();
                    Check.Equal(new RegionReadResult(RegionStop.Complete, true), view.ReadRegion(whole, ref count, default(RegionBox), trace: trace));
                    Check.Equal((UInt128.One << 90) - 2, count.Cells);
                    Check.Equal(true, trace.Branches <= 28 && trace.SolidTiles < 250);
                    var cells = new RegionCells(buffer);
                    Check.Equal(true, view.ReadRegion(whole, ref cells, default(RegionBox)).Stop == RegionStop.OutputCapacity);
                    Check.Equal(4, cells.Written);
                }

                var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages,
                    awareness: CompressionAwareness.Handoff);
                writer.SetCell(root, true);
                writer.SetCell(new(DomainLattice.MaxFinestCoordinateExclusive - 1, -1, 0), true);
                var snapshot = writer.Publish();
                var all = new GridBounds(new(long.MinValue, long.MinValue, long.MinValue), new(long.MaxValue, long.MaxValue, long.MaxValue));
                var roots = new RegionReadTrace();
                var occupied = new RegionCount();
                Check.Equal(true, snapshot.ReadRegion(all, ref occupied, default(RegionBox), trace: roots).IsExact);
                Check.Equal((UInt128)2, occupied.Cells);
                Check.Equal(true, roots.ScannedResidents);
                Check.Equal(0L, roots.DirectoryProbes);
                Check.Equal(2L, roots.ResidentRoots);
                Check.Equal(true, roots.Paths > 0);
                occupied = new();
                Check.Equal(RegionStop.WorkBudget,
                    snapshot.ReadRegion(all, ref occupied, default(RegionBox), roots: RegionRoots.Nominal, maxWork: 16).Stop);
            }
            catch (Exception error) { failure = error; }
        }, 128 * 1024);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw new InvalidOperationException("Depth-30 retained region reader failed.", failure);
    }

    public static void History()
    {
        var (writer, obsolete) = ReadOldThenRetire();
        for (int i = 0; i < 4 && obsolete.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Check.Equal(false, obsolete.IsAlive);
        GC.KeepAlive(writer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid, WeakReference) ReadOldThenRetire()
    {
        var lattice = new DomainLattice(11, 11, 11, 11);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentCompressedSingle,
            directory: RootDirectoryMode.Hash256, awareness: CompressionAwareness.Handoff);
        var permanent = new GridPoint(-2048, 0, 0);
        writer.SetCell(default, true);
        writer.SetCell(permanent, true);
        var held = writer.Publish();
        Check.Equal(true, held.TryGetSibling(default, out var retire));
        Check.Equal(true, held.TryGetSibling(new(-1, 0, 0), out var shared));
        var weak = new WeakReference(retire.Group);
        var all = new GridBounds(new(-3000, -12, -12), new(9000, 20, 20));
        using var start = new Barrier(5);
        Task[] readers = Enumerable.Range(0, 4).Select(_ => Task.Run(() =>
        {
            start.SignalAndWait();
            for (int i = 0; i < 80; i++)
            {
                var storage = new GridPoint[2];
                var visitor = new RegionCells(storage);
                Check.Equal(true, held.ReadRegion(all, ref visitor, default(RegionBox)).IsExact);
                Check.Equal(2, visitor.Written);
                Check.Equal(true, storage.Contains(default(GridPoint)) && storage.Contains(permanent));
            }
        })).ToArray();
        start.SignalAndWait();
        for (int i = 0; i < 16; i++)
        {
            var cell = new GridPoint(2048L + i * 256, i, i);
            writer.SetCell(cell, true);
            writer.SetCell(default, false);
            var next = writer.Publish();
            Check.Equal(true, next.TryGetSibling(new(-1, 0, 0), out var kept));
            Check.Equal(true, ReferenceEquals(shared, kept));
            writer.SetCell(cell, false);
            writer.Publish();
        }
        Task.WaitAll(readers);
        var beforeCancel = writer.Published;
        writer.SetCell(new(9, 9, 9), true);
        writer.SetCell(new(9, 9, 9), false);
        var after = writer.Publish();
        Check.Equal(true, ReferenceEquals(beforeCancel, after));
        var finalCount = new RegionCount();
        Check.Equal(true, after.ReadRegion(all, ref finalCount, default(RegionBox)).IsExact);
        Check.Equal((UInt128)1, finalCount.Cells);
        return (writer, weak);
    }

    public static void Items()
    {
        var items = ItemWorkload.Scene(480, "objects");
        var indexes = new[] { new PublishedItemBins(items, false), new PublishedItemBins(items, false, ItemDiscovery.Mask),
            new PublishedItemBins(items, true, ItemDiscovery.Contained, true), new PublishedItemBins(items, false, ItemDiscovery.Shape) };
        foreach (var index in indexes)
        {
            for (int id = 0; id < items.Length; id++)
                index.Add(id);
            index.Finish();
        }
        var labs = indexes.Select(index => new ItemWorkload(items, index)).ToArray();
        var random = new Random(72604);
        for (int i = 0; i < 32; i++)
        {
            var center = i % 3 == 0 ? items[i].Center : new GridPoint(random.Next(-400, 400), random.Next(-400, 400), random.Next(-400, 400));
            int radius = i % 2 == 0 ? 16 : 192;
            var box = new GridBounds(new(center.X - 6, center.Y - 100, center.Z - 3), new(center.X + 11, center.Y + 128, center.Z + 9));
            var camera = new WorkloadFrustum(center, 4, 128 + 4 * i);
            var expected = Enumerable.Range(0, items.Length).Where(id => WorkloadGeometry.Intersects(box, items[id].Bounds)).ToArray();
            var inSphere = Enumerable.Range(0, items.Length).Where(id => WorkloadGeometry.Distance(center, items[id].Center) <= radius * radius).ToArray();
            var visible = Enumerable.Range(0, items.Length).Where(id => Visible(items[id].Bounds, camera)).ToArray();
            foreach (var lab in labs)
            {
                lab.Range(box);
                Check.Equal(true, lab.Results.SequenceEqual(expected));
                lab.Radius(center, radius);
                Check.Equal(true, lab.Results.SequenceEqual(inSphere));
                lab.Frustum(camera);
                Check.Equal(true, lab.Results.SequenceEqual(visible));
            }
        }
        foreach (var lab in labs)
            lab.OverlappingPairs(items.Length);
        Check.Equal(true, labs.All(lab => lab.Pairs.SequenceEqual(labs[0].Pairs) && lab.CandidatePairs == labs[0].CandidatePairs));

        static bool Visible(GridBounds bounds, WorkloadFrustum camera)
        {
            // Check each legal X slice independently of the optimized frustum's lower bound.
            for (long shift = camera.Near; shift <= camera.Far; shift++)
            {
                long x = camera.Eye.X + shift;
                if (x >= bounds.Min.X && x < bounds.Max.X
                    && camera.Eye.Y + shift >= bounds.Min.Y && camera.Eye.Y - shift < bounds.Max.Y
                    && camera.Eye.Z + shift >= bounds.Min.Z && camera.Eye.Z - shift < bounds.Max.Z)
                    return true;
            }
            return false;
        }
    }

    private static IEnumerable<GridPoint> GridCells(GridBounds box)
    {
        for (long z = box.Min.Z; z < box.Max.Z; z++)
        for (long y = box.Min.Y; y < box.Max.Y; y++)
        for (long x = box.Min.X; x < box.Max.X; x++)
            yield return new(x, y, z);
    }
}
