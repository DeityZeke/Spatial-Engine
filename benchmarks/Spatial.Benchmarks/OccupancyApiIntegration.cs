using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureOccupancyIntegration(List<AppMeasurement> rows, OccupancyProfile profile, int size)
    {
        const int readers = 4, waves = 128, perWave = 128, writesPerWave = 32, retained = 8, stackRequest = 256 * 1024;
        int writes = waves * writesPerWave, reads = readers * waves * perWave;
        var lattice = new DomainLattice(7, 7, 7, 7);
        var world = new OccupancyWorld(lattice, profile);
        foreach (var patch in VoxelWorkload.Sparse(size))
            world.StageCell(patch.Min with { Y = patch.Min.Y + 128 }, true);
        GridPoint door = new(0, 1, 1), replacement = new(1, 1, 1), stream = new(-512, 0, 0);
        var selected = lattice.ResolveFinest(door, 5);
        world.StageCell(door, true);
        var obsolete = SeedRetirement(world, stream);
        long baseline = world.Acquire().Revision;
        var ray = Ray(-2.5, 1.5, 1.5, 6);
        using var barrier = new Barrier(readers + 1);
        using var ready = new CountdownEvent(readers);
        var errors = new ConcurrentQueue<Exception>();
        var threads = new Thread[readers];
        var readTimes = new double[readers][];
        var readerAllocated = new long[readers];
        var historicalReads = new int[readers];
        var writeTimes = new double[writes];
        var history = new OccupancyView[retained];

        for (int slot = 0; slot < threads.Length; slot++)
        {
            int index = slot;
            threads[index] = new Thread(() =>
            {
                var ring = new OccupancyView[retained];
                var elapsed = new double[waves * perWave];
                readTimes[index] = elapsed;
                try { Validate(world.Acquire()); }
                catch (Exception e) { errors.Enqueue(e); }
                ready.Signal();
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                int sequence = 0;
                for (int wave = 0; wave < waves; wave++)
                {
                    barrier.SignalAndWait();
                    if (errors.IsEmpty)
                        try
                        {
                            for (int i = 0; i < perWave; i++)
                            {
                                long start = Stopwatch.GetTimestamp();
                                var view = world.Acquire();
                                Validate(view);
                                elapsed[sequence] = ToNs(Stopwatch.GetTimestamp() - start);
                                int entry = sequence % ring.Length;
                                if (sequence >= ring.Length)
                                {
                                    Validate(ring[entry]);
                                    historicalReads[index]++;
                                }
                                ring[entry] = view;
                                sequence++;
                            }
                        }
                        catch (Exception e) { errors.Enqueue(e); }
                    barrier.SignalAndWait();
                }
                readerAllocated[index] = GC.GetAllocatedBytesForCurrentThread() - allocated;
            }, stackRequest) { IsBackground = true };
            threads[index].Start();
        }
        ready.Wait();

        using var process = Process.GetCurrentProcess();
        var cpuStart = process.TotalProcessorTime;
        var pauses = GC.GetTotalPauseDuration();
        int[] collections = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];
        long writerAllocatedStart = GC.GetAllocatedBytesForCurrentThread();
        long started = Stopwatch.GetTimestamp();
        for (int wave = 0; wave < waves; wave++)
        {
            barrier.SignalAndWait();
            if (errors.IsEmpty)
                try
                {
                    for (int i = 0; i < writesPerWave; i++)
                    {
                        int sequence = wave * writesPerWave + i;
                        long start = Stopwatch.GetTimestamp();
                        bool advance = (sequence & 1) == 0;
                        world.StageCell(door, !advance);
                        world.StageCell(replacement, advance);
                        world.StageCell(stream, advance);
                        history[sequence % history.Length] = world.Publish();
                        writeTimes[sequence] = ToNs(Stopwatch.GetTimestamp() - start);
                        Check(history[sequence % history.Length].Revision == baseline + sequence + 1, "integrated publication sequence");
                    }
                }
                catch (Exception e) { errors.Enqueue(e); }
            barrier.SignalAndWait();
        }
        foreach (var thread in threads) thread.Join();
        double wallNs = ToNs(Stopwatch.GetTimestamp() - started);
        long writerAllocated = GC.GetAllocatedBytesForCurrentThread() - writerAllocatedStart;
        double cpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        double gcMs = (GC.GetTotalPauseDuration() - pauses).TotalMilliseconds;
        for (int i = 0; i < collections.Length; i++) collections[i] = GC.CollectionCount(i) - collections[i];
        if (!errors.IsEmpty) throw new AggregateException(errors);
        foreach (var view in history) Validate(view);
        var (current, historical) = AccountPublicViews(world.Acquire(), history);
        Array.Clear(history);
        for (int i = 0; i < 5 && obsolete.IsAlive; i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }
        Check(!obsolete.IsAlive, "integrated retired view reclaimable");
        GC.KeepAlive(world);
        var allReads = readTimes.SelectMany(sample => sample).ToArray();
        Array.Sort(allReads);
        Array.Sort(writeTimes);
        double readP95 = Tail(allReads, .95), readP99 = Tail(allReads, .99);
        rows.Add(new("API", "integrated-public", size, reads, Hex(Mix((uint)reads, (uint)writes)),
            [wallNs / reads], [(double)readerAllocated.Sum() / reads], readP95, readP99, 1e9 * reads / wallNs, [cpuMs],
            new { Readers = readers, Publications = writes, CurrentReads = reads, HistoricalReads = historicalReads.Sum(),
                ReaderAllocated = readerAllocated.Sum(), WriterAllocated = writerAllocated, WriterBytesPerPublication = (double)writerAllocated / writes,
                WallNs = wallNs, CpuMs = cpuMs, ReadP95Ns = readP95, ReadP99Ns = readP99, PublicationP95Ns = Tail(writeTimes, .95),
                PublicationP99Ns = Tail(writeTimes, .99), ReaderRequestsPerSecond = 1e9 * reads / wallNs,
                PublicationsPerSecond = 1e9 * writes / wallNs, RequestedStackBytes = stackRequest, Collections = collections,
                GcPauseMs = gcMs, Reclaimed = true, AdditionalHistoryBytes = historical, HeldViews = retained },
            new { StructuralBytes = current, AdditionalHistoryBytes = historical }));

        void Validate(OccupancyView view)
        {
            bool advance = ((view.Revision - baseline) & 1) != 0;
            GridPoint expected = advance ? replacement : door;
            GridPoint empty = advance ? door : replacement;
            double enter = advance ? 3.5 : 2.5;
            var hit = view.Cast(ray, RayQuery.Closest);
            var count = view.CountOccupied(selected);
            Check(hit.Proof == RayProof.Hit && hit.Stop == QueryStop.Complete &&
                hit.Candidate == new WorldVoxelHit(expected, new(enter, enter + 1)) &&
                view.GetCell(expected) == PointOccupancy.Occupied && view.GetCell(empty) == PointOccupancy.Empty &&
                view.GetCell(stream) == (advance ? PointOccupancy.Occupied : PointOccupancy.Empty) && count.IsExact && count.KnownOccupied == 1,
                "integrated public proof per revision");
        }

        static double Tail(double[] sorted, double percentile) => sorted[(int)Math.Ceiling(sorted.Length * percentile) - 1];
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference SeedRetirement(OccupancyWorld world, GridPoint stream)
    {
        world.StageCell(stream, true);
        var held = world.Publish();
        var obsolete = new WeakReference(held.Backing);
        world.StageCell(stream, false);
        Check(world.Publish().GetCell(stream) == PointOccupancy.Empty && held.GetCell(stream) == PointOccupancy.Occupied,
            "retirement retains proof");
        return obsolete;
    }

    private static (long Current, long History) AccountPublicViews(OccupancyView view, OccupancyView[] history)
    {
        if (view.Backing is UniformSnapshot native)
        {
            var accounting = new UniformAccounting();
            native.Account(accounting);
            long current = accounting.AccountedBytes;
            foreach (var held in history) ((UniformSnapshot)held.Backing).Account(accounting);
            return (current, accounting.AccountedBytes - current);
        }
        var explicitAccount = new SnapshotAccounting();
        ((TreeSnapshot)view.Backing).Account(explicitAccount);
        long live = explicitAccount.ReservedBytes;
        foreach (var held in history) ((TreeSnapshot)held.Backing).Account(explicitAccount);
        return (live, explicitAccount.ReservedBytes - live);
    }
}
