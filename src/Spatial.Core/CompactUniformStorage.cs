using System.Numerics;

namespace SpatialLab;

internal enum UniformBacking { Slots, CompactBranches, PackedTerminals }

// Tags record effective state. Explicit retains the normalization/inspection distinction
// between a stored override and inherited basis, including inherited unavailable coverage.
internal sealed class CompactUniformBranch(CoverageKind basis, byte explicitChildren, byte covered,
    ushort tags, byte mixed, object? payload, CoverageSummary summary) : CoverageData
{
    public const int ObjectBytes = 112; // Estimated x64 footprint including the exact 80 B summary.
    public CoverageKind Basis { get; } = basis;
    public byte Explicit { get; } = explicitChildren;
    public byte Covered { get; } = covered;
    public ushort Tags { get; } = tags;
    public byte Mixed { get; } = mixed;
    public CoverageSummary Summary { get; } = summary;
    public int Slots => BitOperations.PopCount(Explicit);
    public int MixedCount => BitOperations.PopCount(Mixed);
    public int ReferenceCount => (payload as CoverageData[])?.Length ?? 0;
    public int WordCount => (payload as ulong[])?.Length ?? 0;

    public CoverageKind State(int key) => (CoverageKind)((Tags >> (key * 2)) & 3);

    public Coverage Child(int key)
    {
        var kind = State(key);
        if (kind != CoverageKind.Mixed)
            return new(kind);
        int rank = BitOperations.PopCount((uint)(Mixed & ((1 << key) - 1)));
        return payload is CoverageData[] references ? new(kind, references[rank])
            : new(kind, this, (byte)(rank + 1));
    }

    public UniformWords Terminal(int rank)
    {
        int count = MixedCount;
        var words = (ulong[])payload!;
        return new(words[rank], words.Length == count ? 0 : words[rank + count]);
    }

    // The point reader knows the remaining extent. It can fetch a mixed branch
    // or terminal directly without building a general-purpose Coverage handle.
    private int PointRank(int key) => Mixed == byte.MaxValue ? key : BitOperations.PopCount((uint)(Mixed & ((1 << key) - 1)));

    internal CompactUniformBranch PointBranch(int key) => (CompactUniformBranch)((CoverageData[])payload!)[PointRank(key)];

    internal UniformWords PointWords(int key)
    {
        int rank = PointRank(key);
        if (payload is ulong[] words)
        {
            int count = MixedCount;
            return new(words[rank], words.Length == count ? 0 : words[rank + count]);
        }
        var terminal = (UniformTerminal)((CoverageData[])payload!)[rank];
        return new(terminal.Occupied, terminal.Unavailable);
    }

    public static CompactUniformBranch Create(CoverageKind basis, byte explicitChildren, byte covered,
        ReadOnlySpan<Coverage> children, ReadOnlySpan<UniformWords> terminalWords, CoverageSummary summary,
        ref UniformEditWork work)
    {
        ushort tags = 0;
        byte mixed = 0;
        for (int key = 0; key < 8; key++)
        {
            var kind = children[key].Kind;
            tags |= (ushort)((int)kind << (key * 2));
            if (kind == CoverageKind.Mixed)
                mixed |= (byte)(1 << key);
        }
        int count = BitOperations.PopCount(mixed);
        object? payload = null;
        if (count != 0)
        {
            if (terminalWords.IsEmpty)
            {
                var references = new CoverageData[count];
                int rank = 0;
                for (uint bits = mixed; bits != 0; bits &= bits - 1)
                    references[rank++] = children[BitOperations.TrailingZeroCount(bits)].Data!;
                payload = references;
                work.MixedReferencesWritten += count;
                work.CompactPayloadBytes += count * IntPtr.Size;
            }
            else
            {
                ulong unavailable = 0;
                for (uint bits = mixed; bits != 0; bits &= bits - 1)
                    unavailable |= terminalWords[BitOperations.TrailingZeroCount(bits)].Unavailable;
                var packed = new ulong[unavailable == 0 ? count : count * 2];
                int rank = 0;
                for (uint bits = mixed; bits != 0; bits &= bits - 1)
                {
                    var words = terminalWords[BitOperations.TrailingZeroCount(bits)];
                    packed[rank] = words.Occupied;
                    if (unavailable != 0)
                        packed[count + rank] = words.Unavailable;
                    rank++;
                }
                payload = packed;
                work.PackedTerminalsWritten += count;
                work.CompactPayloadBytes += packed.Length * sizeof(ulong);
            }
        }
        return new(basis, explicitChildren, covered, tags, mixed, payload, summary);
    }
}

// Used by staging and inspection, where either backing may be present. Hot readers
// specialize once at snapshot dispatch through the value-type cursors below.
internal readonly record struct UniformBranchView(Coverage Parent)
{
    public CoverageKind Basis => Parent.Data switch
    {
        UniformBranch slots => slots.Basis,
        CompactUniformBranch compact => compact.Basis,
        _ => Parent.Kind
    };
    public byte Explicit => Parent.Data switch
    {
        UniformBranch slots => slots.Explicit,
        CompactUniformBranch compact => compact.Explicit,
        _ => 0
    };
    public bool IsExplicit(int key) => (Explicit & (1 << key)) != 0;
    public Coverage Child(int key) => Parent.Data switch
    {
        UniformBranch slots => slots.Child(key),
        CompactUniformBranch compact => compact.Child(key),
        _ => Parent
    };
}

internal interface IUniformCursor<TCursor> where TCursor : struct, IUniformCursor<TCursor>
{
    static abstract TCursor Open(CoverageData data);
    static abstract TCursor Match(CoverageData? data);
    static abstract UniformWords ReadTerminal(Coverage value);
    bool Exists { get; }
    CoverageKind Basis { get; }
    byte Explicit { get; }
    byte Covered { get; }
    Coverage Child(int key);
}

internal readonly record struct SlotUniformCursor(UniformBranch? Branch) : IUniformCursor<SlotUniformCursor>
{
    public static SlotUniformCursor Open(CoverageData data) => new((UniformBranch)data);
    public static SlotUniformCursor Match(CoverageData? data) => new(data as UniformBranch);
    public bool Exists => Branch is not null;
    public CoverageKind Basis => Branch!.Basis;
    public byte Explicit => Branch!.Explicit;
    public byte Covered => Branch!.Covered;
    public Coverage Child(int key) => Branch!.Child(key);
    public static UniformWords ReadTerminal(Coverage value)
    {
        var terminal = (UniformTerminal)value.Data!;
        return new(terminal.Occupied, terminal.Unavailable);
    }
}

internal readonly record struct CompactUniformCursor(CompactUniformBranch? Branch) : IUniformCursor<CompactUniformCursor>
{
    public static CompactUniformCursor Open(CoverageData data) => new((CompactUniformBranch)data);
    public static CompactUniformCursor Match(CoverageData? data) => new(data as CompactUniformBranch);
    public bool Exists => Branch is not null;
    public CoverageKind Basis => Branch!.Basis;
    public byte Explicit => Branch!.Explicit;
    public byte Covered => Branch!.Covered;
    public Coverage Child(int key) => Branch!.Child(key);
    public static UniformWords ReadTerminal(Coverage value) => value.TerminalSlot == 0
        ? SlotUniformCursor.ReadTerminal(value)
        : ((CompactUniformBranch)value.Data!).Terminal(value.TerminalSlot - 1);
}
