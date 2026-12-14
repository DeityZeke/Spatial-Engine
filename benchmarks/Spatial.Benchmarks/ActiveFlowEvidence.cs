using System.Diagnostics;
using System.Diagnostics.Tracing;
using System.Runtime;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Numerics;
using SpatialLab.Flow;

namespace SpatialLab;

internal static partial class ActiveFlowEvidence
{
    internal sealed record CrossCase(string Id, string Shape, int Population, int Active, int QueriesPerStep,
        int PublishEvery, string Order, int Tracers, string[] Profiles);

    internal sealed record SustainedCase(string Id, string Shape, int Population, int Active, int Hz, int History,
        int ReaderQueries, int Seconds, bool Trace);

    internal sealed record Thresholds(double P99FractionOfPeriod, double MaxPauseMs, long HeapSlopeFloorBytesPerMinute,
        double HeapSlopeFractionPerMinute, long RetirementFloorBytes, double RetirementFraction);

    internal sealed record Settings(Thresholds Thresholds, CrossCase[] Cross, SustainedCase[] Sustained)
    {
        public static Settings Read(string manifest) => JsonSerializer.Deserialize<Settings>(File.ReadAllText(manifest))!;
    }

    internal readonly record struct Tick(double ScheduledMs, double DelayMs, double AdvanceMs, double PublishMs,
        double ServiceMs, double FinishMs, double ProbeMs, long AllocatedBytes, int Examined, int Evolved, int Retired,
        int Edits, long Revision);

    internal readonly record struct ReaderTick(double ScheduledMs, double DelayMs, double ServiceMs, long Revision, int Step);

    internal readonly record struct MemoryPoint(double AtMs, long ManagedEstimatedBytes, long HeapBytes, long FragmentedBytes,
        long CommittedBytes, long CollectionIndex, long WorkingSetBytes, int Gen0, int Gen1, int Gen2);

    internal static object Runtime() => new
    {
        Framework = RuntimeInformation.FrameworkDescription,
        Architecture = RuntimeInformation.ProcessArchitecture.ToString(),
        GcServer = GCSettings.IsServerGC, LatencyMode = GCSettings.LatencyMode.ToString(),
        GcConcurrent = Environment.GetEnvironmentVariable("DOTNET_gcConcurrent"),
        Tiered = Environment.GetEnvironmentVariable("DOTNET_TieredCompilation"),
        Pgo = Environment.GetEnvironmentVariable("DOTNET_TieredPGO"),
        ReadyToRun = Environment.GetEnvironmentVariable("DOTNET_ReadyToRun"),
        Stopwatch.Frequency
    };

    public static void RunSustained(string manifest, string id, int secondsOverride)
    {
        var settings = Settings.Read(manifest);
        var scenario = settings.Sustained.Single(s => s.Id == id);
        int seconds = secondsOverride > 0 ? secondsOverride : scenario.Seconds;
        int warmSeconds = secondsOverride > 0 ? 1 : 5;
        int drainSeconds = secondsOverride > 0 ? 1 : 5;
        int rate = scenario.Hz, samples = seconds * rate;
        int warm = warmSeconds * rate;
        var fixture = new ActiveFlowEvidenceFixture(scenario.Shape, scenario.Population, scenario.Active);
        int queryCount = Math.Max(1, scenario.ReaderQueries);
        var positions = fixture.Queries(scenario.Shape, queryCount, shuffled: true);
        DomainPoint[] probes = [new(-15.5, .5, .5), new(.5, .5, .5), new(16.5, .5, .5), new(47.5, 15.5, 15.5)];
        var drops = fixture.Seed.Select(source => DisturbanceEdit.Remove(source.Id)).ToArray();
        var history = new ActiveFlowObservation?[scenario.History];
        var ticks = new Tick[samples];
        var readTicks = new ReaderTick[scenario.ReaderQueries == 0 ? 0 : samples];
        var memory = new MemoryPoint[seconds + 1];
        var drained = new MemoryPoint[drainSeconds + 1];
        var velocities = new Vector3[queryCount];
        using var process = Process.GetCurrentProcess();
        using var trace = scenario.Trace ? new PauseTrace() : null;
        var coldMemory = Observe(-1);
        var world = fixture.Create();
        long warmStart = Stopwatch.GetTimestamp();
        for (int i = 1; i <= warm; i++)
        {
            WaitUntil(Due(warmStart, i - 1, rate));
            var predecessor = world.Acquire();
            world.Advance(ActiveFlowEvidenceFixture.StepSeconds, fixture.Commands(i));
            var published = world.Publish();
            if (scenario.ReaderQueries != 0) world.Acquire().SamplePositions(positions, velocities);
            if (published.Changed && history.Length != 0)
                history[(int)(predecessor.Revision % history.Length)] = predecessor;
        }
        Assert(world.Acquire(), probes, warm);

        long start = Stopwatch.GetTimestamp();
        var startUtc = DateTime.UtcNow;
        var pauseStart = GC.GetTotalPauseDuration();
        long processAllocated = GC.GetTotalAllocatedBytes(precise: true);
        var cpuStart = process.TotalProcessorTime;
        memory[0] = Observe(0);
        Task? reader = readTicks.Length == 0 ? null : Task.Factory.StartNew(Read, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        for (int i = 0; i < samples; i++)
        {
            long due = Due(start, i, rate);
            WaitUntil(due);
            int step = warm + i + 1;
            long allocated = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            var predecessor = world.Acquire();
            var update = world.Advance(ActiveFlowEvidenceFixture.StepSeconds, fixture.Commands(step));
            long middle = Stopwatch.GetTimestamp();
            var publish = world.Publish();
            var view = world.Acquire();
            if (publish.Changed && history.Length != 0)
                history[(int)(predecessor.Revision % history.Length)] = predecessor;
            long finish = Stopwatch.GetTimestamp();
            long delta = GC.GetAllocatedBytesForCurrentThread() - allocated;
            double probeMs = 0;
            if ((i + 1) % rate == 0)
            {
                long beginProbe = Stopwatch.GetTimestamp();
                Assert(view, probes, step);
                if (history.Length != 0)
                    foreach (var held in history)
                        if (held is not null) Assert(held, probes.AsSpan(0, 1), StepOf(held));
                memory[(i + 1) / rate] = Observe(Ms(finish - start));
                probeMs = Ms(Stopwatch.GetTimestamp() - beginProbe);
            }
            ticks[i] = new(Ms(due - start), Ms(begin - due), Ms(middle - begin), Ms(finish - middle), Ms(finish - begin),
                Ms(finish - start), probeMs, delta, update.Examined, update.Evolved, update.Retired, publish.SubmittedEdits, view.Revision);
        }
        WaitUntil(Due(start, samples, rate));
        reader?.GetAwaiter().GetResult();
        var endUtc = DateTime.UtcNow;
        double elapsed = Ms(Stopwatch.GetTimestamp() - start);
        double cpu = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        long allocatedAll = GC.GetTotalAllocatedBytes(precise: true) - processAllocated;
        var pauses = GC.GetTotalPauseDuration() - pauseStart;
        var endMemory = Observe(elapsed);
        var (currentPayload, totalPayload, distinctHeld) = Backing(world.Acquire(), history);
        Array.Clear(history);

        int sourcesBeforeRetire = world.DisturbanceCount;
        long retireStart = Stopwatch.GetTimestamp();
        var retireAllocated = GC.GetAllocatedBytesForCurrentThread();
        world.Advance(0, drops);
        var cleanup = world.Publish();
        double retireMs = Ms(Stopwatch.GetTimestamp() - retireStart);
        long retireBytes = GC.GetAllocatedBytesForCurrentThread() - retireAllocated;
        int subsequentWork = world.Advance(ActiveFlowEvidenceFixture.StepSeconds).Examined;
        var finalPublish = world.Publish();
        if (world.DisturbanceCount != 0 || world.ActiveCount != 0 || world.Acquire().DynamicOwners != 0 ||
            world.RepresentedCells != 0 || subsequentWork != 0 || finalPublish.Changed)
            throw new InvalidOperationException("Retirement must leave no source, dynamic owner or subsequent source work.");
        foreach (var point in probes)
            if (world.Acquire().Sample(point) != fixture.Authored.Sample(point))
                throw new InvalidOperationException("Retirement must restore the authored result.");
        long drainStart = Stopwatch.GetTimestamp();
        for (int s = 0; s <= drainSeconds; s++)
        {
            WaitUntil(Due(drainStart, s, 1));
            drained[s] = Observe(Ms(Stopwatch.GetTimestamp() - drainStart));
        }
        var caps = world.Capacities;
        var observed = trace?.Between(startUtc, endUtc);
        int gen0 = endMemory.Gen0 - memory[0].Gen0, gen1 = endMemory.Gen1 - memory[0].Gen1, gen2 = endMemory.Gen2 - memory[0].Gen2;
        double? maxPause = observed is { Pauses.Length: > 0 } ? observed.Pauses.Max(p => p.DurationMs) :
            observed is { Enabled: true } && pauses == TimeSpan.Zero ? 0 : null;
        double? traceTotal = observed?.Pauses.Sum(p => p.DurationMs);
        var checks = settings.Thresholds;
        double limit = 1000d / rate * checks.P99FractionOfPeriod;
        var stats = Distribution(ticks.Select(t => t.ServiceMs));
        var slope = Drift(memory);
        double? slopeLimit = slope is null ? null : Math.Max(checks.HeapSlopeFloorBytesPerMinute, slope.MedianLiveBytes * checks.HeapSlopeFractionPerMinute);
        double excess = drained[^1].ManagedEstimatedBytes - coldMemory.ManagedEstimatedBytes;
        double retireLimit = Math.Max(checks.RetirementFloorBytes, coldMemory.ManagedEstimatedBytes * checks.RetirementFraction);
        bool naturalOldCollection = drained[^1].Gen2 > endMemory.Gen2;

        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Case = scenario, MeasuredSeconds = seconds, WarmSeconds = warmSeconds, DrainSeconds = drainSeconds,
            Runtime = Runtime(), Correctness = "independent source replay over monitored current and historical samples",
            SecondsPerSimulationStep = ActiveFlowEvidenceFixture.StepSeconds, ElapsedMs = elapsed, CpuMs = cpu,
            Service = stats, Advance = Distribution(ticks.Select(t => t.AdvanceMs)), Publish = Distribution(ticks.Select(t => t.PublishMs)),
            ScheduleDelay = Distribution(ticks.Select(t => t.DelayMs)), Consumer = Distribution(readTicks.Select(t => t.ServiceMs)),
            WorkOverPeriod = ticks.Count(t => t.ServiceMs > 1000d / rate),
            FinishAfterDeadline = ticks.Count(t => t.FinishMs > t.ScheduledMs + 1000d / rate),
            ReaderFinishAfterDeadline = readTicks.Count(t => t.DelayMs + t.ServiceMs > 1000d / rate),
            Allocations = new { WriterBytes = ticks.Sum(t => t.AllocatedBytes), ProcessBytes = allocatedAll,
                WriterBytesPerUpdate = ticks.Average(t => t.AllocatedBytes), ProcessBytesPerSecond = allocatedAll * 1000d / elapsed },
            Garbage = new { Gen0 = gen0, Gen1 = gen1, Gen2 = gen2, TotalPauseMs = pauses.TotalMilliseconds,
                Trace = observed, MaximumPauseMs = maxPause, TracedTotalMs = traceTotal, DifferenceMs = traceTotal - pauses.TotalMilliseconds },
            Retention = new { CurrentPayloadBytes = currentPayload, UniqueAdditionalPayloadBytes = totalPayload - currentPayload,
                HeldPredecessors = distinctHeld },
            Retirement = new { SourcesBeforeRetire = sourcesBeforeRetire, CleanupEdits = cleanup.SubmittedEdits, CleanupMs = retireMs, AllocatedBytes = retireBytes,
                SubsequentSourceWork = subsequentWork, DynamicOwners = world.Acquire().DynamicOwners, caps.Sources, caps.Active, caps.Cells,
                caps.UndoSources, caps.UndoCells, FinalMinusPreSeedManagedBytes = excess, ExtraGen0 = drained[^1].Gen0 - endMemory.Gen0,
                ExtraGen1 = drained[^1].Gen1 - endMemory.Gen1, ExtraGen2 = drained[^1].Gen2 - endMemory.Gen2, NaturalOldCollection = naturalOldCollection },
            Screen = new { ServiceP99LimitMs = limit, ServiceP99Over = stats!.P99 > limit, PauseLimitMs = checks.MaxPauseMs,
                PauseOver = maxPause is null ? (bool?)null : maxPause > checks.MaxPauseMs, SlopeLimitBytesPerMinute = slopeLimit, Slope = slope,
                SlopeOver = slope is null ? (bool?)null : slope.BytesPerMinute > slopeLimit, RetirementLimitBytes = retireLimit,
                RetirementOver = excess > retireLimit, RetirementConditional = !naturalOldCollection },
            ColdMemory = coldMemory, EndMemory = endMemory, Memory = memory, Drained = drained, Updates = ticks, Reader = readTicks
        }));

        void Read()
        {
            for (int i = 0; i < readTicks.Length; i++)
            {
                long due = Due(start, i, rate);
                WaitUntil(due);
                long begin = Stopwatch.GetTimestamp();
                var view = world.Acquire();
                view.SamplePositions(positions, velocities);
                long finish = Stopwatch.GetTimestamp();
                int step = StepOf(view);
                if (i % rate == 0 && velocities[0] != fixture.Expected(positions[0], step))
                    throw new InvalidOperationException("Concurrent consumer acquired a different source state.");
                readTicks[i] = new(Ms(due - start), Ms(begin - due), Ms(finish - begin), view.Revision, step);
            }
        }

        int StepOf(ActiveFlowObservation view) => (int)(view.SimulationSeconds / ActiveFlowEvidenceFixture.StepSeconds);

        void Assert(ActiveFlowObservation view, ReadOnlySpan<DomainPoint> points, int noPublishedChangeStep)
        {
            int step = view.Revision == 0 ? noPublishedChangeStep : StepOf(view);
            foreach (var point in points)
                if (fixture.Expected(point, step) != view.Sample(point) || fixture.Expected(point, noPublishedChangeStep) != view.Sample(point))
                    throw new InvalidOperationException("Published or retained velocity differs from source replay.");
        }

        MemoryPoint Observe(double at)
        {
            var gc = GC.GetGCMemoryInfo();
            process.Refresh();
            return new(at, GC.GetTotalMemory(false), gc.HeapSizeBytes, gc.FragmentedBytes, gc.TotalCommittedBytes, gc.Index,
                process.WorkingSet64, GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2));
        }
    }

    private static (long Current, long Total, int Count) Backing(ActiveFlowObservation current, ActiveFlowObservation?[] history)
    {
        var views = new HashSet<ActiveFlowObservation>(ReferenceEqualityComparer.Instance) { current };
        foreach (var held in history) if (held is not null) views.Add(held);
        return (ActiveFlowObservation.MeasureStorage([current]).PayloadBytes,
            ActiveFlowObservation.MeasureStorage(views.ToArray()).PayloadBytes, views.Count - 1);
    }

    private sealed record HeapDrift(double BytesPerMinute, double MedianLiveBytes, int DistinctCollections, double SpanMs);

    private static HeapDrift? Drift(ReadOnlySpan<MemoryPoint> timeSeries)
    {
        var history = timeSeries[(timeSeries.Length / 2)..].ToArray()
            .Where(m => m.CollectionIndex > 0).DistinctBy(m => m.CollectionIndex).ToArray();
        if (history.Length < 3) return null;
        double span = history[^1].AtMs - history[0].AtMs;
        if (span < 15_000) return null;
        double time = history.Average(m => m.AtMs);
        double size = history.Average(m => m.HeapBytes - m.FragmentedBytes);
        double numerator = history.Sum(m => (m.AtMs - time) * (m.HeapBytes - m.FragmentedBytes - size));
        double denominator = history.Sum(m => (m.AtMs - time) * (m.AtMs - time));
        return new(numerator / denominator * 60_000, history.Select(m => m.HeapBytes - m.FragmentedBytes).Order().ElementAt(history.Length / 2),
            history.Length, span);
    }

    internal sealed record Latency(int Samples, double Median, double P95, double P99, double Max);

    internal static Latency? Distribution(IEnumerable<double> values)
    {
        double[] sorted = values.Order().ToArray();
        if (sorted.Length == 0) return null;
        return new(sorted.Length, At(.5), At(.95), At(.99), sorted[^1]);
        double At(double p) => sorted[(int)Math.Ceiling(sorted.Length * p) - 1];
    }

    internal static double Ms(long ticks) => ticks * (1000d / Stopwatch.Frequency);
    internal static long Due(long anchor, int i, int rate) => anchor + (long)i * Stopwatch.Frequency / rate;

    internal static void WaitUntil(long due)
    {
        for (long remaining; (remaining = due - Stopwatch.GetTimestamp()) > 0;)
        {
            double ms = Ms(remaining);
            if (ms > 2) Thread.Sleep((int)ms - 1);
            else Thread.SpinWait(32);
        }
    }
}

internal sealed class PauseTrace : EventListener
{
    private readonly Pause[] _events = new Pause[32_768];
    private readonly object _gate = new();
    private DateTime _suspend;
    private int _reason;
    private int _count, _dropped, _unpaired;

    public PauseTrace()
    {
        var runtime = EventSource.GetSources().FirstOrDefault(s => s.Name == "Microsoft-Windows-DotNETRuntime");
        if (runtime is null) return;
        EnableEvents(runtime, EventLevel.Informational, (EventKeywords)0x1);
        Enabled = true;
    }

    public bool Enabled { get; }

    public sealed record Observed(bool Enabled, int Dropped, int Unpaired, Sample[] Pauses);
    public readonly record struct Sample(double StartedMs, double DurationMs, int Reason, bool Clipped);
    private readonly record struct Pause(DateTime Start, DateTime End, int Reason);

    protected override void OnEventWritten(EventWrittenEventArgs e)
    {
        if (e.EventSource.Name != "Microsoft-Windows-DotNETRuntime" || e.EventId is not (9 or 3)) return;
        lock (_gate)
        {
            if (e.EventId == 9)
            {
                if (_suspend != default && _reason is 1 or 6) _unpaired++;
                _suspend = e.TimeStamp;
                _reason = -1;
                if (e.PayloadNames is not null && e.Payload is not null)
                    for (int i = 0; i < e.PayloadNames.Count; i++)
                        if (string.Equals(e.PayloadNames[i], "Reason", StringComparison.OrdinalIgnoreCase))
                            _reason = Convert.ToInt32(e.Payload[i]);
            }
            else
            {
                if (_suspend != default && _reason is 1 or 6)
                {
                    if (_count < _events.Length) _events[_count++] = new(_suspend, e.TimeStamp, _reason);
                    else _dropped++;
                }
                _suspend = default;
            }
        }
    }

    public Observed Between(DateTime from, DateTime to)
    {
        lock (_gate)
        {
            var observed = new List<Sample>();
            for (int i = 0; i < _count; i++)
            {
                var e = _events[i];
                if (e.End <= from || e.Start >= to) continue;
                var start = e.Start < from ? from : e.Start;
                var end = e.End > to ? to : e.End;
                if (end > start)
                    observed.Add(new((start - from).TotalMilliseconds, (end - start).TotalMilliseconds, e.Reason, start != e.Start || end != e.End));
            }
            return new(Enabled, _dropped, _unpaired, observed.ToArray());
        }
    }
}
