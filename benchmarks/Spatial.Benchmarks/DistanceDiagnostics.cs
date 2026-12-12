using System.Runtime.CompilerServices;
using System.Diagnostics;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static GridPoint[] DistanceCenters(WorkloadItem[] items) => [default, new(-8, 0, 0), new(92, 66, 24), new(-180, 80, 0),
        items[items.Length / 2].Center, new(3200, 3200, 3200), new(-2100, 1200, 33), new(200, -200, -97)];

    public static void RunDistanceDiagnostics(string profile, int size, string scene)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 100000);
        var items = AssociationItems(size, scene);
        var index = ItemIndex(profile, items);
        BuildIndex(index, items.Length);
        var centers = DistanceCenters(items);
        var output = new List<int>(32);
        var rows = new List<object>();
        var firstWork = new ItemQueryWork();
        long firstAlloc = GC.GetAllocatedBytesForCurrentThread();
        long first = Stopwatch.GetTimestamp();
        index.Nearest(centers[0], 8, output, ref firstWork);
        double firstNs = ToNs(Stopwatch.GetTimestamp() - first);
        firstAlloc = GC.GetAllocatedBytesForCurrentThread() - firstAlloc;
        int[] counts = scene == "coincident" ? [1, 8, 16, 32, 128, size + 1] : [1, 8, 16, 32];
        foreach (int k in counts)
        foreach (var (center, indexOfCenter) in centers.Select((p, i) => (p, i)))
        {
            output.Clear();
            var work = new ItemQueryWork();
            index.Nearest(center, k, output, ref work);
            int[] expected = Enumerable.Range(0, size).OrderBy(id => WorkloadGeometry.Distance(center, items[id].Center))
                .ThenBy(id => id).Take(k).ToArray();
            Check(output.SequenceEqual(expected), "nearest diagnostic canonical");
            if (index is AssociationItemIndex compact)
            {
                rows.Add(new
                {
                    K = k, Center = indexOfCenter, Checksum = Hex(HashItems(output)), work.Regions, Payloads = work.PayloadReads,
                    work.Candidates, HeldFrontier = compact.FrontierCapacity, HeldResults = compact.ResultCapacity
                });
                continue;
            }
            output.Clear();

            if (index is PublishedItemBins bins && bins.DefaultDistanceOrder is { } order)
            {
                var trace = new OrderedItemTrace();
                var result = bins.NearestOrdered(center, k, output, ref work, order, trace);
                Check(result.IsExact && output.SequenceEqual(expected), "nearest diagnostic retained");
                var t = trace.Traversal;
                rows.Add(new
                {
                    K = k, Center = indexOfCenter, Checksum = Hex(HashItems(output)), Ranges = 0, Roots = t.RootProbes + t.ResidentRoots,
                    t.RootProbes, t.ResidentRoots, t.RootsEntered, t.Branches, t.Terminals, t.Paths, t.ChildBounds, t.TerminalBounds,
                    t.Rejected, t.AxisGroups, t.MaskedChildren, t.Seeds, t.BoundsBeforeCutoff, t.Pushes, t.Pops, t.PeakFrontier,
                    trace.Associations, Payloads = trace.ExactDistances, Unique = trace.Unique.Count, Repeated = trace.ExactDistances - trace.Unique.Count,
                    trace.Inserts, trace.Replacements, HeldFrontier = bins.FrontierCapacity, HeldResults = bins.ResultCapacity,
                    DiscoveryNs = ToNs(trace.TraversalTicks), SidecarNs = ToNs(trace.SidecarTicks), RankNs = ToNs(trace.RankTicks), OutputNs = ToNs(trace.OutputTicks)
                });
            }
            else
            {
                var trace = new NearestBaseline();
                if (index is LooseWorkloadOctree loose)
                    loose.TraceNearest(center, k, output, trace);
                else
                    ((PublishedItemBins)index).TraceNearest(center, k, output, trace);
                Check(output.SequenceEqual(expected), "nearest diagnostic baseline");
                rows.Add(new
                {
                    K = k, Center = indexOfCenter, Checksum = Hex(HashItems(output)), trace.Ranges, trace.Roots, trace.Branches, trace.Terminals,
                    trace.Associations, trace.Payloads, Unique = trace.Unique.Count, trace.Repeated, trace.ChildBounds, trace.Pushes, trace.Pops,
                    trace.PeakFrontier, trace.Inserts, trace.Replacements, trace.DiscoveryNs, trace.RankNs, trace.OutputNs
                });
            }
        }
        var warmed = new List<object>();
        foreach (int k in counts)
        {
            for (int i = 0; i < centers.Length; i++) Nearest(i, k);
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            for (int i = 0; i < 128; i++) Nearest(i, k);
            long elapsed = Stopwatch.GetTimestamp() - start;
            long net = GC.GetAllocatedBytesForCurrentThread() - allocated;
            warmed.Add(new { K = k, Ns = ToNs(elapsed) / 128, AllocatedBytes = net / 128d });
        }
        Console.WriteLine(JsonSerializer.Serialize(new { Profile = profile, Size = size, Scene = scene, Rows = rows, Warmed = warmed,
            FirstNearestNs = firstNs, FirstNearestAllocatedBytes = firstAlloc,
            CursorBytes = Unsafe.SizeOf<DistanceNode>(), FrontierEntryBytes = DistanceScratch.EntryBytes,
            ResultEntryBytes = OrderedItemScratch.ResultEntryBytes, MetricBytes = Unsafe.SizeOf<LatticeDistance>() }));

        void Nearest(int i, int k)
        {
            output.Clear();
            var work = new ItemQueryWork();
            index.Nearest(centers[i % centers.Length], k, output, ref work);
        }
    }
}
