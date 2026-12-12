using System.Diagnostics;

namespace SpatialLab;

internal sealed partial class PublishedItemBins
{
    public AssociationPopulation DescribeAssociations()
    {
        var occupied = new HashSet<GridPoint>();
        var terminals = new HashSet<GridPoint>();
        var parents = new HashSet<GridPoint>();
        var histogram = new SortedDictionary<int, int>();
        int ids = 0, singles = 0, max = 0, slots = 0;
        foreach (var (bin, list) in _bins)
        {
            occupied.Add(TreeCoordinates.RootOf(bin, Depth));
            terminals.Add(BrickCoordinates.OfCell(bin));
            parents.Add(TreeCoordinates.RootOf(bin, 4));
            ids += list.Count;
            singles += list.Count == 1 ? 1 : 0;
            max = Math.Max(max, list.Count);
            slots += list.Capacity;
            histogram[list.Count] = histogram.GetValueOrDefault(list.Count) + 1;
        }
        var account = new SnapshotAccounting();
        _tree.Published.Account(account);
        return new(ids, _bins.Count, singles, max, terminals.Count, parents.Count, occupied.Count, slots, _bins.EnsureCapacity(0),
            account.ReservedBytes + account.GroupHeaderEstimateBytes, histogram);
    }

    public void TraceMovement(int id, WorkloadItem next, AssociationMutationTrace trace)
    {
        var previous = items[id];
        long start = Stopwatch.GetTimestamp();
        var from = Bin(previous.Center);
        var to = Bin(next.Center);
        long classified = Stopwatch.GetTimestamp();
        trace.Record(from, to, previous == next);
        var source = _bins[from];
        bool retires = source.Count == 1;
        long lookedUp = Stopwatch.GetTimestamp();
        source.Remove(id);
        if (retires) _bins.Remove(from);
        long removed = Stopwatch.GetTimestamp();
        items[id] = next;
        long payload = Stopwatch.GetTimestamp();
        bool activates = !_bins.TryGetValue(to, out var destination);
        if (activates)
            _bins.Add(to, destination = []);
        destination!.Add(id);
        long inserted = Stopwatch.GetTimestamp();
        if (retires) _tree.SetCell(from, false);
        if (activates) _tree.SetCell(to, true);
        long spatial = Stopwatch.GetTimestamp();
        _tree.Publish();
        trace.Classify += classified - start;
        trace.Lookup += lookedUp - classified;
        trace.Remove += removed - lookedUp;
        trace.Payload += payload - removed;
        trace.Insert += inserted - payload;
        trace.Stage += spatial - inserted;
        trace.Publish += Stopwatch.GetTimestamp() - spatial;
        trace.First += activates ? 1 : 0;
        trace.Last += retires ? 1 : 0;
    }

    // The first H3 ablation keeps H2's exact sidecar and tree. Movement only changes
    // membership when the center crosses a bin; the caller commits its batch once.
    public void MoveMembership(int id, WorkloadItem next)
    {
        var original = items[id];
        if (original == next)
            return;
        var from = Bin(original.Center);
        var to = Bin(next.Center);
        if (from != to)
        {
            BrickCoordinates.ValidateCell(to);
            Remove(id);
            items[id] = next;
            Add(id);
        }
        else
            items[id] = next;
    }
}

internal readonly record struct AssociationPopulation(int Ids, int Bins, int Singletons, int MaxOccupants, int Terminals,
    int Parents, int Roots, int ReservedOccupants, int DirectoryCapacity, long SpatialBytes, SortedDictionary<int, int> Histogram);

internal sealed class AssociationMutationTrace
{
    public long Classify, Lookup, Remove, Insert, Payload, Stage, Publish;
    public int NoChange, SameBin, CrossBin, CrossTerminal, CrossParent, CrossRoot, First, Last;

    public void Record(GridPoint from, GridPoint to, bool equivalent)
    {
        if (equivalent) { NoChange++; return; }
        if (from == to) { SameBin++; return; }
        CrossBin++;
        if (BrickCoordinates.OfCell(from) != BrickCoordinates.OfCell(to)) CrossTerminal++;
        if (TreeCoordinates.RootOf(from, 4) != TreeCoordinates.RootOf(to, 4)) CrossParent++;
        if (TreeCoordinates.RootOf(from, 10) != TreeCoordinates.RootOf(to, 10)) CrossRoot++;
    }
}
