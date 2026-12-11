using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace SpatialLab;

internal sealed partial class CampaignUniformBatch(string variant)
{
    private const int Samples = 5, Warmups = 2, Rounds = 16;
    private const ulong Seed = 14695981039346656037UL;
    private readonly List<object> _results = [];
    private readonly List<string> _skips = [];
    private readonly string _writer = variant.Split('+')[0];
    private readonly string? _policy = variant.Contains('+') ? variant.Split('+')[1] : null;
    private NativeComposition? _composition;

    private readonly record struct Edit(CellAddress Address, CoverageKind Kind, ulong? Brick = null, bool Point = false);
    private sealed record Fixture(string Name, int Axis, DomainLattice Lattice, Edit[] Initial, Edit[] Change, Edit[] Restore,
        VoxelRay[] Rays, int Queries = 0, int Retained = 0, int Requests = 0, bool NativeOnly = false,
        int Rounds = CampaignUniformBatch.Rounds, int Points = 0, Observation Observation = Observation.Repeated);

    public static void Run(string group, string variant)
    {
        var sweep = new CampaignUniformBatch(variant);
        if (group == "AA")
            sweep.Main();
        else if (group == "AB")
            sweep.Interaction();
        else if (group is "AJ" or "AK" or "AL" or "AM" or "AN" or "AS")
            sweep.Compose(group, variant);
        else
            throw new ArgumentException("Unknown grouped mutation campaign.", nameof(group));
        using var process = Process.GetCurrentProcess();
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Group = group, Variant = variant, Samples, Warmups, PublicationsPerSample = Rounds, Seed,
            Runtime = RuntimeInformation.FrameworkDescription, Architecture = RuntimeInformation.ProcessArchitecture,
            ProcessPeakWorkingSetBytes = process.PeakWorkingSet64, ProcessPeakPagedBytes = process.PeakPagedMemorySize64,
            Cases = sweep._results, Skips = sweep._skips
        }, new JsonSerializerOptions { IncludeFields = true }));
    }

    private static DomainLattice Lattice(int depth) => new(depth, depth, depth, depth);
    private static Edit At(DomainLattice lattice, GridPoint cell, int depth, CoverageKind kind, bool point = false) =>
        new(lattice.ResolveFinest(cell, depth), kind, Point: point);

    private static VoxelRay[] Rays(int width) =>
    [
        new(new(-1, .5, .5), new(1, 0, 0), width + 2d),
        new(new(-1, 3.5, .5), new(1, 0, 0), width + 2d),
        new(new(31.25, .5, .5), new(1, 0, 0), 8),
        new(new(-1, .5, .5), new(1, .125, 0), width + 2d)
    ];

    private static Edit[] Fill(Edit[] empty) => empty.Select(e => e with { Kind = CoverageKind.Full }).ToArray();

    private static Fixture Tunnel(int queries = 0, int retain = 0)
    {
        var lattice = Lattice(6);
        var cuts = Enumerable.Range(0, 64).Select(x => At(lattice, new GridPoint(x, 0, 0), 6, CoverageKind.Empty)).ToArray();
        return new(queries != 0 ? "tunnel-rays" : retain != 0 ? "tunnel-held" : "thin-tunnel",
            queries != 0 ? queries : retain != 0 ? retain : 64, lattice,
            [At(lattice, default, 0, CoverageKind.Full)], cuts, Fill(cuts), Rays(64), queries, retain);
    }

    private void Main()
    {
        var baseTrace = Tunnel();
        var lattice = baseTrace.Lattice;
        foreach (int count in new[] { 1, 2, 4, 8, 16, 64, 128, 256, 1024 })
        {
            var local = Enumerable.Range(0, count).Select(i => At(lattice, new GridPoint(i & 63, i >> 6, 0), 6, CoverageKind.Empty)).ToArray();
            var scattered = Enumerable.Range(0, count).Select(i => At(lattice,
                new GridPoint((i * 19) & 63, (i * 37) & 63, ((i >> 6) * 31 + i * 17) & 63), 6, CoverageKind.Empty)).ToArray();
            Measure(baseTrace with { Name = "neighbor-sweep", Axis = count, Change = local, Restore = Fill(local) });
            Measure(baseTrace with { Name = "scatter-sweep", Axis = count, Change = scattered, Restore = Fill(scattered) });
        }
        Measure(baseTrace);
        foreach (int count in new[] { 2, 8 })
            Measure(Tunnel(retain: count));
        Edit[] cavity = [At(lattice, new GridPoint(24, 0, 0), 3, CoverageKind.Empty)];
        foreach (int rays in new[] { 0, 1, 16, 128 })
        {
            if (rays != 0)
                Measure(Tunnel(rays));
            Measure(baseTrace with { Name = "cavity-rays", Axis = rays, Change = cavity, Restore = Fill(cavity), Queries = rays, Retained = rays == 0 ? 8 : 0 });
        }
        var repeated = Enumerable.Range(0, 64).Select(i => At(lattice, default, 6,
            i % 2 == 1 ? CoverageKind.Full : CoverageKind.Empty, point: true)).ToArray();
        Measure(baseTrace with { Name = "same-cell-canceled", Change = repeated, Restore = repeated });
        Measure(CanceledMixed(baseTrace) with { Name = "canceled-mixed-backing", Axis = 128, Retained = 8 });
        var oneTile = Enumerable.Range(0, 64).Select(i => At(lattice, new GridPoint(i & 3, (i >> 2) & 3, i >> 4), 6,
            CoverageKind.Empty, point: true)).ToArray();
        Measure(baseTrace with { Name = "terminal-points", Change = oneTile, Restore = Fill(oneTile) });
        var volume = Enumerable.Range(0, 512).Select(i => At(lattice, new GridPoint(i & 7, (i >> 3) & 7, i >> 6), 6, CoverageKind.Empty)).ToArray();
        Measure(baseTrace with { Name = "coherent-volume", Axis = 512, Change = volume, Restore = Fill(volume) });
        var cross = Enumerable.Range(0, 128).Select(i => At(lattice, new GridPoint((i - 64L) * 64, 0, 0), 6, CoverageKind.Full)).ToArray();
        Measure(baseTrace with { Name = "scattered-roots", Axis = 128, Initial = [], Change = cross, Restore = cross.Select(e => e with { Kind = CoverageKind.Empty }).ToArray() });
        Edit[] mixed =
        [
            .. baseTrace.Change,
            At(lattice, default, 0, CoverageKind.Empty),
            At(lattice, default, 2, CoverageKind.Unavailable),
            At(lattice, default, 5, CoverageKind.Full),
            At(lattice, new GridPoint(1, 1, 1), 6, CoverageKind.Empty)
        ];
        Measure(baseTrace with { Name = "ordered-coarse-fine", Axis = mixed.Length, Change = mixed, Restore = baseTrace.Initial, NativeOnly = true, Retained = 2 });
        Measure(baseTrace with { Name = "coarse-retire", Axis = 1, Change = [At(lattice, default, 0, CoverageKind.Empty)], Restore = baseTrace.Initial });
        foreach (int depth in new[] { 4, 10, 20, 30 })
        {
            var configuration = Lattice(depth);
            int width = 1 << depth;
            var edit = At(configuration, new GridPoint(width - 1, 1, 0), depth, CoverageKind.Empty);
            Measure(new("single-depth", depth, configuration, [At(configuration, default, 0, CoverageKind.Full)],
                [edit], [edit with { Kind = CoverageKind.Full }],
                [new(new(width + 1, 1.5, .5), new(-1, 0, 0), 8), .. Rays(width)], Retained: 8, NativeOnly: depth > 4));
        }
        BuildCheckerboard(bricks: false);
        BuildCheckerboard(bricks: true);
    }

    private void BuildCheckerboard(bool bricks)
    {
        var lattice = Lattice(4);
        var edits = new List<Edit>();
        int stride = bricks ? 4 : 1;
        for (int z = 0; z < 16; z += stride)
        for (int y = 0; y < 16; y += stride)
        for (int x = 0; x < 16; x += stride)
        {
            var cell = new GridPoint(x, y, z);
            if (bricks)
                edits.Add(At(lattice, cell, 2, CoverageKind.Full) with { Brick = 0x69_69_69_69_69_69_69_69UL });
            else if ((x + y + z) % 2 == 0)
                edits.Add(At(lattice, cell, 4, CoverageKind.Full, point: true));
        }
        Measure(new(bricks ? "checker-bricks" : "checker-points", edits.Count, lattice, [], edits.ToArray(),
            [At(lattice, default, 0, CoverageKind.Empty)], Rays(16)));
    }

    private void Interaction()
    {
        var tunnel = Tunnel(16);
        int reads = _policy == "None" ? 0 : 2;
        Measure(tunnel with { Name = "aggregate-tunnel", Axis = reads, Requests = reads, Retained = 2 });
        Measure(CanceledMixed(tunnel) with { Name = "aggregate-canceled", Axis = reads, Requests = reads, Retained = 8 });
    }

    private static Fixture CanceledMixed(Fixture tunnel)
    {
        Edit[] staged = [.. tunnel.Change, .. tunnel.Restore];
        Edit[] initial = [.. tunnel.Initial, At(tunnel.Lattice, new GridPoint(0, 8, 0), tunnel.Lattice.MaxDepth, CoverageKind.Empty)];
        return tunnel with { Initial = initial, Change = staged, Restore = staged };
    }

    private void Measure(Fixture fixture)
    {
        if (fixture.NativeOnly && IsExplicit(_writer))
        {
            _skips.Add($"{fixture.Name}/{fixture.Axis} requires native authority at this scale or granularity");
            return;
        }
        var ns = new double[Samples];
        var bytes = new double[Samples];
        var setup = new double[Samples];
        var initStaging = new double[Samples];
        var initPublication = new double[Samples];
        var coordinator = new double[Samples];
        var setupAllocations = new double[Samples];
        var stageAllocations = new double[Samples];
        var publishAllocations = new double[Samples];
        var stage = new double[Samples];
        var publish = new double[Samples];
        var visible = new double[Samples];
        var query = new double[Samples];
        var aggregate = new double[Samples];
        var lifetime = new double[Samples];
        int rounds = fixture.Rounds;
        var tails = new long[Samples * rounds];
        ulong checksum = 0;
        AggregateWork aggregateWork = default;
        AggregateWork priming = default;
        AggregateWork verification = default;
        AggregateWork publicationMaintenance = default;
        AggregateStorage endingStorage = default;
        long coordinatorScratch = 0;
        var roots = fixture.Initial.Select(edit => edit.Address.Root).Distinct().DefaultIfEmpty(default).ToArray();
        var points = new[] { default(GridPoint), new GridPoint(0, 8, 0), new GridPoint(1, 1, 1), new GridPoint(-1, 0, 0) };
        for (int sample = -Warmups; sample < Samples; sample++)
        {
            var held = new View[fixture.Retained];
            long a0 = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            var world = new Writer(fixture, _writer);
            long constructed = Stopwatch.GetTimestamp();
            world.Apply(fixture.Initial);
            long initialStage = Stopwatch.GetTimestamp();
            world.Publish();
            long initialPublished = Stopwatch.GetTimestamp();
            priming = Attach(world, roots);
            var provider = fixture.Observation is Observation.Context or Observation.Absolute ? AggregateProvider.Create(3) : default;
            long begin = Stopwatch.GetTimestamp();
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long stageTicks = 0, publishTicks = 0, queryTicks = 0, aggregateTicks = 0, stageBytes = 0, publishBytes = 0;
            ulong hash = Seed;
            aggregateWork = default;
            verification = default;
            publicationMaintenance = default;
            for (int i = 0; i < rounds; i++)
            {
                if (held.Length != 0)
                    held[i % held.Length] = world.Current;
                long staged0 = Stopwatch.GetTimestamp(), beforeStageBytes = GC.GetAllocatedBytesForCurrentThread();
                world.Apply((i & 1) == 0 ? fixture.Change : fixture.Restore);
                long staged1 = Stopwatch.GetTimestamp(), beforePublishBytes = GC.GetAllocatedBytesForCurrentThread();
                var read = world.Publish();
                long published = Stopwatch.GetTimestamp(), afterPublishBytes = GC.GetAllocatedBytesForCurrentThread();
                for (int ray = 0; ray < fixture.Queries; ray++)
                    hash = Mix(hash, RayHash(read.Query(fixture.Rays[(i * fixture.Queries + ray) & 3], options: Options)));
                for (int point = 0; point < fixture.Points; point++)
                    hash = Mix(hash, (ulong)read.GetCell(points[(point + i) & 3]));
                long queried = Stopwatch.GetTimestamp();
                aggregateWork.Add(world.AggregateWork);
                publicationMaintenance.Add(world.PublicationMaintenance);
                if (_composition is not null && fixture.Requests > 0)
                {
                    provider = AdvanceProvider(provider, fixture.Observation, i);
                    hash = Observe(world.Sidecar!.Reader, fixture, read, held, roots, provider, i, hash, ref verification);
                }
                else
                for (int request = 0; request < fixture.Requests; request++)
                {
                    var value = world.Sidecar!.Reader.Read(new AggregateView(read.Native!), new CellAddress(default, default, 0),
                        request % 2 == 0 ? AggregateKind.Coverage : AggregateKind.Moments, out var work);
                    aggregateWork.Add(work);
                    hash = Mix(Mix(Mix(Mix(hash, (ulong)value.Occupied), (ulong)value.Unavailable), (ulong)value.MixedTiles), (ulong)value.X);
                }
                long end = Stopwatch.GetTimestamp();
                stageTicks += staged1 - staged0;
                publishTicks += published - staged1;
                queryTicks += queried - published;
                aggregateTicks += end - queried;
                stageBytes += beforePublishBytes - beforeStageBytes;
                publishBytes += afterPublishBytes - beforePublishBytes;
                if (sample >= 0)
                    tails[sample * rounds + i] = published - staged0;
            }
            long elapsed = Stopwatch.GetTimestamp() - begin;
            long allocatedAfter = GC.GetAllocatedBytesForCurrentThread();
            GC.KeepAlive(held);
            if (sample == -Warmups)
                checksum = hash;
            if (hash != checksum)
                throw new InvalidOperationException($"Timed checksum mismatch at {fixture.Name}/{fixture.Axis}.");
            if (sample < 0)
                continue;
            if (sample == Samples - 1 && _composition is not null && world.Sidecar is { } measuredSidecar)
            {
                endingStorage = measuredSidecar.Reader.Storage;
                coordinatorScratch = measuredSidecar.ScratchBytes;
            }
            ns[sample] = Ns(elapsed) / rounds;
            bytes[sample] = (allocatedAfter - allocated) / (double)rounds;
            lifetime[sample] = Ns(begin - start + elapsed) / rounds;
            setup[sample] = Ns(begin - start);
            initStaging[sample] = Ns(initialStage - constructed);
            initPublication[sample] = Ns(initialPublished - initialStage);
            coordinator[sample] = Ns(begin - initialPublished);
            setupAllocations[sample] = allocated - a0;
            stageAllocations[sample] = (double)stageBytes / rounds;
            publishAllocations[sample] = (double)publishBytes / rounds;
            stage[sample] = Ns(stageTicks) / rounds;
            publish[sample] = Ns(publishTicks) / rounds;
            visible[sample] = Ns(stageTicks + publishTicks) / rounds;
            query[sample] = fixture.Queries + fixture.Points == 0 ? 0 : Ns(queryTicks) / (rounds * (fixture.Queries + fixture.Points));
            aggregate[sample] = Ns(aggregateTicks) / rounds;
        }
        var diagnostic = Audit(fixture);
        Array.Sort(tails);
        _results.Add(new
        {
            Case = fixture.Name, fixture.Axis, Operations = rounds, Checksum = Mix(checksum, diagnostic.Parity).ToString("X16"),
            NsPerOp = ns, AllocatedBytesPerOp = bytes,
            Work = new
            {
                fixture.Lattice.MaxDepth, fixture.Queries, fixture.Points, fixture.Retained, fixture.Requests, Edits = fixture.Change.Length,
                SetupNs = setup, InitStageNs = initStaging, SetupBytes = setupAllocations, StageBytes = stageAllocations, PublishBytes = publishAllocations,
                InitPublishNs = initPublication, CoordinatorNs = coordinator,
                StageNs = stage, PublishNs = publish, EditToVisibleNs = visible, QueryNsPerRay = fixture.Points == 0 ? query : null,
                QueryNsPerProbe = query, AggregateNs = aggregate, LifetimeNs = lifetime,
                P95VisibleNs = Ns(tails[(int)Math.Ceiling(tails.Length * .95) - 1]), P99VisibleNs = Ns(tails[^1]),
                Aggregate = aggregateWork, diagnostic.Profile, diagnostic.Batch, diagnostic.Carve, diagnostic.Refill, diagnostic.TerminalRuns,
                diagnostic.RetainedIdentity, Priming = priming, ObservationWork = verification, PublicationMaintenance = publicationMaintenance,
                diagnostic.Identity, diagnostic.RayWork
            },
            Memory = new { diagnostic.Descriptors, diagnostic.Terminals, diagnostic.BackingBytes, diagnostic.SharedBytes,
                diagnostic.HistoricalBytes, diagnostic.StagingPeak, diagnostic.PublishPeak, diagnostic.ReclaimedBytes,
                CacheBytes = _composition is null ? diagnostic.CacheBytes : endingStorage.Bytes,
                endingStorage.Entries, endingStorage.IndexBytes, endingStorage.PayloadBytes, CoordinatorScratchBytes = coordinatorScratch }
        });
    }

    private sealed record Diagnostic(ulong Parity, object? Profile, UniformBatchWork Batch, UniformEditWork Carve, UniformEditWork Refill,
        long TerminalRuns, bool RetainedIdentity, long Descriptors, long Terminals, long BackingBytes, long SharedBytes,
        long HistoricalBytes, long StagingPeak, long PublishPeak, long ReclaimedBytes, long CacheBytes,
        object? Identity, object? RayWork);

    private Diagnostic Audit(Fixture fixture)
    {
        var world = new Writer(fixture, _writer);
        world.Apply(fixture.Initial);
        var before = world.Publish();
        Attach(world, fixture.Initial.Select(edit => edit.Address.Root).Distinct().DefaultIfEmpty(default).ToArray());
        var recent = new View[fixture.Retained];
        long baseline = GC.GetTotalMemory(true);
        var trace = new UniformResolveTrace();
        if (world.Grouped is { } grouped)
            grouped.Trace = trace;
        world.Apply(fixture.Change);
        long staging = GC.GetTotalMemory(false) - baseline;
        var first = world.Publish();
        var batch = world.Grouped?.LastBatch ?? default;
        long runs = world.Runs?.LastBatch.Runs ?? 0;
        long published = GC.GetTotalMemory(false) - baseline;
        object? profile = world.Grouped is null ? null : new
        {
            ResolveNs = Ns(trace.ResolveTicks), TerminalNs = Ns(trace.TerminalTicks), CondenseNs = Ns(trace.CondenseTicks),
            SummaryNs = Ns(trace.SummaryTicks), ReconstructNs = Ns(trace.ReconstructTicks), DirectoryNs = Ns(trace.DirectoryTicks)
        };
        if (world.Grouped is not null)
            world.Grouped.Trace = null;
        long firstBytes = Backing(first, [], out var descriptors, out var terminals);
        long shared = firstBytes + Backing(before, [], out _, out _) - Backing(first, [before], out _, out _);
        world.Apply(fixture.Restore);
        var restored = world.Publish();
        for (int i = 0; i < recent.Length; i++)
        {
            world.Apply(i % 2 == 0 ? fixture.Change : fixture.Restore);
            recent[i] = world.Publish();
        }
        if (fixture.Requests != 0)
        {
            var view = new AggregateView(world.Current.Native!);
            var root = new CellAddress(default, default, 0);
            world.Sidecar!.Reader.Read(view, root, AggregateKind.Coverage, out _);
            world.Sidecar.Reader.Read(view, root, AggregateKind.Moments, out _);
        }
        long history = Backing(world.Current, recent, out _, out _) - Backing(world.Current, [], out _, out _);
        ulong parity = Seed;
        foreach (var view in new[] { first, restored })
        {
            parity = Mix(Mix(parity, Fold(view.Occupied)), Fold(view.Unavailable));
            foreach (var ray in fixture.Rays)
                parity = Mix(parity, RayHash(view.Query(ray, options: Options)));
        }
        var carve = first == before ? default : first.Native?.Publication ?? default;
        var refill = restored == first ? default : restored.Native?.Publication ?? default;
        bool preserved = before == first;
        var identities = _composition is null ? null : Identity(before, first);
        var physical = _composition is null ? null : DescribeRay(first, fixture.Rays[0], Options);
        before = first = restored = default;
        long alive = GC.GetTotalMemory(true);
        Array.Clear(recent);
        long reclaimed = alive - GC.GetTotalMemory(true);
        GC.KeepAlive(world);
        return new(parity, profile, batch, carve, refill, runs, preserved, descriptors, terminals, firstBytes, shared,
            history, staging, published, reclaimed, world.Sidecar?.Reader.Storage.Bytes ?? 0, identities, physical);
    }

    private static long Backing(View view, View[] previous, out long descriptors, out long terminals)
    {
        if (view.Native is { } native)
        {
            var memory = new UniformAccounting();
            native.Account(memory);
            descriptors = memory.Descriptors;
            terminals = memory.Terminals;
            foreach (var prior in previous)
                prior.Native!.Account(memory);
            return memory.AccountedBytes;
        }
        var backing = new SnapshotAccounting();
        view.Tree!.Account(backing);
        descriptors = view.Tree.Memory.Nodes;
        terminals = view.Tree.Memory.ResidentBricks + view.Tree.Memory.NonresidentBricks;
        foreach (var prior in previous)
            prior.Tree!.Account(backing);
        return backing.ReservedBytes + backing.GroupHeaderEstimateBytes + backing.PageObjectEstimateBytes;
    }

    private static double Ns(long ticks) => ticks * (1_000_000_000.0 / Stopwatch.Frequency);
    private static ulong Mix(ulong first, ulong next) => (first ^ next) * 1099511628211UL;
    private static ulong Fold(BigInteger value)
    {
        ulong hash = Seed;
        foreach (byte part in value.ToByteArray())
            hash = Mix(hash, part);
        return hash;
    }

    private static ulong RayHash(BrickRayResult ray)
    {
        ulong hash = (ulong)ray.Proof | ((ulong)ray.Stop << 8) | ((ulong)ray.EarlierGap << 16);
        return ray.Candidate is { } h ? Mix(Mix(Mix(Mix(Mix(hash, (ulong)h.Cell.X), (ulong)h.Cell.Y), (ulong)h.Cell.Z),
            BitConverter.DoubleToUInt64Bits(h.Interval.Enter)), BitConverter.DoubleToUInt64Bits(h.Interval.Exit)) : hash;
    }

    private readonly record struct View(UniformSnapshot? Native, TreeSnapshot? Tree)
    {
        public BigInteger Occupied => Native?.OccupiedCells ?? Tree!.Memory.OccupiedVoxels;
        public BigInteger Unavailable => Native?.UnavailableCells ?? Tree!.Memory.NonresidentBricks * 64L;
        public PointOccupancy GetCell(GridPoint point) => Native?.GetCell(point) ?? Tree!.GetCell(point);
        public BrickRayResult Query(VoxelRay ray, RayQuery query = RayQuery.Closest, RayOptions options = RayOptions.Scalar,
            int? cap = null, int budget = int.MaxValue, TreeRayTrace? trace = null) =>
            Native?.Query(ray, query, cap, budget, trace, options) ?? TreeRayTraversal.Query(Tree!, ray, query, cap, budget, trace, options);
    }

    private sealed class Writer
    {
        private readonly DomainLattice _lattice;
        private readonly UniformBrickGrid? _eager;
        private readonly HierarchicalBrickGrid? _tree;
        public UniformTerminalRuns? Runs { get; }
        public BatchedUniformBrickGrid? Grouped { get; }
        public AggregateMaintenance? Sidecar { get; private set; }
        public AggregateWork AggregateWork { get; private set; }
        public AggregateWork PublicationMaintenance { get; private set; }
        public View Current => new(_eager?.Published ?? Runs?.Published ?? Grouped?.Published, _tree?.Published);

        public Writer(Fixture fixture, string mode)
        {
            _lattice = fixture.Lattice;
            bool directPoints = mode is "OverlayCompactDirectMaskSummary" or "OverlayPackedDirectMaskSummary";
            if (directPoints)
                mode = mode.Replace("Direct", "", StringComparison.Ordinal);
            var layout = mode.StartsWith("Split", StringComparison.Ordinal) ? UniformLayout.Split : UniformLayout.Overlay;
            if (IsExplicit(mode))
                _tree = new(_lattice, mode == "OctreeIncremental" ? TreeLayout.Octree : TreeLayout.Wide64, incremental: true,
                    pages: mode switch
                    {
                        "WidePagesFlat" or "WidePagesHash256" => TreePageMode.TwoLevels,
                        "WideSoa" => TreePageMode.ParentPackedPoints,
                        "WideCompressedSoa" => TreePageMode.ParentCompressedSingle,
                        _ => TreePageMode.None
                    },
                    directory: mode == "WidePagesHash256" ? RootDirectoryMode.Hash256 : RootDirectoryMode.Flat);
            else if (mode.EndsWith("Eager", StringComparison.Ordinal))
                _eager = new(_lattice, layout);
            else if (mode.EndsWith("Runs", StringComparison.Ordinal))
                Runs = new(_lattice, layout);
            else
                Grouped = new(_lattice, layout, reuseScratch: !mode.EndsWith("Transient", StringComparison.Ordinal),
                    maskSummaries: mode.EndsWith("MaskSummary", StringComparison.Ordinal), backing: mode switch
                    {
                        "OverlayCompact" or "OverlayCompactMaskSummary" or "SplitCompactMaskSummary" => UniformBacking.CompactBranches,
                        "OverlayPacked" or "OverlayPackedMaskSummary" or "SplitPackedMaskSummary" => UniformBacking.PackedTerminals,
                        _ => UniformBacking.Slots
                    }, directPoints: directPoints);
        }

        public AggregateWork Attach(string? choice, AggregateIdentity identity = AggregateIdentity.Backing, int capacity = 1024, GridPoint[]? roots = null)
        {
            if (choice is null or "None")
                return default;
            var policy = Enum.Parse<AggregatePolicy>(choice);
            Sidecar = Grouped is { } grouped ? new(grouped, policy, identity, capacity)
                : new(_eager!, policy, identity, capacity);
            return Sidecar.Prime(roots ?? [default]);
        }

        public void Apply(ReadOnlySpan<Edit> edits)
        {
            foreach (var edit in edits)
            {
                if (Sidecar is not null)
                {
                    if (edit.Brick is { } word)
                        Sidecar.SetBrick(BrickCoordinates.OfCell(_lattice.GetFinestBounds(edit.Address).Min), new(word));
                    else
                        Sidecar.SetRegion(edit.Address, edit.Kind);
                    continue;
                }
                if (_tree is not null)
                {
                    ApplyExplicit(edit);
                    continue;
                }
                if (edit.Brick is { } mask)
                {
                    var brick = BrickCoordinates.OfCell(_lattice.GetFinestBounds(edit.Address).Min);
                    if (_eager is not null) _eager.SetBrick(brick, new(mask));
                    else if (Runs is not null) Runs.SetBrick(brick, new(mask));
                    else Grouped!.SetBrick(brick, new(mask));
                }
                else if (edit.Point)
                {
                    var cell = _lattice.GetFinestBounds(edit.Address).Min;
                    bool occupied = edit.Kind == CoverageKind.Full;
                    if (_eager is not null) _eager.SetCell(cell, occupied);
                    else if (Runs is not null) Runs.SetCell(cell, occupied);
                    else Grouped!.SetCell(cell, occupied);
                }
                else if (_eager is not null) _eager.SetRegion(edit.Address, edit.Kind);
                else if (Runs is not null) Runs.SetRegion(edit.Address, edit.Kind);
                else Grouped!.SetRegion(edit.Address, edit.Kind);
            }
        }

        private void ApplyExplicit(Edit edit)
        {
            var bounds = _lattice.GetFinestBounds(edit.Address);
            if (edit.Brick is { } mask)
            {
                _tree!.SetBrick(BrickCoordinates.OfCell(bounds.Min), new(mask));
                return;
            }
            long stride = _lattice.MaxDepth - edit.Address.Depth >= 2 ? 4 : 1;
            bool filled = edit.Kind == CoverageKind.Full;
            for (long z = bounds.Min.Z; z < bounds.Max.Z; z += stride)
            for (long y = bounds.Min.Y; y < bounds.Max.Y; y += stride)
            for (long x = bounds.Min.X; x < bounds.Max.X; x += stride)
            {
                var cell = new GridPoint(x, y, z);
                if (stride == 1)
                    _tree!.SetCell(cell, filled);
                else if (edit.Kind == CoverageKind.Unavailable)
                    _tree!.SetNonresident(BrickCoordinates.OfCell(cell));
                else
                    _tree!.SetBrick(BrickCoordinates.OfCell(cell), new(filled ? ulong.MaxValue : 0));
            }
        }

        public View Publish()
        {
            if (Sidecar is { } sidecar)
            {
                var view = sidecar.Publish(out var stage, out var publish);
                PublicationMaintenance = publish;
                stage.Add(publish);
                AggregateWork = stage;
                return new(view.Native, null);
            }
            return new(_eager?.Publish() ?? Runs?.Publish() ?? Grouped?.Publish(), _tree?.Publish());
        }
    }
}
