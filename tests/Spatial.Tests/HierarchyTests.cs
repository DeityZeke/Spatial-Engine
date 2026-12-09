using SpatialLab;
using SpatialLab.Reference;

internal static class HierarchyTests
{
    private const int Seed = 0x64082026;
    private static readonly ComparedBackend[] Backends = Enum.GetValues<ComparedBackend>();

    public static void DoorAndRetirement()
    {
        var ray = DoorCorridorFixture.ObstructionRay;
        var lattice = KickoffFixture.CreateLattice();
        var odd = lattice.ResolveFinest(new GridPoint(0, 1, 1), 11);
        var even = lattice.ResolveFinest(new GridPoint(0, 1, 1), 10);
        foreach (var backend in Backends)
        {
            var world = ComparisonWorld.Door(backend, closed: true);
            var closed = world.Published;
            Check.Equal(154L, closed.OccupiedVoxels);
            Check.Equal(14, closed.ResidentBricks);
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete,
                new WorldVoxelHit(new GridPoint(0, 1, 1), new RayInterval(14, 15))), closed.Query(ray, RayQuery.Closest));
            Check.Equal(RegionOccupancy.Mixed, closed.Classify(odd).Occupancy);
            Check.Equal(RegionOccupancy.Mixed, closed.Classify(even).Occupancy);
            for (int edit = 0; edit < 4; edit++)
            {
                bool closing = (edit & 1) != 0;
                var before = world.Published;
                DoorCorridorFixture.SetDoor(world.SetCell, closing);
                Check.Equal(closing ? RayProof.Miss : RayProof.Hit, world.Published.Query(ray, RayQuery.Any).Proof);
                var after = world.Publish();
                Check.Equal(before.Revision + 1, after.Revision);
                Check.Equal(closing ? 154L : 133L, after.OccupiedVoxels);
                Check.Equal(closing ? 14 : 13, after.ResidentBricks);
                Check.Equal(closing ? RayProof.Hit : RayProof.Miss, after.Query(ray, RayQuery.Any).Proof);
                Check.Equal(closing ? RegionOccupancy.Mixed : RegionOccupancy.Empty, after.Classify(odd).Occupancy);
                Check.Equal(closing ? RegionOccupancy.Mixed : RegionOccupancy.Empty, after.Classify(even).Occupancy);
                Check.Equal(154L, closed.OccupiedVoxels);
                if (!closing)
                {
                    var tail = ray with { Origin = new DomainPoint(12, 1.5, 1.5), MaxParameter = 2 };
                    Check.Equal(RayProof.Miss, after.Query(tail, RayQuery.Closest, 0, 0).Proof);
                    if (after.Flat is { } flat)
                    {
                        var steps = new BrickStep[16];
                        var visits = new VoxelVisit[16];
                        var trace = new BrickRayTrace(steps, visits);
                        BrickRayTraversal.Query(flat, ray, RayQuery.Closest, ref trace);
                        Check.Equal(2.0, steps[0].Interval.Enter);
                        Check.Equal(26.0, steps[trace.BrickCount - 1].Interval.Exit);
                    }
                }
            }

            var empty = new ComparisonWorld(lattice, backend);
            empty.SetCell(new(-1, 0, 0), true);
            empty.SetCell(new(-2, 0, 0), true);
            var original = empty.Publish();
            empty.SetCell(new(-1, 0, 0), false);
            var sameBranch = empty.Publish();
            Check.Equal(1, sameBranch.ResidentBricks);
            if (original.Tree is { } tree)
                Check.Equal(tree.Memory.Nodes, sameBranch.Tree!.Memory.Nodes);
            empty.SetCell(new(-2, 0, 0), false);
            var removed = empty.Publish();
            Check.Equal(0, removed.ResidentBricks);
            Check.Equal(PointOccupancy.Occupied, original.GetCell(new(-1, 0, 0)));
            Check.Equal(0, removed.Tree?.Memory.Nodes ?? 0);
            Check.Equal(RayProof.Miss, removed.Query(ray, RayQuery.Closest).Proof);
        }
    }

    public static void CapsAndUnknown()
    {
        var lattice = KickoffFixture.CreateLattice();
        var ray = new VoxelRay(new(-7, 0.5, 0.5), new(1, 0, 0), 16);
        foreach (var backend in Backends)
        {
            var world = new ComparisonWorld(lattice, backend);
            world.SetNonresident(new GridPoint(-1, 0, 0));
            world.SetCell(new GridPoint(4, 0, 0), true);
            var snap = world.Publish();
            Check.Equal(PointOccupancy.Nonresident, snap.GetCell(new(-1, 0, 0)));
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete), snap.Query(ray, RayQuery.Any));
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident,
                new WorldVoxelHit(new GridPoint(4, 0, 0), new RayInterval(11, 12))), snap.Query(ray, RayQuery.Closest));
            Check.Equal(QueryStop.WorkBudget, snap.Query(ray, RayQuery.Closest, 12, 0).Stop);
            var odd = lattice.ResolveFinest(new GridPoint(4, 0, 0), 11);
            Check.Equal(RegionOccupancy.Mixed, snap.Classify(odd).Occupancy);
            Check.Equal(RegionOccupancy.Unresolved, snap.Classify(odd, 9).Occupancy);
            Check.Equal(QueryStop.Nonresident, snap.Classify(lattice.ResolveFinest(new(-1, 0, 0), 11)).Stop);

            world.SetBrick(new(-1, 0, 0), default);
            world.SetBrick(new(1, 0, 0), new SpatialBlock64(ulong.MaxValue));
            var full = world.Publish();
            Check.Equal(RegionOccupancy.Full, full.Classify(odd).Occupancy);
            if (full.Tree is { } tree)
            {
                Check.Equal(RegionOccupancy.Full, tree.Classify(odd, 10).Occupancy);
                Check.Equal(RayProof.Hit, full.Query(ray, RayQuery.Any, 10).Proof);
                Check.Equal(QueryStop.InspectionDepth, full.Query(ray, RayQuery.Closest, 10).Stop);
            }
            else
                Check.Equal(RayProof.Unresolved, full.Query(ray, RayQuery.Any, 10).Proof);

            var empty = new ComparisonWorld(lattice, backend);
            empty.SetCell(default, true);
            empty.SetCell(new GridPoint(24, 12, 12), true);
            var test = empty.Publish();
            var emptyRay = new VoxelRay(new(-2, 6.5, 10.5), new(1, 0, 0), 32);
            Check.Equal(RayProof.Miss, test.Query(emptyRay, RayQuery.Closest).Proof);
            Check.Equal(backend == ComparedBackend.Octree ? RayProof.Miss : RayProof.Unresolved,
                test.Query(emptyRay, RayQuery.Closest, 9).Proof);
        }
    }

    public static void PackedSummaries()
    {
        for (int maxDepth = 2; maxDepth <= 6; maxDepth++)
        foreach (var layout in new[] { TreeLayout.Octree, TreeLayout.Wide64 })
        foreach (bool incremental in new[] { false, true })
        {
            var lattice = new DomainLattice(maxDepth, maxDepth, maxDepth, maxDepth);
            var tree = new HierarchicalBrickGrid(lattice, layout, incremental);
            int width = 1 << (maxDepth - 2);
            for (int z = 0; z < width; z++)
            for (int y = 0; y < width; y++)
            for (int x = 0; x < width; x++)
                tree.SetBrick(new(x - width, y, z), new SpatialBlock64(ulong.MaxValue));
            var full = tree.Publish();
            Check.Equal(RegionOccupancy.Full, full.Classify(lattice.ResolveFinest(new(-1, 0, 0), 0), 0).Occupancy);
            Check.Equal(1, full.Memory.Roots);
            Check.Equal(width * width * width, full.Memory.ResidentBricks);
            tree.SetCell(new(-1, 0, 0), false);
            var changed = tree.Publish();
            Check.Equal(PointOccupancy.Empty, changed.GetCell(new(-1, 0, 0)));
            Check.Equal(PointOccupancy.Occupied, full.GetCell(new(-1, 0, 0)));
            var odd = lattice.ResolveFinest(new(-1, 0, 0), maxDepth - 1);
            Check.Equal(RegionOccupancy.Mixed, changed.Classify(odd).Occupancy);
            Check.Equal(RegionOccupancy.Full, full.Classify(odd, 0).Occupancy);
            tree.SetCell(new(-1, 0, 0), true);
            var rebuilt = tree.Publish();
            Check.Equal(full.Memory, rebuilt.Memory);
            Check.Equal(RegionOccupancy.Full, rebuilt.Classify(odd, 0).Occupancy);
        }
    }

    public static void SeededComparison()
    {
        var random = new Random(Seed);
        for (int scene = 0; scene < 48; scene++)
        {
            int depth = 3 + scene % 3;
            var lattice = new DomainLattice(depth, depth, depth, depth);
            var worlds = Backends.Select(backend => new ComparisonWorld(lattice, backend)).ToArray();
            var dense = new DenseVoxelGrid(16, 8, 16);
            var min = new GridPoint(-8, -4, -8);
            for (int phase = 0; phase < 3; phase++)
            {
                for (int i = 0; i < 220; i++)
                {
                    int x = random.Next(dense.Width), y = random.Next(dense.Height), z = random.Next(dense.Depth);
                    bool occupy = phase == 0 || random.Next(2) != 0;
                    dense[x, y, z] = occupy;
                    foreach (var world in worlds)
                        world.SetCell(new GridPoint(min.X + x, min.Y + y, min.Z + z), occupy);
                }

                var snaps = worlds.Select(world => world.Publish()).ToArray();
                for (int i = 0; i < 64; i++)
                {
                    var origin = new DomainPoint(random.Next(-10, 10) + Subcell(), random.Next(-6, 6) + Subcell(),
                        random.Next(-10, 10) + Subcell());
                    var direction = i % 4 == 0 ? new DomainPoint(1, 1, 1) : new DomainPoint(Direction(), Direction(), Direction());
                    var ray = new VoxelRay(origin, direction == default ? new DomainPoint(1, 0, 0) : direction, random.Next(1, 30));
                    bool hit = dense.TryFirstHitWorld(ray, min, out var cell, out var interval);
                    var expected = hit ? new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(cell, interval))
                        : new BrickRayResult(RayProof.Miss, QueryStop.Complete);
                    var sample = new GridPoint(random.Next(-8, 8), random.Next(-4, 4), random.Next(-8, 8));
                    var address = lattice.ResolveFinest(sample, i % (depth + 1));
                    var occupancy = CountReference(dense, min, lattice.GetFinestBounds(address));
                    var expectedPoint = dense[(int)(sample.X - min.X), (int)(sample.Y - min.Y), (int)(sample.Z - min.Z)]
                        ? PointOccupancy.Occupied : PointOccupancy.Empty;
                    foreach (var snap in snaps)
                    {
                        try
                        {
                            Check.Equal(expected, snap.Query(ray, RayQuery.Closest));
                            Check.Equal(expected.Proof, snap.Query(ray, RayQuery.Any).Proof);
                            Check.Equal(expectedPoint, snap.GetCell(sample));
                            Check.Equal(occupancy, snap.Classify(address).Occupancy);
                            int cap = i % (depth + 1);
                            var capped = snap.Query(ray, RayQuery.Closest, cap, i % 20);
                            if (capped.Proof != RayProof.Unresolved)
                                Check.Equal(expected, capped);
                            var region = snap.Classify(address, cap, i % 20);
                            if (region.Occupancy != RegionOccupancy.Unresolved)
                                Check.Equal(occupancy, region.Occupancy);
                        }
                        catch (Exception error)
                        {
                            throw new InvalidOperationException($"Seed 0x{Seed:X8}, scene {scene}, edit phase {phase}, ray {i}, {ray}.", error);
                        }
                    }
                }
            }
        }

        double Subcell() => random.Next(3) == 0 ? 0 : random.NextDouble();
        double Direction() => random.Next(3) == 0 ? 0 : random.NextDouble() * 4 - 2;
    }

    private static RegionOccupancy CountReference(DenseVoxelGrid dense, GridPoint origin, GridBounds region)
    {
        long count = 0;
        for (long z = Math.Max(origin.Z, region.Min.Z); z < Math.Min(origin.Z + dense.Depth, region.Max.Z); z++)
        for (long y = Math.Max(origin.Y, region.Min.Y); y < Math.Min(origin.Y + dense.Height, region.Max.Y); y++)
        for (long x = Math.Max(origin.X, region.Min.X); x < Math.Min(origin.X + dense.Width, region.Max.X); x++)
            if (dense[(int)(x - origin.X), (int)(y - origin.Y), (int)(z - origin.Z)])
                count++;
        long width = region.Max.X - region.Min.X;
        return count == 0 ? RegionOccupancy.Empty : count == width * width * width ? RegionOccupancy.Full : RegionOccupancy.Mixed;
    }
}
