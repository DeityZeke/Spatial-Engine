using System.Numerics;

namespace SpatialLab;

internal enum SpatialRegionKind { Branch, Terminal, UniformTerminal, Nonresident, Virtual, ImplicitEmpty, CompressedPath, PathPrefix }

internal readonly record struct SpatialRegion(
    GridBounds Bounds, SpatialRegionKind Kind, int LogicalDepth, int PhysicalDepth, int EvidenceDepth,
    ulong Presence = 0, ulong Full = 0, PathPrefix Path = default);

internal readonly record struct InspectionResult(int Count, bool Truncated);

internal ref struct RegionInspection
{
    private readonly Span<SpatialRegion> _destination;

    public RegionInspection(Span<SpatialRegion> destination, GridBounds visible, bool pathPrefixes = false)
    {
        _destination = destination;
        Visible = visible;
        PathPrefixes = pathPrefixes;
    }

    public int Count { get; private set; }
    public bool Truncated { get; private set; }
    public readonly GridBounds Visible;
    public readonly bool PathPrefixes;

    public void Add(SpatialRegion region)
    {
        if (!BrickCoordinates.Overlaps(region.Bounds, Visible))
            return;
        if (Count == _destination.Length)
        {
            Truncated = true;
            return;
        }
        _destination[Count++] = region;
    }

    public void Terminal(GridBounds bounds, BrickEntry entry, int depth, int physical, int finest, int display, bool virtuals)
    {
        var kind = entry.Nonresident ? SpatialRegionKind.Nonresident :
            entry.Block.IsFull ? SpatialRegionKind.UniformTerminal : SpatialRegionKind.Terminal;
        Add(new SpatialRegion(bounds, kind, depth, physical, entry.Nonresident ? depth : finest,
            entry.Block.Mask, entry.Block.IsFull && !entry.Nonresident ? ulong.MaxValue : 0));
        if (Truncated || !virtuals || entry.Nonresident || display < finest - 1)
            return;

        for (int octant = 0; octant < 8 && !Truncated; octant++)
        {
            ulong mask = SpatialBlock64.OctantMask(octant);
            var sub = TreeCoordinates.Box(TreeCoordinates.ChildMin(bounds.Min, octant, 1), 2);
            Add(new SpatialRegion(sub, SpatialRegionKind.Virtual, finest - 1, -1, finest, entry.Block.Mask & mask,
                entry.Block.Mask & mask));
        }
    }
}

internal sealed partial class BrickGridSnapshot
{
    public InspectionResult Inspect(GridBounds visible, int displayDepth, bool virtuals, Span<SpatialRegion> regions)
    {
        ValidateLimits(displayDepth, 0);
        var report = new RegionInspection(regions, visible);
        int depth = Lattice.MaxDepth - 2;
        if (displayDepth >= depth)
        {
            foreach (var shard in _shards)
            {
                if (shard.Entries is null || !BrickCoordinates.Overlaps(visible, shard.Bounds))
                    continue;

                foreach (var (key, entry) in shard.Entries)
                {
                    var bounds = BrickCoordinates.BoundsOf(key);
                    if (!BrickCoordinates.Overlaps(visible, bounds))
                        continue;
                    report.Terminal(bounds, entry, depth, 0, Lattice.MaxDepth, displayDepth, virtuals);
                    if (report.Truncated)
                        return new InspectionResult(report.Count, true);
                }
            }
        }
        return new InspectionResult(report.Count, false);
    }
}

internal sealed partial class TreeSnapshot
{
    public InspectionResult Inspect(GridBounds visible, int displayDepth, bool virtuals, bool implicitChildren,
        Span<SpatialRegion> regions, bool pathPrefixes = false)
    {
        ValidateLimits(displayDepth, 0);
        var report = new RegionInspection(regions, visible, pathPrefixes);
        var siblings = PartitionedSiblings?.Entries() ?? SiblingRoots;
        if (Compress)
            DescribeRoots<SiblingTreeRoot, PathCursor, SiblingNode>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (Pages == TreePageMode.UpperCompressedPages && Awareness != CompressionAwareness.Disabled)
            DescribeRoots<SiblingTreeRoot, TrackedPageCursor<TrackPageGroups>, SiblingNode>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (Pages == TreePageMode.UpperCompressedPages)
            DescribeRoots<SiblingTreeRoot, UpperPageCursor, SiblingNode>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (ParentColumnWriter.UsesPaths(Pages))
            DescribeRoots<SiblingTreeRoot, ColumnPathCursor, SiblingNode>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (Pages == TreePageMode.ParentHybridSingle)
            DescribeRoots<SiblingTreeRoot, ParentFieldCursor, ParentFieldBranch>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (ParentColumnWriter.Enabled(Pages))
            DescribeRoots<SiblingTreeRoot, ParentColumnCursor, SiblingNode>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (Pages != TreePageMode.None)
            DescribeRoots<SiblingTreeRoot, PageCursor, PageBranch>(siblings!, visible, displayDepth, virtuals, implicitChildren, ref report);
        else if (siblings is not null)
            DescribeRoots<SiblingTreeRoot, SiblingCursor, SiblingNode>(siblings, visible, displayDepth, virtuals, implicitChildren, ref report);
        else
            DescribeRoots<PackedTreeRoot, PackedCursor, TreeNode>(PartitionedPacked?.Entries() ?? PackedRoots!, visible, displayDepth, virtuals, implicitChildren, ref report);
        return new InspectionResult(report.Count, report.Truncated);
    }

    private void DescribeRoots<TRoot, TCursor, TBranch>(IEnumerable<KeyValuePair<GridPoint, TRoot>> roots, GridBounds visible,
        int displayDepth, bool virtuals, bool implicitChildren, ref RegionInspection report)
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        foreach (var (rootKey, root) in roots)
        {
            var min = TreeCoordinates.RootMin(rootKey, Lattice.MaxDepth);
            if (BrickCoordinates.Overlaps(visible, TreeCoordinates.Box(min, 1L << Lattice.MaxDepth)))
                Describe<TCursor, TBranch>(root.Cursor, 0, min, 0, 0, displayDepth, virtuals, implicitChildren, ref report);
            if (report.Truncated)
                break;
        }
    }

    private void Describe<TCursor, TBranch>(TCursor cursor, int index, GridPoint min, int depth, int physical, int limit,
        bool virtuals, bool implicitChildren, ref RegionInspection report)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        var bounds = TreeCoordinates.Box(min, 1L << (Lattice.MaxDepth - depth));
        if (!BrickCoordinates.Overlaps(report.Visible, bounds))
            return;
        if (TCursor.HasPageSeam && BrickDepth - depth <= UpperPageWriter.PageSpan)
        {
            Describe<PageCursor, PageBranch>(cursor.AsPageCursor(), index, min, depth, physical, limit, virtuals, implicitChildren, ref report);
            return;
        }
        if (depth == BrickDepth)
        {
            report.Terminal(bounds, cursor.Terminal(index), depth, physical, Lattice.MaxDepth, limit, virtuals);
            return;
        }

        if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
        {
            int widthShift = Lattice.MaxDepth - depth;
            int endDepth = depth + prefix.Length;
            report.Add(new SpatialRegion(bounds, SpatialRegionKind.CompressedPath, depth, physical, endDepth, Path: prefix));
            if (report.PathPrefixes)
            {
                for (int offset = 1; offset < prefix.Length && depth + offset <= limit && !report.Truncated; offset++)
                {
                    var child = prefix.Descendant(min, widthShift, offset);
                    report.Add(new SpatialRegion(TreeCoordinates.Box(child, 1L << (widthShift - offset)),
                        SpatialRegionKind.PathPrefix, depth + offset, -1, endDepth));
                }
            }
            if (endDepth <= limit && !report.Truncated)
                Describe<TCursor, TBranch>(endpoint, 0, prefix.Descendant(min, widthShift, prefix.Length), endDepth,
                    physical + 1, limit, virtuals, implicitChildren, ref report);
            return;
        }

        int step = Math.Min(MaxStep, BrickDepth - depth);
        int next = depth + step;
        int shift = Lattice.MaxDepth - next;
        var node = cursor.Branch(index);
        report.Add(new SpatialRegion(bounds, SpatialRegionKind.Branch, depth, physical, next, node.Presence, node.Full));
        if (step == 2 && virtuals && depth + 1 <= limit)
        {
            for (int octant = 0; octant < 8 && !report.Truncated; octant++)
            {
                ulong mask = 0xFFUL << (octant * 8);
                var box = TreeCoordinates.Box(TreeCoordinates.ChildMin(min, octant, shift + 1), 1L << (shift + 1));
                report.Add(new SpatialRegion(box, SpatialRegionKind.Virtual, depth + 1, -1, next,
                    node.Presence & mask, node.Full & mask));
            }
        }
        if (next > limit || report.Truncated)
            return;

        int fanout = 1 << (step * 3);
        ulong bits = implicitChildren ? ulong.MaxValue >> (64 - fanout) : node.Presence;
        while (bits != 0 && !report.Truncated)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            var child = TreeCoordinates.ChildMin(min, key, shift);
            if ((node.Presence & bit) != 0)
            {
                var storage = cursor.Child(node, TreeReadStorage.Rank(node.Presence, bit), out int childIndex);
                Describe<TCursor, TBranch>(storage, childIndex, child, next, physical + 1, limit,
                    virtuals, implicitChildren, ref report);
            }
            else
                report.Add(new SpatialRegion(TreeCoordinates.Box(child, 1L << shift), SpatialRegionKind.ImplicitEmpty, next, -1, next));
            bits &= bits - 1;
        }
    }
}
