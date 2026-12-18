using Row = Spatial.Next.OccupancyView.Row;
namespace Spatial.Next;

public readonly record struct PublicationWork(int Roots, int Copied, long OldPayload, long NewPayload, int Rescanned, int Partitions);

/// <summary>Serialize mutation on one writer. Any number of readers may acquire immutable observations.</summary>
public sealed class OccupancyWorld
{
    readonly Dictionary<GridPoint, Block.Edit> pending = new();
    OccupancyView current;
    public PublicationWork Last { get; private set; }
    public int Capacity => pending.Capacity;
    public int Pending => pending.Count;
    public OccupancyWorld(Travel mode = Travel.Direct)
    {
        if (!Enum.IsDefined(mode)) throw new ArgumentOutOfRangeException(nameof(mode));
        current = new(mode);
    }
    public OccupancyView Acquire() => Volatile.Read(ref current);
    public void Set(GridPoint p, PointOccupancy value)
    {
        p.Validate();
        ValidateState(value);
        Edit(p.Root).Set(Address.Encode(p), value);
    }

    /// <summary>Stage a single state at all supplied positions, preserving their order.
    /// The caller must keep the span stable for the duration of this call.</summary>
    public void SetCells(ReadOnlySpan<GridPoint> cells, PointOccupancy value)
    {
        ValidateState(value);
        foreach (ref readonly var cell in cells) cell.Validate();

        // Reuse only a consecutive run. No sorting, retained cursor or directory lookup per cell.
        GridPoint root = default;
        Block.Edit? patch = null;
        foreach (ref readonly var cell in cells)
        {
            var key = cell.Root;
            if (patch == null || key != root)
            {
                root = key;
                patch = Edit(root);
            }
            patch.Set(Address.Encode(cell), value);
        }
    }

    static void ValidateState(PointOccupancy state)
    {
        if ((uint)state > 2) throw new ArgumentOutOfRangeException(nameof(state));
    }

    Block.Edit Edit(GridPoint root)
    {
        if (!pending.TryGetValue(root, out var patch)) pending.Add(root, patch = new(current.Find(root)));
        return patch;
    }

    /// <summary>Replace any 4, 8 or 16 cell cube. All arguments are validated before staging.</summary>
    public void Replace(GridPoint p, int size, PointOccupancy state)
    {
        if (size is not (4 or 8 or 16)) throw new ArgumentOutOfRangeException(nameof(size));
        p.Validate(size);
        ValidateState(state);
        if (p.Aligned(size))
        {
            Edit(p.Root).Fill(Address.Encode(p) >> 6, size * size * size / 64, state);
            return;
        }
        for (int z = 0; z < size; z++)
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    var q = new GridPoint(p.X + x, p.Y + y, p.Z + z);
                    Edit(q.Root).Set(Address.Encode(q), state);
                }
    }
    public void Discard()
    {
        pending.Clear();
        // Retain a small working table but release large bursts even when no further edits arrive.
        if (Capacity > 64) pending.TrimExcess();
    }
    static void Expand(OccupancyView v, GridPoint k)
    {
        var lo = new GridPoint(k.X * 16, k.Y * 16, k.Z * 16);
        var hi = new GridPoint(lo.X + 16, lo.Y + 16, lo.Z + 16);
        v.Envelope = v.Envelope is GridBounds b ?
            new(new(Math.Min(lo.X, b.Min.X), Math.Min(lo.Y, b.Min.Y), Math.Min(lo.Z, b.Min.Z)),
                new(Math.Max(hi.X, b.Max.X), Math.Max(hi.Y, b.Max.Y), Math.Max(hi.Z, b.Max.Z))) : new(lo, hi);
    }
    readonly record struct Change(int Bucket, Row Record, bool WasPresent);
    /// <summary>Freeze changed roots and release a single observation. Semantic no-ops keep identity.</summary>
    public OccupancyView Publish()
    {
        if (pending.Count == 0) { Last = default; return current; }
        OccupancyView? next = null;
        var changes = new Change[pending.Count];
        int copied = 0, pos = 0, rescans = 0;
        long prior = 0, frozen = 0;
        bool rescan = false;
        foreach (var (key, edit) in pending)
        {
            int bucket = OccupancyView.Partition(key);
            var old = current.Find(key);
            var block = edit.Freeze();
            if (old.Same(block)) continue;
            next ??= new OccupancyView(current);
            prior += old.Bytes + old.GapBytes;
            frozen += block.Bytes + block.GapBytes;
            changes[pos++] = new(bucket, new(key, block), old.Present);
            if (next.Mode == Travel.Direct || old.Present == block.Present) continue;
            if (block.Present) Expand(next, key);
            else if (current.Envelope is GridBounds box &&
                (key.X * 16 == box.Min.X || key.Y * 16 == box.Min.Y || key.Z * 16 == box.Min.Z ||
                 key.X * 16 + 16 == box.Max.X || key.Y * 16 + 16 == box.Max.Y || key.Z * 16 + 16 == box.Max.Z)) rescan = true;
            if (next.Mode != Travel.Coarse) continue;
            if (ReferenceEquals(next.Summary, current.Summary))
                next.Summary = current.Summary == null ? new() : new(current.Summary);
            var group = new GridPoint(key.X >> 6, key.Y >> 6, key.Z >> 6);
            int count = checked(next.Summary!.GetValueOrDefault(group) + (block.Present ? 1 : -1));
            if (count == 0) next.Summary!.Remove(group); else next.Summary![group] = count;
        }
        if (next == null)
        {
            Last = default;
            Discard();
            return current;
        }
        copied = Merge(next.Rows, changes.AsSpan(0, pos), out int partitions);
        if (rescan)
        {
            next.Envelope = null;
            foreach (var item in next.Entries()) { Expand(next, item.Key); rescans++; }
        }
        Last = new(pos, copied, prior, frozen, rescans, partitions);
        Discard();
        Volatile.Write(ref current, next);
        return next;
    }
    // Merge complete signed keys within each touched bucket. Never mutate an acquired row array.
    static int Merge(Row[]?[] buckets, Span<Change> changes, out int partitions)
    {
        if (changes.Length > 1) changes.Sort(static (a, b) => a.Bucket != b.Bucket ?
            a.Bucket.CompareTo(b.Bucket) : OccupancyView.Compare(a.Record.Key, b.Record.Key));
        partitions = 0;
        int copied = 0;
        for (int start = 0; start < changes.Length;)
        {
            partitions++;
            int b = changes[start].Bucket;
            var old = buckets[b] ?? [];
            int end = start, length = old.Length;
            while (end < changes.Length && changes[end].Bucket == b)
            {
                ref readonly var c = ref changes[end++];
                length += (c.Record.Value.Present ? 1 : 0) - (c.WasPresent ? 1 : 0);
            }
            var rows = length == 0 ? Array.Empty<Row>() : new Row[length];
            int i = 0, k = 0;
            for (int j = start; j < end; j++)
            {
                var item = changes[j].Record;
                while (i < old.Length && OccupancyView.Compare(old[i].Key, item.Key) < 0) rows[k++] = old[i++];
                if (changes[j].WasPresent) i++;
                if (item.Value.Present) rows[k++] = item;
            }
            old.AsSpan(i).CopyTo(rows.AsSpan(k));
            buckets[b] = length == 0 ? null : rows;
            copied += length; start = end;
        }
        return copied;
    }
}
