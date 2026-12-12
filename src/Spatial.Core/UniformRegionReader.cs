using System.Numerics;

namespace SpatialLab;

internal sealed partial class UniformSnapshot
{
    public RegionReadResult ReadRegion<TVisitor, TPredicate>(GridBounds bounds, ref TVisitor visitor, TPredicate predicate,
        RegionSelection selection = RegionSelection.ContainedSubtrees, RegionRoots roots = RegionRoots.Adaptive,
        int maxWork = int.MaxValue, RegionReadTrace? trace = null)
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        RegionGeometry.Validate(bounds);
        ArgumentOutOfRangeException.ThrowIfNegative(maxWork);
        var clip = RegionGeometry.Clip(bounds, Bounds);
        if (RegionGeometry.Empty(clip))
            return default;
        var run = new RegionTraversal<TVisitor, TPredicate>(clip, visitor, predicate, selection, maxWork, trace);
        int shift = Lattice.MaxDepth;
        bool scan = RegionGeometry.ScanResidents(clip, shift, RootCount, roots);
        if (trace is not null)
            trace.ScannedResidents = scan;
        if (Backing == UniformBacking.Slots)
            ReadRoots<SlotUniformCursor, TVisitor, TPredicate>(clip, shift, scan, ref run);
        else
            ReadRoots<CompactUniformCursor, TVisitor, TPredicate>(clip, shift, scan, ref run);
        visitor = run.Visitor;
        return run.Result;
    }

    private void ReadRoots<TCursor, TVisitor, TPredicate>(GridBounds clip, int shift, bool scan,
        ref RegionTraversal<TVisitor, TPredicate> run)
        where TCursor : struct, IUniformCursor<TCursor>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        if (scan)
        {
            foreach (var (key, value) in _roots)
            {
                if (!run.Advance())
                    break;
                if (run.Trace is { } trace)
                    trace.ResidentRoots++;
                ReadRoot<TCursor, TVisitor, TPredicate>(key, value, shift, ref run);
                if (!run.Active)
                    break;
            }
            return;
        }
        var first = TreeCoordinates.RootOf(clip.Min, shift);
        var last = RegionGeometry.RootEnd(clip, shift);
        for (long z = first.Z; z <= last.Z; z++)
        for (long y = first.Y; y <= last.Y; y++)
        for (long x = first.X; x <= last.X; x++)
        {
            if (!run.Advance())
                return;
            if (run.Trace is { } trace)
                trace.DirectoryProbes++;
            GridPoint key = new(x, y, z);
            if (_roots.TryGetValue(key, out var value))
                ReadRoot<TCursor, TVisitor, TPredicate>(key, value, shift, ref run);
            if (!run.Active)
                return;
        }
    }

    private static void ReadRoot<TCursor, TVisitor, TPredicate>(GridPoint key, Coverage value, int shift,
        ref RegionTraversal<TVisitor, TPredicate> run)
        where TCursor : struct, IUniformCursor<TCursor>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        var min = TreeCoordinates.RootMin(key, shift);
        var relation = run.Relate(TreeCoordinates.Box(min, 1L << shift), false);
        if (relation == RegionRelation.Outside)
            return;
        if (run.Trace is { } trace)
            trace.RootsEntered++;
        ReadNode<TCursor, TVisitor, TPredicate>(value, min, shift, relation == RegionRelation.Contained, ref run);
    }

    private static void ReadNode<TCursor, TVisitor, TPredicate>(Coverage value, GridPoint min, int shift, bool contained,
        ref RegionTraversal<TVisitor, TPredicate> run)
        where TCursor : struct, IUniformCursor<TCursor>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        switch (value.Kind)
        {
            case CoverageKind.Empty: return;
            case CoverageKind.Full: run.Solid(min, shift, PointOccupancy.Occupied, contained); return;
            case CoverageKind.Unavailable: run.Solid(min, shift, PointOccupancy.Nonresident, contained); return;
        }
        if (shift == 2)
        {
            if (run.Trace is { } trace)
                trace.Terminals++;
            var words = TCursor.ReadTerminal(value);
            run.Bits(min, words.Occupied, words.Unavailable, contained);
            return;
        }
        if (run.Trace is { } report)
            report.Branches++;
        var branch = TCursor.Open(value.Data!);
        ulong children = run.Select(min, 1, shift - 1, branch.Covered, contained);
        while (children != 0 && run.Active)
        {
            int key = BitOperations.TrailingZeroCount(children);
            children &= children - 1;
            var child = TreeCoordinates.ChildMin(min, key, shift - 1);
            var relation = run.ChildRelation(child, shift - 1, contained);
            if (relation == RegionRelation.Outside)
                continue;
            if (!run.Advance())
                return;
            if (run.Trace is { } trace)
                trace.SelectedChildren++;
            ReadNode<TCursor, TVisitor, TPredicate>(branch.Child(key), child, shift - 1, relation == RegionRelation.Contained, ref run);
        }
    }
}
