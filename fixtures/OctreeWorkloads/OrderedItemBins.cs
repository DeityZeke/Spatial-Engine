using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed class OrderedItemTrace
{
    public readonly HashSet<int> Unique = [];
    public long ExactDistances, Associations, Inserts, Replacements, SidecarTicks, RankTicks, OutputTicks, TraversalTicks;
    public DistanceTrace Traversal { get; }
    public OrderedItemTrace(bool capture = false) => Traversal = new() { Visits = capture ? [] : null };
}

internal readonly record struct ItemDistance(UInt128 Distance, int Id) : IComparable<ItemDistance>
{
    public int CompareTo(ItemDistance other) => Distance == other.Distance ? Id.CompareTo(other.Id) : Distance.CompareTo(other.Distance);
}

internal sealed class OrderedItemScratch
{
    private readonly PriorityQueue<int, ItemDistance> _heap = new(Comparer<ItemDistance>.Create((a, b) => b.CompareTo(a)));
    private readonly ItemDistance[] _small = new ItemDistance[8];
    private int _count, _limit;
    private bool _inline;

    public readonly DistanceScratch Regions = new();
    public int ResultCapacity => _inline ? _small.Length : _heap.EnsureCapacity(0);
    public static int ResultEntryBytes => Unsafe.SizeOf<ItemDistance>();

    public void Reset(int count, bool inline)
    {
        _heap.Clear();
        _count = 0;
        _limit = count;
        _inline = inline && count <= _small.Length;
    }

    public UInt128 Cutoff
    {
        get
        {
            if (_count < _limit)
                return UInt128.MaxValue;
            if (_inline)
                return _small[_count - 1].Distance;
            return _heap.TryPeek(out _, out var worst) ? worst.Distance : UInt128.MaxValue;
        }
    }

    public void Offer(ItemDistance item, OrderedItemTrace? trace)
    {
        if (_count < _limit)
        {
            if (_inline)
                Insert(item, _count);
            else
                _heap.Enqueue(item.Id, item);
            _count++;
            if (trace is not null) trace.Inserts++;
        }
        else if (_inline)
        {
            if (item.CompareTo(_small[_count - 1]) >= 0)
                return;
            Insert(item, _count - 1);
            if (trace is not null) trace.Replacements++;
        }
        else if (_heap.TryPeek(out _, out var worst) && item.CompareTo(worst) < 0)
        {
            _heap.DequeueEnqueue(item.Id, item);
            if (trace is not null) trace.Replacements++;
        }
    }

    private void Insert(ItemDistance item, int index)
    {
        while (index > 0 && item.CompareTo(_small[index - 1]) < 0)
        {
            _small[index] = _small[index - 1];
            index--;
        }
        _small[index] = item;
    }

    public void Write(List<int> output)
    {
        int start = output.Count;
        if (_inline)
        {
            for (int i = 0; i < _count; i++)
                output.Add(_small[i].Id);
        }
        else
        {
            while (_heap.TryDequeue(out int id, out _))
                output.Add(id);
            output.Reverse(start, output.Count - start);
        }
    }
}

internal sealed partial class PublishedItemBins
{
    private OrderedItemScratch? _ordered;
    public DistanceOptions? DefaultDistanceOrder => distanceOrder;
    public int FrontierCapacity => _ordered?.Regions.Capacity ?? 0;
    public int ResultCapacity => _ordered?.ResultCapacity ?? 0;

    public DistanceReadResult NearestOrdered(GridPoint center, int count, List<int> output, ref ItemQueryWork work,
        DistanceOptions options, OrderedItemTrace? trace = null, int outputCapacity = int.MaxValue, UInt128? maxDistance = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        ArgumentOutOfRangeException.ThrowIfNegative(outputCapacity);
        count = Math.Min(count, items.Length);
        if (count == 0)
            return default;
        if (outputCapacity < count)
            return new(DistanceStop.OutputCapacity, false);
        var snapshot = _tree.Published;
        var scratch = _ordered ??= new();
        scratch.Reset(count, smallK);
        var sink = new ItemDistanceSink(new(center, 3, snapshot.Bounds), _bins, items, scratch, trace, maxDistance ?? UInt128.MaxValue);
        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var result = snapshot.ReadNearest(center, 3, ref sink, scratch.Regions, options, trace?.Traversal);
        long finish = trace is null ? 0 : Stopwatch.GetTimestamp();
        scratch.Write(output);
        if (trace is not null)
        {
            trace.TraversalTicks += finish - start;
            trace.OutputTicks += Stopwatch.GetTimestamp() - finish;
        }
        work.Regions += sink.Bins;
        work.Candidates += sink.Ids;
        work.PayloadReads += sink.Ids;
        return result;
    }

    private struct ItemDistanceSink(LatticeDistance metric, Dictionary<GridPoint, List<int>> bins, WorkloadItem[] items,
        OrderedItemScratch scratch, OrderedItemTrace? trace, UInt128 maxDistance) : IDistanceSink
    {
        public readonly UInt128 Cutoff => UInt128.Min(scratch.Cutoff, maxDistance);
        public int Bins { get; private set; }
        public int Ids { get; private set; }

        public bool Offer(GridPoint bin, UInt128 lowerBound)
        {
            long before = trace is null ? 0 : Stopwatch.GetTimestamp();
            var members = bins[bin];
            long found = trace is null ? 0 : Stopwatch.GetTimestamp();
            Ids += members.Count;
            Bins++;
            foreach (int id in members)
            {
                var distance = metric.Point(items[id].Center);
                if (distance <= Cutoff)
                    scratch.Offer(new(distance, id), trace);
                trace?.Unique.Add(id);
            }
            if (trace is not null)
            {
                trace.Associations++;
                trace.ExactDistances += members.Count;
                trace.SidecarTicks += found - before;
                trace.RankTicks += Stopwatch.GetTimestamp() - found;
            }
            return true;
        }
    }
}
