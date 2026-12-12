using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureDistances(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        switch (scene)
        {
            case "roots": MeasureNearestRoots(rows, profile, size); return;
            case "native": MeasureNativeNearest(rows); return;
            case "mixed": MeasureDistanceMixed(rows, profile, size); return;
        }

        var items = scene == "coincident"
            ? Enumerable.Range(0, size).Select(id => new WorkloadItem(id < size / 2 ? new(-8, 0, 0)
                : new(-7 + id % 2, id % 3, id % 5), 0)).ToArray()
            : ItemWorkload.Scene(size, scene);
        var index = ItemIndex(profile, items);
        long before = GC.GetTotalMemory(true);
        BuildIndex(index, items.Length);
        long live = GC.GetTotalMemory(true) - before;
        var centers = scene == "coincident" ? new GridPoint[] { new(-8, 0, 0), default, new(-80, 12, 16) } : DistanceCenters(items);
        int[] counts = scene == "coincident" ? [1, 8, 128, size + 1] : [1, 8, 32];
        var ordered = centers.Select(center => Enumerable.Range(0, size)
            .OrderBy(id => WorkloadGeometry.Distance(center, items[id].Center)).ThenBy(id => id).Take(counts.Max()).ToArray()).ToArray();
        var query = new ItemWorkload(items, index);
        foreach (int k in counts)
        {
            var expected = ordered.Select(ids => HashItems(ids.Take(k))).ToArray();
            query.Nearest(centers[0], k);
            Check(query.Results.SequenceEqual(ordered[0].Take(k)), "nearest scale ordering");
            var work = new { query.Work.Candidates, query.Work.PayloadReads, Results = query.Results.Count,
                FrontierCapacity = (index as PublishedItemBins)?.FrontierCapacity, ResultCapacity = (index as PublishedItemBins)?.ResultCapacity,
                FrontierEntryBytes = DistanceScratch.EntryBytes };
            MeasureApp(rows, "D01", $"nearest-{k}", size, 32, i =>
            {
                query.Nearest(centers[i % centers.Length], k);
                return HashItems(query.Results);
            }, i => expected[i % centers.Length], work,
                new { StructuralBytes = index.BackingBytes(), ManagedLiveBytes = live, ExactPayloadBytes = size * 32L + 24 });
        }
    }

    private static void MeasureNearestRoots(List<AppMeasurement> rows, string profile, int size)
    {
        var lattice = new DomainLattice(7, 7, 7, 7);
        var points = Enumerable.Range(0, size).Select(i => new GridPoint((i - size / 2) * 2048L, 1, -2)).ToArray();
        bool index = profile == "midpoint";
        bool useSeed = profile == "root-seed";
        var writer = new HierarchicalBrickGrid(lattice, TreeLayout.Wide64, pages: TreePageMode.UpperCompressedPages,
            acceleration: index ? RootAccelerationMode.SpatialMidpoint : RootAccelerationMode.None, awareness: CompressionAwareness.Handoff);
        long setup = Stopwatch.GetTimestamp();
        foreach (var point in points)
            writer.SetCell(point, true);
        long staged = Stopwatch.GetTimestamp();
        var view = writer.Publish();
        long published = Stopwatch.GetTimestamp();
        var memory = new { RootIndexBytes = view.Accelerator?.Bytes ?? 0, SetupStageNs = ToNs(staged - setup), SetupPublishNs = ToNs(published - staged),
            Roots = size, view.Memory.OccupiedVoxels };
        var scratch = new DistanceScratch();
        var options = new DistanceOptions(DistanceOrder.SortedChildren, ReuseAxes: true, SeedLocal: useSeed, RootIndex: index);
        Probe("fixed-local", new(0, 1, -2));
        Probe("empty-midpoint-tie", new(-1024, 1, -2));
        Probe("outside", new(points[^1].X + 10000, -2, 3));
        var outside = new GridPoint(points[^1].X + 2048, 1, -2);
        var held = new TreeSnapshot[8];
        for (int round = 0; round < held.Length; round++)
        {
            held[round] = writer.Published;
            writer.SetCell(outside, (round & 1) == 0);
            writer.Publish();
        }
        var account = new SnapshotAccounting();
        writer.Published.Account(account);
        long current = account.ReservedBytes;
        foreach (var old in held)
            old.Account(account);
        MeasureApp(rows, "D01", "root-churn-publication", size, 12, i =>
        {
            held[i % held.Length] = writer.Published;
            writer.SetCell(outside, (i & 1) == 0);
            var next = writer.Publish();
            return (ulong)next.GetCell(outside);
        }, i => (ulong)((i & 1) == 0 ? PointOccupancy.Occupied : PointOccupancy.Empty),
            new { AdditionalHistoryBytes = account.ReservedBytes - current, HeldViews = held.Length }, memory);
        return;

        void Probe(string name, GridPoint center)
        {
            var expected = points.OrderBy(cell => WorkloadGeometry.Distance(center, cell)).ThenBy(cell => cell.X).First();
            var trace = new DistanceTrace();
            var nearest = new NearestOccupied();
            Check(view.ReadNearest(center, 0, ref nearest, scratch, options, trace).IsExact && nearest.Cell == expected, "sparse nearest point");
            MeasureApp(rows, "D01", name, size, size == 10000 ? 16 : 48, _ =>
            {
                var currentNearest = new NearestOccupied();
                Check(view.ReadNearest(center, 0, ref currentNearest, scratch, options).IsExact, "sparse nearest completion");
                return MixPoint((ulong)currentNearest.Cutoff, currentNearest.Cell!.Value);
            }, _ => MixPoint((ulong)WorkloadGeometry.Distance(center, expected), expected),
                new { trace.RootProbes, trace.ResidentRoots, trace.RootIndexNodes, trace.RootsEntered, trace.Branches, trace.Paths, trace.Terminals, Results = 1 }, memory);
        }
    }

    private static void MeasureNativeNearest(List<AppMeasurement> rows)
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var origin = new GridPoint(DomainLattice.MinFinestCoordinate, 0, 0);
        var unknown = origin with { X = origin.X + 1 };
        var writer = new BatchedUniformBrickGrid(lattice, UniformLayout.Overlay, backing: UniformBacking.PackedTerminals);
        writer.SetRegion(lattice.ResolveFinest(origin, 0), CoverageKind.Full);
        writer.SetRegion(lattice.ResolveFinest(origin, 30), CoverageKind.Empty);
        writer.SetRegion(lattice.ResolveFinest(unknown, 30), CoverageKind.Unavailable);
        var view = writer.Publish();
        var far = origin with { X = origin.X + 255 };
        Probe("native-known-nearest", far, far, false, 0);
        Probe("native-unavailable-nearest", unknown, unknown with { Z = 1 }, true, 1);
        return;

        void Probe(string name, GridPoint point, GridPoint expected, bool unresolved, ulong distance)
        {
            var trace = new DistanceTrace();
            var result = view.FindNearestOccupied(point, out var match, trace: trace);
            Check(result.RelevantUnavailable == unresolved && match.Cell == expected && match.Cutoff == distance, "native nearest evidence");
            MeasureApp(rows, "D01", name, 1, 64, _ =>
            {
                var proof = view.FindNearestOccupied(point, out var nearest);
                return Mix(MixPoint((ulong)nearest.Cutoff, nearest.Cell!.Value), proof.RelevantUnavailable ? 1UL : 0UL);
            }, _ => Mix(MixPoint(distance, expected), unresolved ? 1UL : 0UL), new { trace.Branches, trace.Terminals, trace.ChildBounds });
        }
    }

    private static void MeasureDistanceMixed(List<AppMeasurement> rows, string profile, int size)
    {
        var items = ItemWorkload.Scene(size, "objects");
        var index = ItemIndex(profile, items);
        BuildIndex(index, size);
        var authored = items[0];
        var relocated = authored with { Center = new(400, -250, 22) };
        var query = new ItemWorkload(items, index);
        GridPoint[] centers = [default, new(300, -200, 32), new(3200, 3200, 3200), new(-24, 0, 0)];
        const int radius = 64;
        var lattice = new DomainLattice(7, 7, 7, 7);
        var world = new VoxelWorkloadWorld("compact-pages", lattice);
        var fixture = VoxelWorkload.Building();
        world.Apply(fixture);
        world.Publish();
        var view = world.Current;
        var oracle = Oracle(fixture);
        var ray = DoorCorridorFixture.ObstructionRay;
        var expected = centers.Select((p, i) => Expected(i, p)).ToArray();
        MeasureApp(rows, "D01", "point-box-radius-nearest-los-edit", size, 32, i =>
        {
            int step = i & 3;
            var point = centers[step];
            var next = (i & 1) == 0 ? relocated : authored;
            if (index is AssociationItemIndex compact)
                compact.Move(0, next);
            else
            {
                index.Remove(0);
                items[0] = next;
                index.Add(0);
            }
            index.Finish();
            query.Range(WorkloadGeometry.Around(point, radius));
            ulong hash = HashItems(query.Results);
            query.Radius(point, radius);
            hash = Mix(hash, HashItems(query.Results));
            query.Nearest(point, 8);
            hash = Mix(hash, HashItems(query.Results));
            return Mix(Mix(hash, (ulong)view.GetCell(point)), Hash(view.Query(ray, RayQuery.Any)));
        }, i => expected[i & 3], memory: new { StructuralBytes = index.BackingBytes(), ExactPayloadBytes = size * 32L + 24 });
        return;

        ulong Expected(int i, GridPoint point)
        {
            var box = WorkloadGeometry.Around(point, radius);
            var model = (WorkloadItem[])items.Clone();
            model[0] = (i & 1) == 0 ? relocated : authored;
            int[] ids = Enumerable.Range(0, model.Length).ToArray();
            ulong range = HashItems(ids.Where(id => WorkloadGeometry.Intersects(box, model[id].Bounds)));
            ulong sphere = HashItems(ids.Where(id => WorkloadGeometry.Distance(point, model[id].Center) <= radius * radius));
            ulong nearest = HashItems(ids.OrderBy(id => WorkloadGeometry.Distance(point, model[id].Center)).ThenBy(id => id).Take(8));
            return Mix(Mix(Mix(Mix(range, sphere), nearest), (ulong)oracle.GetCell(point)), Hash(oracle.Query(ray, RayQuery.Any)));
        }
    }
}
