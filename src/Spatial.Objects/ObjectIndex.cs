namespace Spatial.Objects;

/// <summary>Nonempty half-open box, in the application's signed grid.</summary>
public readonly record struct Box(long X, long Y, long Z, long EndX, long EndY, long EndZ)
{
    public void Validate()
    {
        if (X >= EndX || Y >= EndY || Z >= EndZ) throw new ArgumentException("Invalid object bounds");
    }

    /// <summary>Both boxes must be valid. Touching faces alone do not overlap.</summary>
    public bool Overlaps(Box b) => X < b.EndX && EndX > b.X &&
        Y < b.EndY && EndY > b.Y && Z < b.EndZ && EndZ > b.Z;
}

/// <summary>One writer. Point queries use a unit box. Publish after registration, movement or removal.</summary>
public sealed class ObjectIndex
{
    private readonly SortedDictionary<long, Box> items = new();
    private ObjectView current = new(0, []);
    private bool dirty;
    public void Set(long id, Box bounds)
    {
        bounds.Validate();
        if (items.TryGetValue(id, out var old) && old == bounds) return;
        items[id] = bounds;
        dirty = true;
    }

    public bool Remove(long id)
    {
        if (!items.Remove(id)) return false;
        dirty = true;
        return true;
    }

    public ObjectView Acquire() => Volatile.Read(ref current);

    public ObjectView Publish()
    {
        if (!dirty) return current;
        var next = new ObjectView(checked(current.Revision + 1), items.ToArray());
        Volatile.Write(ref current, next);
        dirty = false;
        return next;
    }
}

public sealed class ObjectView
{
    private readonly KeyValuePair<long, Box>[] entries;
    public long Revision { get; }
    internal ObjectView(long revision, KeyValuePair<long, Box>[] entries) =>
        (Revision, this.entries) = (revision, entries);

    /// <summary>Write IDs in ascending order. The returned total can exceed the output capacity.</summary>
    public int Query(Box bounds, Span<long> ids)
    {
        bounds.Validate();
        int total = 0;
        foreach (var (id, box) in entries)
        {
            if (!box.Overlaps(bounds)) continue;
            if (total < ids.Length) ids[total] = id;
            total++;
        }
        return total;
    }
}
