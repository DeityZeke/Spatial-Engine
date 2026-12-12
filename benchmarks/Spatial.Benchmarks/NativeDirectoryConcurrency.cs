using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureNativeConcurrency(List<AppMeasurement> rows, string profile, int size, int readers, bool sustained = false, bool paced = false)
    {
        const int retained = 8;
        int waves = sustained ? 512 : 64;
        int writesPerWave = paced ? 1 : 64, readsPerWave = paced ? 128 : 512;
        var lattice = new DomainLattice(NativeDepth, NativeDepth, NativeDepth, NativeDepth);
        string storageProfile = profile switch { "flat" => "native", "hash256" => "native-hash256", "explicit256" => "hashed-pages",
            _ => throw new ArgumentException("Unknown concurrent profile.", nameof(profile)) };
        var world = new VoxelWorkloadWorld(storageProfile, lattice);
        var population = VoxelWorkload.Sparse(size);
        var origin = new GridPoint(60, 60, 60);
        var box = TreeCoordinates.Box(origin, 4);
        var address = lattice.ResolveFinest(origin, NativeDepth - 2);
        var stream = new GridPoint(-16_384, 0, 0);
        world.Apply(population);
        world.Apply([new(origin, 2), new(new(64, 60, 60), 2)]);
        world.Publish();
        var (initial, retired) = NativeRetirementProbe(world);
        VoxelPatch[][] frames =
        [
            [new(NativeEdit, 0), new(stream, 2, PointOccupancy.Empty)],
            [new(NativeEdit, 0, PointOccupancy.Empty), new(stream, 2)]
        ];

        ulong[] expected = new ulong[2];
        for (int index = 0; index < expected.Length; index++)
        {
            bool full = index == 0;
            var oracle = IndependentLocal(full);
            var payload = RegionAggregate.Uniform(CoverageKind.Full, 2, AggregateKind.Moments);
            if (!full) payload -= new RegionAggregate(1, 0, 0, 1, 1, 1);
            expected[index] = Mix(Mix(Mix(Mix((ulong)(full ? PointOccupancy.Occupied : PointOccupancy.Empty),
                (ulong)(full ? PointOccupancy.Empty : PointOccupancy.Occupied)), Hash(oracle.Query(NativeRay, RayQuery.Closest))),
                (ulong)(full ? 64 : 63)), AggregateHash(payload));
        }

        using var barrier = new Barrier(readers + 1);
        using var ready = new CountdownEvent(readers);
        var faults = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        var threads = new Thread[readers];
        var readSamples = new double[readers][];
        var readerAllocated = new long[readers];
        var historyChecks = new int[readers];
        var writeTimes = new double[waves * writesPerWave];
        var submissions = new long[writeTimes.Length + 1];
        var acquired = new long[submissions.Length];
        var waveTimes = new double[waves];
        var held = new VoxelWorkloadView[retained];

        for (int i = 0; i < readers; i++)
        {
            int slot = i;
            threads[slot] = new Thread(() =>
            {
                var history = new VoxelWorkloadView[retained];
                var reader = new AggregateReader(AggregateIdentity.Backing, 64);
                var elapsed = new double[waves * readsPerWave];
                readSamples[slot] = elapsed;
                try { Validate(world.Current, reader); }
                catch (Exception error) { faults.Enqueue(error); }
                ready.Signal();

                long allocated = GC.GetAllocatedBytesForCurrentThread();
                int sequence = 0;
                for (int wave = 0; wave < waves; wave++)
                {
                    barrier.SignalAndWait();
                    if (faults.IsEmpty)
                        try
                        {
                            for (int request = 0; request < readsPerWave; request++)
                            {
                                long start = Stopwatch.GetTimestamp();
                                var view = world.Current;
                                int revision = checked((int)(view.Revision - initial));
                                long time = Stopwatch.GetTimestamp();
                                if (revision > 0) RecordFirstObservation(ref acquired[revision], time);
                                Validate(view, reader);
                                elapsed[wave * readsPerWave + request] = ToNs(Stopwatch.GetTimestamp() - start);
                                if ((request & 15) != 0) continue;
                                int index = sequence++ % retained;
                                if (sequence > retained)
                                {
                                    Validate(history[index], reader);
                                    historyChecks[slot]++;
                                }
                                history[index] = view;
                            }
                        }
                        catch (Exception error) { faults.Enqueue(error); }
                    barrier.SignalAndWait();
                }
                readerAllocated[slot] = GC.GetAllocatedBytesForCurrentThread() - allocated;
                GC.KeepAlive(history);
            }) { IsBackground = true };
            threads[slot].Start();
        }
        ready.Wait();
        using var process = Process.GetCurrentProcess();
        var cpu = process.TotalProcessorTime;
        var pauses = GC.GetTotalPauseDuration();
        var collections = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
        long allocation = GC.GetAllocatedBytesForCurrentThread();
        long clock = Stopwatch.GetTimestamp();
        for (int wave = 0; wave < waves; wave++)
        {
            if (paced)
            {
                var due = TimeSpan.FromSeconds((wave + 1) / 60d) - Stopwatch.GetElapsedTime(clock);
                if (due > TimeSpan.Zero) Thread.Sleep(due);
            }
            long batch = Stopwatch.GetTimestamp();
            barrier.SignalAndWait();
            if (faults.IsEmpty)
                try
                {
                    for (int i = 0; i < writesPerWave; i++)
                    {
                        int index = wave * writesPerWave + i;
                        long start = Stopwatch.GetTimestamp();
                        submissions[index + 1] = start;
                        held[index % retained] = world.Current;
                        world.Apply(frames[(index + 1) & 1]);
                        world.Publish();
                        Check(world.Current.Revision == initial + index + 1, "concurrent publication sequence");
                        writeTimes[index] = ToNs(Stopwatch.GetTimestamp() - start);
                    }
                }
                catch (Exception error) { faults.Enqueue(error); }
            barrier.SignalAndWait();
            waveTimes[wave] = ToNs(Stopwatch.GetTimestamp() - batch);
        }

        foreach (var thread in threads) thread.Join();
        if (faults.TryDequeue(out var failure))
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        double wall = ToNs(Stopwatch.GetTimestamp() - clock);
        double cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds;
        var pause = GC.GetTotalPauseDuration() - pauses;
        long writerBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
        var collectionDelta = Enumerable.Range(0, 3).Select(generation => GC.CollectionCount(generation) - collections[generation]).ToArray();
        var visibility = Enumerable.Range(1, acquired.Length - 1).Where(i => acquired[i] != 0)
            .Select(i => ToNs(acquired[i] - submissions[i])).Order().ToArray();
        Check(visibility.Length > 0, "concurrent observed publication");
        var reads = readSamples.SelectMany(sample => sample).Order().ToArray();
        Array.Sort(writeTimes);
        Array.Sort(waveTimes);
        var backing = world.Account(held);
        Array.Clear(held);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        bool reclaimed = retired.All(reference => !reference.IsAlive);
        Check(reclaimed, "native and explicit retired backing collected");

        int total = reads.Length + writeTimes.Length + historyChecks.Sum();
        var work = new
        {
            Readers = readers, Publications = writeTimes.Length, CurrentReads = reads.Length, PaceHz = paced ? 60 : 0, Waves = waves, HistoricalReads = historyChecks.Sum(),
            WallNs = wall, CpuMs = cpuMs, ReaderRequestsPerSecond = reads.Length * 1e9 / wall,
            PublicationsPerSecond = writeTimes.Length * 1e9 / wall, WriteAllocatedBytes = writerBytes,
            ReadAllocatedBytes = readerAllocated.Sum(), GcCollections = collectionDelta, GcPauseMs = pause.TotalMilliseconds,
            ReadP50Ns = Quantile(reads, .5), ReadP95Ns = Quantile(reads, .95), ReadP99Ns = Quantile(reads, .99),
            WriteP50Ns = Quantile(writeTimes, .5), WriteP95Ns = Quantile(writeTimes, .95), WriteP99Ns = Quantile(writeTimes, .99),
            WaveP95Ns = Quantile(waveTimes, .95), ObservedRevisions = visibility.Length, VisibleP99Ns = Quantile(visibility, .99),
            Reclaimed = reclaimed
        };
        rows.Add(new("N04", $"native-{readers}-readers", size, total, Hex(Mix(expected[0], expected[1])),
            [wall / total], [(writerBytes + work.ReadAllocatedBytes) / (double)total], work.ReadP95Ns, work.ReadP99Ns, total * 1e9 / wall,
            [cpuMs], work, new { StructuralBytes = backing.Backing, AdditionalHistoryBytes = backing.History, backing.Roots }));

        void Validate(VoxelWorkloadView view, AggregateReader reader)
        {
            var count = new RegionCount();
            Check(view.ReadRegion(box, ref count).IsExact, "regional ownership proof");
            RegionAggregate aggregate;
            if (view.Native is { } native)
                aggregate = reader.Read(new(native), address, AggregateKind.Moments, out _);
            else
            {
                var visitor = new WorkloadMoments();
                Check(view.ReadRegion(box, ref visitor).IsExact, "explicit moments proof");
                var moments = visitor.Value;
                aggregate = new((UInt128)moments.Count, 0, 0,
                    (UInt128)(moments.Moments.X - moments.Count * origin.X), (UInt128)(moments.Moments.Y - moments.Count * origin.Y),
                    (UInt128)(moments.Moments.Z - moments.Count * origin.Z));
            }
            ulong actual = Mix(Mix(Mix(Mix((ulong)view.GetCell(NativeEdit), (ulong)view.GetCell(stream)),
                Hash(view.Query(NativeRay, RayQuery.Closest))), (ulong)count.Cells), AggregateHash(aggregate));
            Check(actual == expected[(int)((view.Revision - initial) & 1)], "coherent native point, ray, count and moments");
        }

        static double Quantile(double[] samples, double probability) => samples[(int)Math.Ceiling(samples.Length * probability) - 1];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (long Revision, WeakReference[] Retired) NativeRetirementProbe(VoxelWorkloadWorld world)
    {
        var view = world.Current;
        if (view.Native is { } native)
            return (native.Revision, native.PartitionedRoots is { } directory
                ? [new(native), new(directory.TableIdentity), new(directory.PartitionIdentity(default)!), new(native.Root(default).Data!)]
                : [new(native), new(native.Root(default).Data!)]);
        return (view.Revision, [new(view.Explicit.Tree!)]);
    }
}
