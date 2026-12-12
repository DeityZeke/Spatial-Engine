using System.Diagnostics;

namespace SpatialLab;

internal sealed class ItemDiscoveryTrace
{
    public long NominalRoots { get; set; }
    public long GeometryTests { get; set; }
    public long Outside { get; set; }
    public long Classifications { get; set; }
    public long PointLookups { get; set; }
    public long EmptyClassifications { get; set; }
    public long SidecarLookups { get; set; }
    public long Ids { get; set; }
    public long KernelTicks { get; set; }
    public long SidecarTicks { get; set; }
    public long MaterializeTicks { get; set; }
    public RegionBaselineTrace? Physical { get; init; }
    public double KernelNs => Stopwatch.GetElapsedTime(0, KernelTicks).TotalNanoseconds;
    public double SidecarNs => Stopwatch.GetElapsedTime(0, SidecarTicks).TotalNanoseconds;
    public double MaterializeNs => Stopwatch.GetElapsedTime(0, MaterializeTicks).TotalNanoseconds;
}

internal sealed partial class PublishedItemBins
{
    // This replay measures individual phases outside the canonical timing.
    public void TraceOriginal(GridBounds query, List<int> output, ItemDiscoveryTrace trace)
    {
        var min = Bin(query.Min);
        var end = Bin(new(query.Max.X - 1, query.Max.Y - 1, query.Max.Z - 1));
        var box = new GridBounds(min, new(end.X + 1, end.Y + 1, end.Z + 1));
        var view = _tree.Published;
        var start = TreeCoordinates.RootOf(min, Depth);
        var stop = TreeCoordinates.RootOf(end, Depth);
        for (long z = start.Z; z <= stop.Z; z++)
        for (long y = start.Y; y <= stop.Y; y++)
        for (long x = start.X; x <= stop.X; x++)
        {
            trace.NominalRoots++;
            Visit(TreeCoordinates.RootMin(new(x, y, z), Depth), Depth);
        }

        void Visit(GridPoint point, int shift)
        {
            trace.GeometryTests++;
            if (!WorkloadGeometry.Intersects(box, TreeCoordinates.Box(point, 1L << shift)))
            {
                trace.Outside++;
                return;
            }
            if (shift == 0)
            {
                trace.PointLookups++;
                if (trace.Physical is { } physical)
                    view.TraceBinEvidence(point, shift, physical);
                long t0 = Stopwatch.GetTimestamp();
                var occupied = view.GetCell(point) == PointOccupancy.Occupied;
                long t1 = Stopwatch.GetTimestamp();
                trace.KernelTicks += t1 - t0;
                if (!occupied)
                    return;
                var ids = _bins[point];
                long t2 = Stopwatch.GetTimestamp();
                output.AddRange(ids);
                trace.SidecarTicks += t2 - t1;
                trace.MaterializeTicks += Stopwatch.GetTimestamp() - t2;
                trace.SidecarLookups++;
                trace.Ids += ids.Count;
                return;
            }
            trace.Classifications++;
            if (trace.Physical is { } backing)
                view.TraceBinEvidence(point, shift, backing);
            long begin = Stopwatch.GetTimestamp();
            var classification = view.Classify(view.Lattice.ResolveFinest(point, Depth - shift));
            trace.KernelTicks += Stopwatch.GetTimestamp() - begin;
            if (classification.Occupancy == RegionOccupancy.Empty)
            {
                trace.EmptyClassifications++;
                return;
            }
            for (int i = 0; i < 8; i++)
                Visit(TreeCoordinates.ChildMin(point, i, shift - 1), shift - 1);
        }
    }
}
