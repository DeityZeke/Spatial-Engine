namespace SpatialLab;

/// <summary>Replays the same manifest and edits on all participating snapshots and the independent oracle.</summary>
internal sealed class LabSession
{
    private readonly ComparisonWorld[] _worlds;
    private readonly ComparisonWorld[]? _incremental;
    private readonly ComparisonWorld[]? _paged;
    private readonly ComparisonWorld? _partitioned;
    private readonly ComparisonWorld? _compressed;
    private readonly ComparisonWorld? _accelerated;
    private readonly ComparisonWorld[] _composed;
    private LabFrame? _pending;

    public LabSession(LabScenario scenario, bool includeIncremental = false, bool includePages = false, bool includePartitioned = false,
        bool includeCompressed = false, bool includeAcceleration = false, ComparisonWorld[]? composed = null)
    {
        Scenario = scenario;
        _composed = composed ?? [];
        _worlds = Enum.GetValues<ComparedBackend>().Select(backend => new ComparisonWorld(scenario.Lattice, backend)).ToArray();
        if (includeIncremental)
            _incremental = [new ComparisonWorld(scenario.Lattice, ComparedBackend.Octree, incremental: true),
                new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, incremental: true)];
        if (includePages)
            _paged = [.. Enum.GetValues<TreePageMode>().Where(mode => mode != TreePageMode.None)
                .Select(mode => new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, pages: mode))];
        if (includePartitioned)
            _partitioned = new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, pages: TreePageMode.TwoLevels,
                directory: RootDirectoryMode.Hash256);
        if (includeCompressed)
            _compressed = new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, compress: true);
        if (includeAcceleration)
            _accelerated = new ComparisonWorld(scenario.Lattice, ComparedBackend.Wide64, incremental: true,
                acceleration: RootAccelerationMode.SpatialMidpoint);
        foreach (var world in Worlds())
        {
            Apply(world, scenario.Initial);
            world.Publish();
        }
        Reference = new LabReference();
        Reference.Apply(scenario.Initial);
    }

    public LabScenario Scenario { get; }
    public LabReference Reference { get; }
    public int PublishedFrames { get; private set; }
    public int NextFrame => PublishedFrames % Scenario.Frames.Length;
    public bool HasPending => _pending.HasValue;
    public string NextName => Scenario.Frames[NextFrame].Name;

    public ComparedSnapshot Snapshot(ComparedBackend backend) => Snapshot(backend, incremental: false);

    public ComparedSnapshot Snapshot(ComparedBackend backend, bool incremental) =>
        incremental && backend != ComparedBackend.BrickGrid
            ? (_incremental ?? throw new InvalidOperationException("Incremental comparison was not enabled."))[(int)backend - 1].Published
            : _worlds[(int)backend].Published;

    public ComparedSnapshot PagedSnapshot(TreePageMode pages)
    {
        if (_paged is null || pages == TreePageMode.None)
            throw new InvalidOperationException("Paged comparison was not enabled.");
        return _paged[(int)pages - 1].Published;
    }

    public ComparedSnapshot PartitionedSnapshot() =>
        (_partitioned ?? throw new InvalidOperationException("Partitioned comparison was not enabled.")).Published;

    public ComparedSnapshot CompressedSnapshot() =>
        (_compressed ?? throw new InvalidOperationException("Compressed comparison was not enabled.")).Published;

    public ComparedSnapshot AcceleratedSnapshot() =>
        (_accelerated ?? throw new InvalidOperationException("Root acceleration was not enabled.")).Published;

    public ComparedSnapshot ComposedSnapshot(int index) => _composed[index].Published;

    private IEnumerable<ComparisonWorld> Worlds()
    {
        IEnumerable<ComparisonWorld> worlds = _worlds;
        if (_incremental is not null)
            worlds = worlds.Concat(_incremental);
        if (_paged is not null)
            worlds = worlds.Concat(_paged);
        if (_partitioned is not null)
            worlds = worlds.Append(_partitioned);
        if (_compressed is not null)
            worlds = worlds.Append(_compressed);
        if (_accelerated is not null)
            worlds = worlds.Append(_accelerated);
        return worlds.Concat(_composed);
    }

    public void Stage()
    {
        if (HasPending)
            return;

        var frame = Scenario.Frames[NextFrame];
        foreach (var world in Worlds())
            Apply(world, frame.Edits);
        _pending = frame;
    }

    public void Publish()
    {
        if (_pending is not { } pending)
            return;

        foreach (var world in Worlds())
            world.Publish();
        Reference.Apply(pending.Edits);
        PublishedFrames++;
        _pending = null;
    }

    private static void Apply(ComparisonWorld world, ReadOnlySpan<LabEdit> edits)
    {
        foreach (var edit in edits)
        {
            if (edit.Kind == LabEditKind.NonresidentBrick)
                world.SetNonresident(edit.Position);
            else if (edit.Kind == LabEditKind.EmptyBrick)
                world.SetBrick(edit.Position, default);
            else
                world.SetCell(edit.Position, edit.Kind == LabEditKind.Occupy);
        }
    }
}

internal sealed class LabReference
{
    private readonly HashSet<GridPoint> _voxels = [];
    private readonly HashSet<GridPoint> _nonresident = [];

    public long OccupiedVoxels => _voxels.Count;

    public PointOccupancy GetCell(GridPoint cell)
    {
        var brick = new GridPoint(cell.X >> 2, cell.Y >> 2, cell.Z >> 2);
        if (_nonresident.Contains(brick))
            return PointOccupancy.Nonresident;
        return _voxels.Contains(cell) ? PointOccupancy.Occupied : PointOccupancy.Empty;
    }

    public void Apply(ReadOnlySpan<LabEdit> edits)
    {
        foreach (var edit in edits)
        {
            if (edit.Kind == LabEditKind.Occupy)
                _voxels.Add(edit.Position);
            else if (edit.Kind == LabEditKind.Clear)
                _voxels.Remove(edit.Position);
            else
            {
                var box = BrickBox(edit.Position);
                for (long z = box.Min.Z; z < box.Max.Z; z++)
                for (long y = box.Min.Y; y < box.Max.Y; y++)
                for (long x = box.Min.X; x < box.Max.X; x++)
                    _voxels.Remove(new GridPoint(x, y, z));
                if (edit.Kind == LabEditKind.NonresidentBrick)
                    _nonresident.Add(edit.Position);
                else
                    _nonresident.Remove(edit.Position);
            }
        }
    }

    public BrickRayResult Query(VoxelRay ray, RayQuery query)
    {
        // Brute-force slab tests over authoritative coordinates, independent of Morton keys and traversal.
        WorldVoxelHit? best = null;
        double earliest = ray.MaxParameter;
        foreach (var point in _voxels)
        {
            var box = new GridBounds(point, new GridPoint(point.X + 1, point.Y + 1, point.Z + 1));
            if (Intersect(ray, box, out var interval) && interval.Enter < earliest)
            {
                if (query == RayQuery.Any)
                    return new BrickRayResult(RayProof.Hit, QueryStop.Complete);
                earliest = interval.Enter;
                best = new WorldVoxelHit(point, interval);
            }
        }

        foreach (var brick in _nonresident)
            if (Intersect(ray, BrickBox(brick), out var span) && span.Enter < earliest)
                return new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, best);

        return best is { } hit ? new BrickRayResult(RayProof.Hit, QueryStop.Complete, hit)
            : new BrickRayResult(RayProof.Miss, QueryStop.Complete);
    }

    public RegionOccupancy Classify(GridBounds region)
    {
        foreach (var brick in _nonresident)
        {
            var box = BrickBox(brick);
            if (box.Min.X < region.Max.X && box.Max.X > region.Min.X
                && box.Min.Y < region.Max.Y && box.Max.Y > region.Min.Y
                && box.Min.Z < region.Max.Z && box.Max.Z > region.Min.Z)
                return RegionOccupancy.Unresolved;
        }

        UInt128 count = 0;
        foreach (var voxel in _voxels)
            if (voxel.X >= region.Min.X && voxel.X < region.Max.X && voxel.Y >= region.Min.Y
                && voxel.Y < region.Max.Y && voxel.Z >= region.Min.Z && voxel.Z < region.Max.Z)
                count++;
        UInt128 width = (UInt128)(region.Max.X - region.Min.X);
        return count == 0 ? RegionOccupancy.Empty : count == width * width * width ? RegionOccupancy.Full : RegionOccupancy.Mixed;
    }

    private static GridBounds BrickBox(GridPoint brick) => new(
        new GridPoint(brick.X * 4, brick.Y * 4, brick.Z * 4),
        new GridPoint(brick.X * 4 + 4, brick.Y * 4 + 4, brick.Z * 4 + 4));

    private static bool Intersect(VoxelRay ray, GridBounds box, out RayInterval interval)
    {
        var x = Span(box.Min.X, box.Max.X, ray.Origin.X, ray.Direction.X);
        var y = Span(box.Min.Y, box.Max.Y, ray.Origin.Y, ray.Direction.Y);
        var z = Span(box.Min.Z, box.Max.Z, ray.Origin.Z, ray.Direction.Z);
        double enter = Math.Max(0, Math.Max(x.Enter, Math.Max(y.Enter, z.Enter)));
        double exit = Math.Min(ray.MaxParameter, Math.Min(x.Exit, Math.Min(y.Exit, z.Exit)));
        interval = new RayInterval(enter, exit);
        return enter < exit;
    }

    private static RayInterval Span(long lo, long hi, double origin, double direction)
    {
        if (direction > 0)
            return new RayInterval((lo - origin) / direction, (hi - origin) / direction);
        if (direction < 0)
            return new RayInterval((hi - origin) / direction, (lo - origin) / direction);
        return origin >= lo && origin < hi ? new RayInterval(double.NegativeInfinity, double.PositiveInfinity)
            : new RayInterval(double.PositiveInfinity, double.NegativeInfinity);
    }
}
