using System.Numerics;
using System.Runtime.InteropServices;

namespace SpatialLab;

internal readonly ref struct AssociationMembers
{
    private readonly ReadOnlySpan<int> _many;
    private readonly int _singleton;
    public readonly int Count;

    public AssociationMembers(int id) { _many = default; _singleton = id; Count = 1; }
    public AssociationMembers(ReadOnlySpan<int> ids) { _many = ids; _singleton = 0; Count = ids.Length; }
    public int this[int i] => _many.IsEmpty ? _singleton : _many[i];

    public void CopyTo(List<int> result)
    {
        for (int i = 0; i < Count; i++)
            result.Add(this[i]);
    }
}

internal struct MutableAssociationSlot(int singleton)
{
    private int _singleton = singleton;
    private List<int>? _many;
    public readonly AssociationMembers Members => _many is null ? new(_singleton) : new(CollectionsMarshal.AsSpan(_many));
    public readonly long OverflowBytes => _many is null ? 0 : 56L + _many.Capacity * 4L;

    public void Add(int id)
    {
        if (_many is null)
            _many = [_singleton, id];
        else
            _many.Add(id);
    }

    public bool Remove(int id)
    {
        if (_many is null)
        {
            if (_singleton != id)
                throw new InvalidOperationException("The ID does not own this association.");
            return true;
        }
        if (!_many.Remove(id))
            throw new InvalidOperationException("The ID does not own this association.");
        if (_many.Count == 1)
        {
            _singleton = _many[0];
            _many = null;
        }
        return false;
    }
}

internal sealed class MutableAssociationTerminal
{
    private MutableAssociationSlot[] _slots = new MutableAssociationSlot[1];
    public ulong Mask { get; private set; }

    public AssociationMembers At(int bit)
    {
        ulong flag = 1UL << bit;
        return (Mask & flag) != 0 ? _slots[TreeReadStorage.Rank(Mask, flag)].Members : default;
    }

    public bool Add(int bit, int id)
    {
        ulong flag = 1UL << bit;
        int rank = TreeReadStorage.Rank(Mask, flag);
        if ((Mask & flag) != 0)
        {
            _slots[rank].Add(id);
            return false;
        }
        int count = BitOperations.PopCount(Mask);
        if (count == _slots.Length)
            Array.Resize(ref _slots, count * 2);
        Array.Copy(_slots, rank, _slots, rank + 1, count - rank);
        _slots[rank] = new(id);
        Mask |= flag;
        return true;
    }

    public bool Remove(int bit, int id)
    {
        ulong flag = 1UL << bit;
        if ((Mask & flag) == 0)
            throw new InvalidOperationException("The association slot is empty.");
        int rank = TreeReadStorage.Rank(Mask, flag);
        if (!_slots[rank].Remove(id))
            return false;
        Mask ^= flag;
        int count = BitOperations.PopCount(Mask);
        Array.Copy(_slots, rank + 1, _slots, rank, count - rank);
        _slots[count] = default;
        return true;
    }

    public long BackingBytes()
    {
        long bytes = 56L + _slots.Length * 16L;
        for (int i = 0; i < BitOperations.PopCount(Mask); i++)
            bytes += _slots[i].OverflowBytes;
        return bytes;
    }
}

// Descriptors encode nonnegative singleton IDs or the complement of a range offset.
// The payload at a range offset starts with an Int32 count, followed by the IDs.
internal sealed class ImmutableAssociationTerminal(ulong mask, int[] descriptors, int[] ranges)
{
    public ulong Mask { get; } = mask;
    public long BackingBytes => 40L + 24 + descriptors.LongLength * 4 +
        (ranges.Length == 0 ? 0 : 24 + ranges.LongLength * 4);
    public int SingletonSlots => descriptors.Count(static offset => offset >= 0);
    public int MultiIds => ranges.Length - (descriptors.Length - SingletonSlots);

    public AssociationMembers At(int bit)
    {
        ulong flag = 1UL << bit;
        if ((Mask & flag) == 0)
            return default;
        int entry = descriptors[TreeReadStorage.Rank(Mask, flag)];
        return entry >= 0 ? new(entry) : new(ranges.AsSpan(~entry + 1, ranges[~entry]));
    }

    public static ImmutableAssociationTerminal? Apply(ImmutableAssociationTerminal? prior, Dictionary<int, List<int>> changes)
    {
        ulong next = prior?.Mask ?? 0;
        foreach (var (bit, ids) in changes)
            next = ids.Count == 0 ? next & ~(1UL << bit) : next | 1UL << bit;
        if (next == 0)
            return null;
        int rangeSize = 0;
        for (ulong bits = next; bits != 0; bits &= bits - 1)
        {
            int bit = BitOperations.TrailingZeroCount(bits);
            int count = changes.TryGetValue(bit, out var ids) ? ids.Count : prior!.At(bit).Count;
            if (count > 1) rangeSize = checked(rangeSize + 1 + count);
        }
        var slots = new int[BitOperations.PopCount(next)];
        var ranges = rangeSize == 0 ? [] : new int[rangeSize];
        int rank = 0, offset = 0;
        for (ulong bits = next; bits != 0; bits &= bits - 1)
        {
            int bit = BitOperations.TrailingZeroCount(bits);
            var members = changes.TryGetValue(bit, out var ids)
                ? new AssociationMembers(CollectionsMarshal.AsSpan(ids)) : prior!.At(bit);
            if (members.Count == 1)
                slots[rank++] = members[0];
            else
            {
                slots[rank++] = ~offset;
                ranges[offset++] = members.Count;
                for (int i = 0; i < members.Count; i++)
                    ranges[offset++] = members[i];
            }
        }
        return new(next, slots, ranges);
    }
}
