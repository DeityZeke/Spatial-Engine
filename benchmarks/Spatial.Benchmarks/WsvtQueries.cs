using System.Diagnostics;
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Text.Json;
using SpatialLab;

internal static partial class WsvtEvidence
{
    private static object PointAndStorage(Settings settings, string job, string profile)
    {
        if (job == "B-sandbox-history") return HistoricalBacking(profile);
        var random = new Random(settings.Seed);
        int regions = job.StartsWith("B1", StringComparison.Ordinal) ? 1 : job.StartsWith("B3", StringComparison.Ordinal) ? 64 : 32;
        int density = job.StartsWith("B3-", StringComparison.Ordinal) && int.TryParse(job.AsSpan(3), out int selected) ? selected : 8;
        if (job.StartsWith("B2-", StringComparison.Ordinal) || job.StartsWith("B6-", StringComparison.Ordinal)) regions = int.Parse(job.AsSpan(3));
        int queryRegions = job.StartsWith("B6", StringComparison.Ordinal) ? 1 : regions;
        var points = new GridPoint[settings.PointQueries];
        for (int i = 0; i < points.Length; i++)
        {
            var anchor = Scattered(random.Next(queryRegions));
            points[i] = job == "B1-coherent" ? Add(anchor, WsvtAddress.Local(i >> 6 & 511, i & 63)) :
                job == "B-sandbox" ? new(random.Next(-32, 32), random.Next(-8, 16), random.Next(-32, 32)) :
                Add(anchor, new(random.Next(32), random.Next(32), random.Next(32)));
        }

        WarmManaged(profile);
        long before = GC.GetTotalMemory(true);
        long start = Stopwatch.GetTimestamp();
        var view = Build();
        double construction = Ms(Stopwatch.GetTimestamp() - start);
        long managed = GC.GetTotalMemory(true) - before;
        var storage = Storage([view]);
        _ = Read();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        var timings = new long[5];
        ulong proof = 0;
        for (int trial = 0; trial < timings.Length; trial++)
        {
            start = Stopwatch.GetTimestamp();
            proof = Read();
            timings[trial] = Stopwatch.GetTimestamp() - start;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        return new
        {
            ConstructionMs = construction, ManagedLive = managed, Regions = regions, DensityBricks = density,
            Samples = points.Length, Batch = Distribution(timings), Storage = storage, Proof = proof,
            Allocated = allocated
        };

        [MethodImpl(MethodImplOptions.NoInlining)]
        OccupancyView Build()
        {
            var world = new World(profile);
            if (job == "B-sandbox")
            {
                for (int z = -32; z < 32; z++)
                for (int x = -32; x < 32; x++)
                for (int y = -8; y < 24; y++)
                {
                    var p = new GridPoint(x, y, z);
                    if (SandboxWorld.Seed(p)) world.Cell(p, true);
                }
            }
            else for (int i = 0; i < regions; i++)
            {
                var anchor = Scattered(i);
                if (job == "B5-empty") continue;
                if (job == "B5-full") { world.Tile(anchor, 5, OccupancyAuthority.Occupied); continue; }
                int count = job.StartsWith("B4", StringComparison.Ordinal) ? 64 : density;
                for (int j = 0; j < count; j++)
                {
                    GridPoint offset = job switch
                    {
                        "B4-cluster" => WsvtAddress.Local(0, j),
                        "B4-surface" => new(j & 7, 0, j >> 3),
                        "B4-isolated" => WsvtAddress.Local(j * 37 & 511, 0),
                        _ => WsvtAddress.Local(j * 37 & 511, 0)
                    };
                    if (job is "B3-coverage" or "B5-coverage" && (j & 3) == 0)
                        world.Tile(Add(anchor, offset), 2, OccupancyAuthority.Unavailable);
                    else world.Cell(Add(anchor, offset), true);
                }
            }
            world.Publish();
            return world.View;
        }

        ulong Read()
        {
            ulong hash = 0;
            foreach (var point in points) hash = Fold(hash, (ulong)view.GetCell(point));
            return hash;
        }
    }

    private static object HistoricalBacking(string profile)
    {
        const int replicas = 32, predecessors = 8;
        WarmManaged(profile);
        _ = Replica(profile, new OccupancyView[predecessors]);
        var current = new OccupancyView[replicas];
        var old = new OccupancyView[replicas * predecessors];
        long before = GC.GetTotalMemory(true);
        for (int i = 0; i < replicas; i++) current[i] = Replica(profile, old.AsSpan(i * predecessors, predecessors));
        object recordedHistory = Storage([current[0], .. old.AsSpan(0, predecessors)]);
        object recordedCurrent = Storage([current[0]]);
        long withHistory = GC.GetTotalMemory(true) - before;
        Array.Clear(old);
        long managedLive = GC.GetTotalMemory(true) - before;
        ulong proof = Fold(0, (ulong)current[0].GetCell(SandboxWorld.LocalEdit));
        Array.Clear(current);
        long released = GC.GetTotalMemory(true) - before;
        GC.KeepAlive(old);
        GC.KeepAlive(current);
        return new
        {
            Replicas = replicas, Predecessors = predecessors, ManagedLive = managedLive / replicas,
            ManagedHistoryIncrement = (withHistory - managedLive) / replicas, ManagedAfterRelease = released,
            AccountedLive = recordedCurrent, AccountedWithHistory = recordedHistory, Proof = proof
        };

        [MethodImpl(MethodImplOptions.NoInlining)]
        static OccupancyView Replica(string selected, Span<OccupancyView> history)
        {
            var world = new SandboxWorld(new(64, 32, 64), Layout(selected));
            for (int i = 0; i < 60; i++)
            {
                if (i >= 60 - history.Length) history[i - 60 + history.Length] = world.View;
                ReplayEdit(world, i);
            }
            return world.View;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void WarmManaged(string profile)
    {
        var world = new World(profile);
        world.Cell(default, true);
        world.Publish();
        _ = world.View.GetCell(default);
    }

    private static object Storage(ReadOnlySpan<OccupancyView> views)
    {
        if (views[0].Backing is WsvtSnapshot)
        {
            var snapshots = new WsvtSnapshot[views.Length];
            for (int i = 0; i < views.Length; i++) snapshots[i] = (WsvtSnapshot)views[i].Backing;
            var work = WsvtSnapshot.Measure(snapshots);
            return new { work.Regions, work.Units, work.Tables, work.Summaries, work.AuthorityBytes, work.CoverageBytes, work.DirectoryBytes, work.RawBytes };
        }
        var accounting = new SnapshotAccounting();
        var uniform = new UniformAccounting();
        foreach (var view in views)
            switch (view.Backing)
            {
                case TreeSnapshot tree: tree.Account(accounting); break;
                case BrickGridSnapshot lean: lean.Account(accounting); break;
                case UniformSnapshot flat: flat.Account(uniform); break;
            }
        return new { RawBytes = accounting.ReservedBytes, accounting.Pages, accounting.NodeBytes, accounting.TerminalBytes,
            accounting.DirectoryReservedBytes, Uniform = uniform };
    }

    private sealed record InputRay(VoxelRay Ray, RayQuery Query, int? Depth, int Work, long Revision,
        RayProof Proof, QueryStop Stop, GridPoint? Cell);

    private static object Rays(Settings settings, string job, string profile, string fixtureDirectory)
    {
        var world = new World(profile);
        var random = new Random(settings.Seed);
        InputRay[]? captured = null;
        int gap = job.StartsWith("R4-", StringComparison.Ordinal) ? int.Parse(job.AsSpan(3)) : 0;
        long start = Stopwatch.GetTimestamp();
        OccupancyView view;
        VoxelRay[] rays;
        if (job == "R7")
        {
            captured = ReadSandboxRays(fixtureDirectory);
            if (captured.Length != settings.RayQueries || captured.Any(r => r.Revision != 1)) throw new InvalidOperationException("Capture requires the initial ordinary replay revision.");
            view = new SandboxWorld(new(64, 32, 64), Layout(profile)).View;
            if (profile == "lean")
            {
                foreach (var p in SandboxCells()) if (SandboxWorld.Seed(p)) world.Cell(p, true);
                world.Publish();
                view = world.View;
            }
            rays = captured.Select(r => r.Ray).ToArray();
        }
        else
        {
            rays = new VoxelRay[gap == 0 ? settings.RayQueries : settings.LongGapRays];
            int worlds = job.StartsWith("R5", StringComparison.Ordinal) ? 64 : 1;
            if (gap != 0)
            {
                world.Cell(default, true);
                world.Cell(new(gap * 32L, 1, 1), true);
            }
            else for (int resident = 0; resident < worlds; resident++)
            {
                var origin = new GridPoint(resident * 32L, 0, 0);
                switch (job)
                {
                    case "R1": world.Cell(new(3, 2, 2), true); world.Cell(new(29, 29, 29), true); break;
                    case "R2": world.Cell(new(79, 2, 2), true); world.Cell(new(0, 5, 5), true); break;
                    case "R3":
                        for (int z = 0; z < 32; z++)
                        for (int y = 0; y < 32; y++)
                        for (int x = 0; x < 32; x++) if (((x + y + z) & 3) != 0) world.Cell(new(x, y, z), true);
                        break;
                    case "R6": world.Tile(default, 2, OccupancyAuthority.Unavailable); world.Cell(new(18, 2, 2), true); break;
                    default:
                        for (int i = 0; i < 64; i++) world.Cell(Add(origin, WsvtAddress.Local(i * 7, i)), true);
                        break;
                }
            }
            world.Publish();
            view = world.View;
            for (int i = 0; i < rays.Length; i++)
            {
                int lane = i & 1;
                rays[i] = gap != 0 ? new(new(1.5, 1.5 + lane, 1.5), new(1, 0, 0), gap * 32 + 8) : job switch
                {
                    "R1" => new(new(random.NextDouble(), 2.5 + lane, 2.5), new(1, 0, 0), 7),
                    "R2" => new(new(-.25, 2.5 + lane, 2.5), new(1, 0, 0), 96),
                    "R3" => new(new(-.25, random.Next(12) + .25, random.Next(12) + .5), new(1, .27, .39), 35),
                    "R6" => new(new(-.25, 2.5 + lane, 2.5), new(1, 0, 0), 32),
                    _ => new(new((i / 128) * 32 + .5, random.Next(16) + .5, random.Next(16) + .5), new(1, .12, .03), 31)
                };
            }
            if (job == "R5-shuffled") random.Shuffle(rays);
        }
        double construction = Ms(Stopwatch.GetTimestamp() - start);
        if (captured is not null)
            for (int i = 0; i < rays.Length; i++)
            {
                var expected = captured[i];
                var actual = world.Cast(view, rays[i], expected.Query, depth: expected.Depth, work: expected.Work);
                if (actual.Proof != expected.Proof || actual.Stop != expected.Stop || actual.Candidate?.Cell != expected.Cell)
                    throw new InvalidOperationException($"Sandbox ray {i} disagrees with the frozen host proof.");
            }
        _ = Walk(null);
        var passes = new long[5];
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        ulong proof = 0;
        for (int i = 0; i < passes.Length; i++)
        {
            start = Stopwatch.GetTimestamp();
            proof = Walk(null);
            passes[i] = Stopwatch.GetTimestamp() - start;
        }
        long allocated = GC.GetAllocatedBytesForCurrentThread() - bytes;
        var trace = new WsvtRayTrace();
        if (world.IsWide) _ = Walk(trace);
        return new
        {
            ConstructionMs = construction, Samples = rays.Length, Batch = Distribution(passes), Allocated = allocated, Proof = proof,
            Trace = world.IsWide ? new { trace.Regions, trace.RegionRejects, trace.Pages, trace.PageRejects, trace.Bricks,
                trace.BrickRejects, trace.FineCells, trace.UnknownCells, trace.Hits, trace.Charged } : null
        };

        ulong Walk(WsvtRayTrace? counters)
        {
            ulong hash = 0;
            for (int i = 0; i < rays.Length; i++)
            {
                var input = captured?[i];
                var result = world.Cast(view, rays[i], RayQuery.Closest, counters, input?.Depth, input?.Work ?? int.MaxValue);
                hash = Fold(hash, (ulong)result.Proof | ((ulong)result.Stop << 8));
                if (result.Candidate is { } occupied)
                {
                    hash = Fold(hash, unchecked((ulong)occupied.Cell.X));
                    hash = Fold(hash, unchecked((ulong)occupied.Cell.Y));
                    hash = Fold(hash, unchecked((ulong)occupied.Cell.Z));
                    hash = Fold(hash, BitConverter.DoubleToUInt64Bits(occupied.Interval.Enter));
                }
            }
            return hash;
        }
    }

    private static WsvtLayout? Layout(string profile) => profile.StartsWith("w1", StringComparison.Ordinal) ? WsvtLayout.Contiguous :
        profile.StartsWith("w2", StringComparison.Ordinal) ? WsvtLayout.Paged : null;

    private static InputRay[] ReadSandboxRays(string fixtureDirectory)
    {
        var path = Path.Combine(fixtureDirectory, "wsvt.0-sandbox-rays.json.gz");
        using var compressed = File.OpenRead(path);
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        return JsonSerializer.Deserialize<InputRay[]>(gzip)!;
    }

    private static GridPoint Add(GridPoint a, GridPoint b) => SandboxWorld.Add(a, b);

    private static IEnumerable<GridPoint> SandboxCells()
    {
        for (int z = -32; z < 32; z++)
        for (int x = -32; x < 32; x++)
        for (int y = -8; y < 24; y++) yield return new(x, y, z);
    }
}
