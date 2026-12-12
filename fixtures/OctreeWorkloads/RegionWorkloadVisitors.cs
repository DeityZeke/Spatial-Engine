using System.Numerics;

namespace SpatialLab;

// The H15 fixture has a small, fixed query box. Checked arithmetic guards its Int64 output.
internal struct WorkloadMoments : IRegionVisitor
{
    private long _count;
    private GridPoint _sum;
    private GridBounds _bounds;
    public readonly (long Count, GridPoint Min, GridPoint Max, GridPoint Moments) Value =>
        _count == 0 ? default : (_count, _bounds.Min, _bounds.Max, _sum);

    public RegionStop Solid(GridBounds box, PointOccupancy state)
    {
        if (state != PointOccupancy.Occupied)
            return RegionStop.Complete;
        long volume = checked((box.Max.X - box.Min.X) * (box.Max.Y - box.Min.Y) * (box.Max.Z - box.Min.Z));
        _bounds = _count == 0 ? box : BrickCoordinates.Union(_bounds, box);
        checked
        {
            _count += volume;
            _sum = new(_sum.X + (box.Min.X + box.Max.X - 1) * volume / 2,
                _sum.Y + (box.Min.Y + box.Max.Y - 1) * volume / 2, _sum.Z + (box.Min.Z + box.Max.Z - 1) * volume / 2);
        }
        return RegionStop.Complete;
    }

    public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
    {
        while (occupied != 0)
        {
            var cell = TreeCoordinates.ChildMin(min, BitOperations.TrailingZeroCount(occupied), 0);
            occupied &= occupied - 1;
            Solid(TreeCoordinates.Box(cell, 1), PointOccupancy.Occupied);
        }
        return RegionStop.Complete;
    }
}

internal readonly struct BlockedCells(HashSet<GridPoint> cells) : IRegionVisitor
{
    public RegionStop Solid(GridBounds box, PointOccupancy state)
    {
        for (long z = box.Min.Z; z < box.Max.Z; z++)
        for (long y = box.Min.Y; y < box.Max.Y; y++)
        for (long x = box.Min.X; x < box.Max.X; x++)
            cells.Add(new(x, y, z));
        return RegionStop.Complete;
    }

    public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
    {
        ulong bits = occupied | unavailable;
        while (bits != 0)
        {
            cells.Add(TreeCoordinates.ChildMin(min, BitOperations.TrailingZeroCount(bits), 0));
            bits &= bits - 1;
        }
        return RegionStop.Complete;
    }
}
