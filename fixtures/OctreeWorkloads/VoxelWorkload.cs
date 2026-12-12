namespace SpatialLab;

internal readonly record struct VoxelPatch(GridPoint Min, int Shift, PointOccupancy State = PointOccupancy.Occupied);

internal sealed class VoxelWorkloadWorld
{
    private readonly ConventionalOccupancy? _conventional;
    private readonly ConventionalOccupancy.View.Writer? _persistent;
    private readonly ComparisonWorld? _explicit;
    private readonly BatchedUniformBrickGrid? _native;

    public VoxelWorkloadWorld(string name, DomainLattice lattice)
    {
        Lattice = lattice;
        switch (name)
        {
            case "mutable": case "pruned": _conventional = new(lattice, name == "pruned"); break;
            case "pruned-cow": _persistent = new(lattice); break;
            case "native": case "native-hash64": case "native-hash256":
                var directory = name == "native-hash64" ? RootDirectoryMode.Hash64
                    : name == "native-hash256" ? RootDirectoryMode.Hash256 : RootDirectoryMode.Flat;
                _native = new(lattice, UniformLayout.Overlay, maskSummaries: true, backing: UniformBacking.PackedTerminals, directPoints: true, directory: directory);
                break;
            case "packed-octree": _explicit = new(lattice, ComparedBackend.Octree); break;
            case "incremental-octree": _explicit = new(lattice, ComparedBackend.Octree, incremental: true); break;
            case "compact-pages": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.TwoLevels); break;
            case "upper-handoff": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.UpperCompressedPages, awareness: CompressionAwareness.Handoff); break;
            case "upper-hash": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.UpperCompressedPages,
                directory: RootDirectoryMode.Hash256, awareness: CompressionAwareness.Handoff); break;
            case "upper-midpoint": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.UpperCompressedPages,
                directory: RootDirectoryMode.Hash256, acceleration: RootAccelerationMode.SpatialMidpoint, awareness: CompressionAwareness.Handoff); break;
            case "packed-columns": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.ParentPackedPoints); break;
            case "hash64-pages": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash64); break;
            case "hashed-pages": _explicit = new(lattice, ComparedBackend.Wide64, pages: TreePageMode.TwoLevels, directory: RootDirectoryMode.Hash256); break;
            case "brick-grid": _explicit = new(lattice, ComparedBackend.BrickGrid); break;
            default: throw new ArgumentException($"Unknown voxel profile {name}.", nameof(name));
        }
    }

    public DomainLattice Lattice { get; }
    public bool Historical => _conventional is null;
    public VoxelWorkloadView Current => new(_conventional, _explicit?.Published ?? default, _native?.Published, _persistent?.Published);

    public void Apply(ReadOnlySpan<VoxelPatch> patches)
    {
        foreach (var patch in patches)
            Apply(patch);
    }

    private void Apply(VoxelPatch patch)
    {
        if (_persistent is { } persistent)
        {
            persistent.Set(patch);
            return;
        }
        if (patch.Shift >= 2 && _conventional is not null)
        {
            _conventional.SetRegion(Lattice.ResolveFinest(patch.Min, Lattice.MaxDepth - patch.Shift), patch.State);
            return;
        }
        if (_native is not null)
        {
            _native.SetRegion(Lattice.ResolveFinest(patch.Min, Lattice.MaxDepth - patch.Shift), patch.State switch
            {
                PointOccupancy.Empty => CoverageKind.Empty, PointOccupancy.Nonresident => CoverageKind.Unavailable, _ => CoverageKind.Full
            });
            return;
        }
        if (patch.Shift == 0)
        {
            if (_conventional is not null)
                _conventional.SetCell(patch.Min, patch.State == PointOccupancy.Occupied);
            else
                _explicit!.SetCell(patch.Min, patch.State == PointOccupancy.Occupied);
            return;
        }

        long width = 1L << patch.Shift;
        var block = patch.State == PointOccupancy.Occupied ? new SpatialBlock64(ulong.MaxValue) : default;
        for (long z = 0; z < width; z += 4)
        for (long y = 0; y < width; y += 4)
        for (long x = 0; x < width; x += 4)
        {
            var brick = BrickCoordinates.OfCell(new(patch.Min.X + x, patch.Min.Y + y, patch.Min.Z + z));
            if (patch.State == PointOccupancy.Nonresident)
                _explicit!.SetNonresident(brick);
            else
                _explicit!.SetBrick(brick, block);
        }
    }

    public void Publish()
    {
        if (_persistent is not null)
            _persistent.Publish();
        else if (_native is not null)
            _native.Publish();
        else
            _explicit?.Publish();
    }

    public (long Backing, long History, int Roots) Account(ReadOnlySpan<VoxelWorkloadView> held)
    {
        if (_conventional is not null)
        {
            var memory = _conventional.Account();
            return (memory.StructuralBytes, 0, memory.Roots);
        }
        if (_native is not null)
        {
            var view = _native.Published;
            var account = new UniformAccounting();
            view.Account(account);
            long bytes = account.AccountedBytes;
            foreach (var older in held)
                older.Native?.Account(account);
            return (bytes, account.AccountedBytes - bytes, view.RootCount);
        }
        if (_persistent is { } persistent)
        {
            var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
            var view = persistent.Published;
            long bytes = view.Account(seen), history = 0;
            foreach (var old in held)
                history += old.Persistent?.Account(seen) ?? 0;
            return (bytes, history, view.RootCount);
        }
        var current = _explicit!.Published;
        var slots = new SnapshotAccounting();
        Account(current, slots);
        long backing = slots.ReservedBytes + slots.GroupHeaderEstimateBytes;
        foreach (var older in held)
            Account(older.Explicit, slots);
        return (backing, slots.ReservedBytes + slots.GroupHeaderEstimateBytes - backing, current.Tree?.Memory.Roots ?? 0);

        static void Account(ComparedSnapshot view, SnapshotAccounting accounting)
        {
            view.Flat?.Account(accounting);
            view.Tree?.Account(accounting);
        }
    }
}

internal readonly record struct VoxelWorkloadView(ConventionalOccupancy? Conventional, ComparedSnapshot Explicit, UniformSnapshot? Native, ConventionalOccupancy.View? Persistent = null)
{
    public long Revision => Native?.Revision ?? Persistent?.Revision ?? (Conventional is null ? Explicit.Revision : 0);
    public PointOccupancy GetCell(GridPoint cell) => Conventional?.GetCell(cell) ?? Persistent?.GetCell(cell) ?? Native?.GetCell(cell) ?? Explicit.GetCell(cell);
    public RegionOccupancy Classify(CellAddress address) => Conventional?.Classify(address) ?? Persistent?.Classify(address) ?? Native?.Classify(address).Occupancy
        ?? Explicit.Classify(address).Occupancy;
    public BrickRayResult Query(VoxelRay ray, RayQuery query) => Conventional?.Query(ray, query) ?? Persistent?.Query(ray, query) ?? Native?.Query(ray, query) ?? Explicit.Query(ray, query);

    public RegionReadResult ReadRegion<TVisitor>(GridBounds bounds, ref TVisitor visitor, RegionReadTrace? trace = null)
        where TVisitor : IRegionVisitor, allows ref struct => Native is { } native
        ? native.ReadRegion(bounds, ref visitor, default(RegionBox), trace: trace)
        : Explicit.Tree!.ReadRegion(bounds, ref visitor, default(RegionBox), trace: trace);
}

internal readonly record struct WorkloadRegion(GridPoint Min, int Shift, RegionOccupancy Occupancy);

internal sealed class VoxelWorkload
{
    private readonly HashSet<GridPoint> _free = [];
    private readonly Queue<GridPoint> _pending = [];
    private readonly HashSet<GridPoint> _blocked = [];
    private readonly RegionLod _logical = new(32768);
    private readonly List<RegionLodTile> _tiles = [];
    private static readonly GridPoint[] Moves = [new(1,0,0),new(-1,0,0),new(0,1,0),new(0,-1,0),new(0,0,1),new(0,0,-1)];
    public readonly List<WorkloadRegion> Lod = [];
    public int Visited { get; private set; }

    public void Select(VoxelWorkloadView view, GridPoint min, int shift, int stop)
    {
        var visitor = _logical.Begin(shift, stop);
        var result = view.ReadRegion(TreeCoordinates.Box(min, 1L << shift), ref visitor);
        result = _logical.Write(min, _tiles, 32768, result);
        if (result.Stop != RegionStop.Complete)
            throw new InvalidOperationException("The authored LOD tile exceeded its bound.");
        Visited = _logical.ScratchNodes;
        Lod.Clear();
        foreach (var tile in _tiles)
            Lod.Add(new(tile.Min, tile.Shift, tile.Occupancy));
    }

    public (long Count, GridPoint Min, GridPoint Max, GridPoint Moments) Summarize(VoxelWorkloadView view, GridPoint min, int shift)
    {
        var visitor = new WorkloadMoments();
        if (!view.ReadRegion(TreeCoordinates.Box(min, 1L << shift), ref visitor).IsExact)
            throw new InvalidOperationException("The authored moments region needs available occupancy.");
        return visitor.Value;
    }

    public int Connected(VoxelWorkloadView view, GridBounds bounds, GridPoint seed)
    {
        _blocked.Clear();
        var visitor = new BlockedCells(_blocked);
        if (view.ReadRegion(bounds, ref visitor).Stop != RegionStop.Complete)
            throw new InvalidOperationException("The authored navigation region exceeded its bound.");
        return Connected(point => _blocked.Contains(point) ? PointOccupancy.Occupied : PointOccupancy.Empty, bounds, seed);
    }

    public void Select(Func<CellAddress, RegionOccupancy> classify, DomainLattice lattice, GridPoint min, int shift, int stop)
    {
        Lod.Clear();
        Visited = 0;
        Visit(min, shift);

        void Visit(GridPoint point, int remaining)
        {
            Visited++;
            var status = classify(lattice.ResolveFinest(point, lattice.MaxDepth - remaining));
            if (status == RegionOccupancy.Empty)
                return;
            if (status == RegionOccupancy.Full || remaining == stop)
            {
                Lod.Add(new(point, remaining, status));
                return;
            }
            for (int i = 0; i < 8; i++)
                Visit(TreeCoordinates.ChildMin(point, i, remaining - 1), remaining - 1);
        }
    }

    public (long Count, GridPoint Min, GridPoint Max, GridPoint Moments) Summarize(Func<CellAddress, RegionOccupancy> classify,
        DomainLattice lattice, GridPoint min, int shift)
    {
        Select(classify, lattice, min, shift, 0);
        long count = 0;
        var lower = new GridPoint(long.MaxValue, long.MaxValue, long.MaxValue);
        var upper = new GridPoint(long.MinValue, long.MinValue, long.MinValue);
        var moments = default(GridPoint);
        foreach (var region in Lod)
        {
            if (region.Occupancy != RegionOccupancy.Full)
                continue;
            long width = 1L << region.Shift, volume = width * width * width;
            long moment = (width - 1) * volume / 2;
            count += volume;
            lower = new(Math.Min(lower.X, region.Min.X), Math.Min(lower.Y, region.Min.Y), Math.Min(lower.Z, region.Min.Z));
            upper = new(Math.Max(upper.X, region.Min.X + width), Math.Max(upper.Y, region.Min.Y + width), Math.Max(upper.Z, region.Min.Z + width));
            moments = new(moments.X + region.Min.X * volume + moment, moments.Y + region.Min.Y * volume + moment,
                moments.Z + region.Min.Z * volume + moment);
        }
        return count == 0 ? default : (count, lower, upper, moments);
    }

    public int Connected(Func<GridPoint, PointOccupancy> cell, GridBounds bounds, GridPoint seed)
    {
        _free.Clear();
        _pending.Clear();
        Visited = 0;
        TryAdd(seed);
        while (_pending.TryDequeue(out GridPoint current))
            foreach (var move in Moves)
                TryAdd(new(current.X + move.X, current.Y + move.Y, current.Z + move.Z));
        return _free.Count;

        void TryAdd(GridPoint point)
        {
            if (!WorkloadGeometry.Contains(bounds, point) || _free.Contains(point))
                return;
            Visited++;
            if (cell(point) == PointOccupancy.Empty && _free.Add(point))
                _pending.Enqueue(point);
        }
    }

    public static VoxelPatch[] Building()
    {
        var patches = new List<VoxelPatch>();
        DoorCorridorFixture.Populate((point, _) => patches.Add(new(point, 0)), closed: true);
        return patches.ToArray();
    }

    public static VoxelPatch[] Terrain() => [new(new(-16, 0, 0), 4), new(new(0, 0, 0), 4), new(new(16, 4, 4), 2),
        new(new(-16, 4, 4), 2, PointOccupancy.Empty), new(new(0, 16, 8), 2)];

    public static VoxelPatch[] Sparse(int count) => Enumerable.Range(0, count)
        .Select(i => new VoxelPatch(new((i & 63) * 128L, (i >> 6 & 63) * 128L, (i >> 12) * 128L), 0)).ToArray();

    public static void ApplyOracle(LabReference reference, ReadOnlySpan<VoxelPatch> patches)
    {
        foreach (var patch in patches)
        {
            long width = 1L << patch.Shift;
            if (patch.State == PointOccupancy.Nonresident)
            {
                for (long z = 0; z < width; z += 4)
                for (long y = 0; y < width; y += 4)
                for (long x = 0; x < width; x += 4)
                    reference.Apply([new(LabEditKind.NonresidentBrick, BrickCoordinates.OfCell(new(patch.Min.X + x, patch.Min.Y + y, patch.Min.Z + z)))]);
                continue;
            }
            if (patch.Shift >= 2)
            {
                for (long z = 0; z < width; z += 4)
                for (long y = 0; y < width; y += 4)
                for (long x = 0; x < width; x += 4)
                    reference.Apply([new(LabEditKind.EmptyBrick, BrickCoordinates.OfCell(new(patch.Min.X + x, patch.Min.Y + y, patch.Min.Z + z)))]);
                if (patch.State == PointOccupancy.Empty)
                    continue;
            }
            var kind = patch.State == PointOccupancy.Empty ? LabEditKind.Clear : LabEditKind.Occupy;
            for (long z = 0; z < width; z++)
            for (long y = 0; y < width; y++)
            for (long x = 0; x < width; x++)
                reference.Apply([new(kind, new(patch.Min.X + x, patch.Min.Y + y, patch.Min.Z + z))]);
        }
    }
}
