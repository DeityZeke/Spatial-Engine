namespace SpatialLab;

// Benchmark control with lazily allocated eight-child arrays and the common 4^3 fine terminal.
internal sealed partial class ConventionalOccupancy(DomainLattice lattice, bool prune)
{
    private sealed class Node(BrickEntry entry = default)
    {
        public Node?[]? Children;
        public BrickEntry Entry = entry;
    }

    private static readonly Node Full = new(BrickEntry.FromBlock(new(ulong.MaxValue)));
    private static readonly Node Unavailable = new(new(BrickKind.Nonresident, default));
    private readonly Dictionary<GridPoint, Node> _roots = [];
    private GridBounds _bounds;
    private bool _boundsDirty;

    public void SetCell(GridPoint cell, bool occupied)
    {
        var brick = GetBrick(BrickCoordinates.OfCell(cell));
        if (brick.Nonresident)
            throw new InvalidOperationException("Load unavailable coverage before editing a cell.");
        int slot = BrickCoordinates.LocalIndex(cell);
        SetBrick(BrickCoordinates.OfCell(cell), BrickEntry.FromBlock(occupied ? brick.Block.WithOccupied(slot) : brick.Block.WithoutOccupied(slot)));
    }

    public void SetBrick(GridPoint brick, BrickEntry entry) => Set(BrickCoordinates.MinCell(brick), 2, entry);

    public void SetRegion(CellAddress address, PointOccupancy state)
    {
        int shift = lattice.MaxDepth - address.Depth;
        ArgumentOutOfRangeException.ThrowIfLessThan(shift, 2);
        Set(lattice.GetFinestBounds(address).Min, shift, state switch
        {
            PointOccupancy.Occupied => Full.Entry,
            PointOccupancy.Nonresident => Unavailable.Entry,
            _ => default
        });
    }

    private void Set(GridPoint cell, int shift, BrickEntry entry)
    {
        GridPoint key = TreeCoordinates.RootOf(cell, lattice.MaxDepth);
        bool had = _roots.TryGetValue(key, out var root);
        var next = Replace(root, cell, lattice.MaxDepth, shift, entry);
        if (next is null)
            _roots.Remove(key);
        else
            _roots[key] = next;
        _boundsDirty |= had != (next is not null);
    }

    private Node? Replace(Node? node, GridPoint cell, int shift, int target, BrickEntry entry)
    {
        if (shift == target)
        {
            if (entry.Kind == BrickKind.Empty)
                return null;
            if (prune && entry == Full.Entry)
                return Full;
            if (prune && entry.Nonresident)
                return Unavailable;
            if (shift == 2)
            {
                if (node is null || node == Full || node == Unavailable)
                    return new(entry);
                node.Entry = entry;
                return node;
            }
            var filled = node?.Children ?? new Node?[8];
            for (int i = 0; i < filled.Length; i++)
                filled[i] = Replace(filled[i], cell, shift - 1, shift - 1, entry);
            return new Node { Children = filled };
        }

        Node? inherited = null;
        if (node == Full || node == Unavailable)
        {
            if (node.Entry == entry)
                return node;
            inherited = node;
            node = null;
        }
        if (node is null && inherited is null && entry.Kind == BrickKind.Empty)
            return null;
        node ??= new Node();
        if (node.Children is null)
        {
            node.Children = new Node?[8];
            if (inherited is not null)
                Array.Fill(node.Children, inherited);
        }
        var children = node.Children;
        int rank = TreeCoordinates.Key(cell, shift - 1, 1);
        children[rank] = Replace(children[rank], cell, shift - 1, target, entry);
        var first = children[0];
        if ((first is null || prune && (first == Full || first == Unavailable)) && AllSame(children, first))
            return first;
        return node;
    }

    private static bool AllSame(Node?[] children, Node? expected)
    {
        for (int i = 1; i < children.Length; i++)
            if (children[i] != expected)
                return false;
        return true;
    }

    private BrickEntry GetBrick(GridPoint brick)
    {
        var node = At(BrickCoordinates.MinCell(brick), 2);
        return node?.Entry ?? default;
    }

    private Node? At(GridPoint cell, int target)
    {
        _roots.TryGetValue(TreeCoordinates.RootOf(cell, lattice.MaxDepth), out var node);
        for (int shift = lattice.MaxDepth; shift > target && node?.Children is { } slots;)
            node = slots[TreeCoordinates.Key(cell, --shift, 1)];
        return node;
    }

    public PointOccupancy GetCell(GridPoint cell)
    {
        var brick = GetBrick(BrickCoordinates.OfCell(cell));
        return brick.Nonresident ? PointOccupancy.Nonresident : brick.Block.IsOccupied(BrickCoordinates.LocalIndex(cell))
            ? PointOccupancy.Occupied : PointOccupancy.Empty;
    }

    public RegionOccupancy Classify(CellAddress address)
    {
        int shift = lattice.MaxDepth - address.Depth;
        var min = lattice.GetFinestBounds(address).Min;
        var node = At(min, Math.Max(shift, 2));
        if (shift >= 2)
            return Classify(node);
        if (node is null || node.Entry.Nonresident)
            return node is null ? RegionOccupancy.Empty : RegionOccupancy.Unresolved;
        ulong mask = UniformTerminal.Mask(min, shift);
        ulong selected = mask & node.Entry.Block.Mask;
        return selected == 0 ? RegionOccupancy.Empty : selected == mask ? RegionOccupancy.Full : RegionOccupancy.Mixed;
    }

    private static RegionOccupancy Classify(Node? node)
    {
        if (node is null)
            return RegionOccupancy.Empty;
        if (node.Children is not { } children)
            return node.Entry.Nonresident ? RegionOccupancy.Unresolved : node.Entry.Block.IsFull ? RegionOccupancy.Full : RegionOccupancy.Mixed;
        var result = Classify(children[0]);
        for (int i = 1; i < children.Length; i++)
        {
            var child = Classify(children[i]);
            if (child == RegionOccupancy.Unresolved)
                return child;
            if (result != RegionOccupancy.Unresolved && result != child)
                result = RegionOccupancy.Mixed;
        }
        return result;
    }

    public BrickRayResult Query(VoxelRay ray, RayQuery query, OctreeRayWork? work = null)
    {
        BrickRayTraversal.ValidateRay(ray);
        if (_roots.Count == 0 || !CellRayStepper.Clip(ray, Bounds(), out var range))
            return new(RayProof.Miss, QueryStop.Complete);
        var state = new Cast(ray, query, work);
        var rootStepper = new CellRayStepper(ray, _bounds, lattice.MaxDepth, range);
        while (rootStepper.MoveNext(out var key, out var interval))
        {
            if (work is not null)
                work.RootTests++;
            if (_roots.TryGetValue(key, out var root) && Visit(root, TreeCoordinates.RootMin(key, lattice.MaxDepth), lattice.MaxDepth, interval, ref state))
                return state.Result;
        }
        return state.Gap ? new(RayProof.Unresolved, QueryStop.Nonresident) : new(RayProof.Miss, QueryStop.Complete);
    }

    private static bool Visit(Node node, GridPoint min, int shift, RayInterval interval, ref Cast state)
    {
        if (interval.Enter >= interval.Exit)
            return false;
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        if (node.Children is { } children)
        {
            if (state.Work is { } work)
                work.Branches++;
            var stepper = new CellRayStepper(state.Ray, bounds, shift - 1, interval);
            while (stepper.MoveNext(out var key, out var childInterval))
            {
                if (state.Work is { } tests)
                    tests.ChildTests++;
                var childMin = TreeCoordinates.RootMin(key, shift - 1);
                if (children[TreeCoordinates.Key(childMin, shift - 1, 1)] is { } child && Visit(child, childMin, shift - 1, childInterval, ref state))
                    return true;
            }
            return false;
        }
        if (node.Entry.Nonresident)
        {
            state.Gap = true;
            return false;
        }
        if (node.Entry.Block.IsFull && state.Query == RayQuery.Any)
            return state.Hit(default);
        if (shift > 2)
        {
            var steps = new CellRayStepper(state.Ray, bounds, 0, interval);
            while (steps.MoveNext(out var cell, out var span))
                if (span.Enter < span.Exit)
                    return state.Hit(new(cell, span));
            return false;
        }
        if (state.Work is { } terminal)
            terminal.TerminalLoads++;
        if (!BlockRayTraversal.Walk(node.Entry.Block.Mask, state.Ray, min, interval, default, out var hit, out _))
            return false;
        return state.Hit(new(new(min.X + hit.Cell.X, min.Y + hit.Cell.Y, min.Z + hit.Cell.Z), hit.Interval));
    }

    private GridBounds Bounds()
    {
        if (!_boundsDirty)
            return _bounds;
        long size = 1L << lattice.MaxDepth;
        var min = new GridPoint(long.MaxValue, long.MaxValue, long.MaxValue);
        var max = new GridPoint(long.MinValue, long.MinValue, long.MinValue);
        foreach (var key in _roots.Keys)
        {
            var origin = TreeCoordinates.RootMin(key, lattice.MaxDepth);
            min = new(Math.Min(min.X, origin.X), Math.Min(min.Y, origin.Y), Math.Min(min.Z, origin.Z));
            max = new(Math.Max(max.X, origin.X + size), Math.Max(max.Y, origin.Y + size), Math.Max(max.Z, origin.Z + size));
        }
        _bounds = new(min, max);
        _boundsDirty = false;
        return _bounds;
    }

    public (int Roots, int Nodes, int Arrays, int Leaves, long StructuralBytes) Account()
    {
        int nodes = 0, arrays = 0, leaves = 0;
        var seen = new HashSet<Node>(ReferenceEqualityComparer.Instance);
        foreach (var root in _roots.Values)
            Count(root);
        return (_roots.Count, nodes, arrays, leaves, nodes * 40L + arrays * 88L + _roots.EnsureCapacity(0) * 44L);

        void Count(Node node)
        {
            if (!seen.Add(node))
                return;
            nodes++;
            if (node.Children is not { } children)
            {
                leaves++;
                return;
            }
            arrays++;
            foreach (var child in children)
                if (child is not null)
                    Count(child);
        }
    }

    private struct Cast(VoxelRay ray, RayQuery query, OctreeRayWork? work)
    {
        public readonly VoxelRay Ray = ray;
        public readonly RayQuery Query = query;
        public readonly OctreeRayWork? Work = work;
        public bool Gap;
        public BrickRayResult Result;
        public bool Hit(WorldVoxelHit hit)
        {
            Result = Query == RayQuery.Any ? new(RayProof.Hit, QueryStop.Complete)
                : new(Gap ? RayProof.Unresolved : RayProof.Hit, Gap ? QueryStop.Nonresident : QueryStop.Complete, hit);
            return true;
        }
    }
}

internal sealed class OctreeRayWork
{
    public int RootTests, Branches, ChildTests, TerminalLoads;
}
