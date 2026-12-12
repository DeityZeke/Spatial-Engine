using System.Diagnostics;

namespace SpatialLab;

internal readonly record struct TreePublication(int RebuiltRoots, int BricksRebuilt, int NodesBuilt,
    TreeUpdateWork Incremental = default, int ReusedGroups = 0, int DirtyRoots = 0, RootDirectoryWork Directory = default);

internal sealed class TreePublicationTrace
{
    public long StageLookupTicks, StageTerminalTicks, StagePendingTicks, StageRootCopyTicks,
        DirectoryCopyTicks, EditOrderingTicks, LocalUpdateTicks, SnapshotScanTicks, SummaryTicks, RootBoundsTicks;
    public long RootLookupTicks, RootReplaceTicks, DirectorySummaryTicks, SnapshotCreateTicks;
    public long RootIndexTicks, RootIndexAllocatedBytes;
    public int RootIndexNodesBuilt, RootMembershipChanges;
    public int StageBricksCopied, GlobalRootsScanned, DirectoryRootsCopied;
}

/// <summary>Single writer. Both maintenance modes publish immutable backing storage atomically.</summary>
internal sealed class HierarchicalBrickGrid
{
    private readonly Dictionary<GridPoint, Dictionary<GridPoint, BrickEntry>> _dirty = [];
    private readonly bool _incremental;
    private readonly RootAccelerationMode _acceleration;
    private TreeSnapshot _published;

    public HierarchicalBrickGrid(DomainLattice lattice, TreeLayout layout, bool incremental = false, TreePageMode pages = TreePageMode.None,
        RootDirectoryMode directory = RootDirectoryMode.Flat, bool compress = false,
        RootAccelerationMode acceleration = RootAccelerationMode.None, bool directColumnRoots = false,
        CompressionAwareness awareness = CompressionAwareness.Disabled)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)layout, (uint)TreeLayout.Wide64);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)pages, (uint)TreePageMode.UpperCompressedPages);
        if (compress && pages != TreePageMode.None)
            throw new ArgumentException("The sibling compression switch requires sibling groups. Select a compressed column layout by name.", nameof(compress));
        if ((ParentColumnWriter.UsesPaths(pages) || pages == TreePageMode.UpperCompressedPages) && layout != TreeLayout.Wide64)
            throw new ArgumentException("Compressed columns and upper-compressed pages require the 64-tree.", nameof(layout));
        if (directColumnRoots && !ParentColumnWriter.UsesPaths(pages))
            throw new ArgumentException("Direct column roots require compressed columns.", nameof(directColumnRoots));
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)awareness, (uint)CompressionAwareness.Handoff);
        if (awareness != CompressionAwareness.Disabled && pages != TreePageMode.UpperCompressedPages && !ParentColumnWriter.UsesPaths(pages))
            throw new ArgumentException("Subtree awareness requires compressed columns or upper-compressed pages.", nameof(awareness));
        _incremental = incremental || compress || pages != TreePageMode.None;
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)acceleration, (uint)RootAccelerationMode.SpatialMidpoint);
        _acceleration = acceleration;
        if (directory == RootDirectoryMode.Flat)
            _published = _incremental
                ? new TreeSnapshot(lattice, layout, new Dictionary<GridPoint, SiblingTreeRoot>(), 0, default, pages: pages,
                    compress: compress, directColumnRoots: directColumnRoots, awareness: awareness)
                : new TreeSnapshot(lattice, layout, new Dictionary<GridPoint, PackedTreeRoot>(), 0, default);
        else
            _published = _incremental
                ? new TreeSnapshot(lattice, layout, new PartitionedRootDirectory<SiblingTreeRoot, SiblingCursor>(directory),
                    0, default, 0, pages, compress, directColumnRoots: directColumnRoots, awareness: awareness)
                : new TreeSnapshot(lattice, layout, new PartitionedRootDirectory<PackedTreeRoot, PackedCursor>(directory), 0, default);
    }

    public TreeSnapshot Published => Volatile.Read(ref _published);
    public TreePublicationTrace? Trace { get; set; }

    internal void Discard() => _dirty.Clear();

    public void SetCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        var brick = BrickCoordinates.OfCell(cell);
        long start = Trace is null ? 0 : Stopwatch.GetTimestamp();
        var previous = ReadStaged(brick);
        if (Trace is { } trace)
        {
            trace.StageLookupTicks += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
        }

        if (previous.Nonresident)
            throw new InvalidOperationException("Load the brick before editing a nonresident cell.");

        int index = BrickCoordinates.LocalIndex(cell);
        var next = occupied ? previous.Block.WithOccupied(index) : previous.Block.WithoutOccupied(index);
        var entry = BrickEntry.FromBlock(next);
        if (Trace is { } mutation)
            mutation.StageTerminalTicks += Stopwatch.GetTimestamp() - start;
        Stage(brick, entry, previous);
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, BrickEntry.FromBlock(block), ReadStaged(brick));
    }

    public void SetNonresident(GridPoint brick)
    {
        BrickCoordinates.ValidateBrick(brick);
        Stage(brick, new BrickEntry(BrickKind.Nonresident, default), ReadStaged(brick));
    }

    public TreeSnapshot Publish()
    {
        var before = Published;
        if (_dirty.Count == 0)
            return before;

        var after = _incremental ? PublishIncremental(before) : PublishRebuild(before);
        _dirty.Clear();
        Volatile.Write(ref _published, after);
        return after;
    }

    private TreeSnapshot PublishRebuild(TreeSnapshot before)
    {
        var trace = Trace;
        var partitions = before.PartitionedPacked is { } directory ? new PartitionedRootDirectory<PackedTreeRoot, PackedCursor>.Edit(directory, trace) : null;
        var roots = partitions is null ? CopyDirectory(before.PackedRoots!, trace) : null;
        List<RootMembershipChange>? membership = null;

        int bricks = 0, nodes = 0;
        foreach (var (key, changed) in _dirty)
        {
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            PackedTreeRoot? prior = null;
            if (partitions is not null || _acceleration != RootAccelerationMode.None)
                before.TryGetPacked(key, out prior!);
            if (trace is not null)
            {
                trace.RootLookupTicks += Stopwatch.GetTimestamp() - start;
                start = Stopwatch.GetTimestamp();
            }

            var root = changed.Count == 0 ? null : PackedTreeRoot.Build(changed, before.BrickDepth, before.MaxStep);
            if (root is not null)
            {
                bricks += changed.Count;
                nodes += root.Nodes.Length;
            }
            if (trace is not null)
                trace.LocalUpdateTicks += Stopwatch.GetTimestamp() - start;
            RecordMembership(ref membership, key, prior is not null, root is not null);
            ReplaceRoot<PackedTreeRoot, PackedCursor>(roots, partitions, key, prior, root, trace);
        }

        var accelerator = RootAcceleration.Update(_acceleration, before.Accelerator, membership, before.Lattice.MaxDepth, before.Revision + 1, trace);
        var work = new TreePublication(_dirty.Count, bricks, nodes, DirtyRoots: _dirty.Count);
        if (partitions is not null)
        {
            var (next, directoryWork) = partitions.Complete();
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            var after = new TreeSnapshot(before.Lattice, before.Layout, next, before.Revision + 1, work with { Directory = directoryWork }, accelerator);
            if (trace is not null)
                trace.SnapshotCreateTicks += Stopwatch.GetTimestamp() - start;
            return after;
        }
        long scan = trace is null ? 0 : Stopwatch.GetTimestamp();
        var rebuilt = new TreeSnapshot(before.Lattice, before.Layout, roots!, before.Revision + 1, work, accelerator);
        if (trace is not null)
        {
            trace.SnapshotScanTicks += Stopwatch.GetTimestamp() - scan;
            trace.GlobalRootsScanned += roots!.Count;
        }
        return rebuilt;
    }

    private TreeSnapshot PublishIncremental(TreeSnapshot before)
    {
        var trace = Trace;
        var partitions = before.PartitionedSiblings is { } directory ? new PartitionedRootDirectory<SiblingTreeRoot, SiblingCursor>.Edit(directory, trace) : null;
        var roots = partitions is null ? CopyDirectory(before.SiblingRoots!, trace) : null;
        List<RootMembershipChange>? membership = null;
        long start;

        int copiedGroupsKept = 0;
        var work = new TreeUpdateWork { FirstUnchangedLevel = int.MaxValue, DeepestChangedLevel = -1, DeepestUnchangedLevel = -1 };
        long mask = (1L << before.BrickDepth) - 1;
        foreach (var (key, pending) in _dirty)
        {
            start = trace is null ? 0 : Stopwatch.GetTimestamp();
            before.TryGetSibling(key, out var prior);
            if (trace is not null)
                trace.RootLookupTicks += Stopwatch.GetTimestamp() - start;
            var rootMin = TreeCoordinates.RootMin(key, before.BrickDepth);
            start = trace is null ? 0 : Stopwatch.GetTimestamp();
            var edits = new BrickChange[pending.Count];
            int count = 0;
            foreach (var (brick, value) in pending)
            {
                var original = prior is null ? default :
                    before.FindSiblingBrick(prior, brick);
                if (original != value)
                    edits[count++] = new BrickChange(PackedTreeRoot.MortonKey(brick, mask), brick, original, value);
            }

            if (count > 1)
                Array.Sort(edits, 0, count, BrickChangeOrder.Instance);
            if (trace is not null)
            {
                trace.EditOrderingTicks += Stopwatch.GetTimestamp() - start;
                start = Stopwatch.GetTimestamp();
            }
            if (count == 0)
                continue;

            int oldWritten = work.BranchGroupsWritten + work.TerminalGroupsWritten;
            var next = SiblingTreeRoot.Update(prior, edits.AsSpan(0, count), rootMin, before.BrickDepth, before.MaxStep,
                before.Pages, before.Compress, ref work, trace, before.Awareness != CompressionAwareness.Disabled);
            if (next is not null)
                copiedGroupsKept += work.BranchGroupsWritten + work.TerminalGroupsWritten - oldWritten;
            if (trace is not null)
                trace.LocalUpdateTicks += Stopwatch.GetTimestamp() - start;
            RecordMembership(ref membership, key, prior is not null, next is not null);
            ReplaceRoot<SiblingTreeRoot, SiblingCursor>(roots, partitions, key, prior, next, trace);
        }

        if (before.Awareness != CompressionAwareness.Disabled && work.TerminalsChanged == 0)
            return before;

        var accelerator = RootAcceleration.Update(_acceleration, before.Accelerator, membership, before.Lattice.MaxDepth, before.Revision + 1, trace);
        var publication = new TreePublication(0, 0, 0, work, DirtyRoots: _dirty.Count);
        if (partitions is not null)
        {
            var (next, directoryWork) = partitions.Complete();
            start = trace is null ? 0 : Stopwatch.GetTimestamp();
            var after = new TreeSnapshot(before.Lattice, before.Layout, next, before.Revision + 1,
                publication with { Directory = directoryWork }, copiedGroupsKept, before.Pages, before.Compress,
                accelerator, before.DirectColumnRoots, before.Awareness);
            if (trace is not null)
                trace.SnapshotCreateTicks += Stopwatch.GetTimestamp() - start;
            return after;
        }

        start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var snapshot = new TreeSnapshot(before.Lattice, before.Layout, roots!, before.Revision + 1, publication, copiedGroupsKept,
            before.Pages, before.Compress, accelerator, before.DirectColumnRoots, before.Awareness);
        if (trace is not null)
        {
            trace.SnapshotScanTicks += Stopwatch.GetTimestamp() - start;
            trace.GlobalRootsScanned += roots!.Count;
        }
        return snapshot;
    }

    private void RecordMembership(ref List<RootMembershipChange>? membership, GridPoint key, bool prior, bool next)
    {
        if (_acceleration != RootAccelerationMode.None && prior != next)
            (membership ??= []).Add(new RootMembershipChange(key, next));
    }

    private static Dictionary<GridPoint, T> CopyDirectory<T>(Dictionary<GridPoint, T> roots, TreePublicationTrace? trace)
    {
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var copy = new Dictionary<GridPoint, T>(roots);
        if (trace is not null)
        {
            trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;
            trace.DirectoryRootsCopied += copy.Count;
        }
        return copy;
    }

    private static void ReplaceRoot<TRoot, TCursor>(Dictionary<GridPoint, TRoot>? flat,
        PartitionedRootDirectory<TRoot, TCursor>.Edit? partitions, GridPoint key, TRoot? prior, TRoot? next,
        TreePublicationTrace? trace) where TRoot : class, ITreeRoot<TCursor>
    {
        if (partitions is not null)
        {
            partitions.Replace(key, prior, next);
            return;
        }
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        if (next is null)
            flat!.Remove(key);
        else
            flat![key] = next;
        if (trace is not null)
            trace.RootReplaceTicks += Stopwatch.GetTimestamp() - start;
    }

    internal BrickEntry ReadStaged(GridPoint brick)
    {
        var before = Published;
        var key = TreeCoordinates.RootOf(brick, before.BrickDepth);
        if (_dirty.TryGetValue(key, out var bricks))
        {
            if (!_incremental)
                return bricks.GetValueOrDefault(brick);
            if (bricks.TryGetValue(brick, out var pending))
                return pending;
        }
        return before.FindBrick(brick);
    }

    private void Stage(GridPoint brick, BrickEntry next, BrickEntry previous)
    {
        if (next == previous)
            return;

        var trace = Trace;
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var before = Published;
        var key = TreeCoordinates.RootOf(brick, before.BrickDepth);
        if (!_dirty.TryGetValue(key, out var pending))
        {
            pending = [];
            if (!_incremental && before.TryGetPacked(key, out var root))
            {
                long copyStart = trace is null ? 0 : Stopwatch.GetTimestamp();
                root.CopyBricks(pending, TreeCoordinates.RootMin(key, before.BrickDepth), before.BrickDepth, before.MaxStep);
                if (trace is not null)
                {
                    long ticks = Stopwatch.GetTimestamp() - copyStart;
                    trace.StageRootCopyTicks += ticks;
                    trace.StageBricksCopied += pending.Count;
                    start += ticks;
                }
            }
            _dirty.Add(key, pending);
        }

        if (!_incremental && next.Kind == BrickKind.Empty)
            pending.Remove(brick);
        else
            pending[brick] = next;
        if (trace is not null)
            trace.StagePendingTicks += Stopwatch.GetTimestamp() - start;
    }

    private sealed class BrickChangeOrder : IComparer<BrickChange>
    {
        public static readonly BrickChangeOrder Instance = new();
        public int Compare(BrickChange x, BrickChange y) => x.Key.CompareTo(y.Key);
    }
}
