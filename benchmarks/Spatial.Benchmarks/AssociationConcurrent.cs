using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace SpatialLab;

internal sealed partial class Campaign
{
    private static void MeasureCoherentConcurrent(List<AppMeasurement> rows, CoherentObjectWriter writer,
        ObjectHandle[] handles, WorkloadItem[] authored, bool sustained = false)
    {
        const int readers = 4, perWaveWrites = 32, perWaveReads = 64, depth = 8;
        int waves = sustained ? 384 : 16;
        var writerHistory = new CoherentObjectView?[depth];
        var key = handles[0];
        var center = authored[0].Center;
        var box = WorkloadGeometry.Around(center, 96);
        var same = authored[0] with { Center = center with { X = center.X ^ 1 } };
        var crossed = authored[0] with { Center = new(176, 13, 1) };
        WorkloadItem[] movement = [authored[0], same, crossed, same];
        var model = (WorkloadItem[])authored.Clone();
        var oracle = movement.Select(item =>
        {
            model[0] = item;
            return CoherentOracle(model, center, box, 16);
        }).ToArray();

        var initial = writer.Acquire().Revision;
        var warmScratch = new ObjectQueryScratch();
        var warmOutput = new List<int>();
        Check(CoherentRead(writer.Acquire(), key, center, box, 16, warmScratch, warmOutput) == oracle[0], "initial concurrent oracle");
        var retired = RetirementProbe(writer.Acquire(), key);
        var results = new (double[] Ticks, long Allocation, int Historical, int Distinct)[readers];
        var writeTimes = new double[waves * perWaveWrites];
        var submitted = new long[writeTimes.Length + 1];
        var observed = new long[submitted.Length];
        var waveTimes = new double[waves];
        using var barrier = new Barrier(readers + 1);
        using var ready = new CountdownEvent(readers);
        var faults = new System.Collections.Concurrent.ConcurrentQueue<Exception>();
        var threadList = new Thread[readers];
        for (int reader = 0; reader < readers; reader++)
        {
            int slot = reader;
            threadList[reader] = new Thread(() =>
            {
                var samples = new double[waves * perWaveReads];
                var scratch = new ObjectQueryScratch();
                var output = new List<int>();
                var held = new CoherentObjectView?[depth];
                var revisions = new HashSet<long>(waves * perWaveWrites + 1);
                int history = 0;
                CoherentRead(writer.Acquire(), key, center, box, 16, scratch, output);
                ready.Signal();
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                for (int wave = 0; wave < waves; wave++)
                {
                    barrier.SignalAndWait();
                    if (faults.IsEmpty)
                        try
                        {
                            for (int i = 0; i < perWaveReads; i++)
                            {
                                int index = wave * perWaveReads + i;
                                long start = Stopwatch.GetTimestamp();
                                var view = writer.Acquire();
                                int version = (int)(view.Revision - initial);
                                long seen = Stopwatch.GetTimestamp();
                                if (version > 0)
                                    RecordFirstObservation(ref observed[version], seen);
                                Check(CoherentRead(view, key, center, box, 16, scratch, output) == oracle[version & 3],
                                    "coherent concurrent revision");
                                samples[index] = ToNs(Stopwatch.GetTimestamp() - start);
                                revisions.Add(view.Revision);
                                if ((i & 7) != 0)
                                    continue;
                                int handle = (index / 8) % held.Length;
                                if (held[handle] is { } previous)
                                {
                                    Check(CoherentRead(previous, key, center, box, 16, scratch, output) == oracle[(int)((previous.Revision - initial) & 3)],
                                        "coherent retained revision");
                                    history++;
                                }
                                held[handle] = view;
                            }
                        }
                        catch (Exception error) { faults.Enqueue(error); }
                    barrier.SignalAndWait();
                }
                results[slot] = (samples, GC.GetAllocatedBytesForCurrentThread() - allocated, history, revisions.Count);
            }) { IsBackground = true };
            threadList[reader].Start();
        }

        ready.Wait();
        using var process = Process.GetCurrentProcess();
        var gc = Enumerable.Range(0, 3).Select(GC.CollectionCount).ToArray();
        var cpu = process.TotalProcessorTime;
        var pause = GC.GetTotalPauseDuration();
        long allocation = GC.GetAllocatedBytesForCurrentThread();
        long clock = Stopwatch.GetTimestamp();
        for (int wave = 0; wave < waves; wave++)
        {
            long waveStart = Stopwatch.GetTimestamp();
            barrier.SignalAndWait();
            if (faults.IsEmpty)
                try
                {
                    for (int i = 0; i < perWaveWrites; i++)
                    {
                        int index = wave * perWaveWrites + i;
                        long start = Stopwatch.GetTimestamp();
                        submitted[index + 1] = start;
                        if (sustained) writerHistory[index % depth] = writer.Acquire();
                        writer.Move(key, movement[(index + 1) & 3]);
                        Check(writer.Publish().Revision == initial + index + 1, "write publication count");
                        writeTimes[index] = ToNs(Stopwatch.GetTimestamp() - start);
                    }
                }
                catch (Exception error) { faults.Enqueue(error); }
            barrier.SignalAndWait();
            waveTimes[wave] = ToNs(Stopwatch.GetTimestamp() - waveStart);
        }
        foreach (var thread in threadList)
            thread.Join();
        if (faults.TryDequeue(out var fault))
            ExceptionDispatchInfo.Capture(fault).Throw();

        double wallNs = ToNs(Stopwatch.GetTimestamp() - clock);
        double cpuMs = (process.TotalProcessorTime - cpu).TotalMilliseconds;
        long writerBytes = GC.GetAllocatedBytesForCurrentThread() - allocation;
        var pauseMs = (GC.GetTotalPauseDuration() - pause).TotalMilliseconds;
        var collections = Enumerable.Range(0, 3).Select(g => GC.CollectionCount(g) - gc[g]).ToArray();
        var reads = results.SelectMany(result => result.Ticks).ToArray();
        Array.Sort(reads);
        Array.Sort(writeTimes);
        Array.Sort(waveTimes);
        var visibility = Enumerable.Range(1, writeTimes.Length).Where(i => observed[i] != 0)
            .Select(i => ToNs(observed[i] - submitted[i])).Order().ToArray();
        Check(visibility.Length > 0, "readers observed published revisions");
        var storage = new ObjectBackingAccount();
        writer.Acquire().Account(storage);
        long current = storage.Total;
        foreach (var prior in writerHistory) prior?.Account(storage);
        Array.Clear(writerHistory);
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
        bool reclaimed = retired.All(target => !target.IsAlive);
        Check(reclaimed, "retired object view, terminal, presence and payload reclaimed");
        var work = new
        {
            Readers = readers, Publications = writeTimes.Length, CurrentReads = reads.Length,
            ReaderRequestsPerSecond = reads.Length * 1e9 / wallNs, PublicationsPerSecond = writeTimes.Length * 1e9 / wallNs,
            WaveP95Ns = Percentile(waveTimes, .95), ObservedRevisions = visibility.Length,
            FirstObservedP50Ns = Percentile(visibility, .5), FirstObservedP99Ns = Percentile(visibility, .99),
            HistoricalReads = results.Sum(result => result.Historical), DistinctViewsPerReader = results.Select(result => result.Distinct),
            WallNs = wallNs, CpuMs = cpuMs, ReadP50Ns = Percentile(reads, .5), ReadP95Ns = Percentile(reads, .95),
            ReadP99Ns = Percentile(reads, .99), WriteP50Ns = Percentile(writeTimes, .5),
            WriteP95Ns = Percentile(writeTimes, .95), WriteP99Ns = Percentile(writeTimes, .99),
            ReadAllocatedBytes = results.Sum(result => result.Allocation), WriteAllocatedBytes = writerBytes,
            Collections = collections, GcPauseMs = pauseMs, Reclaimed = reclaimed
        };
        int requests = reads.Length + writeTimes.Length + work.HistoricalReads;
        rows.Add(new("A04", "four-readers-one-writer", authored.Length, requests,
            Hex(oracle.Aggregate(14695981039346656037UL, Mix)), [wallNs / requests],
            [(double)(writerBytes + work.ReadAllocatedBytes) / requests], work.ReadP95Ns, work.ReadP99Ns,
            requests * 1e9 / wallNs, [cpuMs], work, new { StructuralBytes = current, AdditionalHistoryBytes = storage.Total - current }));

        static double Percentile(double[] samples, double p) => samples[(int)Math.Ceiling(samples.Length * p) - 1];
    }

    private static void RecordFirstObservation(ref long slot, long timestamp)
    {
        long previous = Volatile.Read(ref slot);
        while (previous == 0 || timestamp < previous)
        {
            long found = Interlocked.CompareExchange(ref slot, timestamp, previous);
            if (found == previous)
                return;
            previous = found;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference[] RetirementProbe(CoherentObjectView initial, ObjectHandle handle)
    {
        Check(initial.TryGet(handle, out var item), "retirement member");
        var key = BrickCoordinates.OfCell(AssociationQueries.Bin(item.Center));
        return [new(initial), new(initial.Payload.Dependency(handle.Id)!), new(initial.Associations.At(key)!), new(initial.Presence)];
    }
}
