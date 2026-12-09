using System.Numerics;

namespace SpatialLab;

internal sealed partial class TreeSnapshot
{
    internal Dictionary<GridPoint, PackedTreeRoot>? PackedRoots { get; }
    internal Dictionary<GridPoint, SiblingTreeRoot>? SiblingRoots { get; }

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, Dictionary<GridPoint, PackedTreeRoot> roots,
        long revision, TreePublication publication)
    {
        Lattice = lattice;
        Layout = layout;
        PackedRoots = roots;
        Revision = revision;
        Publication = publication;
        (Bounds, Memory) = Summarize<PackedTreeRoot, PackedCursor>(roots);
    }

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, Dictionary<GridPoint, SiblingTreeRoot> roots,
        long revision, TreePublication publication, int writtenGroups = 0)
    {
        Lattice = lattice;
        Layout = layout;
        SiblingRoots = roots;
        Revision = revision;
        (Bounds, Memory) = Summarize<SiblingTreeRoot, SiblingCursor>(roots);
        Publication = publication with { ReusedGroups = Memory.Groups - writtenGroups };
    }

    private static (GridBounds Bounds, TreeMemory Memory) Summarize<TRoot, TCursor>(Dictionary<GridPoint, TRoot> roots)
        where TRoot : class, ITreeRoot<TCursor>
    {
        var bounds = BrickCoordinates.EmptyBounds;
        long voxels = 0, nodeBytes = 0, terminalBytes = 0;
        int nodes = 0, resident = 0, unavailable = 0, groups = 0;
        foreach (var root in roots.Values)
        {
            bounds = BrickCoordinates.Union(bounds, root.Bounds);
            var memory = root.Memory;
            nodes += memory.Nodes;
            resident += memory.ResidentBricks;
            unavailable += memory.NonresidentBricks;
            voxels += memory.OccupiedVoxels;
            nodeBytes += memory.NodeBytes;
            terminalBytes += memory.TerminalBytes;
            groups += memory.Groups;
        }
        return (bounds, new TreeMemory(roots.Count, nodes, resident, unavailable, voxels, nodeBytes, terminalBytes, groups));
    }

    public DomainLattice Lattice { get; }
    public TreeLayout Layout { get; }
    public long Revision { get; }
    public GridBounds Bounds { get; }
    public TreeMemory Memory { get; }
    public TreePublication Publication { get; }
    public int BrickDepth => Lattice.MaxDepth - 2;
    public int MaxStep => Layout == TreeLayout.Octree ? 1 : 2;

    public PointOccupancy GetCell(GridPoint cell)
    {
        BrickCoordinates.ValidateCell(cell);
        var entry = FindBrick(BrickCoordinates.OfCell(cell));
        return entry.Kind == BrickKind.Nonresident ? PointOccupancy.Nonresident :
            entry.Kind == BrickKind.Resident && entry.Block.IsOccupied(BrickCoordinates.LocalIndex(cell))
                ? PointOccupancy.Occupied : PointOccupancy.Empty;
    }

    public BrickEntry GetBrick(GridPoint brick)
    {
        BrickCoordinates.ValidateBrick(brick);
        return FindBrick(brick);
    }

    internal BrickEntry FindBrick(GridPoint brick)
    {
        var key = TreeCoordinates.RootOf(brick, BrickDepth);
        if (SiblingRoots is { } siblings)
            return siblings.TryGetValue(key, out var sibling)
                ? TreeReadStorage.Find<SiblingCursor, SiblingNode>(sibling.Cursor, brick, BrickDepth, MaxStep)
                : default;
        return PackedRoots!.TryGetValue(key, out var packed)
            ? TreeReadStorage.Find<PackedCursor, TreeNode>(packed.Cursor, brick, BrickDepth, MaxStep)
            : default;
    }

    public RegionResult Classify(CellAddress address, int? maxInspectionDepth = null, int maxRegions = int.MaxValue)
    {
        int cap = maxInspectionDepth ?? Lattice.MaxDepth;
        ValidateLimits(cap, maxRegions);
        var footprint = Lattice.GetFinestBounds(address);
        if (!BrickCoordinates.Overlaps(footprint, Bounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
        if (maxRegions-- == 0)
            return new RegionResult(RegionOccupancy.Unresolved, QueryStop.WorkBudget);
        return SiblingRoots is { } siblings
            ? Classify<SiblingTreeRoot, SiblingCursor, SiblingNode>(siblings, address.Root, footprint, cap, maxRegions)
            : Classify<PackedTreeRoot, PackedCursor, TreeNode>(PackedRoots!, address.Root, footprint, cap, maxRegions);
    }

    private RegionResult Classify<TRoot, TCursor, TBranch>(Dictionary<GridPoint, TRoot> roots,
        GridPoint key, GridBounds footprint, int cap, int work)
        where TRoot : class, ITreeRoot<TCursor>
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        if (!roots.TryGetValue(key, out var root) || !BrickCoordinates.Overlaps(footprint, root.Bounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);

        var min = TreeCoordinates.RootMin(key, Lattice.MaxDepth);
        UInt128 count = 0;
        var stop = Count<TCursor, TBranch>(root.Cursor, footprint, min, 0, root.Full, cap, ref work, ref count);
        if (stop != QueryStop.Complete)
            return new RegionResult(RegionOccupancy.Unresolved, stop);

        UInt128 width = (UInt128)(footprint.Max.X - footprint.Min.X);
        return new RegionResult(count == 0 ? RegionOccupancy.Empty :
            count == width * width * width ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    }

    internal void ValidateLimits(int cap, int work)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cap);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(cap, Lattice.MaxDepth);
        ArgumentOutOfRangeException.ThrowIfNegative(work);
    }

    private QueryStop Count<TCursor, TBranch>(TCursor cursor, GridBounds footprint, GridPoint min, int depth,
        bool full, int cap, ref int work, ref UInt128 count)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        int shift = Lattice.MaxDepth - depth;
        if (full)
        {
            var box = TreeCoordinates.Box(min, 1L << shift);
            UInt128 x = (UInt128)(Math.Min(box.Max.X, footprint.Max.X) - Math.Max(box.Min.X, footprint.Min.X));
            UInt128 y = (UInt128)(Math.Min(box.Max.Y, footprint.Max.Y) - Math.Max(box.Min.Y, footprint.Min.Y));
            UInt128 z = (UInt128)(Math.Min(box.Max.Z, footprint.Max.Z) - Math.Max(box.Min.Z, footprint.Min.Z));
            count += x * y * z;
            return QueryStop.Complete;
        }

        if (depth == BrickDepth)
        {
            var terminal = cursor.Terminal;
            if (terminal.Nonresident)
                return QueryStop.Nonresident;
            if (cap < Lattice.MaxDepth)
                return QueryStop.InspectionDepth;

            count += (uint)BrickCoordinates.CountInside(terminal.Block, TreeCoordinates.Box(min, 4), footprint);
            return QueryStop.Complete;
        }

        int next = depth + Math.Min(MaxStep, BrickDepth - depth);
        if (next > cap)
            return QueryStop.InspectionDepth;
        int childShift = Lattice.MaxDepth - next;
        var node = cursor.Branch;
        ulong bits = node.Presence;
        int child = 0;
        while (bits != 0)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            var childMin = TreeCoordinates.ChildMin(min, key, childShift);
            if (BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(childMin, 1L << childShift)))
            {
                if (work-- == 0)
                    return QueryStop.WorkBudget;

                var stop = Count<TCursor, TBranch>(cursor.Child(node, child), footprint, childMin, next, (node.Full & (1UL << key)) != 0, cap, ref work, ref count);
                if (stop != QueryStop.Complete)
                    return stop;
            }
            child++;
            bits &= bits - 1;
        }
        return QueryStop.Complete;
    }
}
