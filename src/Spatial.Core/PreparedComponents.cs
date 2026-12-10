using System.Numerics;

namespace SpatialLab;

internal enum NumericEncoding { Absent, Inherited, Uniform, Sparse, Dense }
internal enum PreparedIdentity { Snapshot, Parent, Child, Column }
internal enum PreparedDestination { Packed, Stable }

// Synthetic exact additive channel. The related provider supplies a uniform signed offset.
internal readonly record struct NumericContext(short Base, AggregateProvider Provider, sbyte Scale = 1)
{
    public int EffectiveBase => Base + Provider.Delta;
}

internal sealed class PreparedColumn
{
    public const int Missing = int.MinValue;
    private readonly short[] _values;
    private readonly short _uniform;
    private readonly int _storedSum;

    private PreparedColumn(int length, NumericEncoding encoding, ulong presence, ulong absolute, short uniform, short[] values)
    {
        Length = length;
        Encoding = encoding;
        Presence = presence;
        Absolute = absolute;
        _uniform = uniform;
        _values = values;
        foreach (short value in values)
            _storedSum += value;
    }

    public int Length { get; }
    public NumericEncoding Encoding { get; }
    public ulong Presence { get; }
    public ulong Absolute { get; }
    public int PayloadBytes => _values.Length * sizeof(short);
    public bool UsesInheritedBase => Encoding is NumericEncoding.Inherited or NumericEncoding.Sparse
        || (Encoding == NumericEncoding.Dense && BitOperations.PopCount(Absolute) < Length);

    public static PreparedColumn Tagged(int length, NumericEncoding encoding, short uniform = 0)
    {
        ValidateLength(length);
        if (encoding is not (NumericEncoding.Absent or NumericEncoding.Inherited or NumericEncoding.Uniform))
            throw new ArgumentOutOfRangeException(nameof(encoding));
        return new(length, encoding, 0, 0, uniform, []);
    }

    public static PreparedColumn Create(int length, ulong presence, ulong absolute, ReadOnlySpan<short> values)
    {
        ValidateLength(length);
        ulong mask = ulong.MaxValue >> (64 - length);
        if (presence == 0 || (presence & ~mask) != 0 || (absolute & ~presence) != 0
            || values.Length != BitOperations.PopCount(presence))
            throw new ArgumentException("Numeric columns require one value for each present slot.");
        return new(length, presence == mask ? NumericEncoding.Dense : NumericEncoding.Sparse, presence, absolute, 0, values.ToArray());
    }

    private static void ValidateLength(int length)
    {
        if (length is not (8 or 64))
            throw new ArgumentOutOfRangeException(nameof(length));
    }

    // Only an already-dense column can be borrowed as a dense numeric span.
    public bool TryBorrowDense(out ReadOnlySpan<short> column)
    {
        column = Encoding == NumericEncoding.Dense ? _values : default;
        return Encoding == NumericEncoding.Dense;
    }

    public int Value(int localIndex, NumericContext context)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)localIndex, (uint)Length);
        return ValueUnchecked(localIndex, context);
    }

    private int ValueUnchecked(int localIndex, NumericContext context)
    {
        if (Encoding == NumericEncoding.Absent)
            return Missing;
        if (Encoding == NumericEncoding.Uniform)
            return _uniform * context.Scale;
        ulong bit = 1UL << localIndex;
        int basis = (Absolute & bit) != 0 ? 0 : context.EffectiveBase;
        int offset = (Presence & bit) == 0 ? 0
            : _values[Encoding == NumericEncoding.Dense ? localIndex : TreeReadStorage.Rank(Presence, bit)];
        return (basis + offset) * context.Scale;
    }

    public void CopyEffective(Span<int> destination, NumericContext context)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(destination.Length, Length);
        if (TryBorrowDense(out var values))
        {
            int basis = context.EffectiveBase;
            for (int i = 0; i < values.Length; i++)
                destination[i] = (values[i] + ((Absolute & (1UL << i)) == 0 ? basis : 0)) * context.Scale;
            return;
        }
        for (int i = 0; i < Length; i++)
            destination[i] = ValueUnchecked(i, context);
    }

    public long RelativeSum(NumericContext context) => Encoding switch
    {
        NumericEncoding.Absent => 0,
        NumericEncoding.Uniform => (long)_uniform * Length * context.Scale,
        _ => ((long)_storedSum + (long)(Length - BitOperations.PopCount(Absolute)) * context.EffectiveBase) * context.Scale
    };

    public PreparedColumn WithValue(int localIndex, short value, bool absolute)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)localIndex, (uint)Length);
        if (Encoding is NumericEncoding.Absent or NumericEncoding.Uniform)
            throw new InvalidOperationException("Replace an absent or uniform column before editing a local override.");
        ulong bit = 1UL << localIndex;
        int rank = TreeReadStorage.Rank(Presence, bit);
        if ((Presence & bit) != 0 && _values[rank] == value && ((Absolute & bit) != 0) == absolute)
            return this;
        ulong next = Presence | bit;
        int count = BitOperations.PopCount(next);
        var values = new short[count];
        _values.AsSpan(0, rank).CopyTo(values);
        _values.AsSpan(rank + ((Presence & bit) != 0 ? 1 : 0)).CopyTo(values.AsSpan(rank + 1));
        values[rank] = value;
        return new(Length, count == Length ? NumericEncoding.Dense : NumericEncoding.Sparse, next,
            absolute ? Absolute | bit : Absolute & ~bit, 0, values);
    }
}

// Two independently authored columns, which can use different logical resolutions.
internal sealed record PreparedChild(PreparedColumn Primary, PreparedColumn Secondary)
{
    public PreparedColumn Column(bool secondary) => secondary ? Secondary : Primary;
}

internal sealed class PreparedParent
{
    public const int Fanout = 8;
    private readonly PreparedChild[] _children;
    public byte Presence { get; }
    public ReadOnlySpan<PreparedChild> Children => _children;

    public PreparedParent(byte presence, ReadOnlySpan<PreparedChild> children) : this(presence, children.ToArray())
    {
        if (BitOperations.PopCount((uint)presence) != children.Length)
            throw new ArgumentException("Packed children must match the presence mask.", nameof(children));
    }

    private PreparedParent(byte presence, PreparedChild[] children)
    {
        Presence = presence;
        _children = children;
    }

    public PreparedChild? Child(int logicalIndex)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual((uint)logicalIndex, (uint)Fanout);
        uint bit = 1u << logicalIndex;
        return (Presence & bit) != 0 ? _children[BitOperations.PopCount(Presence & (bit - 1))] : null;
    }

    public PreparedParent Replace(int logicalIndex, PreparedChild? child)
    {
        if (ReferenceEquals(Child(logicalIndex), child))
            return this;
        uint bit = 1u << logicalIndex;
        int rank = BitOperations.PopCount(Presence & (bit - 1));
        int oldSlots = (Presence & bit) != 0 ? 1 : 0;
        int newSlots = child is null ? 0 : 1;
        var next = new PreparedChild[_children.Length + newSlots - oldSlots];
        _children.AsSpan(0, rank).CopyTo(next);
        _children.AsSpan(rank + oldSlots).CopyTo(next.AsSpan(rank + newSlots));
        if (child is not null)
            next[rank] = child;
        return new((byte)(child is null ? Presence & ~bit : Presence | bit), next);
    }
}

internal sealed class PreparedSnapshot
{
    private readonly PreparedParent[] _parents;
    public int ParentCount => _parents.Length;
    public long Revision { get; }
    public ReadOnlySpan<PreparedParent> Parents => _parents;
    public PreparedParent Parent(int index) => _parents[index];
    private readonly int _primaryLength, _secondaryLength;

    public PreparedSnapshot(ReadOnlySpan<PreparedParent> parents, int primaryLength = 64, int secondaryLength = 8)
        : this(parents.ToArray(), 0, primaryLength, secondaryLength)
    {
        if (primaryLength is not (8 or 64) || secondaryLength is not (8 or 64))
            throw new ArgumentException("The synthetic fixture uses eight or 64 slots per column.");
        foreach (var parent in _parents)
            foreach (var child in parent.Children)
                Validate(child);
    }

    private PreparedSnapshot(PreparedParent[] parents, long revision, int primaryLength, int secondaryLength)
    {
        _parents = parents;
        Revision = revision;
        _primaryLength = primaryLength;
        _secondaryLength = secondaryLength;
    }

    public int Length(bool secondary) => secondary ? _secondaryLength : _primaryLength;

    private void Validate(PreparedChild child)
    {
        if (child.Primary.Length != _primaryLength || child.Secondary.Length != _secondaryLength)
            throw new ArgumentException("Child columns must match the selected channel resolutions.", nameof(child));
    }

    public PreparedSnapshot Replace(int parent, int child, PreparedChild? value)
    {
        if (value is not null)
            Validate(value);
        var previous = _parents[parent];
        var next = previous.Replace(child, value);
        if (next == previous)
            return this;
        var roots = (PreparedParent[])_parents.Clone();
        roots[parent] = next;
        return new(roots, checked(Revision + 1), _primaryLength, _secondaryLength);
    }

    public PreparedSnapshot SetValue(int parent, int child, bool secondary, int local, short value, bool absolute)
    {
        var prior = Parent(parent).Child(child) ?? throw new InvalidOperationException("Add a child before setting its values.");
        var before = prior.Column(secondary);
        var next = before.WithValue(local, value, absolute);
        return next == before ? this : Replace(parent, child, secondary ? prior with { Secondary = next } : prior with { Primary = next });
    }
}

internal readonly record struct PreparedRefreshWork(int Checked, int Refreshed, int Reused, long CopiedBytes);

// Caller-owned scratch. Snapshots remain immutable and are safe for independent concurrent readers.
internal sealed class PreparedBuffer
{
    private readonly record struct Stamp(int Logical, object? Owner, short Base, long Provider, long Revision, int Offset, sbyte Scale);
    private static readonly Stamp Unassigned = new(int.MaxValue, null, 0, 0, 0, 0, 0);
    private readonly Stamp[] _stamps;
    private readonly int[] _values;
    private readonly int _length;
    private readonly PreparedIdentity _identity;
    private readonly PreparedDestination _destination;
    private int _active;

    public PreparedBuffer(int parents, int length, PreparedIdentity identity, PreparedDestination destination)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(parents);
        if (length is not (8 or 64))
            throw new ArgumentOutOfRangeException(nameof(length));
        _length = length;
        _identity = identity;
        _destination = destination;
        _stamps = new Stamp[checked(parents * PreparedParent.Fanout)];
        _values = new int[checked(_stamps.Length * length)];
        Array.Fill(_stamps, Unassigned);
    }

    public ReadOnlySpan<int> Values => _values.AsSpan(0, _active * _length);
    public long ScratchBytes => _values.LongLength * sizeof(int)
        + _stamps.LongLength * System.Runtime.CompilerServices.Unsafe.SizeOf<Stamp>();

    public PreparedRefreshWork Refresh(PreparedSnapshot snapshot, bool secondary, NumericContext context)
    {
        if (snapshot.ParentCount * (long)PreparedParent.Fanout != _stamps.Length || snapshot.Length(secondary) != _length)
            throw new ArgumentException("The snapshot must match the scratch destination size.", nameof(snapshot));
        int slot = 0, refreshed = 0;
        for (int parentIndex = 0; parentIndex < snapshot.ParentCount; parentIndex++)
        {
            var parent = snapshot.Parent(parentIndex);
            for (int key = 0; key < PreparedParent.Fanout; key++)
            {
                var child = parent.Child(key);
                if (child is null && _destination == PreparedDestination.Packed)
                    continue;
                var column = child?.Column(secondary);
                object? owner = column is null ? null : _identity switch
                {
                    PreparedIdentity.Snapshot => snapshot,
                    PreparedIdentity.Parent => parent,
                    PreparedIdentity.Child => child,
                    _ => column
                };
                bool inherited = column?.UsesInheritedBase == true;
                // A negative logical token for the secondary channel distinguishes independent selections.
                int logical = parentIndex * PreparedParent.Fanout + key;
                var stamp = new Stamp(secondary ? ~logical : logical, owner, inherited ? context.Base : (short)0,
                    inherited ? context.Provider.Identity : 0, inherited ? context.Provider.Relevant : 0,
                    inherited ? context.Provider.Delta : 0, column is null ? (sbyte)0 : context.Scale);
                ref var previous = ref _stamps[slot];
                if (!ReferenceEquals(previous.Owner, stamp.Owner) || previous with { Owner = null } != stamp with { Owner = null })
                {
                    Span<int> destination = _values.AsSpan(slot * _length, _length);
                    if (column is null)
                        destination.Fill(PreparedColumn.Missing);
                    else
                        column.CopyEffective(destination, context);
                    previous = stamp;
                    refreshed++;
                }
                slot++;
            }
        }
        if (slot < _active)
            Array.Fill(_stamps, Unassigned, slot, _active - slot);
        _active = slot;
        return new(slot, refreshed, slot - refreshed, (long)refreshed * _length * sizeof(int));
    }
}
