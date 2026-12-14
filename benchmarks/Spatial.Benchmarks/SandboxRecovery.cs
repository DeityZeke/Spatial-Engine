using System.Diagnostics;
using System.Text.Json;
using SpatialLab.Flow;
using static SpatialLab.ActiveFlowEvidence;

namespace SpatialLab;

internal static partial class SandboxRuntimeDiagnostic
{
    private readonly record struct RecoveryMemory(double AtMs, SandboxWindowsTiming.MemorySample Heap, long WorkingSet,
        long PrivateBytes, long Allocated, int Sources, int Active, int RepresentedCells, int DynamicOwners,
        int Held, int SourceCapacity, int ActiveCapacity, int CellCapacity, int UndoSourceCapacity, int UndoCellCapacity);

    public static void Recovery(string manifest, int ownership)
    {
        var plan = ReadPlan(manifest);
        var scenario = Scenario(plan, ownership);
        if (plan.RecoveryCyclesPerOwnership is < 1 or > 3) throw new ArgumentOutOfRangeException(nameof(plan.RecoveryCyclesPerOwnership));
        var fixture = new ActiveFlowEvidenceFixture(scenario.Shape, scenario.Population, scenario.Active);
        var world = new ActiveLocalFlow(fixture.Authored, LocalFlowLayout.Compressed);
        var drops = fixture.Seed.Select(source => DisturbanceEdit.Remove(source.Id)).ToArray();
        var history = new ActiveFlowObservation?[ownership];
        var natural = new RecoveryMemory[plan.RecoveryCyclesPerOwnership][];
        var activeMemory = new RecoveryMemory[plan.RecoveryCyclesPerOwnership][];
        for (int i = 0; i < plan.RecoveryCyclesPerOwnership; i++)
        {
            natural[i] = new RecoveryMemory[plan.RetirementSeconds + 1];
            activeMemory[i] = new RecoveryMemory[plan.SustainedSeconds + 1];
        }
        using var process = Process.GetCurrentProcess();
        var cycles = new List<object>(plan.RecoveryCyclesPerOwnership);
        int warm = scenario.Hz * plan.WarmSeconds;
        var initial = Collected();
        Activate();
        Run(warm, 0, null);
        Retire();
        var baseline = Collected();
        for (int cycle = 0; cycle < plan.RecoveryCyclesPerOwnership; cycle++)
        {
            Activate();
            Run(warm, 0, null);
            Assert(fixture, world.Acquire(), warm);
            var measured = Run(scenario.Hz * plan.SustainedSeconds, warm, activeMemory[cycle]);
            Assert(fixture, world.Acquire(), warm + scenario.Hz * plan.SustainedSeconds);
            var storage = Storage();
            long retireStart = Stopwatch.GetTimestamp();
            Retire();
            double retiredIn = Ms(Stopwatch.GetTimestamp() - retireStart);
            long drain = Stopwatch.GetTimestamp();
            for (int second = 0; second < natural[cycle].Length; second++)
            {
                WaitUntil(Due(drain, second, 1));
                natural[cycle][second] = Sample(Ms(Stopwatch.GetTimestamp() - drain));
            }
            var post = Collected();
            cycles.Add(new { Cycle = cycle + 1, MeasuredMs = measured, Storage = storage, RetireMs = retiredIn,
                Active = activeMemory[cycle], Natural = natural[cycle], PostCollection = post });
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            Case = scenario, Runtime = Runtime(), Priority = process.PriorityClass.ToString(), Timer = SandboxWindowsTiming.ReadTimer(),
            plan.WarmSeconds, plan.SustainedSeconds, plan.RetirementSeconds, Initial = initial, WarmedRetiredBaseline = baseline,
            AuthoredPayloadBytes = ActiveFlowObservation.MeasureStorage([world.Acquire()]).PayloadBytes, Cycles = cycles
        }));

        void Activate()
        {
            if (world.ActiveCount != 0 || history.Any(v => v is not null)) throw new InvalidOperationException("Recovery fixture is still active.");
            world.Advance(0, fixture.Seed);
            world.Publish();
        }

        double Run(int count, int offset, RecoveryMemory[]? samples)
        {
            long begin = Stopwatch.GetTimestamp();
            if (samples is not null) samples[0] = Sample(0);
            for (int i = 0; i < count; i++)
            {
                WaitUntil(Due(begin, i, scenario.Hz));
                AdvanceAndRetain(world, fixture, history, offset + i + 1);
                if (samples is not null && (i + 1) % scenario.Hz == 0)
                    samples[(i + 1) / scenario.Hz] = Sample(Ms(Stopwatch.GetTimestamp() - begin));
            }
            WaitUntil(Due(begin, count, scenario.Hz));
            return Ms(Stopwatch.GetTimestamp() - begin);
        }

        void Retire()
        {
            Array.Clear(history);
            world.Advance(0, drops);
            world.Publish();
            if (world.DisturbanceCount != 0 || world.ActiveCount != 0 || world.RepresentedCells != 0 ||
                world.Acquire().DynamicOwners != 0 || world.Advance(ActiveFlowEvidenceFixture.StepSeconds).Examined != 0 || world.Publish().Changed)
                throw new InvalidOperationException("Recovery fixture retained dynamic authority or subsequent active work.");
            var point = fixture.Lattice.GetCenter(fixture.Seed[0].Disturbance!.Value.Cell);
            if (world.Acquire().Sample(point) != fixture.Authored.Sample(point)) throw new InvalidOperationException("Retired velocity differs from authored flow.");
        }

        object Storage()
        {
            var current = world.Acquire();
            var all = new List<ActiveFlowObservation> { current };
            foreach (var view in history) if (view is not null) all.Add(view);
            return new { Current = ActiveFlowObservation.MeasureStorage([current]),
                WithHistory = ActiveFlowObservation.MeasureStorage(all.ToArray()), Held = all.Count - 1 };
        }

        RecoveryMemory Sample(double at)
        {
            process.Refresh();
            var caps = world.Capacities;
            return new(at, SandboxWindowsTiming.Memory(), process.WorkingSet64, process.PrivateMemorySize64,
                GC.GetTotalAllocatedBytes(true), world.DisturbanceCount, world.ActiveCount, world.RepresentedCells,
                world.Acquire().DynamicOwners, history.Count(v => v is not null), caps.Sources, caps.Active, caps.Cells, caps.UndoSources, caps.UndoCells);
        }

        RecoveryMemory Collected()
        {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: false);
            return Sample(0);
        }
    }
}
