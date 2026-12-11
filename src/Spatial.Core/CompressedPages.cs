using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.CompilerServices;

namespace SpatialLab;

// A prefix owns the existing single-slot seam group. The seam row names its page,
// and its index is distinct from all branch and terminal offsets inside that page.
internal readonly struct CompactPageEntrance
{
    internal const int Entry = 0;

    public CompactPageEntrance(SiblingNode[] group, int index)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(index, Entry);
        if (group.Length != 1 || group[index].Children is not TreePage page
            || page.Branches == 0 || page.Branches != BitOperations.PopCount(group[index].Presence)
            || (group[index].Full & ~group[index].Presence) != 0
            || page.CompactTerminals != page.Terminals)
            throw new ArgumentException("A compressed page entrance requires one compact two-level page seam.", nameof(group));
        Group = group;
        Page = page;
    }

    public SiblingNode[] Group { get; }
    public TreePage Page { get; }
}

internal readonly record struct UpperPageCursor(Array Group) : ITreeCursor<UpperPageCursor, SiblingNode>
{
    public static bool HasPaths => true;
    public static bool HasPageSeam => true;
    public PageCursor AsPageCursor() => new(Group);

    public bool TryPath(int index, out PathPrefix prefix, out UpperPageCursor endpoint)
    {
        var slot = Branch(index);
        bool encoded = PathPrefix.IsEncoded(slot);
        prefix = encoded ? PathPrefix.Decode(slot) : default;
        endpoint = encoded ? new((SiblingNode[])slot.Children) : default;
        return encoded;
    }

    public SiblingNode Branch(int index) => ((SiblingNode[])Group)[index];
    public BrickEntry Terminal(int index) => ((BrickEntry[])Group)[index];
    public UpperPageCursor Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new((SiblingNode[])branch.Children);
    }
}

internal enum CompressionAwareness { Disabled, Track, Handoff }

internal readonly record struct MixedSiblingNode(SiblingNode Row);

internal static class UpperPageGroups
{
    public static bool ContainsCompression(SiblingNode row) => PathPrefix.IsEncoded(row) || row.Children is MixedSiblingNode[];
    public static SiblingNode Read(Array group, int rank) => group is MixedSiblingNode[] mixed ? mixed[rank].Row : ((SiblingNode[])group)[rank];
    public static Array Root(SiblingNode row) => ContainsCompression(row) ? new MixedSiblingNode[] { new(row) } : new[] { row };
}

internal readonly record struct TrackedPageCursor<TPolicy>(Array Group) : ITreeCursor<TrackedPageCursor<TPolicy>, SiblingNode>
    where TPolicy : struct
{
    public static bool HasPaths => true;
    public static bool HasPageSeam => true;
    public static bool HasSubtreeHandoff => typeof(TPolicy) == typeof(PageHandoff);
    public bool HasOrdinaryPageBacking => Group is SiblingNode[];
    public PageCursor AsPageCursor() => new(Group);

    public SiblingNode Branch(int index) => HasSubtreeHandoff
        ? ((MixedSiblingNode[])Group)[index].Row : UpperPageGroups.Read(Group, index);
    public BrickEntry Terminal(int index) => ((BrickEntry[])Group)[index];
    public TrackedPageCursor<TPolicy> Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new((Array)branch.Children);
    }

    public bool TryPath(int index, out PathPrefix prefix, out TrackedPageCursor<TPolicy> endpoint)
    {
        var row = Branch(index);
        bool encoded = PathPrefix.IsEncoded(row);
        prefix = encoded ? PathPrefix.Decode(row) : default;
        endpoint = encoded ? new((SiblingNode[])row.Children) : default;
        return encoded;
    }
}

internal readonly struct PageHandoff;
internal readonly struct TrackPageGroups;
internal readonly struct UntrackedPageGroups;

internal static class UpperPageWriter
{
    private const int Step = 2;
    public const int PageSpan = 2 * Step;

    public static SiblingNode Update(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int remaining, int level,
        ref int groups, ref TreeUpdateWork work, TreePublicationTrace? trace, bool awareness = false) => awareness
        ? Update<TrackPageGroups>(previous, edits, remaining, level, ref groups, ref work, trace)
        : Update<UntrackedPageGroups>(previous, edits, remaining, level, ref groups, ref work, trace);

    private static SiblingNode Update<TPolicy>(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int remaining, int level,
        ref int groups, ref TreeUpdateWork work, TreePublicationTrace? trace) where TPolicy : struct
    {
        bool tracked = typeof(TPolicy) == typeof(TrackPageGroups);
        if (remaining <= PageSpan)
            return SiblingTreeRoot.UpdatePage(previous, edits, remaining, Step, compact: true, level, ref groups, ref work);

        int shift = remaining - Step;
        const uint keyMask = 63;
        work.PathsVisited++;
        SiblingNode? virtualChild = null;
        if (PathPrefix.IsEncoded(previous))
        {
            var prefix = PathPrefix.Decode(previous);
            virtualChild = prefix.ExposeHead(previous, Step, Step, ref work, out previous);
            work.VirtualHeadsExpanded++;
        }

        ulong possible = previous.Presence;
        foreach (var edit in edits)
            possible |= 1UL << ParentColumnWriter.Key(edit, shift, keyMask);
        int capacity = BitOperations.PopCount(possible);
        var old = previous.Children as Array;
        SiblingNode one = default;
        SiblingNode[]? array = !tracked && capacity > 1 ? new SiblingNode[capacity] : null;
        UpperBranchScratch scratch = default;
        if (array is not null)
            work.ScratchBranchSlots += capacity;
        Span<SiblingNode> children = array is not null ? array
            : tracked ? scratch : MemoryMarshal.CreateSpan(ref one, 1);
        ulong presence = previous.Presence, full = previous.Full;
        ulong childMask = SiblingTreeRoot.FanoutMask(Step);
        bool containsCompression = false;
        int first = 0, written = 0;
        for (ulong bits = possible; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bool existed = (previous.Presence & bit) != 0;
            int rank = existed ? TreeReadStorage.Rank(previous.Presence, bit) : 0;
            var child = existed ? virtualChild ?? (tracked ? UpperPageGroups.Read(old!, rank) : ((SiblingNode[])old!)[rank]) : default;
            int end = first;
            while (end < edits.Length && ParentColumnWriter.Key(edits[end], shift, keyMask) == key)
                end++;
            if (end != first)
            {
                child = Update<TPolicy>(child, edits[first..end], shift, level + Step, ref groups, ref work, trace);
                bool exists = child.Presence != 0;
                if (exists != existed)
                {
                    work.NodesCreated += exists ? 1 : 0;
                    work.NodesRetired += exists ? 0 : 1;
                    SiblingTreeRoot.UpdateBit(ref presence, bit, exists);
                }
                SiblingTreeRoot.UpdateBit(ref full, bit, child.Full == childMask);
            }
            if (child.Presence != 0)
            {
                children[written++] = child;
                if (tracked)
                    containsCompression |= UpperPageGroups.ContainsCompression(child);
            }
            first = end;
        }

        SiblingTreeRoot.AdjustGroups(previous.Presence, presence, ref groups);
        long start = trace is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        SiblingTreeRoot.RecordSummary(previous, presence, full, level, ref work);
        if (trace is not null)
            trace.SummaryTicks += System.Diagnostics.Stopwatch.GetTimestamp() - start;
        if (written == 0)
            return default;
        if (virtualChild.HasValue && written > 1)
            work.PathSplits++;
        if (written == 1 && CanMerge(children[0], shift))
        {
            var child = children[0];
            if (!PathPrefix.IsEncoded(child))
            {
                _ = new CompactPageEntrance((SiblingNode[])child.Children, CompactPageEntrance.Entry);
                work.PagePrefixBindings++;
            }
            if (SiblingTreeRoot.TryMerge(presence, child, Step, shift, Step, ref work, out var path))
                return path;
        }

        work.BranchGroupsWritten++;
        work.BranchSlotsWritten += written;
        if (tracked && containsCompression)
        {
            var mixed = new MixedSiblingNode[written];
            for (int i = 0; i < written; i++)
                mixed[i] = new(children[i]);
            return new SiblingNode(presence, full, mixed);
        }
        return new SiblingNode(presence, full, array is not null && written == capacity ? array : children[..written].ToArray());
    }

    [InlineArray(64)]
    private struct UpperBranchScratch
    {
        private SiblingNode _first;
    }

    private static bool CanMerge(SiblingNode child, int childDepth) =>
        PathPrefix.IsEncoded(child) ||
        (childDepth > PageSpan && childDepth - Step <= PageSpan && BitOperations.IsPow2(child.Presence));
}
