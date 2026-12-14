using SpatialLab;
using SpatialLab.Reference;
using static SandboxWorld;
using static SandboxExpanded;

internal static class ExpandedTests
{
    private static readonly string[] Profiles = ["compact", "mutable", "published", "w1-t0", "w1-t2", "w2-t0", "w2-t2"];

    public static void Local()
    {
        var random = new Random(SeedId);
        var truth = new HashSet<GridPoint>();
        var dense = new DenseVoxelGrid(48, 32, 32);
        GridPoint min = new(-24, -16, -16);
        for (int i = 0; i < 3200; i++)
        {
            int x = random.Next(48), y = random.Next(32), z = random.Next(32);
            dense[x, y, z] = true;
            truth.Add(Add(min, new(x, y, z)));
        }
        var worlds = Profiles.Select(p => new SandboxWorld(1, p, truth.ToArray())).ToArray();
        foreach (var w in worlds)
        {
            var surface = new SandboxSurface();
            SandboxSurfaceWork work = default;
            var actual = new HashSet<(GridPoint, int)>();
            var buffer = new GridPoint[512];
            for (int x = -24; x < 24; x += 8)
                for (int y = -16; y < 16; y += 8)
                    for (int z = -16; z < 16; z += 8)
                    {
                        GridPoint key = new(x, y, z);
                        var address = w.Lattice.ResolveFinest(key, 1);
                        var expected = new HashSet<GridPoint>();
                        for (int i = 0; i < 512; i++)
                        {
                            GridPoint p = new(x + (i & 7), y + ((i >> 3) & 7), z + (i >> 6));
                            if (truth.Contains(p)) expected.Add(p);
                            Check.Equal(truth.Contains(p) ? PointOccupancy.Occupied : PointOccupancy.Empty, w.Read.GetCell(p));
                        }
                        Check.Equal(new RegionResult(RegionOccupancy.Mixed, QueryStop.Complete), w.Read.Classify(address));
                        Check.Equal(new OccupiedCells(expected.Count, OccupancyRegionStop.Complete, false), w.Read.CopyOccupied(address, buffer));
                        Check.Equal(true, expected.SetEquals(buffer.Take(expected.Count)));
                        surface.Extract(w.Read, w.Bounds, key, ref work);
                        foreach (var f in surface.Faces) Check.Equal(true, actual.Add((Add(key, new(f.X, f.Y, f.Z)), f.Side)));
                    }
            foreach (var p in truth)
                for (int i = 0; i < 6; i++)
                    if (!truth.Contains(Add(p, Faces[i]))) Check.Equal(true, actual.Remove((p, i)));
            Check.Equal(0, actual.Count);
        }
        for (int i = 0; i < 600; i++)
        {
            DomainPoint d = i % 3 == 0 ? new(-1, 0, 0) : i % 3 == 1 ? new(1, 1, 1) : new(-2, 1, 3);
            VoxelRay ray = new(new(random.Next(-30, 31), random.Next(-18, 19), random.Next(-18, 19)), d, i % 5 == 0 ? 1 : 75);
            bool hit = dense.TryFirstHitWorld(ray, min, out var cell, out var span);
            foreach (var w in worlds)
                Check.Equal(hit ? new BrickRayResult(RayProof.Hit, QueryStop.Complete, new(cell, span)) : default, w.Read.Cast(ray).Backing);
        }
    }

    public static void Distant()
    {
        var seed = Generate(true, 64);
        foreach (var profile in Profiles)
        {
            var w = new SandboxWorld(1000, profile, seed);
            foreach (var p in seed) Check.Equal(PointOccupancy.Occupied, w.Read.GetCell(p));
            foreach (var lane in Lanes())
            {
                var result = w.Read.Cast(lane.Ray);
                Check.Equal(lane.Expected, result.Candidate?.Cell);
                Check.Equal(QueryStop.Complete, result.Stop);
                if (result.Candidate is { } hit)
                {
                    double t = lane.Name == "early" ? 0 : lane.Name == "boundary" ? lane.Distance : lane.Distance - .5;
                    Check.Equal(new RayInterval(t, t + (lane.Name == "early" ? .5 : 1)), hit.Interval);
                }
            }
            var demand = new SandboxDemand();
            var surface = new SandboxSurface();
            SandboxSurfaceWork work = default;
            GridPoint edge = new(-Far, 16, 16);
            var saved = w.Read;
            demand.Reconcile(SandboxDemand.Around(default, w.Bounds), w.Dirty);
            Check.Equal(4, w.Edit([new(edge, true)]).DirtyRegions);
            demand.Reconcile(demand.Window, w.Dirty);
            Check.Equal(0, demand.Prepare.Count);
            w.ClearDirty();
            demand.Reconcile(SandboxDemand.Around(new(-Far, 16, 16), w.Bounds), w.Dirty);
            Check.Equal(2025, demand.Entered);
            surface.Extract(w.Read, w.Bounds, edge, ref work);
            Check.Equal(6, surface.Faces.Count);
            var held = w.Read;
            Check.Equal(1, w.Edit([new(edge, false)]).Changed);
            Check.Equal(PointOccupancy.Empty, w.Acquire().GetCell(edge));
            if (profile != "mutable")
            {
                Check.Equal(PointOccupancy.Empty, saved.GetCell(edge));
                Check.Equal(PointOccupancy.Occupied, held.GetCell(edge));
            }
            if (w.Read.Chunks is { } directory) Check.Equal(null, directory.Find(SandboxChunks.Key(edge)));
            Check.Equal(1, w.Edit([new(edge, true)]).Changed);
            var pick = w.Pick(new(new(-Far + .5, 18, 16.5), new(0, -1, 0), 4));
            Check.Equal(edge, pick.Hit);
            Check.Equal(new GridPoint(-Far, 17, 16), pick.Placement);
        }
    }

    public static void Publication() => CheckPublication(false);

    internal static void CheckPublication(bool legacy)
    {
        var chunks = new SandboxChunks(true,legacy);
        chunks.Set(new(-1, 0, 0), PointOccupancy.Nonresident);
        chunks.Set(default, PointOccupancy.Occupied);
        var a = chunks.Publish();
        chunks.Set(default, PointOccupancy.Empty);
        Check.Equal(a, chunks.Acquire());
        chunks.Discard();
        Check.Equal(a, chunks.Publish());
        VoxelRay ray = new(new(-2, .5, .5), new(1, 0, 0), 4);
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, new(default, new(2, 3))), SandboxChunks.Cast(a, Bounds(1), ray));
        chunks.Set(new(-1, 0, 0), PointOccupancy.Empty);
        var b = chunks.Publish();
        Check.Equal(a.Find(default), b.Find(default));
        Check.Equal(RayProof.Hit, SandboxChunks.Cast(b, Bounds(1), ray).Proof);
        Check.Equal(RayProof.Unresolved, SandboxChunks.Cast(a, Bounds(1), ray).Proof);
    }

    public static void Distributed()
    {
        var seed = Generate(true, 8192);
        var sites = Remote(8192);
        var truth = seed.ToHashSet();
        Check.Equal(seed.Length, truth.Count);
        Check.Equal(8192, sites.Distinct().Count());
        var regions = seed.ToLookup(RegionOf);
        var buffer = new GridPoint[512];
        foreach (var profile in Profiles)
        {
            var w = new SandboxWorld(1000, profile, seed);
            foreach (var group in regions)
            {
                var address = w.Lattice.ResolveFinest(group.Key, 1);
                var classification = group.Count() == 512 ? RegionOccupancy.Full : RegionOccupancy.Mixed;
                Check.Equal(new RegionResult(classification, QueryStop.Complete), w.Read.Classify(address));
                Check.Equal(new OccupiedCells(group.Count(), OccupancyRegionStop.Complete, false), w.Read.CopyOccupied(address, buffer));
                Check.Equal(true, group.ToHashSet().SetEquals(buffer.Take(group.Count())));
            }
            foreach (var p in sites)
            {
                int y = 10;
                while (y >= 0 && !truth.Contains(Add(p, new(0, y, 0)))) y--;
                Check.Equal(true, y >= 0);
                var ray = new VoxelRay(new(p.X + .5, 10.5, p.Z + .5), new(0, -1, 0), 12);
                var expected = new WorldVoxelHit(Add(p, new(0, y, 0)), new(9.5 - y, 10.5 - y));
                Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete, expected), w.Read.Cast(ray).Backing);
            }
        }
    }
}
