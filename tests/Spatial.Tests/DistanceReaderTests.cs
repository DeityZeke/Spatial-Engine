using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab;

internal static class DistanceReaderTests
{
    public static void Bounds()
    {
        long limit = DomainLattice.MaxFinestCoordinateExclusive;
        var represented = new GridBounds(new(-limit, -limit, -limit), new(limit, limit, limit));
        var opposite = new GridPoint((limit << 3) - 1, -limit << 3, (limit << 3) - 1);
        var random = new Random(172018);
        Span<UInt128> axes = stackalloc UInt128[12];
        foreach (int scale in new[] { 0, 3 })
        for (int trial = 0; trial < 45; trial++)
        {
            var query = trial == 0 && scale == 3 ? opposite : new GridPoint(
                random.NextInt64(-limit, limit) << scale, random.NextInt64(-limit, limit) << scale, random.NextInt64(-limit, limit) << scale);
            var metric = new LatticeDistance(query, scale, represented);
            var point = new GridPoint((-limit + trial) << scale, (limit - 1 - trial) << scale, -limit << scale);
            Check.Equal(Exact(query, point), metric.Point(point));
            var envelope = metric.Envelope(metric.Point(point));
            Check.Equal(true, WorkloadGeometry.Contains(envelope, TreeCoordinates.RootOf(point, scale)));
            var min = new GridPoint(-limit, 0, limit - (1L << 12));
            foreach (int step in new[] { 1, 2 })
            {
                int shift = 5;
                metric.ChildAxes(min, shift, step, axes);
                for (int key = 0; key < 1 << (3 * step); key++)
                {
                    var child = TreeCoordinates.ChildMin(min, key, shift);
                    var box = TreeCoordinates.Box(TreeCoordinates.RootMin(child, scale), 1L << (shift + scale));
                    var clamp = new GridPoint(Clamp(query.X, box.Min.X, box.Max.X), Clamp(query.Y, box.Min.Y, box.Max.Y),
                        Clamp(query.Z, box.Min.Z, box.Max.Z));
                    var expected = Exact(query, clamp);
                    Check.Equal(expected, metric.Lower(child, shift));
                    Check.Equal(expected, LatticeDistance.ChildLower(key, axes));
                }
            }
        }
        bool rejected = false;
        try { _ = new LatticeDistance(new(limit, 0, 0), 0, represented); }
        catch (ArgumentOutOfRangeException) { rejected = true; }
        Check.Equal(true, rejected);

        static long Clamp(long value, long from, long to) => value < from ? from : value >= to ? to - 1 : value;
    }

    public static void Items()
    {
        var items = ItemWorkload.Scene(196, "objects");
        var modes = new[] { new DistanceOptions(DistanceOrder.DepthFirst), new(DistanceOrder.NearFirst),
            new(DistanceOrder.SortedChildren, ReuseAxes: true, CutoffMask: true, SeedLocal: true),
            new(DistanceOrder.BestFirst), new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true, SeedBest: true) };
        var indexes = modes.Select((mode, i) => new PublishedItemBins(items, i % 2 == 0, ItemDiscovery.Contained,
            pageBacking: i == 1, distanceOrder: mode, smallK: i != 2, binary: i == 0, compressed: i == 3)).ToArray();
        var present = Enumerable.Repeat(false, items.Length).ToArray();
        var output = new List<int>();
        var trace = new OrderedItemTrace();
        var work = new ItemQueryWork();
        foreach (var tree in indexes)
        {
            Check.Equal(true, tree.NearestOrdered(default, 8, output, ref work, modes[0]).IsExact);
            Check.Equal(0, output.Count);
        }
        var random = new Random(438217);
        for (int round = 0; round < 19; round++)
        {
            if (round < 2)
            {
                for (int id = round == 0 ? 0 : 1; id < (round == 0 ? 1 : items.Length); id++)
                {
                    present[id] = true;
                    foreach (var tree in indexes) tree.Add(id);
                }
            }
            else
            {
                int id = random.Next(items.Length);
                if (present[id])
                    foreach (var tree in indexes) tree.Remove(id);
                present[id] = round % 3 != 0;
                if (present[id])
                {
                    items[id] = new(round % 2 == 0 ? new(-8, 0, 0) : new(8192 + round, -1, 0), items[id].Half);
                    foreach (var tree in indexes) tree.Add(id);
                }
            }
            foreach (var tree in indexes) tree.Finish();
            foreach (var center in new[] { default(GridPoint), new(-8, 0, 0), new(8191, 0, 0), new(-30000, 60000, 123123) })
            foreach (int k in new[] { 1, 8, 32, 256 })
            {
                var expected = Enumerable.Range(0, items.Length).Where(id => present[id])
                    .OrderBy(id => Exact(center, items[id].Center)).ThenBy(id => id).Take(k).ToArray();
                for (int i = 0; i < modes.Length; i++)
                {
                    output.Clear();
                    var status = indexes[i].NearestOrdered(center, k, output, ref work, modes[i]);
                    Check.Equal(true, status.IsExact);
                    Check.Equal(true, expected.SequenceEqual(output));
                }
            }
        }
        output.Clear();
        Check.Equal(DistanceStop.OutputCapacity, indexes[4].NearestOrdered(default, 8, output, ref work, modes[4], outputCapacity: 7).Stop);
        Check.Equal(0, output.Count);
        Check.Equal(true, indexes[4].NearestOrdered(default, 8, output, ref work, modes[4], trace, maxDistance: 64).IsExact);
        Check.Equal(true, Enumerable.Range(0, items.Length).Where(id => present[id] && Exact(default, items[id].Center) <= 64)
            .OrderBy(id => Exact(default, items[id].Center)).ThenBy(id => id).Take(8).SequenceEqual(output));
        Check.Equal(trace.ExactDistances, (long)trace.Unique.Count);
        var large = new[] { new WorkloadItem(new((DomainLattice.MaxFinestCoordinateExclusive << 3) - 1, 0, 0), 0),
            new WorkloadItem(new(DomainLattice.MinFinestCoordinate << 3, 0, 0), 0) };
        var signed = new PublishedItemBins(large, true, ItemDiscovery.Contained, distanceOrder: modes[3]);
        signed.Add(0);
        signed.Add(1);
        signed.Finish();
        output.Clear();
        signed.Nearest(new((DomainLattice.MinFinestCoordinate << 3) + 10, 0, 0), 2, output, ref work);
        Check.Equal(true, output.SequenceEqual(new[] { 1, 0 }));
    }

    public static void Occupancy()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var native = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, backing: UniformBacking.PackedTerminals);
        native.SetRegion(lattice.ResolveFinest(default, 0), CoverageKind.Full);
        native.SetRegion(lattice.ResolveFinest(default, 30), CoverageKind.Unavailable);
        native.SetRegion(lattice.ResolveFinest(new(0, 0, 1), 30), CoverageKind.Empty);
        var view = native.Publish();
        var proof = view.FindNearestOccupied(default, out var candidate);
        Check.Equal(true, proof.RelevantUnavailable);
        Check.Equal((GridPoint?)new(0, 1, 0), candidate.Cell);
        Check.Equal(UInt128.One, candidate.Cutoff);
        var distant = new GridPoint((1L << 29) + 23, 17, 47);
        Check.Equal(true, view.FindNearestOccupied(distant, out candidate).IsExact);
        Check.Equal((GridPoint?)distant, candidate.Cell);
        Check.Equal(UInt128.Zero, candidate.Cutoff);
        Check.Equal(DistanceStop.WorkBudget, view.FindNearestOccupied(default, out _, maxWork: 0).Stop);

        var explicitWriter = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages,
            awareness: CompressionAwareness.Handoff);
        var scratch = new DistanceScratch();
        explicitWriter.SetCell(new(-1, 0, 0), true);
        explicitWriter.SetNonresident(default);
        for (int i = 0; i < 64; i++)
            explicitWriter.SetCell(TreeCoordinates.ChildMin(new(128, 0, 0), i, 2), true);
        var explicitView = explicitWriter.Publish();
        var best = new DistanceOptions(DistanceOrder.BestFirst);
        candidate = new();
        Check.Equal(DistanceStop.WorkBudget, explicitView.ReadNearest(default, 0, ref candidate, scratch, best with { MaxWork = 0 }).Stop);
        Check.Equal(DistanceStop.FrontierCapacity, explicitView.ReadNearest(default, 0, ref candidate, scratch, best with { FrontierCapacity = 0 }).Stop);
        candidate = new();
        Check.Equal(DistanceStop.FrontierCapacity, explicitView.ReadNearest(default, 0, ref candidate, scratch, best with { FrontierCapacity = 1 }).Stop);
        candidate = new();
        Check.Equal(true, explicitView.ReadNearest(default, 0, ref candidate, scratch, best).RelevantUnavailable);
        Check.Equal((GridPoint?)new(-1, 0, 0), candidate.Cell);
        candidate = new();
        Check.Equal(true, explicitView.ReadNearest(new(140, 12, 12), 0, ref candidate, scratch, best).IsExact);
        Check.Equal((GridPoint?)new(140, 12, 12), candidate.Cell);
        var stopped = new StoppingSink();
        Check.Equal(DistanceStop.OutputCapacity, explicitView.ReadNearest(new(140, 12, 12), 0, ref stopped, scratch, best).Stop);

        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                var near = new NearestOccupied();
                var sorted = new DistanceOptions(DistanceOrder.SortedChildren, ReuseAxes: true);
                Check.Equal(true, explicitView.ReadNearest(new(140, 12, 12), 0, ref near, new(), sorted).IsExact);
                Check.Equal((GridPoint?)new(140, 12, 12), near.Cell);
                Check.Equal(true, view.FindNearestOccupied(distant, out _).IsExact);
            }
            catch (Exception error) { failure = error; }
        }, 128 * 1024);
        thread.Start();
        thread.Join();
        if (failure is not null)
            throw new InvalidOperationException("Depth-30 distance reader failed.", failure);
    }

    private readonly struct StoppingSink : IDistanceSink
    {
        public UInt128 Cutoff => UInt128.MaxValue;
        public bool Offer(GridPoint cell, UInt128 lowerBound) => false;
    }

    public static void History()
    {
        var scratch = new DistanceScratch();
        var (writer, obsolete) = ReadHistorical(scratch);
        for (int i = 0; i < 4 && obsolete.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
        }
        Check.Equal(false, obsolete.IsAlive);
        GC.KeepAlive(scratch);
        GC.KeepAlive(writer);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (HierarchicalBrickGrid, WeakReference) ReadHistorical(DistanceScratch scratch)
    {
        var lattice = new DomainLattice(11, 11, 11, 11);
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.ParentCompressedSingle,
            directory: RootDirectoryMode.Hash256);
        writer.SetCell(default, true);
        writer.SetCell(new(2048, 0, 0), true);
        var held = writer.Publish();
        Check.Equal(true, held.TryGetSibling(default, out var root));
        var retired = new WeakReference(root.Group);
        var best = new DistanceOptions(DistanceOrder.BestFirst);
        var nearest = new NearestOccupied();
        Check.Equal(true, held.ReadNearest(default, 0, ref nearest, scratch, best).IsExact);
        using var start = new Barrier(3);
        var readers = Enumerable.Range(0, 2).Select(_ => Task.Run(() =>
        {
            var local = new DistanceScratch();
            start.SignalAndWait();
            for (int i = 0; i < 32; i++)
            {
                var candidate = new NearestOccupied();
                Check.Equal(true, held.ReadNearest(default, 0, ref candidate, local, best).IsExact);
                Check.Equal((GridPoint?)default(GridPoint), candidate.Cell);
            }
        })).ToArray();
        start.SignalAndWait();
        writer.SetCell(default, false);
        writer.SetCell(new(-2048, -3, 0), true);
        var later = writer.Publish();
        nearest = new();
        Check.Equal(true, later.ReadNearest(default, 0, ref nearest, scratch, best).IsExact);
        Check.Equal((GridPoint?)new(2048, 0, 0), nearest.Cell);
        writer.SetCell(new(1, 1, 1), true);
        writer.SetCell(new(1, 1, 1), false);
        var cancelled = writer.Publish();
        Check.Equal(true, later.TryGetSibling(new(1, 0, 0), out var unchanged));
        Check.Equal(true, cancelled.TryGetSibling(new(1, 0, 0), out var reused) && ReferenceEquals(unchanged, reused));
        nearest = new();
        Check.Equal(true, cancelled.ReadNearest(default, 0, ref nearest, scratch, best).IsExact);
        Check.Equal((GridPoint?)new(2048, 0, 0), nearest.Cell);
        Task.WaitAll(readers);
        return (writer, retired);
    }

    private static UInt128 Exact(GridPoint a, GridPoint b)
    {
        BigInteger x = (BigInteger)a.X - b.X, y = (BigInteger)a.Y - b.Y, z = (BigInteger)a.Z - b.Z;
        return (UInt128)(x * x + y * y + z * z);
    }
}
