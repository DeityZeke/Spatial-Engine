using System.Numerics;

namespace SpatialLab;

internal readonly record struct RegionLodTile(GridPoint Min, int Shift, RegionOccupancy Occupancy);

// Groups evidence at logical depths, including the levels between 64-way physical steps.
// One instance belongs to one caller. Scratch is bounded independently of the snapshot.
internal sealed class RegionLod(int maxNodes)
{
    private readonly Dictionary<(GridPoint Min, int Shift), Evidence> _nodes = [];
    private int _start, _stop;
    private readonly record struct Evidence(UInt128 Occupied, UInt128 Unavailable);

    public int ScratchNodes => _nodes.Count;

    public Visitor Begin(int start, int stop)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(stop);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(stop, start);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(start, DomainLattice.MaximumDepth);
        _nodes.Clear();
        _start = start;
        _stop = stop;
        return new(this);
    }

    public RegionReadResult Write(GridPoint min, List<RegionLodTile> output, int capacity, RegionReadResult result)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(capacity);
        output.Clear();
        if (result.Stop != RegionStop.Complete)
            return result;
        return Walk(min, _start) ? result : result with { Stop = RegionStop.OutputCapacity };

        bool Walk(GridPoint point, int shift, bool inheritedUnavailable = false)
        {
            if (!_nodes.TryGetValue((point, shift), out var evidence) && !inheritedUnavailable)
                return true;
            var state = inheritedUnavailable || evidence.Unavailable != 0 ? RegionOccupancy.Unresolved :
                evidence.Occupied == Coverage.Volume(shift) ? RegionOccupancy.Full : RegionOccupancy.Mixed;
            if (state == RegionOccupancy.Full || shift == _stop)
            {
                if (output.Count == capacity)
                    return false;
                output.Add(new(point, shift, state));
                return true;
            }
            bool unavailable = inheritedUnavailable || evidence.Unavailable == Coverage.Volume(shift);
            for (int i = 0; i < 8; i++)
                if (!Walk(TreeCoordinates.ChildMin(point, i, shift - 1), shift - 1, unavailable))
                    return false;
            return true;
        }
    }

    private RegionStop Record(GridPoint min, int shift, UInt128 occupied, UInt128 unavailable)
    {
        for (int level = Math.Max(shift, _stop); level <= _start; level++)
        {
            var key = (TreeCoordinates.RootMin(TreeCoordinates.RootOf(min, level), level), level);
            if (!_nodes.TryGetValue(key, out var existing) && _nodes.Count >= maxNodes)
                return RegionStop.WorkBudget;
            _nodes[key] = new(existing.Occupied + occupied, existing.Unavailable + unavailable);
        }
        return RegionStop.Complete;
    }

    internal readonly struct Visitor(RegionLod lod) : IRegionVisitor
    {
        public RegionStop Solid(GridBounds bounds, PointOccupancy state)
        {
            int shift = BitOperations.Log2((ulong)(bounds.Max.X - bounds.Min.X));
            UInt128 volume = Coverage.Volume(shift);
            return lod.Record(bounds.Min, shift, state == PointOccupancy.Occupied ? volume : 0,
                state == PointOccupancy.Nonresident ? volume : 0);
        }

        public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
        {
            if (lod._stop >= 2)
                return lod.Record(min, 2, (uint)BitOperations.PopCount(occupied), (uint)BitOperations.PopCount(unavailable));
            for (int octant = 0; octant < 8; octant++)
            {
                ulong mask = SpatialBlock64.OctantMask(octant);
                ulong known = mask & occupied, unknown = mask & unavailable;
                if ((known | unknown) == 0)
                    continue;
                if (lod._stop == 1 || known == mask || unknown == mask)
                {
                    var result = lod.Record(TreeCoordinates.ChildMin(min, octant, 1), 1, (uint)BitOperations.PopCount(known), (uint)BitOperations.PopCount(unknown));
                    if (result != RegionStop.Complete)
                        return result;
                }
                else
                {
                    ulong bits = known | unknown;
                    while (bits != 0)
                    {
                        int key = BitOperations.TrailingZeroCount(bits);
                        ulong bit = 1UL << key;
                        bits &= bits - 1;
                        var result = lod.Record(TreeCoordinates.ChildMin(min, key, 0), 0, (known & bit) != 0 ? 1u : 0u, (unknown & bit) != 0 ? 1u : 0u);
                        if (result != RegionStop.Complete)
                            return result;
                    }
                }
            }
            return RegionStop.Complete;
        }
    }
}
