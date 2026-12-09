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
    public long ReservedBytes => DirectoryReservedBytes + ShardSlotsBytes + NodeBytes + TerminalBytes;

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

    public void Group(Array group)
    {
        if (!_seen.Add(group))
            return;
        GroupHeaderEstimateBytes += 24; // x64 CLR array header before per-element storage.
        if (group is BrickEntry[] terminals)
        {
            TerminalBytes += terminals.LongLength * Unsafe.SizeOf<BrickEntry>();
            return;
        }
        var nodes = (SiblingNode[])group;
        NodeBytes += nodes.LongLength * Unsafe.SizeOf<SiblingNode>();
        foreach (var node in nodes)
            Group(node.Children);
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
