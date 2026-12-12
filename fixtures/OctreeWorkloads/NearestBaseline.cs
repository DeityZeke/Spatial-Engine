using System.Diagnostics;

namespace SpatialLab;

internal sealed class NearestBaseline
{
    public readonly HashSet<int> Unique = [];
    public long Ranges, Roots, Branches, Terminals, ChildBounds, Associations, Payloads, Pushes, Pops, Inserts, Replacements;
    public long DiscoveryTicks, RankTicks, OutputTicks;
    public int PeakFrontier;
    public long Repeated => Payloads - Unique.Count;
    public double DiscoveryNs => Stopwatch.GetElapsedTime(0, DiscoveryTicks).TotalNanoseconds;
    public double RankNs => Stopwatch.GetElapsedTime(0, RankTicks).TotalNanoseconds;
    public double OutputNs => Stopwatch.GetElapsedTime(0, OutputTicks).TotalNanoseconds;
}

internal sealed partial class PublishedItemBins
{
    public void TraceNearest(GridPoint center, int count, List<int> output, NearestBaseline trace)
    {
        for (int radius = Size; radius <= 16384; radius *= 2)
        {
            _selection.Clear();
            _nearest.Clear();
            var work = new ItemQueryWork();
            var spatial = new RegionReadTrace();
            var phases = new ItemDiscoveryTrace();
            long start = Stopwatch.GetTimestamp();
            Retained(WorkloadGeometry.Around(center, radius), _selection, ref work, default(RegionBox), spatial, phases);
            long found = Stopwatch.GetTimestamp();
            trace.DiscoveryTicks += found - start;
            foreach (int id in _selection)
            {
                _nearest.TraceOffer(id, WorkloadGeometry.Distance(items[id].Center, center), count, ref work, trace);
                trace.Unique.Add(id);
            }
            long ranked = Stopwatch.GetTimestamp();
            trace.RankTicks += ranked - found;
            trace.Ranges++;
            trace.Roots += spatial.DirectoryProbes + spatial.ResidentRoots;
            trace.Branches += spatial.Branches;
            trace.Terminals += spatial.Terminals;
            trace.Associations += phases.SidecarLookups;
            trace.Payloads += _selection.Count;
            if (_nearest.Cutoff(count) <= (long)radius * radius || radius == 16384)
            {
                _nearest.Ordered(output);
                trace.OutputTicks += Stopwatch.GetTimestamp() - ranked;
                return;
            }
        }
    }
}

internal sealed partial class LooseWorkloadOctree
{
    public void TraceNearest(GridPoint center, int count, List<int> output, NearestBaseline trace)
    {
        _frontier.Clear();
        _nearest.Clear();
        var work = new ItemQueryWork();
        Enqueue(_root);
        trace.Roots++;
        while (_frontier.TryDequeue(out var node, out long lowerBound))
        {
            trace.Pops++;
            if (lowerBound > _nearest.Cutoff(count))
                break;
            trace.Branches++;
            foreach (int id in node.Ids)
            {
                long start = Stopwatch.GetTimestamp();
                _nearest.TraceOffer(id, WorkloadGeometry.Distance(items[id].Center, center), count, ref work, trace);
                trace.RankTicks += Stopwatch.GetTimestamp() - start;
                trace.Unique.Add(id);
                trace.Payloads++;
            }
            if (node.Children is { } children)
                foreach (var child in children)
                    if (child is not null)
                        Enqueue(child);
        }
        long final = Stopwatch.GetTimestamp();
        _nearest.Ordered(output);
        trace.OutputTicks += Stopwatch.GetTimestamp() - final;
        _frontier.Clear();

        void Enqueue(Node child)
        {
            long start = Stopwatch.GetTimestamp();
            _frontier.Enqueue(child, WorkloadGeometry.Distance(child.LooseBounds, center));
            trace.DiscoveryTicks += Stopwatch.GetTimestamp() - start;
            trace.Pushes++;
            trace.ChildBounds++;
            trace.PeakFrontier = Math.Max(trace.PeakFrontier, _frontier.Count);
        }
    }
}
