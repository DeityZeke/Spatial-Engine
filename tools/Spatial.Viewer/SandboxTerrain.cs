using System.Diagnostics;
using Godot;
using SpatialLab;

internal readonly record struct SandboxMeshWork(int Regions, int Classifications, int Enumerations, int PointQueries,
    int ExtractedFaces, int UploadedVertices, int UnavailableReads, long OccupancyTicks, long SurfaceTicks, long BuildTicks, long SubmitTicks);

internal sealed class SandboxTerrain(Node3D parent)
{
    private readonly StandardMaterial3D _material = new() { VertexColorUseAsAlbedo = true, Roughness = .95f };
    private readonly Dictionary<GridPoint, (MeshInstance3D Node, int Faces)> _chunks = [];
    private readonly SandboxSurface _surface = new();
    internal Action<SandboxSurfaceSample>? ReportSurface { get; set; }

    public int VisibleRegions => _chunks.Count;
    public int Faces { get; private set; }
    public Mesh? MeshOf(GridPoint key) => _chunks.TryGetValue(key, out var chunk) ? chunk.Node.Mesh : null;

    public void Clear()
    {
        foreach (var (node, _) in _chunks.Values)
        {
            parent.RemoveChild(node);
            node.QueueFree();
        }
        _chunks.Clear();
        Faces = 0;
    }

    public SandboxMeshWork Refresh(SandboxWorld world)
    {
        var view = world.View;
        int regions = world.Dirty.Count, faces = 0;
        long build = 0, submission = 0;
        SandboxSurfaceWork work = default;
        foreach (var key in world.Dirty)
        {
            _surface.Extract(view, world.Bounds, key, ref work, ReportSurface);
            int count = _surface.Faces.Count;
            faces += count;
            long start = Stopwatch.GetTimestamp();
            var data = count == 0 ? null : Build(key);
            build += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
            Replace(key, data, count);
            submission += Stopwatch.GetTimestamp() - start;
        }
        world.ClearDirty();
        return new(regions, work.Classifications, work.Enumerations, work.PointQueries, faces, faces * 4, work.UnavailableReads,
            work.OccupancyTicks, work.SurfaceTicks, build, submission);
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
                parent.RemoveChild(old.Node);
                old.Node.QueueFree();
            }
            return;
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        var node = has ? old.Node : new MeshInstance3D { Position = Position(key), MaterialOverride = _material };
        node.Mesh = mesh;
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
