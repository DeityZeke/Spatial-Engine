using System.Diagnostics;
using SpatialLab;

internal readonly record struct SandboxSize(int Width, int Height, int Depth)
{
    public GridBounds Bounds => new(new(-Width / 2, -8, -Depth / 2), new(Width / 2, Height - 8, Depth / 2));

    public void Validate()
    {
        if (Width is < 48 or > 128 || Depth is < 48 or > 128 || Width % 16 != 0 || Depth % 16 != 0 ||
            Height is < 32 or > 64 || Height % 8 != 0)
            throw new ArgumentException("Width and depth must be multiples of 16 in [48, 128]. Height must be a multiple of 8 in [32, 64].");
    }
}

internal readonly record struct SandboxBlockEdit(GridPoint Cell, bool Occupied);
internal readonly record struct SandboxChunkWork(int ChangedChunks, int CopiedEntries);
internal readonly record struct SandboxEditResult(long Started, long MutationTicks, int Changed, int DirtyRegions);
internal readonly record struct SandboxPick(RayProof Proof, QueryStop Stop, GridPoint? Hit, GridPoint? Placement);

internal sealed class SandboxWorld
{
    public const int RegionEdge = 8, RegionDepth = 1;
    public static readonly GridPoint[] Faces = [new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1)];
    public static readonly GridPoint LocalEdit = new(4, 1, 9), SeamEdit = new(0, 1, 11), RenderSeamEdit = new(8, 1, 9);
    public static readonly DomainPoint DoorProbe = new(-11.5, 2.5, -1.5);
    public DomainLattice Lattice { get; } = new(4, 4, 4, 4);
    public GridBounds Bounds { get; }
    public SandboxRead Read { get; private set; }
    public OccupancyView View => Read.Core;
    private readonly SandboxChunks? _chunks;
    private readonly WsvtTraversal _mode = WsvtTraversal.Summaries;

    public SandboxWorld(int scale, string backend, GridPoint[] seed, bool legacyHash = false)
    {
        Bounds = SandboxExpanded.Bounds(scale);
        switch (backend)
        {
            case "compact": _world = new(Lattice, OccupancyProfile.Compact); break;
            case "mutable": case "published": _chunks = new(backend == "published", legacyHash); break;
            case "w1-t2": case "w2-t2": case "w1-t0": case "w2-t0":
                _wide = new(Lattice, backend[1] == '1' ? WsvtLayout.Contiguous : WsvtLayout.Paged);
                if (backend[^1] == '0') _mode = WsvtTraversal.Direct;
                break;
            default: throw new ArgumentException(nameof(backend));
        }
        foreach (var cell in seed)
        {
            if (!Contains(cell)) throw new ArgumentOutOfRangeException(nameof(seed));
            Stage(cell, true);
        }
        Occupied = seed.Length;
        Publish();
    }
    public int Occupied { get; private set; }
    private readonly OccupancyWorld? _world;
    private readonly WsvtWorld? _wide;
    private readonly HashSet<GridPoint> _dirty = [];
    public IReadOnlyCollection<GridPoint> Dirty => _dirty;

    public SandboxWorld(SandboxSize size, WsvtLayout? experiment = null)
    {
        size.Validate();
        Bounds = size.Bounds;
        if (experiment is { } layout) _wide = new(Lattice, layout);
        else _world = new(Lattice, OccupancyProfile.Compact);
        for (long z = Bounds.Min.Z; z < Bounds.Max.Z; z++)
        for (long x = Bounds.Min.X; x < Bounds.Max.X; x++)
        for (long y = Bounds.Min.Y; y < Bounds.Max.Y; y++)
        {
            var cell = new GridPoint(x, y, z);
            if (!Seed(cell)) continue;
            Stage(cell, true);
            Occupied++;
        }
        Publish();
    }

    // Exhaustive reference for the finite regression and historical benchmark fixtures only.
    public IEnumerable<GridPoint> Regions()
    {
        for (long z = Bounds.Min.Z; z < Bounds.Max.Z; z += RegionEdge)
        for (long y = Bounds.Min.Y; y < Bounds.Max.Y; y += RegionEdge)
        for (long x = Bounds.Min.X; x < Bounds.Max.X; x += RegionEdge)
            yield return new(x, y, z);
    }

    public void ClearDirty() => _dirty.Clear();
    public bool Contains(GridPoint p) => Inside(p, Bounds);

    public SandboxEditResult Edit(ReadOnlySpan<SandboxBlockEdit> edits)
    {
        long start = Stopwatch.GetTimestamp();
        if (edits.IsEmpty) return default;
        var desired = new Dictionary<GridPoint, bool>(edits.Length);
        foreach (var edit in edits)
        {
            if (!Contains(edit.Cell) || Read.GetCell(edit.Cell) == PointOccupancy.Nonresident) return default;
            desired[edit.Cell] = edit.Occupied;
        }
        var changed = new List<SandboxBlockEdit>(desired.Count);
        foreach (var (cell, occupied) in desired)
            if ((Read.GetCell(cell) == PointOccupancy.Occupied) != occupied) changed.Add(new(cell, occupied));
        if (changed.Count == 0) return default;

        foreach (var edit in changed) Stage(edit.Cell, edit.Occupied);
        Publish();
        foreach (var edit in changed)
        {
            Occupied += edit.Occupied ? 1 : -1;
            var key = RegionOf(edit.Cell);
            _dirty.Add(key);
            foreach (var direction in Faces)
            {
                var neighbor = Add(edit.Cell, direction);
                var other = RegionOf(neighbor);
                if (other != key && Contains(other)) _dirty.Add(other);
            }
        }
        return new(start, Stopwatch.GetTimestamp() - start, changed.Count, _dirty.Count);
    }

    public SandboxEditResult Door(bool closed)
    {
        Span<SandboxBlockEdit> edits = stackalloc SandboxBlockEdit[6];
        int i = 0;
        for (int z = -2; z <= -1; z++)
        for (int y = 1; y <= 3; y++) edits[i++] = new(new(-14, y, z), closed);
        return Edit(edits);
    }

    public SandboxPick Pick(VoxelRay domainRay) => Pick(Read, Bounds, domainRay);

    internal void Stage(GridPoint cell, bool occupied)
    {
        if (_chunks is { } chunks) chunks.Set(cell, occupied ? PointOccupancy.Occupied : PointOccupancy.Empty);
        else if (_wide is { } wide) wide.StageCell(cell, occupied);
        else _world!.StageCell(cell, occupied);
    }

    internal void Publish() => Read = _chunks is { } chunks ? new(chunks.Publish(), Lattice, Bounds) :
        _wide is { } wide ? new(new OccupancyView(wide.Publish()), _mode) : new(_world!.Publish());

    internal SandboxRead Acquire() => _chunks is { } chunks ? new(chunks.Acquire(), Lattice, Bounds) :
        _wide is { } wide ? new(new OccupancyView(wide.Acquire()), _mode) : new(_world!.Acquire());

    internal object Publication => _chunks is { } chunks ? new SandboxChunkWork(chunks.ChangedChunks, chunks.CopiedEntries) :
        _wide is { } wide ? wide.LastPublication : ((TreeSnapshot)View.Backing).Publication;

    internal static SandboxPick Pick(SandboxRead view, GridBounds bounds, VoxelRay domainRay)
    {
        var ray = view.Lattice.ToFinestRay(domainRay);
        var proof = view.Cast(ray);
        if (proof.Proof != RayProof.Hit || proof.Stop != QueryStop.Complete || proof.Candidate is not { } hit || !Inside(hit.Cell, bounds))
            return new(proof.Proof, proof.Stop, null, null);

        // Highest slab entry establishes the face. Equal entries choose X, then Y, then Z.
        double x = Entry(ray.Origin.X, ray.Direction.X, hit.Cell.X);
        double y = Entry(ray.Origin.Y, ray.Direction.Y, hit.Cell.Y);
        double z = Entry(ray.Origin.Z, ray.Direction.Z, hit.Cell.Z);
        if (Math.Max(x, Math.Max(y, z)) < 0) return new(proof.Proof, proof.Stop, hit.Cell, null);
        var axis = x >= y && x >= z ? new GridPoint(-Math.Sign(ray.Direction.X), 0, 0) :
            y >= z ? new GridPoint(0, -Math.Sign(ray.Direction.Y), 0) : new GridPoint(0, 0, -Math.Sign(ray.Direction.Z));
        var adjacent = Add(hit.Cell, axis);
        GridPoint? placement = Inside(adjacent, bounds) && view.GetCell(adjacent) == PointOccupancy.Empty ? adjacent : null;
        return new(proof.Proof, proof.Stop, hit.Cell, placement);

        static double Entry(double at, double direction, long cell) =>
            direction == 0 ? double.NegativeInfinity : ((direction > 0 ? cell : cell + 1) - at) / direction;
    }

    public static GridPoint RegionOf(GridPoint p) => new(p.X & -RegionEdge, p.Y & -RegionEdge, p.Z & -RegionEdge);
    public static GridPoint Add(GridPoint a, GridPoint b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static bool Inside(GridPoint p, GridBounds b) => p.X >= b.Min.X && p.X < b.Max.X &&
        p.Y >= b.Min.Y && p.Y < b.Max.Y && p.Z >= b.Min.Z && p.Z < b.Max.Z;
    public static bool DoorCell(GridPoint p) => p.X == -14 && p.Y is >= 1 and <= 3 && p.Z is -2 or -1;
    public static bool Workshop(GridPoint p) => p.X is >= -14 and <= -2 && p.Z is >= -9 and <= 6;
    public static bool PumpHouse(GridPoint p) => p.X is >= 7 and <= 18 && p.Z is >= -14 and <= -5;
    public static bool Courtyard(GridPoint p) => p.Y == 0 && (p.X is >= -19 and <= 18 && p.Z is >= -3 and <= 1 ||
        p.X is >= 10 and <= 13 && p.Z is >= -5 and <= 9);

    public static int Ground(GridPoint p)
    {
        if (p.X >= 20) return p.X >= 27 ? 4 : 2;
        if (p.X < -19 && p.Z < -10) return p.Z < -22 ? 4 : 2;
        if (p.Z < -20) return 2;
        return 0;
    }

    public static bool Seed(GridPoint p)
    {
        long x = p.X, y = p.Y, z = p.Z;
        if (x is >= -6 and <= 5 && z is >= 10 and <= 16 && y is >= -5 and <= -2) return false;
        if (x is >= -2 and <= 1 && z is >= 17 and <= 23)
        {
            long step = Math.Min(0, z - 23);
            return y <= step;
        }
        if (y <= Ground(p)) return true;
        if (Workshop(p))
        {
            if (y == 8) return true;
            if (y is >= 1 and < 8 && (x is -14 or -2 || z is -9 or 6))
                return !(y is 4 or 5 && ((z is -9 or 6 && x is -11 or -10 or -6 or -5) || (x == -2 && z is 1 or 2)));
        }
        if (PumpHouse(p))
        {
            if (y == 6 || (y is 7 or 8 or 9 && x is 15 or 16 && z is -12 or -11)) return true;
            if (y is >= 1 and < 6 && (x is 7 or 18 || z is -14 or -5))
                return !(z == -5 && (y <= 3 && x is 11 or 12 || y == 4 && x is 8 or 16));
        }
        return (y == 1 && (x == -1 && z == 11 || x == 7 && z == 9)) ||
               (x is -18 or 5 && z is >= 2 and <= 6 && y <= 2) ||
               (z == 19 && x is >= 5 and <= 9 && y <= 1);
    }
}
