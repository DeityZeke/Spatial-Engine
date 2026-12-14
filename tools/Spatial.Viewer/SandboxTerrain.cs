using System.Diagnostics;
using Godot;
using SpatialLab;

internal readonly record struct SandboxMeshWork(int Regions, int Classifications, int Enumerations, int PointQueries,
    int ExtractedFaces, int UploadedVertices, int UnavailableReads, long OccupancyTicks, long SurfaceTicks, long BuildTicks, long SubmitTicks);

internal sealed class SandboxTerrain
{
    private const int Edge = SandboxWorld.RegionEdge, Padded = Edge + 2;
    private readonly Node3D _parent;
    private readonly StandardMaterial3D _material = new()
    {
        VertexColorUseAsAlbedo = true,
        Roughness = .95f
    };
    private readonly Dictionary<GridPoint, (MeshInstance3D Node, int Faces)> _chunks = [];
    private readonly GridPoint[] _coordinates = new GridPoint[Edge * Edge * Edge];
    private readonly byte[] _cells = new byte[Padded * Padded * Padded];
    private readonly List<Face> _faces = new(Edge * Edge * 6);

    public int VisibleRegions => _chunks.Count;
    public int Faces { get; private set; }
    public Mesh? MeshOf(GridPoint key) => _chunks.TryGetValue(key, out var chunk) ? chunk.Node.Mesh : null;

    public SandboxTerrain(Node3D parent) => _parent = parent;

    public void Clear()
    {
        foreach (var (node, _) in _chunks.Values)
        {
            _parent.RemoveChild(node);
            node.QueueFree();
        }
        _chunks.Clear();
        Faces = 0;
    }

    public SandboxMeshWork Refresh(SandboxWorld world)
    {
        var view = world.View;
        int regions = world.Dirty.Count, classes = 0, copies = 0, points = 0, faces = 0, unknown = 0;
        long occupancy = 0, surface = 0, build = 0, submission = 0;
        foreach (var key in world.Dirty)
        {
            long start = Stopwatch.GetTimestamp();
            var region = view.Lattice.ResolveFinest(key, SandboxWorld.RegionDepth);
            var classification = view.Classify(region).Occupancy;
            classes++;
            _faces.Clear();
            if (classification == RegionOccupancy.Empty)
            {
                occupancy += Stopwatch.GetTimestamp() - start;
                start = Stopwatch.GetTimestamp();
                Replace(key, null);
                submission += Stopwatch.GetTimestamp() - start;
                continue;
            }

            Array.Clear(_cells);
            if (classification == RegionOccupancy.Full)
            {
                for (int z = 0; z < Edge; z++)
                for (int y = 0; y < Edge; y++) _cells.AsSpan(Index(0, y, z), Edge).Fill(1);
            }
            else
            {
                var copy = view.CopyOccupied(region, _coordinates);
                copies++;
                if (copy.Stop != OccupancyRegionStop.Complete)
                    throw new InvalidOperationException("The padded render-region read must fit all occupied cells.");
                if (copy.SawUnavailable)
                {
                    unknown++;
                    // Resolve unknown interior neighbors explicitly whenever region coverage is incomplete.
                    for (int z = 0; z < Edge; z++)
                    for (int y = 0; y < Edge; y++)
                    for (int x = 0; x < Edge; x++)
                        _cells[Index(x, y, z)] = Read(new(key.X + x, key.Y + y, key.Z + z));
                }
                else
                    foreach (var cell in _coordinates.AsSpan(0, copy.Written))
                        _cells[Index((int)(cell.X - key.X), (int)(cell.Y - key.Y), (int)(cell.Z - key.Z))] = 1;
            }

            foreach (var normal in SandboxWorld.Faces)
            {
                var neighboring = new GridPoint(key.X + normal.X * Edge, key.Y + normal.Y * Edge, key.Z + normal.Z * Edge);
                if (!world.Contains(neighboring)) continue;
                var neighbor = view.Classify(view.Lattice.ResolveFinest(neighboring, SandboxWorld.RegionDepth)).Occupancy;
                classes++;
                if (neighbor == RegionOccupancy.Empty) continue;
                int side = normal.X + normal.Y + normal.Z > 0 ? Edge : -1;
                for (int v = 0; v < Edge; v++)
                for (int u = 0; u < Edge; u++)
                {
                    int x = normal.X != 0 ? side : u;
                    int y = normal.Y != 0 ? side : normal.X != 0 ? u : v;
                    int z = normal.Z != 0 ? side : v;
                    _cells[Index(x, y, z)] = neighbor == RegionOccupancy.Full ? (byte)1 : Read(new(key.X + x, key.Y + y, key.Z + z));
                }
            }
            occupancy += Stopwatch.GetTimestamp() - start;

            start = Stopwatch.GetTimestamp();
            for (int z = 0; z < Edge; z++)
            for (int y = 0; y < Edge; y++)
            for (int x = 0; x < Edge; x++)
            {
                if (_cells[Index(x, y, z)] != 1) continue;
                if (classification == RegionOccupancy.Full && x is > 0 and < Edge - 1 &&
                    y is > 0 and < Edge - 1 && z is > 0 and < Edge - 1) continue;
                for (int side = 0; side < SandboxWorld.Faces.Length; side++)
                {
                    var n = SandboxWorld.Faces[side];
                    if (_cells[Index(x + (int)n.X, y + (int)n.Y, z + (int)n.Z)] == 0)
                        _faces.Add(new(x, y, z, side));
                }
            }
            faces += _faces.Count;
            surface += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
            var data = _faces.Count > 0 ? Build(key) : null;
            build += Stopwatch.GetTimestamp() - start;
            start = Stopwatch.GetTimestamp();
            Replace(key, data);
            submission += Stopwatch.GetTimestamp() - start;
        }
        world.ClearDirty();
        return new(regions, classes, copies, points, faces, faces * 4, unknown, occupancy, surface, build, submission);

        byte Read(GridPoint p)
        {
            points++;
            return view.GetCell(p) switch { PointOccupancy.Empty => 0, PointOccupancy.Occupied => 1, _ => 2 };
        }
    }

    private Godot.Collections.Array Build(GridPoint key)
    {
        int count = _faces.Count;
        var vertices = new Vector3[count * 4];
        var normals = new Vector3[vertices.Length];
        var colors = new Color[vertices.Length];
        var indices = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            var face = _faces[i];
            var n = Position(SandboxWorld.Faces[face.Side]);
            var u = face.Side < 2 ? Vector3.Up : face.Side < 4 ? Vector3.Back : Vector3.Right;
            var v = n.Cross(u);
            var center = new Vector3(face.X + .5f, face.Y + .5f, face.Z + .5f) + n * .5f;
            var cell = new GridPoint(key.X + face.X, key.Y + face.Y, key.Z + face.Z);
            Color color = ColorOf(cell, face.Side);
            int vertex = i * 4, index = i * 6;
            vertices[vertex] = center - .5f * (u + v);
            vertices[vertex + 1] = center + .5f * (u - v);
            vertices[vertex + 2] = center + .5f * (u + v);
            vertices[vertex + 3] = center + .5f * (v - u);
            for (int j = 0; j < 4; j++) { normals[vertex + j] = n; colors[vertex + j] = color; }
            // Godot considers clockwise triangle winding front-facing.
            indices[index] = vertex;
            indices[index + 1] = vertex + 2;
            indices[index + 2] = vertex + 1;
            indices[index + 3] = vertex;
            indices[index + 4] = vertex + 3;
            indices[index + 5] = vertex + 2;
        }
        var data = new Godot.Collections.Array();
        data.Resize((int)Mesh.ArrayType.Max);
        data[(int)Mesh.ArrayType.Vertex] = vertices;
        data[(int)Mesh.ArrayType.Normal] = normals;
        data[(int)Mesh.ArrayType.Color] = colors;
        data[(int)Mesh.ArrayType.Index] = indices;
        return data;
    }

    private void Replace(GridPoint key, Godot.Collections.Array? data)
    {
        bool has = _chunks.TryGetValue(key, out var old);
        if (has) Faces -= old.Faces;
        if (data is null)
        {
            if (has)
            {
                _chunks.Remove(key);
                _parent.RemoveChild(old.Node);
                old.Node.QueueFree();
            }
            return;
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, data);
        var node = has ? old.Node : new MeshInstance3D { Position = Position(key), MaterialOverride = _material };
        node.Mesh = mesh;
        if (!has) _parent.AddChild(node);
        _chunks[key] = (node, _faces.Count);
        Faces += _faces.Count;
    }

    private static Color ColorOf(GridPoint cell, int face)
    {
        Color color;
        if (SandboxWorld.DoorCell(cell)) color = new("#6e4e37");
        else if (SandboxWorld.Workshop(cell) && cell.Y > 0) color = cell.Y == 8 ? new("#445659") : new("#b77558");
        else if (SandboxWorld.PumpHouse(cell) && cell.Y > 0) color = cell.Y >= 6 ? new("#455d69") : new("#c2b396");
        else if (SandboxWorld.Courtyard(cell)) color = new("#9b9180");
        else if (cell.Y == SandboxWorld.Ground(cell) && face == 2) color = new("#78915f");
        else if (cell.Y < 0) color = new("#76604d");
        else color = new("#887758");
        uint variation = unchecked((uint)(cell.X * 83 ^ cell.Y * 173 ^ cell.Z * 239)) & 15;
        float tint = .92f + variation * .009f;
        return new(color.R * tint, color.G * tint, color.B * tint, 1);
    }

    public static Vector3 Position(GridPoint p) => new(p.X, p.Y, p.Z);
    private static int Index(int x, int y, int z) => (x + 1) + Padded * ((y + 1) + Padded * (z + 1));
    private readonly record struct Face(int X, int Y, int Z, int Side);
}
