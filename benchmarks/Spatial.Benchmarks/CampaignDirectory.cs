namespace SpatialLab;

internal sealed partial class Campaign
{
    private void DirectoryMutations()
    {
        foreach (int count in new[] { 64, 1024, 16384 })
        {
            var background = Enumerable.Range(1, count - 1).Select(i => new GridPoint(i, 0, 0)).ToArray();
            var dense = WorldCells(background);
            var interior = Cell(new GridPoint(-1, 0, 0));
            var extreme = Cell(new GridPoint(count, 0, 0));
            Run("extreme-retire", count, [.. dense, Occupy(-8192, 0, 0)], [extreme]);
            Run("interior-retire", count, [.. dense, Occupy(-8192, 0, 0)], [interior]);
            Run("boundary-contract", count, [.. dense, Occupy(-8188, 0, 0)], [new(-8192, 0, 0)]);
        }

        var hashCollisions = Collisions(RootDirectoryMode.Hash256, 16384);
        var spatialCollisions = Collisions(RootDirectoryMode.Spatial256, 16384);
        foreach (int count in new[] { 64, 1024, 16384 })
        {
            Collide("hash-collision", hashCollisions, count);
            Collide("tile-collision", spatialCollisions, count);
        }

        foreach (int size in new[] { 16, 64 })
        {
            GridPoint[] roots = [.. Enumerable.Range(0, 4096).Select(i => new GridPoint(-i, 0, 0)), .. hashCollisions.Take(size)];
            Run("batch-colliding", size, WorldCells(roots), hashCollisions.Take(size).Select(r => Cell(r, 1)).ToArray());
            Run("batch-spread", size, WorldCells(roots), roots.Take(size).Select(r => Cell(r, 1)).ToArray());
        }
        foreach (int size in new[] { 1024, 16384 })
            Run("retain-root-count", size, [.. WorldCells(Enumerable.Range(1, size - 1).Select(i => new GridPoint(i, 0, 0))), Occupy(0, 0, 0)],
                [new(1, 0, 0)], retained: 8);

        void Collide(string name, GridPoint[] roots, int count) =>
            Run(name, count, [.. WorldCells(roots.Take(count - 1)), Occupy(0, 0, 0)], [new(1, 0, 0)]);

        void Run(string name, int axis, LabEdit[] initial, GridPoint[] targets, int retained = 0)
        {
            var remove = targets.Select(point => new LabEdit(LabEditKind.Clear, point)).ToArray();
            var restore = targets.Select(point => new LabEdit(LabEditKind.Occupy, point)).ToArray();
            VoxelRay[] rays = [Ray(-1, .5, .5, 8), Ray(0, 1.5, .5, 8),
                Ray(targets[0].X - 1, .5, .5, 6), Ray(-8197, .5, .5, 10)];
            var fixture = new EditFixture([.. initial, .. restore], remove, restore, rays);
            MeasureEdits(fixture, axis, 0, retained, 16, name, studyDirections: true);
        }

        static GridPoint Cell(GridPoint root, int offset = 0) => new(root.X * 4096 + offset, root.Y * 4096, root.Z * 4096);
        static LabEdit[] WorldCells(IEnumerable<GridPoint> roots) =>
            roots.Select(root => Cell(root)).Select(p => Occupy(p.X, p.Y, p.Z)).ToArray();

        static GridPoint[] Collisions(RootDirectoryMode policy, int count)
        {
            var keys = new GridPoint[count];
            int filled = 0;
            for (int x = 1; filled < count; x++)
            {
                var key = new GridPoint(x, 0, 0);
                if (RootPartitioning.Index(key, policy) == 0)
                    keys[filled++] = key;
            }
            return keys;
        }
    }

    private void DirectoryReads()
    {
        foreach (int count in new[] { 64, 1024, 16384 })
        {
            long baseline = GC.GetTotalMemory(true);
            var world = World();
            var points = new GridPoint[count];
            var order = new int[count];
            for (int i = 0; i < count; i++)
            {
                long x = (3L * i - count) * 4096;
                points[i] = new GridPoint(x, 0, 0);
                order[i] = i;
                world.SetCell(points[i], true);
            }
            var snapshot = world.Publish();
            uint random = KickoffFixture.Seed;
            for (int i = count - 1; i > 0; i--)
            {
                random = KickoffFixture.Next(random);
                int j = (int)(random % (uint)(i + 1));
                (order[i], order[j]) = (order[j], order[i]);
            }

            foreach (var point in points)
            {
                Check(snapshot.GetCell(point) == PointOccupancy.Occupied, "directory hit point");
                Check(snapshot.GetCell(point with { X = point.X + 4096 }) == PointOccupancy.Empty, "missing-root point");
                var hit = snapshot.Query(Probe(point), RayQuery.Closest);
                Check(hit == new BrickRayResult(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(point, new RayInterval(0.25, 1.25))),
                    "directory hit ray");
            }
            var memory = Memory(snapshot, baseline);
            const int samples = 65536;
            Measure("coherent-root-point", count, samples, i => (ulong)snapshot.GetCell(points[i & (count - 1)]), memory: memory);
            Measure("shuffled-root-point", count, samples, i => (ulong)snapshot.GetCell(points[order[i & (count - 1)]]));
            Measure("missing-root-point", count, samples, i =>
            {
                var point = points[order[i & (count - 1)]];
                return (ulong)snapshot.GetCell(point with { X = point.X + 4096 });
            });
            Measure("shuffled-root-ray", count, samples, i => Hash(snapshot.Query(Probe(points[order[i & (count - 1)]]), RayQuery.Closest)));
        }
        static VoxelRay Probe(GridPoint point) => Ray(point.X - .25, .5, .5, 2);
    }
}
