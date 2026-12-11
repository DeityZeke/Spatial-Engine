namespace SpatialLab;

internal enum ComparedBackend { BrickGrid, Octree, Wide64 }

internal sealed class ComparisonWorld
{
    private readonly SparseBrickGrid? _flat;
    private readonly HierarchicalBrickGrid? _tree;

    public ComparisonWorld(DomainLattice lattice, ComparedBackend backend, bool incremental = false, TreePageMode pages = TreePageMode.None,
        RootDirectoryMode directory = RootDirectoryMode.Flat, bool compress = false, RootAccelerationMode acceleration = RootAccelerationMode.None,
        bool directColumnRoots = false, CompressionAwareness awareness = CompressionAwareness.Disabled)
    {
        Backend = backend;
        if (backend == ComparedBackend.BrickGrid)
            _flat = new SparseBrickGrid(lattice);
        else
            _tree = new HierarchicalBrickGrid(lattice, backend == ComparedBackend.Octree ? TreeLayout.Octree : TreeLayout.Wide64,
                incremental, pages, directory, compress, acceleration, directColumnRoots, awareness);
    }

    public ComparedBackend Backend { get; }
    public ComparedSnapshot Published => new(_flat?.Published, _tree?.Published);

    public void TracePublication(TreePublicationTrace? trace)
    {
        if (_tree is { } tree)
            tree.Trace = trace;
    }

    public ComparedSnapshot Publish() => new(_flat?.Publish(), _tree?.Publish());

    public void SetCell(GridPoint cell, bool occupied)
    {
        if (_flat is { } flat)
            flat.SetCell(cell, occupied);
        else
            _tree!.SetCell(cell, occupied);
    }

    public void SetBrick(GridPoint brick, SpatialBlock64 block)
    {
        if (_flat is { } flat)
            flat.SetBrick(brick, block);
        else
            _tree!.SetBrick(brick, block);
    }

    public void SetNonresident(GridPoint brick)
    {
        if (_flat is { } flat)
            flat.SetNonresident(brick);
        else
            _tree!.SetNonresident(brick);
    }

    public static ComparisonWorld Door(ComparedBackend backend, bool closed)
    {
        var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
        DoorCorridorFixture.Populate(world.SetCell, closed);
        world.Publish();
        return world;
    }
}

internal readonly record struct ComparedSnapshot(BrickGridSnapshot? Flat, TreeSnapshot? Tree)
{
    public long Revision => Flat?.Revision ?? Tree!.Revision;
    public long OccupiedVoxels => Flat?.Memory.OccupiedVoxels ?? Tree!.Memory.OccupiedVoxels;
    public int ResidentBricks => Flat?.Memory.ResidentBricks ?? Tree!.Memory.ResidentBricks;

    public PointOccupancy GetCell(GridPoint cell) => Flat?.GetCell(cell) ?? Tree!.GetCell(cell);
    public BrickEntry GetBrick(GridPoint brick) => Flat?.GetBrick(brick) ?? Tree!.GetBrick(brick);

    public RegionResult Classify(CellAddress address, int? cap = null, int budget = int.MaxValue) =>
        Flat?.Classify(address, cap, budget) ?? Tree!.Classify(address, cap, budget);

    public BrickRayResult Query(VoxelRay ray, RayQuery query, int? cap = null, int budget = int.MaxValue) =>
        Flat is { } flat ? BrickRayTraversal.Query(flat, ray, query, cap, budget)
            : TreeRayTraversal.Query(Tree!, ray, query, cap, budget);

    public BrickRayResult Query(VoxelRay ray, RayQuery query, RayOptions options, int? cap = null, int budget = int.MaxValue) =>
        Flat is { } flat ? BrickRayTraversal.Query(flat, ray, query, cap, budget, options)
            : TreeRayTraversal.Query(Tree!, ray, query, cap, budget, options: options);
}
