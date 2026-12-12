using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum UniformLayout { Split, Overlay }
internal enum CoverageKind : byte { Empty, Full, Unavailable, Mixed }

// A uniform child is a value in an existing slot. Only mixed children point to backing objects.
internal readonly record struct Coverage(CoverageKind Kind, CoverageData? Data = null, byte TerminalSlot = 0)
{
    public bool IsBranch => TerminalSlot == 0 && Data is UniformBranch or CompactUniformBranch;
    public bool IsTerminal => TerminalSlot != 0 || Data is UniformTerminal;

    public CoverageSummary Summarize(int shift)
    {
        if (Data is UniformBranch branch)
            return branch.Summary;
        if (Data is UniformTerminal terminal)
            return terminal.Summarize();
        if (Data is CompactUniformBranch compact)
            return TerminalSlot == 0 ? compact.Summary : compact.Terminal(TerminalSlot - 1).Summarize();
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

    public CoverageSummary Summarize() => new UniformWords(Occupied, Unavailable).Summarize();
}

// Counts distinct storage even when several published versions keep the same backing alive.
internal sealed class UniformAccounting
{
    private readonly HashSet<object> _seen = new(ReferenceEqualityComparer.Instance);
    public long DirectoryBytes { get; private set; }
    public long PartitionTableBytes { get; private set; }
    public long PartitionSummaryBytes { get; private set; }
    public long DictionaryCapacity { get; private set; }
    public long RootDescriptors { get; private set; }
    public int DirectoryDictionaries { get; private set; }
    public long Descriptors { get; private set; }
    public long Branches { get; private set; }
    public long Terminals { get; private set; }
    public long UniformSlots { get; private set; }
    public long NonemptyBases { get; private set; }
    public long Overrides { get; private set; }
    public long PayloadBytes => checked(Terminals * UniformTerminal.PayloadBytes);
    public long BackingBytes { get; private set; }
    public long CompactBranches { get; private set; }
    public long BranchSummaryBytes => Branches * 80;
    public long MixedReferences { get; private set; }
    public long PackedTerminalGroups { get; private set; }
    public long PackedTerminals { get; private set; }
    public long PackedWordBytes { get; private set; }
    public long ArrayHeaders { get; private set; }
    public long AccountedBytes => checked(DirectoryBytes + BackingBytes);

    public void Account(Dictionary<GridPoint, Coverage> roots, UniformLayout layout)
    {
        if (!_seen.Add(roots))
            return;
        checked
        {
            // x64 dictionary arrays and object estimate. The snapshot owner is accounted separately.
            DirectoryDictionaries++;
            DictionaryCapacity += roots.Capacity;
            DirectoryBytes += 80 + (roots.Capacity == 0 ? 0 : 48 + roots.Capacity * (long)(UniformRootDirectory.EntryBytes + sizeof(int)));
            RootDescriptors += roots.Count;
            Descriptors += roots.Count;
            foreach (var root in roots.Values)
                Visit(root, layout);
        }
    }

    public bool AccountDirectoryTable(object owner, object table, int slots)
    {
        if (!_seen.Add(owner) || !_seen.Add(table))
            return false;
        long tableBytes = 24 + slots * (long)IntPtr.Size;
        int summaryBytes = Unsafe.SizeOf<UniformDirectorySummary>();
        PartitionTableBytes += tableBytes;
        PartitionSummaryBytes += summaryBytes;
        DirectoryBytes += tableBytes + 40 + summaryBytes;
        return true;
    }

    public bool AccountPartition(object partition)
    {
        if (!_seen.Add(partition))
            return false;
        int summaryBytes = Unsafe.SizeOf<UniformDirectorySummary>();
        PartitionSummaryBytes += summaryBytes;
        DirectoryBytes += 24 + summaryBytes;
        return true;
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
            var branch = new UniformBranchView(coverage);
            Branches++;
            int slots = BitOperations.PopCount(branch.Explicit);
            Descriptors += slots;
            if (branch.Basis != CoverageKind.Empty && layout == UniformLayout.Overlay)
                NonemptyBases++;
            if (layout == UniformLayout.Overlay)
                Overrides += slots;
            if (data is CompactUniformBranch compact)
            {
                CompactBranches++;
                MixedReferences += compact.ReferenceCount;
                BackingBytes += CompactUniformBranch.ObjectBytes;
                if (compact.ReferenceCount != 0)
                {
                    ArrayHeaders += 24;
                    BackingBytes += 24 + compact.ReferenceCount * IntPtr.Size;
                }
                if (compact.WordCount != 0)
                {
                    PackedTerminalGroups++;
                    PackedTerminals += compact.MixedCount;
                    Terminals += compact.MixedCount;
                    PackedWordBytes += compact.WordCount * sizeof(ulong);
                    ArrayHeaders += 24;
                    BackingBytes += 24 + compact.WordCount * sizeof(ulong);
                }
            }
            else
            {
                ArrayHeaders += 24;
                BackingBytes += UniformBranch.ObjectBytes + 24 + slots * Coverage.SlotBytes;
            }
            for (int key = 0; key < 8; key++)
                if (branch.IsExplicit(key))
                {
                    var child = branch.Child(key);
                    if (child.TerminalSlot == 0)
                        Visit(child, layout);
                    if (data is UniformBranch && child.Data is not null)
                        MixedReferences++;
                }
        }
    }
}
