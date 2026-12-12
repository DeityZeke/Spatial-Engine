using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class Campaign
{
    public static void RunRegionDiagnostics(string profile, int size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 100);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 10000);
        var items = ItemWorkload.Scene(size, "objects");
        var index = (PublishedItemBins)ItemIndex(profile, items);
        BuildIndex(index, size);
        bool original = profile is "item-bins" or "hashed-bins";
        var reference = new ItemWorkload(items, index);
        int sources = Math.Min(size, 1024);
        reference.OverlappingPairs(sources);
        var proofs = reference.Pairs.ToArray();
        var centers = new GridPoint[] { default, new(-8, 0, 0), new(92, 66, 24), new(-180, 80, 0), items[size / 2].Center,
            new(3200, 3200, 3200), new(-2100, 1200, 33), new(200, -200, -97) };
        var reports = new List<object>();
        foreach (string job in new[] { "H02", "H03", "H07", "H09", "H14", "H04" })
        {
            var counts = Replay(job, true);
            var elapsed = Enumerable.Range(0, 3).Select(_ => Replay(job, false)).ToArray();
            reports.Add(new
            {
                Job = job, counts.Output, counts.Eligible, counts.Work, counts.Regions, counts.Trace,
                DiscoveryNs = Median(elapsed.Select(s => s.Discovery)),
                KernelNs = Median(elapsed.Select(s => s.Trace.KernelNs)),
                SidecarNs = Median(elapsed.Select(s => s.Trace.SidecarNs)),
                CandidateOutputNs = Median(elapsed.Select(s => s.Trace.MaterializeNs)),
                FilterNs = Median(elapsed.Select(s => s.Filter)),
                SortNs = Median(elapsed.Select(s => s.Sort))
            });
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Profile = profile, Size = size, Reports = reports,
            Sizes = new { Column = Unsafe.SizeOf<ParentFieldCursor>(), Page = Unsafe.SizeOf<PageCursor>(),
                Count = Unsafe.SizeOf<RegionCount>(), Cells = Unsafe.SizeOf<RegionCells>(),
                State = Unsafe.SizeOf<RegionTraversal<RegionCount, RegionBox>>(), Box = Unsafe.SizeOf<GridBounds>() }
        }, new JsonSerializerOptions { IncludeFields = true }));

        (long Output, long Eligible, int Work, double Discovery, double Filter, double Sort, ItemDiscoveryTrace Trace, RegionReadTrace Regions)
            Replay(string job, bool physical)
        {
            var trace = new ItemDiscoveryTrace { Physical = physical && original ? new() : null };
            var regions = new RegionReadTrace();
            var ids = new List<int>();
            var exact = new List<int>();
            var overlaps = new List<long>();
            var rank = new WorkloadNearest();
            int queries = 0;
            long candidates = 0, eligible = 0, output = 0, discovered = 0, filtered = 0, sorted = 0;
            if (job == "H07")
            {
                for (int id = 0; id < sources; id++)
                {
                    var bounds = items[id].Bounds;
                    Find(WorkloadGeometry.Expand(bounds, ItemWorkload.LargestHalf), default(RegionBox));
                    long start = Stopwatch.GetTimestamp();
                    foreach (int other in ids)
                    {
                        if (other <= id)
                            continue;
                        eligible++;
                        if (WorkloadGeometry.Intersects(bounds, items[other].Bounds))
                            overlaps.Add(((long)id << 32) | (uint)other);
                    }
                    filtered += Stopwatch.GetTimestamp() - start;
                }
                long sort = Stopwatch.GetTimestamp();
                overlaps.Sort();
                sorted += Stopwatch.GetTimestamp() - sort;
                Check(overlaps.SequenceEqual(proofs) && eligible == reference.CandidatePairs, "collision phase parity");
                output = overlaps.Count;
            }
            else
            {
                foreach (var center in centers)
                {
                    exact.Clear();
                    var box = WorkloadGeometry.Around(center, 32);
                    var eye = center with { X = center.X - 40 };
                    var camera = new WorkloadFrustum(eye, 4, 256);
                    switch (job)
                    {
                        case "H02":
                            Find(WorkloadGeometry.Expand(box, ItemWorkload.LargestHalf), default(RegionBox));
                            Filter(id => WorkloadGeometry.Intersects(box, items[id].Bounds));
                            reference.Range(box);
                            break;
                        case "H03":
                            if (index.ShapeAware) Find(box, new BinSphere(center, 32)); else Find(box, default(RegionBox));
                            Filter(id => WorkloadGeometry.Distance(center, items[id].Center) <= 1024);
                            reference.Radius(center, 32);
                            break;
                        case "H09":
                            var envelope = WorkloadGeometry.Expand(camera.Envelope, ItemWorkload.LargestHalf);
                            if (index.ShapeAware) Find(envelope, new BinFrustum(camera)); else Find(envelope, default(RegionBox));
                            Filter(id => camera.Intersects(items[id].Bounds));
                            reference.Frustum(camera);
                            break;
                        case "H14":
                            var tile = CloudVoxel(center);
                            Find(tile, default(RegionBox));
                            Filter(id => WorkloadGeometry.Contains(tile, items[id].Center));
                            reference.Range(tile, points: true);
                            break;
                        default:
                            for (int radius = 8; radius <= 16384; radius *= 2)
                            {
                                Find(WorkloadGeometry.Around(center, radius), default(RegionBox));
                                long start = Stopwatch.GetTimestamp();
                                rank.Clear();
                                var work = new ItemQueryWork();
                                foreach (int id in ids)
                                    rank.Offer(id, WorkloadGeometry.Distance(center, items[id].Center), 8, ref work);
                                filtered += Stopwatch.GetTimestamp() - start;
                                if (rank.Cutoff(8) > (long)radius * radius && radius < 16384)
                                    continue;
                                start = Stopwatch.GetTimestamp();
                                rank.Ordered(exact);
                                sorted += Stopwatch.GetTimestamp() - start;
                                break;
                            }
                            reference.Nearest(center, 8);
                            break;
                    }
                    Check(exact.SequenceEqual(reference.Results), "regional phase result parity");
                    output += exact.Count;
                }
                eligible = candidates;
            }
            return (output, eligible, queries, ToNs(discovered), ToNs(filtered), ToNs(sorted), trace, regions);

            void Find<TShape>(GridBounds bounds, TShape shape) where TShape : struct, IRegionPredicate
            {
                ids.Clear();
                queries++;
                long start = Stopwatch.GetTimestamp();
                if (original)
                    index.TraceOriginal(bounds, ids, trace);
                else
                {
                    var work = new ItemQueryWork();
                    index.Retained(bounds, ids, ref work, shape, regions, trace);
                }
                discovered += Stopwatch.GetTimestamp() - start;
                candidates += ids.Count;
            }

            void Filter(Func<int, bool> test)
            {
                long start = Stopwatch.GetTimestamp();
                foreach (int id in ids)
                    if (test(id))
                        exact.Add(id);
                long sort = Stopwatch.GetTimestamp();
                exact.Sort();
                filtered += sort - start;
                sorted += Stopwatch.GetTimestamp() - sort;
            }
        }

        static double Median(IEnumerable<double> values) => values.Order().ElementAt(1);
    }
}
