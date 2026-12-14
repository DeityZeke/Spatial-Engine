using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;

namespace SpatialLab.Flow;

/// <summary>A fixed-direction influence in one aligned half-open cell. Zero rate holds the strength.</summary>
public readonly record struct FlowDisturbance(CellAddress Cell, Vector3 Direction, double Strength, double StrengthPerSecond);

public readonly record struct DisturbanceEdit(long Id, FlowDisturbance? Disturbance)
{
    public static DisturbanceEdit Set(long id, FlowDisturbance disturbance) => new(id, disturbance);
    public static DisturbanceEdit Remove(long id) => new(id, null);
}

public readonly record struct ActiveFlowStep(int Examined, int Evolved, int Retired, int ChangedCells);

public readonly record struct ActiveFlowPublication(int SubmittedEdits, int AffectedOwners, bool Changed);

/// <summary>Experimental single-writer evolution over an immutable authored flow view.</summary>
public sealed class ActiveLocalFlow
{
    private sealed record CellState(SortedDictionary<long, Vector3> Members, Vector3 Value);

    private readonly Dictionary<long, FlowDisturbance> _sources = [];
    private readonly HashSet<long> _active = [];
    private readonly Dictionary<CellAddress, CellState> _cells = [];
    private readonly Dictionary<long, FlowDisturbance?> _undoSources = [];
    private readonly Dictionary<CellAddress, CellState?> _undoCells = [];
    private readonly bool _scan;
    private readonly bool _individualEdits;
    private ActiveFlowObservation _published;
    private double _committedTime;

    public ActiveLocalFlow(LocalFlowField authored) : this(authored, authored?.Layout ?? throw new ArgumentNullException(nameof(authored))) { }

    public ActiveLocalFlow(LocalFlowField authored, LocalFlowLayout dynamicLayout) : this(authored, dynamicLayout, false, false) { }

    internal ActiveLocalFlow(LocalFlowField authored, LocalFlowLayout dynamicLayout, bool scan, bool individualEdits)
    {
        ArgumentNullException.ThrowIfNull(authored);
        var config = authored.Prevailing;
        var source = FlowSource.Uniform(config.Source.Lattice, Vector3.Zero, config.Source.Region);
        _published = new(authored, new(config.WithSource(source), dynamicLayout), 0, 0);
        _scan = scan;
        _individualEdits = individualEdits;
    }

    public double SimulationSeconds { get; private set; }
    public int DisturbanceCount => _sources.Count;
    public int ActiveCount => _active.Count;
    public int RepresentedCells { get; private set; }

    /// <summary>Reads staged source state on the producer thread.</summary>
    public bool TryGetDisturbance(long id, out FlowDisturbance disturbance) => _sources.TryGetValue(id, out disturbance);

    /// <summary>Acquires one immutable observation. Readers may hold it across future producer updates.</summary>
    public ActiveFlowObservation Acquire() => Volatile.Read(ref _published);

    /// <summary>Applies commands in order, then advances their final state by finite nonnegative simulated seconds.</summary>
    public ActiveFlowStep Advance(double seconds, ReadOnlySpan<DisturbanceEdit> edits = default) => Advance(seconds, edits, null);

    internal ActiveFlowStep Advance(double seconds, ReadOnlySpan<DisturbanceEdit> edits, ActiveFlowWork? work)
    {
        long start = work is null ? 0 : Stopwatch.GetTimestamp();
        long allocated = work is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        if (!double.IsFinite(seconds) || seconds < 0 || !double.IsFinite(SimulationSeconds + seconds))
            throw new ArgumentOutOfRangeException(nameof(seconds));
        if (edits.IsEmpty && (seconds == 0 || (_scan ? _sources.Count : _active.Count) == 0))
        {
            SimulationSeconds += seconds;
            return default;
        }

        var authored = _published.Authored.Prevailing;
        Dictionary<long, FlowDisturbance?>? commanded = edits.IsEmpty ? null : new(edits.Length);
        foreach (var edit in edits)
        {
            if (edit.Disturbance is { } source)
            {
                _ = authored.ResolveResidualOwner(source.Cell);
                if (work is not null) work.InfluenceCells++;
                if (!double.IsFinite(source.Strength) || source.Strength <= 0 || !double.IsFinite(source.StrengthPerSecond))
                    throw new ArgumentOutOfRangeException(nameof(edits), "A source needs finite positive strength and a finite rate.");
                FlowVectorCodec.ValidateVector(source.Direction);
                _ = Contribution(source);
            }
            commanded![edit.Id] = edit.Disturbance;
        }
        if (work is not null) work.InfluenceTicks += Stopwatch.GetTimestamp() - start;

        var changed = new Dictionary<long, FlowDisturbance?>();
        int examined = 0, evolved = 0, retired = 0;
        long discoveryStart = work is null ? 0 : Stopwatch.GetTimestamp();
        long priorEvolution = work?.EvolutionTicks ?? 0;
        if (commanded is not null)
            foreach (var (id, source) in commanded) Evolve(id, source, commanded: true);
        if (seconds > 0)
            foreach (long id in _scan ? (IEnumerable<long>)_sources.Keys : _active)
            {
                if (commanded?.ContainsKey(id) == true) continue;
                examined++;
                Evolve(id, _sources[id], commanded: false);
            }
        if (work is not null)
        {
            long end = Stopwatch.GetTimestamp();
            work.DiscoveryTicks += end - discoveryStart - (work.EvolutionTicks - priorEvolution);
            work.Examined += examined;
            work.Evolved += evolved;
            work.Retired += retired;
            start = end;
        }

        bool allocationDetail = work is { CaptureAllocations: true };
        long contributorStart = allocationDetail ? GC.GetAllocatedBytesForCurrentThread() : 0;
        var touched = new Dictionary<CellAddress, SortedDictionary<long, Vector3>>();
        foreach (var (id, next) in changed)
        {
            FlowDisturbance? before = FindSource(id);
            if (before is { } old && next is { } replacement &&
                old.Cell == replacement.Cell && Contribution(old) == Contribution(replacement)) continue;
            if (before is { } removed) Members(removed.Cell).Remove(id);
            if (next is { } add) Members(add.Cell)[id] = Contribution(add);
        }

        // Establish all aggregates before changing pending authority.
        var outcomes = new Dictionary<CellAddress, CellState?>(touched.Count);
        foreach (var (cell, members) in touched)
        {
            Vector3 sum = default;
            foreach (var velocity in members.Values) sum = RequireFinite(sum + velocity);
            outcomes.Add(cell, members.Count == 0 ? null : new(members, sum));
        }
        long writerStart = allocationDetail ? GC.GetAllocatedBytesForCurrentThread() : 0;
        foreach (var (id, next) in changed)
        {
            _undoSources.TryAdd(id, FindSource(id));
            SetSource(id, next);
        }
        foreach (var (cell, next) in outcomes)
        {
            _undoCells.TryAdd(cell, _cells.GetValueOrDefault(cell));
            SetCell(cell, next);
        }
        SimulationSeconds += seconds;
        if (work is not null)
        {
            work.ChangedCells += touched.Count;
            work.StagingTicks += Stopwatch.GetTimestamp() - start;
            work.AdvanceBytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
            if (allocationDetail)
            {
                work.ContributorBytes += writerStart - contributorStart;
                work.WriterAuthorityBytes += GC.GetAllocatedBytesForCurrentThread() - writerStart;
            }
        }
        return new(examined, evolved, retired, touched.Count);

        void Evolve(long id, FlowDisturbance? source, bool commanded)
        {
            if (source is { StrengthPerSecond: not 0 } previous && seconds > 0)
            {
                long phase = work is null ? 0 : Stopwatch.GetTimestamp();
                double strength = previous.Strength + previous.StrengthPerSecond * seconds;
                if (!double.IsFinite(strength)) throw new OverflowException("The disturbance strength became nonfinite.");
                source = strength <= 0 ? null : previous with { Strength = strength };
                evolved++;
                if (!source.HasValue) retired++;
                if (work is not null) work.EvolutionTicks += Stopwatch.GetTimestamp() - phase;
            }
            if ((commanded || source is null || source.Value.StrengthPerSecond != 0) && FindSource(id) != source)
                changed.Add(id, source);
        }

        SortedDictionary<long, Vector3> Members(CellAddress cell)
        {
            ref var members = ref CollectionsMarshal.GetValueRefOrAddDefault(touched, cell, out bool exists);
            if (!exists) members = _cells.TryGetValue(cell, out var old) ? new(old.Members) : new();
            return members!;
        }
    }

    /// <summary>Publishes the staged velocity changes as one view. Failed validation rolls back to the last successful boundary.</summary>
    public ActiveFlowPublication Publish() => Publish(null);

    internal ActiveFlowPublication Publish(ActiveFlowWork? work)
    {
        if (_undoCells.Count == 0)
        {
            Commit();
            return default;
        }
        var before = _published;
        long start = work is null ? 0 : Stopwatch.GetTimestamp();
        long allocated = work is null ? 0 : GC.GetAllocatedBytesForCurrentThread();
        var edits = new List<FlowEdit>(_undoCells.Count);
        var owners = new HashSet<CellAddress>();
        foreach (var (cell, previous) in _undoCells)
        {
            Vector3 old = previous?.Value ?? default, next = _cells.GetValueOrDefault(cell)?.Value ?? default;
            if (old == next) continue;
            edits.Add(new(cell, next == Vector3.Zero ? FlowEditKind.RemoveOperation : FlowEditKind.SetDelta, next));
            owners.Add(before.Authored.Prevailing.ResolveResidualOwner(cell));
        }
        if (work is not null)
        {
            work.PreparationTicks += Stopwatch.GetTimestamp() - start;
            work.SubmittedEdits += edits.Count;
            work.AffectedOwners += owners.Count;
            work.PreparationBytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
        }
        if (edits.Count == 0)
        {
            Commit();
            return default;
        }
        try
        {
            var next = before.Dynamic;
            if (_individualEdits)
                foreach (var edit in edits) next = Replace(next, new ReadOnlySpan<FlowEdit>(in edit), work);
            else next = Replace(next, CollectionsMarshal.AsSpan(edits), work);

            bool allocationDetail = work is { CaptureAllocations: true };
            long compositionStart = allocationDetail ? GC.GetAllocatedBytesForCurrentThread() : 0;
            start = work is null ? 0 : Stopwatch.GetTimestamp();
            foreach (var owner in owners)
                ActiveFlowValidation.Check(before.Authored, next, owner, work);
            if (work is not null) work.CompositionTicks += Stopwatch.GetTimestamp() - start;
            long visibilityStart = allocationDetail ? GC.GetAllocatedBytesForCurrentThread() : 0;
            start = work is null ? 0 : Stopwatch.GetTimestamp();
            var observation = new ActiveFlowObservation(before.Authored, next, checked(before.Revision + 1), SimulationSeconds);
            Volatile.Write(ref _published, observation);
            Commit();
            if (work is not null)
            {
                work.VisibilityTicks += Stopwatch.GetTimestamp() - start;
                work.Publications++;
                if (allocationDetail)
                {
                    work.CompositionBytes += visibilityStart - compositionStart;
                    work.VisibilityBytes += GC.GetAllocatedBytesForCurrentThread() - visibilityStart;
                }
            }
            return new(edits.Count, owners.Count, true);
        }
        catch (OverflowException)
        {
            Rollback();
            throw;
        }
        catch (ArgumentException)
        {
            Rollback();
            throw;
        }
    }

    internal (int Sources, int Active, int Cells, int UndoSources, int UndoCells) Capacities
        => (_sources.Capacity, _active.Capacity, _cells.Capacity, _undoSources.Capacity, _undoCells.Capacity);

    private FlowDisturbance? FindSource(long id) => _sources.TryGetValue(id, out var value) ? value : null;

    private void SetSource(long id, FlowDisturbance? source)
    {
        if (source is { } value) _sources[id] = value;
        else _sources.Remove(id);
        if (source is { StrengthPerSecond: not 0 }) _active.Add(id);
        else _active.Remove(id);
    }

    private void SetCell(CellAddress cell, CellState? state)
    {
        if (_cells.TryGetValue(cell, out var before) && before.Value != Vector3.Zero) RepresentedCells--;
        if (state is null) _cells.Remove(cell);
        else
        {
            _cells[cell] = state;
            if (state.Value != Vector3.Zero) RepresentedCells++;
        }
    }

    private void Commit()
    {
        _committedTime = SimulationSeconds;
        _undoSources.Clear();
        _undoCells.Clear();
    }

    private void Rollback()
    {
        foreach (var (id, source) in _undoSources) SetSource(id, source);
        foreach (var (cell, state) in _undoCells) SetCell(cell, state);
        SimulationSeconds = _committedTime;
        Commit();
    }

    private static Vector3 Contribution(FlowDisturbance state) =>
        RequireFinite(new((float)(state.Direction.X * state.Strength), (float)(state.Direction.Y * state.Strength),
            (float)(state.Direction.Z * state.Strength)));

    internal static Vector3 RequireFinite(Vector3 value)
    {
        if (!float.IsFinite(value.X) || !float.IsFinite(value.Y) || !float.IsFinite(value.Z))
            throw new OverflowException("The disturbance produces a nonfinite Float3 velocity.");
        return value;
    }

    private static LocalFlowField Replace(LocalFlowField field, ReadOnlySpan<FlowEdit> edits, ActiveFlowWork? work)
    {
        if (work is null) return field.Apply(edits);
        long allocated = GC.GetAllocatedBytesForCurrentThread();
        var next = field.ApplyWithDiagnostics(edits, out var editWork);
        work.MutationBytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
        work.Mutations++;
        work.ValidationPasses += editWork.ValidationOwners;
        work.ValidationOperations += editWork.ValidationOperations;
        work.ValidationTicks += editWork.ValidationTicks;
        work.HierarchyTicks += editWork.HierarchyTicks;
        work.DirectoryTicks += editWork.DirectoryTicks;
        work.DirectoryBytes += editWork.DirectoryAllocatedBytes;
        if (work.CaptureAllocations)
        {
            work.HierarchyBytes += editWork.HierarchyAllocatedBytes;
            work.ValidationBytes += editWork.ValidationAllocatedBytes;
        }
        work.CopiedEntries += editWork.ReplacedBucketEntries;
        work.MutationTicks += editWork.TotalTicks;
        return next;
    }
}
