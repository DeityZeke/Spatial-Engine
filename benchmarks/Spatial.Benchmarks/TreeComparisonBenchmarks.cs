using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using SpatialLab;
using SpatialLab.Reference;

internal static class TreeComparisonBenchmarks
{
    private const uint Seed = 0x64042026;
    private static readonly ComparedBackend[] Backends = Enum.GetValues<ComparedBackend>();
    private const int RayOperations = 8192;

    public static void Run()
    {
        var timings = new List<object>();
        var diagnostics = new List<object>();
        var layouts = new List<object>();
        var publication = new List<object>();
        var caps = new List<object>();

        foreach (var backend in Backends)
        {
            string label = backend.ToString();
            foreach (int mode in new[] { 0, 1, 2 })
            {
                var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
                GridPoint[] keys = BrickGridBenchmarks.LookupKeys();
                foreach (GridPoint key in keys)
                {
                    int i = BrickGridBenchmarks.LookupIndex(key);
                    if (mode == 1 || (mode == 0 && BrickGridBenchmarks.SparseLookupMember(i))
                        || (mode == 2 && Math.Abs(key.X) < 8 && Math.Abs(key.Y) < 3 && Math.Abs(key.Z) < 2))
                        world.SetBrick(key, new SpatialBlock64(mode == 0 ? 1 : ulong.MaxValue));
                }

                var snap = world.Publish();
                string shape = mode == 0 ? "sparse" : mode == 1 ? "dense" : "clustered";
                layouts.Add(new { backend, shape, flat = snap.Flat?.Memory, hierarchy = snap.Tree?.Memory });
                timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/{shape}/point-local", 65_536, null,
                    () => Points(snap, keys, false)));
                timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/{shape}/point-random", 65_536, null,
                    () => Points(snap, keys, true)));
                if (mode == 1)
                {
                    publication.Add(TimePublication(world, [default], 128, "single"));
                    publication.Add(TimePublication(world, keys.AsSpan(0, 8).ToArray().Select(BrickCoordinates.MinCell).ToArray(), 64, "eight-cell batch"));
                }
            }

            var door = ComparisonWorld.Door(backend, true);
            foreach (bool closed in new[] { true, false })
            {
                DoorCorridorFixture.SetDoor(door.SetCell, closed);
                var snap = door.Publish();
                VoxelRay[] rays = [DoorCorridorFixture.ObstructionRay];
                var expected = closed ? new WorldVoxelHit(new(0, 1, 1), new(14, 15)) : (WorldVoxelHit?)null;
                Verify(snap, rays[0], expected);
                diagnostics.Add(Inspect(backend, closed ? "door/closed" : "door/open", snap, rays[0]));
                timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/door/{(closed ? "closed" : "open")}", RayOperations, null,
                    () => Rays(snap, rays, RayQuery.Closest)));
            }

            foreach (int spacing in new[] { 1, 4, 16, 64 })
            {
                var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
                var dense = BrickGridBenchmarks.LoadSpacingGeometry(world.SetCell, spacing);
                var snap = world.Publish();
                var late = new VoxelRay(new(-1, 1.5, 1.5), new(1, 0, 0), 12 * spacing + 6);
                var early = late with { Origin = late.Origin with { Y = 0.5, Z = 0.5 } };
                var miss = late with { Origin = late.Origin with { Y = 2.5, Z = 2.5 } };
                VoxelRay[] lateOnly = [late];
                if (spacing is 1 or 64)
                {
                    VoxelRay[] missOnly = [miss];
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/spacing-{spacing}/closest-miss", RayOperations, null,
                        () => Rays(snap, missOnly, RayQuery.Closest)));
                }
                if (spacing == 1)
                {
                    VoxelRay[] earlyOnly = [early];
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/spacing-1/closest-early", RayOperations, null,
                        () => Rays(snap, earlyOnly, RayQuery.Closest)));
                }
                foreach (var (kind, ray) in new[] { ("early", early), ("late", late), ("miss", miss) })
                {
                    Verify(snap, ray, First(dense, ray));
                    diagnostics.Add(Inspect(backend, $"spacing-{spacing}/{kind}", snap, ray));
                }
                timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/spacing-{spacing}/closest-late", RayOperations, null,
                    () => Rays(snap, lateOnly, RayQuery.Closest)));

                if (spacing == 1)
                {
                    VoxelRay[] coherent = [early, late, miss];
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/coherent/any", RayOperations, null,
                        () => Rays(snap, coherent, RayQuery.Any)));
                    var randomRays = BrickGridBenchmarks.RandomRays(Seed);
                    foreach (var ray in randomRays)
                        Verify(snap, ray, First(dense, ray));
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/random/closest", RayOperations, null,
                        () => Rays(snap, randomRays, RayQuery.Closest)));
                    foreach (int cap in new[] { 9, 10, 11, 12 })
                    {
                        int resolved = 0;
                        foreach (var ray in randomRays)
                        {
                            var result = snap.Query(ray, RayQuery.Closest, cap, 32);
                            if (result.Proof == RayProof.Unresolved)
                                continue;

                            resolved++;
                            Match(result, First(dense, ray));
                        }
                        caps.Add(new { backend, cap, budget = 32, count = randomRays.Length, resolved });
                    }
                    timings.Add(PrimitiveRayBenchmarks.Measure($"{label}/random/capped", RayOperations, null,
                        () => Rays(snap, randomRays, RayQuery.Closest, 11, 32)));
                }
            }
        }

        var oddLevels = new List<object>();
        foreach (var backend in Backends)
        {
            var world = new ComparisonWorld(KickoffFixture.CreateLattice(), backend);
            world.SetCell(default, true);
            world.SetCell(new GridPoint(24, 12, 12), true);
            var snap = world.Publish();
            var emptyRay = new VoxelRay(new(-2, 6.5, 10.5), new(1, 0, 0), 32);
            Verify(snap, emptyRay, null);
            var bounded = snap.Query(emptyRay, RayQuery.Closest, 9);
            if (bounded.Proof == RayProof.Hit)
                throw new InvalidOperationException("Odd-level inspection invented a hit.");
            oddLevels.Add(new { backend, cap = 9, bounded.Proof, bounded.Stop });
        }

        using var process = Process.GetCurrentProcess();
        var report = new
        {
            schemaVersion = 1,
            utc = DateTimeOffset.UtcNow,
            seed = $"0x{Seed:X8}",
            hardware = new
            {
                cpu = Environment.GetEnvironmentVariable("SPATIALLAB_CPU")?.Trim(),
                logicalProcessors = Environment.ProcessorCount,
                architecture = RuntimeInformation.ProcessArchitecture.ToString()
            },
            runtime = RuntimeInformation.FrameworkDescription, os = RuntimeInformation.OSDescription,
            sdk = Environment.GetEnvironmentVariable("SPATIALLAB_SDK"),
            configuration = typeof(TreeComparisonBenchmarks).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
                .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration,
            tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            warmups = 3, samples = 7, cases = timings, diagnostics, layouts, publication, caps, oddLevels,
            processPeakWorkingSetBytes = process.PeakWorkingSet64
        };
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new JsonStringEnumConverter());
        Console.WriteLine(JsonSerializer.Serialize(report, options));
    }

    private static long Points(ComparedSnapshot snap, GridPoint[] keys, bool random)
    {
        long occupied = 0;
        uint state = Seed;
        for (int i = 0; i < 65_536; i++)
        {
            uint index = random ? state = KickoffFixture.Next(state) : (uint)i;
            if (snap.GetCell(BrickCoordinates.MinCell(keys[index & (keys.Length - 1)])) == PointOccupancy.Occupied)
                occupied++;
        }
        return occupied;
    }

    private static long Rays(ComparedSnapshot snap, VoxelRay[] rays, RayQuery query, int? cap = null, int budget = int.MaxValue)
    {
        long checksum = 0;
        for (int i = 0; i < RayOperations; i++)
        {
            var result = snap.Query(rays[i % rays.Length], query, cap, budget);
            checksum = unchecked(checksum + (int)result.Proof + (result.Candidate is { } hit
                ? BitConverter.DoubleToInt64Bits(hit.Interval.Enter) + hit.Cell.X * 17 : 0));
        }
        return checksum;
    }

    private static object Inspect(ComparedBackend backend, string name, ComparedSnapshot snap, VoxelRay ray)
    {
        if (snap.Flat is { } flat)
        {
            var trace = new BrickRayTrace([], []);
            var result = BrickRayTraversal.Query(flat, ray, RayQuery.Closest, ref trace);
            return new { backend, name, result, trace.Counters };
        }

        var hierarchy = new TreeRayTrace(0, 0);
        var treeResult = TreeRayTraversal.Query(snap.Tree!, ray, RayQuery.Closest, trace: hierarchy);
        return new
        {
            backend, name, result = treeResult,
            counters = new { hierarchy.RootProbes, hierarchy.NodeVisits, hierarchy.MasksUsed, hierarchy.ChildTests,
                hierarchy.ChildIndices, hierarchy.Descents, hierarchy.Ascents, hierarchy.Terminals, hierarchy.LocalSteps,
                hierarchy.Deepest, hierarchy.EmptyParameter }
        };
    }

    private static object TimePublication(ComparisonWorld world, GridPoint[] cells, int operations, string workload)
    {
        var stage = new double[7];
        var publish = new double[7];
        var allocations = new long[7];
        long sampledPeakDelta = 0;
        for (int repetition = -3; repetition < 7; repetition++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long heapBefore = GC.GetTotalMemory(false);
            long stagedTicks = 0, publicationTicks = 0;
            for (int i = 0; i < operations; i++)
            {
                bool fill = (i & 1) != 0;
                long start = Stopwatch.GetTimestamp();
                foreach (var cell in cells)
                    world.SetCell(cell, fill);
                long between = Stopwatch.GetTimestamp();
                var snap = world.Publish();
                long end = Stopwatch.GetTimestamp();
                stagedTicks += between - start;
                publicationTicks += end - between;
                if ((snap.GetCell(cells[0]) == PointOccupancy.Occupied) != fill)
                    throw new InvalidOperationException("Benchmark edit did not publish.");
            }

            if (repetition < 0)
                continue;
            long after = GC.GetAllocatedBytesForCurrentThread();
            sampledPeakDelta = Math.Max(sampledPeakDelta, GC.GetTotalMemory(false) - heapBefore);
            stage[repetition] = stagedTicks * 1_000_000_000.0 / Stopwatch.Frequency / operations;
            publish[repetition] = publicationTicks * 1_000_000_000.0 / Stopwatch.Frequency / operations;
            allocations[repetition] = (after - before) / operations;
        }

        return new { world.Backend, workload, cellsPerBatch = cells.Length, operations, stage, publish, allocations,
            medianStageNs = stage.Order().ElementAt(3), medianPublishNs = publish.Order().ElementAt(3),
            medianAllocatedBytesPerBatch = allocations.Order().ElementAt(3), sampledPeakDelta,
            treeWork = world.Published.Tree?.Publication };
    }

    private static WorldVoxelHit? First(DenseVoxelGrid dense, VoxelRay ray) =>
        dense.TryFirstHitWorld(ray, default, out var cell, out var interval) ? new WorldVoxelHit(cell, interval) : null;

    private static void Verify(ComparedSnapshot snap, VoxelRay ray, WorldVoxelHit? expected)
    {
        Match(snap.Query(ray, RayQuery.Closest), expected);
        if (snap.Query(ray, RayQuery.Any).Proof != (expected.HasValue ? RayProof.Hit : RayProof.Miss))
            throw new InvalidOperationException("Any-hit benchmark oracle mismatch.");
    }

    private static void Match(BrickRayResult result, WorldVoxelHit? expected)
    {
        if (result.Proof != (expected.HasValue ? RayProof.Hit : RayProof.Miss) || result.Candidate != expected)
            throw new InvalidOperationException("Closest-hit benchmark oracle mismatch.");
    }
}
