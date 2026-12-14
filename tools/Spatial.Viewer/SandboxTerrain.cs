using System.Diagnostics;
using Godot;
using SpatialLab;

internal readonly record struct SandboxMeshWork(int Regions, int Classifications, int Enumerations, int PointQueries,
    int ExtractedFaces, int UploadedVertices, int UnavailableReads, long OccupancyTicks, long SurfaceTicks, long BuildTicks, long SubmitTicks,
    int Demanded, int Entered, int Left, int Dirty, int Created, int Retired, int Prepared,
    long DiscoveryTicks, long ReconcileTicks, long RetirementTicks, long Started, long Finished, long? ClassificationTicks);

internal sealed class SandboxTerrain(Node3D parent)
{
    private readonly StandardMaterial3D _material = new() { VertexColorUseAsAlbedo = true, Roughness = .95f };
    private readonly Dictionary<GridPoint, (MeshInstance3D Node, int Faces)> _chunks = [];
    private readonly SandboxSurface _surface = new();
    private readonly SandboxDemand _demand = new();
    internal Action<SandboxSurfaceSample>? ReportSurface { get; set; }

    public int Capacity => _chunks.EnsureCapacity(0);
    public int VisibleRegions => _chunks.Count;
    public int Demanded => _demand.Count;
    public IEnumerable<GridPoint> PreparedKeys => _chunks.Keys;
    public int Faces { get; private set; }
    public Vector3 Origin(GridPoint key) => _chunks[key].Node.GlobalPosition;
    public Mesh? MeshOf(GridPoint key) => _chunks.TryGetValue(key, out var chunk) ? chunk.Node.Mesh : null;

    public void Clear()
    {
        foreach (var (node, _) in _chunks.Values)
        {
            Release(node);
        }
        _chunks.Clear();
        _demand.Reconcile(default, Array.Empty<GridPoint>());
        Faces = 0;
    }

    private void Release(MeshInstance3D node)
    {
        var mesh = node.Mesh;
        node.Mesh = null;
        mesh.Dispose();
        parent.RemoveChild(node);
        node.QueueFree();
    }

    public SandboxMeshWork Refresh(SandboxWorld world, Vector3 camera)
    {
        long started = Stopwatch.GetTimestamp();
        var next = SandboxDemand.Around(new(camera.X, camera.Y, camera.Z), world.Bounds);
        int dirty = world.Dirty.Count;
        if (_demand.Window == next && dirty == 0) return default;
        long discovered = Stopwatch.GetTimestamp();
        _demand.Reconcile(next, world.Dirty);
        long reconciled = Stopwatch.GetTimestamp();
        int retired = 0, created = 0;
        foreach (var key in _demand.Leave)
        {
            if (!_chunks.Remove(key, out var previous)) continue;
            Faces -= previous.Faces;
            Release(previous.Node);
            retired++;
        }
        long retirement = Stopwatch.GetTimestamp() - reconciled;
        var view = world.Read;
        int faces = 0;
        long build = 0, submission = 0;
        SandboxSurfaceWork work = default;
        foreach (var key in _demand.Prepare)
        {
            _surface.Extract(view, world.Bounds, key, ref work, ReportSurface);
            int count = _surface.Faces.Count;
            faces += count;
            long start = Stopwatch.GetTimestamp();
            using var data = count == 0 ? null : Build(key);
            build += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
            int before = _chunks.Count;
            Replace(key, data, count);
            if (_chunks.Count > before) created++;
            if (_chunks.Count < before) retired++;
            submission += Stopwatch.GetTimestamp() - start;
        }
        world.ClearDirty();
        return new(_demand.Prepare.Count, work.Classifications, work.Enumerations, work.PointQueries, faces, faces * 4,
            work.UnavailableReads, work.OccupancyTicks, work.SurfaceTicks, build, submission, Demanded, _demand.Entered,
            _demand.Leave.Count, dirty, created, retired, _chunks.Count, discovered - started, reconciled - discovered,
            retirement, started, Stopwatch.GetTimestamp(), ReportSurface is null ? null : work.ClassificationTicks);
    }

    private Godot.Collections.Array Build(GridPoint key)
    {
        var buffers = _surface.Build<GodotVertices, Vector3, Color>(key);
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = buffers.Vertices;
        data[(int)Mesh.ArrayType.Normal] = buffers.Normals;
        data[(int)Mesh.ArrayType.Color] = buffers.Colors;
        data[(int)Mesh.ArrayType.Index] = buffers.Indices;
        return data;
    }

    private void Replace(GridPoint key, Godot.Collections.Array? data, int faces)
    {
        bool has = _chunks.TryGetValue(key, out var old);
        if (has) Faces -= old.Faces;
        if (data is null)
        {
            if (has)
            {
                _chunks.Remove(key);
                Release(old.Node);
            }
            return;
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        var node = has ? old.Node : new MeshInstance3D { Position = Position(key), MaterialOverride = _material };
        var previous = node.Mesh;
        node.Mesh = mesh;
        previous?.Dispose();
        if (!has) parent.AddChild(node);
        _chunks[key] = (node, faces);
        Faces += faces;
    }

    public static Vector3 Position(GridPoint p) => new(p.X, p.Y, p.Z);

    private readonly struct GodotVertices : ISandboxVertices<Vector3, Color>
    {
        public static Vector3 Vector(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
        public static Color Color(float r, float g, float b) => new(r, g, b, 1);
    }
}
