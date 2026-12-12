namespace SpatialLab;

internal struct ItemQueryWork
{
    public long Regions, Candidates, PayloadReads;
}

internal interface IWorkloadItemIndex
{
    void Add(int id);
    void Remove(int id);
    void Finish();
    void Range(GridBounds query, List<int> candidates, ref ItemQueryWork work);
    void Nearest(GridPoint center, int count, List<int> output, ref ItemQueryWork work);
    long BackingBytes();
}

// Eight-way bucket tree. Child cubes have double-width loose bounds and each ID has one owner.
internal sealed partial class LooseWorkloadOctree(WorkloadItem[] items) : IWorkloadItemIndex
{
    private const int SplitAt = 12;
    private const int MinWidth = 8;
    private readonly Node _root = new(new(-4096, -4096, -4096), 8192);
    private readonly Node?[] _owners = new Node?[items.Length];
    private readonly PriorityQueue<Node, long> _frontier = new();
    private readonly WorkloadNearest _nearest = new();

    private sealed class Node(GridPoint min, int width, Node? parent = null, int rank = 0)
    {
        public readonly GridPoint Min = min;
        public readonly int Width = width, Rank = rank;
        public readonly Node? Parent = parent;
        public readonly List<int> Ids = [];
        public Node?[]? Children;
        public GridBounds LooseBounds => WorkloadGeometry.Expand(TreeCoordinates.Box(Min, Width), Width / 2);
    }

    public void Add(int id)
    {
        if (!WorkloadGeometry.Contains(_root.LooseBounds, items[id].Bounds) || !WorkloadGeometry.Contains(TreeCoordinates.Box(_root.Min, _root.Width), items[id].Center))
            throw new ArgumentOutOfRangeException(nameof(id), "Use the bounded comparison world.");
        Add(_root, id);
    }

    private void Add(Node node, int id)
    {
        if (node.Children is not null && TryChild(node, id, out var child))
        {
            Add(child, id);
            return;
        }
        node.Ids.Add(id);
        _owners[id] = node;
        if (node.Ids.Count <= SplitAt || node.Children is not null || node.Width <= MinWidth)
            return;
        node.Children = new Node?[8];
        for (int i = node.Ids.Count - 1; i >= 0; i--)
        {
            int prior = node.Ids[i];
            if (TryChild(node, prior, out var next))
            {
                node.Ids.RemoveAt(i);
                Add(next, prior);
            }
        }
    }

    private bool TryChild(Node node, int id, out Node child)
    {
        int half = node.Width / 2;
        var position = items[id].Center;
        int index = (position.X >= node.Min.X + half ? 1 : 0) | (position.Y >= node.Min.Y + half ? 2 : 0)
            | (position.Z >= node.Min.Z + half ? 4 : 0);
        var min = new GridPoint(node.Min.X + (index & 1) * half, node.Min.Y + ((index >> 1) & 1) * half, node.Min.Z + ((index >> 2) & 1) * half);
        child = null!;
        if (!WorkloadGeometry.Contains(WorkloadGeometry.Expand(TreeCoordinates.Box(min, half), half / 2), items[id].Bounds))
            return false;
        child = node.Children![index] ??= new Node(min, half, node, index);
        return true;
    }

    public void Remove(int id)
    {
        var node = _owners[id] ?? throw new InvalidOperationException("Unknown item.");
        node.Ids.Remove(id);
        _owners[id] = null;
        while (node.Parent is { } parent && node.Ids.Count == 0 && EmptyChildren(node.Children))
        {
            parent.Children![node.Rank] = null;
            node = parent;
        }
    }

    private static bool EmptyChildren(Node?[]? children)
    {
        if (children is null)
            return true;
        foreach (var child in children)
            if (child is not null)
                return false;
        return true;
    }

    public void Finish() { }

    public void Range(GridBounds query, List<int> candidates, ref ItemQueryWork work) => Range(_root, query, candidates, ref work);

    private static void Range(Node node, GridBounds query, List<int> candidates, ref ItemQueryWork work)
    {
        work.Regions++;
        if (!WorkloadGeometry.Intersects(query, node.LooseBounds))
            return;
        candidates.AddRange(node.Ids);
        work.Candidates += node.Ids.Count;
        if (node.Children is { } children)
            foreach (var child in children)
                if (child is not null)
                    Range(child, query, candidates, ref work);
    }

    public void Nearest(GridPoint center, int count, List<int> output, ref ItemQueryWork work)
    {
        _frontier.Clear();
        _nearest.Clear();
        _frontier.Enqueue(_root, WorkloadGeometry.Distance(_root.LooseBounds, center));
        while (_frontier.TryDequeue(out var node, out long lowerBound) && lowerBound <= _nearest.Cutoff(count))
        {
            work.Regions++;
            foreach (int id in node.Ids)
                _nearest.Offer(id, WorkloadGeometry.Distance(items[id].Center, center), count, ref work);
            if (node.Children is { } children)
                foreach (var child in children)
                    if (child is not null)
                        _frontier.Enqueue(child, WorkloadGeometry.Distance(child.LooseBounds, center));
        }
        _nearest.Ordered(output);
    }

    public long BackingBytes() => Count(_root) + 24L + 8L * _owners.Length;

    private static long Count(Node node)
    {
        long bytes = 112 + 4L * node.Ids.Capacity;
        if (node.Children is { } children)
        {
            bytes += 88;
            foreach (var child in children)
                if (child is not null)
                    bytes += Count(child);
        }
        return bytes;
    }
}

// SpatialLab supplies occupied bins; the adapter owns exact positions and multiple occupant IDs.
internal enum ItemDiscovery { Original, Present, Mask, Contained, Shape }

internal sealed partial class PublishedItemBins(WorkloadItem[] items, bool hashDirectory,
    ItemDiscovery discovery = ItemDiscovery.Original, bool pageBacking = false, DistanceOptions? distanceOrder = null,
    bool smallK = true, bool binary = false, bool compressed = false) : IWorkloadItemIndex
{
    private const int Size = 8;
    private const int Depth = 10;
    private readonly Dictionary<GridPoint, List<int>> _bins = [];
    private readonly HierarchicalBrickGrid _tree = new(new(Depth, Depth, Depth, Depth), binary ? TreeLayout.Octree : TreeLayout.Wide64,
        pages: compressed ? TreePageMode.ParentCompressedSingle : pageBacking ? TreePageMode.TwoLevels : TreePageMode.ParentPackedPoints,
        directory: hashDirectory ? RootDirectoryMode.Hash256 : RootDirectoryMode.Flat);
    private readonly List<int> _selection = [];
    private readonly WorkloadNearest _nearest = new();

    private static GridPoint Bin(GridPoint p) => new(p.X >> 3, p.Y >> 3, p.Z >> 3);

    public void Add(int id)
    {
        var bin = Bin(items[id].Center);
        if (distanceOrder.HasValue)
            BrickCoordinates.ValidateCell(bin);
        if (!_bins.TryGetValue(bin, out var occupants))
        {
            _bins.Add(bin, occupants = []);
            _tree.SetCell(bin, true);
        }
        occupants.Add(id);
    }

    public void Remove(int id)
    {
        var bin = Bin(items[id].Center);
        var occupants = _bins[bin];
        occupants.Remove(id);
        if (occupants.Count == 0)
        {
            _bins.Remove(bin);
            _tree.SetCell(bin, false);
        }
    }

    public void Finish() => _tree.Publish();

    public void Range(GridBounds query, List<int> candidates, ref ItemQueryWork work)
    {
        if (discovery != ItemDiscovery.Original)
        {
            Retained(query, candidates, ref work, default(RegionBox));
            return;
        }
        var min = Bin(query.Min);
        var end = Bin(new(query.Max.X - 1, query.Max.Y - 1, query.Max.Z - 1));
        var bins = new GridBounds(min, new(end.X + 1, end.Y + 1, end.Z + 1));
        var view = _tree.Published;
        var rootMin = TreeCoordinates.RootOf(min, Depth);
        var rootMax = TreeCoordinates.RootOf(end, Depth);
        for (long z = rootMin.Z; z <= rootMax.Z; z++)
        for (long y = rootMin.Y; y <= rootMax.Y; y++)
        for (long x = rootMin.X; x <= rootMax.X; x++)
            Visit(view, TreeCoordinates.RootMin(new(x, y, z), Depth), Depth, bins, candidates, ref work);
    }

    private void Visit(TreeSnapshot view, GridPoint min, int shift, GridBounds query, List<int> candidates, ref ItemQueryWork work)
    {
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        if (!WorkloadGeometry.Intersects(bounds, query))
            return;
        work.Regions++;
        if (shift == 0)
        {
            if (view.GetCell(min) == PointOccupancy.Occupied)
            {
                var ids = _bins[min];
                work.Candidates += ids.Count;
                candidates.AddRange(ids);
            }
            return;
        }
        var address = view.Lattice.ResolveFinest(min, Depth - shift);
        if (view.Classify(address).Occupancy == RegionOccupancy.Empty)
            return;
        for (int i = 0; i < 8; i++)
            Visit(view, TreeCoordinates.ChildMin(min, i, shift - 1), shift - 1, query, candidates, ref work);
    }

    public void Nearest(GridPoint center, int count, List<int> output, ref ItemQueryWork work)
    {
        if (distanceOrder is { } options)
        {
            if (!NearestOrdered(center, count, output, ref work, options).IsExact)
                throw new InvalidOperationException("The application nearest query exceeded its evidence or resource contract.");
            return;
        }
        for (int radius = Size; radius <= 16384; radius *= 2)
        {
            _selection.Clear();
            _nearest.Clear();
            Range(WorkloadGeometry.Around(center, radius), _selection, ref work);
            foreach (int id in _selection)
                _nearest.Offer(id, WorkloadGeometry.Distance(items[id].Center, center), count, ref work, countCandidate: false);
            if (_nearest.Cutoff(count) <= (long)radius * radius || radius == 16384)
            {
                _nearest.Ordered(output);
                return;
            }
        }
    }

    public long BackingBytes()
    {
        var slots = new SnapshotAccounting();
        _tree.Published.Account(slots);
        return slots.ReservedBytes + slots.GroupHeaderEstimateBytes + _bins.EnsureCapacity(0) * 44L
            + _bins.Values.Sum(list => 56L + 4L * list.Capacity);
    }
}

internal sealed class WorkloadNearest
{
    private readonly PriorityQueue<int, (long Distance, int Id)> _best = new();
    public void Clear() => _best.Clear();
    public long Cutoff(int count) => _best.Count < count || !_best.TryPeek(out _, out var last) ? long.MaxValue : -last.Distance;

    public void TraceOffer(int id, long distance, int count, ref ItemQueryWork work, NearestBaseline trace)
    {
        if (_best.Count < count)
            trace.Inserts++;
        else if (_best.TryPeek(out _, out var worst) && (-distance, -id).CompareTo(worst) > 0)
            trace.Replacements++;
        Offer(id, distance, count, ref work);
    }

    public void Offer(int id, long distance, int count, ref ItemQueryWork work, bool countCandidate = true)
    {
        work.PayloadReads++;
        if (countCandidate)
            work.Candidates++;
        var key = (-distance, -id);
        if (_best.Count < count)
            _best.Enqueue(id, key);
        else if (_best.TryPeek(out _, out var worst) && key.CompareTo(worst) > 0)
            _best.DequeueEnqueue(id, key);
    }

    public void Ordered(List<int> output)
    {
        int start = output.Count;
        while (_best.TryDequeue(out int id, out _))
            output.Add(id);
        output.Reverse(start, output.Count - start);
    }
}
