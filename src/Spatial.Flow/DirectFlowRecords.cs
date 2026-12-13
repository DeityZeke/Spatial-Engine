using System.Numerics;
using System.Runtime.InteropServices;

namespace SpatialLab.Flow;

// AHFF.2B research layouts. The runtime LocalFlowField API keeps its existing layouts.
internal enum DirectFlowLayout { Scan, DepthMask, Compact }

internal readonly record struct DirectFlowRecord(uint X, uint Y, uint Z, byte Depth, FlowOperationKind Kind, Vector3 Value)
{
    public bool Present => Kind != FlowOperationKind.Inherit;

    public static DirectFlowRecord At(CellAddress address, int ownerDepth, FlowOperationKind kind, Vector3 value)
    {
        int depth = address.Depth - ownerDepth;
        uint mask = (1u << depth) - 1;
        return new((uint)address.Local.X & mask, (uint)address.Local.Y & mask, (uint)address.Local.Z & mask, (byte)depth, kind, value);
    }

    public CellAddress Address(CellAddress owner)
    {
        var local = owner.Local;
        return new(owner.Root, new((local.X << Depth) + X, (local.Y << Depth) + Y, (local.Z << Depth) + Z), owner.Depth + Depth);
    }

    public bool Covers(DirectFlowRecord child) => Depth <= child.Depth && Matches(new(child.X, child.Y, child.Z), child.Depth);
    public bool Matches(GridPoint cell, int remaining) => new LocalFlowPrefix(X, Y, Z, Depth).Matches(cell, remaining);
    public Vector3 Compose(Vector3 inherited) => LocalFlowValue.Compose(Kind, Value, inherited);

    public static int Compare(DirectFlowRecord a, DirectFlowRecord b)
    {
        int depth = a.Depth - b.Depth;
        if (depth != 0) return depth;
        int x = a.X.CompareTo(b.X), y = a.Y.CompareTo(b.Y);
        return x != 0 ? x : y != 0 ? y : a.Z.CompareTo(b.Z);
    }

    public static DirectFlowRecord Query(GridPoint cell, int remaining, int depth)
    {
        var p = LocalFlowPrefix.From(cell, remaining, depth);
        return new(p.X, p.Y, p.Z, (byte)depth, default, default);
    }

    public bool SameBits(DirectFlowRecord other) => Compare(this, other) == 0 && Kind == other.Kind &&
        BitConverter.SingleToInt32Bits(Value.X) == BitConverter.SingleToInt32Bits(other.Value.X) &&
        BitConverter.SingleToInt32Bits(Value.Y) == BitConverter.SingleToInt32Bits(other.Value.Y) &&
        BitConverter.SingleToInt32Bits(Value.Z) == BitConverter.SingleToInt32Bits(other.Value.Z);

    public static int Find(ReadOnlySpan<DirectFlowRecord> records, DirectFlowRecord key)
    {
        int lo = 0, hi = records.Length - 1;
        while (lo <= hi)
        {
            int mid = lo + (hi - lo) / 2;
            int cmp = Compare(records[mid], key);
            if (cmp == 0) return mid;
            if (cmp < 0) lo = mid + 1;
            else hi = mid - 1;
        }
        return ~lo;
    }
}

internal readonly record struct CompactFlowRecord(ushort Encoded, Vector3 Value)
{
    private const ushort Absolute = 0x1000;
    public int Key => Encoded & ~Absolute;
    public DirectFlowRecord Decode(byte depth) => new((uint)(Key >> 8) & 15, (uint)(Key >> 4) & 15, (uint)Key & 15,
        depth, (Encoded & Absolute) != 0 ? FlowOperationKind.Absolute : FlowOperationKind.Additive, Value);

    public static CompactFlowRecord Encode(DirectFlowRecord record)
    {
        if (record.Depth > 4) throw new ArgumentOutOfRangeException(nameof(record));
        uint side = 1u << record.Depth;
        if (record.X >= side || record.Y >= side || record.Z >= side ||
            record.Kind is not (FlowOperationKind.Additive or FlowOperationKind.Absolute))
            throw new ArgumentException("Invalid owner-local coordinate or operation.", nameof(record));
        return new((ushort)(QueryKey(record) | (record.Kind == FlowOperationKind.Absolute ? Absolute : 0)), record.Value);
    }

    public static int QueryKey(DirectFlowRecord record) => (int)(record.X << 8 | record.Y << 4 | record.Z);
}

internal sealed class DirectFlowRange
{
    public readonly Array Values;
    public readonly int[]? Starts;
    public readonly uint Depths;

    public DirectFlowRange(ReadOnlySpan<DirectFlowRecord> records, uint depths, int ownerDepth, DirectFlowLayout layout)
    {
        Depths = depths;
        if (layout == DirectFlowLayout.Compact)
        {
            var packed = new CompactFlowRecord[records.Length];
            for (int i = 0; i < records.Length; i++) packed[i] = CompactFlowRecord.Encode(records[i]);
            Values = packed;
        }
        else Values = records.ToArray();

        if (layout == DirectFlowLayout.Scan) return;
        Starts = new int[BitOperations.PopCount(depths) + 1];
        int slot = 0, previous = -1;
        for (int i = 0; i < records.Length; i++)
        {
            int next = records[i].Depth + ownerDepth;
            if (next == previous) continue;
            previous = next;
            Starts[slot++] = i;
        }
        Starts[slot] = records.Length;
    }

    public DirectFlowRecord At(int index, int ownerDepth)
    {
        if (Values is DirectFlowRecord[] general) return general[index];

        // Each compact slice supplies its depth through the mask.
        uint populated = Depths;
        for (int slot = 0; Starts![slot + 1] <= index; slot++) populated &= populated - 1;
        byte depth = (byte)(BitOperations.TrailingZeroCount(populated) - ownerDepth);
        return ((CompactFlowRecord[])Values)[index].Decode(depth);
    }

    public bool TryFind(DirectFlowRecord key, int slot, out DirectFlowRecord result)
    {
        int start = Starts![slot], end = Starts[slot + 1];
        if (Values is DirectFlowRecord[] general)
        {
            int index = DirectFlowRecord.Find(general.AsSpan(start, end - start), key);
            result = index >= 0 ? general[start + index] : default;
            return index >= 0;
        }

        var compact = (CompactFlowRecord[])Values;
        int encoded = CompactFlowRecord.QueryKey(key);
        int hi = end - 1;
        while (start <= hi)
        {
            int mid = start + (hi - start) / 2;
            int position = compact[mid].Key;
            if (position == encoded) { result = compact[mid].Decode(key.Depth); return true; }
            if (position < encoded) start = mid + 1;
            else hi = mid - 1;
        }
        result = default;
        return false;
    }
}

// The singleton fits in the owner slot. Multi-record owners share a separate immutable range.
internal readonly record struct DirectFlowOwner(DirectFlowRecord Single, DirectFlowRange? Range = null)
{
    public int Count => Range?.Values.Length ?? (Single.Present ? 1 : 0);
    public uint Depths(int ownerDepth) => Range?.Depths ?? (Single.Present ? 1u << (ownerDepth + Single.Depth) : 0);
    public DirectFlowRecord At(int index, int ownerDepth) => Range is { } range ? range.At(index, ownerDepth) : Single;
}

// Scratch is confined to a single Apply call. A singleton edit needs no list.
internal struct DirectFlowPending
{
    private DirectFlowRecord _single;
    private List<DirectFlowRecord>? _many;
    public DirectFlowPending(DirectFlowOwner before, int ownerDepth)
    {
        _single = before.Single;
        if (before.Range is null) return;
        _many = new List<DirectFlowRecord>(before.Count);
        for (int i = 0; i < before.Count; i++) _many.Add(before.At(i, ownerDepth));
    }

    public readonly ReadOnlySpan<DirectFlowRecord> Records(Span<DirectFlowRecord> singleton)
    {
        if (_many is { } many) return CollectionsMarshal.AsSpan(many);
        if (!_single.Present) return [];
        singleton[0] = _single;
        return singleton;
    }

    public void Edit(DirectFlowRecord record, FlowEditKind kind)
    {
        if (_many is { } many)
        {
            if (kind == FlowEditKind.ClearSubtree)
            {
                int output = 0;
                for (int i = 0; i < many.Count; i++)
                    if (!record.Covers(many[i])) many[output++] = many[i];
                many.RemoveRange(output, many.Count - output);
                return;
            }
            int index = DirectFlowRecord.Find(CollectionsMarshal.AsSpan(many), record);
            if (kind == FlowEditKind.RemoveOperation)
            {
                if (index >= 0) many.RemoveAt(index);
            }
            else if (index >= 0) many[index] = record;
            else many.Insert(~index, record);
            return;
        }

        int cmp = _single.Present ? DirectFlowRecord.Compare(_single, record) : 0;
        if (kind == FlowEditKind.RemoveOperation)
        {
            if (cmp == 0) _single = default;
        }
        else if (kind == FlowEditKind.ClearSubtree)
        {
            if (_single.Present && record.Covers(_single)) _single = default;
        }
        else if (cmp == 0) _single = record;
        else
        {
            _many = cmp < 0 ? [_single, record] : [record, _single];
            _single = default;
        }
    }
}
