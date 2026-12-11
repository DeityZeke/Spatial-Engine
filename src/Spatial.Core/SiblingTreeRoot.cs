using System.Diagnostics;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal readonly record struct BrickChange(UInt128 Key, GridPoint Brick, BrickEntry Before, BrickEntry After);

// Publishable arrays are owned by one sibling range and never changed after publication.
internal sealed class SiblingTreeRoot(Array group, GridBounds bounds, TreeMemory memory, bool full)
    : ITreeRoot<SiblingCursor>, ITreeRoot<PageCursor>, ITreeRoot<PathCursor>, ITreeRoot<ParentColumnCursor>, ITreeRoot<ParentFieldCursor>,
      ITreeRoot<ColumnPathCursor>, ITreeRoot<UpperPageCursor>, ITreeRoot<TrackedPageCursor<TrackPageGroups>>,
      ITreeRoot<TrackedPageCursor<PageHandoff>>
{
    public Array Group { get; } = group;
    public GridBounds Bounds { get; } = bounds;
    public TreeMemory Memory { get; } = memory;
    public bool HasCompressedPaths => Memory.CompressedPaths != 0;
    public bool Full { get; } = full;
    public SiblingCursor Cursor => new(Group);
    PageCursor ITreeRoot<PageCursor>.Cursor => new(Group);
    PathCursor ITreeRoot<PathCursor>.Cursor => new(Group);
    ParentColumnCursor ITreeRoot<ParentColumnCursor>.Cursor => new(Group);
    ParentFieldCursor ITreeRoot<ParentFieldCursor>.Cursor => new(Group);
    ColumnPathCursor ITreeRoot<ColumnPathCursor>.Cursor => new(Group);
    UpperPageCursor ITreeRoot<UpperPageCursor>.Cursor => new(Group);
    TrackedPageCursor<TrackPageGroups> ITreeRoot<TrackedPageCursor<TrackPageGroups>>.Cursor => new(Group);
    TrackedPageCursor<PageHandoff> ITreeRoot<TrackedPageCursor<PageHandoff>>.Cursor => new(Group);

    public static SiblingTreeRoot? Update(SiblingTreeRoot? before, ReadOnlySpan<BrickChange> edits,
        GridPoint rootMin, int depth, int maxStep, TreePageMode pages, bool compress, ref TreeUpdateWork work,
        TreePublicationTrace? trace, bool awareness = false)
    {
        var previous = before?.Memory ?? default;
        var pageCounts = (work.PageCountDelta, work.PageBranchDelta, work.CompactTerminalDelta, work.AvailabilityByteDelta);
        var pathCounts = (work.OmittedDelta, work.PathCountDelta, work.PathLevelsDelta);
        long priorPrefixDelta = work.PrefixByteDelta;
        bool columnPaths = ParentColumnWriter.UsesPaths(pages);
        bool upperPages = pages == TreePageMode.UpperCompressedPages;
        int resident = previous.ResidentBricks, unavailable = previous.NonresidentBricks;
        long occupied = previous.OccupiedVoxels;
        var bounds = before?.Bounds ?? BrickCoordinates.EmptyBounds;
        bool rescan = false;
        foreach (var edit in edits)
        {
            resident += Resident(edit.After) - Resident(edit.Before);
            unavailable += Unavailable(edit.After) - Unavailable(edit.Before);
            occupied += edit.After.Block.Count - edit.Before.Block.Count;
            var brickBounds = BrickCoordinates.BoundsOf(edit.Brick);
            if (edit.After.Kind != BrickKind.Empty)
                bounds = BrickCoordinates.Union(bounds, brickBounds);
            else if (!rescan)
                rescan = TouchesFace(brickBounds, bounds);
        }

        int terminals = resident + unavailable;
        int oldTerminals = previous.ResidentBricks + previous.NonresidentBricks;
        work.TerminalsChanged += edits.Length;
        if (terminals == 0)
        {
            work.NodesRetired += previous.Nodes + previous.OmittedNodes;
            return null;
        }

        Array group;
        bool full;
        int nodes = previous.Nodes;
        int groups = previous.Groups;
        if (depth == 0)
        {
            group = new[] { edits[0].After };
            full = IsFull(edits[0].After);
            work.TerminalGroupsWritten++;
            work.TerminalSlotsWritten++;
            groups = 1;
        }
        else
        {
            var oldRoot = before is null ? default : upperPages && awareness
                ? UpperPageGroups.Read(before.Group, 0) : before.Cursor.Branch(0);
            int oldCreated = work.NodesCreated, oldRetired = work.NodesRetired;
            int groupDelta = 0;
            var root = upperPages
                ? UpperPageWriter.Update(oldRoot, edits, depth, 0, ref groupDelta, ref work, trace, awareness)
                : columnPaths
                    ? CompressedColumnWriter.Update(oldRoot, edits, depth, pages == TreePageMode.ParentCompressedSingle, 0,
                        ref groupDelta, ref work, awareness)
                    : ParentColumnWriter.Enabled(pages)
                        ? ParentColumnWriter.Update(oldRoot, edits, depth, maxStep, pages, 0, ref groupDelta, ref work)
                        : UpdateBranch(oldRoot, edits, depth, maxStep, pages, compress, 0, ref groupDelta, ref work, trace, out _);
            group = upperPages && awareness ? UpperPageGroups.Root(root) : new[] { root };
            work.BranchGroupsWritten++;
            work.BranchSlotsWritten++;
            nodes += work.NodesCreated - oldCreated - (work.NodesRetired - oldRetired);
            groups += groupDelta;
            if (oldTerminals == 0)
            {
                nodes++;
                groups++;
                work.NodesCreated++;
            }
            full = (!(compress || columnPaths || upperPages) || !PathPrefix.IsEncoded(root)) && root.Full == FanoutMask(Math.Min(depth, maxStep));
        }

        if (rescan)
        {
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            if (upperPages)
                bounds = awareness
                    ? FindBounds<TrackedPageCursor<TrackPageGroups>, SiblingNode>(new(group), rootMin, depth, maxStep, ref work)
                    : FindBounds<UpperPageCursor, SiblingNode>(new(group), rootMin, depth, maxStep, ref work);
            else if (columnPaths)
                bounds = FindBounds<ColumnPathCursor, SiblingNode>(new(group), rootMin, depth, maxStep, ref work);
            else if (ParentColumnWriter.Enabled(pages))
                bounds = FindBounds<ParentColumnCursor, SiblingNode>(new(group), rootMin, depth, maxStep, ref work);
            else if (compress)
                bounds = FindBounds<PathCursor, SiblingNode>(new(group), rootMin, depth, maxStep, ref work);
            else
                bounds = FindBounds<PageCursor, PageBranch>(new(group), rootMin, depth, maxStep, ref work);
            if (trace is not null)
                trace.RootBoundsTicks += Stopwatch.GetTimestamp() - start;
        }

        int pageCount = previous.Pages + work.PageCountDelta - pageCounts.PageCountDelta;
        int pageBranches = previous.PageBranches + work.PageBranchDelta - pageCounts.PageBranchDelta;
        int compactCount = previous.CompactTerminals + work.CompactTerminalDelta - pageCounts.CompactTerminalDelta;
        int availability = previous.AvailabilityBytes + work.AvailabilityByteDelta - pageCounts.AvailabilityByteDelta;
        int omittedDelta = work.OmittedDelta - pathCounts.OmittedDelta;
        nodes -= omittedDelta;
        groups -= omittedDelta;
        long prefixBytes = columnPaths
            ? previous.NodeBytes - (long)previous.Nodes * Unsafe.SizeOf<SiblingNode>() + work.PrefixByteDelta - priorPrefixDelta
            : 0;
        var memory = new TreeMemory(1, nodes, resident, unavailable, occupied,
            (long)(nodes - pageBranches) * Unsafe.SizeOf<SiblingNode>() + 18L * pageBranches + prefixBytes,
            (long)(terminals - compactCount) * Unsafe.SizeOf<BrickEntry>() + compactCount * 8L + availability,
            groups, pageCount, pageBranches, compactCount, availability, previous.OmittedNodes + omittedDelta,
            previous.CompressedPaths + work.PathCountDelta - pathCounts.PathCountDelta,
            previous.PathLogicalLevels + work.PathLevelsDelta - pathCounts.PathLevelsDelta);
        return new SiblingTreeRoot(group, bounds, memory, full);
    }

    internal static SiblingNode UpdatePage(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int remaining,
        int maxStep, bool compact, int level, ref int groupDelta, ref TreeUpdateWork work)
    {
        var prior = previous.Children as TreePage;
        var updated = TreePage.Update(previous, edits, remaining, maxStep, compact, level, ref work);
        var page = updated.Children as TreePage;
        int oldBranches = prior?.Branches ?? 0;
        int newBranches = page?.Branches ?? 0;
        int oldPages = prior is null ? 0 : 1;
        int newPages = page is null ? 0 : 1;
        groupDelta += newBranches + newPages - oldBranches - oldPages;
        work.PageCountDelta += newPages - oldPages;
        work.PageBranchDelta += newBranches - oldBranches;
        work.CompactTerminalDelta += (page?.CompactTerminals ?? 0) - (prior?.CompactTerminals ?? 0);
        work.AvailabilityByteDelta += (page?.AvailabilityBytes ?? 0) - (prior?.AvailabilityBytes ?? 0);
        if (page is not null)
        {
            work.TerminalGroupsWritten += Math.Max(1, newBranches);
            if (newBranches > 0)
                work.BranchGroupsWritten++;
        }
        return updated;
    }

    private static SiblingNode UpdateBranch(SiblingNode previous, ReadOnlySpan<BrickChange> edits,
        int remaining, int maxStep, TreePageMode pages, bool compress, int level, ref int groupDelta, ref TreeUpdateWork work,
        TreePublicationTrace? trace, out bool fullChanged)
    {
        int step = Math.Min(remaining, maxStep);
        int shift = remaining - step;
        int keyCount = 1 << (3 * step);
        uint keyMask = (uint)(keyCount - 1);
        ulong fullMask = FanoutMask(step);
        int pageLevels = pages switch { TreePageMode.None => 0, TreePageMode.OneLevel => 1, _ => 2 };
        if (remaining <= pageLevels * maxStep)
        {
            var updated = UpdatePage(previous, edits, remaining, maxStep, pages != TreePageMode.TwoLevelsEntries,
                level, ref groupDelta, ref work);
            fullChanged = FullChanged(previous.Full, updated.Full, fullMask);
            return updated;
        }
        work.PathsVisited++;
        if (shift == 0)
        {
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            ulong nextPresence = previous.Presence;
            ulong nextFull = previous.Full;
            foreach (var edit in edits)
            {
                ulong bit = 1UL << KeyAt(edit.Key, shift, keyMask);
                UpdateBit(ref nextPresence, bit, edit.After.Kind != BrickKind.Empty);
                UpdateBit(ref nextFull, bit, IsFull(edit.After));
            }
            fullChanged = FullChanged(previous.Full, nextFull, fullMask);
            RecordSummary(previous, nextPresence, nextFull, level, ref work);
            if (trace is not null)
                trace.SummaryTicks += Stopwatch.GetTimestamp() - start;

            var entries = new BrickEntry[BitOperations.PopCount(nextPresence)];
            var oldEntries = previous.Children as BrickEntry[];
            int editIndex = 0, index = 0;
            for (ulong bits = nextPresence; bits != 0; bits &= bits - 1)
            {
                int key = BitOperations.TrailingZeroCount(bits);
                ulong bit = 1UL << key;
                while (editIndex < edits.Length && KeyAt(edits[editIndex].Key, shift, keyMask) < key)
                    editIndex++;
                entries[index++] = editIndex < edits.Length && KeyAt(edits[editIndex].Key, shift, keyMask) == key
                    ? edits[editIndex].After
                    : oldEntries![TreeReadStorage.Rank(previous.Presence, bit)];
            }

            if (entries.Length != 0)
            {
                work.TerminalGroupsWritten++;
                work.TerminalSlotsWritten += entries.Length;
            }
            AdjustGroups(previous.Presence, nextPresence, ref groupDelta);
            return new SiblingNode(nextPresence, nextFull, entries);
        }

        // Expose the touched head of a previous path. Its suffix stays a descriptor value
        // and points to the same immutable endpoint until a recursive edit needs it.
        SiblingNode? virtualChild = null;
        if (compress && PathPrefix.IsEncoded(previous))
        {
            var prefix = PathPrefix.Decode(previous);
            virtualChild = prefix.ExposeHead(previous, step, maxStep, ref work, out previous);
        }

        ulong possible = previous.Presence;
        foreach (var edit in edits)
            possible |= 1UL << KeyAt(edit.Key, shift, keyMask);
        var children = new SiblingNode[BitOperations.PopCount(possible)];
        var oldChildren = previous.Children as SiblingNode[];
        ulong presence = previous.Presence, full = previous.Full;
        int first = 0, written = 0;
        for (ulong bits = possible; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bool existed = (previous.Presence & bit) != 0;
            var child = existed ? virtualChild ?? oldChildren![TreeReadStorage.Rank(previous.Presence, bit)] : default;
            int end = first;
            while (end < edits.Length && KeyAt(edits[end].Key, shift, keyMask) == key)
                end++;

            if (end != first)
            {
                var updated = UpdateBranch(child, edits[first..end], shift, maxStep, pages, compress, level + step, ref groupDelta, ref work,
                    trace, out bool childFullChanged);
                long start = trace is null ? 0 : Stopwatch.GetTimestamp();
                bool exists = updated.Presence != 0;
                if (exists != existed)
                {
                    if (exists)
                        work.NodesCreated++;
                    else
                        work.NodesRetired++;
                    UpdateBit(ref presence, bit, exists);
                }
                if (childFullChanged)
                    full ^= bit;
                if (trace is not null)
                    trace.SummaryTicks += Stopwatch.GetTimestamp() - start;
                child = updated;
            }

            if (child.Presence != 0)
                children[written++] = child;
            first = end;
        }

        work.BranchSlotsWritten += written;
        AdjustGroups(previous.Presence, presence, ref groupDelta);
        long summaryStart = trace is null ? 0 : Stopwatch.GetTimestamp();
        fullChanged = FullChanged(previous.Full, full, fullMask);
        RecordSummary(previous, presence, full, level, ref work);
        if (trace is not null)
            trace.SummaryTicks += Stopwatch.GetTimestamp() - summaryStart;
        if (compress)
        {
            if (virtualChild.HasValue && written > 1)
                work.PathSplits++;
            if (written == 1 && TryMerge(presence, children[0], step, shift, maxStep, ref work, out var path))
                return path;
        }
        if (written != children.Length)
        {
            Array.Resize(ref children, written);
            work.BranchSlotsWritten += written;
        }
        if (written != 0)
            work.BranchGroupsWritten++;
        return new SiblingNode(presence, full, children);
    }

    internal static bool TryMerge(ulong presence, SiblingNode child, int step, int remaining, int maxStep,
        ref TreeUpdateWork work, out SiblingNode path)
    {
        bool encoded = PathPrefix.IsEncoded(child);
        if (!encoded && (child.Presence & (child.Presence - 1)) != 0)
        {
            path = default;
            return false;
        }

        var tail = encoded ? PathPrefix.Decode(child) : PathPrefix.Single(
            BitOperations.TrailingZeroCount(child.Presence), Math.Min(remaining, maxStep), child.Full != 0);
        var merged = tail.Prepend(BitOperations.TrailingZeroCount(presence), step);
        work.OmittedDelta++;
        work.PathCountDelta += encoded ? 0 : 1;
        work.PathLevelsDelta += merged.Length - (encoded ? tail.Length : 0);
        work.PathMerges++;
        path = merged.Encode(child.Children);
        return true;
    }

    internal static void AdjustGroups(ulong before, ulong after, ref int delta)
    {
        if (before == 0 && after != 0)
            delta++;
        else if (before != 0 && after == 0)
            delta--;
    }

    internal static void RecordSummary(SiblingNode before, ulong presence, ulong full, int level, ref TreeUpdateWork work)
    {
        if (presence != before.Presence || full != before.Full)
        {
            work.ChangedMasks++;
            work.DeepestChangedLevel = Math.Max(work.DeepestChangedLevel, level);
        }
        else
        {
            work.UnchangedMasks++;
            work.FirstUnchangedLevel = Math.Min(work.FirstUnchangedLevel, level);
            work.DeepestUnchangedLevel = Math.Max(work.DeepestUnchangedLevel, level);
        }
    }

    private static bool FullChanged(ulong before, ulong after, ulong mask) =>
        before != after && (before == mask) != (after == mask);

    private static int KeyAt(UInt128 key, int shift, uint mask) => (int)(key >> (shift * 3) & mask);
    internal static ulong FanoutMask(int step) => ulong.MaxValue >> (64 - (1 << (step * 3)));
    private static int Resident(BrickEntry entry) => entry.Kind == BrickKind.Resident ? 1 : 0;
    private static int Unavailable(BrickEntry entry) => entry.Nonresident ? 1 : 0;
    private static bool IsFull(BrickEntry entry) => entry.Kind == BrickKind.Resident && entry.Block.IsFull;

    internal static void UpdateBit(ref ulong mask, ulong bit, bool set)
    {
        if (set)
            mask |= bit;
        else
            mask &= ~bit;
    }

    private static bool TouchesFace(GridBounds brick, GridBounds root) =>
        brick.Min.X == root.Min.X || brick.Min.Y == root.Min.Y || brick.Min.Z == root.Min.Z
        || brick.Max.X == root.Max.X || brick.Max.Y == root.Max.Y || brick.Max.Z == root.Max.Z;

    private static GridBounds FindBounds<TCursor, TBranch>(TCursor cursor, GridPoint min, int depth, int maxStep, ref TreeUpdateWork work)
        where TCursor : struct, ITreeCursor<TCursor, TBranch> where TBranch : struct, ITreeBranch =>
        new(new GridPoint(FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 0, false, long.MaxValue, ref work) * 4,
                FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 1, false, long.MaxValue, ref work) * 4,
                FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 2, false, long.MaxValue, ref work) * 4),
            new GridPoint((FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 0, true, long.MinValue, ref work) + 1) * 4,
                (FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 1, true, long.MinValue, ref work) + 1) * 4,
                (FindEdge<TCursor, TBranch>(cursor, 0, min, depth, maxStep, 2, true, long.MinValue, ref work) + 1) * 4));

    private static long FindEdge<TCursor, TBranch>(TCursor cursor, int index, GridPoint min, int remaining, int maxStep,
        int axis, bool high, long best, ref TreeUpdateWork work)
        where TCursor : struct, ITreeCursor<TCursor, TBranch> where TBranch : struct, ITreeBranch
    {
        long start = axis switch { 0 => min.X, 1 => min.Y, _ => min.Z };
        long edge = high ? start + (1L << remaining) - 1 : start;
        if (high ? edge <= best : edge >= best)
            return best;
        if (remaining == 0)
            return edge;

        if (TCursor.HasPageSeam && remaining <= UpperPageWriter.PageSpan)
            return FindEdge<PageCursor, PageBranch>(cursor.AsPageCursor(), index, min, remaining, maxStep, axis, high, best, ref work);
        work.BoundsNodesVisited++;
        int shift = remaining - Math.Min(remaining, maxStep);
        if (TCursor.HasPaths && cursor.TryPath(index, out var prefix, out var endpoint))
            return FindEdge<TCursor, TBranch>(endpoint, 0, prefix.Descendant(min, remaining, prefix.Length),
                remaining - prefix.Length, maxStep, axis, high, best, ref work);
        var node = cursor.Branch(index);
        ulong bits = node.Presence;
        while (bits != 0 && best != edge)
        {
            int key = high ? BitOperations.Log2(bits) : BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            var child = cursor.Child(node, TreeReadStorage.Rank(node.Presence, bit), out int childIndex);
            best = FindEdge<TCursor, TBranch>(child, childIndex,
                TreeCoordinates.ChildMin(min, key, shift), shift, maxStep, axis, high, best, ref work);
            bits &= ~bit;
        }
        return best;
    }
}

internal struct TreeUpdateWork
{
    public int TerminalsChanged, PathsVisited, BranchGroupsWritten, TerminalGroupsWritten, BranchSlotsWritten,
        TerminalSlotsWritten, ChangedMasks, UnchangedMasks, NodesCreated, NodesRetired, BoundsNodesVisited,
        FirstUnchangedLevel, DeepestUnchangedLevel, DeepestChangedLevel,
        PagesWritten, PageArraysReused, PageCountDelta, PageBranchDelta, CompactTerminalDelta, AvailabilityByteDelta;
    public long PageBytesWritten;
    public int OmittedDelta, PathCountDelta, PathLevelsDelta, PathSplits, PathMerges;
    public long PrefixByteDelta;
    public int VirtualHeadsExpanded, ScratchBranchSlots, PagePrefixBindings;
}
