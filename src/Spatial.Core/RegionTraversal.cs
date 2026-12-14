using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum RegionRelation : byte { Outside, Partial, Contained }
internal enum RegionSelection : byte { PresentChildren, FootprintMask, ContainedSubtrees }
internal enum RegionRoots : byte { Adaptive, Nominal, Resident }
internal enum RegionStop : byte { Complete, OutputCapacity, CallerStopped, WorkBudget }

internal readonly record struct RegionReadResult(RegionStop Stop, bool HasUnavailable)
{
    public bool IsExact => Stop == RegionStop.Complete && !HasUnavailable;
}

// A partial finest cell is a candidate. Application predicates over exact payloads run separately.
internal interface IRegionPredicate
{
    static virtual bool IsBox => false;
    RegionRelation Relate(GridBounds region);
}

internal readonly struct RegionBox : IRegionPredicate
{
    public static bool IsBox => true;
    public RegionRelation Relate(GridBounds region) => RegionRelation.Contained;
}

internal interface IRegionVisitor
{
    RegionStop Solid(GridBounds bounds, PointOccupancy state);
    RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable);
}

internal sealed class RegionReadTrace
{
    public long DirectoryProbes, ResidentRoots, RootsEntered, Branches, Paths, PageHandoffs, Terminals;
    public long PresentChildren, SelectedChildren, GeometryTests, Contained, SolidTiles, MaskedTerminals;
    public ulong LastPresence, LastSelection;
    public bool ScannedResidents;
}

internal static class RegionGeometry
{
    private static readonly ulong[] Axes = BuildAxes(false);
    private static readonly ulong[] RowAxes = BuildAxes(true);

    public static bool Empty(GridBounds box) => box.Min.X >= box.Max.X || box.Min.Y >= box.Max.Y || box.Min.Z >= box.Max.Z;

    public static void Validate(GridBounds box)
    {
        if (box.Min.X > box.Max.X || box.Min.Y > box.Max.Y || box.Min.Z > box.Max.Z)
            throw new ArgumentException("Region maximum precedes its minimum.", nameof(box));
    }

    public static GridBounds Clip(GridBounds a, GridBounds b) => new(
        new(Math.Max(a.Min.X, b.Min.X), Math.Max(a.Min.Y, b.Min.Y), Math.Max(a.Min.Z, b.Min.Z)),
        new(Math.Min(a.Max.X, b.Max.X), Math.Min(a.Max.Y, b.Max.Y), Math.Min(a.Max.Z, b.Max.Z)));

    public static bool Contains(GridBounds outer, GridBounds inner) =>
        outer.Min.X <= inner.Min.X && outer.Min.Y <= inner.Min.Y && outer.Min.Z <= inner.Min.Z &&
        outer.Max.X >= inner.Max.X && outer.Max.Y >= inner.Max.Y && outer.Max.Z >= inner.Max.Z;

    public static GridPoint RootEnd(GridBounds box, int shift) =>
        TreeCoordinates.RootOf(new(box.Max.X - 1, box.Max.Y - 1, box.Max.Z - 1), shift);

    public static bool ScanResidents(GridBounds clip, int shift, int residents, RegionRoots mode)
    {
        if (mode != RegionRoots.Adaptive)
            return mode == RegionRoots.Resident;
        var low = TreeCoordinates.RootOf(clip.Min, shift);
        var high = RootEnd(clip, shift);
        // Multiply only while within the budget. The full signed lattice can exceed UInt128.
        long budget = Math.Clamp(residents, 8, 4096);
        long y = high.Y - low.Y + 1, z = high.Z - low.Z + 1;
        return high.X - low.X + 1 > budget / y / z;
    }

    public static ulong Mask(GridBounds query, GridPoint min, int childShift, int step) => Mask(query, min, childShift, step, Axes);
    public static ulong RowMask(GridBounds query, GridPoint min) => Mask(query, min, 0, 2, RowAxes);

    private static ulong Mask(GridBounds query, GridPoint min, int childShift, int step, ulong[] axes)
    {
        var span = (1L << (childShift + step)) - 1;
        int x0 = (int)(Math.Clamp(query.Min.X - min.X, 0, span) >> childShift);
        int x1 = (int)(Math.Clamp(query.Max.X - 1 - min.X, 0, span) >> childShift);
        int y0 = (int)(Math.Clamp(query.Min.Y - min.Y, 0, span) >> childShift);
        int y1 = (int)(Math.Clamp(query.Max.Y - 1 - min.Y, 0, span) >> childShift);
        int z0 = (int)(Math.Clamp(query.Min.Z - min.Z, 0, span) >> childShift);
        int z1 = (int)(Math.Clamp(query.Max.Z - 1 - min.Z, 0, span) >> childShift);
        return axes[x0 * 4 + x1] & axes[16 + y0 * 4 + y1] & axes[32 + z0 * 4 + z1];
    }

    private static ulong[] BuildAxes(bool rowMajor)
    {
        var masks = new ulong[48];
        for (int low = 0; low < 4; low++)
        for (int high = low; high < 4; high++)
        for (int z = 0; z < 4; z++)
        for (int y = 0; y < 4; y++)
        for (int x = 0; x < 4; x++)
        {
            ulong bit = 1UL << (rowMajor ? x | (y << 2) | (z << 4) : TreeCoordinates.Morton(x, y, z));
            if (x >= low && x <= high) masks[low * 4 + high] |= bit;
            if (y >= low && y <= high) masks[16 + low * 4 + high] |= bit;
            if (z >= low && z <= high) masks[32 + low * 4 + high] |= bit;
        }
        return masks;
    }
}

internal ref struct RegionTraversal<TVisitor, TPredicate>(
    GridBounds query, TVisitor visitor, TPredicate predicate, RegionSelection selection, int work, RegionReadTrace? trace)
    where TVisitor : IRegionVisitor, allows ref struct
    where TPredicate : struct, IRegionPredicate
{
    public readonly GridBounds Query = query;
    public readonly RegionReadTrace? Trace = trace;
    public TVisitor Visitor = visitor;
    private readonly TPredicate _predicate = predicate;
    private readonly RegionSelection _selection = selection;
    private int _work = work;
    private RegionStop _stop;
    private bool _unavailable;

    public readonly RegionReadResult Result => new(_stop, _unavailable);
    public readonly bool Active => _stop == RegionStop.Complete;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public bool Advance()
    {
        if (_work > 0)
        {
            _work--;
            return true;
        }
        _stop = RegionStop.WorkBudget;
        return false;
    }

    public RegionRelation Relate(GridBounds box, bool boxAccepted)
    {
        if (Trace is { } trace)
            trace.GeometryTests++;
        if (!boxAccepted && !BrickCoordinates.Overlaps(Query, box))
            return RegionRelation.Outside;
        if (!TPredicate.IsBox)
        {
            var geometric = _predicate.Relate(box);
            if (geometric != RegionRelation.Contained)
                return geometric;
        }
        if (_selection == RegionSelection.ContainedSubtrees && RegionGeometry.Contains(Query, box))
        {
            if (Trace is { } traceContained)
                traceContained.Contained++;
            return RegionRelation.Contained;
        }
        return RegionRelation.Partial;
    }

    public ulong Select(GridPoint min, int step, int shift, ulong presence, bool contained)
    {
        ulong bits = presence;
        if (!contained && _selection != RegionSelection.PresentChildren)
            bits &= RegionGeometry.Mask(Query, min, shift, step);
        if (Trace is { } trace)
        {
            trace.PresentChildren += BitOperations.PopCount(presence);
            trace.LastPresence = presence;
            trace.LastSelection = bits;
        }
        return bits;
    }

    public RegionRelation ChildRelation(GridPoint min, int shift, bool contained) =>
        contained ? RegionRelation.Contained : Relate(TreeCoordinates.Box(min, 1L << shift), _selection != RegionSelection.PresentChildren);

    public void Solid(GridPoint min, int shift, PointOccupancy state, bool contained)
    {
        var bounds = TreeCoordinates.Box(min, 1L << shift);
        if (!TPredicate.IsBox && !contained)
        {
            if (shift <= 2)
            {
                // A homogeneous octant can start above an arbitrary terminal base.
                if (shift == 2)
                {
                    Bits(min, state == PointOccupancy.Occupied ? ulong.MaxValue : 0,
                        state == PointOccupancy.Nonresident ? ulong.MaxValue : 0, false);
                    return;
                }
            }
            if (shift != 0)
            {
                ulong children = Select(min, 1, shift - 1, 0xFF, false);
                while (Active && children != 0)
                {
                    var child = TreeCoordinates.ChildMin(min, BitOperations.TrailingZeroCount(children), shift - 1);
                    children &= children - 1;
                    var relation = ChildRelation(child, shift - 1, false);
                    if (relation != RegionRelation.Outside && Advance())
                        Solid(child, shift - 1, state, relation == RegionRelation.Contained);
                }
                return;
            }
        }
        if (!contained)
            bounds = RegionGeometry.Clip(Query, bounds);
        _unavailable |= state == PointOccupancy.Nonresident;
        if (Trace is { } trace)
            trace.SolidTiles++;
        _stop = Visitor.Solid(bounds, state);
    }

    public void Bits(GridPoint min, ulong occupied, ulong unavailable, bool contained)
    {
        if (!contained)
        {
            if (Trace is { } trace)
                trace.MaskedTerminals++;
            ulong mask = RegionGeometry.Mask(Query, min, 0, 2);
            if (!TPredicate.IsBox)
            {
                ulong present = mask & (occupied | unavailable);
                mask = 0;
                while (present != 0)
                {
                    int key = BitOperations.TrailingZeroCount(present);
                    ulong bit = 1UL << key;
                    present &= present - 1;
                    if (Relate(TreeCoordinates.Box(TreeCoordinates.ChildMin(min, key, 0), 1), true) != RegionRelation.Outside)
                        mask |= bit;
                }
            }
            occupied &= mask;
            unavailable &= mask;
        }
        if ((occupied | unavailable) == 0)
            return;
        _unavailable |= unavailable != 0;
        _stop = Visitor.Bits(min, occupied, unavailable);
    }
}

internal struct RegionCount : IRegionVisitor
{
    public UInt128 Cells { get; private set; }
    public RegionStop Solid(GridBounds bounds, PointOccupancy state)
    {
        if (state == PointOccupancy.Occupied)
            Cells += (UInt128)(bounds.Max.X - bounds.Min.X) * (ulong)(bounds.Max.Y - bounds.Min.Y) * (ulong)(bounds.Max.Z - bounds.Min.Z);
        return RegionStop.Complete;
    }
    public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
    {
        Cells += (uint)BitOperations.PopCount(occupied);
        return RegionStop.Complete;
    }
}

internal readonly struct RegionAny : IRegionVisitor
{
    public RegionStop Solid(GridBounds bounds, PointOccupancy state) =>
        state == PointOccupancy.Occupied ? RegionStop.CallerStopped : RegionStop.Complete;
    public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable) =>
        occupied != 0 ? RegionStop.CallerStopped : RegionStop.Complete;
}

internal ref struct RegionCells(Span<GridPoint> storage, bool rowMajor = false) : IRegionVisitor
{
    private readonly Span<GridPoint> _storage = storage;
    public int Written { get; private set; }
    public RegionStop Solid(GridBounds bounds, PointOccupancy state)
    {
        if (state != PointOccupancy.Occupied)
            return RegionStop.Complete;
        for (long z = bounds.Min.Z; z < bounds.Max.Z; z++)
        for (long y = bounds.Min.Y; y < bounds.Max.Y; y++)
        for (long x = bounds.Min.X; x < bounds.Max.X; x++)
        {
            if (Written == _storage.Length)
                return RegionStop.OutputCapacity;
            _storage[Written++] = new(x, y, z);
        }
        return RegionStop.Complete;
    }
    public RegionStop Bits(GridPoint min, ulong occupied, ulong unavailable)
    {
        while (occupied != 0)
        {
            if (Written == _storage.Length)
                return RegionStop.OutputCapacity;
            int bit = BitOperations.TrailingZeroCount(occupied);
            _storage[Written++] = rowMajor ? new(min.X + (bit & 3), min.Y + ((bit >> 2) & 3), min.Z + (bit >> 4)) :
                TreeCoordinates.ChildMin(min, bit, 0);
            occupied &= occupied - 1;
        }
        return RegionStop.Complete;
    }
}
