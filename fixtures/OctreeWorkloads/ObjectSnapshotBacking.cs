using System.Runtime.CompilerServices;

namespace SpatialLab;

internal readonly record struct ObjectHandle(int Id, int Generation);
internal readonly record struct ObjectEntry(WorkloadItem Item, int Generation)
{
    public bool Active => Generation > 0;
}

internal sealed class ObjectBackingAccount
{
    public readonly HashSet<object> Seen = new(ReferenceEqualityComparer.Instance);
    public readonly SnapshotAccounting Presence = new();
    public long Associations, Payload;
    public long Spatial => Presence.ReservedBytes + Presence.GroupHeaderEstimateBytes;
    public long Total => Associations + Payload + Spatial;
}

internal sealed class ObjectPayloadPages
{
    private readonly ObjectEntry[]?[] _pages;
    private readonly int _pageSize;
    private static readonly int EntryBytes = Unsafe.SizeOf<ObjectEntry>();

    public ObjectPayloadPages(int capacity, int pageSize)
        : this(new ObjectEntry[]?[(capacity - 1) / pageSize + 1], capacity, pageSize) { }

    private ObjectPayloadPages(ObjectEntry[]?[] pages, int capacity, int pageSize)
    {
        _pages = pages;
        Capacity = capacity;
        _pageSize = pageSize;
    }

    public int Capacity { get; }
    public ObjectEntry Entry(int id) => _pages[id / _pageSize] is { } page ? page[id % _pageSize] : default;
    public object? Dependency(int id) => _pages[id / _pageSize];

    public ObjectPayloadPages Apply(Dictionary<int, ObjectEntry> changes, out int pagesChanged, out long copiedBytes)
    {
        var next = (ObjectEntry[]?[])_pages.Clone();
        pagesChanged = 0;
        copiedBytes = 8L * next.Length;
        foreach (var (id, entry) in changes)
        {
            int index = id / _pageSize;
            var page = next[index];
            if (ReferenceEquals(page, _pages[index]))
            {
                next[index] = page is null ? new ObjectEntry[Math.Min(_pageSize, Capacity - index * _pageSize)] : (ObjectEntry[])page.Clone();
                pagesChanged++;
                if (page is not null) copiedBytes += (long)page.Length * EntryBytes;
                page = next[index];
            }
            page![id % _pageSize] = entry;
        }
        return new(next, Capacity, _pageSize);
    }

    public void Account(ObjectBackingAccount account)
    {
        if (!account.Seen.Add(this))
            return;
        account.Payload += 56 + 8L * _pages.Length;
        foreach (var page in _pages)
            if (page is not null && account.Seen.Add(page))
                account.Payload += 24 + (long)page.Length * EntryBytes;
    }
}

internal sealed class ImmutableAssociationDirectory
{
    private readonly Dictionary<GridPoint, ImmutableAssociationTerminal>?[] _parts;

    public ImmutableAssociationDirectory(int partitions) : this(new Dictionary<GridPoint, ImmutableAssociationTerminal>?[partitions]) { }
    private ImmutableAssociationDirectory(Dictionary<GridPoint, ImmutableAssociationTerminal>?[] parts) => _parts = parts;

    private int Index(GridPoint key) => key.GetHashCode() & (_parts.Length - 1);
    public ImmutableAssociationTerminal? At(GridPoint terminal) => _parts[Index(terminal)]?.GetValueOrDefault(terminal);

    public ImmutableAssociationDirectory Apply(Dictionary<GridPoint, ImmutableAssociationTerminal?> changes, out int partsChanged,
        out long copiedBytes, out long reconstructedBytes)
    {
        partsChanged = 0;
        copiedBytes = 0;
        reconstructedBytes = 0;
        if (changes.Count == 0)
            return this;
        var next = (Dictionary<GridPoint, ImmutableAssociationTerminal>?[])_parts.Clone();
        copiedBytes = 8L * next.Length;
        foreach (var (key, terminal) in changes)
        {
            int index = Index(key);
            var part = next[index];
            if (ReferenceEquals(part, _parts[index]))
            {
                next[index] = part is null ? [] : new(part);
                partsChanged++;
                copiedBytes += (part?.Count ?? 0) * 32L;
                part = next[index];
            }
            if (terminal is null)
                part!.Remove(key);
            else
            {
                part![key] = terminal;
                reconstructedBytes += terminal.BackingBytes;
            }
        }
        // Empty shards can be reclaimed with their last referencing view.
        for (int i = 0; i < next.Length; i++)
            if (next[i] is { Count: 0 })
                next[i] = null;
        return new(next);
    }

    public void Account(ObjectBackingAccount account)
    {
        if (!account.Seen.Add(this))
            return;
        account.Associations += 48 + _parts.Length * 8L;
        foreach (var part in _parts)
        {
            if (part is null || !account.Seen.Add(part))
                continue;
            account.Associations += 128 + part.Capacity * 44L;
            foreach (var terminal in part.Values)
                if (account.Seen.Add(terminal))
                    account.Associations += terminal.BackingBytes;
        }
    }
}
