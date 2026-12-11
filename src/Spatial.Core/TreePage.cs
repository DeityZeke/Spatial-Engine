using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum TreePageMode
{
    None, OneLevel, TwoLevels, TwoLevelsEntries, ParentSeparate, ParentPacked, ParentTiled, ParentHybrid,
    ParentPackedFields, ParentTiledFields, ParentHybridFields, ParentHybridSingle, ParentPackedPoints,
    ParentCompressed, ParentCompressedSingle, UpperCompressedPages
}

internal readonly record struct PageBranch(ulong Presence, ulong Full, object Backing, int ChildBase) : ITreeBranch;

// Indexes below a page boundary are local to its arrays. A two-level 64-tree page
// has at most 64 leaf branches and 4,096 terminals.
internal sealed class TreePage
{
    private readonly ulong[] _masks;
    private readonly ushort[] _offsets;
    private readonly Array _terminals;
    private readonly ulong[]? _unavailable;

    private TreePage(ulong[] masks, ushort[] offsets, Array terminals, ulong[]? unavailable)
    {
        _masks = masks;
        _offsets = offsets;
        _terminals = terminals;
        _unavailable = unavailable;
    }
    public int Branches => _offsets.Length;
    public int Terminals => _terminals.Length;
    public int CompactTerminals => _terminals is ulong[] ? _terminals.Length : 0;
    public int AvailabilityBytes => (_unavailable?.Length ?? 0) * sizeof(ulong);
    public int InternalUnaryBranches
    {
        get
        {
            int count = 0;
            foreach (ulong presence in BranchPresence)
                if (BitOperations.IsPow2(presence))
                    count++;
            return count;
        }
    }
    internal ReadOnlySpan<ulong> BranchPresence => _masks.AsSpan(0, Branches);
    internal ReadOnlySpan<ulong> BranchFull => _masks.AsSpan(Branches, Branches);
    public int SlotBytes => _masks.Length * sizeof(ulong) + _offsets.Length * sizeof(ushort)
        + Terminals * (_terminals is ulong[] ? sizeof(ulong) : Unsafe.SizeOf<BrickEntry>()) + AvailabilityBytes;

    public PageBranch Branch(int index) => new(_masks[index], _masks[index + Branches], this, _offsets[index]);

    public BrickEntry Terminal(int index)
    {
        if (_terminals is BrickEntry[] entries)
            return entries[index];
        return _unavailable is not null && (_unavailable[index >> 6] & (1UL << (index & 63))) != 0
            ? new BrickEntry(BrickKind.Nonresident, default)
            : new BrickEntry(BrickKind.Resident, new SpatialBlock64(((ulong[])_terminals)[index]));
    }

    public void Account(SnapshotAccounting accounting)
    {
        accounting.PageBranches(_masks, _offsets);
        accounting.PageTerminals(_terminals, _unavailable);
    }

    public static SiblingNode Update(SiblingNode previous, ReadOnlySpan<BrickChange> edits, int depth,
        int maxStep, bool compact, int level, ref TreeUpdateWork work)
    {
        int step = Math.Min(depth, maxStep);
        int inner = depth - step;
        int keyMask = (1 << (step * 3)) - 1;
        var prior = previous.Children as TreePage;
        work.PathsVisited++;
        if (prior is not null && StableMasks(edits))
        {
            // Membership, leaf fullness and residency have the same masks. Only the page payload changes.
            var copy = (Array)prior._terminals.Clone();
            foreach (var edit in edits)
            {
                int leaf = KeyAt(edit.Key, inner, keyMask);
                var branch = inner == 0 ? new PageBranch(previous.Presence, previous.Full, prior, 0)
                    : prior.Branch(TreeReadStorage.Rank(previous.Presence, 1UL << leaf));
                int terminal = inner == 0 ? leaf : KeyAt(edit.Key, 0, (1 << (inner * 3)) - 1);
                int index = branch.ChildBase + TreeReadStorage.Rank(branch.Presence, 1UL << terminal);
                Write(copy, index, edit.After);
            }
            work.TerminalSlotsWritten += copy.Length;
            work.PageBytesWritten += PayloadBytes(copy);
            work.PagesWritten++;
            work.PageArraysReused += prior.Branches == 0 ? 0 : 2;
            if (prior._unavailable is not null)
                work.PageArraysReused++;
            SiblingTreeRoot.RecordSummary(previous, previous.Presence, previous.Full, level, ref work);
            return previous with { Children = new TreePage(prior._masks, prior._offsets, copy, prior._unavailable) };
        }

        int count = prior?.Terminals ?? 0;
        foreach (var edit in edits)
            count += (edit.After.Kind == BrickKind.Empty ? 0 : 1) - (edit.Before.Kind == BrickKind.Empty ? 0 : 1);
        if (count == 0)
        {
            work.NodesRetired += prior?.Branches ?? 0;
            SiblingTreeRoot.RecordSummary(previous, 0, 0, level, ref work);
            return default;
        }

        Array values = compact ? new ulong[count] : new BrickEntry[count];
        ulong[]? gaps = null;
        int output = 0;
        ulong presence = previous.Presence, full = previous.Full;
        ulong[] metadata = [];
        ushort[] bases = [];
        if (inner == 0)
        {
            Leaf(previous.Presence, previous.Full, 0, edits, keyMask, prior, values, ref gaps, ref output,
                out presence, out full);
        }
        else
        {
            ulong possible = previous.Presence;
            foreach (var edit in edits)
                possible |= 1UL << KeyAt(edit.Key, inner, keyMask);
            Span<ulong> leafMasks = stackalloc ulong[64];
            Span<ulong> leafFull = stackalloc ulong[64];
            Span<ushort> leafBases = stackalloc ushort[64];
            int first = 0, used = 0;
            int leafKeyMask = (1 << (inner * 3)) - 1;
            ulong leafFullMask = SiblingTreeRoot.FanoutMask(inner);
            for (ulong bits = possible; bits != 0; bits &= bits - 1)
            {
                int key = BitOperations.TrailingZeroCount(bits);
                ulong bit = 1UL << key;
                bool existed = (previous.Presence & bit) != 0;
                var old = existed ? prior!.Branch(TreeReadStorage.Rank(previous.Presence, bit)) : default;
                int end = first;
                while (end < edits.Length && KeyAt(edits[end].Key, inner, keyMask) == key)
                    end++;

                int head = output;
                Leaf(old.Presence, old.Full, old.ChildBase, edits[first..end], leafKeyMask, prior, values,
                    ref gaps, ref output, out ulong leafMask, out ulong uniform);
                if (leafMask != 0)
                {
                    leafMasks[used] = leafMask;
                    leafFull[used] = uniform;
                    leafBases[used++] = CheckedOffset(head);
                }

                if (end != first)
                {
                    work.PathsVisited++;
                    SiblingTreeRoot.RecordSummary(new SiblingNode(old.Presence, old.Full, Array.Empty<BrickEntry>()), leafMask, uniform, level + step, ref work);
                }
                if (existed && leafMask == 0)
                    work.NodesRetired++;
                if (!existed && leafMask != 0)
                    work.NodesCreated++;
                SiblingTreeRoot.UpdateBit(ref presence, bit, leafMask != 0);
                SiblingTreeRoot.UpdateBit(ref full, bit, uniform == leafFullMask);
                first = end;
            }

            metadata = new ulong[used * 2];
            leafMasks[..used].CopyTo(metadata);
            leafFull[..used].CopyTo(metadata.AsSpan(used));
            bases = leafBases[..used].ToArray();
        }

        var page = new TreePage(metadata, bases, values, gaps);
        work.TerminalSlotsWritten += values.Length;
        work.BranchSlotsWritten += bases.Length;
        work.PagesWritten++;
        work.PageBytesWritten += page.SlotBytes;
        SiblingTreeRoot.RecordSummary(previous, presence, full, level, ref work);
        return new SiblingNode(presence, full, page);
    }

    public static ushort CheckedOffset(int index) => checked((ushort)index);

    private static void Leaf(ulong previous, ulong previousFull, int previousBase, ReadOnlySpan<BrickChange> edits,
        int keyMask, TreePage? prior, Array values, ref ulong[]? gaps, ref int output, out ulong presence, out ulong full)
    {
        presence = previous;
        full = previousFull;
        foreach (var edit in edits)
        {
            ulong bit = 1UL << KeyAt(edit.Key, 0, keyMask);
            SiblingTreeRoot.UpdateBit(ref presence, bit, edit.After.Kind != BrickKind.Empty);
            SiblingTreeRoot.UpdateBit(ref full, bit, edit.After.Kind == BrickKind.Resident && edit.After.Block.IsFull);
        }
        int change = 0;
        for (ulong bits = presence; bits != 0; bits &= bits - 1)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            while (change < edits.Length && KeyAt(edits[change].Key, 0, keyMask) < key)
                change++;
            var entry = change < edits.Length && KeyAt(edits[change].Key, 0, keyMask) == key
                ? edits[change].After
                : prior!.Terminal(previousBase + TreeReadStorage.Rank(previous, 1UL << key));
            if (entry.Nonresident && values is ulong[])
            {
                gaps ??= new ulong[(values.Length + 63) / 64];
                gaps[output >> 6] |= 1UL << (output & 63);
            }
            Write(values, output++, entry);
        }
    }

    private static void Write(Array values, int index, BrickEntry entry)
    {
        if (values is ulong[] words)
            words[index] = entry.Block.Mask;
        else
            ((BrickEntry[])values)[index] = entry;
    }

    private static int PayloadBytes(Array values) => values.Length * (values is ulong[] ? sizeof(ulong) : Unsafe.SizeOf<BrickEntry>());
    private static int KeyAt(UInt128 key, int shift, int mask) => (int)(key >> (shift * 3) & (uint)mask);

    private static bool StableMasks(ReadOnlySpan<BrickChange> edits)
    {
        foreach (var edit in edits)
            if (edit.Before.Kind != edit.After.Kind || edit.Before.Block.IsFull != edit.After.Block.IsFull)
                return false;
        return true;
    }
}

internal readonly record struct PageCursor(object Group) : ITreeCursor<PageCursor, PageBranch>
{
    public PageBranch Branch(int index)
    {
        if (Group is TreePage page)
            return page.Branch(index);
        var entry = ((SiblingNode[])Group)[index];
        return new PageBranch(entry.Presence, entry.Full, entry.Children, 0);
    }

    public BrickEntry Terminal(int index) => Group is TreePage page ? page.Terminal(index) : ((BrickEntry[])Group)[index];

    public PageCursor Child(PageBranch branch, int rank, out int index)
    {
        index = branch.ChildBase + rank;
        return new PageCursor(branch.Backing);
    }
}
