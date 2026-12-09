using System.Numerics;

namespace SpatialLab;

internal sealed partial class TreeSnapshot
{
    private readonly Dictionary<GridPoint, PackedTreeRoot> _roots;

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, Dictionary<GridPoint, PackedTreeRoot> roots,
        long revision, TreePublication publication)
    {
        Lattice = lattice;
        Layout = layout;
        _roots = roots;
        Revision = revision;
        Publication = publication;
        var bounds = BrickCoordinates.EmptyBounds;
        long voxels = 0, nodeBytes = 0, terminalBytes = 0;
        int nodes = 0, resident = 0, unavailable = 0;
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
        }
        Memory = new TreeMemory(roots.Count, nodes, resident, unavailable, voxels, nodeBytes, terminalBytes);
        Bounds = bounds;
    }

    public DomainLattice Lattice { get; }
    public TreeLayout Layout { get; }
    public long Revision { get; }
    public GridBounds Bounds { get; }
    public TreeMemory Memory { get; }
    public TreePublication Publication { get; }
    public int BrickDepth => Lattice.MaxDepth - 2;
    public int MaxStep => Layout == TreeLayout.Octree ? 1 : 2;

    public bool TryGetRoot(GridPoint key, out PackedTreeRoot root) => _roots.TryGetValue(key, out root!);

    internal Dictionary<GridPoint, PackedTreeRoot> CopyRoots() => new(_roots);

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
        if (!TryGetRoot(TreeCoordinates.RootOf(brick, BrickDepth), out var root))
            return default;

        int remaining = BrickDepth;
        int index = 0;
        while (remaining != 0)
        {
            int step = Math.Min(remaining, MaxStep);
            remaining -= step;
            var node = root.Nodes[index];
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, step);
            if ((node.Presence & bit) == 0)
                return default;
            index = TreeCoordinates.ChildIndex(node, bit);
        }
        return root.Terminals[index];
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
        if (!TryGetRoot(address.Root, out var root) || !BrickCoordinates.Overlaps(footprint, root.Bounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);

        var min = TreeCoordinates.RootMin(address.Root, Lattice.MaxDepth);
        UInt128 count = 0;
        var stop = Count(root, footprint, min, 0, 0, root.Full, cap, ref maxRegions, ref count);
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

    private QueryStop Count(PackedTreeRoot root, GridBounds footprint, GridPoint min, int depth, int index,
        bool full, int cap, ref int work, ref UInt128 count)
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
            var terminal = root.Terminals[index];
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
        var node = root.Nodes[index];
        ulong bits = node.Presence;
        int child = node.ChildBase;
        while (bits != 0)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            var childMin = TreeCoordinates.ChildMin(min, key, childShift);
            if (BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(childMin, 1L << childShift)))
            {
                if (work-- == 0)
                    return QueryStop.WorkBudget;

                var stop = Count(root, footprint, childMin, next, child, (node.Full & (1UL << key)) != 0, cap, ref work, ref count);
                if (stop != QueryStop.Complete)
                    return stop;
            }
            child++;
            bits &= bits - 1;
        }
        return QueryStop.Complete;
    }
}
