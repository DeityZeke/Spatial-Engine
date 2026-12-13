using System.Numerics;

namespace SpatialLab.Flow;

/// <summary>Immutable sparse buckets of signed owner keys. Only touched buckets are rebuilt.</summary>
internal sealed class LocalFlowDirectory
{
    private const int BucketCount = 64;
    internal readonly record struct Entry(GridPoint Key, LocalFlowNode Root);
    private readonly record struct Change(int Bucket, GridPoint Key, LocalFlowNode? Root);

    public readonly ulong Mask;
    public readonly Entry[][] Buckets;
    public readonly int Count;

    private LocalFlowDirectory(ulong mask, Entry[][] buckets, int count) => (Mask, Buckets, Count) = (mask, buckets, count);

    public LocalFlowNode? Get(GridPoint key)
    {
        var bucket = GetBucket(BucketOf(key));
        if (bucket is null) return null;
        int index = Find(bucket, key);
        return index < 0 ? null : bucket[index].Root;
    }

    public int BucketSize(GridPoint key) => GetBucket(BucketOf(key))?.Length ?? 0;

    public static LocalFlowDirectory? Replace(LocalFlowDirectory? before, Dictionary<GridPoint, LocalFlowNode?> staged, LocalFlowEditWork? work)
    {
        var changes = new Change[staged.Count];
        int length = 0;
        foreach (var (key, root) in staged) changes[length++] = new(BucketOf(key), key, root);
        Array.Sort(changes, static (a, b) => a.Bucket != b.Bucket ? a.Bucket - b.Bucket : Compare(a.Key, b.Key));

        var replacements = new Entry[]?[BucketCount];
        ulong mask = before?.Mask ?? 0, touched = 0;
        int count = before?.Count ?? 0;
        for (int offset = 0; offset < changes.Length;)
        {
            int index = changes[offset].Bucket;
            int end = offset + 1;
            while (end < changes.Length && changes[end].Bucket == index) end++;
            var oldBucket = before?.GetBucket(index) ?? [];
            var next = Merge(oldBucket, changes.AsSpan(offset, end - offset));
            if (work is not null)
            {
                work.TouchedBuckets++;
                work.ReplacedBucketEntries += next?.Length ?? 0;
            }
            replacements[index] = next;
            count = checked(count - oldBucket.Length + (next?.Length ?? 0));
            ulong bit = 1UL << index;
            touched |= bit;
            mask = next is null ? mask & ~bit : mask | bit;
            offset = end;
        }

        if (mask == 0) return null;
        var packed = new Entry[BitOperations.PopCount(mask)][];
        int slot = 0;
        for (ulong pending = mask; pending != 0; pending &= pending - 1)
        {
            int bucket = BitOperations.TrailingZeroCount(pending);
            packed[slot++] = (touched & (1UL << bucket)) != 0 ? replacements[bucket]! : before!.GetBucket(bucket)!;
        }
        return new(mask, packed, count);
    }

    private Entry[]? GetBucket(int index)
    {
        ulong bit = 1UL << index;
        return (Mask & bit) == 0 ? null : Buckets[BitOperations.PopCount(Mask & (bit - 1))];
    }

    private static Entry[]? Merge(Entry[] before, ReadOnlySpan<Change> changes)
    {
        int size = before.Length;
        foreach (var change in changes)
        {
            bool existed = Find(before, change.Key) >= 0;
            if (change.Root is null && existed) size--;
            if (change.Root is not null && !existed) size++;
        }
        if (size == 0) return null;
        var result = new Entry[size];
        int oldIndex = 0, resultIndex = 0;
        foreach (var change in changes)
        {
            while (oldIndex < before.Length && Compare(before[oldIndex].Key, change.Key) < 0)
                result[resultIndex++] = before[oldIndex++];
            if (oldIndex < before.Length && before[oldIndex].Key == change.Key) oldIndex++;
            if (change.Root is { } root) result[resultIndex++] = new(change.Key, root);
        }
        before.AsSpan(oldIndex).CopyTo(result.AsSpan(resultIndex));
        return result;
    }

    private static int Find(Entry[] bucket, GridPoint key)
    {
        int lo = 0, hi = bucket.Length - 1;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            int cmp = Compare(bucket[mid].Key, key);
            if (cmp == 0) return mid;
            if (cmp < 0) lo = mid + 1;
            else hi = mid - 1;
        }
        return -1;
    }

    private static int Compare(GridPoint a, GridPoint b)
    {
        int x = a.X.CompareTo(b.X);
        int y = a.Y.CompareTo(b.Y);
        return x != 0 ? x : y != 0 ? y : a.Z.CompareTo(b.Z);
    }

    private static int BucketOf(GridPoint key)
    {
        unchecked
        {
            ulong hash = (ulong)key.X * 0x9E3779B185EBCA87UL ^ BitOperations.RotateLeft((ulong)key.Y * 0xC2B2AE3D27D4EB4FUL, 21)
                ^ BitOperations.RotateLeft((ulong)key.Z * 0x165667B19E3779F9UL, 42);
            hash ^= hash >> 33;
            hash *= 0xFF51AFD7ED558CCDUL;
            return (int)((hash ^ (hash >> 33)) & (BucketCount - 1));
        }
    }
}
