using System.Diagnostics;
using System.Numerics;
using SpatialLab;

internal static partial class WsvtEvidence
{
    private readonly struct CpuVertices : ISandboxVertices<Vector3, Vector4>
    {
        public static Vector3 Vector(Vector3 value) => value;
        public static Vector4 Color(float r, float g, float b) => new(r, g, b, 1);
    }

    private sealed class MeshPass
    {
        private readonly SandboxSurface _surface = new();
        public SandboxSurfaceWork Work;
        public long BuildTicks, Regions, Faces;
        public ulong Proof;

        public void Region(OccupancyView view, GridBounds bounds, GridPoint key, bool verify = false)
        {
            Regions++;
            _surface.Extract(view, bounds, key, ref Work);
            if (verify) CheckFaces(view, bounds, key);
            int count = _surface.Faces.Count;
            Faces += count;
            if (count == 0) return;
            long start = Stopwatch.GetTimestamp();
            var data = _surface.Build<CpuVertices, Vector3, Vector4>(key);
            BuildTicks += Stopwatch.GetTimestamp() - start;
            if (!verify) { GC.KeepAlive(data.Vertices); return; }
            Proof = PointHash(Proof, key);
            ulong payload = 0;
            foreach (var vertex in data.Vertices) payload = VectorHash(payload, vertex);
            foreach (var normal in data.Normals) payload = VectorHash(payload, normal);
            foreach (var color in data.Colors) payload = VectorHash(payload, new(color.X, color.Y, color.Z));
            foreach (int index in data.Indices) payload = Fold(payload, (ulong)index);
            Proof = Fold(Proof, payload);
        }

        public void Dirty(SandboxWorld world, bool verify = false)
        {
            foreach (var key in world.Dirty) Region(world.View, world.Bounds, key, verify);
            world.ClearDirty();
        }

        private void CheckFaces(OccupancyView view, GridBounds bounds, GridPoint key)
        {
            var provided = _surface.Faces.ToHashSet();
            foreach (var p in RegionKeys(new(key, Add(key, new(8, 8, 8))), 1))
            {
                if (view.GetCell(p) != PointOccupancy.Occupied) continue;
                for (int side = 0; side < 6; side++)
                {
                    var q = Add(p, SandboxWorld.Faces[side]);
                    if (SandboxWorld.Inside(q, bounds) && view.GetCell(q) != PointOccupancy.Empty) continue;
                    var face = new SandboxFace((int)(p.X - key.X), (int)(p.Y - key.Y), (int)(p.Z - key.Z), side);
                    if (!provided.Remove(face)) throw new InvalidOperationException($"Missing face {key}, {face}.");
                }
            }
            if (provided.Count != 0) throw new InvalidOperationException($"Unexpected faces in {key}.");
        }
    }

    private static object Extraction(Settings settings, string job, string profile)
    {
        if (job.StartsWith('Q')) return Regions(settings, job, profile);
        if (job == "M1") return SolidMesh(profile);
        long start = Stopwatch.GetTimestamp();
        var world = new SandboxWorld(new(64, 32, 64), Layout(profile));
        double construction = Ms(Stopwatch.GetTimestamp() - start);
        int passes = job == "M2" ? 8 : job == "M3" ? 60 : 24;
        var mesh = new MeshPass();
        var initialKeys = world.Regions().ToArray();
        foreach (var key in initialKeys) mesh.Region(world.View, world.Bounds, key);
        mesh = new MeshPass();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        var complete = new long[passes];
        long mutation = 0, workStart = Stopwatch.GetTimestamp();
        for (int i = 0; i < passes; i++)
        {
            start = Stopwatch.GetTimestamp();
            if (job == "M2")
                foreach (var key in initialKeys) mesh.Region(world.View, world.Bounds, key);
            else
            {
                var edit = job == "M3" ? ReplayEdit(world, i) : BatchEdit(world, i);
                mutation += edit.MutationTicks;
                mesh.Dirty(world);
            }
            complete[i] = Stopwatch.GetTimestamp() - start;
        }
        double elapsed = Ms(Stopwatch.GetTimestamp() - workStart);
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var proof = new MeshPass();
        var reference = new SandboxWorld(new(64, 32, 64), Layout(profile));
        foreach (var key in initialKeys) proof.Region(reference.View, reference.Bounds, key, true);
        if (job != "M2") for (int i = 0; i < passes; i++)
        {
            _ = job == "M3" ? ReplayEdit(reference, i) : BatchEdit(reference, i);
            proof.Dirty(reference, true);
        }
        return new
        {
            ConstructionMs = construction, TotalMs = elapsed, Complete = Distribution(complete), Allocated = allocated,
            MutationMs = Ms(mutation), ReadMs = Ms(mesh.Work.OccupancyTicks), SurfaceMs = Ms(mesh.Work.SurfaceTicks),
            BuildMs = Ms(mesh.BuildTicks), mesh.Regions, mesh.Faces, VerifiedFaces = proof.Faces, Proof = proof.Proof
        };
    }

    private static object Regions(Settings settings, string job, string profile)
    {
        var lattice = new DomainLattice(5, 5, 5, 5);
        var world = new World(profile, lattice);
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < 192; i++)
        {
            var p = Add(new((i / 64) * 32 - 32, 0, 0), WsvtAddress.Local((i & 63) * 7, i & 63));
            world.Cell(p, true);
            if (p.Y < 31) world.Cell(new(p.X, p.Y + 1, p.Z), true);
        }
        if (job == "Q2") world.Tile(new(-4, 0, 0), 2, OccupancyAuthority.Unavailable);
        world.Publish();
        double construction = Ms(Stopwatch.GetTimestamp() - start);
        CellAddress[] addresses = job == "Q1" ?
            [lattice.ResolveFinest(new(-32, 0, 0), 0), lattice.ResolveFinest(new(0, 0, 0), 1), lattice.ResolveFinest(new(32, 16, 16), 1)] :
            [lattice.ResolveFinest(new(-16, 0, 0), 1), lattice.ResolveFinest(default, 1), lattice.ResolveFinest(new(32, 0, 0), 0)];
        var output = new GridPoint[4096];
        _ = Pass(false);
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        var times = new long[5];
        for (int i = 0; i < times.Length; i++)
        {
            start = Stopwatch.GetTimestamp();
            _ = Pass(false);
            times[i] = Stopwatch.GetTimestamp() - start;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return new { ConstructionMs = construction, Batch = Distribution(times), Allocated = allocated,
            Queries = settings.PublicationIterations * addresses.Length * 4, Proof = Pass(true) };

        ulong Pass(bool verify)
        {
            ulong checksum = 0;
            for (int i = 0; i < settings.PublicationIterations; i++)
            foreach (var address in addresses)
            {
                var classification = world.View.Classify(address);
                var count = world.View.CountOccupied(address);
                var presence = world.View.HasOccupied(address);
                var copy = world.View.CopyOccupied(address, job == "Q2" && (i & 1) == 0 ? output.AsSpan(0, i & 7) : output);
                if (verify)
                {
                    var unique = new HashSet<GridPoint>();
                    foreach (var p in output.AsSpan(0, copy.Written))
                        if (!unique.Add(p) || world.View.GetCell(p) != PointOccupancy.Occupied)
                            throw new InvalidOperationException("Invalid occupied prefix.");
                    if (copy.IsExact && (UInt128)copy.Written != count.KnownOccupied) throw new InvalidOperationException("Complete enumeration count differs.");
                }
                checksum = Fold(checksum, (ulong)classification.Occupancy + ((ulong)classification.Stop << 4));
                checksum = Fold(checksum, (ulong)count.KnownOccupied + (count.SawUnavailable ? 1UL << 40 : 0));
                checksum = Fold(checksum, (presence.Found ? 1UL : 0) + ((ulong)copy.Written << 1) + ((ulong)copy.Stop << 32));
                if (verify && copy.Stop == OccupancyRegionStop.Complete)
                {
                    ulong unordered = 0;
                    foreach (var p in output.AsSpan(0, copy.Written)) unordered = unchecked(unordered + PointHash(0, p));
                    checksum = Fold(checksum, unordered);
                }
            }
            return checksum;
        }
    }

    private static object SolidMesh(string profile)
    {
        var world = new World(profile);
        long start = Stopwatch.GetTimestamp();
        world.Tile(default, 5, OccupancyAuthority.Occupied);
        world.Publish();
        double build = Ms(Stopwatch.GetTimestamp() - start);
        GridBounds solid = new(default, new(32, 32, 32));
        var keys = RegionKeys(solid, 8).ToArray();
        var surface = new MeshPass();
        foreach (var key in keys) surface.Region(world.View, solid, key, true);
        if (surface.Faces != 6 * 32 * 32) throw new InvalidOperationException("Wrong solid surface area.");
        ulong proof = surface.Proof;
        var samples = new long[8];
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < samples.Length; i++)
        {
            start = Stopwatch.GetTimestamp();
            foreach (var key in keys) surface.Region(world.View, solid, key);
            samples[i] = Stopwatch.GetTimestamp() - start;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return new { ConstructionMs = build, Complete = Distribution(samples), Allocated = allocated, Faces = 6 * 32 * 32, Proof = proof };
    }

    private static SandboxEditResult ReplayEdit(SandboxWorld world, int cycle)
    {
        int step = cycle % 60, n = step % 15;
        if (step is >= 30 and < 45) return world.Door(world.View.GetCell(new(-14, 1, -1)) != PointOccupancy.Occupied);
        var cell = step is >= 15 and < 30 ? ((n & 2) == 0 ? SandboxWorld.RenderSeamEdit : SandboxWorld.SeamEdit) : SandboxWorld.LocalEdit;
        return world.Edit([new(cell, world.View.GetCell(cell) == PointOccupancy.Empty)]);
    }

    private static SandboxEditResult BatchEdit(SandboxWorld world, int cycle)
    {
        Span<SandboxBlockEdit> edits = stackalloc SandboxBlockEdit[8];
        for (int i = 0; i < edits.Length; i++)
        {
            var cell = (cycle & 1) == 0 ? new GridPoint(2 + (i & 3), 2, 9 + (i >> 2)) :
                new GridPoint(-30 + i * 8, 12, 14);
            edits[i] = new(cell, world.View.GetCell(cell) == PointOccupancy.Empty);
        }
        return world.Edit(edits);
    }

    private static IEnumerable<GridPoint> RegionKeys(GridBounds bounds, int edge)
    {
        for (long z = bounds.Min.Z; z < bounds.Max.Z; z += edge)
        for (long y = bounds.Min.Y; y < bounds.Max.Y; y += edge)
        for (long x = bounds.Min.X; x < bounds.Max.X; x += edge) yield return new(x, y, z);
    }

    private static ulong PointHash(ulong hash, GridPoint p) =>
        Fold(Fold(Fold(hash, unchecked((ulong)p.X)), unchecked((ulong)p.Y)), unchecked((ulong)p.Z));

    private static ulong VectorHash(ulong hash, Vector3 p) =>
        Fold(Fold(Fold(hash, BitConverter.SingleToUInt32Bits(p.X)), BitConverter.SingleToUInt32Bits(p.Y)), BitConverter.SingleToUInt32Bits(p.Z));
}
