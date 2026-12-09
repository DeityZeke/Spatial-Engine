using SpatialLab;
using SpatialLab.Reference;

internal static class BrickGridTests
{
    private const int Seed = 0x0B21C026;

    public static void Publication()
    {
        var grid = NewGrid();
        var negative = new GridPoint(-1, -5, -4);
        var original = grid.Published;
        grid.SetCell(negative, true);
        grid.SetCell(negative, true);
        Check.Equal(PointOccupancy.Empty, grid.Published.GetCell(negative));
        var added = grid.Publish();
        Check.Equal(PointOccupancy.Occupied, added.GetCell(negative));
        Check.Equal(PointOccupancy.Empty, original.GetCell(negative));
        Check.Equal(new GridPoint(-1, -2, -1), BrickCoordinates.OfCell(negative));
        Check.Equal(1, added.Memory.DirectoryEntries);
        Check.Equal(8L, added.Memory.OccupancyPayloadBytes);
        Check.Equal(1L, added.Memory.OccupiedVoxels);
        Check.Equal(true, ReferenceEquals(added, grid.Publish()));
        grid.SetNonresident(new GridPoint(0, 0, 0));
        grid.SetCell(negative, false);
        Check.Throws<InvalidOperationException>(() => grid.SetCell(default, true));
        var retired = grid.Publish();
        Check.Equal(1, retired.Memory.DirectoryEntries);
        Check.Equal(0, retired.Memory.ResidentBricks);
        Check.Equal(1, retired.Memory.NonresidentBricks);
        Check.Equal(PointOccupancy.Nonresident, retired.GetCell(default));
        Check.Equal(PointOccupancy.Occupied, added.GetCell(negative));
        Check.Equal(PointOccupancy.Empty, retired.GetCell(negative));
        grid.SetBrick(default, new SpatialBlock64(ulong.MaxValue));
        var loaded = grid.Publish();
        Check.Equal(64L, loaded.Memory.OccupiedVoxels);
        Check.Equal(PointOccupancy.Nonresident, retired.GetCell(default));
        grid.SetBrick(default, default);
        Check.Equal(0, grid.Publish().Memory.DirectoryCapacity);
        Check.Throws<ArgumentOutOfRangeException>(() => grid.SetCell(new GridPoint(long.MaxValue, 0, 0), true));
        Check.Throws<ArgumentOutOfRangeException>(() => grid.SetBrick(new GridPoint(long.MinValue, 0, 0), default));
        Check.Throws<ArgumentOutOfRangeException>(() => new SparseBrickGrid(new DomainLattice(1, 1, 1, 1)));

        Parallel.For(0, 1000, iteration =>
        {
            Check.Equal(PointOccupancy.Occupied, added.GetCell(negative));
            Check.Equal(PointOccupancy.Nonresident, retired.GetCell(default));
            Check.Equal(PointOccupancy.Occupied, loaded.GetCell(default));
        });
    }

    public static void DoorTrace()
    {
        var grid = DoorCorridorFixture.Create(closed: true);
        var doorRay = DoorCorridorFixture.ObstructionRay;
        var region = grid.Published.Lattice.ResolveFinest(new GridPoint(0, 1, 1), 11);
        var sequence = new[] { true, false, true, false, true };
        var steps = new BrickStep[16];
        var visits = new VoxelVisit[32];
        bool wasClosed = true;
        foreach (bool closed in sequence)
        {
            var before = grid.Published;
            DoorCorridorFixture.SetDoor(grid, closed);
            Check.Equal(wasClosed ? RayProof.Hit : RayProof.Miss, BrickRayTraversal.Query(grid.Published, doorRay, RayQuery.Any).Proof);
            var snapshot = grid.Publish();
            var trace = new BrickRayTrace(steps, visits);
            var result = BrickRayTraversal.Query(snapshot, doorRay, RayQuery.Closest, ref trace);
            var oracle = MakeDoorReference(closed);
            CheckParity(snapshot, oracle, DoorCorridorFixture.DenseMin, doorRay);
            Check.Equal(closed ? RayProof.Hit : RayProof.Miss, result.Proof);
            Check.Equal(closed ? RegionOccupancy.Mixed : RegionOccupancy.Empty, snapshot.Classify(region).Occupancy);
            Check.Equal(wasClosed ? RegionOccupancy.Mixed : RegionOccupancy.Empty, before.Classify(region).Occupancy);
            Check.Equal(closed ? 4 : 6, trace.Counters.DirectoryProbes);
            Check.Equal(closed ? 3 : 5, trace.Counters.EmptyBricks);
            Check.Equal(1, trace.Counters.ResidentBricks);
            Check.Equal(1, trace.Counters.OccupancyLoads);
            Check.Equal(closed ? 1 : 4, trace.Counters.LocalSteps);
            Check.Equal(false, trace.Truncated);
            if (closed)
            {
                Check.Equal(new WorldVoxelHit(new GridPoint(0, 1, 1), new RayInterval(14, 15)), result.Candidate!.Value);
                Check.Equal(new RegionResult(RegionOccupancy.Unresolved, QueryStop.InspectionDepth), snapshot.Classify(region, 11));
                Check.Equal(QueryStop.WorkBudget, BrickRayTraversal.Query(snapshot, doorRay, RayQuery.Closest, maxProbes: 3).Stop);
            }

            wasClosed = closed;
        }
    }

    public static void ProofsAndLimits()
    {
        var grid = NewGrid();
        grid.SetNonresident(new GridPoint(-1, 0, 0));
        grid.SetCell(new GridPoint(4, 0, 0), true);
        var world = grid.Publish();
        var ray = Ray(new(-7, 0.5, 0.5), new(1, 0, 0), 16);
        Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete), BrickRayTraversal.Query(world, ray, RayQuery.Any));
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, new WorldVoxelHit(new(4, 0, 0), new(11, 12))),
            BrickRayTraversal.Query(world, ray, RayQuery.Closest));
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget, EarlierGap: QueryStop.Nonresident), BrickRayTraversal.Query(world, ray, RayQuery.Closest, maxProbes: 2));
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.WorkBudget), BrickRayTraversal.Query(world, ray, RayQuery.Closest, maxProbes: 0));
        var aside = Ray(new(-7, 8, 0.5), new(1, 0, 0), 16);
        Check.Equal(new BrickRayResult(RayProof.Miss, QueryStop.Complete), BrickRayTraversal.Query(world, aside, RayQuery.Closest, 0, 0));

        var unavailable = world.Lattice.ResolveFinest(new(-1, 0, 0), 11);
        Check.Equal(new RegionResult(RegionOccupancy.Unresolved, QueryStop.Nonresident), world.Classify(unavailable));
        Check.Equal(new RegionResult(RegionOccupancy.Unresolved, QueryStop.WorkBudget), world.Classify(unavailable, maxEntries: 0));
        var onlyKnown = Ray(new(0, 0.5, 0.5), new(1, 0, 0), 8);
        var trace = new BrickRayTrace(new BrickStep[2], new VoxelVisit[4]);
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.InspectionDepth),
            BrickRayTraversal.Query(world, onlyKnown, RayQuery.Closest, ref trace, maxInspectionDepth: 11));
        Check.Equal(new BrickRayCounters(2, 1, 1, 0, 0, 0), trace.Counters);
        Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.InspectionDepth),
            BrickRayTraversal.Query(world, onlyKnown, RayQuery.Closest, maxInspectionDepth: 9));
        var shortTrace = new BrickRayTrace(new BrickStep[1], []);
        var traced = BrickRayTraversal.Query(world, onlyKnown, RayQuery.Closest, ref shortTrace);
        Check.Equal(BrickRayTraversal.Query(world, onlyKnown, RayQuery.Closest), traced);
        Check.Equal(true, shortTrace.Truncated);
        Check.Equal(2, shortTrace.Counters.DirectoryProbes);
        Check.Equal(1, shortTrace.Counters.LocalSteps);
        Check.Equal(1, shortTrace.BrickCount);

        grid.SetBrick(default, new SpatialBlock64(ulong.MaxValue));
        var loaded = grid.Publish();
        var odd = loaded.Lattice.ResolveFinest(default, 11);
        Check.Equal(new RegionResult(RegionOccupancy.Full, QueryStop.Complete), loaded.Classify(odd));
        var root = loaded.Lattice.ResolveFinest(default, 0);
        Check.Equal(new RegionResult(RegionOccupancy.Mixed, QueryStop.Complete), loaded.Classify(root));
        Check.Throws<ArgumentOutOfRangeException>(() => BrickRayTraversal.Query(world, default, RayQuery.Any));
        Check.Throws<ArgumentOutOfRangeException>(() => BrickRayTraversal.Query(world, ray, RayQuery.Any, maxProbes: -1));
    }

    public static void WorldSeams()
    {
        var grid = NewGrid();
        grid.SetCell(new(-5, -5, -5), true);
        grid.SetCell(new(-4, -4, -5), true); // grazed at the three-axis tie
        grid.SetCell(new(4, 4, 4), true);
        var world = grid.Publish();
        CheckHit(world, Ray(new(-9, -9, -9), new(1, 1, 1), 30), new(-5, -5, -5), 4, 5);
        CheckHit(world, Ray(new(0, 0, 0), new(1, 1, 1), 8), new(4, 4, 4), 4, 5);
        CheckHit(world, Ray(new(5, 5, 5), new(-1, -1, -1), 8), new(4, 4, 4), 0, 1);
        CheckHit(world, Ray(new(4.25, 4.25, 4.25), new(1, 1, 1), 8), new(4, 4, 4), 0, 0.75);
        Check.Equal(RayProof.Miss, BrickRayTraversal.Query(world, Ray(default, new(1, 1, 1), 4), RayQuery.Closest).Proof);
        Check.Equal(RayProof.Miss, BrickRayTraversal.Query(world, Ray(new(0, 4.5, 5), new(1, 0, 0), 30), RayQuery.Any).Proof);

        var seam = NewGrid();
        seam.SetCell(new(-4097, 0, 0), true);
        seam.SetCell(new(-4096, 0, 0), true);
        seam.SetCell(new(-1, 0, 0), true);
        seam.SetCell(new(0, 0, 0), true);
        world = seam.Publish();
        CheckHit(world, Ray(new(-4099, 0.5, 0.5), new(2, 0, 0), 4000), new(-4097, 0, 0), 1, 1.5);
        CheckHit(world, Ray(new(-4096, 0.5, 0.5), new(-1, 0, 0), 3), new(-4097, 0, 0), 0, 1);
        CheckHit(world, Ray(new(-4096, 0.5, 0.5), new(1, 0, 0), 3), new(-4096, 0, 0), 0, 1);
        CheckHit(world, Ray(new(2, 0.5, 0.5), new(-1, 0, 0), 20), new(0, 0, 0), 1, 2);

        var far = NewGrid();
        long max = DomainLattice.MaxFinestCoordinateExclusive;
        far.SetCell(new(max - 2, 0, 0), true);
        far.SetCell(new(-max + 2, 8, 0), true);
        var published = far.Publish();
        CheckHit(published, Ray(new(max - 8, 0.5, 0.5), new(1, 0, 0), 20), new(max - 2, 0, 0), 6, 7);
        CheckHit(published, Ray(new(-max + 8, 8.5, 0.5), new(-1, 0, 0), 20), new(-max + 2, 8, 0), 5, 6);
        var dense = new DenseVoxelGrid(4, 1, 1);
        dense[2, 0, 0] = true;
        var single = NewGrid();
        single.SetCell(new(max - 2, 0, 0), true);
        var longRay = Ray(new(-max, 0.5, 0.5), new(1, 0, 0), double.MaxValue);
        CheckParity(single.Publish(), dense, new(max - 4, 0, 0), longRay, maxProbes: 1);
        Check.Throws<ArgumentOutOfRangeException>(() => dense.TryFirstHitWorld(longRay, new GridPoint(long.MaxValue, 0, 0), out _, out _));
    }

    public static void Randomized()
    {
        var random = new Random(Seed);
        for (int sample = 0; sample < 80; sample++)
        {
            var grid = NewGrid();
            var dense = new DenseVoxelGrid(16, 8, 16);
            var min = new GridPoint(sample % 2 == 0 ? -4104 : -8, -4, -8);
            double density = (sample % 4) switch { 0 => 0.004, 1 => 0.04, 2 => 0.45, _ => 1 };
            for (int z = 0; z < dense.Depth; z++)
            for (int y = 0; y < dense.Height; y++)
            for (int x = 0; x < dense.Width; x++)
            {
                dense[x, y, z] = random.NextDouble() < density;
                if (dense[x, y, z])
                    grid.SetCell(new GridPoint(min.X + x, min.Y + y, min.Z + z), true);
            }

            var snapshot = grid.Publish();
            for (int i = 0; i < 160; i++)
            {
                var origin = new DomainPoint(min.X + Coordinate(), min.Y + Coordinate() * 0.5, min.Z + Coordinate());
                var direction = new DomainPoint(Direction(), Direction(), Direction());
                if (direction == default)
                    direction = new DomainPoint(1, 0, 0);
                try
                {
                    CheckParity(snapshot, dense, min, Ray(origin, direction, random.Next(0, 30)));
                }
                catch (Exception error)
                {
                    throw new InvalidOperationException($"Seed 0x{Seed:X8}, scene {sample}, ray {i}.", error);
                }
            }
        }

        double Coordinate() => random.Next(4) == 0 ? random.Next(-4, 20) : random.NextDouble() * 24 - 4;
        double Direction() => random.Next(3) == 0 ? 0 : random.NextDouble() * 6 - 3;
    }

    private static DenseVoxelGrid MakeDoorReference(bool closed)
    {
        var size = DoorCorridorFixture.DenseSize;
        var min = DoorCorridorFixture.DenseMin;
        var dense = new DenseVoxelGrid((int)size.X, (int)size.Y, (int)size.Z);
        for (int z = 0; z < dense.Depth; z++)
        for (int y = 0; y < dense.Height; y++)
        for (int x = 0; x < dense.Width; x++)
            dense[x, y, z] = DoorCorridorFixture.Contains(new GridPoint(min.X + x, min.Y + y, min.Z + z), closed);
        return dense;
    }

    private static void CheckParity(BrickGridSnapshot snapshot, DenseVoxelGrid dense, GridPoint min, VoxelRay ray,
        int maxProbes = int.MaxValue)
    {
        bool expected = dense.TryFirstHitWorld(ray, min, out var cell, out var interval);
        var closest = BrickRayTraversal.Query(snapshot, ray, RayQuery.Closest, maxProbes: maxProbes);
        var any = BrickRayTraversal.Query(snapshot, ray, RayQuery.Any, maxProbes: maxProbes);
        var proof = expected ? RayProof.Hit : RayProof.Miss;
        if (closest.Proof != proof || any.Proof != proof || (expected && closest.Candidate != new WorldVoxelHit(cell, interval)))
            throw new InvalidOperationException($"Ray {ray}; oracle {proof} {cell} {interval}; any {any}; closest {closest}.");
    }

    private static void CheckHit(BrickGridSnapshot snapshot, VoxelRay ray, GridPoint cell, double enter, double exit)
    {
        Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(cell, new RayInterval(enter, exit))),
            BrickRayTraversal.Query(snapshot, ray, RayQuery.Closest));
        Check.Equal(RayProof.Hit, BrickRayTraversal.Query(snapshot, ray, RayQuery.Any).Proof);
    }

    private static SparseBrickGrid NewGrid() => new(KickoffFixture.CreateLattice());

    private static VoxelRay Ray(DomainPoint origin, DomainPoint direction, double max) => new(origin, direction, max);
}
