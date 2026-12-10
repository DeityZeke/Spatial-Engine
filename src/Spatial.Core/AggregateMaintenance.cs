namespace SpatialLab;

// Optional single-writer coordinator. Normal writers and readers never call it.
// Publish returns only after the selected eager summaries have been installed.
internal sealed class AggregateMaintenance
{
    private readonly HierarchicalBrickGrid? _explicit;
    private readonly UniformBrickGrid? _native;
    private readonly BatchedUniformBrickGrid? _grouped;
    private readonly Dictionary<GridPoint, (RegionAggregate Coverage, RegionAggregate Moments)>? _perEdit;
    private readonly HashSet<GridPoint>? _dirty;
    private AggregateWork _stage;

    public AggregateMaintenance(HierarchicalBrickGrid writer, AggregatePolicy policy, AggregateIdentity identity, int capacity)
        : this(policy, identity, capacity)
    {
        _ = new AggregateView(writer.Published);
        _explicit = writer;
    }

    public AggregateMaintenance(UniformBrickGrid writer, AggregatePolicy policy, AggregateIdentity identity, int capacity)
        : this(policy, identity, capacity) => _native = writer;

    public AggregateMaintenance(BatchedUniformBrickGrid writer, AggregatePolicy policy, AggregateIdentity identity, int capacity)
        : this(policy == AggregatePolicy.Eager
            ? throw new ArgumentException("Per-edit eager aggregation requires materialized staged backing.", nameof(policy))
            : policy, identity, capacity) => _grouped = writer;

    private AggregateMaintenance(AggregatePolicy policy, AggregateIdentity identity, int capacity)
    {
        if (policy != AggregatePolicy.OnDemand)
            ArgumentOutOfRangeException.ThrowIfZero(capacity);
        Policy = policy;
        Reader = new(identity, policy == AggregatePolicy.OnDemand ? 0 : capacity);
        if (policy == AggregatePolicy.Eager)
            _perEdit = [];
        if (policy is AggregatePolicy.Batched or AggregatePolicy.Hybrid)
            _dirty = [];
    }

    public AggregatePolicy Policy { get; }
    public AggregateReader Reader { get; }
    public AggregateView Published => _grouped is { } grouped ? new(grouped.Published)
        : _native is { } native ? new(native.Published) : new(_explicit!.Published);
    // Reserved entries and buckets. Excludes the fixed x64 collection and array wrappers.
    public long ScratchBytes => 228L * (_perEdit?.Capacity ?? 0) + 36L * (_dirty?.Capacity ?? 0);

    public AggregateWork Prime(IEnumerable<GridPoint> roots)
    {
        AggregateWork work = default;
        if (Policy is AggregatePolicy.OnDemand or AggregatePolicy.Cached)
            return work;
        var view = Published;
        foreach (var root in roots)
            ReadEager(view, root, ref work);
        return work;
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block) => SetExplicitOrBrick(brick, BrickEntry.FromBlock(block));

    public void SetUnavailableBrick(GridPoint brick) => SetExplicitOrBrick(brick, new(BrickKind.Nonresident, default));

    private void SetExplicitOrBrick(GridPoint brick, BrickEntry entry)
    {
        if (_grouped is { } grouped)
        {
            BrickCoordinates.ValidateBrick(brick);
            var lattice = grouped.Published.Lattice;
            var address = lattice.ResolveFinest(BrickCoordinates.MinCell(brick), lattice.MaxDepth - 2);
            if (entry.Nonresident)
                SetRegion(address, CoverageKind.Unavailable);
            else
            {
                grouped.SetBrick(brick, entry.Block);
                MarkDirty(address.Root);
            }
            return;
        }
        if (_native is { } native)
        {
            if (entry.Nonresident)
            {
                BrickCoordinates.ValidateBrick(brick);
                SetRegion(native.Published.Lattice.ResolveFinest(BrickCoordinates.MinCell(brick),
                    native.Published.Lattice.MaxDepth - 2), CoverageKind.Unavailable);
                return;
            }
            if (_perEdit is null && _dirty is null)
            {
                native.SetBrick(brick, entry.Block);
                return;
            }
            BrickCoordinates.ValidateBrick(brick);
            var root = TreeCoordinates.RootOf(BrickCoordinates.MinCell(brick), native.Published.Lattice.MaxDepth);
            var before = native.Staged(root);
            native.SetBrick(brick, entry.Block);
            RecordNative(root, before);
            return;
        }

        if (_perEdit is null && _dirty is null)
        {
            WriteBrick(brick, entry);
            return;
        }
        var writer = _explicit!;
        BrickCoordinates.ValidateBrick(brick);
        var old = writer.ReadStaged(brick);
        WriteBrick(brick, entry);
        if (old == entry)
            return;
        var key = TreeCoordinates.RootOf(brick, writer.Published.BrickDepth);
        if (_perEdit is { } staged)
        {
            if (!staged.TryGetValue(key, out var value))
            {
                var address = new CellAddress(key, default, 0);
                var view = Published;
                value.Coverage = Reader.Read(view, address, AggregateKind.Coverage, out var work);
                _stage.Add(work);
                value.Moments = Reader.Read(view, address, AggregateKind.Moments, out work);
                _stage.Add(work);
            }

            var offset = AggregateReader.Offset(BrickCoordinates.MinCell(brick),
                TreeCoordinates.RootMin(key, writer.Published.Lattice.MaxDepth));
            staged[key] = (Apply(value.Coverage, AggregateKind.Coverage), Apply(value.Moments, AggregateKind.Moments));
            _stage.Computations += 4; // The old and new contribution for each aggregate.
            _stage.DirtyWrites++;

            RegionAggregate Apply(RegionAggregate whole, AggregateKind kind) =>
                whole - RegionAggregate.Brick(old, kind).Translate(offset, kind) + RegionAggregate.Brick(entry, kind).Translate(offset, kind);
        }
        else if (_dirty!.Add(key))
            _stage.DirtyWrites++;
    }

    private void WriteBrick(GridPoint brick, BrickEntry entry)
    {
        if (entry.Nonresident)
            _explicit!.SetNonresident(brick);
        else
            _explicit!.SetBrick(brick, entry.Block);
    }

    public void SetRegion(CellAddress address, CoverageKind authority)
    {
        if (_grouped is { } grouped)
        {
            grouped.SetRegion(address, authority);
            MarkDirty(address.Root);
            return;
        }
        var native = _native ?? throw new InvalidOperationException("Coarse authority requires native coverage.");
        if (_perEdit is null && _dirty is null)
        {
            native.SetRegion(address, authority);
            return;
        }
        var before = native.Staged(address.Root);
        native.SetRegion(address, authority);
        RecordNative(address.Root, before);
    }

    private void RecordNative(GridPoint root, Coverage before)
    {
        var native = _native!;
        var next = native.Staged(root);
        if (before == next)
            return;
        if (_perEdit is { } staged)
        {
            int shift = native.Published.Lattice.MaxDepth;
            staged[root] = (Reader.ReadStagedNative(next, shift, AggregateKind.Coverage, ref _stage),
                Reader.ReadStagedNative(next, shift, AggregateKind.Moments, ref _stage));
            _stage.DirtyWrites++;
        }
        else
            MarkDirty(root);
    }

    private void MarkDirty(GridPoint root)
    {
        if (_dirty?.Add(root) == true)
            _stage.DirtyWrites++;
    }

    public AggregateView Publish(out AggregateWork staging, out AggregateWork maintenance)
    {
        var before = Published;
        AggregateView view = _grouped is { } grouped ? new(grouped.Publish())
            : _native is { } native ? new(native.Publish()) : new(_explicit!.Publish());
        maintenance = default;
        staging = _stage;
        _stage = default;
        if (_perEdit is { } staged)
        {
            foreach (var (root, value) in staged)
            {
                Reader.StoreRoot(view, root, AggregateKind.Coverage, value.Coverage, ref maintenance);
                Reader.StoreRoot(view, root, AggregateKind.Moments, value.Moments, ref maintenance);
            }
            staged.Clear();
        }
        if (_dirty is { } dirty)
        {
            foreach (var root in dirty)
                if (!ReferenceEquals(before.RootIdentity(root), view.RootIdentity(root)))
                    ReadEager(view, root, ref maintenance);
            dirty.Clear();
        }
        return view;
    }

    private void ReadEager(AggregateView view, GridPoint root, ref AggregateWork work)
    {
        var address = new CellAddress(root, default, 0);
        Reader.Read(view, address, AggregateKind.Coverage, out var read);
        work.Add(read);
        if (Policy != AggregatePolicy.Hybrid)
        {
            Reader.Read(view, address, AggregateKind.Moments, out read);
            work.Add(read);
        }
    }
}
