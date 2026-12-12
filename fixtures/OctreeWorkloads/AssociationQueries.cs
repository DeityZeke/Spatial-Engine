using System.Numerics;

namespace SpatialLab;

internal interface IAssociationSource
{
    AssociationMembers At(GridPoint bin);
    WorkloadItem Item(int id);
}

internal static class AssociationQueries
{
    public const int Shift = 3;
    public static readonly DistanceOptions MaskedNearest = new(DistanceOrder.BestFirst, ReuseAxes: true, CutoffMask: true, SeedLocal: true);

    public static GridPoint Bin(GridPoint ticks, int shift = Shift) => TreeCoordinates.RootOf(ticks, shift);

    public static GridBounds Bins(GridBounds ticks, int shift = Shift)
    {
        var end = Bin(new(ticks.Max.X - 1, ticks.Max.Y - 1, ticks.Max.Z - 1), shift);
        return new(Bin(ticks.Min, shift), new(end.X + 1, end.Y + 1, end.Z + 1));
    }

    public static HierarchicalBrickGrid CreatePresence() =>
        new(new(10, 10, 10, 10), TreeLayout.Wide64, pages: TreePageMode.ParentPackedPoints);

    public static void Range<TSource, TPredicate>(TreeSnapshot view, GridBounds ticks, TSource source, List<int> output,
        ref ItemQueryWork work, TPredicate predicate)
        where TSource : struct, IAssociationSource where TPredicate : struct, IRegionPredicate
    {
        if (RegionGeometry.Empty(ticks))
            return;
        var sink = new RegionSink<TSource>(source, output);
        if (!view.ReadRegion(Bins(ticks), ref sink, predicate, RegionSelection.ContainedSubtrees).IsExact)
            throw new InvalidOperationException("Object membership is incomplete.");
        work.Regions += sink.Bins;
        work.Candidates += sink.Ids;
    }

    public static void Nearest<TSource>(TreeSnapshot view, GridPoint center, int count, TSource source,
        OrderedItemScratch scratch, DistanceOptions options, List<int> output, ref ItemQueryWork work)
        where TSource : struct, IAssociationSource
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        if (count == 0)
            return;
        scratch.Reset(count, inline: true);
        var sink = new NearestSink<TSource>(source, new(center, Shift, view.Bounds), scratch);
        if (!view.ReadNearest(center, Shift, ref sink, scratch.Regions, options).IsExact)
            throw new InvalidOperationException("Object membership is incomplete.");
        scratch.Write(output);
        work.Regions += sink.Bins;
        work.Candidates += sink.Ids;
        work.PayloadReads += sink.Ids;
    }

    private struct RegionSink<TSource>(TSource source, List<int> output) : IRegionVisitor where TSource : struct, IAssociationSource
    {
        public long Bins, Ids;

        public RegionStop Solid(GridBounds bounds, PointOccupancy state)
        {
            if (state == PointOccupancy.Occupied)
                for (long z = bounds.Min.Z; z < bounds.Max.Z; z++)
                for (long y = bounds.Min.Y; y < bounds.Max.Y; y++)
                for (long x = bounds.Min.X; x < bounds.Max.X; x++)
                    Append(new(x, y, z));
            return RegionStop.Complete;
        }

        public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
        {
            for (; occupied != 0; occupied &= occupied - 1)
                Append(TreeCoordinates.ChildMin(min, BitOperations.TrailingZeroCount(occupied), 0));
            return RegionStop.Complete;
        }

        private void Append(GridPoint bin)
        {
            var ids = source.At(bin);
            ids.CopyTo(output);
            Bins++;
            Ids += ids.Count;
        }
    }

    private struct NearestSink<TSource>(TSource source, LatticeDistance metric, OrderedItemScratch scratch) : IDistanceSink
        where TSource : struct, IAssociationSource
    {
        public readonly UInt128 Cutoff => scratch.Cutoff;
        public long Bins, Ids;

        public bool Offer(GridPoint bin, UInt128 lowerBound)
        {
            var ids = source.At(bin);
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                var distance = metric.Point(source.Item(id).Center);
                if (distance <= Cutoff)
                    scratch.Offer(new(distance, id), null);
            }
            Bins++;
            Ids += ids.Count;
            return true;
        }
    }
}
