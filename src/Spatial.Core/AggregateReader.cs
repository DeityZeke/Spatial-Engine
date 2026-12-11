namespace SpatialLab;

internal sealed class AggregateReader
{
    internal static readonly object EmptyIdentity = new();
    private static readonly object FullIdentity = new();
    private static readonly object UnavailableIdentity = new();
    private readonly Lock _gate = new();
    private readonly AggregateIdentity _identity;
    private readonly int _capacity;
    private readonly AggregateCache<AggregateSlot, RegionAggregate>? _cache;
    private AggregateCache<ComponentSlot, ComponentAggregate>? _components;

    public AggregateReader(AggregateIdentity identity, int capacity)
    {
        if (capacity < 0 || capacity > 65_536 || (capacity & (capacity - 1)) != 0)
            throw new ArgumentOutOfRangeException(nameof(capacity), "Use zero or a power of two up to 65,536.");
        _identity = identity;
        _capacity = capacity;
        if (capacity != 0)
            _cache = new(capacity);
    }

    public AggregateStorage Storage
    {
        get
        {
            lock (_gate)
                return (_cache?.Storage ?? default) + (_components?.Storage ?? default);
        }
    }

    internal static object Authority(Coverage coverage) => (object?)coverage.Data ?? (coverage.Kind switch
    {
        CoverageKind.Full => FullIdentity,
        CoverageKind.Unavailable => UnavailableIdentity,
        _ => EmptyIdentity
    });

    public RegionAggregate Read(AggregateView view, CellAddress address, AggregateKind kind, out AggregateWork work)
    {
        var min = view.Lattice.GetFinestBounds(address).Min;
        int shift = view.Lattice.MaxDepth - address.Depth;
        if (_cache is null)
        {
            work = default;
            return ReadTree(view, address.Root, min, shift, kind, ref work);
        }
        lock (_gate)
        {
            work = default;
            return ReadRequest(view, address.Root, min, shift, kind, ref work);
        }
    }

    public bool IsRootCached(AggregateView view, GridPoint root, AggregateKind kind)
    {
        lock (_gate)
        {
            var (owner, key) = RequestKey(view, root, TreeCoordinates.RootMin(root, view.Lattice.MaxDepth), view.Lattice.MaxDepth, kind);
            return _cache is not null && _cache.TryGet(owner, key, out _);
        }
    }

    public void StoreRoot(AggregateView view, GridPoint root, AggregateKind kind, RegionAggregate value, ref AggregateWork work)
    {
        lock (_gate)
        {
            var (owner, key) = RequestKey(view, root, TreeCoordinates.RootMin(root, view.Lattice.MaxDepth), view.Lattice.MaxDepth, kind);
            _cache!.Store(owner, key, value, ref work);
        }
    }

    public RegionAggregate ReadStagedNative(Coverage root, int shift, AggregateKind kind, ref AggregateWork work)
    {
        lock (_gate)
            return Native(root, default, shift, shift, kind, ref work, false);
    }

    public ComponentAggregate ReadComponent(AggregateView view, GridPoint root, ComponentFrame frame, out AggregateWork work)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(frame.AbsoluteChild, -1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(frame.AbsoluteChild, 7);
        if (frame.AbsoluteChild >= 0 && view.Lattice.MaxDepth == 0)
            throw new ArgumentException("An absolute child requires a subdivisible root.", nameof(frame));
        var min = view.Lattice.GetFinestBounds(new CellAddress(root, default, 0)).Min;
        work = default;
        if (_cache is null)
            return ComputeComponent(view, root, min, frame, ref work);

        lock (_gate)
        {
            _components ??= new(_capacity);
            bool relative = frame.Relative && frame.AbsoluteChild < 0;
            var (owner, key) = ComponentKey(view, root, frame);
            work.Checks++;
            if (_components.TryGet(owner, key, out var result))
                work.Hits++;
            else
            {
                work.Misses++;
                result = ComputeComponent(view, root, min, relative ? frame with { Base = 0 } : frame, ref work);
                _components.Store(owner, key, result, ref work);
            }

            if (relative)
            {
                work.RelativeReads++;
                result = result with { Sum = result.Sum + (Int128)result.Count * frame.Base * frame.Scale };
            }
            return result;
        }
    }

    public bool IsComponentCached(AggregateView view, GridPoint root, ComponentFrame frame)
    {
        lock (_gate)
        {
            var (owner, key) = ComponentKey(view, root, frame);
            return _components is not null && _components.TryGet(owner, key, out _);
        }
    }

    private (object Owner, ComponentSlot Key) ComponentKey(AggregateView view, GridPoint root, ComponentFrame frame)
    {
        bool relative = frame.Relative && frame.AbsoluteChild < 0;
        var owner = _identity == AggregateIdentity.Snapshot ? view.Snapshot : view.RootIdentity(root);
        return (owner, new ComponentSlot(root, frame.Provider.Identity, frame.Provider.Relevant, frame.Provider.Delta,
            relative ? 0 : frame.Base, frame.AbsoluteChild, frame.AbsoluteChild < 0 ? 0 : frame.Absolute, frame.Scale, relative));
    }

    private ComponentAggregate ComputeComponent(AggregateView view, GridPoint root, GridPoint min, ComponentFrame frame,
        ref AggregateWork work)
    {
        work.ComponentComputations++;
        int shift = view.Lattice.MaxDepth;
        var total = ReadRequest(view, root, min, shift, AggregateKind.Coverage, ref work);
        UInt128 overridden = frame.AbsoluteChild < 0 ? 0 : ReadRequest(view, root,
            TreeCoordinates.ChildMin(min, frame.AbsoluteChild, shift - 1), shift - 1, AggregateKind.Coverage, ref work).Occupied;
        Int128 normal = (Int128)frame.Base + frame.Provider.Delta;
        return new(total.Occupied, total.Unavailable,
            ((Int128)(total.Occupied - overridden) * normal + (Int128)overridden * frame.Absolute) * frame.Scale);
    }

    private (object Owner, AggregateSlot Slot) RequestKey(AggregateView view, GridPoint root, GridPoint min, int shift, AggregateKind kind)
    {
        if (_identity == AggregateIdentity.Snapshot)
            return (view.Snapshot, new AggregateSlot(min, shift, -1, kind));
        // Root summaries share the recursive backing key. Subregion requests include their local offset.
        var origin = TreeCoordinates.RootMin(root, view.Lattice.MaxDepth);
        var offset = Offset(min, origin);
        return (view.RootIdentity(root), new AggregateSlot(offset, shift, -1, kind));
    }

    private RegionAggregate ReadRequest(AggregateView view, GridPoint root, GridPoint min, int shift, AggregateKind kind,
        ref AggregateWork work)
    {
        if (_cache is null)
            return ReadTree(view, root, min, shift, kind, ref work);
        var (owner, key) = RequestKey(view, root, min, shift, kind);
        if (TryRead(owner, key, ref work, out var value))
            return value;
        value = ReadTree(view, root, min, shift, kind, ref work);
        _cache.Store(owner, key, value, ref work);
        return value;
    }

    private RegionAggregate ReadTree(AggregateView view, GridPoint key, GridPoint min, int requested, AggregateKind kind,
        ref AggregateWork work)
    {
        int shift = view.Lattice.MaxDepth;
        if (view.Native is { } native)
            return Native(native.Root(key), min, shift, requested, kind, ref work, false);
        if (!view.Explicit!.TryGetSibling(key, out var root))
            return default;
        return ParentColumnWriter.Enabled(view.Explicit.Pages)
            ? Explicit(new ParentColumnCursor(root.Group), root.Group, 0, min, shift, requested, kind, ref work, false)
            : Explicit(root.Cursor, root.Group, 0, min, shift, requested, kind, ref work, false);
    }

    private bool TryRead(object owner, AggregateSlot key, ref AggregateWork work, out RegionAggregate value)
    {
        work.Checks++;
        if (_cache!.TryGet(owner, key, out value))
        {
            work.Hits++;
            return true;
        }
        work.Misses++;
        return false;
    }

    private bool ChildCache => _identity == AggregateIdentity.Backing && _cache is not null;

    private RegionAggregate Native(Coverage node, GridPoint min, int shift, int requested, AggregateKind kind,
        ref AggregateWork work, bool child)
    {
        if (node.Data is null)
        {
            work.Computations++;
            return RegionAggregate.Uniform(node.Kind, requested, kind);
        }
        bool retain = child && shift == requested && ChildCache;
        var key = new AggregateSlot(default, shift, node.TerminalSlot - 1, kind);
        if (retain && TryRead(node.Data, key, ref work, out var cached))
        {
            work.ChildHits++;
            return cached;
        }
        work.Inspected++;
        RegionAggregate result;
        if (node.IsTerminal)
        {
            var terminal = UniformWords.From(node);
            work.Computations++;
            result = RegionAggregate.Terminal(terminal.Occupied, terminal.Unavailable, min, requested, kind);
        }
        else
        {
            var branch = new UniformBranchView(node);
            int next = shift - 1;
            if (shift != requested)
                return Native(branch.Child(TreeCoordinates.Key(min, next, 1)), min, next, requested, kind, ref work, true);
            work.Computations++;
            result = default;
            for (int i = 0; i < 8; i++)
            {
                var offset = TreeCoordinates.ChildMin(default, i, next);
                result += Native(branch.Child(i), default, next, next, kind, ref work, true).Translate(offset, kind);
            }
        }
        if (retain)
            _cache!.Store(node.Data, key, result, ref work);
        return result;
    }

    private RegionAggregate Explicit<TCursor>(TCursor cursor, object group, int index, GridPoint min, int shift, int requested,
        AggregateKind kind, ref AggregateWork work, bool child) where TCursor : struct, ITreeCursor<TCursor, SiblingNode>
    {
        bool retain = child && shift == requested && ChildCache;
        var key = new AggregateSlot(default, shift, index, kind);
        if (retain && TryRead(group, key, ref work, out var cached))
        {
            work.ChildHits++;
            return cached;
        }
        work.Inspected++;
        RegionAggregate result;
        if (shift == 2)
        {
            var brick = group is SingleResidentTerminal single ? new BrickEntry(BrickKind.Resident, single.Block) : cursor.Terminal(index);
            work.Computations++;
            result = RegionAggregate.Terminal(brick.Block.Mask, brick.Nonresident ? ulong.MaxValue : 0, min, requested, kind);
        }
        else
        {
            var branch = cursor.Branch(index);
            int next = shift - 1;
            if (shift != requested)
            {
                ulong bit = 1UL << TreeCoordinates.Key(min, next, 1);
                return (branch.Presence & bit) == 0 ? default
                    : Explicit(cursor.Child(branch, TreeReadStorage.Rank(branch.Presence, bit), out int slot), branch.Children, slot,
                        min, next, requested, kind, ref work, true);
            }
            result = default;
            work.Computations++;
            for (ulong bits = branch.Presence; bits != 0; bits &= bits - 1)
            {
                int id = System.Numerics.BitOperations.TrailingZeroCount(bits);
                var offset = TreeCoordinates.ChildMin(default, id, next);
                var nextCursor = cursor.Child(branch, TreeReadStorage.Rank(branch.Presence, 1UL << id), out int slot);
                result += Explicit(nextCursor, branch.Children, slot, default, next, next, kind, ref work, true).Translate(offset, kind);
            }
        }
        if (retain)
            _cache!.Store(group, key, result, ref work);
        return result;
    }

    internal static GridPoint Offset(GridPoint cell, GridPoint origin) =>
        new(cell.X - origin.X, cell.Y - origin.Y, cell.Z - origin.Z);
}
