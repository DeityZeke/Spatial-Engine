using System.Numerics;

namespace SpatialLab;

// Packed siblings carry no child coordinates. Parent presence supplies logical identity.
// References stay in a managed array independently of the numeric encoding.
internal class ParentColumns
{
    private readonly ulong[] _presence;
    private readonly ulong[]? _full;
    private readonly object[] _children;
    private readonly bool _tiled;

    private protected ParentColumns(ulong[] presence, ulong[]? full, object[] children, bool tiled, bool containsCompression)
    {
        _presence = presence;
        _full = full;
        _children = children;
        _tiled = tiled;
        ContainsCompression = containsCompression;
    }

    public int Count => _children.Length;
    public bool ContainsCompression { get; }
    public object PresenceBacking => _presence;
    public object FullBacking => _full ?? _presence;
    public ReadOnlySpan<ulong> Presence => _tiled ? default : _presence.AsSpan(0, Count);
    public ReadOnlySpan<ulong> Full => _tiled ? default : _full is { } separate ? separate : _presence.AsSpan(Count, Count);
    public ReadOnlySpan<object> Children => _children;

    public void CopyMasks(Span<ulong> presence, Span<ulong> full)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(presence.Length, Count);
        ArgumentOutOfRangeException.ThrowIfLessThan(full.Length, Count);
        if (!_tiled)
        {
            Presence.CopyTo(presence);
            Full.CopyTo(full);
            return;
        }
        for (int rank = 0; rank < Count; rank++)
        {
            var branch = Read(rank);
            presence[rank] = branch.Presence;
            full[rank] = branch.Full;
        }
    }

    public SiblingNode Read(int rank)
    {
        var child = _children[rank];
        if (_full is { } separate)
            return new(_presence[rank], separate[rank], child);
        int position = NumericOffset(rank, Count, _tiled, out int stride);
        return new(_presence[position], _presence[position + stride], child);
    }

    internal ulong ReadPresence(int rank) => _presence[_tiled ? rank + (rank & ~3) : rank];

    internal ulong ReadFull(int rank)
    {
        if (_full is { } separate)
            return separate[rank];
        int offset = NumericOffset(rank, Count, _tiled, out int stride);
        return _presence[offset + stride];
    }

    internal object ReadLink(int rank) => _children[rank];

    public int CountPreparedMasks(bool both)
    {
        int total = 0;
        if (_tiled)
        {
            int offset = 0;
            for (int remaining = Count; remaining != 0;)
            {
                int width = Math.Min(remaining, 4);
                foreach (ulong mask in _presence.AsSpan(offset, both ? width * 2 : width))
                    total += BitOperations.PopCount(mask);
                offset += width * 2;
                remaining -= width;
            }
            return total;
        }
        foreach (ulong mask in Presence)
            total += BitOperations.PopCount(mask);
        if (both)
            foreach (ulong mask in Full)
                total += BitOperations.PopCount(mask);
        return total;
    }

    private static int NumericOffset(int rank, int count, bool tiled, out int stride)
    {
        if (!tiled)
        {
            stride = count;
            return rank;
        }
        int tile = rank & ~3;
        stride = Math.Min(count - tile, 4);
        return rank + tile;
    }

    public static ParentColumns Create(ReadOnlySpan<SiblingNode> nodes, TreePageMode mode, ParentColumns? prior,
        ref TreeUpdateWork work, ulong[]? paths = null, bool containsCompression = false)
    {
        int count = nodes.Length;
        bool separate = mode == TreePageMode.ParentSeparate;
        bool tiled = mode == TreePageMode.ParentTiled;
        bool samePresence = prior?.Count == count;
        bool sameFull = samePresence;
        bool sameReferences = samePresence;
        if (samePresence)
            for (int i = 0; i < count; i++)
            {
                var old = prior!.Read(i);
                samePresence &= nodes[i].Presence == old.Presence;
                sameFull &= nodes[i].Full == old.Full;
                sameReferences &= ReferenceEquals(nodes[i].Children, old.Children);
            }
        if (!separate)
            samePresence &= sameFull;

        ulong[] presence = samePresence ? prior!._presence : new ulong[separate ? count : count * 2];
        ulong[]? full = separate ? sameFull ? prior!._full : new ulong[count] : null;
        object[] children = sameReferences ? prior!._children : new object[count];
        for (int i = 0; i < count; i++)
        {
            int offset = NumericOffset(i, count, tiled, out int stride);
            if (!samePresence)
                presence[offset] = nodes[i].Presence;
            if (separate && !sameFull)
                full![i] = nodes[i].Full;
            else if (!separate && !samePresence)
                presence[offset + stride] = nodes[i].Full;
            if (!sameReferences)
                children[i] = nodes[i].Children;
        }

        work.PageArraysReused += (samePresence ? 1 : 0) + (separate && sameFull ? 1 : 0) + (sameReferences ? 1 : 0);
        work.PageBytesWritten += (samePresence ? 0 : presence.Length * 8) + (separate && !sameFull ? count * 8 : 0)
            + (sameReferences ? 0 : count * IntPtr.Size);
        return paths is null ? new ParentColumns(presence, full, children, tiled, containsCompression) : new PathColumns(presence, children, paths);
    }

    public void Account(SnapshotAccounting accounting)
    {
        accounting.ParentColumns(_presence, _full, _children);
        foreach (var child in _children)
            accounting.Group(child);
    }
}

internal readonly record struct ParentColumnCursor(object Group) : ITreeCursor<ParentColumnCursor, SiblingNode>
{
    public SiblingNode Branch(int index) => Group is ParentColumns columns ? columns.Read(index) : ((SiblingNode[])Group)[index];
    public BrickEntry Terminal(int index) => Group is ulong[] words ? ReadTerminal(words, index) : ((BrickEntry[])Group)[index];

    public static BrickEntry ReadTerminal(ulong[] words, int index) => (words[0] & (1UL << index)) != 0
        ? new BrickEntry(BrickKind.Nonresident, default)
        : new BrickEntry(BrickKind.Resident, new SpatialBlock64(words[index + 1]));

    public ParentColumnCursor Child(SiblingNode branch, int rank, out int index)
    {
        index = rank;
        return new ParentColumnCursor(branch.Children);
    }
}

// Optional hybrid leaf group with one present resident brick. Its parent's presence fixes rank zero.
internal sealed class SingleResidentTerminal(SpatialBlock64 block)
{
    public SpatialBlock64 Block { get; } = block;
}

internal readonly record struct ParentFieldBranch(ulong Presence, object Backing, int Index) : ITreeBranch
{
    public ulong Full => Backing is ParentColumns columns ? columns.ReadFull(Index) : ((SiblingNode[])Backing)[Index].Full;
    internal object Link => Backing is ParentColumns columns ? columns.ReadLink(Index) : ((SiblingNode[])Backing)[Index].Children;
}

// The ordinary traversals still decide proofs and charge work. This cursor defers the
// full mask and the link until the traversal has evidence that it needs those fields.
internal readonly record struct ParentFieldCursor(object Group) : ITreeCursor<ParentFieldCursor, ParentFieldBranch>
{
    public static bool UsesDirectFields => true;

    internal static ulong Presence(object group, int index) => group is SiblingNode[] rows
        ? rows[index].Presence : ((ParentColumns)group).ReadPresence(index);

    public ParentFieldBranch Branch(int index) => new(Presence(Group, index), Group, index);
    public BrickEntry Terminal(int index)
    {
        if (Group is not SingleResidentTerminal single)
            return new ParentColumnCursor(Group).Terminal(index);
        ArgumentOutOfRangeException.ThrowIfNotEqual(index, 0);
        return new BrickEntry(BrickKind.Resident, single.Block);
    }
    public ParentFieldCursor Child(ParentFieldBranch branch, int rank, out int index)
    {
        index = rank;
        return new ParentFieldCursor(branch.Link);
    }

    public static BrickEntry Find(object group, GridPoint brick, int remaining, int maxStep, int index = 0)
    {
        while (remaining != 0)
        {
            int step = Math.Min(remaining, maxStep);
            remaining -= step;
            ulong bit = 1UL << TreeCoordinates.Key(brick, remaining, step);
            ulong present;
            if (group is SiblingNode[] rows)
            {
                ref readonly var row = ref rows[index];
                present = row.Presence;
                if ((present & bit) == 0)
                    return default;
                group = row.Children;
            }
            else
            {
                var columns = (ParentColumns)group;
                present = columns.ReadPresence(index);
                if ((present & bit) == 0)
                    return default;
                group = columns.ReadLink(index);
            }
            index = TreeReadStorage.Rank(present, bit);
        }
        return new ParentFieldCursor(group).Terminal(index);
    }
}

internal static class ParentColumnWriter
{
    public static bool Enabled(TreePageMode mode) => mode is >= TreePageMode.ParentSeparate and <= TreePageMode.ParentCompressedSingle;
    public static bool UsesFieldTraversal(TreePageMode mode) => mode is >= TreePageMode.ParentPackedFields and <= TreePageMode.ParentHybridSingle;
    public static bool UsesDirectPoints(TreePageMode mode) => mode is >= TreePageMode.ParentPackedFields and <= TreePageMode.ParentCompressedSingle;
    public static bool UsesPaths(TreePageMode mode) => mode is TreePageMode.ParentCompressed or TreePageMode.ParentCompressedSingle;

    public static TreePageMode Layout(TreePageMode mode) => mode switch
    {
        TreePageMode.ParentPackedFields or TreePageMode.ParentPackedPoints => TreePageMode.ParentPacked,
        TreePageMode.ParentTiledFields => TreePageMode.ParentTiled,
        TreePageMode.ParentHybridFields or TreePageMode.ParentHybridSingle => TreePageMode.ParentHybrid,
        _ => mode
    };

    public static SiblingNode Update(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int remaining, int maxStep,
        TreePageMode mode, int level, ref int groups, ref TreeUpdateWork work)
    {
        int step = Math.Min(remaining, maxStep), shift = remaining - step;
        uint mask = (uint)((1 << (3 * step)) - 1);
        work.PathsVisited++;
        if (shift == 0)
            return UpdateTerminal(previous, edits, mask, mode == TreePageMode.ParentHybridSingle, level, ref groups, ref work);

        ulong possible = previous.Presence;
        foreach (var edit in edits)
            possible |= 1UL << Key(edit, shift, mask);
        var old = new ParentColumnCursor(previous.Children);
        var slots = new SiblingNode[BitOperations.PopCount(possible)];
        ulong presence = previous.Presence, full = previous.Full;
        int first = 0, written = 0, childStep = Math.Min(shift, maxStep);
        ulong childMask = SiblingTreeRoot.FanoutMask(childStep);
        for (ulong bits = possible; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bool existed = (previous.Presence & bit) != 0;
            var child = existed ? old.Branch(TreeReadStorage.Rank(previous.Presence, bit)) : default;
            int end = first;
            while (end < edits.Length && Key(edits[end], shift, mask) == key)
                end++;
            if (end != first)
            {
                child = Update(child, edits[first..end], shift, maxStep, mode, level + step, ref groups, ref work);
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
        Adjust(previous.Presence, presence, level, ref groups, ref work, previous, full);
        if (written == 0)
            return default;
        work.BranchGroupsWritten++;
        work.BranchSlotsWritten += written;
        object backing;
        var layout = Layout(mode);
        if (layout == TreePageMode.ParentHybrid && written <= 2)
        {
            backing = written == slots.Length ? slots : slots.AsSpan(0, written).ToArray();
            work.PageBytesWritten += written * 24L;
        }
        else
            backing = ParentColumns.Create(slots.AsSpan(0, written), layout, previous.Children as ParentColumns, ref work);
        return new SiblingNode(presence, full, backing);
    }

    internal static SiblingNode UpdateTerminal(SiblingNode prior, ReadOnlySpan<BrickChange> edits, uint mask, bool singleResident,
        int level, ref int groups, ref TreeUpdateWork work)
    {
        ulong presence = prior.Presence, full = prior.Full;
        foreach (var edit in edits)
        {
            ulong bit = 1UL << Key(edit, 0, mask);
            SiblingTreeRoot.UpdateBit(ref presence, bit, edit.After.Kind != BrickKind.Empty);
            SiblingTreeRoot.UpdateBit(ref full, bit, edit.After.Kind == BrickKind.Resident && edit.After.Block.IsFull);
        }
        Adjust(prior.Presence, presence, level, ref groups, ref work, prior, full);
        int count = BitOperations.PopCount(presence), oldCount = BitOperations.PopCount(prior.Presence);
        work.CompactTerminalDelta += count - oldCount;
        if (prior.Children is ulong[])
            work.AvailabilityByteDelta -= 8;
        if (count == 0)
            return default;
        var old = new ParentFieldCursor(prior.Children);
        if (singleResident && count == 1)
        {
            int key = BitOperations.TrailingZeroCount(presence);
            int next = 0;
            while (next < edits.Length && Key(edits[next], 0, mask) < key)
                next++;
            var entry = next < edits.Length && Key(edits[next], 0, mask) == key
                ? edits[next].After : old.Terminal(TreeReadStorage.Rank(prior.Presence, presence));
            if (!entry.Nonresident)
            {
                work.TerminalGroupsWritten++;
                work.TerminalSlotsWritten++;
                work.PageBytesWritten += 8;
                return new SiblingNode(presence, full, new SingleResidentTerminal(entry.Block));
            }
        }
        work.AvailabilityByteDelta += 8;
        var values = new ulong[count + 1];
        int change = 0, rank = 0;
        for (ulong bits = presence; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            while (change < edits.Length && Key(edits[change], 0, mask) < key)
                change++;
            var entry = change < edits.Length && Key(edits[change], 0, mask) == key
                ? edits[change].After : old.Terminal(TreeReadStorage.Rank(prior.Presence, bit));
            if (entry.Nonresident)
                values[0] |= 1UL << rank;
            values[++rank] = entry.Block.Mask;
        }
        work.TerminalGroupsWritten++;
        work.TerminalSlotsWritten += count;
        work.PageBytesWritten += values.Length * 8L;
        return new SiblingNode(presence, full, values);
    }

    internal static void Adjust(ulong previous, ulong next, int level, ref int groups, ref TreeUpdateWork work,
        SiblingNode prior, ulong full)
    {
        if ((previous == 0) != (next == 0))
            groups += next == 0 ? -1 : 1;
        SiblingTreeRoot.RecordSummary(prior, next, full, level, ref work);
    }

    internal static int Key(BrickChange edit, int shift, uint mask) => (int)(edit.Key >> (shift * 3) & mask);
}
