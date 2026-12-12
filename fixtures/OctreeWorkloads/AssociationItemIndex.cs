using System.Runtime.InteropServices;

namespace SpatialLab;

internal enum AssociationLayout { Coordinates, Terminals, Hash }

/// <summary>Single-owner application fixture. Finish makes staged membership available for queries.</summary>
internal sealed class AssociationItemIndex : IWorkloadItemIndex
{
    private readonly WorkloadItem[] _items;
    private readonly Dictionary<GridPoint, MutableAssociationSlot>? _coordinates;
    private readonly Dictionary<GridPoint, MutableAssociationTerminal>? _terminals;
    private readonly HashSet<GridPoint>? _dirtyTerminals;
    private readonly HierarchicalBrickGrid? _presence;
    private readonly OrderedItemScratch _scratch = new();
    private readonly DistanceOptions _options;
    private readonly int _shift;
    private int _count;

    public AssociationItemIndex(WorkloadItem[] items, AssociationLayout layout,
        DistanceOptions? options = null, int hashShift = AssociationQueries.Shift, bool groupedPresence = true)
    {
        _items = items;
        _options = options ?? AssociationQueries.MaskedNearest;
        ArgumentOutOfRangeException.ThrowIfLessThan(hashShift, AssociationQueries.Shift);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hashShift, 20);
        _shift = layout == AssociationLayout.Hash ? hashShift : AssociationQueries.Shift;
        if (layout != AssociationLayout.Hash)
            _presence = AssociationQueries.CreatePresence();
        if (layout == AssociationLayout.Terminals)
        {
            _terminals = [];
            if (groupedPresence) _dirtyTerminals = [];
        }
        else
            _coordinates = [];
    }

    public int FrontierCapacity => _scratch.Regions.Capacity;
    public int ResultCapacity => _scratch.ResultCapacity;
    public long FirstArrivals { get; private set; }
    public long LastDepartures { get; private set; }
    public long PresenceWrites { get; private set; }
    public long AssociationBytes() => _terminals is { } terminals
        ? 80 + terminals.EnsureCapacity(0) * 44L + terminals.Values.Sum(t => t.BackingBytes())
        : 80 + _coordinates!.EnsureCapacity(0) * 52L + _coordinates.Values.Sum(slot => slot.OverflowBytes);

    public void Move(int id, WorkloadItem next)
    {
        var previous = _items[id];
        if (previous == next)
            return;
        var destination = AssociationQueries.Bin(next.Center, _shift);
        if (AssociationQueries.Bin(previous.Center, _shift) == destination)
        {
            _items[id] = next;
            return;
        }
        Validate(destination);
        Remove(id);
        _items[id] = next;
        Add(id);
    }

    public void Add(int id)
    {
        var bin = AssociationQueries.Bin(_items[id].Center, _shift);
        Validate(bin);
        bool first;
        if (_terminals is { } terminals)
        {
            var key = BrickCoordinates.OfCell(bin);
            ref var terminal = ref CollectionsMarshal.GetValueRefOrAddDefault(terminals, key, out _);
            terminal ??= new();
            first = terminal.Add(BrickCoordinates.LocalIndex(bin), id);
            if (first) StageTerminal(key, bin, true);
        }
        else
        {
            ref var slot = ref CollectionsMarshal.GetValueRefOrAddDefault(_coordinates!, bin, out var present);
            first = !present;
            if (present) slot.Add(id);
            else slot = new(id);
            if (first) WriteCell(bin, true);
        }
        if (first) FirstArrivals++;
        _count++;
    }

    public void Remove(int id)
    {
        var bin = AssociationQueries.Bin(_items[id].Center, _shift);
        bool last;
        if (_terminals is { } terminals)
        {
            var key = BrickCoordinates.OfCell(bin);
            var terminal = terminals[key];
            last = terminal.Remove(BrickCoordinates.LocalIndex(bin), id);
            if (last)
            {
                if (terminal.Mask == 0 && _dirtyTerminals is null) terminals.Remove(key);
                StageTerminal(key, bin, false);
            }
        }
        else
        {
            ref var slot = ref CollectionsMarshal.GetValueRefOrNullRef(_coordinates!, bin);
            if (System.Runtime.CompilerServices.Unsafe.IsNullRef(ref slot))
                throw new InvalidOperationException("The association bin is empty.");
            last = slot.Remove(id);
            if (last)
            {
                _coordinates!.Remove(bin);
                WriteCell(bin, false);
            }
        }
        if (last) LastDepartures++;
        _count--;
    }

    private void Validate(GridPoint bin)
    {
        BrickCoordinates.ValidateCell(TreeCoordinates.RootMin(bin, _shift - AssociationQueries.Shift));
    }

    private void StageTerminal(GridPoint terminal, GridPoint bin, bool occupied)
    {
        if (_dirtyTerminals is { } dirty) dirty.Add(terminal);
        else WriteCell(bin, occupied);
    }

    private void WriteCell(GridPoint bin, bool occupied)
    {
        if (_presence is null)
            return;
        _presence.SetCell(bin, occupied);
        PresenceWrites++;
    }

    public void Finish()
    {
        if (_presence is null)
            return;
        if (_dirtyTerminals is { Count: > 0 } dirty)
        {
            var view = _presence.Published;
            foreach (var key in dirty)
            {
                ulong mask = _terminals!.GetValueOrDefault(key)?.Mask ?? 0;
                if (mask == 0) _terminals!.Remove(key);
                if (mask == view.GetBrick(key).Block.Mask)
                    continue;
                _presence.SetBrick(key, new(mask));
                PresenceWrites++;
            }
            dirty.Clear();
        }
        _presence.Publish();
    }

    public void Range(GridBounds query, List<int> candidates, ref ItemQueryWork work) => Range(query, candidates, ref work, default(RegionBox));

    public void Range<TPredicate>(GridBounds query, List<int> candidates, ref ItemQueryWork work, TPredicate predicate)
        where TPredicate : struct, IRegionPredicate
    {
        if (_presence is { } presence)
        {
            AssociationQueries.Range(presence.Published, query, new Source(this), candidates, ref work, predicate);
            return;
        }
        if (RegionGeometry.Empty(query))
            return;
        var bins = AssociationQueries.Bins(query, _shift);
        var directory = _coordinates!;
        double volume = (double)(bins.Max.X - bins.Min.X) * (bins.Max.Y - bins.Min.Y) * (bins.Max.Z - bins.Min.Z);
        if (volume <= directory.Count)
        {
            for (long z = bins.Min.Z; z < bins.Max.Z; z++)
            for (long y = bins.Min.Y; y < bins.Max.Y; y++)
            for (long x = bins.Min.X; x < bins.Max.X; x++)
            {
                work.Regions++;
                if (directory.TryGetValue(new(x, y, z), out var slot))
                    Append(slot, candidates, ref work);
            }
        }
        else
        {
            foreach (var (bin, slot) in directory)
            {
                work.Regions++;
                if (WorkloadGeometry.Contains(bins, bin))
                    Append(slot, candidates, ref work);
            }
        }
    }

    private static void Append(MutableAssociationSlot slot, List<int> output, ref ItemQueryWork work)
    {
        var ids = slot.Members;
        ids.CopyTo(output);
        work.Candidates += ids.Count;
    }

    public void Nearest(GridPoint center, int count, List<int> output, ref ItemQueryWork work)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        count = Math.Min(count, _count);
        if (count == 0)
            return;
        if (_presence is { } presence)
        {
            AssociationQueries.Nearest(presence.Published, center, count, new Source(this), _scratch, _options, output, ref work);
            return;
        }
        _scratch.Reset(count, inline: true);
        // A hash has no ordering across occupied keys. Reject bins conservatively before reading payload.
        var metric = new LatticeDistance(center, AssociationQueries.Shift, default);
        int extraShift = _shift - AssociationQueries.Shift;
        foreach (var (bin, slot) in _coordinates!)
        {
            work.Regions++;
            if (metric.Lower(TreeCoordinates.RootMin(bin, extraShift), extraShift) > _scratch.Cutoff)
                continue;
            var ids = slot.Members;
            for (int i = 0; i < ids.Count; i++)
            {
                int id = ids[i];
                _scratch.Offer(new(metric.Point(_items[id].Center), id), null);
            }
            work.Candidates += ids.Count;
            work.PayloadReads += ids.Count;
        }
        _scratch.Write(output);
    }

    public long BackingBytes()
    {
        var account = new SnapshotAccounting();
        _presence?.Published.Account(account);
        return account.ReservedBytes + account.GroupHeaderEstimateBytes + AssociationBytes();
    }

    private struct Source(AssociationItemIndex index) : IAssociationSource
    {
        private GridPoint _last;
        private MutableAssociationTerminal? _terminal;

        public WorkloadItem Item(int id) => index._items[id];

        public AssociationMembers At(GridPoint bin)
        {
            if (index._terminals is not { } terminals)
                return index._coordinates![bin].Members;
            var key = BrickCoordinates.OfCell(bin);
            if (_terminal is null || _last != key)
            {
                _last = key;
                _terminal = terminals[key];
            }
            return _terminal.At(BrickCoordinates.LocalIndex(bin));
        }
    }
}
