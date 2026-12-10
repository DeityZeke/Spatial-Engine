using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum UniformLayout { Split, Overlay }
internal enum CoverageKind : byte { Empty, Full, Unavailable, Mixed }

// A uniform child is a value in an existing slot. Only mixed children point to backing objects.
internal readonly record struct Coverage(CoverageKind Kind, CoverageData? Data = null)
{
    public CoverageSummary Summarize(int shift)
    {
        if (Data is UniformBranch branch)
            return branch.Summary;
        if (Data is UniformTerminal terminal)
            return terminal.Summarize();
        var bounds = Kind == CoverageKind.Empty ? BrickCoordinates.EmptyBounds : TreeCoordinates.Box(default, 1L << shift);
        return new CoverageSummary(Kind == CoverageKind.Full ? Volume(shift) : 0,
            Kind == CoverageKind.Unavailable ? Volume(shift) : 0, bounds);
    }

    public static UInt128 Volume(int shift) => UInt128.One << (3 * shift);
    public static int SlotBytes => Unsafe.SizeOf<Coverage>();
}

internal abstract class CoverageData;

internal readonly record struct CoverageSummary(UInt128 Occupied, UInt128 Unavailable, GridBounds Bounds)
{
    public CoverageSummary Include(CoverageSummary child, GridPoint offset)
    {
        if ((child.Occupied | child.Unavailable) == 0)
            return this;
        return new CoverageSummary(checked(Occupied + child.Occupied), checked(Unavailable + child.Unavailable),
            BrickCoordinates.Union(Bounds, Translate(child.Bounds, offset)));
    }

    public static GridBounds Translate(GridBounds bounds, GridPoint offset) => new(
        new GridPoint(bounds.Min.X + offset.X, bounds.Min.Y + offset.Y, bounds.Min.Z + offset.Z),
        new GridPoint(bounds.Max.X + offset.X, bounds.Max.Y + offset.Y, bounds.Max.Z + offset.Z));
}

internal sealed class UniformBranch(CoverageKind basis, byte explicitChildren, Coverage[] children, CoverageSummary summary, byte covered) : CoverageData
{
    public CoverageKind Basis { get; } = basis;
    public byte Explicit { get; } = explicitChildren;
    public byte Covered { get; } = covered;
    public CoverageSummary Summary { get; } = summary;
    public int Slots => children.Length;
    public bool IsExplicit(int key) => (Explicit & (1 << key)) != 0;

    public Coverage Child(int key)
    {
        if (Explicit == byte.MaxValue)
            return children[key];
        uint bit = 1u << key;
        return (Explicit & bit) == 0 ? new Coverage(Basis) : children[BitOperations.PopCount(Explicit & (bit - 1))];
    }

    public const int ObjectBytes = 112; // x64 object estimate. 80 B summary, reference, tags and alignment.
}

internal sealed class UniformTerminal(ulong occupied, ulong unavailable) : CoverageData
{
    public ulong Occupied { get; } = occupied;
    public ulong Unavailable { get; } = unavailable;
    public const int PayloadBytes = 16;
    public const int ObjectBytes = 32; // x64 object estimate including the two words.

    public static ulong Mask(GridPoint cell, int shift) => shift switch
    {
        2 => ulong.MaxValue,
        1 => SpatialBlock64.OctantMask(TreeCoordinates.Key(cell, 1, 1)),
        _ => 1UL << BrickCoordinates.LocalIndex(cell)
    };

    public CoverageSummary Summarize()
    {
        var bounds = BrickCoordinates.EmptyBounds;
        for (ulong bits = Occupied | Unavailable; bits != 0; bits &= bits - 1)
        {
            int slot = BitOperations.TrailingZeroCount(bits);
            var min = TreeCoordinates.ChildMin(default, slot, 0);
            bounds = BrickCoordinates.Union(bounds, TreeCoordinates.Box(min, 1));
        }
        return new CoverageSummary((uint)BitOperations.PopCount(Occupied), (uint)BitOperations.PopCount(Unavailable), bounds);
    }
}

// Counts distinct storage even when several published versions keep the same backing alive.
internal sealed class UniformAccounting
{
    private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);
    public long DirectoryBytes { get; private set; }
    public long Descriptors { get; private set; }
    public long Branches { get; private set; }
    public long Terminals { get; private set; }
    public long UniformSlots { get; private set; }
    public long NonemptyBases { get; private set; }
    public long Overrides { get; private set; }
    public long PayloadBytes => checked(Terminals * UniformTerminal.PayloadBytes);
    public long BackingBytes { get; private set; }
    public long AccountedBytes => checked(DirectoryBytes + BackingBytes);

    public void Account(Dictionary<GridPoint, Coverage> roots, UniformLayout layout)
    {
        if (!_seen.Add(roots))
            return;
        checked
        {
            // x64 dictionary arrays, excluding the dictionary and snapshot object wrappers.
            DirectoryBytes += roots.Capacity * (long)(8 + Unsafe.SizeOf<GridPoint>() + Coverage.SlotBytes + sizeof(int));
            Descriptors += roots.Count;
            foreach (var root in roots.Values)
                Visit(root, layout);
        }
    }

    private void Visit(Coverage coverage, UniformLayout layout)
    {
        checked
        {
            if (coverage.Data is not { } data)
            {
                UniformSlots++;
                return;
            }
            if (!_seen.Add(data))
                return;
            if (data is UniformTerminal)
            {
                Terminals++;
                BackingBytes += UniformTerminal.ObjectBytes;
                return;
            }
            var branch = (UniformBranch)data;
            Branches++;
            Descriptors += branch.Slots;
            if (branch.Basis != CoverageKind.Empty && layout == UniformLayout.Overlay)
                NonemptyBases++;
            if (layout == UniformLayout.Overlay)
                Overrides += branch.Slots;
            BackingBytes += UniformBranch.ObjectBytes + 24 + branch.Slots * Coverage.SlotBytes;
            for (int key = 0; key < 8; key++)
                if (branch.IsExplicit(key))
                    Visit(branch.Child(key), layout);
        }
    }
}
