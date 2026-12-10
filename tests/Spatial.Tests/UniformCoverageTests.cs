using System.Numerics;
using SpatialLab;

internal static class UniformCoverageTests
{
    public static void AuthorityAndBounds()
    {
        var lattice = new DomainLattice(30, 30, 30, 30);
        var root = lattice.ResolveFinest(default, 0);
        const long w = 1L << 30;
        foreach (var layout in Enum.GetValues<UniformLayout>())
        {
            var grid = new UniformBrickGrid(lattice, layout);
            grid.SetRegion(root, CoverageKind.Full);
            Check.Equal(BigInteger.Zero, grid.Published.OccupiedCells);
            var solid = grid.Publish();
            var size = BigInteger.One << 90;
            Check.Equal(size, solid.OccupiedCells);
            Check.Equal(size, solid.RepresentedCells);
            Check.Equal(1L, Storage(solid).Descriptors);
            Check.Equal(0L, Storage(solid).Terminals);
            Check.Equal(PointOccupancy.Occupied, solid.GetCell(new(w - 1, w - 1, w - 1)));
            Check.Equal(new RegionResult(RegionOccupancy.Full, QueryStop.Complete), solid.Classify(lattice.ResolveFinest(new(17, 1, 7), 29), 0, 1));
            var ray = new VoxelRay(new(-2, .5, .5), new(1, 0, 0), 10);
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete), solid.Query(ray, RayQuery.Any, 0, 1));
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.InspectionDepth), solid.Query(ray, RayQuery.Closest, 0, 1));
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(default, new RayInterval(2, 3))),
                solid.Query(ray, RayQuery.Closest, 30, 1));
            Check.Equal(QueryStop.WorkBudget, solid.Query(ray, RayQuery.Any, 0, 0).Stop);

            var corner = new GridPoint(w - 3, w - 2, w - 1);
            grid.SetCell(corner, false);
            var hole = grid.Publish();
            Check.Equal(size - 1, hole.OccupiedCells);
            Check.Equal(solid.Bounds, hole.Bounds);
            Check.Equal(PointOccupancy.Empty, hole.GetCell(corner));
            Check.Equal(PointOccupancy.Occupied, solid.GetCell(corner));
            Check.Equal(1L, Storage(hole).Terminals);
            Check.Equal(29L, hole.Publication.Splits);
            Check.Equal(layout == UniformLayout.Overlay ? 29L : 225L, Storage(hole).Descriptors);
            grid.SetCell(corner, true);
            var refill = grid.Publish();
            Check.Equal(size, refill.OccupiedCells);
            Check.Equal(1L, Storage(refill).Descriptors);
            Check.Equal(29L, refill.Publication.Collapses);

            long edge = DomainLattice.MinFinestCoordinate;
            var signed = lattice.ResolveFinest(new(edge, 0, 0), 0);
            grid.SetRegion(signed, CoverageKind.Unavailable);
            var unavailable = grid.Publish();
            Check.Equal(size * 2, unavailable.RepresentedCells);
            Check.Equal(size, unavailable.UnavailableCells);
            Check.Equal(edge, unavailable.Bounds.Min.X);
            var edgeRay = new VoxelRay(new(edge + w - 2, .5, .5), new(-2, 0, 0), 3);
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident), unavailable.Query(edgeRay, RayQuery.Closest));
            Check.Throws<InvalidOperationException>(() => grid.SetCell(new(edge, 0, 0), false));
            Check.Equal(true, ReferenceEquals(unavailable, grid.Publish()));
            grid.SetRegion(signed, CoverageKind.Empty);
            grid.SetRegion(root, CoverageKind.Empty);
            var empty = grid.Publish();
            Check.Equal(BigInteger.Zero, empty.RepresentedCells);
            Check.Equal(BrickCoordinates.EmptyBounds, empty.Bounds);
            Check.Equal(size, unavailable.UnavailableCells);

            long top = DomainLattice.MaxFinestCoordinateExclusive;
            var highest = lattice.ResolveFinest(new(top - 1, 0, 0), 0);
            grid.SetRegion(highest, CoverageKind.Full);
            var highestSolid = grid.Publish();
            var topRay = new VoxelRay(new(top, .5, .5), new(-2, 0, 0), 3);
            Check.Equal(new BrickRayResult(RayProof.Hit, QueryStop.Complete,
                new WorldVoxelHit(new(top - 1, 0, 0), new RayInterval(0, .5))), highestSolid.Query(topRay, RayQuery.Closest));
            var inspection = new UniformRegion[1];
            Check.Equal(new InspectionResult(1, true), highestSolid.Inspect(highestSolid.Bounds, 30, true, inspection));
            Check.Equal(UniformRegionRole.Authority, inspection[0].Role);
        }
    }

    public static void BoundedOracle()
    {
        var lattice = new DomainLattice(4, 4, 4, 4);
        var split = new UniformBrickGrid(lattice, UniformLayout.Split);
        var overlay = new UniformBrickGrid(lattice, UniformLayout.Overlay);
        var random = new Random(17_005);
        var dense = new Dictionary<GridPoint, CoverageKind>();
        Assign(default, 0, CoverageKind.Full);
        Assign(new(-1, 0, 0), 1, CoverageKind.Full);
        for (int version = 0; version < 12; version++)
        {
            for (int i = 0; i < 10; i++)
            {
                int depth = random.Next(1, 5);
                var kind = (CoverageKind)random.Next(depth <= 2 ? 3 : 2);
                var cell = new GridPoint(random.Next(-16, 16), random.Next(0, 16), random.Next(0, 16));
                if (depth > 2 && dense.GetValueOrDefault(BrickCoordinates.MinCell(BrickCoordinates.OfCell(cell))) == CoverageKind.Unavailable)
                    continue;
                Assign(cell, depth, kind);
            }
            var reference = new LabReference();
            var packed = new HierarchicalBrickGrid(lattice, TreeLayout.Octree, incremental: true);
            foreach (var group in dense.GroupBy(p => BrickCoordinates.OfCell(p.Key)))
            {
                if (group.First().Value == CoverageKind.Unavailable)
                {
                    Check.Equal(true, group.Count() == 64 && group.All(e => e.Value == CoverageKind.Unavailable));
                    reference.Apply([new LabEdit(LabEditKind.NonresidentBrick, group.Key)]);
                    packed.SetNonresident(group.Key);
                }
                else
                {
                    ulong mask = 0;
                    foreach (var pair in group)
                    {
                        mask |= 1UL << BrickCoordinates.LocalIndex(pair.Key);
                        reference.Apply([new LabEdit(LabEditKind.Occupy, pair.Key)]);
                    }
                    packed.SetBrick(group.Key, new SpatialBlock64(mask));
                }
            }
            var prior = packed.Publish();
            var a = split.Publish();
            var b = overlay.Publish();
            Check.Equal(new BigInteger(reference.OccupiedVoxels), a.OccupiedCells);
            Check.Equal(a.OccupiedCells, b.OccupiedCells);
            var bounds = BrickCoordinates.EmptyBounds;
            foreach (var cell in dense.Keys)
                bounds = BrickCoordinates.Union(bounds, TreeCoordinates.Box(cell, 1));
            Check.Equal(bounds, a.Bounds);
            Check.Equal(bounds, b.Bounds);
            for (int i = 0; i < 72; i++)
            {
                var cell = new GridPoint(random.Next(-18, 18), random.Next(-2, 18), random.Next(-2, 18));
                Check.Equal(reference.GetCell(cell), a.GetCell(cell));
                Check.Equal(reference.GetCell(cell), b.GetCell(cell));
                var address = lattice.ResolveFinest(cell, i % 5);
                Check.Equal(reference.Classify(lattice.GetFinestBounds(address)), b.Classify(address).Occupancy);
                var ray = new VoxelRay(new(-17, cell.Y + (i % 2) * .5, cell.Z + .5),
                    new(1, i % 3 == 0 ? 1 : 0, i % 4 == 0 ? -.25 : 0), 36);
                foreach (var mode in Enum.GetValues<RayQuery>())
                {
                    var expected = reference.Query(ray, mode);
                    Check.Equal(expected, TreeRayTraversal.Query(prior, ray, mode));
                    Check.Equal(expected, a.Query(ray, mode));
                    Check.Equal(expected, b.Query(ray, mode));
                    foreach (int budget in new[] { 0, 3, 19, int.MaxValue })
                        Check.Equal(a.Query(ray, mode, i % 5, budget), b.Query(ray, mode, i % 5, budget));
                }
            }
        }

        void Assign(GridPoint position, int depth, CoverageKind kind)
        {
            var address = lattice.ResolveFinest(position, depth);
            split.SetRegion(address, kind);
            overlay.SetRegion(address, kind);
            var box = lattice.GetFinestBounds(address);
            for (long z = box.Min.Z; z < box.Max.Z; z++)
            for (long y = box.Min.Y; y < box.Max.Y; y++)
            for (long x = box.Min.X; x < box.Max.X; x++)
            {
                var cell = new GridPoint(x, y, z);
                if (kind == CoverageKind.Empty)
                    dense.Remove(cell);
                else
                    dense[cell] = kind;
            }
        }
    }

    public static void SeamsPartialUnknownAndReaders()
    {
        var lattice = new DomainLattice(8, 8, 8, 8);
        foreach (var layout in Enum.GetValues<UniformLayout>())
        {
            var grid = new UniformBrickGrid(lattice, layout);
            var left = lattice.ResolveFinest(new(-1, 0, 0), 0);
            var right = lattice.ResolveFinest(default, 0);
            grid.SetRegion(left, CoverageKind.Full);
            grid.SetRegion(right, CoverageKind.Full);
            var solid = grid.Publish();
            var across = new VoxelRay(new(-1, .5, .5), new(1, 0, 0), 4);
            var reverse = new VoxelRay(new(0, .5, .5), new(-1, 0, 0), 8);
            Check.Equal(new WorldVoxelHit(new(-1, 0, 0), new RayInterval(0, 1)), solid.Query(reverse, RayQuery.Closest).Candidate!.Value);
            Check.Equal(RayProof.Miss, solid.Query(new VoxelRay(new(-1, 256, 0), new(1, 0, 0), 4), RayQuery.Any).Proof);
            var unknown = lattice.ResolveFinest(new(-1, 0, 0), 8);
            grid.SetRegion(unknown, CoverageKind.Unavailable);
            var gap = grid.Publish();
            Check.Equal(BigInteger.One, gap.UnavailableCells);
            Check.Equal(new BrickRayResult(RayProof.Unresolved, QueryStop.Nonresident, new WorldVoxelHit(default, new RayInterval(1, 2))),
                gap.Query(across, RayQuery.Closest));
            Check.Equal(RayProof.Hit, gap.Query(across, RayQuery.Any).Proof);
            Check.Equal(QueryStop.WorkBudget, gap.Query(across, RayQuery.Closest, maxRegions: 1).Stop);
            var gated = gap.Query(across, RayQuery.Closest, maxInspectionDepth: 7);
            Check.Equal(QueryStop.InspectionDepth, gated.Stop);
            Check.Equal(null, gated.Candidate);
            Check.Equal(RegionOccupancy.Unresolved, gap.Classify(unknown).Occupancy);
            Check.Equal(RegionOccupancy.Full, gap.Classify(lattice.ResolveFinest(new(-1, 0, 1), 8)).Occupancy);

            var read = Task.Run(() =>
            {
                for (int i = 0; i < 400; i++)
                {
                    Check.Equal(PointOccupancy.Occupied, solid.GetCell(new(-1, 0, 0)));
                    Check.Equal(QueryStop.Nonresident, gap.Query(across, RayQuery.Closest).Stop);
                }
            });
            for (int i = 0; i < 32; i++)
            {
                var odd = lattice.ResolveFinest(new(-1, 0, 0), 5);
                grid.SetRegion(odd, CoverageKind.Empty);
                var cleared = grid.Publish();
                Check.Equal(RegionOccupancy.Empty, cleared.Classify(odd).Occupancy);
                grid.SetRegion(odd, CoverageKind.Full);
                Check.Equal(solid.OccupiedCells, grid.Publish().OccupiedCells);
            }
            read.GetAwaiter().GetResult();
            var account = Storage(gap);
            long backing = account.BackingBytes;
            gap.Account(account);
            Check.Equal(backing, account.BackingBytes);
            Check.Equal(16, Coverage.SlotBytes);
            Check.Equal(16, UniformTerminal.PayloadBytes);
            var brickPos = new GridPoint(-1, 0, 0);
            int bit = SpatialBlock64.Index(3, 2, 1);
            grid.SetBrick(brickPos, new SpatialBlock64(1UL << bit));
            var brickState = grid.Publish();
            Check.Equal(PointOccupancy.Occupied, brickState.GetCell(new(-1, 2, 1)));
            Check.Equal(PointOccupancy.Empty, brickState.GetCell(new(-1, 1, 2)));
        }
    }

    private static UniformAccounting Storage(UniformSnapshot snapshot)
    {
        var accounting = new UniformAccounting();
        snapshot.Account(accounting);
        return accounting;
    }
}
