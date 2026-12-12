namespace SpatialLab;

internal sealed class ObjectQueryScratch
{
    public readonly List<int> Candidates = [];
    public readonly OrderedItemScratch Nearest = new();
}

internal sealed class CoherentObjectView(long revision, int count, TreeSnapshot presence, ImmutableAssociationDirectory associations,
    ObjectPayloadPages payload)
{
    public long Revision { get; } = revision;
    public int Count { get; } = count;
    internal TreeSnapshot Presence { get; } = presence;
    internal ImmutableAssociationDirectory Associations { get; } = associations;
    internal ObjectPayloadPages Payload { get; } = payload;

    public bool TryGet(ObjectHandle handle, out WorkloadItem item)
    {
        if ((uint)handle.Id < (uint)Payload.Capacity)
        {
            var entry = Payload.Entry(handle.Id);
            if (entry.Active && entry.Generation == handle.Generation)
            {
                item = entry.Item;
                return true;
            }
        }
        item = default;
        return false;
    }

    public void Range(GridBounds box, List<int> output, ObjectQueryScratch scratch, ref ItemQueryWork work, bool points = false)
    {
        if (RegionGeometry.Empty(box))
            return;
        var candidates = scratch.Candidates;
        candidates.Clear();
        var envelope = points ? box : WorkloadGeometry.Expand(box, ItemWorkload.LargestHalf);
        AssociationQueries.Range(Presence, envelope, new Source(this), candidates, ref work, default(RegionBox));
        int start = output.Count;
        foreach (int id in candidates)
        {
            var item = Payload.Entry(id).Item;
            work.PayloadReads++;
            if (points ? WorkloadGeometry.Contains(box, item.Center) : WorkloadGeometry.Intersects(box, item.Bounds))
                output.Add(id);
        }
        output.Sort(start, output.Count - start, null);
    }

    public void Nearest(GridPoint center, int limit, List<int> output, ObjectQueryScratch scratch, ref ItemQueryWork work) =>
        AssociationQueries.Nearest(Presence, center, Math.Min(limit, Count), new Source(this), scratch.Nearest,
            AssociationQueries.MaskedNearest, output, ref work);

    public void Overlaps(ObjectHandle source, List<int> output, ObjectQueryScratch scratch, ref ItemQueryWork work)
    {
        if (!TryGet(source, out var item))
            return;
        int start = output.Count;
        Range(item.Bounds, output, scratch, ref work);
        int i = output.BinarySearch(start, output.Count - start, source.Id, null);
        if (i >= 0)
            output.RemoveAt(i);
    }

    public AssociationMembers Members(GridPoint bin)
    {
        var terminal = Associations.At(BrickCoordinates.OfCell(bin));
        return terminal is null ? default : terminal.At(BrickCoordinates.LocalIndex(bin));
    }

    public void Account(ObjectBackingAccount account)
    {
        if (!account.Seen.Add(this))
            return;
        Presence.Account(account.Presence);
        Associations.Account(account);
        Payload.Account(account);
    }

    private struct Source(CoherentObjectView view) : IAssociationSource
    {
        private GridPoint _last;
        private ImmutableAssociationTerminal? _terminal;

        public WorkloadItem Item(int id) => view.Payload.Entry(id).Item;

        public AssociationMembers At(GridPoint bin)
        {
            var key = BrickCoordinates.OfCell(bin);
            if (_terminal is null || _last != key)
            {
                _last = key;
                _terminal = view.Associations.At(key) ?? throw new InvalidOperationException("Missing occupied terminal.");
            }
            return _terminal.At(BrickCoordinates.LocalIndex(bin));
        }
    }
}

internal sealed class PreparedObjectBin(GridPoint bin)
{
    private ImmutableAssociationTerminal? _membership;
    private int[] _ids = [];
    private GridPoint[] _positions = [];
    private object?[] _dependencies = [];
    public ReadOnlySpan<int> IDs => _ids;
    public ReadOnlySpan<GridPoint> Positions => _positions;
    public long BackingBytes => 128 + _ids.LongLength * 36;

    public (bool Membership, bool Positions) Refresh(CoherentObjectView view)
    {
        var terminal = view.Associations.At(BrickCoordinates.OfCell(bin));
        bool membershipChanged = !ReferenceEquals(_membership, terminal);
        if (membershipChanged)
        {
            var members = terminal is null ? default : terminal.At(BrickCoordinates.LocalIndex(bin));
            _ids = new int[members.Count];
            for (int i = 0; i < _ids.Length; i++)
                _ids[i] = members[i];
            _positions = new GridPoint[members.Count];
            _dependencies = new object?[members.Count];
            _membership = terminal;
        }

        bool positionsChanged = false;
        for (int i = 0; i < _ids.Length; i++)
        {
            int id = _ids[i];
            var dependency = view.Payload.Dependency(id);
            if (ReferenceEquals(_dependencies[i], dependency))
                continue;
            positionsChanged = true;
            _positions[i] = view.Payload.Entry(id).Item.Center;
            _dependencies[i] = dependency;
        }
        return (membershipChanged, positionsChanged);
    }
}
