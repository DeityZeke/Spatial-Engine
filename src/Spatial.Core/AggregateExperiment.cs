using System.Numerics;

namespace SpatialLab;

internal enum AggregateKind { Coverage, Moments }
internal enum AggregatePolicy { Eager, Batched, OnDemand, Cached, Hybrid }
internal enum AggregateIdentity { Snapshot, Backing }

// All coordinates in the first moments are relative to the requested region's minimum.
internal readonly record struct RegionAggregate(UInt128 Occupied, UInt128 Unavailable, UInt128 MixedTiles, UInt128 X, UInt128 Y, UInt128 Z)
{
    public static RegionAggregate operator +(RegionAggregate a, RegionAggregate b) =>
        new(a.Occupied + b.Occupied, a.Unavailable + b.Unavailable, a.MixedTiles + b.MixedTiles, a.X + b.X, a.Y + b.Y, a.Z + b.Z);

    public static RegionAggregate operator -(RegionAggregate a, RegionAggregate b) =>
        new(a.Occupied - b.Occupied, a.Unavailable - b.Unavailable, a.MixedTiles - b.MixedTiles, a.X - b.X, a.Y - b.Y, a.Z - b.Z);

    public RegionAggregate Translate(GridPoint offset, AggregateKind kind) => kind == AggregateKind.Coverage ? this
        : new(Occupied, Unavailable, MixedTiles, X + Occupied * (UInt128)offset.X, Y + Occupied * (UInt128)offset.Y,
            Z + Occupied * (UInt128)offset.Z);

    public static RegionAggregate Uniform(CoverageKind state, int shift, AggregateKind kind)
    {
        UInt128 count = Coverage.Volume(shift);
        if (state == CoverageKind.Unavailable)
            return new(0, count, 0, 0, 0, 0);
        if (state != CoverageKind.Full)
            return default;
        UInt128 moment = kind == AggregateKind.Moments ? count * ((UInt128.One << shift) - 1) / 2 : 0;
        return new(count, 0, 0, moment, moment, moment);
    }

    public static RegionAggregate Terminal(ulong occupied, ulong unavailable, GridPoint start, int shift, AggregateKind kind)
    {
        ulong mask = UniformTerminal.Mask(start, shift);
        UInt128 count = (uint)BitOperations.PopCount(occupied & mask);
        UInt128 unknown = (uint)BitOperations.PopCount(unavailable & mask);
        UInt128 mixed = count != 0 && ((~(occupied | unavailable)) & mask) != 0 ? 1u : 0;
        if (kind == AggregateKind.Coverage)
            return new(count, unknown, mixed, 0, 0, 0);
        var origin = new GridPoint(start.X & 3, start.Y & 3, start.Z & 3);
        UInt128 x = 0, y = 0, z = 0;
        for (ulong bits = occupied & mask; bits != 0; bits &= bits - 1)
        {
            var cell = TreeCoordinates.ChildMin(default, BitOperations.TrailingZeroCount(bits), 0);
            x += (UInt128)(cell.X - origin.X);
            y += (UInt128)(cell.Y - origin.Y);
            z += (UInt128)(cell.Z - origin.Z);
        }
        return new(count, unknown, mixed, x, y, z);
    }

    public static RegionAggregate Brick(BrickEntry entry, AggregateKind kind) =>
        Terminal(entry.Block.Mask, entry.Nonresident ? ulong.MaxValue : 0, default, 2, kind);
}

internal record struct AggregateWork
{
    public long Computations, Inspected, ChildHits, Checks, Hits, Misses, Evictions, DirtyWrites, ComponentComputations, RelativeReads;

    public void Add(AggregateWork other)
    {
        Computations += other.Computations;
        Inspected += other.Inspected;
        ChildHits += other.ChildHits;
        Checks += other.Checks;
        Hits += other.Hits;
        Misses += other.Misses;
        Evictions += other.Evictions;
        DirtyWrites += other.DirtyWrites;
        ComponentComputations += other.ComponentComputations;
        RelativeReads += other.RelativeReads;
    }
}

internal readonly record struct AggregateView
{
    public TreeSnapshot? Explicit { get; }
    public UniformSnapshot? Native { get; }
    public DomainLattice Lattice => Explicit?.Lattice ?? Native!.Lattice;
    public object Snapshot => (object?)Explicit ?? Native!;
    public long Revision => Explicit?.Revision ?? Native!.Revision;

    public AggregateView(TreeSnapshot tree)
    {
        if (tree.SiblingRoots is null || tree.Layout != TreeLayout.Octree || tree.Compress
            || (tree.Pages != TreePageMode.None && !ParentColumnWriter.Enabled(tree.Pages)))
            throw new ArgumentException("The aggregate experiment requires flat, uncompressed incremental octree backing.", nameof(tree));
        Explicit = tree;
    }

    public AggregateView(UniformSnapshot native) => Native = native;

    public object RootIdentity(GridPoint root) => Native is { } native
        ? AggregateReader.Authority(native.Root(root))
        : Explicit!.TryGetSibling(root, out var entry) ? entry.Group : AggregateReader.EmptyIdentity;
}

// Immutable laboratory input. Identity comes from the source, not a revision number shared by several sources.
internal readonly record struct AggregateProvider
{
    private static long _nextIdentity;
    public long Identity { get; private init; }
    public long Relevant { get; private init; }
    public long Unrelated { get; private init; }
    public int Delta { get; private init; }
    public static AggregateProvider Create(short delta) => new() { Identity = Interlocked.Increment(ref _nextIdentity), Delta = delta };
    public AggregateProvider SetDelta(short delta) => delta == Delta ? this : this with { Delta = delta, Relevant = checked(Relevant + 1) };
    public AggregateProvider ChangeUnrelated() => this with { Unrelated = checked(Unrelated + 1) };
}

// All occupied samples inherit Base + Delta except the optional absolute immediate child.
internal readonly record struct ComponentFrame(short Base, AggregateProvider Provider, int AbsoluteChild = -1, short Absolute = 0,
    short Scale = 1, bool Relative = true);
internal readonly record struct ComponentAggregate(UInt128 Count, UInt128 Unavailable, Int128 Sum);
internal readonly record struct AggregateStorage(int Entries, long PayloadBytes, long IndexBytes)
{
    public long Bytes => PayloadBytes + IndexBytes;

    public static AggregateStorage operator +(AggregateStorage a, AggregateStorage b) =>
        new(a.Entries + b.Entries, a.PayloadBytes + b.PayloadBytes, a.IndexBytes + b.IndexBytes);
}

internal readonly record struct AggregateSlot(GridPoint Address, int Shift, int Selector, AggregateKind Kind);
internal readonly record struct ComponentSlot(GridPoint Root, long Provider, long Revision, int Delta, int Base,
    int AbsoluteChild, int Absolute, int Scale, bool Relative);

// One bounded direct-mapped table. A hash collision can displace an entry, never validate one.
// Weak targets avoid making the cache the owner of a sibling group or an entire publication.
internal sealed class AggregateCache<TKey, TValue> where TKey : struct, IEquatable<TKey> where TValue : struct
{
    private readonly (WeakReference<object>? Owner, TKey Key, TValue Value)[] _slots;

    public AggregateCache(int count) => _slots = new (WeakReference<object>?, TKey, TValue)[count];
    private int _entries;
    public AggregateStorage Storage
    {
        get
        {
            int payload = System.Runtime.CompilerServices.Unsafe.SizeOf<TValue>();
            int slot = System.Runtime.CompilerServices.Unsafe.SizeOf<(WeakReference<object>?, TKey, TValue)>();
            return new(_entries, (long)_slots.Length * payload, 24L + (long)_slots.Length * (slot - payload)
                + _entries * 40L); // x64 weak-reference wrapper and handle estimate
        }
    }

    private int Index(object owner, TKey key) => HashCode.Combine(System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(owner), key)
        & (_slots.Length - 1);

    public bool TryGet(object owner, TKey key, out TValue value)
    {
        ref var slot = ref _slots[Index(owner, key)];
        if (slot.Owner is { } reference && reference.TryGetTarget(out var target) && ReferenceEquals(target, owner)
            && key.Equals(slot.Key))
        {
            value = slot.Value;
            return true;
        }
        value = default;
        return false;
    }

    public void Store(object owner, TKey key, TValue value, ref AggregateWork work)
    {
        ref var slot = ref _slots[Index(owner, key)];
        if (slot.Owner is null)
        {
            slot.Owner = new WeakReference<object>(owner);
            _entries++;
        }
        else
        {
            if (slot.Owner.TryGetTarget(out var target) && (!ReferenceEquals(target, owner) || !slot.Key.Equals(key)))
                work.Evictions++;
            slot.Owner.SetTarget(owner);
        }
        slot.Key = key;
        slot.Value = value;
    }
}
