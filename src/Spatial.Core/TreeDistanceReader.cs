using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum DistanceOrder : byte { DepthFirst, NearFirst, BestFirst, SortedChildren }
internal enum DistanceStop : byte { Complete, WorkBudget, FrontierCapacity, OutputCapacity }
internal readonly record struct DistanceReadResult(DistanceStop Stop, bool RelevantUnavailable)
{
    public bool IsExact => Stop == DistanceStop.Complete && !RelevantUnavailable;
}

internal readonly record struct DistanceOptions(DistanceOrder Order, bool ReuseAxes = false, bool CutoffMask = false,
    bool SeedLocal = false, bool RootIndex = false, int FrontierCapacity = 16384, int MaxWork = int.MaxValue,
    bool SeedBest = false);

internal interface IDistanceSink
{
    UInt128 Cutoff { get; }
    bool Offer(GridPoint cell, UInt128 lowerBound);
    bool AcceptSolid(GridPoint min, int shift, LatticeDistance metric) => false;
}

internal sealed class DistanceScratch
{
    internal readonly PriorityQueue<DistanceNode, UInt128> Frontier = new();
    public int Capacity => Frontier.EnsureCapacity(0);
    public static int EntryBytes => Unsafe.SizeOf<(DistanceNode, UInt128)>();
}

internal sealed class DistanceTrace
{
    public long RootProbes, ResidentRoots, RootIndexNodes, RootsEntered, Branches, Paths, Terminals, ChildBounds, TerminalBounds;
    public long Rejected, Pushes, Pops, Bins, AxisGroups, MaskedChildren, Seeds;
    public int PeakFrontier;
    public long BoundsBeforeCutoff = -1;
    public List<DistanceVisit>? Visits { get; init; }

    internal void Visit(GridPoint min, int shift, UInt128 cutoff)
    {
        if (Visits is { Count: < 512 } visits)
            visits.Add(new(min, shift, cutoff));
    }
}

internal readonly record struct DistanceVisit(GridPoint Min, int Shift, UInt128 Cutoff);

internal sealed partial class TreeSnapshot
{
    public DistanceReadResult ReadNearest<TSink>(GridPoint query, int scale, ref TSink sink, DistanceScratch scratch,
        DistanceOptions options, DistanceTrace? trace = null) where TSink : struct, IDistanceSink
    {
        ArgumentOutOfRangeException.ThrowIfNegative(options.FrontierCapacity);
        ArgumentOutOfRangeException.ThrowIfNegative(options.MaxWork);
        var metric = new LatticeDistance(query, scale, Bounds);
        scratch.Frontier.Clear();
        if (Memory.Roots == 0)
            return default;
        try
        {
            if (SiblingRoots is null && PartitionedSiblings is null)
                return Start<PackedTreeRoot, PackedCursor, DistancePacked, TSink>(PackedRoots, PartitionedPacked, ref sink, scratch, metric, options, trace);
            if (Compress)
                return Start<SiblingTreeRoot, SiblingCursor, DistanceSiblingPaths, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
            if (Pages == TreePageMode.None)
                return Start<SiblingTreeRoot, SiblingCursor, DistanceSiblings, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
            if (Pages == TreePageMode.UpperCompressedPages)
                return Start<SiblingTreeRoot, SiblingCursor, DistanceUpperPages, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
            if (ParentColumnWriter.UsesPaths(Pages))
                return Start<SiblingTreeRoot, SiblingCursor, DistanceColumnPaths, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
            if (ParentColumnWriter.Enabled(Pages))
                return Start<SiblingTreeRoot, SiblingCursor, DistanceColumns, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
            return Start<SiblingTreeRoot, SiblingCursor, DistancePages, TSink>(SiblingRoots, PartitionedSiblings, ref sink, scratch, metric, options, trace);
        }
        finally { scratch.Frontier.Clear(); }
    }

    private DistanceReadResult Start<TRoot, TCursor, TStorage, TSink>(Dictionary<GridPoint, TRoot>? flat,
        PartitionedRootDirectory<TRoot, TCursor>? partitioned, ref TSink sink, DistanceScratch scratch, LatticeDistance metric,
        DistanceOptions options, DistanceTrace? trace)
        where TRoot : class, ITreeRoot<TCursor>
        where TStorage : struct, IDistanceTreeStorage
        where TSink : struct, IDistanceSink
    {
        var run = new DistanceRun<TStorage, TSink>(metric, MaxStep, options, scratch, sink, trace);
        int shift = Lattice.MaxDepth;
        var local = TreeCoordinates.RootOf(metric.Query, shift + metric.Scale);
        bool best = options.Order == DistanceOrder.BestFirst;
        bool seeded = false;
        if (options.SeedLocal && Probe(local, out var initial, ref run))
        {
            seeded = true;
            if (trace is not null) trace.Seeds++;
            Enter(local, initial, shift, options.SeedBest, ref run);
            if (options.SeedBest)
                run.Drain();
        }
        if (run.Active)
        {
            var clip = RegionGeometry.Clip(Bounds, metric.Envelope(run.Sink.Cutoff));
            if (!RegionGeometry.Empty(clip))
            {
                if (!RegionGeometry.ScanResidents(clip, shift, Memory.Roots, RegionRoots.Adaptive))
                {
                    var first = TreeCoordinates.RootOf(clip.Min, shift);
                    var last = RegionGeometry.RootEnd(clip, shift);
                    for (long z = first.Z; z <= last.Z && run.Active; z++)
                    for (long y = first.Y; y <= last.Y && run.Active; y++)
                    for (long x = first.X; x <= last.X && run.Active; x++)
                    {
                        GridPoint key = new(x, y, z);
                        if ((!options.SeedLocal || key != local) && Probe(key, out var value, ref run))
                            Enter(key, value, shift, best, ref run);
                    }
                }
                else if (options.RootIndex && Accelerator is { } index)
                    ScanIndex(index.Nodes, 0, shift, local, seeded, best, ref run);
                else if (flat is not null)
                {
                    foreach (var pair in flat)
                        if (!Resident(pair, shift, local, seeded, best, ref run))
                            break;
                }
                else
                {
                    foreach (var pair in partitioned!.Entries())
                        if (!Resident(pair, shift, local, seeded, best, ref run))
                            break;
                }
            }
        }
        run.Drain();
        sink = run.Sink;
        return run.Result;

        bool Probe(GridPoint key, out TRoot root, ref DistanceRun<TStorage, TSink> reader)
        {
            root = null!;
            if (!reader.Advance())
                return false;
            if (trace is not null) trace.RootProbes++;
            return flat is not null ? flat.TryGetValue(key, out root!) : partitioned!.TryGet(key, out root);
        }

        void ScanIndex(ReadOnlySpan<RootIndexNode> nodes, int i, int depth, GridPoint seed, bool usedSeed, bool ordered,
            ref DistanceRun<TStorage, TSink> reader)
        {
            if (!reader.Advance())
                return;
            if (trace is not null) trace.RootIndexNodes++;
            ref readonly var node = ref nodes[i];
            if (metric.Lower(node.Bounds) > reader.Sink.Cutoff)
                return;
            if (node.Leaf)
            {
                var key = TreeCoordinates.RootOf(node.Bounds.Min, depth);
                if ((!usedSeed || key != seed) && Probe(key, out var root, ref reader))
                    Enter(key, root, depth, ordered, ref reader);
                return;
            }
            int left = i + 1, right = node.Right;
            if (metric.Lower(nodes[right].Bounds) < metric.Lower(nodes[left].Bounds))
                (left, right) = (right, left);
            ScanIndex(nodes, left, depth, seed, usedSeed, ordered, ref reader);
            if (reader.Active)
                ScanIndex(nodes, right, depth, seed, usedSeed, ordered, ref reader);
        }
    }

    private static bool Resident<TRoot, TStorage, TSink>(KeyValuePair<GridPoint, TRoot> pair, int shift, GridPoint local, bool seeded,
        bool best, ref DistanceRun<TStorage, TSink> run)
        where TRoot : class
        where TStorage : struct, IDistanceTreeStorage
        where TSink : struct, IDistanceSink
    {
        if (!run.Advance())
            return false;
        if (run.Trace is { } trace) trace.ResidentRoots++;
        if (!seeded || pair.Key != local)
            Enter(pair.Key, pair.Value, shift, best, ref run);
        return run.Active;
    }

    private static void Enter<TRoot, TStorage, TSink>(GridPoint key, TRoot root, int shift, bool best, ref DistanceRun<TStorage, TSink> run)
        where TRoot : class
        where TStorage : struct, IDistanceTreeStorage
        where TSink : struct, IDistanceSink
    {
        // Root wrappers supply tighter bounds than their nominal envelopes.
        (object? group, GridBounds bounds) = root switch
        {
            PackedTreeRoot packed => (packed.Full ? null : (object)packed, packed.Bounds),
            SiblingTreeRoot sibling => (sibling.Full ? null : sibling.Group, sibling.Bounds),
            _ => throw new InvalidOperationException("Unsupported distance root.")
        };
        var lower = run.Metric.Lower(bounds);
        if (lower > run.Sink.Cutoff)
            return;
        if (run.Trace is { } trace) trace.RootsEntered++;
        run.Schedule(new(group, TreeCoordinates.RootMin(key, shift), 0, shift), lower, best);
    }
}

internal ref struct DistanceRun<TStorage, TSink>(LatticeDistance metric, int maxStep, DistanceOptions options,
    DistanceScratch scratch, TSink sink, DistanceTrace? trace)
    where TStorage : struct, IDistanceTreeStorage
    where TSink : struct, IDistanceSink
{
    public readonly LatticeDistance Metric = metric;
    public TSink Sink = sink;
    public readonly DistanceTrace? Trace = trace;
    private readonly int _maxStep = maxStep;
    private readonly DistanceOptions _options = options;
    private readonly PriorityQueue<DistanceNode, UInt128> _frontier = scratch.Frontier;
    private int _remaining = options.MaxWork;
    private DistanceStop _stop;
    private UInt128 _unknown = UInt128.MaxValue;
    private UInt128 _cachedCutoff = UInt128.MaxValue;
    private GridBounds _cachedEnvelope;

    public readonly bool Active => _stop == DistanceStop.Complete;
    public readonly DistanceReadResult Result => new(_stop, _unknown != UInt128.MaxValue && _unknown <= Sink.Cutoff);

    public bool Advance()
    {
        if (!Active)
            return false;
        if (_remaining-- > 0)
            return true;
        _stop = DistanceStop.WorkBudget;
        return false;
    }

    public void Schedule(DistanceNode node, UInt128 bound, bool best)
    {
        if (bound > Sink.Cutoff)
        {
            if (Trace is { } rejected) rejected.Rejected++;
            return;
        }
        if (!best)
        {
            Visit(node, false);
            return;
        }
        if (_frontier.Count >= _options.FrontierCapacity)
        {
            _stop = DistanceStop.FrontierCapacity;
            return;
        }
        _frontier.Enqueue(node, bound);
        if (Trace is { } trace)
        {
            trace.Pushes++;
            trace.PeakFrontier = Math.Max(trace.PeakFrontier, _frontier.Count);
        }
    }

    public void Drain()
    {
        while (Active && _frontier.TryDequeue(out var node, out var distance))
        {
            if (Trace is { } trace) trace.Pops++;
            if (distance > Sink.Cutoff)
                break;
            Visit(node, true);
        }
        _frontier.Clear();
    }

    private void Visit(DistanceNode node, bool best)
    {
        if (!Advance())
            return;
        Trace?.Visit(node.Min, node.Shift, Sink.Cutoff);
        if (node.Full && Sink.AcceptSolid(node.Min, node.Shift, Metric))
            return;
        if (node.Shift == 2)
        {
            if (Trace is { } terminal) terminal.Terminals++;
            var brick = node.Full ? BrickEntry.FromBlock(new(ulong.MaxValue)) : TStorage.Terminal(node);
            if (brick.Nonresident)
                _unknown = UInt128.Min(_unknown, Metric.Lower(node.Min, 2));
            else
                Terminal(node.Min, brick.Block.Mask);
            return;
        }
        if (!node.Full && TStorage.TryPrefix(node, out var prefix, out var endpoint))
        {
            if (Trace is { } path) path.Paths++;
            int shift = node.Shift - prefix.Length;
            var min = prefix.Descendant(node.Min, node.Shift, prefix.Length);
            Schedule(new(prefix.EndpointFull ? null : endpoint, min, 0, shift), Metric.Lower(min, shift), best);
            return;
        }
        if (Trace is { } branch) branch.Branches++;
        int step = Math.Min(_maxStep, node.Shift - 2);
        var children = node.Full
            ? new DistanceBranch(SiblingTreeRoot.FanoutMask(step), ulong.MaxValue, null!, 0)
            : TStorage.Branch(node);
        Expand(node.Min, node.Shift - step, step, children, best);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Expand(GridPoint min, int shift, int step, DistanceBranch children, bool best)
    {
        ulong bits = children.Presence;
        if (_options.CutoffMask && BitOperations.PopCount(bits) >= 8 && Sink.Cutoff != UInt128.MaxValue)
        {
            if (Sink.Cutoff != _cachedCutoff)
            {
                _cachedCutoff = Sink.Cutoff;
                _cachedEnvelope = Metric.Envelope(_cachedCutoff);
            }
            var parent = TreeCoordinates.Box(min, 1L << (shift + step));
            if (!BrickCoordinates.Overlaps(parent, _cachedEnvelope))
                return;
            bits &= RegionGeometry.Mask(_cachedEnvelope, min, shift, step);
            if (Trace is { } mask) mask.MaskedChildren += BitOperations.PopCount(children.Presence ^ bits);
        }
        bool axes = _options.ReuseAxes && BitOperations.PopCount(bits) >= 8;
        Span<UInt128> distances = stackalloc UInt128[12];
        if (axes)
        {
            Metric.ChildAxes(min, shift, step, distances);
            if (Trace is { } axis) axis.AxisGroups++;
        }
        if (!best && _options.Order == DistanceOrder.SortedChildren && BitOperations.PopCount(bits) > 1)
        {
            Sorted(min, shift, children, bits, axes, distances);
            return;
        }
        if (!best && _options.Order != DistanceOrder.DepthFirst && bits != 0)
        {
            var closest = Metric.Closest(min, shift + step);
            int facing = TreeCoordinates.Key(closest, shift + Metric.Scale, step);
            ulong bit = 1UL << facing;
            if ((bits & bit) != 0)
            {
                bits ^= bit;
                Child(min, shift, children, facing, bit, axes, distances, false);
            }
        }
        while (bits != 0 && Active)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            ulong bit = 1UL << key;
            bits ^= bit;
            Child(min, shift, children, key, bit, axes, distances, best);
        }
    }

    private readonly record struct ChildPriority(UInt128 Bound, int Key) : IComparable<ChildPriority>
    {
        public int CompareTo(ChildPriority other) => Bound.CompareTo(other.Bound);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void Sorted(GridPoint min, int shift, DistanceBranch children, ulong bits, bool axes, scoped ReadOnlySpan<UInt128> distances)
    {
        Span<ChildPriority> order = stackalloc ChildPriority[BitOperations.PopCount(bits)];
        int count = 0;
        while (bits != 0)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            bits &= bits - 1;
            if (Trace is { } trace) trace.ChildBounds++;
            var bound = axes ? LatticeDistance.ChildLower(key, distances) : Metric.Lower(TreeCoordinates.ChildMin(min, key, shift), shift);
            if (bound <= Sink.Cutoff)
                order[count++] = new(bound, key);
            else if (Trace is { } skipped)
                skipped.Rejected++;
        }
        var eligible = order[..count];
        eligible.Sort();
        foreach (var child in eligible)
        {
            if (!Active || child.Bound > Sink.Cutoff)
                break;
            Dispatch(min, shift, children, child.Key, 1UL << child.Key, child.Bound, false);
        }
    }

    private void Child(GridPoint min, int shift, DistanceBranch children, int key, ulong bit, bool axes,
        scoped ReadOnlySpan<UInt128> distances, bool best)
    {
        var child = TreeCoordinates.ChildMin(min, key, shift);
        if (Trace is { } trace) trace.ChildBounds++;
        var distance = axes ? LatticeDistance.ChildLower(key, distances) : Metric.Lower(child, shift);
        if (distance > Sink.Cutoff)
        {
            if (Trace is { } rejected) rejected.Rejected++;
            return;
        }
        int rank = children.ChildBase + TreeReadStorage.Rank(children.Presence, bit);
        Schedule(new((children.Full & bit) != 0 ? null : children.Backing, child, rank, shift), distance, best);
    }

    private void Dispatch(GridPoint min, int shift, DistanceBranch children, int key, ulong bit, UInt128 distance, bool best)
    {
        int rank = children.ChildBase + TreeReadStorage.Rank(children.Presence, bit);
        Schedule(new((children.Full & bit) != 0 ? null : children.Backing, TreeCoordinates.ChildMin(min, key, shift), rank, shift), distance, best);
    }

    private void Terminal(GridPoint min, ulong bits)
    {
        while (bits != 0 && Active)
        {
            int key = BitOperations.TrailingZeroCount(bits);
            bits &= bits - 1;
            var cell = TreeCoordinates.ChildMin(min, key, 0);
            if (Trace is { } trace) trace.TerminalBounds++;
            var distance = Metric.Lower(cell, 0);
            if (distance > Sink.Cutoff || !Advance())
                continue;
            if (Trace is { } bin) bin.Bins++;
            if (!Sink.Offer(cell, distance))
                _stop = DistanceStop.OutputCapacity;
            if (Trace is { BoundsBeforeCutoff: < 0 } start && Sink.Cutoff != UInt128.MaxValue)
                start.BoundsBeforeCutoff = start.ChildBounds + start.TerminalBounds;
        }
    }
}
