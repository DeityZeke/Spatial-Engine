using System.Text.Json;
using SpatialLab;

internal static class SandboxDemandTests
{
    private static readonly DomainLattice Lattice = new(4, 4, 4, 4);

    public static void Movement()
    {
        var world = new SandboxWorld(new(64, 32, 64));
        var demand = new SandboxDemand();
        var surface = new SandboxSurface();
        var meshes = new Dictionary<GridPoint, SandboxFace[]>();
        var expected = world.Regions().ToDictionary(k => k, k => Oracle(world.View, world.Bounds, k));
        var previous = new HashSet<GridPoint>();
        DomainPoint home = new(24, 20, 29);
        Visit(home);
        Visit(home);
        Visit(new(31.999, 20, 29));
        Visit(new(32, 20, 29));
        Visit(new(40, 20, 40));
        Visit(new(-32.001, -8, -32.001));
        Visit(new(-32, -8, -32));
        Visit(new(-.001, 0, 0));
        Visit(new(0, 0, 0));
        Visit(new(30000, 200, 30000));
        Check.Equal(0, meshes.Count);
        Visit(home);
        for (int i = 0; i < 10; i++)
        {
            Visit(new(40, 40, -40));
            Visit(home);
        }

        void Visit(DomainPoint camera)
        {
            var required = expected.Keys.Where(k =>
                Math.Abs(k.X / 8 - Math.Floor(camera.X / 8)) <= 7 &&
                Math.Abs(k.Y / 8 - Math.Floor(camera.Y / 8)) <= 4 &&
                Math.Abs(k.Z / 8 - Math.Floor(camera.Z / 8)) <= 7).ToHashSet();
            demand.Reconcile(SandboxDemand.Around(camera, world.Bounds), world.Dirty);
            Check.Equal(required.Count, demand.Count);
            Check.Equal(required.Except(previous).Count(), demand.Prepare.Count);
            Check.Equal(previous.Except(required).Count(), demand.Leave.Count);
            Check.Equal(true, required.Except(previous).ToHashSet().SetEquals(demand.Prepare));
            Check.Equal(true, previous.Except(required).ToHashSet().SetEquals(demand.Leave));
            foreach (var key in demand.Leave) meshes.Remove(key);
            SandboxSurfaceWork work = default;
            foreach (var key in demand.Prepare)
            {
                surface.Extract(world.View, world.Bounds, key, ref work);
                if (surface.Faces.Count != 0) meshes.Add(key, surface.Faces.ToArray());
            }
            Check.Equal(true, required.Where(key => expected[key].Count > 0).ToHashSet().SetEquals(meshes.Keys));
            foreach (var (key, faces) in meshes) Match(expected[key], faces);
            previous = required;
        }
    }

    public static void Edits()
    {
        var world = new SandboxWorld(new(64, 32, 64));
        var demand = new SandboxDemand();
        var surface = new SandboxSurface();
        var meshes = new Dictionary<GridPoint, SandboxFace[]>();
        DomainPoint home = new(0, 0, 0), away = new(1000, 0, 0), clipped = new(40, 0, 0);
        Refresh(home);
        var cell = new GridPoint(-17, 17, 3);
        var retained = world.View;
        Edit(cell, true, home, 2);
        Edit(cell, false, home, 2);
        Check.Equal(false, meshes.ContainsKey(new(-24, 16, 0)));
        Edit(cell, true, home, 2);
        Refresh(away);
        Edit(cell, false, away, 0);
        Edit(cell, true, away, 0);
        Check.Equal(PointOccupancy.Empty, retained.GetCell(cell));
        Check.Equal(PointOccupancy.Occupied, world.View.GetCell(cell));
        Refresh(home);
        Edit(cell, false, home, 2);
        Edit(new(0, 16, 3), true, home, 3);
        Edit(new(0, 16, 0), true, home, 4);
        Edit(new(-16, 17, 3), true, home, 2);
        Refresh(clipped);
        // x=-17 just outside the clipped box occludes the -X face at x=-16.
        Edit(cell, true, clipped, 1);
        Edit(cell, false, clipped, 1);
        Edit(new(-22, 18, 3), true, clipped, 0);
        world.Edit([new(cell, true)]);
        Refresh(home);
        world.Edit([new(cell, false)]);
        Refresh(clipped);
        Refresh(home);

        void Edit(GridPoint point, bool occupied, DomainPoint camera, int count)
        {
            Check.Equal(1, world.Edit([new(point, occupied)]).Changed);
            Refresh(camera);
            Check.Equal(count, demand.Prepare.Count);
        }

        void Refresh(DomainPoint camera)
        {
            demand.Reconcile(SandboxDemand.Around(camera, world.Bounds), world.Dirty);
            foreach (var key in demand.Leave) meshes.Remove(key);
            SandboxSurfaceWork work = default;
            foreach (var key in demand.Prepare)
            {
                surface.Extract(world.View, world.Bounds, key, ref work);
                if (surface.Faces.Count == 0) meshes.Remove(key);
                else meshes[key] = surface.Faces.ToArray();
            }
            world.ClearDirty();
            Check.Equal(demand.Prepare.Count, demand.Prepare.Distinct().Count());
            foreach (var key in world.Regions())
            {
                if (camera == away || (camera == clipped && key.X < -16))
                    Check.Equal(false, meshes.ContainsKey(key));
                else Match(Oracle(world.View, world.Bounds, key), meshes.GetValueOrDefault(key) ?? []);
            }
        }
    }

    public static void Coverage()
    {
        var world = new OccupancyWorld(Lattice);
        var bounds = new SandboxSize(64, 32, 64).Bounds;
        var surface = new SandboxSurface();
        foreach (var offset in SandboxWorld.Faces.Append(default))
        for (int x = 0; x < 8; x += 4)
        for (int y = 0; y < 8; y += 4)
        for (int z = 0; z < 8; z += 4)
            world.StageRegion(Lattice.ResolveFinest(new(offset.X * 8 + x, offset.Y * 8 + y, offset.Z * 8 + z), 2),
                OccupancyAuthority.Occupied);
        var enclosed = world.Publish();
        SandboxSurfaceWork work = default;
        surface.Extract(enclosed, bounds, default, ref work);
        Check.Equal(0, surface.Faces.Count);
        world.StageRegion(Lattice.ResolveFinest(new(8, 0, 0), 2), OccupancyAuthority.Unavailable);
        world.StageRegion(Lattice.ResolveFinest(new(0, 0, 0), 2), OccupancyAuthority.Unavailable);
        world.StageCell(new(8, 4, 0), false);
        var gap = world.Publish();
        surface.Extract(gap, bounds, default, ref work);
        Check.Equal(true, work.UnavailableReads > 0);
        Match(Oracle(gap, bounds, default), surface.Faces);
        Check.Equal(1, surface.Faces.Count);
        Check.Equal(PointOccupancy.Occupied, enclosed.GetCell(default));
    }

    public static void Scaling()
    {
        var rows = new List<object>();
        var original = Run("extent", 1, 0, 0);
        var expanded = Run("extent", 16, 0, 0);
        var large = Run("extent", 1000, 0, 0);
        Check.Equal(original.Faces, large.Faces);
        Check.Equal(expanded, large);
        Check.Equal(large, Run("residency", 1000, 16, 0));
        Check.Equal(large, Run("residency", 1000, 256, 0));
        Check.Equal(Run("teleport", 1000, 0, 160), Run("teleport", 1000, 0, 24000));

        var demand = new SandboxDemand();
        var bounds = new SandboxSize(64000, 32000, 64000).Bounds;
        for (int i = 0; i < 256; i++)
        {
            demand.Reconcile(SandboxDemand.Around(new(-24000 + i * 160, 80, 0), bounds), Array.Empty<GridPoint>());
            Check.Equal(2025, demand.Count);
            Check.Equal(2025, demand.Entered);
            Check.Equal(i == 0 ? 0 : 2025, demand.Leave.Count);
        }
        var path = Environment.GetEnvironmentVariable("SPATIALLAB_SANDBOX_STRUCTURE");
        if (!string.IsNullOrEmpty(path))
            File.WriteAllText(path, JsonSerializer.Serialize(new { Rows = rows, DistinctVisits = 256,
                demand.Count, EnterCapacity = demand.Prepare.Capacity, LeaveCapacity = demand.Leave.Capacity },
                new JsonSerializerOptions { WriteIndented = true }));

        (int Demand, int Queries, int Copies, int Points, int Faces) Run(string axis, int scale, int remote, int destination)
        {
            var size = new SandboxSize(64 * scale, 32 * scale, 64 * scale);
            var world = new OccupancyWorld(Lattice);
            Seed(0);
            if (destination != 0)
            {
                Seed(160);
                Seed(24000);
            }
            for (int i = 0; i < remote; i++) world.StageCell(new(1024 + 16 * i, 0, 512), true);
            var view = world.Publish();
            var demand = new SandboxDemand();
            var surface = new SandboxSurface();
            var prepared = new HashSet<GridPoint>();
            if (destination != 0) Discover(0);
            var work = Discover(destination);
            int count = demand.Count, entered = demand.Entered, left = demand.Leave.Count;
            Check.Equal(count, entered);
            Check.Equal(2, prepared.Count);
            Check.Equal(true, prepared.SetEquals([new(destination, 0, 0), new(destination - 8, 0, 0)]));
            Check.Equal(10, work.Faces);
            Check.Equal(destination == 0 ? 0 : 2, work.Retired);
            Check.Equal(0, Discover(destination).Queries);
            rows.Add(new { Axis = axis, Scale = scale, size.Width, size.Height, size.Depth,
                Potential = (long)size.Width * size.Height * size.Depth / 512, RemoteRegions = remote,
                DestinationX = destination, Candidates = count, Entered = entered, LeavingProbes = left,
                Classifications = work.Queries, Enumerations = work.Copies, PointReads = work.Points,
                ExtractCalls = entered, Created = prepared.Count, work.Retired, work.Faces,
                Dirty = 0, StationaryCalls = demand.Prepare.Count, Prepared = prepared.Count });
            return (count, work.Queries, work.Copies, work.Points, work.Faces);

            void Seed(int x)
            {
                world.StageCell(new(x - 1, 1, 1), true);
                world.StageCell(new(x, 1, 1), true);
            }

            (int Queries, int Copies, int Points, int Faces, int Retired) Discover(int x)
            {
                demand.Reconcile(SandboxDemand.Around(new(x, 0, 0), size.Bounds), Array.Empty<GridPoint>());
                int retired = 0, faces = 0;
                foreach (var key in demand.Leave)
                    if (prepared.Remove(key)) retired++;
                SandboxSurfaceWork work = default;
                foreach (var key in demand.Prepare)
                {
                    surface.Extract(view, size.Bounds, key, ref work);
                    if (surface.Faces.Count == 0) continue;
                    prepared.Add(key);
                    faces += surface.Faces.Count;
                }
                return (work.Classifications, work.Enumerations, work.PointQueries, faces, retired);
            }
        }
    }

    private static HashSet<SandboxFace> Oracle(OccupancyView view, GridBounds bounds, GridPoint key)
    {
        var faces = new HashSet<SandboxFace>();
        for (int x = 0; x < 8; x++)
        for (int y = 0; y < 8; y++)
        for (int z = 0; z < 8; z++)
        {
            var p = new GridPoint(key.X + x, key.Y + y, key.Z + z);
            if (view.GetCell(p) != PointOccupancy.Occupied) continue;
            for (int side = 0; side < 6; side++)
            {
                var q = SandboxWorld.Add(p, SandboxWorld.Faces[side]);
                if (!SandboxWorld.Inside(q, bounds) || view.GetCell(q) == PointOccupancy.Empty)
                    faces.Add(new(x, y, z, side));
            }
        }
        return faces;
    }

    private static void Match(HashSet<SandboxFace> expected, IReadOnlyList<SandboxFace> actual)
    {
        Check.Equal(expected.Count, actual.Count);
        Check.Equal(true, expected.SetEquals(actual));
    }
}
