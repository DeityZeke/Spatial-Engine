using System.Diagnostics;
using SpatialLab;

internal static partial class WsvtEvidence
{
    private sealed record ReaderObservation(OccupancyView View, GridPoint Witness, PointOccupancy State);
    private readonly record struct Sample(double AtMs, long Allocated, long Managed, long Committed, long WorkingSet,
        double ProcessCpuMs, double PauseTotalMs, int Gen0, int Gen1, int Gen2);

    private static object Sustained(Settings settings, string job, string profile, int predecessors, string directory)
    {
        bool paced = job == "E-paced";
        int count = paced ? settings.SustainedSeconds * settings.SustainedHz : 2400;
        int warm = settings.SustainedWarmupSeconds * settings.SustainedHz;
        var world = new SandboxWorld(new(64, 32, 64), Layout(profile));
        var mesh = new MeshPass();
        foreach (var key in world.Regions()) mesh.Region(world.View, world.Bounds, key);
        var rays = ReadSandboxRays(directory);
        var history = new OccupancyView[predecessors];
        var service = new long[count];
        var cycles = new long[count];
        var pacingDelay = new long[count];
        using var process = Process.GetCurrentProcess();
        using var pauseTrace = new PauseTrace();
        using var readerStop = new CancellationTokenSource();
        var witness = SandboxWorld.LocalEdit;
        var shared = new ReaderObservation(world.View, witness, world.View.GetCell(witness));
        int readerQueries = 0, readerFailures = 0;
        ulong readerHash = 0;
        var reader = Task.Factory.StartNew(() =>
        {
            long due = Stopwatch.GetTimestamp();
            while (!readerStop.IsCancellationRequested)
            {
                var state = Volatile.Read(ref shared);
                if (state.View.GetCell(state.Witness) != state.State) readerFailures++;
                int index = readerQueries % rays.Length;
                readerHash = Fold(readerHash, (ulong)state.View.Cast(rays[index].Ray, RayQuery.Closest).Proof);
                readerQueries++;
                due += Stopwatch.Frequency / 30;
                Pace(due);
            }
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

        var snapshots = new List<Sample>(90);
        long schedule = Stopwatch.GetTimestamp();
        ulong proof = 0;
        int historyIndex = 0;
        for (int i = 0; i < warm; i++)
        {
            Pace(schedule + i * Stopwatch.Frequency / settings.SustainedHz);
            Advance(i, false, out _);
        }
        int readerAtStart = Volatile.Read(ref readerQueries);
        long begin = Stopwatch.GetTimestamp();
        var utcStart = DateTime.UtcNow;
        snapshots.Add(ProcessSample(begin));
        int misses = 0, changed = 0;
        long nextSample = begin + Stopwatch.Frequency;
        for (int i = 0; i < count; i++)
        {
            long due = paced ? begin + i * Stopwatch.Frequency / settings.SustainedHz : Stopwatch.GetTimestamp();
            if (paced) Pace(due);
            long start = Stopwatch.GetTimestamp();
            pacingDelay[i] = Math.Max(0, start - due);
            changed += Advance(i + warm, true, out long duration);
            long end = Stopwatch.GetTimestamp();
            service[i] = duration;
            cycles[i] = end - start;
            if (paced && end - due > Stopwatch.Frequency / settings.SustainedHz) misses++;
            if (end >= nextSample)
            {
                snapshots.Add(ProcessSample(begin));
                nextSample += Stopwatch.Frequency;
            }
        }
        long steadyEnd = Stopwatch.GetTimestamp();
        var utcSteady = DateTime.UtcNow;
        var steady = ProcessSample(begin);
        snapshots.Add(steady);
        int steadyReaderQueries = Volatile.Read(ref readerQueries) - readerAtStart;
        object live = Storage([world.View]);
        object retained = Storage([world.View, .. history]);
        readerStop.Cancel();
        reader.GetAwaiter().GetResult();
        if (readerFailures != 0) throw new InvalidOperationException("Reader observed torn WSVT state.");
        var empty = new World(profile).View;
        Volatile.Write(ref shared, new(empty, witness, PointOccupancy.Empty));
        world = null!;
        Array.Clear(history);
        for (int i = 0; i < settings.SustainedRetirementSeconds; i++)
        {
            Thread.Sleep(1000);
            snapshots.Add(ProcessSample(begin));
        }
        var first = snapshots[0];
        return new
        {
            Paced = paced, Cycles = count, Edits = changed, QueryCount = count * 24, ReaderQueries = steadyReaderQueries,
            ReaderFailures = readerFailures, ReaderChecksum = readerHash, MissedDeadlines = misses, Proof = proof,
            ElapsedMs = Ms(steadyEnd - begin), Publish = Distribution((long[])service.Clone()),
            Complete = Distribution((long[])cycles.Clone()), PacingDelay = Distribution((long[])pacingDelay.Clone()),
            ProcessCpuMs = steady.ProcessCpuMs - first.ProcessCpuMs, Allocated = steady.Allocated - first.Allocated,
            CollectionCounts = new[] { steady.Gen0 - first.Gen0, steady.Gen1 - first.Gen1, steady.Gen2 - first.Gen2 },
            GcPauseTotalMs = steady.PauseTotalMs - first.PauseTotalMs,
            PauseTrace = pauseTrace.Between(utcStart, utcSteady), RetirementPauseTrace = pauseTrace.Between(utcSteady, DateTime.UtcNow),
            Live = live, WithPredecessors = retained, MemorySamples = snapshots,
            PublishMs = service.Select(Ms).ToArray(), CycleMs = cycles.Select(Ms).ToArray(), PacingMs = pacingDelay.Select(Ms).ToArray()
        };

        int Advance(int i, bool measure, out long publish)
        {
            var previous = world.View;
            var edit = paced ? ReplayEdit(world, i) : BatchEdit(world, i);
            publish = edit.MutationTicks;
            if (history.Length != 0)
            {
                history[historyIndex] = previous;
                historyIndex = (historyIndex + 1) % history.Length;
            }
            var view = world.View;
            Volatile.Write(ref shared, new(view, witness, view.GetCell(witness)));
            mesh.Dirty(world);
            ulong queries = 0;
            for (int j = 0; j < 24; j++)
            {
                var ray = rays[(i * 24 + j) % rays.Length];
                var result = view.Cast(ray.Ray, ray.Query, ray.Depth, ray.Work);
                queries = Fold(queries, (ulong)result.Proof);
                if (result.Candidate is { } hit) queries = PointHash(queries, hit.Cell);
            }
            if (measure) proof = Fold(Fold(proof, queries), unchecked((ulong)mesh.Faces));
            return edit.Changed;
        }

        Sample ProcessSample(long origin)
        {
            process.Refresh();
            return new(Ms(Stopwatch.GetTimestamp() - origin), GC.GetTotalAllocatedBytes(true), GC.GetTotalMemory(false),
                GC.GetGCMemoryInfo().TotalCommittedBytes, process.WorkingSet64, process.TotalProcessorTime.TotalMilliseconds,
                GC.GetTotalPauseDuration().TotalMilliseconds, GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        }
    }

    private static void Pace(long due)
    {
        while (true)
        {
            double remaining = Ms(due - Stopwatch.GetTimestamp());
            if (remaining <= 0) return;
            if (remaining > 1.5) Thread.Sleep((int)(remaining - .5));
            else Thread.SpinWait(64);
        }
    }
}
