using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpatialLab;

internal enum KernelProfile { Idle, ReadHeavy, Local, Distributed, Mixed, Observed, Application }

internal readonly record struct KernelSettings(KernelProfile Profile, int Readers, int Batches, int Roots, int Demand, int Held, int Hz);

internal sealed partial class Campaign
{
    public static void RunNativeKernel(string variant, KernelSettings settings) => RunKernel(variant, settings,
        ParseTraversal(variant["NativePacked+".Length..]), lattice => new KernelWriter(new BatchedUniformBrickGrid(lattice,
            UniformLayout.Overlay, maskSummaries: true, backing: UniformBacking.PackedTerminals, directPoints: true)));

    private static void RunKernel(string variant, KernelSettings settings, RayOptions options, Func<DomainLattice, KernelWriter> create)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.Readers, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Readers, 8);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.Batches, 16);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Batches, 65_536);
        ArgumentOutOfRangeException.ThrowIfNegative(settings.Demand);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Demand, 256);
        ArgumentOutOfRangeException.ThrowIfNegative(settings.Held);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Held, 16);
        ArgumentOutOfRangeException.ThrowIfLessThan(settings.Roots, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Roots, 4096);
        ArgumentOutOfRangeException.ThrowIfNegative(settings.Hz);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(settings.Hz, 120);

        var lattice = SubtreeFixture.Lattice();
        var initial = new List<LabEdit>(SubtreeFixture.Edits(PrefixDistribution.Single));
        for (int root = 1; root <= settings.Roots; root++)
        {
            var origin = RootCell(root);
            for (int stop = 0; stop < 4; stop++)
                initial.Add(Occupy(origin.X + stop * 4, origin.Y, stop * 4));
        }
        var initialEdits = initial.ToArray();
        LabEdit[] local = [Occupy(1, 0, 0), Occupy(5, 0, 0), Occupy(17, 0, 0), Occupy(65, 0, 0)];
        LabEdit[] remote = [Occupy(-4096, 32, 0), Occupy(-8192, 32, 0), Occupy(-12288, 32, 0), Occupy(-16384, 32, 0)];
        LabEdit[] additions = settings.Profile switch
        {
            KernelProfile.Local or KernelProfile.ReadHeavy => local, KernelProfile.Distributed => remote,
            KernelProfile.Mixed or KernelProfile.Observed or KernelProfile.Application => [.. local, .. remote], _ => []
        };
        var removals = additions.Select(edit => edit with { Kind = LabEditKind.Clear }).ToArray();
        var requests = Requests(settings, lattice);
        var expected = new ulong[2][];
        var reference = new LabReference();
        reference.Apply(initialEdits);
        expected[0] = requests.Select(request => request.Expect(reference, lattice)).ToArray();
        reference.Apply(additions);
        expected[1] = requests.Select(request => request.Expect(reference, lattice)).ToArray();

        GC.Collect();
        long beforeLive = GC.GetTotalMemory(true);
        long beforeInit = GC.GetTotalAllocatedBytes(true);
        long construction = Stopwatch.GetTimestamp();
        var writer = create(lattice);
        if (settings.Profile == KernelProfile.Observed && writer.Current.Native is null)
            throw new ArgumentException("The observed kernel profile uses the native aggregate reader.", nameof(settings));
        var observations = settings.Profile == KernelProfile.Observed ? new AggregateReader(AggregateIdentity.Backing, 256) : null;
        writer.Apply(initialEdits);
        writer.Publish();
        long initializationTicks = Stopwatch.GetTimestamp() - construction;
        long initializationBytes = GC.GetTotalAllocatedBytes(true) - beforeInit;
        long firstRevision = writer.Current.Revision;
        var held = new KernelView[settings.Held];
        int publicationCount = additions.Length == 0 ? 0 : settings.Hz != 0 ? 90
            : Math.Max(1, settings.Batches / (settings.Profile == KernelProfile.ReadHeavy ? 128 : 4));
        var stage = new long[publicationCount];
        var publish = new long[publicationCount];
        var cycle = new long[publicationCount];
        var publicationDelay = new long[settings.Hz != 0 ? publicationCount : 0];
        var memorySamples = new List<KernelMemorySample>(5);
        var checks = new ReaderBatch[settings.Readers][];
        using var begin = new ManualResetEventSlim();
        using var ready = new CountdownEvent(settings.Readers);
        var readers = new Task[settings.Readers];
        for (int reader = 0; reader < settings.Readers; reader++)
        {
            int lane = reader;
            var rows = checks[reader] = new ReaderBatch[settings.Batches];
            readers[reader] = Task.Factory.StartNew(() =>
            {
                ready.Signal();
                begin.Wait();
                for (int batch = 0; batch < rows.Length; batch++)
                {
                    int startIndex = (batch + lane * 17) & (requests.Length - 1);
                    long start = Stopwatch.GetTimestamp();
                    var current = writer.Current;
                    long acquired = Stopwatch.GetTimestamp();
                    ulong hash = 14695981039346656037UL;
                    long single = 0;
                    if (settings.Demand != 0)
                    {
                        hash = Mix(hash, requests[startIndex].Read(current, options, observations));
                        single = Stopwatch.GetTimestamp() - acquired;
                        for (int i = 1; i < settings.Demand; i++)
                            hash = Mix(hash, requests[(startIndex + i) & (requests.Length - 1)].Read(current, options, observations));
                    }
                    rows[batch] = new(current.Revision, hash, acquired - start, single, Stopwatch.GetTimestamp() - acquired);
                }
            }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        }

        using var process = Process.GetCurrentProcess();
        ready.Wait();
        var cpuStart = process.TotalProcessorTime;
        long beforeAllocated = GC.GetTotalAllocatedBytes(true);
        var collections = Enumerable.Range(0, GC.MaxGeneration + 1).Select(GC.CollectionCount).ToArray();
        var gcPause = GC.GetTotalPauseDuration();
        long elapsedStart = Stopwatch.GetTimestamp();
        long writerAllocated = GC.GetAllocatedBytesForCurrentThread();
        begin.Set();
        int deadlineMisses = 0;
        long period = settings.Hz == 0 ? 0 : Stopwatch.Frequency / settings.Hz;
        for (int i = 0; i < publicationCount; i++)
        {
            long scheduled = elapsedStart + i * period;
            if (period != 0)
                AwaitDeadline(scheduled);
            if (held.Length > 0)
                held[i % held.Length] = writer.Current;
            long start = Stopwatch.GetTimestamp();
            writer.Apply((i & 1) == 0 ? additions : removals);
            long staged = Stopwatch.GetTimestamp();
            writer.Publish();
            long visible = Stopwatch.GetTimestamp();
            stage[i] = staged - start;
            publish[i] = visible - staged;
            cycle[i] = visible - start;
            if (period != 0)
            {
                publicationDelay[i] = visible - scheduled;
                if (publicationDelay[i] > period)
                    deadlineMisses++;
            }
            if (i % Math.Max(1, publicationCount / 4) == 0 || i == publicationCount - 1)
                memorySamples.Add(new(i + 1, ToNs(visible - elapsedStart) / 1e6, GC.GetTotalMemory(false) - beforeLive,
                    GC.GetTotalAllocatedBytes(false) - beforeAllocated));
        }
        long writeAllocated = GC.GetAllocatedBytesForCurrentThread() - writerAllocated;
        Task.WaitAll(readers);
        long elapsed = Stopwatch.GetTimestamp() - elapsedStart;
        double cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        var pause = GC.GetTotalPauseDuration() - gcPause;
        long allocated = GC.GetTotalAllocatedBytes(true) - beforeAllocated;
        int[] duringCollections = collections.Select((count, generation) => GC.CollectionCount(generation) - count).ToArray();

        long finalRevision = writer.Current.Revision;
        Check(finalRevision == firstRevision + publicationCount, "integrated writer revision sequence");
        ulong verified = CheckReaders(checks, settings, requests.Length, expected, firstRevision, finalRevision);
        var retired = CheckHeld(held, requests, expected, firstRevision, options, observations);
        process.Refresh();
        long working = process.PeakWorkingSet64;
        var (backing, retained) = AccountHistory(writer.Current, held);
        long managedHeld = GC.GetTotalMemory(true) - beforeLive;
        Array.Clear(held);
        long managedReleased = GC.GetTotalMemory(true) - beforeLive;
        double seconds = elapsed / (double)Stopwatch.Frequency;
        long operations = settings.Readers * (long)settings.Batches * settings.Demand;
        var output = new
        {
            Variant = variant, Settings = settings, Options = options, Runtime = RuntimeInformation.FrameworkDescription,
            TieredCompilation = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
            TieredPGO = Environment.GetEnvironmentVariable("DOTNET_TieredPGO"),
            Operations = operations, Publications = publicationCount, OracleHash = Hex(verified),
            Seconds = seconds, CpuMs = cpuMs, QueriesPerSecond = operations / seconds,
            PublicationsPerSecond = publicationCount / seconds, DeadlineMisses = deadlineMisses,
            InitMs = ToNs(initializationTicks) / 1e6, InitBytes = initializationBytes,
            Stage = Percentiles(stage), Publish = Percentiles(publish), EditToVisible = Percentiles(cycle),
            ScheduledToVisible = Percentiles(publicationDelay), WriterKernelMs = ToNs(cycle.Sum()) / 1e6,
            ReaderKernelMs = ToNs(checks.Sum(rows => rows.Sum(batch => batch.Query + batch.Acquire))) / 1e6,
            Acquire = Percentiles(checks.SelectMany(rows => rows.Select(batch => batch.Acquire))),
            SampledFirstRequest = Percentiles(checks.SelectMany(rows => rows.Select(batch => batch.Single))),
            Batch = Percentiles(checks.SelectMany(rows => rows.Select(batch => batch.Query))),
            FirstBatchNs = checks.Select(rows => ToNs(rows[0].Query)).ToArray(),
            EarlyBatch = Percentiles(checks.SelectMany(rows => rows.Take(rows.Length / 4).Select(batch => batch.Query))),
            LateBatch = Percentiles(checks.SelectMany(rows => rows.Skip(rows.Length * 3 / 4).Select(batch => batch.Query))),
            ReaderRevisionSpan = checks.Select(rows => new { First = rows[0].Revision, Last = rows[^1].Revision }).ToArray(),
            AllocatedBytes = allocated, WriterAllocatedBytes = writeAllocated, WriterScratchBytes = writer.ScratchBytes,
            CurrentBackingBytes = backing, AdditionalHistoryBytes = retained, ManagedWithHistoryBytes = managedHeld,
            ManagedAfterReleaseBytes = managedReleased, PeakWorkingSetBytes = working, Collections = duringCollections,
            RetiredSnapshotCollected = retired is null ? (bool?)null : !retired.IsAlive,
            GcPauseMs = pause.TotalMilliseconds, AggregateStorage = observations?.Storage, MemorySamples = memorySamples
        };
        Console.WriteLine(JsonSerializer.Serialize(output, new JsonSerializerOptions { Converters = { new JsonStringEnumConverter() } }));
    }

    private static void AwaitDeadline(long scheduled)
    {
        while (Stopwatch.GetTimestamp() < scheduled)
        {
            if (scheduled - Stopwatch.GetTimestamp() > Stopwatch.Frequency / 500)
                Thread.Sleep(1);
            else
                Thread.SpinWait(64);
        }
    }

    private static ulong CheckReaders(ReaderBatch[][] checks, KernelSettings settings, int capacity, ulong[][] expected,
        long firstRevision, long finalRevision)
    {
        for (int reader = 0; reader < checks.Length; reader++)
        {
            long prior = firstRevision;
            for (int batch = 0; batch < checks[reader].Length; batch++)
            {
                var row = checks[reader][batch];
                Check(row.Revision >= prior && row.Revision <= finalRevision, "atomic integrated reader acquisition");
                int state = (int)((row.Revision - firstRevision) & 1);
                int start = (batch + reader * 17) & (capacity - 1);
                ulong hash = 14695981039346656037UL;
                for (int i = 0; i < settings.Demand; i++)
                    hash = Mix(hash, expected[state][(start + i) & (capacity - 1)]);
                Check(row.Hash == hash, $"integrated reader {reader} batch {batch} revision {row.Revision}");
                prior = row.Revision;
            }
        }
        // This fingerprint must be independent of which publications readers saw while racing the writer.
        return expected.SelectMany(row => row).Aggregate(14695981039346656037UL, Mix);
    }

    private static object Percentiles(IEnumerable<long> values)
    {
        long[] sorted = values.Order().ToArray();
        return new { Count = sorted.Length, MedianNs = At(.5), P95Ns = At(.95), P99Ns = At(.99), MaxNs = At(1) };
        double At(double fraction) => sorted.Length == 0 ? 0 : ToNs(sorted[(int)Math.Ceiling(fraction * sorted.Length) - 1]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference? CheckHeld(KernelView[] held, KernelRequest[] requests, ulong[][] expected, long firstRevision,
        RayOptions options, AggregateReader? observations)
    {
        WeakReference? retired = null;
        foreach (var view in held)
        {
            if (view.Owner is not { } owner)
                continue;
            retired ??= new(owner);
            int state = (int)((view.Revision - firstRevision) & 1);
            for (int i = 0; i < requests.Length; i++)
                Check(requests[i].Read(view, options, observations) == expected[state][i], "integrated retained view");
        }
        return retired;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (long Current, long History) AccountHistory(KernelView current, KernelView[] held)
    {
        if (current.Native is { } native)
        {
            var account = new UniformAccounting();
            native.Account(account);
            long main = account.AccountedBytes;
            foreach (var view in held)
                view.Native?.Account(account);
            return (main, account.AccountedBytes - main);
        }
        var explicitAccount = new SnapshotAccounting();
        Account(current.Explicit, explicitAccount);
        long bytes = TrackedBytes(explicitAccount);
        foreach (var view in held)
            if (view.Explicit.Tree is not null)
                Account(view.Explicit, explicitAccount);
        return (bytes, TrackedBytes(explicitAccount) - bytes);
    }

    private static GridPoint RootCell(int root) => new((root & 63) * 4096L, (root >> 6) * 4096L, 0);

    private static KernelRequest[] Requests(KernelSettings settings, DomainLattice lattice)
    {
        var requests = new KernelRequest[64];
        uint random = KickoffFixture.Seed;
        for (int i = 0; i < requests.Length; i++)
        {
            random = KickoffFixture.Next(random);
            var remote = RootCell((int)(random % (uint)settings.Roots) + 1);
            var streamed = new GridPoint(-4096L * (1 + (i >> 3) % 4), 32, 0);
            var local = new GridPoint(1 + 4 * ((i >> 3) % 2), 0, 0);
            var near = settings.Profile == KernelProfile.Local ? local : remote;
            requests[i] = (i & 7) switch
            {
                0 => new(KernelRequestKind.Point, near),
                1 => new(KernelRequestKind.Ray, default, Ray(near.X - .5, near.Y + .5, .5, 8)),
                2 => new(KernelRequestKind.Point, streamed),
                3 => new(KernelRequestKind.Ray, default, Ray(streamed.X - 1, streamed.Y + .5, .5, 8)),
                4 => new(KernelRequestKind.Region, local, default, lattice.ResolveFinest(local, lattice.MaxDepth)),
                5 => new(KernelRequestKind.Ray, default, Ray(-.5, .5, 1.5, 640)),
                6 when settings.Profile == KernelProfile.Observed => new(KernelRequestKind.Aggregate, local, default,
                    lattice.ResolveFinest(local, lattice.MaxDepth - 2)),
                6 when settings.Profile == KernelProfile.Application => new(KernelRequestKind.Neighbors, local),
                6 => new(KernelRequestKind.Point, remote with { Z = 1 }),
                _ => new(KernelRequestKind.Region, streamed, default, lattice.ResolveFinest(streamed, lattice.MaxDepth))
            };
        }
        return requests;
    }

    private enum KernelRequestKind { Point, Ray, Region, Aggregate, Neighbors }

    private readonly record struct KernelRequest(KernelRequestKind Kind, GridPoint Cell, VoxelRay Ray = default, CellAddress Address = default)
    {
        public ulong Read(KernelView view, RayOptions options, AggregateReader? reader) => Kind switch
        {
            KernelRequestKind.Point => (ulong)view.GetCell(Cell),
            KernelRequestKind.Ray => Hash(view.Native?.Query(Ray, RayQuery.Closest, options: options)
                ?? view.Explicit.Query(Ray, RayQuery.Closest, options)),
            KernelRequestKind.Region => (ulong)(view.Native?.Classify(Address) ?? view.Explicit.Classify(Address)).Occupancy,
            KernelRequestKind.Neighbors => Neighbors(view),
            _ => (ulong)reader!.Read(new AggregateView(view.Native!), Address, AggregateKind.Coverage, out _).Occupied
        };

        private ulong Neighbors(KernelView view)
        {
            ulong hash = 14695981039346656037UL;
            for (int i = 0; i < 6; i++) hash = Mix(hash, (ulong)view.GetCell(Neighbor(i)));
            return hash;
        }

        public ulong Expect(LabReference reference, DomainLattice lattice)
        {
            switch (Kind)
            {
                case KernelRequestKind.Point: return (ulong)reference.GetCell(Cell);
                case KernelRequestKind.Ray: return Hash(reference.Query(Ray, RayQuery.Closest));
                case KernelRequestKind.Region: return (ulong)(reference.GetCell(Cell) == PointOccupancy.Occupied ? RegionOccupancy.Full : RegionOccupancy.Empty);
                case KernelRequestKind.Neighbors:
                    ulong neighbors = 14695981039346656037UL;
                    for (int i = 0; i < 6; i++) neighbors = Mix(neighbors, (ulong)reference.GetCell(Neighbor(i)));
                    return neighbors;
                default:
                    var bounds = lattice.GetFinestBounds(Address);
                    ulong occupied = 0;
                    for (long z = bounds.Min.Z; z < bounds.Max.Z; z++)
                    for (long y = bounds.Min.Y; y < bounds.Max.Y; y++)
                    for (long x = bounds.Min.X; x < bounds.Max.X; x++)
                        if (reference.GetCell(new(x, y, z)) == PointOccupancy.Occupied)
                            occupied++;
                    return occupied;
            }
        }

        private GridPoint Neighbor(int index) => index switch
        {
            0 => Cell with { X = Cell.X - 1 }, 1 => Cell with { X = Cell.X + 1 },
            2 => Cell with { Y = Cell.Y - 1 }, 3 => Cell with { Y = Cell.Y + 1 },
            4 => Cell with { Z = Cell.Z - 1 }, _ => Cell with { Z = Cell.Z + 1 }
        };
    }

    private readonly record struct ReaderBatch(long Revision, ulong Hash, long Acquire, long Single, long Query);
    private readonly record struct KernelMemorySample(int Publications, double ElapsedMs, long ManagedBytes, long AllocatedBytes);
    private readonly record struct KernelView(ComparedSnapshot Explicit, UniformSnapshot? Native)
    {
        public long Revision => Native?.Revision ?? Explicit.Revision;
        public object? Owner => (object?)Native ?? Explicit.Tree;
        public PointOccupancy GetCell(GridPoint cell) => Native?.GetCell(cell) ?? Explicit.GetCell(cell);
    }

    private sealed class KernelWriter
    {
        private readonly ComparisonWorld? _explicit;
        private readonly BatchedUniformBrickGrid? _native;
        public KernelWriter(ComparisonWorld world) => _explicit = world;
        public KernelWriter(BatchedUniformBrickGrid world) => _native = world;
        public KernelView Current => _native is not null ? new(default, _native.Published) : new(_explicit!.Published, null);
        public long ScratchBytes => _native?.ScratchBytes ?? 0;

        public void Apply(ReadOnlySpan<LabEdit> edits)
        {
            foreach (var edit in edits)
            {
                bool occupied = edit.Kind == LabEditKind.Occupy;
                if (_native is not null)
                    _native.SetCell(edit.Position, occupied);
                else
                    _explicit!.SetCell(edit.Position, occupied);
            }
        }

        public void Publish()
        {
            if (_native is not null)
                _native.Publish();
            else
                _explicit!.Publish();
        }
    }
}
