using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;
using SpatialLab.Reference;

internal static class PrimitiveRayBenchmarks
{
    private const int Samples = 7;
    private const int RayCount = 2048;
    private const int RayOperations = 65_536;
    private const uint Seed = 0xDAA12026;

    public static void Run()
    {
        const int maxBlocks = (128 * 1024 * 1024) / sizeof(ulong);
        var memory = new ulong[maxBlocks];
        uint state = Seed;
        for (int index = 0; index < memory.Length; index++)
        {
            state = KickoffFixture.Next(state);
            uint high = state;
            state = KickoffFixture.Next(state);
            memory[index] = ((ulong)high << 32) | state;
        }

        var measurements = new List<object>();
        const int registerOperations = 1_048_576;
        var block = new SpatialBlock64(memory[17]);
        measurements.Add(Measure("register-bit-test", registerOperations, sizeof(ulong),
            () => RegisterBitTest(block.Mask, registerOperations)));
        measurements.Add(Measure("register-octant-mask-count", registerOperations, sizeof(ulong),
            () => RegisterOctantCount(block, registerOperations)));
        foreach (int bytes in new[] { 4 * 1024, 512 * 1024, 8 * 1024 * 1024, 128 * 1024 * 1024 })
        {
            int length = bytes / sizeof(ulong);
            int operations = Math.Max(262_144, length);
            measurements.Add(Measure("sequential-block-bit-test", operations, bytes,
                () => ReadBlocks(memory, length, operations, random: false)));
            measurements.Add(Measure("random-order-block-bit-test", operations, bytes,
                () => ReadBlocks(memory, length, operations, random: true)));
        }

        var verification = new List<object>();
        foreach (var kind in Enum.GetValues<RayWorkload>())
        {
            var data = new RaySample[RayCount];
            var oracle = new DenseVoxelGrid[RayCount];
            uint rayState = Seed;
            int hits = 0;
            for (int i = 0; i < RayCount; i++)
            {
                var (ray, dense, occupied) = BuildSample(kind, ref rayState);
                data[i] = new RaySample(ray, occupied);
                oracle[i] = dense;
                bool reference = dense.TryFirstHit(ray, out var expected);
                bool any = BlockRayTraversal.AnyHit(occupied, ray);
                bool actual = BlockRayTraversal.TryFirstHit(occupied, ray, out var hit);
                if (reference != any || reference != actual || (actual && hit != expected))
                    throw new InvalidOperationException($"Oracle mismatch in {kind} at ray {i}.");
                if (actual)
                    hits++;
            }

            verification.Add(new { workload = kind.ToString(), hits, rays = RayCount });
            string prefix = kind.ToString();
            measurements.Add(Measure(prefix + "/clip", RayOperations, null, () => RunClip(data)));
            measurements.Add(Measure(prefix + "/any-hit", RayOperations, null, () => RunAny(data)));
            measurements.Add(Measure(prefix + "/first-hit", RayOperations, null, () => RunFirst(data, null)));
            measurements.Add(Measure(prefix + "/dense-reference", RayOperations, null, () => RunFirst(data, oracle)));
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
            buildConfiguration = typeof(PrimitiveRayBenchmarks).Assembly
                .GetCustomAttributes(typeof(System.Reflection.AssemblyConfigurationAttribute), false)
                .OfType<System.Reflection.AssemblyConfigurationAttribute>().Single().Configuration,
            tieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation") ?? "runtime default",
            warmupPasses = 3,
            samplesPerCase = Samples,
            verification,
            memory = new
            {
                blockBytes = sizeof(ulong),
                maxBenchmarkArrayPayloadBytes = memory.LongLength * sizeof(ulong),
                processWorkingSetBytes = process.WorkingSet64,
                processPeakWorkingSetBytes = process.PeakWorkingSet64
            },
            cases = measurements
        };
        Console.WriteLine(JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    }

    internal static object Measure(string name, int operations, int? blockWorkingSetBytes, Func<long> run)
    {
        long checksum = run();
        Verify(run(), checksum);
        Verify(run(), checksum);

        var milliseconds = new double[Samples];
        var allocatedBytes = new long[Samples];
        for (int i = 0; i < Samples; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            long actual = run();
            long end = Stopwatch.GetTimestamp();
            allocatedBytes[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            milliseconds[i] = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
            Verify(actual, checksum);
        }

        double median = milliseconds.Order().ElementAt(Samples / 2);
        return new
        {
            name, operations, blockWorkingSetBytes, checksum, milliseconds, allocatedBytes,
            medianMilliseconds = median,
            medianAmortizedNanoseconds = median * 1_000_000 / operations,
            medianMillionOperationsPerSecond = operations / (median * 1000)
        };

        void Verify(long actual, long expected)
        {
            if (actual != expected)
                throw new InvalidOperationException($"Checksum changed for {name}.");
        }
    }

    private static long RegisterBitTest(ulong mask, int operations)
    {
        long hits = 0;
        for (int i = 0; i < operations; i++)
            hits += (long)((mask >> (i & 63)) & 1);
        return hits;
    }

    private static long RegisterOctantCount(SpatialBlock64 block, int operations)
    {
        long total = 0;
        for (int i = 0; i < operations; i++)
            total += block.CountOccupied(SpatialBlock64.OctantMask(i & 7));
        return total;
    }

    private static long ReadBlocks(ulong[] memory, int length, int operations, bool random)
    {
        long hits = 0;
        int mask = length - 1;
        if (random)
        {
            uint state = Seed;
            // This LCG visits every low-bit index once per power-of-two period.
            for (int i = 0; i < operations; i++)
            {
                state = KickoffFixture.Next(state);
                hits += (long)((memory[(int)state & mask] >> ((int)(state >> 26))) & 1);
            }
        }
        else
        {
            for (int i = 0; i < operations; i++)
                hits += (long)((memory[i & mask] >> ((i >> 3) & 63)) & 1);
        }

        return hits;
    }

    private static (VoxelRay Ray, DenseVoxelGrid Dense, SpatialBlock64 Block) BuildSample(RayWorkload kind, ref uint state)
    {
        int lineY = (int)(Take(ref state) * 4);
        int lineZ = (int)(Take(ref state) * 4);
        double y = lineY + Take(ref state);
        double z = lineZ + Take(ref state);
        var ray = new VoxelRay(new DomainPoint(-1 - Take(ref state), y, z), new DomainPoint(1, 0, 0), 8);
        if (kind == RayWorkload.RandomMixed)
        {
            var origin = new DomainPoint(Take(ref state) * 8 - 2, Take(ref state) * 8 - 2, Take(ref state) * 8 - 2);
            var target = new DomainPoint(Take(ref state) * 6 - 1, Take(ref state) * 6 - 1, Take(ref state) * 6 - 1);
            var direction = new DomainPoint(target.X - origin.X, target.Y - origin.Y, target.Z - origin.Z);
            ray = new VoxelRay(origin, direction == default ? new DomainPoint(1, 0, 0) : direction, 1.5);
        }

        var dense = new DenseVoxelGrid(4, 4, 4);
        SpatialBlock64 block = default;
        for (int iz = 0; iz < 4; iz++)
        for (int iy = 0; iy < 4; iy++)
        for (int ix = 0; ix < 4; ix++)
        {
            bool offLine = iy != lineY || iz != lineZ;
            bool randomFill = Take(ref state) < 0.3;
            bool occupied = kind switch
            {
                RayWorkload.Empty => false,
                RayWorkload.Full => true,
                RayWorkload.Early => offLine ? randomFill : ix == 0,
                RayWorkload.Late => offLine ? randomFill : ix == 3,
                RayWorkload.Miss => offLine && randomFill,
                _ => randomFill
            };
            dense[ix, iy, iz] = occupied;
            if (occupied)
                block = block.WithOccupied(SpatialBlock64.Index(ix, iy, iz));
        }

        return (ray, dense, block);
    }

    private static double Take(ref uint state)
    {
        state = KickoffFixture.Next(state);
        return state * (1.0 / 4_294_967_296);
    }

    private static long RunClip(RaySample[] data)
    {
        long checksum = 0;
        for (int i = 0; i < RayOperations; i++)
        {
            if (BlockRayTraversal.TryClip(data[i & (RayCount - 1)].Ray, out var interval))
                checksum = unchecked(checksum + BitConverter.DoubleToInt64Bits(interval.Enter) + 1);
        }
        return checksum;
    }

    private static long RunAny(RaySample[] data)
    {
        long hits = 0;
        for (int i = 0; i < RayOperations; i++)
        {
            var sample = data[i & (RayCount - 1)];
            if (BlockRayTraversal.AnyHit(sample.Block, sample.Ray))
                hits++;
        }
        return hits;
    }

    private static long RunFirst(RaySample[] data, DenseVoxelGrid[]? oracle)
    {
        long checksum = 0;
        for (int i = 0; i < RayOperations; i++)
        {
            int index = i & (RayCount - 1);
            var (ray, block) = data[index];
            bool found = oracle is null
                ? BlockRayTraversal.TryFirstHit(block, ray, out var hit)
                : oracle[index].TryFirstHit(ray, out hit);
            if (found)
                checksum = unchecked(checksum + BitConverter.DoubleToInt64Bits(hit.Interval.Enter)
                    + 1 + hit.Cell.X + hit.Cell.Y * 4 + hit.Cell.Z * 16);
        }
        return checksum;
    }

    private readonly record struct RaySample(VoxelRay Ray, SpatialBlock64 Block);

    private enum RayWorkload { Empty, Full, Early, Late, Miss, RandomMixed }
}
