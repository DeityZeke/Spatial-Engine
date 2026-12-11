using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class TreeSnapshot
{
    internal Dictionary<GridPoint, PackedTreeRoot>? PackedRoots { get; }
    internal Dictionary<GridPoint, SiblingTreeRoot>? SiblingRoots { get; }
    internal PartitionedRootDirectory<PackedTreeRoot, PackedCursor>? PartitionedPacked { get; }
    internal PartitionedRootDirectory<SiblingTreeRoot, SiblingCursor>? PartitionedSiblings { get; }
    public TreePageMode Pages { get; }
    public bool Compress { get; }
    public bool DirectColumnRoots { get; }
    public CompressionAwareness Awareness { get; }
    public bool HasPaths => Compress || ParentColumnWriter.UsesPaths(Pages) || Pages == TreePageMode.UpperCompressedPages;
    public RootAcceleration? Accelerator { get; }
    public RootDirectoryMode DirectoryMode => PartitionedSiblings?.Mode ?? PartitionedPacked?.Mode ?? RootDirectoryMode.Flat;

    public RootDirectoryOccupancy DirectoryOccupancy() => PartitionedSiblings?.Occupancy() ?? PartitionedPacked?.Occupancy()
        ?? new RootDirectoryOccupancy(1, Memory.Roots == 0 ? 0 : 1, Memory.Roots, Memory.Roots);

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, PartitionedRootDirectory<PackedTreeRoot, PackedCursor> directory,
        long revision, TreePublication publication, RootAcceleration? accelerator = null)
    {
        Lattice = lattice;
        Layout = layout;
        PartitionedPacked = directory;
        Revision = revision;
        Accelerator = accelerator;
        Publication = publication;
        (Bounds, Memory) = directory.Summary;
    }

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, PartitionedRootDirectory<SiblingTreeRoot, SiblingCursor> directory,
        long revision, TreePublication publication, int writtenGroups, TreePageMode pages, bool compress = false,
        RootAcceleration? accelerator = null, bool directColumnRoots = false, CompressionAwareness awareness = CompressionAwareness.Disabled)
    {
        Lattice = lattice;
        Layout = layout;
        PartitionedSiblings = directory;
        Pages = pages;
        Compress = compress;
        DirectColumnRoots = directColumnRoots;
        Awareness = awareness;
        Revision = revision;
        Accelerator = accelerator;
        (Bounds, Memory) = directory.Summary;
        Publication = publication with { ReusedGroups = Memory.Groups - writtenGroups };
    }

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, Dictionary<GridPoint, PackedTreeRoot> roots,
        long revision, TreePublication publication, RootAcceleration? accelerator = null)
    {
        Lattice = lattice;
        Layout = layout;
        PackedRoots = roots;
        Revision = revision;
        Accelerator = accelerator;
        Publication = publication;
        (Bounds, Memory) = Summarize<PackedTreeRoot, PackedCursor>(roots);
    }

    internal TreeSnapshot(DomainLattice lattice, TreeLayout layout, Dictionary<GridPoint, SiblingTreeRoot> roots,
        long revision, TreePublication publication, int writtenGroups = 0, TreePageMode pages = TreePageMode.None, bool compress = false,
        RootAcceleration? accelerator = null, bool directColumnRoots = false, CompressionAwareness awareness = CompressionAwareness.Disabled)
    {
        Lattice = lattice;
        Layout = layout;
        SiblingRoots = roots;
        Pages = pages;
        Compress = compress;
        DirectColumnRoots = directColumnRoots;
        Awareness = awareness;
        Revision = revision;
        Accelerator = accelerator;
        (Bounds, Memory) = Summarize<SiblingTreeRoot, SiblingCursor>(roots);
        Publication = publication with { ReusedGroups = Memory.Groups - writtenGroups };
    }

    private static (GridBounds Bounds, TreeMemory Memory) Summarize<TRoot, TCursor>(Dictionary<GridPoint, TRoot> roots)
        where TRoot : class, ITreeRoot<TCursor>
    {
        var bounds = BrickCoordinates.EmptyBounds;
        long voxels = 0, nodeBytes = 0, terminalBytes = 0;
        int nodes = 0, resident = 0, unavailable = 0, groups = 0,
            pages = 0, pageBranches = 0, compactTerminals = 0, availabilityBytes = 0, omittedNodes = 0, compressedPaths = 0, pathLevels = 0;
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
            pages += memory.Pages;
            pageBranches += memory.PageBranches;
            compactTerminals += memory.CompactTerminals;
            availabilityBytes += memory.AvailabilityBytes;
            omittedNodes += memory.OmittedNodes;
            compressedPaths += memory.CompressedPaths;
            pathLevels += memory.PathLogicalLevels;
        }
        return (bounds, new TreeMemory(roots.Count, nodes, resident, unavailable, voxels, nodeBytes, terminalBytes, groups, pages, pageBranches, compactTerminals, availabilityBytes, omittedNodes, compressedPaths, pathLevels));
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
        if (PackedRoots is { } flat)
            return flat.TryGetValue(key, out var entry)
                ? TreeReadStorage.Find<PackedCursor, TreeNode>(entry.Cursor, brick, BrickDepth, MaxStep)
                : default;
        if (SiblingRoots is { } siblings)
            return siblings.TryGetValue(key, out var sibling)
                ? FindSiblingBrick(sibling, brick)
                : default;
        if (PartitionedSiblings is { } partitioned)
            return partitioned.TryGet(key, out var sibling) ? FindSiblingBrick(sibling, brick) : default;
        return TryGetPacked(key, out var packed)
            ? TreeReadStorage.Find<PackedCursor, TreeNode>(packed.Cursor, brick, BrickDepth, MaxStep)
            : default;
    }

    internal bool TryGetPacked(GridPoint key, out PackedTreeRoot root) => PackedRoots is { } packed
        ? packed.TryGetValue(key, out root!) : PartitionedPacked!.TryGet(key, out root);

    internal bool TryGetSibling(GridPoint key, out SiblingTreeRoot root) => SiblingRoots is { } siblings
        ? siblings.TryGetValue(key, out root!) : PartitionedSiblings!.TryGet(key, out root);

    internal BrickEntry FindSiblingBrick(SiblingTreeRoot root, GridPoint brick)
    {
        if (Compress)
            return TreeReadStorage.Find<PathCursor, SiblingNode>(new PathCursor(root.Group), brick, BrickDepth, MaxStep);
        return Pages == TreePageMode.None
            ? TreeReadStorage.Find<SiblingCursor, SiblingNode>(root.Cursor, brick, BrickDepth, MaxStep)
            : FindPageBrick(root, brick);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private BrickEntry FindPageBrick(SiblingTreeRoot root, GridPoint brick)
    {
        var group = root.Group;
        if (Pages == TreePageMode.UpperCompressedPages && root.HasCompressedPaths)
            return Awareness switch
            {
                CompressionAwareness.Handoff => TreeReadStorage.Find<TrackedPageCursor<PageHandoff>, SiblingNode>(new(group), brick, BrickDepth, MaxStep),
                CompressionAwareness.Track => TreeReadStorage.Find<TrackedPageCursor<TrackPageGroups>, SiblingNode>(new(group), brick, BrickDepth, MaxStep),
                _ => TreeReadStorage.Find<UpperPageCursor, SiblingNode>(new(group), brick, BrickDepth, MaxStep)
            };
        if (ParentColumnWriter.UsesPaths(Pages))
            return DirectColumnRoots && !root.HasCompressedPaths
                ? ParentFieldCursor.Find(group, brick, BrickDepth, MaxStep)
                : Awareness == CompressionAwareness.Handoff ? ColumnPathCursor.FindWithHandoffs(group, brick, BrickDepth)
                    : ColumnPathCursor.Find(group, brick, BrickDepth);
        return ParentColumnWriter.UsesDirectPoints(Pages)
            ? ParentFieldCursor.Find(group, brick, BrickDepth, MaxStep)
            : ParentColumnWriter.Enabled(Pages)
                ? TreeReadStorage.Find<ParentColumnCursor, SiblingNode>(new(group), brick, BrickDepth, MaxStep)
                : TreeReadStorage.Find<PageCursor, PageBranch>(new(group), brick, BrickDepth, MaxStep);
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
        var key = address.Root;
        if (SiblingRoots is not null || PartitionedSiblings is not null)
        {
            if (!TryGetSibling(key, out var root))
                return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
            if (Compress)
                return Classify<PathCursor, SiblingNode>(new PathCursor(root.Group), root.Bounds, root.Full, key, footprint, cap, maxRegions);
            return Pages == TreePageMode.None
                ? Classify<SiblingCursor, SiblingNode>(root.Cursor, root.Bounds, root.Full, key, footprint, cap, maxRegions)
                : ClassifyPage(root, key, footprint, cap, maxRegions);
        }
        return TryGetPacked(key, out var packed)
            ? Classify<PackedCursor, TreeNode>(packed.Cursor, packed.Bounds, packed.Full, key, footprint, cap, maxRegions)
            : new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private RegionResult ClassifyPage(SiblingTreeRoot root, GridPoint key, GridBounds footprint, int cap, int work) =>
        Pages == TreePageMode.UpperCompressedPages && root.HasCompressedPaths
            ? ClassifyUpper(root, key, footprint, cap, work)
            : ParentColumnWriter.UsesPaths(Pages)
                ? Classify<ColumnPathCursor, SiblingNode>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work)
                : ParentColumnWriter.UsesFieldTraversal(Pages)
                    ? Classify<ParentFieldCursor, ParentFieldBranch>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work)
                    : ParentColumnWriter.Enabled(Pages)
                        ? Classify<ParentColumnCursor, SiblingNode>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work)
                        : Classify<PageCursor, PageBranch>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work);

    private RegionResult ClassifyUpper(SiblingTreeRoot root, GridPoint key, GridBounds footprint, int cap, int work) => Awareness switch
    {
        CompressionAwareness.Handoff => Classify<TrackedPageCursor<PageHandoff>, SiblingNode>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work),
        CompressionAwareness.Track => Classify<TrackedPageCursor<TrackPageGroups>, SiblingNode>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work),
        _ => Classify<UpperPageCursor, SiblingNode>(new(root.Group), root.Bounds, root.Full, key, footprint, cap, work)
    };

    private RegionResult Classify<TCursor, TBranch>(TCursor cursor, GridBounds rootBounds, bool full,
        GridPoint key, GridBounds footprint, int cap, int work)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        if (!BrickCoordinates.Overlaps(footprint, rootBounds))
            return new RegionResult(RegionOccupancy.Empty, QueryStop.Complete);

        var min = TreeCoordinates.RootMin(key, Lattice.MaxDepth);
        UInt128 count = 0;
        var stop = Count<TCursor, TBranch>(cursor, 0, footprint, min, 0, full, cap, ref work, ref count);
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

    private QueryStop Count<TCursor, TBranch>(TCursor cursor, int index, GridBounds footprint, GridPoint min, int depth,
        bool full, int cap, ref int work, ref UInt128 count)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        if (TCursor.HasSubtreeHandoff ? cursor.HasOrdinaryPageBacking
            : TCursor.HasPageSeam && BrickDepth - depth <= UpperPageWriter.PageSpan)
            return Count<PageCursor, PageBranch>(cursor.AsPageCursor(), index, footprint, min, depth, full, cap, ref work, ref count);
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
            var terminal = cursor.Terminal(index);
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
        if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
            return CountPath<TCursor, TBranch>(endpoint, prefix, footprint, min, depth, cap, ref work, ref count);
        int childShift = Lattice.MaxDepth - next;
        var node = cursor.Branch(index);
        ulong bits = node.Presence;
        if (TCursor.UsesDirectFields && footprint.Max.X - footprint.Min.X <= (1L << childShift))
        {
            // Aligned lattice footprints of this size can overlap only one child.
            int key = TreeCoordinates.Key(footprint.Min, childShift, next - depth);
            ulong bit = 1UL << key;
            if ((bits & bit) == 0)
                return QueryStop.Complete;
            if (work-- == 0)
                return QueryStop.WorkBudget;
            var storage = cursor.Child(node, TreeReadStorage.Rank(bits, bit), out int childIndex);
            return Count<TCursor, TBranch>(storage, childIndex, footprint, TreeCoordinates.ChildMin(min, key, childShift),
                next, (node.Full & bit) != 0, cap, ref work, ref count);
        }
        int child = 0;
        while (bits != 0)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            var childMin = TreeCoordinates.ChildMin(min, key, childShift);
            if (BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(childMin, 1L << childShift)))
            {
                if (work-- == 0)
                    return QueryStop.WorkBudget;

                var storage = cursor.Child(node, child, out int childIndex);
                var stop = Count<TCursor, TBranch>(storage, childIndex, footprint, childMin, next, (node.Full & (1UL << key)) != 0, cap, ref work, ref count);
                if (stop != QueryStop.Complete)
                    return stop;
            }
            child++;
            bits &= bits - 1;
        }
        return QueryStop.Complete;
    }

    private QueryStop CountPath<TCursor, TBranch>(TCursor endpoint, PathPrefix prefix, GridBounds footprint,
        GridPoint min, int depth, int cap, ref int work, ref UInt128 count)
        where TCursor : struct, ITreeCursor<TCursor, TBranch>
        where TBranch : struct, ITreeBranch
    {
        int shift = Lattice.MaxDepth - depth;
        int steps = prefix.Steps(MaxStep);
        int endDepth = depth + prefix.Length;
        var end = prefix.Descendant(min, shift, prefix.Length);
        if (endDepth <= cap && work >= steps
            && BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(end, 1L << (shift - prefix.Length))))
        {
            work -= steps;
        }
        else
        {
            for (int offset = Math.Min(MaxStep, prefix.Length); ; offset = Math.Min(offset + MaxStep, prefix.Length))
            {
                if (depth + offset > cap)
                    return QueryStop.InspectionDepth;
                var child = prefix.Descendant(min, shift, offset);
                if (!BrickCoordinates.Overlaps(footprint, TreeCoordinates.Box(child, 1L << (shift - offset))))
                    return QueryStop.Complete;
                if (work-- == 0)
                    return QueryStop.WorkBudget;
                if (offset == prefix.Length)
                    break;
            }
        }
        return Count<TCursor, TBranch>(endpoint, 0, footprint, end, endDepth, prefix.EndpointFull, cap, ref work, ref count);
    }
}
