using System.Numerics;

namespace SpatialLab;

internal sealed partial class TreeSnapshot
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
        bool scan = RegionGeometry.ScanResidents(clip, shift, Memory.Roots, roots);
        if (trace is not null)
            trace.ScannedResidents = scan;
        if (SiblingRoots is not null || PartitionedSiblings is not null)
            Discover(clip, shift, scan, SiblingRoots, PartitionedSiblings, new SiblingRegionRoots(this), ref run);
        else
            Discover(clip, shift, scan, PackedRoots, PartitionedPacked, new PackedRegionRoots(MaxStep), ref run);
        visitor = run.Visitor;
        return run.Result;
    }

    private static void Discover<TRoot, TCursor, TReader, TVisitor, TPredicate>(GridBounds clip, int shift, bool scan,
        Dictionary<GridPoint, TRoot>? flat, PartitionedRootDirectory<TRoot, TCursor>? partitioned, TReader reader,
        ref RegionTraversal<TVisitor, TPredicate> run)
        where TRoot : class, ITreeRoot<TCursor>
        where TReader : struct, IRegionRootReader<TRoot>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        if (scan)
        {
            if (flat is not null)
            {
                foreach (var (key, root) in flat)
                    if (!VisitResident(key, root, shift, reader, ref run))
                        break;
            }
            else
            {
                foreach (var (key, root) in partitioned!.Entries())
                    if (!VisitResident(key, root, shift, reader, ref run))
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
            if (flat is not null ? flat.TryGetValue(key, out var root) : partitioned!.TryGet(key, out root))
                Enter(key, root, shift, reader, ref run);
            if (!run.Active)
                return;
        }
    }

    private static bool VisitResident<TRoot, TReader, TVisitor, TPredicate>(GridPoint key, TRoot root, int shift,
        TReader reader, ref RegionTraversal<TVisitor, TPredicate> run)
        where TReader : struct, IRegionRootReader<TRoot>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        if (!run.Advance())
            return false;
        if (run.Trace is { } trace)
            trace.ResidentRoots++;
        Enter(key, root, shift, reader, ref run);
        return run.Active;
    }

    private static void Enter<TRoot, TReader, TVisitor, TPredicate>(GridPoint key, TRoot root, int shift,
        TReader reader, ref RegionTraversal<TVisitor, TPredicate> run)
        where TReader : struct, IRegionRootReader<TRoot>
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        var min = TreeCoordinates.RootMin(key, shift);
        var relation = run.Relate(TreeCoordinates.Box(min, 1L << shift), false);
        if (relation == RegionRelation.Outside)
            return;
        if (run.Trace is { } trace)
            trace.RootsEntered++;
        reader.Read(root, min, shift, relation == RegionRelation.Contained, ref run);
    }

    private interface IRegionRootReader<TRoot>
    {
        void Read<TVisitor, TPredicate>(TRoot root, GridPoint min, int shift, bool contained,
            ref RegionTraversal<TVisitor, TPredicate> run)
            where TVisitor : IRegionVisitor, allows ref struct
            where TPredicate : struct, IRegionPredicate;
    }

    private readonly struct PackedRegionRoots(int maxStep) : IRegionRootReader<PackedTreeRoot>
    {
        public void Read<TVisitor, TPredicate>(PackedTreeRoot root, GridPoint min, int shift, bool contained,
            ref RegionTraversal<TVisitor, TPredicate> run)
            where TVisitor : IRegionVisitor, allows ref struct
            where TPredicate : struct, IRegionPredicate =>
            Visit<PackedCursor, TreeNode, TVisitor, TPredicate>(root.Cursor, 0, min, shift, maxStep, root.Full, contained, ref run);
    }

    private readonly struct SiblingRegionRoots(TreeSnapshot snapshot) : IRegionRootReader<SiblingTreeRoot>
    {
        public void Read<TVisitor, TPredicate>(SiblingTreeRoot root, GridPoint min, int shift, bool contained,
            ref RegionTraversal<TVisitor, TPredicate> run)
            where TVisitor : IRegionVisitor, allows ref struct
            where TPredicate : struct, IRegionPredicate
        {
            if (snapshot.Compress)
                Visit<PathCursor, SiblingNode, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            else if (snapshot.Pages == TreePageMode.None)
                Visit<SiblingCursor, SiblingNode, TVisitor, TPredicate>(root.Cursor, 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            else if (snapshot.Pages == TreePageMode.UpperCompressedPages && root.HasCompressedPaths)
            {
                if (snapshot.Awareness == CompressionAwareness.Handoff)
                    Visit<TrackedPageCursor<PageHandoff>, SiblingNode, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
                else
                    Visit<UpperPageCursor, SiblingNode, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            }
            else if (ParentColumnWriter.UsesPaths(snapshot.Pages) && root.HasCompressedPaths)
                Visit<ColumnPathCursor, SiblingNode, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            else if (ParentColumnWriter.UsesPaths(snapshot.Pages) || ParentColumnWriter.UsesFieldTraversal(snapshot.Pages))
                Visit<ParentFieldCursor, ParentFieldBranch, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            else if (ParentColumnWriter.Enabled(snapshot.Pages))
                Visit<ParentColumnCursor, SiblingNode, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
            else
                Visit<PageCursor, PageBranch, TVisitor, TPredicate>(new(root.Group), 0, min, shift, snapshot.MaxStep, root.Full, contained, ref run);
        }
    }

    private static void Visit<TCursor, TBranch, TVisitor, TPredicate>(TCursor cursor, int slot, GridPoint min, int shift,
        int maxStep, bool full, bool contained, ref RegionTraversal<TVisitor, TPredicate> run)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        where TVisitor : IRegionVisitor, allows ref struct
        where TPredicate : struct, IRegionPredicate
    {
        if (full)
        {
            run.Solid(min, shift, PointOccupancy.Occupied, contained);
            return;
        }
        if (TCursor.HasSubtreeHandoff ? cursor.HasOrdinaryPageBacking
            : TCursor.HasPageSeam && shift - 2 <= UpperPageWriter.PageSpan)
        {
            if (run.Trace is { } report)
                report.PageHandoffs++;
            Visit<PageCursor, PageBranch, TVisitor, TPredicate>(cursor.AsPageCursor(), slot, min, shift, maxStep, full, contained, ref run);
            return;
        }
        if (shift == 2)
        {
            if (run.Trace is { } report)
                report.Terminals++;
            var terminal = cursor.Terminal(slot);
            run.Bits(min, terminal.Block.Mask, terminal.Nonresident ? ulong.MaxValue : 0, contained);
            return;
        }
        if (TCursor.HasPaths && cursor.TryPath(slot, out var prefix, out var endpoint))
        {
            if (run.Trace is { } report)
                report.Paths++;
            var end = prefix.Descendant(min, shift, prefix.Length);
            int endShift = shift - prefix.Length;
            var relation = contained ? RegionRelation.Contained : run.Relate(TreeCoordinates.Box(end, 1L << endShift), false);
            if (relation != RegionRelation.Outside && run.Advance())
                Visit<TCursor, TBranch, TVisitor, TPredicate>(endpoint, 0, end, endShift, maxStep, prefix.EndpointFull,
                    relation == RegionRelation.Contained, ref run);
            return;
        }

        if (run.Trace is { } branchReport)
            branchReport.Branches++;
        var branch = cursor.Branch(slot);
        int step = Math.Min(maxStep, shift - 2);
        int childShift = shift - step;
        ulong bits = run.Select(min, step, childShift, branch.Presence, contained);
        while (bits != 0 && run.Active)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bits &= bits - 1;
            var childMin = TreeCoordinates.ChildMin(min, key, childShift);
            var relation = run.ChildRelation(childMin, childShift, contained);
            if (relation == RegionRelation.Outside)
                continue;
            if (!run.Advance())
                return;
            if (run.Trace is { } report)
                report.SelectedChildren++;
            var child = cursor.Child(branch, TreeReadStorage.Rank(branch.Presence, bit), out int childSlot);
            Visit<TCursor, TBranch, TVisitor, TPredicate>(child, childSlot, childMin, childShift, maxStep,
                (branch.Full & bit) != 0, relation == RegionRelation.Contained, ref run);
        }
    }
}
