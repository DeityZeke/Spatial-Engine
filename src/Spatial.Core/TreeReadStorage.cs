using System.Numerics;

namespace SpatialLab;

internal interface ITreeBranch
{
    ulong Presence { get; }
    ulong Full { get; }
}

internal interface ITreeCursor<TCursor, TBranch>
{
    static virtual bool HasPaths => false;
    static virtual bool UsesDirectFields => false;
    static virtual bool HasPageSeam => false;
    static virtual bool HasSubtreeHandoff => false;
    bool HasOrdinaryPageBacking => false;
    PageCursor AsPageCursor() => throw new InvalidOperationException("Cursor has no compact page seam.");
    bool TryPath(int index, out PathPrefix prefix, out TCursor endpoint)
    {
        prefix = default;
        endpoint = default!;
        return false;
    }
    TBranch Branch(int index);
    BrickEntry Terminal(int index);
    TCursor Child(TBranch branch, int rank, out int index);
}

internal interface ITreeRoot<TCursor>
{
    GridBounds Bounds { get; }
    bool Full { get; }
    TreeMemory Memory { get; }
    bool HasCompressedPaths => Memory.CompressedPaths != 0;
    TCursor Cursor { get; }
}

internal readonly record struct PackedCursor(PackedTreeRoot Root) : ITreeCursor<PackedCursor, TreeNode>
{
    public TreeNode Branch(int index) => Root.Nodes[index];
    public BrickEntry Terminal(int index) => Root.Terminals[index];
    public PackedCursor Child(TreeNode branch, int rank, out int index)
    {
        index = branch.ChildBase + rank;
        return this;
    }
}

internal readonly record struct SiblingNode(ulong Presence, ulong Full, object Children) : ITreeBranch;

internal readonly record struct SiblingCursor(object Group) : ITreeCursor<SiblingCursor, SiblingNode>
{
    public SiblingNode Branch(int index) => ((SiblingNode[])Group)[index];
    public BrickEntry Terminal(int index) => ((BrickEntry[])Group)[index];
    public SiblingCursor Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new SiblingCursor(branch.Children);
    }
}

internal static class TreeReadStorage
{
    public static int Rank(ulong presence, ulong bit) => BitOperations.PopCount(presence & (bit - 1));

    public static BrickEntry Find<TCursor, TBranch>(TCursor cursor, GridPoint brick, int remaining, int maxStep)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
        => Find<TCursor, TBranch>(cursor, 0, brick, remaining, maxStep);

    private static BrickEntry Find<TCursor, TBranch>(TCursor cursor, int index, GridPoint brick, int remaining, int maxStep)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        while (remaining != 0)
        {
            if (TCursor.HasSubtreeHandoff ? cursor.HasOrdinaryPageBacking
                : TCursor.HasPageSeam && remaining <= UpperPageWriter.PageSpan)
                return Find<PageCursor, PageBranch>(cursor.AsPageCursor(), index, brick, remaining, maxStep);
            if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
            {
                if (!prefix.Contains(brick, remaining))
                    return default;
                remaining -= prefix.Length;
                cursor = endpoint;
                index = 0;
                continue;
            }
            int step = Math.Min(remaining, maxStep);
            remaining -= step;
            var node = cursor.Branch(index);
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, step);
            if ((node.Presence & bit) == 0)
                return default;
            cursor = cursor.Child(node, Rank(node.Presence, bit), out index);
        }
        return cursor.Terminal(index);
    }
}
