using System.Numerics;

namespace SpatialLab;

internal interface ITreeBranch
{
    ulong Presence { get; }
    ulong Full { get; }
}

internal interface ITreeCursor<TCursor, TBranch>
{
    TBranch Branch { get; }
    BrickEntry Terminal { get; }
    TCursor Child(TBranch branch, int rank);
}

internal interface ITreeRoot<TCursor>
{
    GridBounds Bounds { get; }
    bool Full { get; }
    TreeMemory Memory { get; }
    TCursor Cursor { get; }
}

internal readonly record struct PackedCursor(PackedTreeRoot Root, int Index = 0) : ITreeCursor<PackedCursor, TreeNode>
{
    public TreeNode Branch => Root.Nodes[Index];
    public BrickEntry Terminal => Root.Terminals[Index];
    public PackedCursor Child(TreeNode branch, int rank) => new(Root, branch.ChildBase + rank);
}

internal readonly record struct SiblingNode(ulong Presence, ulong Full, Array Children) : ITreeBranch;

internal readonly record struct SiblingCursor(Array Group, int Index = 0) : ITreeCursor<SiblingCursor, SiblingNode>
{
    public SiblingNode Branch => ((SiblingNode[])Group)[Index];
    public BrickEntry Terminal => ((BrickEntry[])Group)[Index];
    public SiblingCursor Child(SiblingNode branch, int rank) => new(branch.Children, rank);
}

internal static class TreeReadStorage
{
    public static int Rank(ulong presence, ulong bit) => BitOperations.PopCount(presence & (bit - 1));

    public static BrickEntry Find<TCursor, TBranch>(TCursor cursor, GridPoint brick, int remaining, int maxStep)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        while (remaining != 0)
        {
            int step = Math.Min(remaining, maxStep);
            remaining -= step;
            var node = cursor.Branch;
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, step);
            if ((node.Presence & bit) == 0)
                return default;
            cursor = cursor.Child(node, Rank(node.Presence, bit));
        }
        return cursor.Terminal;
    }
}
