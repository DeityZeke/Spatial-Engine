using System.Diagnostics;
using System.Numerics;
using SpatialLab;

internal struct SandboxSurfaceWork
{
    public int Classifications, Enumerations, PointQueries, UnavailableReads;
#if GODOT
    public long ClassificationTicks;
#endif
    public long OccupancyTicks, SurfaceTicks;
}

internal readonly record struct SandboxFace(int X, int Y, int Z, int Side);
internal readonly record struct SandboxSurfaceSample(GridPoint Region, RegionOccupancy Occupancy, int CellsVisited,
    int NeighborTests, int Faces, long Started, long Finished, double? CpuMs, ulong? CpuCycles);
internal readonly record struct SandboxBuffers<TVertex, TColor>(TVertex[] Vertices, TVertex[] Normals, TColor[] Colors, int[] Indices);

internal interface ISandboxVertices<TVertex, TColor>
{
    static abstract TVertex Vector(Vector3 value);
    static abstract TColor Color(float r, float g, float b);
}

internal sealed class SandboxSurface
{
    private const int Edge = SandboxWorld.RegionEdge, Padded = Edge + 2;
    private readonly GridPoint[] _coordinates = new GridPoint[Edge * Edge * Edge];
    private readonly byte[] _cells = new byte[Padded * Padded * Padded];
    private readonly List<SandboxFace> _faces = new(Edge * Edge * 6);

    public IReadOnlyList<SandboxFace> Faces => _faces;

    public void Extract(SandboxRead view, GridBounds bounds, GridPoint key, ref SandboxSurfaceWork work,
        Action<SandboxSurfaceSample>? report = null)
    {
        long start = Stopwatch.GetTimestamp();
        var region = view.Lattice.ResolveFinest(key, SandboxWorld.RegionDepth);
        var classification = view.Classify(region).Occupancy;
        work.Classifications++;
#if GODOT
        if (report is not null) work.ClassificationTicks += Stopwatch.GetTimestamp()-start;
#endif
        _faces.Clear();
        if (classification == RegionOccupancy.Empty)
        {
            work.OccupancyTicks += Stopwatch.GetTimestamp() - start;
            return;
        }

        Array.Clear(_cells);
        int occupied = Edge * Edge * Edge;
        if (classification == RegionOccupancy.Full)
        {
            for (int z = 0; z < Edge; z++)
            for (int y = 0; y < Edge; y++) _cells.AsSpan(Index(0, y, z), Edge).Fill(1);
        }
        else
        {
            var copy = view.CopyOccupied(region, _coordinates);
            occupied = copy.Written;
            work.Enumerations++;
            if (copy.Stop != OccupancyRegionStop.Complete)
                throw new InvalidOperationException("The padded render-region read must fit all occupied cells.");
            if (copy.SawUnavailable)
            {
                work.UnavailableReads++;
                for (int z = 0; z < Edge; z++)
                for (int y = 0; y < Edge; y++)
                for (int x = 0; x < Edge; x++)
                    _cells[Index(x, y, z)] = Read(view, new(key.X + x, key.Y + y, key.Z + z), ref work);
            }
            else
                foreach (var cell in _coordinates.AsSpan(0, copy.Written))
                    _cells[Index((int)(cell.X - key.X), (int)(cell.Y - key.Y), (int)(cell.Z - key.Z))] = 1;
        }

        foreach (var normal in SandboxWorld.Faces)
        {
            var neighboring = new GridPoint(key.X + normal.X * Edge, key.Y + normal.Y * Edge, key.Z + normal.Z * Edge);
            if (!SandboxWorld.Inside(neighboring, bounds)) continue;
#if GODOT
            long prior = report is null ? 0 : Stopwatch.GetTimestamp();
#endif
            var neighbor = view.Classify(view.Lattice.ResolveFinest(neighboring, SandboxWorld.RegionDepth)).Occupancy;
            work.Classifications++;
#if GODOT
            if (report is not null) work.ClassificationTicks += Stopwatch.GetTimestamp()-prior;
#endif
            if (neighbor == RegionOccupancy.Empty) continue;
            int side = normal.X + normal.Y + normal.Z > 0 ? Edge : -1;
            for (int v = 0; v < Edge; v++)
            for (int u = 0; u < Edge; u++)
            {
                int x = normal.X != 0 ? side : u;
                int y = normal.Y != 0 ? side : normal.X != 0 ? u : v;
                int z = normal.Z != 0 ? side : v;
                _cells[Index(x, y, z)] = neighbor == RegionOccupancy.Full ? (byte)1 : Read(view, new(key.X + x, key.Y + y, key.Z + z), ref work);
            }
        }
        work.OccupancyTicks += Stopwatch.GetTimestamp() - start;

        var cpuBefore = report is null ? default : SandboxWindowsTiming.ReadThread();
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
        long finish = Stopwatch.GetTimestamp();
        work.SurfaceTicks += finish - start;
        if (report is not null)
        {
            var cpuAfter = SandboxWindowsTiming.ReadThread();
            int processed = classification == RegionOccupancy.Full ? occupied - (Edge - 2) * (Edge - 2) * (Edge - 2) : occupied;
            report(new(key, classification, Edge * Edge * Edge, processed * 6, _faces.Count, start, finish,
                (cpuAfter.Cpu100Ns - cpuBefore.Cpu100Ns) / 10_000d,
                cpuAfter.Cycles >= cpuBefore.Cycles ? cpuAfter.Cycles - cpuBefore.Cycles : null));
        }
    }

    public SandboxBuffers<TVertex, TColor> Build<TFactory, TVertex, TColor>(GridPoint key)
        where TFactory : struct, ISandboxVertices<TVertex, TColor>
    {
        int count = _faces.Count;
        var vertices = new TVertex[count * 4];
        var normals = new TVertex[vertices.Length];
        var colors = new TColor[vertices.Length];
        var indices = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            var face = _faces[i];
            var direction = SandboxWorld.Faces[face.Side];
            var n = new Vector3(direction.X, direction.Y, direction.Z);
            var u = face.Side < 2 ? Vector3.UnitY : face.Side < 4 ? Vector3.UnitZ : Vector3.UnitX;
            var v = Vector3.Cross(n, u);
            var center = new Vector3(face.X + .5f, face.Y + .5f, face.Z + .5f) + n * .5f;
            var cell = new GridPoint(key.X + face.X, key.Y + face.Y, key.Z + face.Z);
            var rgb = ColorOf(cell, face.Side);
            var color = TFactory.Color(rgb.X, rgb.Y, rgb.Z);
            int vertex = i * 4, index = i * 6;
            vertices[vertex] = TFactory.Vector(center - .5f * (u + v));
            vertices[vertex + 1] = TFactory.Vector(center + .5f * (u - v));
            vertices[vertex + 2] = TFactory.Vector(center + .5f * (u + v));
            vertices[vertex + 3] = TFactory.Vector(center + .5f * (v - u));
            var normal = TFactory.Vector(n);
            for (int j = 0; j < 4; j++) { normals[vertex + j] = normal; colors[vertex + j] = color; }
            indices[index] = vertex;
            indices[index + 1] = vertex + 2;
            indices[index + 2] = vertex + 1;
            indices[index + 3] = vertex;
            indices[index + 4] = vertex + 3;
            indices[index + 5] = vertex + 2;
        }
        return new(vertices, normals, colors, indices);
    }

    private static Vector3 ColorOf(GridPoint cell, int face)
    {
        int color;
        if (SandboxWorld.DoorCell(cell)) color = 0x6e4e37;
        else if (SandboxWorld.Workshop(cell) && cell.Y > 0) color = cell.Y == 8 ? 0x445659 : 0xb77558;
        else if (SandboxWorld.PumpHouse(cell) && cell.Y > 0) color = cell.Y >= 6 ? 0x455d69 : 0xc2b396;
        else if (SandboxWorld.Courtyard(cell)) color = 0x9b9180;
        else if (cell.Y == SandboxWorld.Ground(cell) && face == 2) color = 0x78915f;
        else if (cell.Y < 0) color = 0x76604d;
        else color = 0x887758;
        uint variation = unchecked((uint)(cell.X * 83 ^ cell.Y * 173 ^ cell.Z * 239)) & 15;
        float tint = .92f + variation * .009f;
        return new(((color >> 16) / 255f) * tint, (((color >> 8) & 255) / 255f) * tint, ((color & 255) / 255f) * tint);
    }

    private static byte Read(SandboxRead view, GridPoint cell, ref SandboxSurfaceWork work)
    {
        work.PointQueries++;
        return view.GetCell(cell) switch { PointOccupancy.Empty => 0, PointOccupancy.Occupied => 1, _ => 2 };
    }

    private static int Index(int x, int y, int z) => (x + 1) + Padded * ((y + 1) + Padded * (z + 1));
}
