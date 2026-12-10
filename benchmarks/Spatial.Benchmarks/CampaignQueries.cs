

namespace SpatialLab;

internal sealed partial class Campaign
{
    private void Spacing()
    {
        foreach (int separation in new[] { 1, 16, 64, 256, 1024, 4096, 16384 })
        {
            int last = 12 * separation;
            LabEdit[] cells = [Occupy(0, 0, 0), Occupy(4 * separation, 3, 3), Occupy(8 * separation, 3, 3),
                Occupy(last + 3, 1, 1)];
            var world = World();
            var reference = new LabReference();
            Apply(world, cells);
            reference.Apply(cells);
            var snapshot = world.Publish();
            Check(snapshot.OccupiedVoxels == 4 && snapshot.ResidentBricks == 4, "spacing control");
            foreach (var (name, ray, ops) in new[]
            {
                ("local", Ray(-1, 0.5, 0.5, 3), 8192),
                ("late", Ray(-1, 1.5, 1.5, last + 5), Math.Clamp(1_048_576 / (3 * separation + 1), 32, 8192)),
                ("miss", Ray(-1, 2.5, 2.5, last + 5), Math.Clamp(1_048_576 / (3 * separation + 1), 32, 8192))
            })
            foreach (var mode in new[] { RayQuery.Closest, RayQuery.Any })
            {
                string label = $"{name}-{mode}";
                CheckRay(reference.Query(ray, mode), snapshot.Query(ray, mode, options: rayOptions), mode, label);
                Func<int, ulong> run = rayOptions == RayOptions.Scalar ? _ => Hash(snapshot.Query(ray, mode))
                    : _ => Hash(snapshot.Query(ray, mode, rayOptions));
                Measure(label, separation, ops, run,
                    Trace(snapshot, ray, mode, captureEmptyDistance: true));
            }
        }
    }

    private static GridPoint RemoteBrick(int i) => new(1024 + (i & 1023), (i >> 10) & 127, i >> 17);

    private void Residency(int maximum)
    {
        foreach (int count in new[] { 1024, 16384, 131072, 1048576, 2097152, 4194304 })
        {
            const long fixedBytes = 32 * 1024 * 1024;
            if (count > maximum || count * 256L + fixedBytes > memoryLimit)
            {
                _skips.Add(new { Case = "resident-size", Axis = count, Reason = count > maximum
                    ? "Configured resident brick ceiling" : "Estimated construction memory exceeds worker budget" });
                continue;
            }
            ResidentStage(count);
        }
    }

    private void LargeResidency(int count)
    {
        if (!System.Numerics.BitOperations.IsPow2(count))
            throw new ArgumentOutOfRangeException(nameof(count), "Resident count must be a power of two.");
        if (32 * 1024 * 1024L + 256L * count > memoryLimit)
        {
            _skips.Add(new { Case = "resident-size", Axis = count, Reason = "Estimated construction memory exceeds worker budget" });
            return;
        }
        ResidentStage(count);
    }

    private void ResidentStage(int count)
    {
        long baseline = GC.GetTotalMemory(true);
        var world = World();
        LabEdit[] room = [.. Enumerable.Range(0, 16).SelectMany(x =>
            Enumerable.Range(0, 8).SelectMany(y => new[] { Occupy(x, y, 0), Occupy(x, y, 7) })),
            Occupy(0, 0, 1), Occupy(15, 3, 3)];
        Apply(world, room);
        for (int i = 0; i < count; i++)
            world.SetBrick(RemoteBrick(i), new SpatialBlock64(1));
        var snapshot = world.Publish();
        var memory = Memory(snapshot, baseline);
        Check(snapshot.OccupiedVoxels == count + room.Length && snapshot.ResidentBricks == count + 16, "resident size");
        var reference = new LabReference();
        reference.Apply(room);
        VoxelRay[] local = [Ray(-0.5, 0.5, 0.5, 17), Ray(-0.5, 3.5, 3.5, 17),
            Ray(-0.5, 4.5, 5.5, 17), Ray(-0.5, 0.5, 1.5, 17)];
        Check(snapshot.GetCell(default) == reference.GetCell(default), "local point");
        foreach (var ray in local)
            CheckRay(reference.Query(ray, RayQuery.Closest), snapshot.Query(ray, RayQuery.Closest), RayQuery.Closest, "local ray");
        Measure("local-point", count, 65_536, _ => (ulong)snapshot.GetCell(default), memory: memory);
        Measure("local-ray", count, 8192, i => Hash(snapshot.Query(local[i & 3], RayQuery.Closest)));

        // Verify every remote input. A short ray stays inside the authored brick even when its neighbors are occupied.
        for (int i = 0; i < count; i++)
        {
            var brick = RemoteBrick(i);
            var point = new GridPoint(brick.X * 4, brick.Y * 4, brick.Z * 4);
            bool hit = (i & 1) == 0;
            var probe = point with { Y = point.Y + (hit ? 0 : 1) };
            Check(snapshot.GetCell(probe) == (hit ? PointOccupancy.Occupied : PointOccupancy.Empty), "resident point");
            var expected = hit ? ShortRayExpected(point) : new BrickRayResult(RayProof.Miss, QueryStop.Complete);
            Check(snapshot.Query(RemoteRay(probe), RayQuery.Closest) == expected, "resident short ray");
        }

        var permutation = new int[count];
        for (int i = 0; i < permutation.Length; i++)
            permutation[i] = i;
        uint state = KickoffFixture.Seed;
        for (int i = permutation.Length - 1; i > 0; i--)
        {
            state = KickoffFixture.Next(state);
            int j = (int)(state % (uint)(i + 1));
            (permutation[i], permutation[j]) = (permutation[j], permutation[i]);
        }

        foreach (bool random in new[] { false, true })
        {
            string label = random ? "shuffled" : "coherent";
            Measure($"{label}-point", count, Math.Max(count, 16_384),
                i => (ulong)snapshot.GetCell(ResidentProbe(i, random)));
            Measure($"{label}-ray", count, Math.Max(count, 4096),
                i => Hash(snapshot.Query(RemoteRay(ResidentProbe(i, random)), RayQuery.Closest)));
        }

        GridPoint ResidentProbe(int iteration, bool random)
        {
            int index = iteration & (count - 1);
            int i = random ? permutation[index] : index;
            var brick = RemoteBrick(i);
            return new GridPoint(brick.X * 4, brick.Y * 4 + (i & 1), brick.Z * 4);
        }
    }

    private static VoxelRay RemoteRay(GridPoint probe) => Ray(probe.X + 0.5, probe.Y + 0.5, probe.Z + 0.5, 3);
    private static BrickRayResult ShortRayExpected(GridPoint point) =>
        new(RayProof.Hit, QueryStop.Complete, new WorldVoxelHit(point, new RayInterval(0, 0.5)));

    private void Density()
    {
        foreach (string name in new[] { "single", "random-5pct", "checker", "cluster", "full", "building", "excavation", "fragmented", "sparse" })
        {
            LabEdit[] data;
            VoxelRay[] rays;
            if (Enum.TryParse<LabScene>(name, true, out var scene))
            {
                var scenario = LabScenario.Generate(new LabOptions(scene));
                data = scenario.Initial;
                rays = [scenario.Ray, .. Enumerable.Range(0, 15).Select(i => Ray(-1, i + 0.5, (i % 5) + 0.5, 60))];
            }
            else
            {
                data = DensityCells(name);
                rays = Enumerable.Range(0, 16).Select(i => Ray(-1, i + 0.5, i * 3 % 16 + 0.5, 66)).ToArray();
            }

            long baseline = GC.GetTotalMemory(true);
            var world = World();
            Apply(world, data);
            var snapshot = world.Publish();
            var memory = Memory(snapshot, baseline);
            var reference = new LabReference();
            reference.Apply(data);
            foreach (var mode in new[] { RayQuery.Closest, RayQuery.Any })
            {
                var exact = rays.Select(ray => reference.Query(ray, mode)).ToArray();
                for (int i = 0; i < rays.Length; i++)
                    CheckRay(exact[i], snapshot.Query(rays[i], mode), mode, name);
                Measure($"{name}-{mode}", 0, 4096, i => Hash(snapshot.Query(rays[i % rays.Length], mode)),
                    new { Proofs = exact.GroupBy(hit => hit.Proof).ToDictionary(g => g.Key, g => g.Count()),
                        ExampleTrace = Trace(snapshot, rays[0], mode) }, mode == RayQuery.Closest ? memory : null);
            }
        }
    }

    private static LabEdit[] DensityCells(string kind)
    {
        var edits = new List<LabEdit>();
        uint state = KickoffFixture.Seed;
        for (int bz = 0; bz < 4; bz++)
        for (int by = 0; by < 4; by++)
        for (int bx = 0; bx < 16; bx++)
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            state = KickoffFixture.Next(state);
            bool anchor = x == 0 && y == 0 && z == 0;
            bool occupied = kind switch
            {
                "single" => anchor,
                "random-5pct" => anchor || state < uint.MaxValue / 20,
                "checker" => ((x + y + z) & 1) == 0,
                "cluster" => x < 2,
                "full" => true,
                _ => throw new ArgumentException("Unknown density pattern.", nameof(kind))
            };
            if (occupied)
                edits.Add(Occupy(4 * bx + x, 4 * by + y, 4 * bz + z));
        }
        return edits.ToArray();
    }

    private void Resolution()
    {
        LabEdit[] cells = [.. DensityCells("full").Where(e => e.Position is { X: < 4, Y: < 4, Z: < 4 }),
            new(LabEditKind.NonresidentBrick, new GridPoint(2, 0, 0)), Occupy(23, 1, 1), Occupy(24, 0, 0),
            Occupy(400, 400, 400)];
        var world = World();
        var reference = new LabReference();
        // The second oracle removes unavailable data to independently verify the later known candidates.
        var known = new LabReference();
        Apply(world, cells);
        var snapshot = world.Publish();
        reference.Apply(cells);
        known.Apply(cells.Where(e => e.Kind == LabEditKind.Occupy).ToArray());

        foreach (int depth in new[] { 8, 9, 10, 11, 12 })
            Classify("footprint", depth, depth, 12);
        foreach (int cap in new[] { 8, 9, 10, 11, 12 })
        {
            Classify("classification-cap", cap, 11, cap);
            Rays("ray-cap", cap, cap, int.MaxValue);
        }
        foreach (int budget in new[] { 0, 1, 2, 4, 8, 16, 32, 64, 128 })
        {
            Classify("classification-budget", budget, 11, 12, budget);
            Rays("ray-budget", budget, 12, budget);
        }

        void Classify(string name, int axis, int depth, int cap, int budget = int.MaxValue)
        {
            GridPoint[] points = [default, new(9, 0, 0), new(23, 1, 1), new(80, 0, 0)];
            var addresses = points.Select(p => Lattice.ResolveFinest(p, depth)).ToArray();
            var results = addresses.Select(address => snapshot.Classify(address, cap, budget)).ToArray();
            for (int i = 0; i < addresses.Length; i++)
            {
                var expected = reference.Classify(Lattice.GetFinestBounds(addresses[i]));
                var actual = results[i];
                Check(actual.Occupancy == expected || (actual.Occupancy == RegionOccupancy.Unresolved &&
                    (cap != 12 || budget != int.MaxValue)), $"classification {name}/{axis}/{i}");
                Check((actual.Stop == QueryStop.Complete) == (actual.Occupancy != RegionOccupancy.Unresolved), name);
            }
            Measure(name, axis, 4096, i =>
            {
                var result = snapshot.Classify(addresses[i % addresses.Length], cap, budget);
                return ((ulong)result.Occupancy << 8) | (ulong)result.Stop;
            }, new { Footprint = depth, Cap = cap, Results = results });
        }

        void Rays(string name, int axis, int cap, int budget)
        {
            VoxelRay[] rays = [Ray(-1, 0.5, 0.5, 31), Ray(4, 1.5, 1.5, 25), Ray(4, 2.5, 2.5, 25),
                Ray(12, 1.5, 1.5, 12), Ray(12, 0.5, 0.5, 20), Ray(12, 4.5, 4.5, 32)];
            foreach (var mode in new[] { RayQuery.Closest, RayQuery.Any })
            {
                var outcomes = new BrickRayResult[rays.Length];
                var traces = new object[rays.Length];
                for (int i = 0; i < rays.Length; i++)
                {
                    var expected = reference.Query(rays[i], mode);
                    var actual = snapshot.Query(rays[i], mode, rayOptions, cap, budget);
                    if (cap == 12 && budget == int.MaxValue || actual.Proof != RayProof.Unresolved)
                        CheckRay(expected, actual, mode, $"{name}/{axis}/{i}");
                    if (actual.Proof == RayProof.Unresolved)
                    {
                        Check(actual.Stop != QueryStop.Complete, name);
                        if (actual.Candidate is { } candidate)
                            Check(known.Query(rays[i], RayQuery.Closest).Candidate == candidate,
                                $"unresolved candidate {name}/{axis}/{i}");
                    }

                    outcomes[i] = actual;
                    traces[i] = Trace(snapshot, rays[i], mode, cap, budget);
                }
                Func<int, ulong> run = rayOptions == RayOptions.Scalar ? i => Hash(snapshot.Query(rays[i % rays.Length], mode, cap, budget))
                    : i => Hash(snapshot.Query(rays[i % rays.Length], mode, rayOptions, cap, budget));
                Measure($"{name}-{mode}", axis, 4096, run,
                    new { Cap = cap, Outcomes = outcomes, Traces = traces });
            }
        }
    }
}
