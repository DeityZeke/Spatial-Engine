using System.Numerics;
using System.Runtime.InteropServices;

namespace SpatialLab;

// Only groups containing a compressed child carry the side array. Word zero selects packed
// ranks; each selected rank uses the same two prefix words as a compressed sibling slot.
// The ordinary columns keep immediate logical masks, and each link stays in its original rank.
internal sealed class PathColumns(ulong[] masks, object[] links, ulong[] words) : ParentColumns(masks, null, links, false, true)
{
    public long PrefixBytes => words.Length * sizeof(ulong);

    public bool TryReadPath(int rank, out SiblingNode slot)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)rank, (uint)Count);
        ulong bit = 1UL << rank;
        if ((words[0] & bit) == 0)
        {
            slot = default;
            return false;
        }
        int i = 1 + 2 * TreeReadStorage.Rank(words[0], bit);
        slot = new(words[i], words[i + 1], ReadLink(rank));
        return true;
    }

    public SiblingNode ReadSlot(int rank) => TryReadPath(rank, out var slot) ? slot : Read(rank);

    public void AccountPaths(SnapshotAccounting accounting) => accounting.ColumnPaths(words);

    public static ParentColumns Create(Span<SiblingNode> nodes, ParentColumns? prior, ref TreeUpdateWork work, bool awareness)
    {
        ulong ranks = 0;
        bool descendant = false;
        for (int i = 0; i < nodes.Length; i++)
            if (PathPrefix.IsEncoded(nodes[i]))
                ranks |= 1UL << i;
            else if (awareness && !descendant)
                descendant = nodes[i].Children is ParentColumns { ContainsCompression: true };
        if (ranks == 0)
            return ParentColumns.Create(nodes, TreePageMode.ParentPacked, prior, ref work, containsCompression: descendant);

        var oldWords = (prior as PathColumns)?.Words;
        bool reuse = oldWords is not null && oldWords[0] == ranks;
        if (reuse)
        {
            int offset = 1;
            for (ulong bits = ranks; bits != 0; bits &= bits - 1)
            {
                var slot = nodes[BitOperations.TrailingZeroCount(bits)];
                reuse &= oldWords![offset++] == slot.Presence;
                reuse &= oldWords[offset++] == slot.Full;
            }
        }

        var prefixes = reuse ? oldWords! : new ulong[1 + 2 * BitOperations.PopCount(ranks)];
        if (!reuse)
            prefixes[0] = ranks;
        int next = 1;
        for (ulong bits = ranks; bits != 0; bits &= bits - 1)
        {
            ref var slot = ref nodes[BitOperations.TrailingZeroCount(bits)];
            if (!reuse)
            {
                prefixes[next++] = slot.Presence;
                prefixes[next++] = slot.Full;
            }
            slot = new(PathPrefix.Decode(slot).HeadBit(CompressedColumnWriter.Step), 0, slot.Children);
        }
        long bytes = prefixes.Length * sizeof(ulong);
        work.PrefixByteDelta += bytes;
        if (reuse)
            work.PageArraysReused++;
        else
            work.PageBytesWritten += bytes;
        return ParentColumns.Create(nodes, TreePageMode.ParentPacked, prior, ref work, prefixes);
    }

    private ulong[] Words => words;
}

internal readonly record struct ColumnPathCursor(object Group) : ITreeCursor<ColumnPathCursor, SiblingNode>
{
    public static bool HasPaths => true;

    public bool TryPath(int index, out PathPrefix prefix, out ColumnPathCursor endpoint)
    {
        SiblingNode slot = default;
        bool found = Group switch
        {
            PathColumns paths => paths.TryReadPath(index, out slot),
            SiblingNode[] root => PathPrefix.IsEncoded(slot = root[index]),
            _ => false
        };
        prefix = found ? PathPrefix.Decode(slot) : default;
        endpoint = found ? new(slot.Children) : default;
        return found;
    }

    public SiblingNode Branch(int index) => Group is ParentColumns columns ? columns.Read(index) : ((SiblingNode[])Group)[index];
    public BrickEntry Terminal(int index) => new ParentFieldCursor(Group).Terminal(index);

    public ColumnPathCursor Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new(branch.Children);
    }

    public static BrickEntry Find(Array root, GridPoint brick, int remaining) => Find<int>(root, brick, remaining);
    public static BrickEntry FindWithHandoffs(Array root, GridPoint brick, int remaining) => Find<ColumnHandoff>(root, brick, remaining);

    private static BrickEntry Find<TPolicy>(Array root, GridPoint brick, int remaining) where TPolicy : struct
    {
        var cursor = new ColumnPathCursor(root);
        int index = 0;
        while (remaining != 0)
        {
            if (typeof(TPolicy) == typeof(ColumnHandoff) && cursor.Group is ParentColumns { ContainsCompression: false } ordinary)
                return ParentFieldCursor.Find(ordinary, brick, remaining, CompressedColumnWriter.Step, index);
            if (cursor.TryPath(index, out var prefix, out var endpoint))
            {
                if (!prefix.Contains(brick, remaining))
                    return default;
                remaining -= prefix.Length;
                cursor = endpoint;
                index = 0;
                continue;
            }

            int step = Math.Min(remaining, CompressedColumnWriter.Step);
            remaining -= step;
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, step);
            ulong presence;
            if (cursor.Group is ParentColumns columns)
            {
                presence = columns.ReadPresence(index);
                if ((presence & bit) == 0)
                    return default;
                cursor = new(columns.ReadLink(index));
            }
            else
            {
                ref readonly var row = ref ((SiblingNode[])cursor.Group)[index];
                presence = row.Presence;
                if ((presence & bit) == 0)
                    return default;
                cursor = new(row.Children);
            }
            index = TreeReadStorage.Rank(presence, bit);
        }
        return cursor.Terminal(index);
    }
}

internal readonly struct ColumnHandoff;

internal static class CompressedColumnWriter
{
    internal const int Step = 2;

    // Ordered edits expose one logical prefix head at a time. A unary scratch slot is
    // local, so successful re-condensation publishes no intermediate column group.
    public static SiblingNode Update(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int remaining,
        bool singleton, int level, ref int groups, ref TreeUpdateWork work, bool awareness = false)
    {
        int step = Math.Min(remaining, Step), shift = remaining - step;
        uint mask = (uint)((1 << (3 * step)) - 1);
        work.PathsVisited++;
        if (shift == 0)
            return ParentColumnWriter.UpdateTerminal(previous, edits, mask, singleton, level, ref groups, ref work);

        SiblingNode? virtualChild = null;
        ParentColumns? old = null;
        if (PathPrefix.IsEncoded(previous))
        {
            var prefix = PathPrefix.Decode(previous);
            virtualChild = prefix.ExposeHead(previous, step, Step, ref work, out previous);
            work.VirtualHeadsExpanded++;
        }
        else
        {
            old = previous.Children as ParentColumns;
            if (old is PathColumns paths)
                work.PrefixByteDelta -= paths.PrefixBytes;
        }

        ulong possible = previous.Presence;
        foreach (var edit in edits)
            possible |= 1UL << ParentColumnWriter.Key(edit, shift, mask);
        int capacity = BitOperations.PopCount(possible);
        if (capacity > 1)
            work.ScratchBranchSlots += capacity;
        SiblingNode one = default;
        Span<SiblingNode> slots = capacity <= 1
            ? MemoryMarshal.CreateSpan(ref one, capacity)
            : new SiblingNode[capacity];
        ulong presence = previous.Presence, full = previous.Full;
        ulong childMask = SiblingTreeRoot.FanoutMask(Math.Min(shift, Step));
        int first = 0, written = 0;
        for (ulong bits = possible; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bool existed = (previous.Presence & bit) != 0;
            var child = existed ? virtualChild ?? ReadSlot(old!, TreeReadStorage.Rank(previous.Presence, bit)) : default;
            int end = first;
            while (end < edits.Length && ParentColumnWriter.Key(edits[end], shift, mask) == key)
                end++;
            if (end != first)
            {
                child = Update(child, edits[first..end], shift, singleton, level + step, ref groups, ref work, awareness);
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
                slots[written++] = child;
            first = end;
        }

        ParentColumnWriter.Adjust(previous.Presence, presence, level, ref groups, ref work, previous, full);
        if (written == 0)
            return default;
        if (virtualChild.HasValue && written > 1)
            work.PathSplits++;
        if (written == 1 && SiblingTreeRoot.TryMerge(presence, slots[0], step, shift, Step, ref work, out var path))
            return path;

        work.BranchGroupsWritten++;
        work.BranchSlotsWritten += written;
        return new SiblingNode(presence, full, PathColumns.Create(slots[..written], old, ref work, awareness));
    }

    private static SiblingNode ReadSlot(ParentColumns columns, int rank) =>
        columns is PathColumns paths ? paths.ReadSlot(rank) : columns.Read(rank);
}
