namespace SpatialLab;

internal sealed class ChainStatistics
{
    public int[] PathsByLogicalLength { get; } = new int[DomainLattice.MaximumDepth - 1];
    public int[] PathsByPhysicalSteps { get; } = new int[DomainLattice.MaximumDepth - 1];
    public int PhysicalDescriptors { get; private set; }
    public int BranchingDescriptors { get; private set; }
    public int TerminalBlocks { get; private set; }
    public int FullTerminals { get; private set; }
    public int NonresidentTerminals { get; private set; }
    public int Chains { get; private set; }
    public int UnarySteps { get; private set; }
    public int CompressibleDescriptors => UnarySteps - Chains;
    public int LongestLogicalRun { get; private set; }

    public void Visit<TCursor, TBranch>(TCursor cursor, int index, int remaining, int step, int length = 0, int unary = 0)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        if (TCursor.HasPageSeam && remaining <= UpperPageWriter.PageSpan)
        {
            Visit<PageCursor, PageBranch>(cursor.AsPageCursor(), index, remaining, step, length, unary);
            return;
        }
        if (remaining == 0)
        {
            Record(length, unary);
            TerminalBlocks++;
            var entry = cursor.Terminal(index);
            if (entry.Nonresident)
                NonresidentTerminals++;
            else if (entry.Block.IsFull)
                FullTerminals++;
            return;
        }

        PhysicalDescriptors++;
        if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
        {
            Visit<TCursor, TBranch>(endpoint, 0, remaining - prefix.Length, step, length + prefix.Length, unary + prefix.Steps(step));
            return;
        }

        int advance = Math.Min(remaining, step);
        var node = cursor.Branch(index);
        if ((node.Presence & (node.Presence - 1)) == 0)
        {
            var child = cursor.Child(node, 0, out int childIndex);
            Visit<TCursor, TBranch>(child, childIndex, remaining - advance, step, length + advance, unary + 1);
            return;
        }

        Record(length, unary);
        BranchingDescriptors++;
        int count = System.Numerics.BitOperations.PopCount(node.Presence);
        for (int i = 0; i < count; i++)
        {
            var child = cursor.Child(node, i, out int childIndex);
            Visit<TCursor, TBranch>(child, childIndex, remaining - advance, step);
        }
    }

    private void Record(int length, int steps)
    {
        if (length == 0)
            return;
        PathsByLogicalLength[length]++;
        PathsByPhysicalSteps[steps]++;
        Chains++;
        UnarySteps += steps;
        LongestLogicalRun = Math.Max(LongestLogicalRun, length);
    }
}

internal sealed partial class TreeSnapshot
{
    public ChainStatistics Chains()
    {
        var result = new ChainStatistics();
        var siblings = PartitionedSiblings?.Entries() ?? SiblingRoots;
        if (siblings is not null)
        {
            foreach (var (_, root) in siblings)
                if (Compress)
                    result.Visit<PathCursor, SiblingNode>(new PathCursor(root.Group), 0, BrickDepth, MaxStep);
                else if (Pages == TreePageMode.UpperCompressedPages && Awareness != CompressionAwareness.Disabled)
                    result.Visit<TrackedPageCursor<TrackPageGroups>, SiblingNode>(new(root.Group), 0, BrickDepth, MaxStep);
                else if (Pages == TreePageMode.UpperCompressedPages)
                    result.Visit<UpperPageCursor, SiblingNode>(new UpperPageCursor(root.Group), 0, BrickDepth, MaxStep);
                else if (ParentColumnWriter.UsesPaths(Pages))
                    result.Visit<ColumnPathCursor, SiblingNode>(new ColumnPathCursor(root.Group), 0, BrickDepth, MaxStep);
                else if (ParentColumnWriter.Enabled(Pages))
                    result.Visit<ParentFieldCursor, ParentFieldBranch>(new ParentFieldCursor(root.Group), 0, BrickDepth, MaxStep);
                else if (Pages != TreePageMode.None)
                    result.Visit<PageCursor, PageBranch>(new PageCursor(root.Group), 0, BrickDepth, MaxStep);
                else
                    result.Visit<SiblingCursor, SiblingNode>(root.Cursor, 0, BrickDepth, MaxStep);
        }
        else
            foreach (var (_, root) in PartitionedPacked?.Entries() ?? PackedRoots!)
                result.Visit<PackedCursor, TreeNode>(root.Cursor, 0, BrickDepth, MaxStep);
        return result;
    }
}
