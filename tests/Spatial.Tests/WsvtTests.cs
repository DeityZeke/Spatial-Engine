using SpatialLab;
using SpatialLab.Reference;

internal static class WsvtTests
{
    private static readonly DomainLattice Lattice = new(6, 6, 6, 6);
    private static readonly WsvtLayout[] Layouts = Enum.GetValues<WsvtLayout>();
    private static readonly WsvtTraversal[] Modes = Enum.GetValues<WsvtTraversal>();

    public static void Authority()
    {
        var seen = new bool[32768];
        foreach (var cell in Cells(0, 32))
        {
            int word = WsvtAddress.Word(cell), bit = WsvtAddress.Bit(cell), slot = (word << 6) | bit;
            Check.Equal(false, seen[slot]);
            seen[slot] = true;
            Check.Equal(cell, WsvtAddress.Local(word, bit));
            Check.Equal((int)(cell.X / 16 + cell.Y / 16 * 2 + cell.Z / 16 * 4), word >> 6);
        }
        foreach (long coordinate in new long[] { -33, -32, -17, -16, -5, -4, -1, 0, 3, 4, 15, 16, 31, 32, 33,
                     DomainLattice.MinFinestCoordinate, DomainLattice.MaxFinestCoordinateExclusive - 1 })
        foreach (var cell in new GridPoint[] { new(coordinate, 0, 0), new(0, coordinate, 0), new(0, 0, coordinate) })
        {
            var min = WsvtAddress.Bounds(WsvtAddress.Key(cell), 5).Min;
            var local = WsvtAddress.Local(WsvtAddress.Word(cell), WsvtAddress.Bit(cell));
            Check.Equal(cell, new(min.X + local.X, min.Y + local.Y, min.Z + local.Z));
            foreach (var layout in Layouts)
            {
                var world = new WsvtWorld(Lattice, layout);
                world.StageCell(cell, true);
                Check.Equal(PointOccupancy.Occupied, world.Publish().GetCell(cell));
            }
        }

        var region = Lattice.ResolveFinest(default, 1);
        foreach (var layout in Layouts)
        {
            var world = new WsvtWorld(Lattice, layout);
            var empty = world.Acquire();
            world.StageRegion(default, OccupancyAuthority.Occupied);
            var solid = new OccupancyView(world.Publish());
            Check.Equal(new OccupiedCount(32768, OccupancyRegionStop.Complete, false), solid.CountOccupied(region));
            Check.Equal(RegionOccupancy.Full, solid.Classify(region).Occupancy);
            Check.Equal(OccupancyRegionStop.OutputCapacity, solid.CopyOccupied(region, []).Stop);
            GridPoint[] one = new GridPoint[1];
            Check.Equal(new OccupiedCells(1, OccupancyRegionStop.OutputCapacity, false), solid.CopyOccupied(region, one));
            for (int bit = 0; bit < 64; bit++)
            {
                var p = WsvtAddress.Local(0, bit);
                world.StageWord(default, new(1UL << bit));
                var view = new OccupancyView(world.Publish());
                var brick = Lattice.ResolveFinest(default, 4);
                Check.Equal(new OccupiedCells(1, OccupancyRegionStop.Complete, false), view.CopyOccupied(brick, one));
                Check.Equal(p, one[0]);
                Check.Equal(UInt128.One, view.CountOccupied(brick).KnownOccupied);
            }
            world.StageWord(default, new(ulong.MaxValue));
            var fullAgain = world.Publish();
            Check.Equal(1, WsvtSnapshot.Measure(fullAgain).Regions);
            Check.Equal(0, WsvtSnapshot.Measure(fullAgain).Units);
            world.StageRegion(default, OccupancyAuthority.Unavailable);
            var gap = world.Publish();
            Check.Equal(PointOccupancy.Nonresident, gap.GetCell(default));
            Check.Throws<ArgumentException>(() => world.StageWord(default, new(1, 0)));
            Check.Throws<InvalidOperationException>(() => world.StageCell(default, false));
            Check.Throws<ArgumentOutOfRangeException>(() => world.StageCell(new(DomainLattice.MaxFinestCoordinateExclusive, 0, 0), true));
            world.StageWord(default, new(1, 1));
            var partial = new OccupancyView(world.Publish());
            Check.Equal(new RegionResult(RegionOccupancy.Unresolved, QueryStop.Nonresident), partial.Classify(region));
            Check.Equal(new OccupiedCount(1, OccupancyRegionStop.Complete, true), partial.CountOccupied(region));
            Check.Equal(true, partial.HasOccupied(region).IsExact);
            Check.Equal(OccupancyRegionStop.WorkBudget, partial.CountOccupied(region, 0).Stop);
            var narrow = Lattice.ResolveFinest(new(1, 0, 0), Lattice.MaxDepth);
            Check.Equal(new OccupiedCount(0, OccupancyRegionStop.Complete, true), partial.CountOccupied(narrow));
            world.StageRegion(default, OccupancyAuthority.Empty);
            world.Discard();
            Check.Equal(partial.Revision, world.Publish().Revision);
            world.StageRegion(default, OccupancyAuthority.Empty);
            Check.Equal(0, WsvtSnapshot.Measure(world.Publish()).Regions);
            Check.Equal(PointOccupancy.Empty, empty.GetCell(default));
            Check.Equal(PointOccupancy.Occupied, solid.GetCell(default));
            Check.Equal(PointOccupancy.Nonresident, gap.GetCell(default));
            Check.Throws<InvalidOperationException>(() => default(OccupancyView).GetCell(default));
            Check.Throws<NotSupportedException>(() => partial.Classify(region, 3));

            var random = new Random(734019);
            var truth = new HashSet<GridPoint>();
            var history = new Queue<(WsvtSnapshot View, GridPoint[] Points)>();
            for (int frame = 0; frame < 36; frame++)
            {
                for (int edit = 0; edit < 80; edit++)
                {
                    var p = new GridPoint(random.Next(-40, 40), random.Next(-40, 40), random.Next(-40, 40));
                    world.StageCell(p, true);
                    bool retain = (edit & 3) != 0;
                    world.StageCell(p, retain);
                    if (retain) truth.Add(p); else truth.Remove(p);
                }
                var view = world.Publish();
                history.Enqueue((view, truth.ToArray()));
                if (history.Count == 9)
                {
                    var old = history.Dequeue();
                    foreach (var point in old.Points) Check.Equal(PointOccupancy.Occupied, old.View.GetCell(point));
                }
                GridBounds clip = new(new(-35, -25, -33), new(28, 29, 20));
                var expected = truth.Where(p => p.X >= -35 && p.X < 28 && p.Y >= -25 && p.Y < 29 && p.Z >= -33 && p.Z < 20).ToHashSet();
                GridPoint[] output = new GridPoint[expected.Count];
                RegionCells visitor = new(output, true);
                Check.Equal(default(RegionReadResult), view.ReadRegion(clip, ref visitor, int.MaxValue));
                Check.Equal(true, expected.SetEquals(output));
            }
        }
    }

    public static void Rays()
    {
        var random = new Random(734019);
        var solids = new DenseVoxelGrid(72, 24, 24);
        var unknowns = new DenseVoxelGrid(72, 24, 24);
        GridPoint min = new(-36, -12, -12);
        var worlds = Layouts.Select(l => new WsvtWorld(Lattice, l)).ToArray();
        for (int i = 0; i < 510; i++)
        {
            int x = random.Next(72), y = random.Next(24), z = random.Next(24);
            solids[x, y, z] = true;
            foreach (var world in worlds) world.StageCell(new(x + min.X, y + min.Y, z + min.Z), true);
        }
        for (int x = -32; x < 32; x += 16)
        {
            var key = new GridPoint(x, 0, 0);
            foreach (var world in worlds) world.StageWord(key, new(1UL << 63, (1UL << 63) | 1));
            for (int bz = 0; bz < 4; bz++)
            for (int by = 0; by < 4; by++)
            for (int bx = 0; bx < 4; bx++)
            {
                solids[x + 36 + bx, 12 + by, 12 + bz] = bx == 3 && by == 3 && bz == 3;
                unknowns[x + 36 + bx, 12 + by, 12 + bz] = (bx | by | bz) != 0 && (bx & by & bz) != 3;
            }
        }
        var views = worlds.Select(w => w.Publish()).ToArray();
        for (int i = 0; i < 800; i++)
        {
            int kind = i % 8;
            var origin = new DomainPoint(random.Next(-48, 48) + (kind < 3 ? 0 : .5), random.Next(-15, 16) + .5, random.Next(-15, 16) + .5);
            var direction = kind switch
            {
                0 => new DomainPoint(1, 0, 0), 1 => new(-1, 0, 0), 2 => new(0, -1, 0), 3 => new(0, 0, 1),
                4 => new(1, 1, 1), 5 => new(-1, .0001, .005), 6 => new(1, -.6, .4), _ => new(-1, 1, -1)
            };
            CheckRay(new(origin, direction, i % 4 == 0 ? 1 : 110));
        }
        CheckRay(new(new(-33, 1.5, .5), new(1, 0, 0), 65));
        CheckRay(new(new(-31, 1.5, .5), new(1, 0, 0), 35));
        CheckRay(new(new(-32, 0, 0), new(1, 1, 1), 4));
        CheckRay(new(new(-28, 4, 4), new(-1, -1, -1), 4));

        foreach (var view in views)
        {
            var ray = new VoxelRay(new(-33, 1.5, .5), new(1, 0, 0), 65);
            foreach (var mode in Modes)
                Check.Equal(view.Cast(ray, RayQuery.Closest, WsvtTraversal.Direct, maxWork: 5), view.Cast(ray, RayQuery.Closest, mode, maxWork: 5));
            Check.Equal(QueryStop.WorkBudget, view.Cast(ray, RayQuery.Closest, maxWork: 0).Stop);
            for (int i = 0; i < 64; i++) _ = view.Cast(ray, RayQuery.Closest);
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 64; i++) { _ = view.Cast(ray, RayQuery.Closest); _ = view.GetCell(default); }
            Check.Equal(0L, GC.GetAllocatedBytesForCurrentThread() - bytes);
        }

        var anisotropic = new DomainLattice(30, 30, 28, 26);
        foreach (var layout in Layouts)
        {
            var world = new WsvtWorld(anisotropic, layout);
            var far = new GridPoint(524288, 0, 0);
            world.StageCell(default, true);
            world.StageCell(far, true);
            var view = world.Publish();
            var ray = anisotropic.ToFinestRay(new(new(1, .125, .03125), new(1, 0, 0), 524288));
            foreach (var mode in Modes) Check.Equal(new WorldVoxelHit(far, new(524287, 524288)), view.Cast(ray, RayQuery.Closest, mode).Candidate);
            var extent = anisotropic.ResolveFinest(new(524289, 0, 0), 1);
            Check.Equal(RegionOccupancy.Mixed, view.Classify(extent).Occupancy);
        }

        void CheckRay(VoxelRay ray)
        {
            bool hit = solids.TryFirstHitWorld(ray, min, out var cell, out var intersection);
            bool gap = unknowns.TryFirstHitWorld(ray, min, out _, out var unknown);
            bool earlier = gap && (!hit || unknown.Enter < intersection.Enter);
            foreach (var view in views)
            foreach (var mode in Modes)
            {
                var actual = view.Cast(ray, RayQuery.Closest, mode);
                try
                {
                    Check.Equal(earlier ? RayProof.Unresolved : hit ? RayProof.Hit : RayProof.Miss, actual.Proof);
                    Check.Equal(earlier ? QueryStop.Nonresident : QueryStop.Complete, actual.Stop);
                    Check.Equal(hit ? new WorldVoxelHit(cell, intersection) : (WorldVoxelHit?)null, actual.Candidate);
                    Check.Equal(hit ? RayProof.Hit : gap ? RayProof.Unresolved : RayProof.Miss, view.Cast(ray, RayQuery.Any, mode).Proof);
                }
                catch (InvalidOperationException error) { throw new InvalidOperationException($"seed 734019, {mode}, {ray}", error); }
            }
        }
    }

    public static void Concurrent()
    {
        foreach (var layout in Layouts)
        {
            var world = new WsvtWorld(Lattice, layout);
            var left = new GridPoint(-33, 15, 0);
            var right = new GridPoint(32, 15, 0);
            using var started = new CountdownEvent(2);
            var readers = Enumerable.Range(0, 2).Select(_ => Task.Factory.StartNew(() =>
            {
                started.Signal();
                for (int i = 0; i < 4000; i++)
                {
                    var view = world.Acquire();
                    var value = view.Revision % 2 != 0 ? PointOccupancy.Occupied : PointOccupancy.Empty;
                    Check.Equal(value, view.GetCell(left));
                    Check.Equal(value, view.GetCell(right));
                    Check.Equal(value == PointOccupancy.Occupied ? RayProof.Hit : RayProof.Miss,
                        view.Cast(new(new(-36, 15.5, .5), new(1, 0, 0), 80), RayQuery.Any).Proof);
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)).ToArray();
            started.Wait();
            for (int i = 0; i < 320; i++)
            {
                world.StageCell(left, i % 2 == 0);
                world.StageCell(right, i % 2 == 0);
                world.Publish();
            }
            Task.WaitAll(readers);
        }
    }

    public static void MeshSeams()
    {
        GridBounds bounds = new(new(-40, -40, -40), new(40, 40, 40));
        var surface = new SandboxSurface();
        foreach (var layout in Layouts)
        foreach (int seam in new[] { -32, -16, 0, 4, 8, 16, 32 })
        foreach (int axis in new[] { 0, 1, 2 })
        {
            var seed = new GridPoint(axis == 0 ? seam - 1 : 1, axis == 1 ? seam - 1 : 1, axis == 2 ? seam - 1 : 1);
            var direction = SandboxWorld.Faces[axis * 2];
            var neighbor = SandboxWorld.Add(seed, direction);
            var unavailable = BrickCoordinates.MinCell(BrickCoordinates.OfCell(neighbor));
            var world = new WsvtWorld(Lattice, layout);
            world.StageCell(seed, true);
            world.StageWord(unavailable, default);
            var gap = new OccupancyView(world.Publish());
            world.StageWord(unavailable, new(0));
            var known = new OccupancyView(world.Publish());
            var renderKey = SandboxWorld.RegionOf(seed);
            SandboxSurfaceWork work = default;
            surface.Extract(known, bounds, renderKey, ref work);
            Check.Equal(6, surface.Faces.Count);
            surface.Extract(gap, bounds, renderKey, ref work);
            Check.Equal(5, surface.Faces.Count);
            Check.Equal(false, surface.Faces.Any(f => f.Side == axis * 2));
        }
    }

    private static IEnumerable<GridPoint> Cells(int min, int max)
    {
        for (int z = min; z < max; z++)
        for (int y = min; y < max; y++)
        for (int x = min; x < max; x++) yield return new(x, y, z);
    }
}
