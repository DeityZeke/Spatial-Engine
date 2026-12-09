using System.Diagnostics;

namespace SpatialLab;

internal readonly record struct TreePublication(int RebuiltRoots, int BricksRebuilt, int NodesBuilt,
    TreeUpdateWork Incremental = default, int ReusedGroups = 0, int DirtyRoots = 0);

internal sealed class TreePublicationTrace
{
    public long StageLookupTicks, StageTerminalTicks, StagePendingTicks, StageRootCopyTicks,
        DirectoryCopyTicks, EditOrderingTicks, LocalUpdateTicks, SnapshotScanTicks, SummaryTicks, RootBoundsTicks;
    public int StageBricksCopied, GlobalRootsScanned, DirectoryRootsCopied;
}

/// <summary>Single writer. Both maintenance modes publish immutable backing storage atomically.</summary>
internal sealed class HierarchicalBrickGrid
{
    private readonly Dictionary<GridPoint, Dictionary<GridPoint, BrickEntry>> _dirty = [];
    private readonly bool _incremental;
    private TreeSnapshot _published;

    public HierarchicalBrickGrid(DomainLattice lattice, TreeLayout layout, bool incremental = false, TreePageMode pages = TreePageMode.None)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(lattice.MaxDepth, 2, nameof(lattice));
        _incremental = incremental || pages != TreePageMode.None;
        _published = _incremental
            ? new TreeSnapshot(lattice, layout, new Dictionary<GridPoint, SiblingTreeRoot>(), 0, default, pages: pages)
            : new TreeSnapshot(lattice, layout, new Dictionary<GridPoint, PackedTreeRoot>(), 0, default);
    }

    public TreeSnapshot Published => Volatile.Read(ref _published);
    public TreePublicationTrace? Trace { get; set; }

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
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var roots = new Dictionary<GridPoint, PackedTreeRoot>(before.PackedRoots!);
        if (trace is not null)
        {
            trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;
            trace.DirectoryRootsCopied += roots.Count;
            start = Stopwatch.GetTimestamp();
        }

        int bricks = 0, nodes = 0;
        foreach (var (key, changed) in _dirty)
        {
            if (changed.Count == 0)
            {
                roots.Remove(key);
                continue;
            }

            var root = PackedTreeRoot.Build(changed, before.BrickDepth, before.MaxStep);
            roots[key] = root;
            bricks += changed.Count;
            nodes += root.Nodes.Length;
        }

        if (trace is not null)
        {
            trace.LocalUpdateTicks += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
        }
        var after = new TreeSnapshot(before.Lattice, before.Layout, roots, before.Revision + 1,
            new TreePublication(_dirty.Count, bricks, nodes, DirtyRoots: _dirty.Count));
        if (trace is not null)
        {
            trace.SnapshotScanTicks += Stopwatch.GetTimestamp() - start;
            trace.GlobalRootsScanned += roots.Count;
        }
        return after;
    }

    private TreeSnapshot PublishIncremental(TreeSnapshot before)
    {
        var trace = Trace;
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var roots = new Dictionary<GridPoint, SiblingTreeRoot>(before.SiblingRoots!);
        if (trace is not null)
        {
            trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;
            trace.DirectoryRootsCopied += roots.Count;
        }

        int copiedGroupsKept = 0;
        var work = new TreeUpdateWork { FirstUnchangedLevel = int.MaxValue, DeepestChangedLevel = -1, DeepestUnchangedLevel = -1 };
        long mask = (1L << before.BrickDepth) - 1;
        foreach (var (key, pending) in _dirty)
        {
            roots.TryGetValue(key, out var prior);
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
            var next = SiblingTreeRoot.Update(prior, edits.AsSpan(0, count), rootMin, before.BrickDepth, before.MaxStep, before.Pages, ref work, trace);
            if (next is null)
                roots.Remove(key);
            else
            {
                roots[key] = next;
                copiedGroupsKept += work.BranchGroupsWritten + work.TerminalGroupsWritten - oldWritten;
            }
            if (trace is not null)
                trace.LocalUpdateTicks += Stopwatch.GetTimestamp() - start;
        }

        // Both representations currently copy the directory and scan root metadata.
        start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var snapshot = new TreeSnapshot(before.Lattice, before.Layout, roots, before.Revision + 1,
            new TreePublication(0, 0, 0, work, DirtyRoots: _dirty.Count), copiedGroupsKept, before.Pages);
        if (trace is not null)
        {
            trace.SnapshotScanTicks += Stopwatch.GetTimestamp() - start;
            trace.GlobalRootsScanned += roots.Count;
        }
        return snapshot;
    }

    private BrickEntry ReadStaged(GridPoint brick)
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
            if (!_incremental && before.PackedRoots!.TryGetValue(key, out var root))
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
