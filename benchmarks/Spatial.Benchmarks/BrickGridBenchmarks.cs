using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Reference;

internal static class BrickGridBenchmarks
{
    private const uint Seed = 0xB21C2026;
    private const int PointOperations = 131_072;
    private const int RayOperations = 8192;

    public static void Run()
    {
        var cases = new List<object>();
        var diagnostics = new List<object>();
        var layouts = new List<object>();
        foreach (bool dense in new[] { false, true })
        {
            var (grid, keys) = BuildLookupGrid(dense);
            var snapshot = grid.Published;
            string prefix = dense ? "Dense" : "Sparse";
            layouts.Add(new { layout = prefix, snapshot.Memory });
            cases.Add(PrimitiveRayBenchmarks.Measure(prefix + "/sequential-brick", PointOperations, null,
                () => Lookup(snapshot, keys, random: false, point: false)));
            cases.Add(PrimitiveRayBenchmarks.Measure(prefix + "/random-brick", PointOperations, null,
                () => Lookup(snapshot, keys, random: true, point: false)));
            cases.Add(PrimitiveRayBenchmarks.Measure(prefix + "/random-point", PointOperations, null,
                () => Lookup(snapshot, keys, random: true, point: true)));
            if (dense)
            {
                const int editCount = 1024;
                cases.Add(PrimitiveRayBenchmarks.Measure("existing-cell/edit-and-publish", editCount, null,
                    () => EditAndPublish(grid, default, editCount)));
                cases.Add(PrimitiveRayBenchmarks.Measure("brick-insert-retire/edit-and-publish", editCount, null,
                    () => EditAndPublish(grid, new GridPoint(2000, 0, 0), editCount)));
            }
        }

        foreach (int spacing in new[] { 1, 4, 16, 64 })
        {
            var (grid, dense) = BuildSpacingGrid(spacing);
            var snapshot = grid.Published;
            var late = new VoxelRay(new DomainPoint(-1, 1.5, 1.5), new DomainPoint(1, 0, 0), 12 * spacing + 6);
            var early = late with { Origin = late.Origin with { Y = 0.5, Z = 0.5 } };
            var miss = late with { Origin = late.Origin with { Y = 2.5, Z = 2.5 } };
            VoxelRay[] rays = [early, late, miss];
            string[] names = ["early", "late", "miss"];
            for (int i = 0; i < rays.Length; i++)
            {
                Verify(snapshot, dense, default, rays[i]);
                diagnostics.Add(Diagnose($"spacing-{spacing}/{names[i]}", snapshot, rays[i]));
            }

            VoxelRay[] lateOnly = [late];
            cases.Add(PrimitiveRayBenchmarks.Measure($"spacing-{spacing}/closest-late", RayOperations, null,
                () => Cast(snapshot, lateOnly, RayQuery.Closest, RayOperations)));
            if (spacing != 1)
                continue;

            VoxelRay[] earlyOnly = [early];
            cases.Add(PrimitiveRayBenchmarks.Measure("single-brick/closest-early", RayOperations, null,
                () => Cast(snapshot, earlyOnly, RayQuery.Closest, RayOperations)));
            cases.Add(PrimitiveRayBenchmarks.Measure("coherent/any-mixed", RayOperations, null,
                () => Cast(snapshot, rays, RayQuery.Any, RayOperations)));

            var randomRays = RandomRays(Seed);
            foreach (var ray in randomRays)
                Verify(snapshot, dense, default, ray);
            cases.Add(PrimitiveRayBenchmarks.Measure("randomized/closest", RayOperations, null,
                () => Cast(snapshot, randomRays, RayQuery.Closest, RayOperations)));
        }

        foreach (bool closed in new[] { true, false })
        {
            var snapshot = DoorCorridorFixture.Create(closed).Published;
            string name = closed ? "door/closed" : "door/open";
            VoxelRay[] doorOnly = [DoorCorridorFixture.ObstructionRay];
            diagnostics.Add(Diagnose(name, snapshot, doorOnly[0]));
            cases.Add(PrimitiveRayBenchmarks.Measure(name + "/closest", RayOperations, null,
                () => Cast(snapshot, doorOnly, RayQuery.Closest, RayOperations)));
        }

        using var process = Process.GetCurrentProcess();
        var report = new
        {
            schemaVersion = 1,
            utc = DateTimeOffset.UtcNow,
            seed = $"0x{Seed:X8}",
            hardware = new
            {
                cpu = Environment.GetEnvironmentVariable("SPATIALLAB_CPU")?.Trim() ?? Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
                logicalProcessors = Environment.ProcessorCount,
                architecture = RuntimeInformation.ProcessArchitecture.ToString()
            },
            runtime = RuntimeInformation.FrameworkDescription,
            os = RuntimeInformation.OSDescription,
            sdk = Environment.GetEnvironmentVariable("SPATIALLAB_SDK"),
            buildConfiguration = typeof(BrickGridBenchmarks).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
                .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration,
            tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            warmupPasses = 3,
            samplesPerCase = 7,
            layouts,
            diagnostics,
            memory = new { workingSetBytes = process.WorkingSet64, peakWorkingSetBytes = process.PeakWorkingSet64 },
            cases
        };
        var options = new JsonSerializerOptions { WriteIndented = true };
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        Console.WriteLine(JsonSerializer.Serialize(report, options));
    }

    private static (SparseBrickGrid Grid, GridPoint[] Keys) BuildLookupGrid(bool dense)
    {
        var grid = new SparseBrickGrid(KickoffFixture.CreateLattice());
        var keys = LookupKeys();
        for (int i = 0; i < keys.Length; i++)
        {
            var brick = keys[i];
            if (dense)
                grid.SetBrick(brick, new SpatialBlock64(ulong.MaxValue));
            else if (SparseLookupMember(i))
                grid.SetBrick(brick, new SpatialBlock64(1));
        }

        var snapshot = grid.Publish();
        int expected = dense ? 4096 : 512;
        if (snapshot.Memory.ResidentBricks != expected)
            throw new InvalidOperationException("Unexpected grid density.");
        foreach (var brick in keys)
        {
            int index = LookupIndex(brick);
            bool expectedPoint = dense || SparseLookupMember(index);
            if ((snapshot.GetCell(BrickCoordinates.MinCell(brick)) == PointOccupancy.Occupied) != expectedPoint)
                throw new InvalidOperationException("Point occupancy differs from the lookup fixture.");
        }

        return (grid, keys);
    }

    internal static GridPoint[] LookupKeys()
    {
        var keys = new GridPoint[4096];
        for (int i = 0; i < keys.Length; i++)
            keys[i] = new GridPoint((i & 63) - 32, ((i >> 6) & 7) - 4, (i >> 9) - 4);
        return keys;
    }

    internal static int LookupIndex(GridPoint brick) => (int)((brick.Z + 4) * 512 + (brick.Y + 4) * 64 + brick.X + 32);

    internal static bool SparseLookupMember(int index) => ((index + (index >> 6) + (index >> 9)) & 7) == 0;

    internal static VoxelRay[] RandomRays(uint seed)
    {
        var rays = new VoxelRay[256];
        uint state = seed;
        for (int i = 0; i < rays.Length; i++)
        {
            double y = Unit(ref state) * 5 - 0.5;
            double z = Unit(ref state) * 5 - 0.5;
            double dy = Unit(ref state) * 0.7 - 0.35;
            double dz = Unit(ref state) * 0.7 - 0.35;
            double max = 2 + Unit(ref state) * 20;
            rays[i] = new VoxelRay(new DomainPoint(-1, y, z), new DomainPoint(1, dy, dz), max);
        }
        return rays;
    }

    private static long Lookup(BrickGridSnapshot snapshot, GridPoint[] keys, bool random, bool point)
    {
        uint state = Seed;
        long hits = 0;
        for (int i = 0; i < PointOperations; i++)
        {
            uint index = random ? state = KickoffFixture.Next(state) : (uint)i;
            var key = keys[index & (keys.Length - 1)];
            bool present = point
                ? snapshot.GetCell(BrickCoordinates.MinCell(key)) == PointOccupancy.Occupied
                : snapshot.GetBrick(key).Kind == BrickKind.Resident;
            if (present)
                hits++;
        }

        return hits;
    }

    private static long EditAndPublish(SparseBrickGrid grid, GridPoint cell, int operations)
    {
        long hits = 0;
        grid.SetCell(cell, true);
        grid.Publish();
        for (int i = 0; i < operations; i++)
        {
            grid.SetCell(cell, (i & 1) != 0);
            if (grid.Publish().GetCell(cell) == PointOccupancy.Occupied)
                hits++;
        }

        return hits;
    }

    private static (SparseBrickGrid Grid, DenseVoxelGrid Dense) BuildSpacingGrid(int spacing)
    {
        var grid = new SparseBrickGrid(KickoffFixture.CreateLattice());
        var dense = LoadSpacingGeometry(grid.SetCell, spacing);
        grid.Publish();
        return (grid, dense);
    }

    internal static DenseVoxelGrid LoadSpacingGeometry(Action<GridPoint, bool> setCell, int spacing)
    {
        var dense = new DenseVoxelGrid(12 * spacing + 4, 4, 4);
        for (int group = 0; group < 4; group++)
        {
            int x = 4 * group * spacing;
            setCell(new GridPoint(x, 0, 0), true);
            dense[x, 0, 0] = true;
        }
        int last = 12 * spacing + 3;
        setCell(new GridPoint(last, 1, 1), true);
        dense[last, 1, 1] = true;
        return dense;
    }

    private static void Verify(BrickGridSnapshot snapshot, DenseVoxelGrid dense, GridPoint min, VoxelRay ray)
    {
        bool expected = dense.TryFirstHitWorld(ray, min, out var cell, out var interval);
        RayProof proof = expected ? RayProof.Hit : RayProof.Miss;
        var any = BrickRayTraversal.Query(snapshot, ray, RayQuery.Any);
        var closest = BrickRayTraversal.Query(snapshot, ray, RayQuery.Closest);
        if (any.Proof != proof || closest.Proof != proof ||
            (expected && closest.Candidate != new WorldVoxelHit(cell, interval)))
            throw new InvalidOperationException("Benchmark ray failed dense oracle parity.");
    }

    private static long Cast(BrickGridSnapshot snapshot, VoxelRay[] rays, RayQuery query, int operations)
    {
        long checksum = 0;
        for (int i = 0; i < operations; i++)
        {
            var result = BrickRayTraversal.Query(snapshot, rays[i % rays.Length], query);
            checksum = unchecked(checksum + (int)result.Proof + (result.Candidate is { } hit
                ? BitConverter.DoubleToInt64Bits(hit.Interval.Enter) + hit.Cell.X * 17 : 0));
        }

        return checksum;
    }

    private static object Diagnose(string name, BrickGridSnapshot snapshot, VoxelRay ray)
    {
        var trace = new BrickRayTrace([], []);
        var result = BrickRayTraversal.Query(snapshot, ray, RayQuery.Closest, ref trace);
        return new { name, result, trace.Counters, snapshot.Memory };
    }

    private static double Unit(ref uint state)
    {
        state = KickoffFixture.Next(state);
        return state * (1.0 / 4_294_967_296);
    }
}
