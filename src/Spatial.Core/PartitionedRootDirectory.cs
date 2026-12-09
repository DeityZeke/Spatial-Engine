using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace SpatialLab;

internal enum RootDirectoryMode { Flat, Hash64, Hash256, Spatial256 }

internal static class RootPartitioning
{
    public static int Count(RootDirectoryMode mode) => mode switch
    {
        RootDirectoryMode.Hash64 => 64,
        RootDirectoryMode.Hash256 or RootDirectoryMode.Spatial256 => 256,
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    public static int Index(GridPoint key, RootDirectoryMode mode) => Index(key,
        mode == RootDirectoryMode.Spatial256 ? 3 : 0, Count(mode) - 1);

    public static int Index(GridPoint key, int shift, int mask)
    {
        unchecked
        {
            ulong value = (ulong)(key.X >> shift) * 0x9E3779B185EBCA87UL
                ^ BitOperations.RotateLeft((ulong)(key.Y >> shift) * 0xC2B2AE3D27D4EB4FUL, 21)
                ^ BitOperations.RotateLeft((ulong)(key.Z >> shift) * 0x165667B19E3779F9UL, 42);
            value ^= value >> 33;
            value *= 0xFF51AFD7ED558CCDUL;
            return (int)(value ^ (value >> 33)) & mask;
        }
    }
}

// Logical per-snapshot counts. Backing allocations shared between snapshots are tracked separately.
internal readonly record struct RootDirectorySummary(GridBounds Bounds, TreeMemory Memory)
{
    public static RootDirectorySummary Empty => new(BrickCoordinates.EmptyBounds, default);

    public static TreeMemory Replace(TreeMemory current, TreeMemory before, TreeMemory after)
    {
        checked
        {
            return new TreeMemory(
                (int)((long)current.Roots - before.Roots + after.Roots),
                (int)((long)current.Nodes - before.Nodes + after.Nodes),
                (int)((long)current.ResidentBricks - before.ResidentBricks + after.ResidentBricks),
                (int)((long)current.NonresidentBricks - before.NonresidentBricks + after.NonresidentBricks),
                current.OccupiedVoxels - before.OccupiedVoxels + after.OccupiedVoxels,
                current.NodeBytes - before.NodeBytes + after.NodeBytes,
                current.TerminalBytes - before.TerminalBytes + after.TerminalBytes,
                (int)((long)current.Groups - before.Groups + after.Groups),
                (int)((long)current.Pages - before.Pages + after.Pages),
                (int)((long)current.PageBranches - before.PageBranches + after.PageBranches),
                (int)((long)current.CompactTerminals - before.CompactTerminals + after.CompactTerminals),
                (int)((long)current.AvailabilityBytes - before.AvailabilityBytes + after.AvailabilityBytes),
                (int)((long)current.OmittedNodes - before.OmittedNodes + after.OmittedNodes),
                (int)((long)current.CompressedPaths - before.CompressedPaths + after.CompressedPaths),
                (int)((long)current.PathLogicalLevels - before.PathLogicalLevels + after.PathLogicalLevels));
        }
    }

    public static bool MayContract(GridBounds aggregate, GridBounds before, GridBounds after) =>
        (before.Min.X == aggregate.Min.X && after.Min.X > before.Min.X)
        || (before.Min.Y == aggregate.Min.Y && after.Min.Y > before.Min.Y)
        || (before.Min.Z == aggregate.Min.Z && after.Min.Z > before.Min.Z)
        || (before.Max.X == aggregate.Max.X && after.Max.X < before.Max.X)
        || (before.Max.Y == aggregate.Max.Y && after.Max.Y < before.Max.Y)
        || (before.Max.Z == aggregate.Max.Z && after.Max.Z < before.Max.Z);
}

internal readonly record struct RootDirectoryWork(int PartitionsChanged, int PartitionsShared, int EntriesCopied,
    long EntrySlotBytesCopied, int ReferencesCopied, int PartitionRootsScanned, int GlobalPartitionSummariesScanned);

internal readonly record struct RootDirectoryOccupancy(int Slots, int Nonempty, int Smallest, int Largest);

internal interface IRootLookup<TRoot> where TRoot : class
{
    bool TryGet(GridPoint key, out TRoot root);
}

internal readonly record struct FlatRootLookup<TRoot>(Dictionary<GridPoint, TRoot> Roots) : IRootLookup<TRoot>
    where TRoot : class
{
    public bool TryGet(GridPoint key, out TRoot root) => Roots.TryGetValue(key, out root!);
}

internal readonly record struct PartitionRootLookup<TRoot, TCursor>(PartitionedRootDirectory<TRoot, TCursor> Roots)
    : IRootLookup<TRoot> where TRoot : class, ITreeRoot<TCursor>
{
    public bool TryGet(GridPoint key, out TRoot root) => Roots.TryGet(key, out root);
}

internal sealed class PartitionedRootDirectory<TRoot, TCursor> where TRoot : class, ITreeRoot<TCursor>
{
    private const int EntrySlotBytes = 40; // x64 Dictionary entry: 8 hash/link + 24 key + 8 reference.
    private readonly Partition?[] _parts;
    private readonly int _shift;
    private readonly int _mask;
    private readonly int _nonempty;

    public PartitionedRootDirectory(RootDirectoryMode mode)
        : this(new Partition?[RootPartitioning.Count(mode)], mode, RootDirectorySummary.Empty, 0) { }

    private PartitionedRootDirectory(Partition?[] parts, RootDirectoryMode mode, RootDirectorySummary summary, int nonempty)
    {
        _parts = parts;
        Mode = mode;
        _shift = mode == RootDirectoryMode.Spatial256 ? 3 : 0;
        _mask = parts.Length - 1;
        Summary = summary;
        _nonempty = nonempty;
    }

    public RootDirectoryMode Mode { get; }
    public RootDirectorySummary Summary { get; }

    public bool TryGet(GridPoint key, out TRoot root)
    {
        var part = _parts[RootPartitioning.Index(key, _shift, _mask)];
        if (part is not null)
            return part.Entries.TryGetValue(key, out root!);
        root = null!;
        return false;
    }

    public IEnumerable<KeyValuePair<GridPoint, TRoot>> Entries()
    {
        foreach (var partition in _parts)
            if (partition is not null)
                foreach (var pair in partition.Entries)
                    yield return pair;
    }

    public RootDirectoryOccupancy Occupancy()
    {
        int min = int.MaxValue, max = 0;
        foreach (var part in _parts)
        {
            if (part is null)
                continue;
            min = Math.Min(min, part.Entries.Count);
            max = Math.Max(max, part.Entries.Count);
        }

        return new RootDirectoryOccupancy(_parts.Length, _nonempty, _nonempty == 0 ? 0 : min, max);
    }

    public void Account(SnapshotAccounting accounting, Action<TRoot> accountRoot)
    {
        accounting.DirectoryTable(_parts);
        foreach (var part in _parts)
        {
            if (part is null || !accounting.DirectoryPartition(part))
                continue;
            accounting.Directory(part.Entries);
            foreach (var root in part.Entries.Values)
                accountRoot(root);
        }
    }

    private sealed record Partition(Dictionary<GridPoint, TRoot> Entries, RootDirectorySummary Summary);

    // Owns only unpublished dictionaries and never mutates the source table or its partitions.
    internal sealed class Edit(PartitionedRootDirectory<TRoot, TCursor> before, TreePublicationTrace? trace)
    {
        private readonly Dictionary<int, Pending> _changed = [];
        private int _entriesCopied;
        private bool _completed;

        public void Replace(GridPoint key, TRoot? prior, TRoot? next)
        {
            if (_completed)
                throw new InvalidOperationException("Directory changes are already completed.");
            if (ReferenceEquals(prior, next))
                return;

            int index = RootPartitioning.Index(key, before._shift, before._mask);
            ref var pending = ref CollectionsMarshal.GetValueRefOrAddDefault(_changed, index, out bool exists);
            if (!exists)
            {
                var source = before._parts[index];
                long copyStart = trace is null ? 0 : Stopwatch.GetTimestamp();
                pending.Entries = source is null ? [] : new(source.Entries);
                if (trace is not null)
                    trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - copyStart;
                _entriesCopied = checked(_entriesCopied + (source?.Entries.Count ?? 0));
                pending.Summary = source?.Summary ?? RootDirectorySummary.Empty;
            }

            long replaceStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            if (next is null)
                pending.Entries.Remove(key);
            else
                pending.Entries[key] = next;
            if (trace is not null)
                trace.RootReplaceTicks += Stopwatch.GetTimestamp() - replaceStart;

            long summaryStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            var bounds = pending.Summary.Bounds;
            var nextBounds = next?.Bounds ?? BrickCoordinates.EmptyBounds;
            pending.Rescan |= prior is not null && RootDirectorySummary.MayContract(bounds, prior.Bounds, nextBounds);
            pending.Summary = new RootDirectorySummary(BrickCoordinates.Union(bounds, nextBounds),
                RootDirectorySummary.Replace(pending.Summary.Memory, prior?.Memory ?? default, next?.Memory ?? default));
            if (trace is not null)
                trace.DirectorySummaryTicks += Stopwatch.GetTimestamp() - summaryStart;
        }

        public (PartitionedRootDirectory<TRoot, TCursor> Directory, RootDirectoryWork Work) Complete()
        {
            if (_completed)
                throw new InvalidOperationException("Directory changes are already completed.");
            _completed = true;
            if (_changed.Count == 0)
                return (before, new RootDirectoryWork(0, before._nonempty, 0, 0, 0, 0, 0));

            long copyStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            var parts = (Partition?[])before._parts.Clone();
            if (trace is not null)
                trace.DirectoryCopyTicks += Stopwatch.GetTimestamp() - copyStart;
            long summaryStart = trace is null ? 0 : Stopwatch.GetTimestamp();
            var summary = before.Summary;
            int nonempty = before._nonempty, shared = nonempty, scannedRoots = 0, scannedPartitions = 0;
            bool rescan = false;
            foreach (var (index, pending) in _changed)
            {
                var previous = parts[index];
                var old = previous?.Summary ?? RootDirectorySummary.Empty;
                var next = RootDirectorySummary.Empty;
                if (previous is not null)
                {
                    nonempty--;
                    shared--;
                }

                if (pending.Entries.Count == 0)
                    parts[index] = null;
                else
                {
                    next = pending.Summary;
                    if (pending.Rescan)
                    {
                        var bounds = BrickCoordinates.EmptyBounds;
                        foreach (var root in pending.Entries.Values)
                            bounds = BrickCoordinates.Union(bounds, root.Bounds);
                        scannedRoots = checked(scannedRoots + pending.Entries.Count);
                        next = next with { Bounds = bounds };
                    }
                    parts[index] = new Partition(pending.Entries, next);
                    nonempty++;
                }

                rescan |= previous is not null && RootDirectorySummary.MayContract(summary.Bounds, old.Bounds, next.Bounds);
                summary = new RootDirectorySummary(BrickCoordinates.Union(summary.Bounds, next.Bounds),
                    RootDirectorySummary.Replace(summary.Memory, old.Memory, next.Memory));
            }

            if (summary.Memory.Roots == 0)
                summary = RootDirectorySummary.Empty;
            else if (rescan)
            {
                var bounds = BrickCoordinates.EmptyBounds;
                foreach (var part in parts)
                    if (part is not null)
                    {
                        bounds = BrickCoordinates.Union(bounds, part.Summary.Bounds);
                        scannedPartitions++;
                    }
                summary = summary with { Bounds = bounds };
            }

            if (trace is not null)
                trace.DirectorySummaryTicks += Stopwatch.GetTimestamp() - summaryStart;
            var work = new RootDirectoryWork(_changed.Count, shared, _entriesCopied, (long)_entriesCopied * EntrySlotBytes,
                parts.Length, scannedRoots, scannedPartitions);
            return (new PartitionedRootDirectory<TRoot, TCursor>(parts, before.Mode, summary, nonempty), work);
        }

        private struct Pending
        {
            public Dictionary<GridPoint, TRoot> Entries;
            public RootDirectorySummary Summary;
            public bool Rescan;
        }
    }
}
