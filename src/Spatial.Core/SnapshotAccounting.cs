using System.Runtime.CompilerServices;

namespace SpatialLab;

// Counts backing slots, excluding object/array headers, allocator slack and snapshot wrapper objects.
// A shared reference is charged to the first snapshot that includes it.
internal sealed class SnapshotAccounting
{
    private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);

    public long DirectoryLiveBytes { get; private set; }
    public long DirectoryReservedBytes { get; private set; }
    public long ShardSlotsBytes { get; private set; }
    public long NodeBytes { get; private set; }
    public long TerminalBytes { get; private set; }
    public long DirectoryTableBytes { get; private set; }
    public long DirectoryPartitionEstimateBytes { get; private set; }
    public long ReservedBytes => DirectoryReservedBytes + DirectoryTableBytes + ShardSlotsBytes + NodeBytes + TerminalBytes + RootIndexBytes;
    public long RootIndexBytes { get; private set; }
    public long RootIndexHeaders { get; private set; }

    public void RootIndex(RootIndexNode[] nodes)
    {
        if (!_seen.Add(nodes))
            return;
        RootIndexBytes += (long)nodes.Length * RootAcceleration.DescriptorBytes;
        RootIndexHeaders += 56; // Estimated x64 wrapper (32 B) and array header (24 B).
    }

    public void DirectoryTable<T>(T[] table)
    {
        if (_seen.Add(table))
            DirectoryTableBytes += (long)table.Length * Unsafe.SizeOf<T>();
    }

    public bool DirectoryPartition(object partition)
    {
        if (!_seen.Add(partition))
            return false;
        DirectoryPartitionEstimateBytes += 24 + Unsafe.SizeOf<RootDirectorySummary>();
        return true;
    }

    public void Directory<T>(Dictionary<GridPoint, T> dictionary)
    {
        if (!_seen.Add(dictionary))
            return;

        // Dictionary slots contain hash and next fields, key and value. Buckets are Int32.
        int slot = (2 * sizeof(int) + Unsafe.SizeOf<GridPoint>() + Unsafe.SizeOf<T>() + 7) & ~7;
        DirectoryLiveBytes += (long)dictionary.Count * slot;
        DirectoryReservedBytes += (long)dictionary.Capacity * (slot + sizeof(int));
    }

    public long Array<T>(T[] array) => _seen.Add(array) ? (long)array.Length * Unsafe.SizeOf<T>() : 0;
    public void Shards(BrickDirectoryShard[] shards) => ShardSlotsBytes += Array(shards);
    public long GroupHeaderEstimateBytes { get; private set; }

    public int Pages { get; private set; }
    public int PageInternalBranches { get; private set; }
    public int PageInternalUnaryBranches { get; private set; }
    public long PageObjectEstimateBytes { get; private set; }
    public long PageBackingBytes { get; private set; }
    public long ParentRecordBytes { get; private set; }
    public long ParentNumericBytes { get; private set; }
    public long ParentReferenceBytes { get; private set; }
    public long ColumnPrefixBytes { get; private set; }
    public int ParentRecords { get; private set; }
    public int MixedUpperGroups { get; private set; }
    public int CompressionColumnGroups { get; private set; }

    public void ParentColumns(ulong[] presence, ulong[]? full, object[] children)
    {
        ParentRecords++;
        ParentRecordBytes += 48;
        GroupHeaderEstimateBytes += 48;
        long numeric = PageArray(presence) + (full is null ? 0 : PageArray(full));
        long references = PageArray(children);
        ParentNumericBytes += numeric;
        ParentReferenceBytes += references;
        NodeBytes += numeric + references;
    }

    public void Group(object group)
    {
        if (!_seen.Add(group))
            return;
        if (group is TreePage page)
        {
            Pages++;
            PageInternalBranches += page.Branches;
            PageInternalUnaryBranches += page.InternalUnaryBranches;
            PageObjectEstimateBytes += 48; // x64 object header and four reference fields.
            page.Account(this);
            return;
        }
        if (group is ParentColumns columns)
        {
            if (columns.ContainsCompression)
                CompressionColumnGroups++;
            if (columns is PathColumns paths)
            {
                GroupHeaderEstimateBytes += sizeof(ulong);
                ParentRecordBytes += sizeof(ulong);
                paths.AccountPaths(this);
            }
            columns.Account(this);
            return;
        }
        if (group is SingleResidentTerminal)
        {
            TerminalBytes += sizeof(ulong);
            GroupHeaderEstimateBytes += 16;
            return;
        }
        GroupHeaderEstimateBytes += 24; // x64 CLR array header before per-element storage.
        if (group is ulong[] compact)
        {
            TerminalBytes += compact.LongLength * sizeof(ulong);
            return;
        }
        if (group is BrickEntry[] terminals)
        {
            TerminalBytes += terminals.LongLength * Unsafe.SizeOf<BrickEntry>();
            return;
        }
        if (group is MixedSiblingNode[] mixed)
        {
            MixedUpperGroups++;
            NodeBytes += mixed.LongLength * Unsafe.SizeOf<MixedSiblingNode>();
            foreach (var node in mixed)
                Group(node.Row.Children);
            return;
        }
        var nodes = (SiblingNode[])group;
        NodeBytes += nodes.LongLength * Unsafe.SizeOf<SiblingNode>();
        foreach (var node in nodes)
            Group(node.Children);
    }

    public void ColumnPaths(ulong[] words)
    {
        long bytes = PageArray(words);
        ColumnPrefixBytes += bytes;
        NodeBytes += bytes;
    }

    public void PageBranches(ulong[] masks, ushort[] offsets)
    {
        long bytes = PageArray(masks) + PageArray(offsets);
        NodeBytes += bytes;
        PageBackingBytes += bytes;
    }

    public void PageTerminals(Array values, ulong[]? unavailable)
    {
        long bytes = values is ulong[] words ? PageArray(words) : PageArray((BrickEntry[])values);
        if (unavailable is not null)
            bytes += PageArray(unavailable);
        TerminalBytes += bytes;
        PageBackingBytes += bytes;
    }

    private long PageArray<T>(T[] values)
    {
        if (values.Length == 0 || !_seen.Add(values))
            return 0;
        GroupHeaderEstimateBytes += 24;
        return (long)values.Length * Unsafe.SizeOf<T>();
    }

    public void Root(PackedTreeRoot root)
    {
        NodeBytes += Array(root.Nodes);
        TerminalBytes += Array(root.Terminals);
    }
}

internal sealed partial class BrickGridSnapshot
{
    public int ChangedShards(BrickGridSnapshot previous)
    {
        int changed = 0;
        for (int i = 0; i < _shards.Length; i++)
            if (!ReferenceEquals(_shards[i].Entries, previous._shards[i].Entries))
                changed++;
        return changed;
    }

    public void Account(SnapshotAccounting accounting)
    {
        accounting.Shards(_shards);
        foreach (var shard in _shards)
            if (shard.Entries is { } entries)
                accounting.Directory(entries);
    }
}

internal sealed partial class TreeSnapshot
{
    public void Account(SnapshotAccounting accounting)
    {
        Accelerator?.Account(accounting);
        if (PartitionedSiblings is { } partitioned)
        {
            partitioned.Account(accounting, root => accounting.Group(root.Group));
            return;
        }
        if (PartitionedPacked is { } packed)
        {
            packed.Account(accounting, accounting.Root);
            return;
        }
        if (SiblingRoots is { } siblings)
        {
            accounting.Directory(siblings);
            foreach (var root in siblings.Values)
                accounting.Group(root.Group);
            return;
        }
        accounting.Directory(PackedRoots!);
        foreach (var root in PackedRoots!.Values)
            accounting.Root(root);
    }
}
