using System.Diagnostics;
using System.Text.Json;
using SpatialLab.Flow;
using static SpatialLab.ActiveFlowEvidence;

namespace SpatialLab;

internal static partial class SandboxRuntimeDiagnostic
{
    private sealed record TimerPlan(int ScopedMilliseconds);
    private sealed record RecoveryPlan(string SourceManifest, int WarmSeconds, int SustainedSeconds, int RetirementSeconds,
        int RecoveryCyclesPerOwnership, double ServiceTailMs, TimerPlan Timer);
    private readonly record struct WriterTick(double DueMs, double BeginMs, double AdvanceMs, double FinishMs,
        double? CpuMs, ulong? CpuCycles, long Bytes, int Evolved, int Writes);
    private readonly record struct Load(int Id, string Name, double CpuMs);

    public static void Timer(string manifest, int ownership, string pacing)
    {
        var plan = ReadPlan(manifest);
        var scenario = Scenario(plan, ownership);
        bool paced = pacing is "default" or "timer1";
        if (!paced && pacing != "unpaced") throw new ArgumentException("Use default, timer1 or unpaced.", nameof(pacing));
        var fixture = new ActiveFlowEvidenceFixture(scenario.Shape, scenario.Population, scenario.Active);
        var world = fixture.Create();
        int rate = scenario.Hz, warm = plan.WarmSeconds * rate;
        var history = new ActiveFlowObservation?[ownership];
        var ticks = new WriterTick[plan.SustainedSeconds * rate];
        using var process = Process.GetCurrentProcess();
        using var pauses = new PauseTrace();
        var probeCost = MeasureThreadProbe();
        var loadStart = Background();
        using var timer = new SandboxWindowsTiming.TimerPeriod(pacing == "timer1" ? (uint)plan.Timer.ScopedMilliseconds : 0);
        long warmStart = Stopwatch.GetTimestamp();
        for (int i = 1; i <= warm; i++)
        {
            WaitUntil(Due(warmStart, i - 1, rate));
            AdvanceAndRetain(world, fixture, history, i);
        }
        Assert(fixture, world.Acquire(), warm);

        var cpuStart = process.TotalProcessorTime;
        var gcStart = SandboxWindowsTiming.Memory();
        long bytesStart = GC.GetTotalAllocatedBytes(true);
        var pauseStart = GC.GetTotalPauseDuration();
        var utcStart = DateTime.UtcNow;
        long start = Stopwatch.GetTimestamp();
        for (int i = 0; i < ticks.Length; i++)
        {
            long due = paced ? Due(start, i, rate) : Stopwatch.GetTimestamp();
            if (paced) WaitUntil(due);
            var cpuBefore = SandboxWindowsTiming.ReadThread();
            long bytes = GC.GetAllocatedBytesForCurrentThread();
            long begin = Stopwatch.GetTimestamp();
            var predecessor = world.Acquire();
            var step = world.Advance(ActiveFlowEvidenceFixture.StepSeconds, fixture.Commands(warm + i + 1));
            long middle = Stopwatch.GetTimestamp();
            var published = world.Publish();
            var view = world.Acquire();
            Retain(history, predecessor, published.Changed);
            long finish = Stopwatch.GetTimestamp();
            var cpuAfter = SandboxWindowsTiming.ReadThread();
            double? cpuMs = (cpuAfter.Cpu100Ns - cpuBefore.Cpu100Ns) / 10_000d;
            ticks[i] = new(Ms(due - start), Ms(begin - start), Ms(middle - begin), Ms(finish - start),
                cpuMs, cpuAfter.Cycles >= cpuBefore.Cycles ? cpuAfter.Cycles - cpuBefore.Cycles : null,
                GC.GetAllocatedBytesForCurrentThread() - bytes, step.Evolved, published.SubmittedEdits);
            if ((i + 1) % rate == 0)
            {
                Assert(fixture, view, warm + i + 1);
                foreach (var held in history)
                    if (held is not null) Assert(fixture, held, (int)(held.SimulationSeconds / ActiveFlowEvidenceFixture.StepSeconds), 1);
            }
        }
        if (paced) WaitUntil(Due(start, ticks.Length, rate));
        long end = Stopwatch.GetTimestamp();
        var utcEnd = DateTime.UtcNow;
        long processBytes = GC.GetTotalAllocatedBytes(true) - bytesStart;
        double gcPauseMs = (GC.GetTotalPauseDuration() - pauseStart).TotalMilliseconds;
        var gcEnd = SandboxWindowsTiming.Memory();
        double processCpuMs = (process.TotalProcessorTime - cpuStart).TotalMilliseconds;
        timer.Dispose();
        var load = Background().Where(p => loadStart.TryGetValue(p.Key, out var old) && old.Name == p.Value.Name)
            .Select(p => new Load(p.Key, p.Value.Name, p.Value.CpuMs - loadStart[p.Key].CpuMs))
            .OrderByDescending(p => p.CpuMs).Take(8).ToArray();
        var trace = pauses.Between(utcStart, utcEnd);
        var overlap = ticks.Select(tick => trace.Pauses.Sum(p => Math.Max(0,
            Math.Min(tick.FinishMs, p.StartedMs + p.DurationMs) - Math.Max(tick.BeginMs, p.StartedMs)))).ToArray();
        var indexed = ticks.Select((tick, index) => (tick, index)).ToArray();
        var slow = indexed.Where(x => x.tick.FinishMs - x.tick.BeginMs >= plan.ServiceTailMs).ToArray();
        double elapsed = Ms(end - start);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Case = scenario, Pacing = pacing, Period = new { timer.Before, timer.During, timer.After }, Runtime = Runtime(),
            Machine = new { Os = Environment.OSVersion.VersionString, Cpu = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER"),
                Environment.ProcessorCount, Priority = process.PriorityClass.ToString(), WriterThread = SandboxWindowsTiming.ThreadId() },
            ElapsedMs = elapsed, CpuMs = processCpuMs, ProbeCost = probeCost, WarmSteps = warm, Samples = ticks.Length,
            ClockAlignmentDriftMs = (utcEnd - utcStart).TotalMilliseconds - elapsed,
            Wake = paced ? Distribution(ticks.Select(t => t.BeginMs - t.DueMs)) : null,
            Service = Distribution(ticks.Select(t => t.FinishMs - t.BeginMs)),
            Publish = Distribution(ticks.Select(t => t.FinishMs - t.BeginMs - t.AdvanceMs)),
            ThreadCpu = Distribution(ticks.Where(t => t.CpuMs.HasValue).Select(t => t.CpuMs!.Value)),
            ThreadCycles = Distribution(ticks.Where(t => t.CpuCycles.HasValue).Select(t => (double)t.CpuCycles!.Value)),
            WriterCpuMs = ticks.Sum(t => t.CpuMs), DeadlineMisses = paced ? ticks.Count(t => t.FinishMs - t.DueMs > 1000d / rate) : (int?)null,
            Slow = new { Count = slow.Length, PairedGc = slow.Count(x => overlap[x.index] > 0), GcOverlapMs = slow.Sum(x => overlap[x.index]),
                WallMs = slow.Sum(x => x.tick.FinishMs - x.tick.BeginMs), CpuMs = slow.Sum(x => x.tick.CpuMs),
                Cycles = Distribution(slow.Where(x => x.tick.CpuCycles.HasValue).Select(x => (double)x.tick.CpuCycles!.Value)) },
            ProcessBytes = processBytes, ProcessMiBPerSecond = processBytes * 1000d / elapsed / 1_048_576,
            WriterBytes = ticks.Sum(t => t.Bytes), WriterEvolved = ticks.Sum(t => t.Evolved), WriterWrites = ticks.Sum(t => t.Writes),
            Gc = new { TotalPauseMs = gcPauseMs, Before = gcStart, After = gcEnd, Trace = trace }, Background = load,
            GcOverlapMs = overlap, Updates = ticks
        }));
    }

    private static RecoveryPlan ReadPlan(string manifest) => JsonSerializer.Deserialize<RecoveryPlan>(File.ReadAllText(manifest))!;

    private static SustainedCase Scenario(RecoveryPlan plan, int ownership)
    {
        if (ownership is not (0 or 8)) throw new ArgumentOutOfRangeException(nameof(ownership));
        return Settings.Read(plan.SourceManifest).Sustained.Single(s => s.Id == (ownership == 0 ? "full-current-60" : "full-held-60"));
    }

    private static void AdvanceAndRetain(ActiveLocalFlow world, ActiveFlowEvidenceFixture fixture, ActiveFlowObservation?[] history, int step)
    {
        var before = world.Acquire();
        world.Advance(ActiveFlowEvidenceFixture.StepSeconds, fixture.Commands(step));
        Retain(history, before, world.Publish().Changed);
    }

    private static void Retain(ActiveFlowObservation?[] history, ActiveFlowObservation before, bool changed)
    {
        if (changed && history.Length != 0) history[(int)(before.Revision % history.Length)] = before;
    }

    private static void Assert(ActiveFlowEvidenceFixture fixture, ActiveFlowObservation view, int step, int count = 4)
    {
        ReadOnlySpan<DomainPoint> probes = [new(-15.5, .5, .5), new(.5, .5, .5), new(16.5, .5, .5), new(47.5, 15.5, 15.5)];
        foreach (var point in probes[..count])
            if (view.Sample(point) != fixture.Expected(point, step))
                throw new InvalidOperationException("Diagnostic view differs from the frozen independent replay.");
    }

    private static object MeasureThreadProbe()
    {
        var ticks = new double[256];
        var cpu = new double[256];
        _ = SandboxWindowsTiming.ReadThread();
        for (int i = 0; i < ticks.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            var first = SandboxWindowsTiming.ReadThread();
            var second = SandboxWindowsTiming.ReadThread();
            ticks[i] = Ms(Stopwatch.GetTimestamp() - start);
            cpu[i] = (second.Cpu100Ns - first.Cpu100Ns) / 10_000d ?? 0;
        }
        return new { PairElapsed = Distribution(ticks), EmptyCpuBracket = Distribution(cpu) };
    }

    private static Dictionary<int, Load> Background()
    {
        var result = new Dictionary<int, Load>();
        foreach (var process in Process.GetProcesses())
        {
            using var owner = process;
            try
            {
                int id = process.Id;
                if (id == 0 || id == Environment.ProcessId) continue;
                result[id] = new(id, process.ProcessName, process.TotalProcessorTime.TotalMilliseconds);
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
        }
        return result;
    }
}
