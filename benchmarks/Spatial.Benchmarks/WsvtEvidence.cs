using System.Diagnostics;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using SpatialLab;

internal static partial class WsvtEvidence
{
    private static readonly DomainLattice Lattice = new(4, 4, 4, 4);
    private static readonly GridPoint Anchor = new(31, 31, 31);

    private sealed record Settings(int Seed, int PublicationIterations, int PointQueries, int RayQueries, int LongGapRays,
        int[] DensityBricks, int[] LocalityRegions, int[] LongGapRegions, int SustainedSeconds, int SustainedWarmupSeconds,
        int SustainedRetirementSeconds, int SustainedHz);

    public static void Run(string manifest, string job, string profile, int held)
    {
        var settings = JsonSerializer.Deserialize<Settings>(File.ReadAllText(manifest))!;
        object result = job[0] switch
        {
            'A' => Publication(settings, job, profile, held),
            'B' => PointAndStorage(settings, job, profile),
            'R' => Rays(settings, job, profile, Path.GetDirectoryName(manifest)!),
            'Q' or 'M' => Extraction(settings, job, profile),
            'E' => Sustained(settings, job, profile, held, Path.GetDirectoryName(manifest)!),
            _ => throw new ArgumentException($"Unknown WSVT workload {job}.")
        };
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Job = job, Profile = profile, Held = held, settings.Seed,
            Runtime = RuntimeInformation.FrameworkDescription, Os = RuntimeInformation.OSDescription,
            Processor = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"), ServerGc = GCSettings.IsServerGC,
            GcLatency = GCSettings.LatencyMode.ToString(), Tiered = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            Pgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO"), Result = result
        }));
    }

    private sealed class World
    {
        private readonly OccupancyWorld? _supported;
        private readonly WsvtWorld? _wide;
        public WsvtTraversal Mode { get; }
        public OccupancyView View { get; private set; }
        public bool IsWide => _wide is not null;

        public World(string profile, DomainLattice? lattice = null)
        {
            lattice ??= Lattice;
            if (profile.StartsWith("w1", StringComparison.Ordinal) || profile.StartsWith("w2", StringComparison.Ordinal))
            {
                _wide = new(lattice, profile[1] == '1' ? WsvtLayout.Contiguous : WsvtLayout.Paged, !profile.EndsWith("-base", StringComparison.Ordinal));
                View = new(_wide.Acquire());
                Mode = profile.EndsWith("-t0", StringComparison.Ordinal) ? WsvtTraversal.Direct :
                    profile.EndsWith("-t1", StringComparison.Ordinal) ? WsvtTraversal.Bricks : WsvtTraversal.Summaries;
            }
            else
            {
                _supported = new(lattice, Enum.Parse<OccupancyProfile>(profile, true));
                View = _supported.Acquire();
            }
        }

        public void Cell(GridPoint p, bool occupied)
        {
            if (_wide is { } wide) wide.StageCell(p, occupied);
            else _supported!.StageCell(p, occupied);
        }

        public void Tile(GridPoint p, int shift, OccupancyAuthority authority)
        {
            if (_wide is { } wide)
            {
                if (shift == 5) wide.StageRegion(p, authority);
                else if (shift == 2) wide.StageWord(p, WsvtWord.Uniform(authority));
                else throw new ArgumentOutOfRangeException(nameof(shift));
            }
            else if (shift == 5)
            {
                int granularity = _supported!.Profile == OccupancyProfile.Uniform ? 16 : 4;
                int depth = View.Lattice.MaxDepth - (granularity == 16 ? 4 : 2);
                for (int z = 0; z < 32; z += granularity)
                for (int y = 0; y < 32; y += granularity)
                for (int x = 0; x < 32; x += granularity)
                    _supported.StageRegion(View.Lattice.ResolveFinest(new(p.X + x, p.Y + y, p.Z + z), depth), authority);
            }
            else _supported!.StageRegion(View.Lattice.ResolveFinest(p, View.Lattice.MaxDepth - 2), authority);
        }

        public void Publish() => View = _wide is null ? _supported!.Publish() : new(_wide.Publish());
        public void Discard()
        {
            if (_wide is { } wide) wide.Discard();
            else _supported!.Discard();
        }

        public OccupancyRayResult Cast(OccupancyView view, VoxelRay ray, RayQuery query, WsvtRayTrace? trace = null,
            int? depth = null, int work = int.MaxValue) => IsWide
            ? new(((WsvtSnapshot)view.Backing).Cast(ray, query, Mode, depth, work, trace)) : view.Cast(ray, query, depth, work);

        public object PublicationShape() => View.Backing switch
        {
            WsvtSnapshot => _wide!.LastPublication,
            TreeSnapshot tree => tree.Publication,
            _ => new { View.Revision }
        };
    }

    private static object Publication(Settings settings, string job, string profile, int predecessors)
    {
        var world = new World(profile);
        GridPoint[] inputs = job switch
        {
            "A1" or "A4" or "A4-churn" or "A6-noop" or "A6-cancel" or "A6-coverage" => [default],
            "A2-brick" => Enumerable.Range(0, 64).Select(i => WsvtAddress.Local(0, i)).ToArray(),
            "A2-page" => Enumerable.Range(0, 64).Select(i => WsvtAddress.Local(i)).ToArray(),
            "A2-pages" => Enumerable.Range(0, 64).Select(i => WsvtAddress.Local((i & 7) * 64 + (i >> 3))).ToArray(),
            "A3" => Enumerable.Range(0, 64).Select(i => new GridPoint((i + 1) * 32, 0, 0)).ToArray(),
            _ when job.StartsWith("A5-", StringComparison.Ordinal) => [default],
            _ => throw new ArgumentException($"Unknown publication fixture {job}.")
        };
        int unrelated = job.StartsWith("A5-", StringComparison.Ordinal) ? int.Parse(job.AsSpan(3)) : 0;
        long constructionStart = Stopwatch.GetTimestamp();
        if (job == "A4") world.Tile(default, 5, OccupancyAuthority.Occupied);
        else world.Cell(Anchor, true);
        if (job == "A3") foreach (var p in inputs) world.Cell(new(p.X + 31, 31, 31), true);
        for (int i = 0; i < unrelated; i++) world.Cell(Scattered(i), true);
        world.Publish();
        double construction = Ms(Stopwatch.GetTimestamp() - constructionStart);

        var retained = new OccupancyView[predecessors];
        int retainedIndex = 0;
        bool expected = false;
        var update = new long[settings.PublicationIterations];
        var stage = new long[update.Length];
        var publish = new long[update.Length];
        for (int i = 0; i < 32; i++) Operate(i, null);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < update.Length; i++) Operate(i, update);
        double total = Ms(Stopwatch.GetTimestamp() - start);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
        var state = world.View.GetCell(inputs[0]);
        if ((state == PointOccupancy.Occupied) != expected) throw new InvalidOperationException($"{job} final value {state}.");
        ulong proof = 0;
        foreach (var p in inputs) proof = Fold(proof, (ulong)world.View.GetCell(p));
        foreach (var view in retained) proof = Fold(proof, (ulong)view.GetCell(inputs[0]));
        var retainedState = retained.Where(v => v.SharesPublicationWith(world.View)).Count();
        int shapeIndex = 0;
        var shape = new object[2];
        foreach (int phase in new[] { 0, 1 }) { Operate(phase, null); shape[shapeIndex++] = world.PublicationShape(); }
        return new
        {
            ConstructionMs = construction, TotalMs = total, Allocated = bytes, BytesPerEdit = (double)bytes / update.Length,
            Complete = Distribution(update), Stage = Distribution(stage), Publish = Distribution(publish), Proof = proof,
            RetainedCurrentReferences = retainedState, Shape = shape
        };

        void Operate(int i, long[]? measured)
        {
            long begin = Stopwatch.GetTimestamp();
            var before = world.View;
            bool occupied = (i & 1) == 0;
            if (job == "A6-noop") world.Cell(default, false);
            else if (job == "A6-coverage") world.Tile(default, 2, occupied ? OccupancyAuthority.Unavailable : OccupancyAuthority.Empty);
            else if (job == "A4-churn") world.Tile(default, 5, occupied ? OccupancyAuthority.Occupied : OccupancyAuthority.Empty);
            else
            {
                foreach (var p in inputs) world.Cell(p, job == "A4" ? !occupied : occupied);
                if (job == "A6-cancel") world.Discard();
            }
            long staged = Stopwatch.GetTimestamp();
            world.Publish();
            if (retained.Length != 0)
            {
                retained[retainedIndex] = before;
                retainedIndex = (retainedIndex + 1) % retained.Length;
            }
            long end = Stopwatch.GetTimestamp();
            if (measured is not null) { measured[i] = end - begin; stage[i] = staged - begin; publish[i] = end - staged; }
            expected = job == "A4" ? !occupied : job.StartsWith("A6", StringComparison.Ordinal) ? false : occupied;
        }
    }

    private static GridPoint Scattered(int i) => new(64 + (i % 128) * 32L, 160 + (i / 128) * 32L, 0);
    private static ulong Fold(ulong value, ulong next) => unchecked((value ^ next) * 1099511628211ul + 14695981039346656037ul);
    private static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

    private static object Distribution(long[] ticks)
    {
        Array.Sort(ticks);
        return new { Count = ticks.Length, P50 = At(.5), P95 = At(.95), P99 = At(.99), Max = At(1) };
        double At(double q) => ticks.Length == 0 ? 0 : Ms(ticks[(int)Math.Ceiling(q * ticks.Length) - 1]);
    }
}
