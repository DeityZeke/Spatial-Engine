namespace SpatialLab;

internal readonly record struct DistanceNode(object? Backing, GridPoint Min, int Slot, int Shift)
{
    // A synthesized full region needs no backing reference.
    public bool Full => Backing is null;
}

internal readonly record struct DistanceBranch(ulong Presence, ulong Full, object Backing, int ChildBase)
{
    public DistanceBranch(SiblingNode branch) : this(branch.Presence, branch.Full, branch.Children, 0) { }
    public DistanceBranch(PageBranch branch) : this(branch.Presence, branch.Full, branch.Backing, branch.ChildBase) { }
}

internal interface IDistanceTreeStorage
{
    static abstract DistanceBranch Branch(DistanceNode node);
    static abstract BrickEntry Terminal(DistanceNode node);
    static virtual bool TryPrefix(DistanceNode node, out PathPrefix prefix, out object? endpoint)
    {
        prefix = default;
        endpoint = null;
        return false;
    }
}

internal readonly struct DistancePacked : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node)
    {
        var branch = new PackedCursor((PackedTreeRoot)node.Backing!).Branch(node.Slot);
        return new(branch.Presence, branch.Full, node.Backing!, branch.ChildBase);
    }

    public static BrickEntry Terminal(DistanceNode node) => new PackedCursor((PackedTreeRoot)node.Backing!).Terminal(node.Slot);
}

internal readonly struct DistanceSiblings : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => new(new SiblingCursor(node.Backing!).Branch(node.Slot));
    public static BrickEntry Terminal(DistanceNode node) => new SiblingCursor(node.Backing!).Terminal(node.Slot);
}

internal readonly struct DistancePages : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => new(new PageCursor(node.Backing!).Branch(node.Slot));
    public static BrickEntry Terminal(DistanceNode node) => new PageCursor(node.Backing!).Terminal(node.Slot);
}

internal readonly struct DistanceColumns : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => new(new ParentColumnCursor(node.Backing!).Branch(node.Slot));
    public static BrickEntry Terminal(DistanceNode node) => new ParentFieldCursor(node.Backing!).Terminal(node.Slot);
}

internal readonly struct DistanceColumnPaths : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => DistanceColumns.Branch(node);
    public static BrickEntry Terminal(DistanceNode node) => DistanceColumns.Terminal(node);
    public static bool TryPrefix(DistanceNode node, out PathPrefix prefix, out object? endpoint)
    {
        bool found = new ColumnPathCursor(node.Backing!).TryPath(node.Slot, out prefix, out var next);
        endpoint = found ? next.Group : null;
        return found;
    }
}

internal readonly struct DistanceSiblingPaths : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => DistanceSiblings.Branch(node);
    public static BrickEntry Terminal(DistanceNode node) => DistanceSiblings.Terminal(node);
    public static bool TryPrefix(DistanceNode node, out PathPrefix prefix, out object? endpoint)
    {
        bool found = new PathCursor(node.Backing!).TryPath(node.Slot, out prefix, out var next);
        endpoint = found ? next.Group : null;
        return found;
    }
}

internal readonly struct DistanceUpperPages : IDistanceTreeStorage
{
    public static DistanceBranch Branch(DistanceNode node) => node.Backing is MixedSiblingNode[] rows
        ? new(rows[node.Slot].Row) : DistancePages.Branch(node);
    public static BrickEntry Terminal(DistanceNode node) => DistancePages.Terminal(node);
    public static bool TryPrefix(DistanceNode node, out PathPrefix prefix, out object? endpoint)
    {
        if (node.Backing is MixedSiblingNode[] rows)
        {
            var row = rows[node.Slot].Row;
            if (PathPrefix.IsEncoded(row))
            {
                prefix = PathPrefix.Decode(row);
                endpoint = row.Children;
                return true;
            }
        }
        prefix = default;
        endpoint = null;
        return false;
    }
}
