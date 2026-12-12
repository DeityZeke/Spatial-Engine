using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SpatialLab;

// A one-root count is at most 2^90 and a directory has at most Int32.MaxValue entries.
// Unsigned 128-bit subtotals are exact even when the public snapshot totals need BigInteger.
internal readonly record struct UniformDirectorySummary(GridBounds Bounds, int Count, UInt128 Occupied, UInt128 Unavailable)
{
    public static UniformDirectorySummary Empty => new(BrickCoordinates.EmptyBounds, 0, 0, 0);

    public static UniformDirectorySummary ForRoot(GridPoint key, Coverage root, int shift)
    {
        if (root.Kind == CoverageKind.Empty)
            return Empty;
        var summary = root.Summarize(shift);
        return new(CoverageSummary.Translate(summary.Bounds, TreeCoordinates.RootMin(key, shift)), 1, summary.Occupied, summary.Unavailable);
    }

    public UniformDirectorySummary Replace(UniformDirectorySummary old, UniformDirectorySummary next) =>
        new(BrickCoordinates.Union(Bounds, next.Bounds), checked(Count - old.Count + next.Count),
            checked(Occupied - old.Occupied + next.Occupied), checked(Unavailable - old.Unavailable + next.Unavailable));
}

internal sealed class UniformRootDirectory
{
    internal static int EntryBytes => 8 + 24 + Coverage.SlotBytes;
    private readonly Partition?[] _parts;
    private readonly int _mask;
    private readonly int _nonempty;

    public UniformRootDirectory(RootDirectoryMode mode)
        : this(new Partition?[RootPartitioning.Count(mode)], mode, UniformDirectorySummary.Empty, 0) { }

    private UniformRootDirectory(Partition?[] parts, RootDirectoryMode mode, UniformDirectorySummary summary, int nonempty)
    {
        _parts = parts;
        _mask = parts.Length - 1;
        Mode = mode;
        Summary = summary;
        _nonempty = nonempty;
    }

    public RootDirectoryMode Mode { get; }
    public UniformDirectorySummary Summary { get; }
    public int Partitions => _parts.Length;
    public int Nonempty => _nonempty;
    public int Index(GridPoint key) => RootPartitioning.Index(key, 0, _mask);

    public bool TryGet(GridPoint key, out Coverage root)
    {
        if (_parts[Index(key)] is { } part)
            return part.Entries.TryGetValue(key, out root);
        root = default;
        return false;
    }

    public object? PartitionIdentity(GridPoint key) => _parts[Index(key)];
    public object TableIdentity => _parts;

    public void Populations(Span<int> counts)
    {
        if (counts.Length < _parts.Length)
            throw new ArgumentException("One counter is required for each partition.", nameof(counts));
        for (int i = 0; i < _parts.Length; i++)
            counts[i] = _parts[i]?.Entries.Count ?? 0;
    }

    public void Account(UniformAccounting accounting, UniformLayout layout)
    {
        if (!accounting.AccountDirectoryTable(this, _parts, _parts.Length))
            return;
        foreach (var part in _parts)
        {
            if (part is null || !accounting.AccountPartition(part))
                continue;
            accounting.Account(part.Entries, layout);
        }
    }

    private sealed record Partition(Dictionary<GridPoint, Coverage> Entries, UniformDirectorySummary Summary);

    public struct Enumerator
    {
        private readonly Partition?[]? _parts;
        private int _next;
        private Dictionary<GridPoint, Coverage>.Enumerator _entries;

        public Enumerator(Dictionary<GridPoint, Coverage> roots) => _entries = roots.GetEnumerator();
        public Enumerator(UniformRootDirectory directory) => _parts = directory._parts;
        public readonly KeyValuePair<GridPoint, Coverage> Current => _entries.Current;

        public bool MoveNext()
        {
            if (_parts is null)
                return _entries.MoveNext();
            if (_next != 0 && _entries.MoveNext())
                return true;
            while (_next < _parts.Length)
            {
                var part = _parts[_next++];
                if (part is null)
                    continue;
                _entries = part.Entries.GetEnumerator();
                if (_entries.MoveNext())
                    return true;
            }
            return false;
        }

        public readonly Enumerator GetEnumerator() => this;
    }

    // Only the writer owns pending dictionaries. Complete transfers them to immutable partitions.
    internal sealed class Edit(UniformRootDirectory before, int shift, UniformResolveTrace? trace)
    {
        private readonly Dictionary<int, Pending> _changed = [];
        private int _copied;

        public void Replace(GridPoint key, Coverage prior, Coverage next)
        {
            int index = before.Index(key);
            ref var pending = ref CollectionsMarshal.GetValueRefOrAddDefault(_changed, index, out bool found);
            if (!found)
            {
                long start = trace is null ? 0 : Stopwatch.GetTimestamp();
                var source = before._parts[index];
                pending.Entries = source is null ? [] : new(source.Entries);
                pending.Summary = source?.Summary ?? UniformDirectorySummary.Empty;
                _copied = checked(_copied + (source?.Entries.Count ?? 0));
                if (trace is not null)
                    trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;
            }
            long replaceStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            if (next.Kind == CoverageKind.Empty)
                pending.Entries.Remove(key);
            else
                pending.Entries[key] = next;
            if (trace is not null)
                trace.RootReplaceTicks += Stopwatch.GetTimestamp() - replaceStart;

            long summaryStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            var old = UniformDirectorySummary.ForRoot(key, prior, shift);
            var updated = UniformDirectorySummary.ForRoot(key, next, shift);
            pending.Rescan |= old.Count != 0 && RootDirectorySummary.MayContract(pending.Summary.Bounds, old.Bounds, updated.Bounds);
            pending.Summary = pending.Summary.Replace(old, updated);
            if (trace is not null)
                trace.SnapshotReductionTicks += Stopwatch.GetTimestamp() - summaryStart;
        }

        public UniformRootDirectory Complete(out RootDirectoryWork work)
        {
            long start = trace is null ? 0 : Stopwatch.GetTimestamp();
            var parts = (Partition?[])before._parts.Clone();
            if (trace is not null)
                trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - start;

            long summaryStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            var total = before.Summary;
            int nonempty = before._nonempty, shared = nonempty;
            int scannedRoots = 0, scannedParts = 0;
            bool rescan = false;
            foreach (var (index, pending) in _changed)
            {
                var prior = parts[index];
                var old = prior?.Summary ?? UniformDirectorySummary.Empty;
                if (prior is not null)
                {
                    nonempty--;
                    shared--;
                }

                var next = UniformDirectorySummary.Empty;
                if (pending.Entries.Count == 0)
                    parts[index] = null;
                else
                {
                    next = pending.Summary;
                    if (pending.Rescan)
                    {
                        var bounds = BrickCoordinates.EmptyBounds;
                        foreach (var (key, root) in pending.Entries)
                            bounds = BrickCoordinates.Union(bounds, UniformDirectorySummary.ForRoot(key, root, shift).Bounds);
                        next = next with { Bounds = bounds };
                        scannedRoots = checked(scannedRoots + pending.Entries.Count);
                    }
                    parts[index] = new(pending.Entries, next);
                    nonempty++;
                }
                rescan |= prior is not null && RootDirectorySummary.MayContract(total.Bounds, old.Bounds, next.Bounds);
                total = total.Replace(old, next);
            }

            if (total.Count == 0)
                total = UniformDirectorySummary.Empty;
            else if (rescan)
            {
                var bounds = BrickCoordinates.EmptyBounds;
                foreach (var part in parts)
                {
                    if (part is null)
                        continue;
                    bounds = BrickCoordinates.Union(bounds, part.Summary.Bounds);
                    scannedParts++;
                }
                total = total with { Bounds = bounds };
            }

            if (trace is not null)
            {
                trace.SnapshotReductionTicks += Stopwatch.GetTimestamp() - summaryStart;
                trace.DirectoryRootsInspected += scannedRoots;
            }
            work = new(_changed.Count, shared, _copied, EntryBytes * (long)_copied, parts.Length, scannedRoots, scannedParts);
            return new(parts, before.Mode, total, nonempty);
        }

        private struct Pending
        {
            public Dictionary<GridPoint, Coverage> Entries;
            public UniformDirectorySummary Summary;
            public bool Rescan;
        }
    }
}
