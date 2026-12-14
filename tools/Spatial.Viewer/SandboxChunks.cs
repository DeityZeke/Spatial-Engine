using System.Numerics;
using SpatialLab;

// Conventional control. Only the published version copies edited chunks and directory buckets.
internal sealed class SandboxChunks(bool published, bool legacyHash = false)
{
    internal sealed class Chunk(ulong[]? bits = null)
    {
        public readonly ulong[] Bits = bits ?? new ulong[64];
        public ulong[]? Unknown;
        public int Count, Gaps;
        public Chunk Copy() => new(Bits.ToArray()) { Count = Count, Gaps = Gaps, Unknown = Unknown?.ToArray() };
    }

    internal sealed class Directory(bool shared, bool legacy)
    {
        internal readonly Dictionary<GridPoint, Chunk>?[] Buckets = new Dictionary<GridPoint, Chunk>?[shared ? 256 : 1];
        public bool LegacyHash => legacy;
        public int Index(GridPoint key) => Buckets.Length == 1 ? 0 : legacy ? key.GetHashCode() & 255 :
            RootPartitioning.Index(key, RootDirectoryMode.Hash256);
        public Chunk? Find(GridPoint key) => Buckets[Index(key)]?.GetValueOrDefault(key);
        public long Revision;
    }

    private Directory _current = new(published, legacyHash);
    private readonly Dictionary<GridPoint, Chunk> _pending = [];
    public Directory Acquire() => Volatile.Read(ref _current);
    public int CopiedEntries { get; private set; }
    public int ChangedChunks { get; private set; }
    public int StagingCapacity => _pending.Capacity;
    public static GridPoint Key(GridPoint p) => new(p.X >> 4, p.Y >> 4, p.Z >> 4);
    private static int Plane(GridPoint p) => (int)((p.X & 8) | ((p.Y & 8) << 1) | ((p.Z & 8) << 2) | (p.Z & 7));
    private static ulong Mask(GridPoint p) => 1UL << (int)((p.X & 7) + 8 * (p.Y & 7));

    public void Set(GridPoint p, PointOccupancy state)
    {
        var key = Key(p);
        var directory = _current;
        var table = published ? _pending : (directory.Buckets[0] ??= new());
        if (!table.TryGetValue(key, out var chunk))
        {
            chunk = published ? directory.Find(key)?.Copy() ?? new() : new();
            table.Add(key, chunk);
        }
        int plane = Plane(p);
        ulong mask = Mask(p);
        if ((chunk.Bits[plane] & mask) != 0) chunk.Count--;
        chunk.Bits[plane] &= ~mask;
        if (chunk.Unknown is { } gaps && (gaps[plane] & mask) != 0)
        {
            gaps[plane] &= ~mask;
            chunk.Gaps--;
        }
        if (state == PointOccupancy.Occupied)
        {
            chunk.Bits[plane] |= mask;
            chunk.Count++;
        }
        if (state == PointOccupancy.Nonresident)
        {
            (chunk.Unknown ??= new ulong[64])[plane] |= mask;
            chunk.Gaps++;
        }
        if (!published && chunk.Count + chunk.Gaps == 0) table.Remove(key);
    }

    public void Discard() => _pending.Clear();

    public Directory Publish()
    {
        if (!published)
        {
            _current.Revision++;
            return _current;
        }
        if (_pending.Count == 0) return _current;
        var next = new Directory(true, legacyHash) { Revision = _current.Revision + 1 };
        _current.Buckets.CopyTo(next.Buckets, 0);
        ChangedChunks = _pending.Count;
        CopiedEntries = 0;
        foreach (var (key, chunk) in _pending)
        {
            int index = next.Index(key);
            var bucket = next.Buckets[index];
            if (ReferenceEquals(bucket, _current.Buckets[index]))
            {
                CopiedEntries += bucket?.Count ?? 0;
                next.Buckets[index] = bucket = bucket is null ? new() : new(bucket);
            }
            if (chunk.Count + chunk.Gaps == 0) bucket!.Remove(key);
            else bucket![key] = chunk;
        }
        Volatile.Write(ref _current, next);
        _pending.Clear();
        return next;
    }

    public static PointOccupancy Point(Chunk? chunk, GridPoint p)
    {
        if (chunk is null) return PointOccupancy.Empty;
        int plane = Plane(p);
        ulong mask = Mask(p);
        if ((chunk.Bits[plane] & mask) != 0) return PointOccupancy.Occupied;
        return chunk.Unknown is { } unknown && (unknown[plane] & mask) != 0 ? PointOccupancy.Nonresident : PointOccupancy.Empty;
    }

    public static RegionResult Classify(Directory directory, GridPoint min)
    {
        var chunk = directory.Find(Key(min));
        if (chunk is null) return default;
        int start = Plane(min);
        ulong any = 0, all = ulong.MaxValue;
        for (int i = start; i < start + 8; i++)
        {
            if (chunk.Unknown is { } gaps && gaps[i] != 0) return new(RegionOccupancy.Unresolved, QueryStop.Nonresident);
            any |= chunk.Bits[i];
            all &= chunk.Bits[i];
        }
        return new(any == 0 ? RegionOccupancy.Empty : all == ulong.MaxValue ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    }

    public static OccupiedCells Copy(Directory directory, GridPoint min, Span<GridPoint> output)
    {
        var chunk = directory.Find(Key(min));
        if (chunk is null) return default;
        int written = 0;
        bool gap = false;
        for (int z = 0; z < 8; z++)
        {
            int plane = Plane(min) + z;
            gap |= chunk.Unknown is { } gaps && gaps[plane] != 0;
            for (ulong bits = chunk.Bits[plane]; bits != 0; bits &= bits - 1)
            {
                if (written == output.Length) return new(written, OccupancyRegionStop.OutputCapacity, gap);
                int bit = BitOperations.TrailingZeroCount(bits);
                output[written++] = new(min.X + (bit & 7), min.Y + (bit >> 3), min.Z + z);
            }
        }
        return new(written, OccupancyRegionStop.Complete, gap);
    }

    internal sealed class Counters { public int Probes, Missing, Fine; }

    public static BrickRayResult Cast(Directory directory, GridBounds bounds, VoxelRay ray, Counters? counts = null)
    {
        BrickRayTraversal.ValidateRay(ray);
        if (!CellRayStepper.Clip(ray, bounds, out var interval)) return default;
        var chunks = new CellRayStepper(ray, bounds, 4, interval);
        bool gap = false;
        while (chunks.MoveNext(out var key, out var span))
        {
            if (counts is not null) counts.Probes++;
            if (directory.Find(key) is not { } chunk)
            {
                if (counts is not null) counts.Missing++;
                continue;
            }
            GridPoint min = new(key.X << 4, key.Y << 4, key.Z << 4);
            var cells = new CellRayStepper(ray, new(min, SandboxWorld.Add(min, new(16, 16, 16))), 0, span);
            while (cells.MoveNext(out var p, out var hit))
            {
                if (counts is not null) counts.Fine++;
                var state = Point(chunk, p);
                if (state == PointOccupancy.Nonresident) gap = true;
                if (state == PointOccupancy.Occupied)
                    return gap ? new(RayProof.Unresolved, QueryStop.Nonresident, new(p, hit)) :
                        new(RayProof.Hit, QueryStop.Complete, new(p, hit));
            }
        }
        return gap ? new(RayProof.Unresolved, QueryStop.Nonresident) : default;
    }
}

// Only the common terrain operations are adapted. All region reads here are aligned 8-cubes.
internal readonly struct SandboxRead
{
    public readonly OccupancyView Core;
    public readonly SandboxChunks.Directory? Chunks;
    public readonly DomainLattice Lattice;
    private readonly GridBounds _bounds;
    public readonly WsvtTraversal Mode;
    public SandboxRead(OccupancyView view, WsvtTraversal mode = WsvtTraversal.Summaries)
    {
        Core = view;
        Lattice = view.Lattice;
        Mode = mode;
    }
    public SandboxRead(SandboxChunks.Directory directory, DomainLattice lattice, GridBounds bounds)
    {
        Chunks = directory;
        Lattice = lattice;
        _bounds = bounds;
    }
    public static implicit operator SandboxRead(OccupancyView view) => new(view);
    public long Revision => Chunks?.Revision ?? Core.Revision;
    public PointOccupancy GetCell(GridPoint cell) => Chunks is null ? Core.GetCell(cell) :
        SandboxChunks.Point(Chunks.Find(SandboxChunks.Key(cell)), cell);
    public RegionResult Classify(CellAddress address) => Chunks is null ? Core.Classify(address) :
        SandboxChunks.Classify(Chunks, Lattice.GetFinestBounds(address).Min);
    public OccupiedCells CopyOccupied(CellAddress address, Span<GridPoint> output) => Chunks is null ?
        Core.CopyOccupied(address, output) : SandboxChunks.Copy(Chunks, Lattice.GetFinestBounds(address).Min, output);
    public OccupancyRayResult Cast(VoxelRay ray)
    {
        if (Chunks is not null) return new(SandboxChunks.Cast(Chunks, _bounds, ray));
        if (Mode == WsvtTraversal.Direct) return new(((WsvtSnapshot)Core.Backing).Cast(ray, RayQuery.Closest, Mode));
        return Core.Cast(ray, RayQuery.Closest);
    }
}
