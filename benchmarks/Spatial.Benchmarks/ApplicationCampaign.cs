using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private sealed record AppMeasurement(string Job, string Case, int WorkItems, int Operations, string Checksum, double[] NsPerOp,
        double[] AllocatedBytesPerOp, double SampledP95Ns, double SampledP99Ns, double EstimateThroughput, double[] CpuMs, object? Work, object? Memory);

    public static void RunApplication(string track, string profile, int size, string scene)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, track is "distances" or "wind" or "wind-prepared" or "wind-integrated" || track == "evaluation" && scene == "payload-capacity" ? 1_000_000 : 100_000);
        var rows = new List<AppMeasurement>();
        if (track == "objects")
            MeasureObjects(rows, profile, size, scene);
        else if (track == "voxels")
            MeasureVoxels(rows, profile, size);
        else if (track == "collision")
            MeasureCollisionPhases(rows, profile, size);
        else if (track == "regions")
            MeasureRegionStudy(rows, profile, size, scene);
        else if (track == "associations")
            MeasureAssociations(rows, profile, size, scene);
        else if (track == "native-directory")
            MeasureNativeDirectory(rows, profile, size, scene);
        else if (track == "evaluation")
            MeasureEvaluation(rows, profile, size, scene);
        else if (track == "distances")
            MeasureDistances(rows, profile, size, scene);
        else if (track == "occupancy-api")
            MeasureOccupancyApi(rows, profile, size, scene);
        else if (track == "wind")
            MeasureWind(rows, profile, size, scene);
        else if (track == "wind-prepared")
            MeasureWindPreparation(rows, profile, size, scene);
        else if (track == "wind-shelter")
            MeasureWindShelter(rows, profile, size, scene);
        else if (track == "wind-directional")
            MeasureWindDirectional(rows, profile, size, scene);
        else if (track == "wind-integrated")
            MeasureWindIntegrated(rows, profile, size, scene);
        else if (track == "flow")
            MeasurePrevailingFlow(rows, profile, size, scene);
        else if (track == "local-flow")
            MeasureLocalFlow(rows, profile, size, scene);
        else if (track == "routing-flow")
            MeasureRoutingFlow(rows, profile, size, scene);
        else if (track == "direct-flow")
            MeasureDirectFlow(rows, profile, size, scene);
        else if (track == "active-flow")
            MeasureActiveFlow(rows, profile, size, scene);
        else
            throw new ArgumentException($"Unknown application track {track}.");

        using var process = Process.GetCurrentProcess();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Track = track, Profile = profile, Size = size, Scene = scene, Tests = rows.Count, Cases = rows,
            Runtime = RuntimeInformation.FrameworkDescription, Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            Tiered = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"), Pgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO"),
            PeakWorkingSet = process.PeakWorkingSet64
        }));
    }

    private static void MeasureObjects(List<AppMeasurement> rows, string profile, int size, string scene)
    {
        bool objects = scene == "objects";
        var items = ItemWorkload.Scene(size, scene);
        var authored = (WorkloadItem[])items.Clone();
        long before = GC.GetTotalMemory(true);
        var index = ItemIndex(profile, items);
        BuildIndex(index, size);
        long live = GC.GetTotalMemory(true) - before;
        var memory = new { StructuralBytes = index.BackingBytes(), ManagedLiveBytes = live, ExactPayloadBytes = items.Length * 32L + 24, Items = size };
        var lab = new ItemWorkload(items, index);
        MeasureApp(rows, "H08", "construct-item-index", size, 4, _ =>
        {
            var fresh = ItemIndex(profile, items);
            BuildIndex(fresh, size);
            return (ulong)size;
        }, _ => (ulong)size, memory: memory);

        GridPoint[] centers = [default, new(-8, 0, 0), new(92, 66, 24), new(-180, 80, 0), items[size / 2].Center,
            new(3200, 3200, 3200), new(-2100, 1200, 33), new(200, -200, -97)];
        int queries = size >= 50_000 ? 32 : 64;
        foreach (int width in new[] { 32, 256 })
        {
            RunIds("H02", $"box-{width}", i => lab.Range(WorkloadGeometry.Around(Center(i), width), points: !objects),
                i => Filter(item => objects ? WorkloadGeometry.Intersects(WorkloadGeometry.Around(Center(i), width), item.Bounds)
                    : WorkloadGeometry.Contains(WorkloadGeometry.Around(Center(i), width), item.Center)));
            RunIds("H03", $"radius-{width}", i => lab.Radius(Center(i), width),
                i => Filter(item => WorkloadGeometry.Distance(item.Center, Center(i)) <= (long)width * width));
        }
        foreach (int count in new[] { 1, 8, 16, 32 })
            RunIds("H04", $"nearest-{count}", i => lab.Nearest(Center(i), count), i => Enumerable.Range(0, size)
                .OrderBy(id => WorkloadGeometry.Distance(authored[id].Center, Center(i))).ThenBy(id => id).Take(count).ToArray());

        if (objects)
        {
            int pairSources = Math.Min(size, 1024);
            var exact = new List<long>();
            for (int first = 0; first < pairSources; first++)
            for (int second = first + 1; second < size; second++)
                if (WorkloadGeometry.Intersects(authored[first].Bounds, authored[second].Bounds))
                    exact.Add(((long)first << 32) | (uint)second);
            lab.OverlappingPairs(pairSources);
            Check(lab.Pairs.SequenceEqual(exact), "exact overlapping pairs");
            var collisionWork = new { lab.Work.Regions, lab.Work.PayloadReads, lab.CandidatePairs, Results = exact.Count,
                FalsePositives = lab.CandidatePairs - exact.Count, FalseNegatives = 0, PairSources = pairSources };
            MeasureApp(rows, "H07", "collision-pairs", size, size >= 10_000 ? 2 : 4, _ =>
            {
                lab.OverlappingPairs(pairSources);
                return HashItems(lab.Pairs);
            }, _ => HashItems(exact), collisionWork, memory);

            RunIds("H09", "camera-frustum", i => lab.Frustum(Camera(i)), i => Filter(item => FrustumOracle(Camera(i), item.Bounds)));
            int[] ids = Enumerable.Range(0, Math.Min(size, 16)).ToArray();
            var origin = new GridPoint(-1400, 1400, 800);
            var moved = authored.Select((item, id) => id < ids.Length ? item with { Center = origin with { X = origin.X + 3 * id } } : item).ToArray();
            var inactive = authored.Select((item, id) => id >= ids.Length / 2).ToArray();
            var target = WorkloadGeometry.Around(origin, 256);
            var nearMoved = Enumerable.Range(0, size).Where(id => inactive[id] && WorkloadGeometry.Intersects(moved[id].Bounds, target)).ToArray();
            var nearRestored = Filter(item => WorkloadGeometry.Intersects(item.Bounds, target));
            MeasureApp(rows, "H08", "retire-move-restore", size, 32, i =>
            {
                if ((i & 1) == 0)
                {
                    foreach (int id in ids) index.Remove(id);
                    foreach (int id in ids)
                    {
                        items[id] = moved[id];
                        if (inactive[id]) index.Add(id);
                    }
                }
                else
                {
                    foreach (int id in ids)
                    {
                        if (inactive[id]) index.Remove(id);
                        items[id] = authored[id];
                        index.Add(id);
                    }
                }
                index.Finish();
                lab.Range(target);
                return HashItems(lab.Results);
            }, i => HashItems((i & 1) == 0 ? nearMoved : nearRestored), new { MovedOrRetired = ids.Length, InclusiveQuery = true }, memory);
        }
        else
        {
            GridPoint[] bins = [default, new(-8,0,0), items[size/3].Center, items[size/2].Center];
            RunIds("H14", "partition-members", i => lab.Range(CloudVoxel(bins[i % bins.Length]), points: true),
                i => Filter(item => WorkloadGeometry.Contains(CloudVoxel(bins[i % bins.Length]), item.Center)));
            var reps = Enumerable.Range(0, centers.Length).Select(i => Representatives(
                Filter(item => WorkloadGeometry.Contains(WorkloadGeometry.Around(Center(i), 256), item.Center)), authored)).ToArray();
            MeasureApp(rows, "H14", "voxel-representatives", size, queries, i =>
            {
                lab.Range(WorkloadGeometry.Around(Center(i), 256), points: true);
                return Representatives(lab.Results, items);
            }, i => reps[i % reps.Length],
                memory: memory);
            if (index is AssociationItemIndex)
            {
                var processing = new RepresentativeBins();
                var candidates = new List<int>();
                MeasureApp(rows, "H14", "voxel-representatives-reused", size, queries, i =>
                {
                    var box = WorkloadGeometry.Around(Center(i), 256);
                    candidates.Clear();
                    ItemQueryWork work = default;
                    index.Range(box, candidates, ref work);
                    return processing.Hash(box, candidates, items);
                }, i => reps[i % reps.Length], memory: memory);
            }
        }

        GridPoint Center(int i) => centers[i % centers.Length];
        WorkloadFrustum Camera(int i) => new(Center(i) with { X = Center(i).X - 40 }, 4, 128 + 64 * (i % 4));
        int[] Filter(Func<WorkloadItem, bool> test) => Enumerable.Range(0, size).Where(id => test(authored[id])).ToArray();

        void RunIds(string job, string name, Action<int> query, Func<int, int[]> oracle)
        {
            int[] sample = oracle(0);
            query(0);
            Check(lab.Results.SequenceEqual(sample), $"{job} detailed result set");
            var work = new { lab.Work.Regions, lab.Work.Candidates, lab.Work.PayloadReads, Results = sample.Length, FalseNegatives = 0 };
            var expectations = Enumerable.Range(0, centers.Length).Select(i => HashItems(oracle(i))).ToArray();
            MeasureApp(rows, job, name, size, queries, i => { query(i); return HashItems(lab.Results); }, i => expectations[i % expectations.Length], work, memory);
        }
    }

    private static IWorkloadItemIndex ItemIndex(string profile, WorkloadItem[] items) => profile switch
    {
        "assoc-coord" => new AssociationItemIndex(items, AssociationLayout.Coordinates),
        "assoc-terminal-eager" => new AssociationItemIndex(items, AssociationLayout.Terminals, groupedPresence: false),
        "assoc-fast" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: AssociationQueries.MaskedNearest),
        "assoc-terminal" => new AssociationItemIndex(items, AssociationLayout.Terminals),
        "assoc-terminal-best" => new AssociationItemIndex(items, AssociationLayout.Terminals, new DistanceOptions(DistanceOrder.BestFirst)),
        "assoc-hash" => new AssociationItemIndex(items, AssociationLayout.Hash),
        "assoc-hash64" => new AssociationItemIndex(items, AssociationLayout.Hash, hashShift: 6),
        "loose" => new LooseWorkloadOctree(items), "item-bins" => new PublishedItemBins(items, hashDirectory: false),
        "hashed-bins" => new PublishedItemBins(items, hashDirectory: true),
        "region-present" => new PublishedItemBins(items, false, ItemDiscovery.Present),
        "region-mask" => new PublishedItemBins(items, false, ItemDiscovery.Mask),
        "region-columns" => new PublishedItemBins(items, false, ItemDiscovery.Contained),
        "region-pages" => new PublishedItemBins(items, false, ItemDiscovery.Contained, pageBacking: true),
        "region-hashed" => new PublishedItemBins(items, true, ItemDiscovery.Contained),
        "region-shape" => new PublishedItemBins(items, false, ItemDiscovery.Shape),
        "distance-depth" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.DepthFirst)),
        "distance-near" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.NearFirst)),
        "distance-sorted" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.SortedChildren, ReuseAxes: true, SeedLocal: true)),
        "distance-best" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst)),
        "distance-seed" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, SeedLocal: true)),
        "distance-local-best" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true, SeedBest: true)),
        "distance-axes" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true)),
        "distance-mask" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, CutoffMask: true, SeedLocal: true)),
        "distance-heap" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true), smallK: false),
        "distance-pages" => new PublishedItemBins(items, false, ItemDiscovery.Contained, true, new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true)),
        "distance-binary" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true), binary: true),
        "distance-compressed" => new PublishedItemBins(items, false, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true), compressed: true),
        "distance-hash" => new PublishedItemBins(items, true, ItemDiscovery.Contained, distanceOrder: new(DistanceOrder.BestFirst, ReuseAxes: true, SeedLocal: true)),
        _ => throw new ArgumentException($"Unknown item profile {profile}.")
    };

    private static void BuildIndex(IWorkloadItemIndex index, int count)
    {
        for (int i = 0; i < count; i++) index.Add(i);
        index.Finish();
    }

    private static GridBounds CloudVoxel(GridPoint point) => TreeCoordinates.Box(new(point.X & ~63L, point.Y & ~63L, point.Z & ~63L), 64);

    private sealed class RepresentativeBins
    {
        private readonly Dictionary<GridPoint, (int First, int Count)> _cells = [];
        private readonly List<(int First, int Count)> _ordered = [];

        public ulong Hash(GridBounds box, List<int> candidates, WorkloadItem[] items)
        {
            _cells.Clear();
            _ordered.Clear();
            foreach (int id in candidates)
            {
                var center = items[id].Center;
                if (!WorkloadGeometry.Contains(box, center))
                    continue;
                var key = CloudVoxel(center).Min;
                if (_cells.TryGetValue(key, out var cell))
                    _cells[key] = (Math.Min(id, cell.First), cell.Count + 1);
                else
                    _cells.Add(key, (id, 1));
            }
            _ordered.AddRange(_cells.Values);
            _ordered.Sort(static (a, b) => a.First.CompareTo(b.First));
            ulong hash = 14695981039346656037UL;
            foreach (var cell in _ordered)
                hash = Mix(Mix(hash, (ulong)cell.First), (ulong)cell.Count);
            return hash;
        }
    }

    private static ulong Representatives(IEnumerable<int> ids, WorkloadItem[] items)
    {
        var bins = new Dictionary<GridPoint, (int First, int Count)>();
        foreach (int id in ids)
        {
            var key = CloudVoxel(items[id].Center).Min;
            if (bins.TryGetValue(key, out var bin)) bins[key] = (bin.First, bin.Count + 1);
            else bins.Add(key, (id, 1));
        }
        ulong hash = 14695981039346656037UL;
        foreach (var entry in bins.OrderBy(p => p.Value.First))
            hash = Mix(Mix(hash, (ulong)entry.Value.First), (ulong)entry.Value.Count);
        return hash;
    }

    // Intersect the six independent half-space constraints with the object's permitted X interval.
    private static bool FrustumOracle(WorkloadFrustum camera, GridBounds objectBox)
    {
        var (lo, hi) = objectBox;
        long requiredX = Math.Max(camera.Near, Math.Max(lo.X - camera.Eye.X,
            Math.Max(Math.Max(lo.Y - camera.Eye.Y, camera.Eye.Y - (hi.Y - 1)), Math.Max(lo.Z - camera.Eye.Z, camera.Eye.Z - (hi.Z - 1)))));
        return requiredX + camera.Eye.X < hi.X && requiredX <= camera.Far;
    }

    private static ulong HashItems(IEnumerable<int> ids)
    {
        ulong hash = 14695981039346656037UL;
        foreach (int id in ids) hash = Mix(hash, (ulong)id);
        return hash;
    }

    private static ulong HashItems(IEnumerable<long> ids)
    {
        ulong hash = 14695981039346656037UL;
        foreach (long id in ids) hash = Mix(hash, (ulong)id);
        return hash;
    }

    private static void MeasureApp(List<AppMeasurement> rows, string job, string name, int workItems, int operations,
        Func<int, ulong> run, Func<int, ulong> oracle, object? work = null, object? memory = null)
    {
        ulong expected = 14695981039346656037UL;
        for (int i = 0; i < operations; i++) expected = Mix(expected, oracle(i));
        var samples = new double[5];
        var allocations = new double[samples.Length];
        var cpu = new double[samples.Length];
        using var process = Process.GetCurrentProcess();
        for (int sample = -2; sample < samples.Length; sample++)
        {
            var cpuStart = process.TotalProcessorTime;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < operations; i++) hash = Mix(hash, run(i));
            long elapsed = Stopwatch.GetTimestamp() - start;
            long delta = GC.GetAllocatedBytesForCurrentThread() - allocated;
            Check(hash == expected, $"H checksum {job}/{name} expected {Hex(expected)} got {Hex(hash)}");
            if (sample < 0) continue;
            samples[sample] = ToNs(elapsed) / operations;
            allocations[sample] = (double)delta / operations;
            cpu[sample] = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        }

        // Isolated individual samples do not enter the batch throughput timings.
        var latency = new double[operations * 2];
        for (int i = 0; i < latency.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            ulong actual = run(i % operations);
            latency[i] = ToNs(Stopwatch.GetTimestamp() - start);
            Check(actual == oracle(i % operations), $"H individual check {job}/{name}/{i}");
        }
        Array.Sort(latency);
        rows.Add(new(job, name, workItems, operations, Hex(expected), samples, allocations, latency[(int)Math.Ceiling(latency.Length * .95) - 1],
            latency[(int)Math.Ceiling(latency.Length * .99) - 1], 1e9 / samples.Order().ElementAt(2), cpu, work, memory));
    }
}
