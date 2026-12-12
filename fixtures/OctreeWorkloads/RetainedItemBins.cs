using System.Diagnostics;
using System.Numerics;

namespace SpatialLab;

internal sealed partial class PublishedItemBins
{
    public bool ShapeAware => discovery == ItemDiscovery.Shape;
    private RegionSelection Selection => discovery switch
    {
        ItemDiscovery.Present => RegionSelection.PresentChildren,
        ItemDiscovery.Mask => RegionSelection.FootprintMask,
        _ => RegionSelection.ContainedSubtrees
    };

    public void Retained<TPredicate>(GridBounds query, List<int> candidates, ref ItemQueryWork work, TPredicate predicate,
        RegionReadTrace? report = null, ItemDiscoveryTrace? phases = null)
        where TPredicate : struct, IRegionPredicate
    {
        if (RegionGeometry.Empty(query))
            return;
        var low = Bin(query.Min);
        var end = Bin(new(query.Max.X - 1, query.Max.Y - 1, query.Max.Z - 1));
        var box = new GridBounds(low, new(end.X + 1, end.Y + 1, end.Z + 1));
        var sink = new BinVisitor(_bins, candidates, phases);
        var result = _tree.Published.ReadRegion(box, ref sink, predicate, Selection, trace: report);
        if (!result.IsExact)
            throw new InvalidOperationException("The bin index must provide complete and available occupancy.");
        work.Candidates += sink.Ids;
        // In the timed path this is the number of materialized bins. Physical work is recorded by the replay.
        work.Regions += report is null ? sink.Bins : report.RootsEntered + report.Branches + report.Terminals + report.Paths;
    }

    private struct BinVisitor(Dictionary<GridPoint, List<int>> bins, List<int> output, ItemDiscoveryTrace? phases) : IRegionVisitor
    {
        public long Ids { get; private set; }
        public long Bins { get; private set; }

        public RegionStop Solid(GridBounds bounds, PointOccupancy state)
        {
            if (state != PointOccupancy.Occupied)
                return RegionStop.Complete;
            for (long z = bounds.Min.Z; z < bounds.Max.Z; z++)
            for (long y = bounds.Min.Y; y < bounds.Max.Y; y++)
            for (long x = bounds.Min.X; x < bounds.Max.X; x++)
                Add(new(x, y, z));
            return RegionStop.Complete;
        }

        public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
        {
            while (occupied != 0)
            {
                Add(TreeCoordinates.ChildMin(min, BitOperations.TrailingZeroCount(occupied), 0));
                occupied &= occupied - 1;
            }
            return RegionStop.Complete;
        }

        private void Add(GridPoint bin)
        {
            if (phases is null)
            {
                var ids = bins[bin];
                output.AddRange(ids);
                Ids += ids.Count;
            }
            else
            {
                long before = Stopwatch.GetTimestamp();
                var ids = bins[bin];
                long found = Stopwatch.GetTimestamp();
                output.AddRange(ids);
                phases.SidecarTicks += found - before;
                phases.MaterializeTicks += Stopwatch.GetTimestamp() - found;
                phases.SidecarLookups++;
                phases.Ids += ids.Count;
                Ids += ids.Count;
            }
            Bins++;
        }
    }

    internal static GridBounds TickBounds(GridBounds box) =>
        new(TreeCoordinates.RootMin(box.Min, 3), TreeCoordinates.RootMin(box.Max, 3));
}

// The authored object fixture bounds all tick coordinates, so squared distances fit in Int64.
internal readonly struct BinSphere(GridPoint center, int radius) : IRegionPredicate
{
    public RegionRelation Relate(GridBounds region)
    {
        var box = PublishedItemBins.TickBounds(region);
        long radiusSquared = (long)radius * radius;
        if (WorkloadGeometry.Distance(box, center) > radiusSquared)
            return RegionRelation.Outside;
        var farthest = new GridPoint(Far(box.Min.X, box.Max.X, center.X), Far(box.Min.Y, box.Max.Y, center.Y), Far(box.Min.Z, box.Max.Z, center.Z));
        return WorkloadGeometry.Distance(farthest, center) <= radiusSquared ? RegionRelation.Contained : RegionRelation.Partial;
    }

    private static long Far(long min, long max, long center) => center - min > max - 1 - center ? min : max - 1;
}

internal readonly struct BinFrustum(WorkloadFrustum frustum) : IRegionPredicate
{
    public RegionRelation Relate(GridBounds region)
    {
        // Center ownership is conservative for the entire maximum authored object extent.
        var bounds = WorkloadGeometry.Expand(PublishedItemBins.TickBounds(region), ItemWorkload.LargestHalf);
        if (!frustum.Intersects(bounds))
            return RegionRelation.Outside;
        long near = bounds.Min.X - frustum.Eye.X;
        return near >= frustum.Near && bounds.Max.X - 1 - frustum.Eye.X <= frustum.Far
            && bounds.Min.Y >= frustum.Eye.Y - near && bounds.Max.Y - 1 <= frustum.Eye.Y + near
            && bounds.Min.Z >= frustum.Eye.Z - near && bounds.Max.Z - 1 <= frustum.Eye.Z + near
            ? RegionRelation.Contained : RegionRelation.Partial;
    }
}
