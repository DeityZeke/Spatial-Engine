using System.Diagnostics;
using System.Numerics;

namespace SpatialLab;

internal readonly record struct ObjectPublishWork(int Objects, int PayloadPages, int Terminals, int AssociationPartitions,
    int PresenceWrites, long PayloadCopiedBytes, long DirectoryCopiedBytes, long AssociationRebuiltBytes);

internal sealed class ObjectPublishTrace
{
    public long ClassificationTicks, AssociationTicks, PayloadTicks, PresenceTicks, SwapTicks;
}

/// <summary>One writer stages chronological edits. Readers acquire one immutable object revision.</summary>
internal sealed class CoherentObjectWriter
{
    private readonly HierarchicalBrickGrid _presence = AssociationQueries.CreatePresence();
    private readonly Dictionary<int, ObjectEntry> _pending = [];
    private CoherentObjectView _published;

    public CoherentObjectWriter(int capacity, int pageSize = 32, int partitions = 256)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        if (!BitOperations.IsPow2(partitions))
            throw new ArgumentOutOfRangeException(nameof(partitions));
        _published = new(0, 0, _presence.Published, new(partitions), new(capacity, pageSize));
    }

    public CoherentObjectView Acquire() => Volatile.Read(ref _published);
    public ObjectPublishWork LastWork { get; private set; }

    public ObjectHandle Create(int id, WorkloadItem item)
    {
        var prior = Entry(id);
        if (prior.Active)
            throw new InvalidOperationException("The object slot is occupied.");
        Validate(item);
        int generation = checked(1 - prior.Generation);
        Stage(id, new(item, generation));
        return new(id, generation);
    }

    public void Move(ObjectHandle handle, WorkloadItem item)
    {
        RequireActive(handle);
        Validate(item);
        Stage(handle.Id, new(item, handle.Generation));
    }

    public void Remove(ObjectHandle handle)
    {
        RequireActive(handle);
        Stage(handle.Id, new(default, -handle.Generation));
    }

    private static void Validate(WorkloadItem item)
    {
        if ((uint)item.Half > ItemWorkload.LargestHalf)
            throw new ArgumentOutOfRangeException(nameof(item), "The comparison uses bounded object extents.");
        BrickCoordinates.ValidateCell(AssociationQueries.Bin(item.Center));
    }

    private ObjectEntry Entry(int id)
    {
        if ((uint)id >= (uint)_published.Payload.Capacity)
            throw new ArgumentOutOfRangeException(nameof(id));
        return _pending.TryGetValue(id, out var entry) ? entry : _published.Payload.Entry(id);
    }

    private void RequireActive(ObjectHandle handle)
    {
        var entry = Entry(handle.Id);
        if (!entry.Active || entry.Generation != handle.Generation)
            throw new InvalidOperationException("The object handle is stale.");
    }

    private void Stage(int id, ObjectEntry entry)
    {
        if (_published.Payload.Entry(id) == entry)
            _pending.Remove(id);
        else
            _pending[id] = entry;
    }

    public CoherentObjectView Publish(ObjectPublishTrace? trace = null)
    {
        var prior = _published;
        if (_pending.Count == 0)
        {
            LastWork = default;
            return prior;
        }

        long start = trace is null ? 0 : Stopwatch.GetTimestamp();
        var grouped = new Dictionary<GridPoint, Dictionary<int, List<int>>>();
        int count = prior.Count;
        foreach (var (id, next) in _pending)
        {
            var before = prior.Payload.Entry(id);
            var source = AssociationQueries.Bin(before.Item.Center);
            var target = AssociationQueries.Bin(next.Item.Center);
            count += (next.Active ? 1 : 0) - (before.Active ? 1 : 0);
            if (before.Active && next.Active && source == target)
                continue;
            if (before.Active && !Members(source).Remove(id))
                throw new InvalidOperationException("Published membership is inconsistent.");
            if (next.Active)
                Members(target).Add(id);
        }
        long classified = trace is null ? 0 : Stopwatch.GetTimestamp();
        var rebuilt = new Dictionary<GridPoint, ImmutableAssociationTerminal?>(grouped.Count);
        foreach (var (terminal, bins) in grouped)
        {
            foreach (var ids in bins.Values)
                ids.Sort();
            rebuilt.Add(terminal, ImmutableAssociationTerminal.Apply(prior.Associations.At(terminal), bins));
        }
        var associations = prior.Associations.Apply(rebuilt, out int parts, out long directoryBytes, out long associationBytes);
        long associated = trace is null ? 0 : Stopwatch.GetTimestamp();
        var payload = prior.Payload.Apply(_pending, out int pages, out long payloadBytes);
        long copied = trace is null ? 0 : Stopwatch.GetTimestamp();

        int writes = 0;
        foreach (var (key, terminal) in rebuilt)
        {
            ulong mask = terminal?.Mask ?? 0;
            if (mask == prior.Presence.GetBrick(key).Block.Mask)
                continue;
            _presence.SetBrick(key, new(mask));
            writes++;
        }
        var presence = _presence.Publish();
        long staged = trace is null ? 0 : Stopwatch.GetTimestamp();
        var nextView = new CoherentObjectView(checked(prior.Revision + 1), count, presence, associations, payload);
        LastWork = new(_pending.Count, pages, rebuilt.Count, parts, writes, payloadBytes, directoryBytes, associationBytes);
        _pending.Clear();
        Volatile.Write(ref _published, nextView);
        if (trace is not null)
        {
            trace.ClassificationTicks += classified - start;
            trace.AssociationTicks += associated - classified;
            trace.PayloadTicks += copied - associated;
            trace.PresenceTicks += staged - copied;
            trace.SwapTicks += Stopwatch.GetTimestamp() - staged;
        }
        return nextView;

        List<int> Members(GridPoint bin)
        {
            var key = BrickCoordinates.OfCell(bin);
            if (!grouped.TryGetValue(key, out var changed))
                grouped.Add(key, changed = []);
            int bit = BrickCoordinates.LocalIndex(bin);
            if (!changed.TryGetValue(bit, out var members))
            {
                var terminal = prior.Associations.At(key);
                var existing = terminal is null ? default : terminal.At(bit);
                members = new(existing.Count + 1);
                existing.CopyTo(members);
                changed.Add(bit, members);
            }
            return members;
        }
    }
}
