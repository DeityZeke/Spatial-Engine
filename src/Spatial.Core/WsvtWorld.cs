using System.Numerics;
using System.Runtime.CompilerServices;

namespace SpatialLab;

internal enum WsvtLayout { Contiguous, Paged }
internal enum WsvtTraversal { Direct, Bricks, Summaries }

internal static class WsvtAddress
{
    public static GridPoint Key(GridPoint cell) => new(cell.X >> 5, cell.Y >> 5, cell.Z >> 5);
    public static int Word(GridPoint cell) => ((int)(cell.X & 16) << 2) | ((int)(cell.Y & 16) << 3) |
        ((int)(cell.Z & 16) << 4) | ((int)(cell.X >> 2) & 3) | ((int)cell.Y & 12) | ((int)(cell.Z << 2) & 48);
    public static int Bit(GridPoint cell) => ((int)cell.X & 3) | (((int)cell.Y & 3) << 2) | (((int)cell.Z & 3) << 4);
    public static GridPoint Local(int word, int bit = 0) => new(
        ((word >> 2) & 16) | ((word & 3) << 2) | (bit & 3),
        ((word >> 3) & 16) | (word & 12) | ((bit >> 2) & 3),
        ((word >> 4) & 16) | ((word & 48) >> 2) | (bit >> 4));
    public static GridBounds Bounds(GridPoint key, int shift) => new(
        new(key.X << shift, key.Y << shift, key.Z << shift),
        new((key.X + 1) << shift, (key.Y + 1) << shift, (key.Z + 1) << shift));
}

internal readonly record struct WsvtWord(ulong Occupied, ulong Known = ulong.MaxValue)
{
    public ulong Inspect => Occupied | ~Known;
    public PointOccupancy At(ulong bit) => (Occupied & bit) != 0 ? PointOccupancy.Occupied :
        (Known & bit) != 0 ? PointOccupancy.Empty : PointOccupancy.Nonresident;

    public static WsvtWord Uniform(OccupancyAuthority authority) => authority switch
    {
        OccupancyAuthority.Empty => new(0), OccupancyAuthority.Occupied => new(ulong.MaxValue),
        OccupancyAuthority.Unavailable => default, _ => throw new ArgumentOutOfRangeException(nameof(authority))
    };
}

internal readonly record struct WsvtPublication(int Regions, int Units, int Tables, int Summaries,
    long AuthorityBytesWritten, long ReferenceBytesWritten, long SummaryBytesWritten, RootDirectoryWork Directory);

// Each writer owns its staging dictionary and private copies. Readers reach only completed values.
internal sealed class WsvtWorld
{
    private readonly WsvtLayout _layout;
    private readonly bool _summaries;
    private readonly Dictionary<GridPoint, WsvtRegion.Builder> _pending = [];
    private WsvtSnapshot _current;
    private WsvtCopyWork _work;

    public WsvtWorld(DomainLattice lattice, WsvtLayout layout, bool summaries = true)
    {
        ArgumentNullException.ThrowIfNull(lattice);
        ArgumentOutOfRangeException.ThrowIfGreaterThan((uint)layout, (uint)WsvtLayout.Paged);
        _layout = layout;
        _summaries = summaries;
        _current = new(lattice, new(RootDirectoryMode.Hash256), 0, summaries);
    }

    public WsvtSnapshot Acquire() => Volatile.Read(ref _current);
    public WsvtPublication LastPublication { get; private set; }

    public void StageCell(GridPoint cell, bool occupied)
    {
        BrickCoordinates.ValidateCell(cell);
        var key = WsvtAddress.Key(cell);
        int word = WsvtAddress.Word(cell);
        var prior = Find(key, word, out var pending);
        ulong bit = 1UL << WsvtAddress.Bit(cell);
        if ((prior.Known & bit) == 0) throw new InvalidOperationException("Load the unavailable cell before editing it.");
        ulong value = occupied ? prior.Occupied | bit : prior.Occupied & ~bit;
        if (value != prior.Occupied) Builder(key, pending).Write(word, new(value, prior.Known), ref _work);
    }

    public void StageWord(GridPoint min, WsvtWord value)
    {
        ValidateAligned(min, 3);
        if ((value.Occupied & ~value.Known) != 0) throw new ArgumentException("Occupied cells must be known.", nameof(value));
        var key = WsvtAddress.Key(min);
        int index = WsvtAddress.Word(min);
        if (Find(key, index, out var pending) != value) Builder(key, pending).Write(index, value, ref _work);
    }

    public void StageRegion(GridPoint min, OccupancyAuthority authority)
    {
        ValidateAligned(min, 31);
        _ = WsvtWord.Uniform(authority);
        var key = WsvtAddress.Key(min);
        _pending[key] = new(_layout, _summaries, null, authority);
    }

    public void Discard()
    {
        _pending.Clear();
        _work = default;
    }

    public WsvtSnapshot Publish()
    {
        LastPublication = default;
        if (_pending.Count == 0) return _current;
        var before = _current;
        var edit = new PartitionedRootDirectory<WsvtRegion, WsvtRegion>.Edit(before.Directory, null);
        int regions = 0;
        try
        {
            foreach (var (key, builder) in _pending)
            {
                before.Directory.TryGet(key, out var old);
                var next = builder.Finish(WsvtAddress.Bounds(key, 5), ref _work);
                if (ReferenceEquals(old, next) || (old?.Authority is { } known && known == next?.Authority)) continue;
                edit.Replace(key, old, next);
                regions++;
            }
            var (directory, work) = edit.Complete();
            if (regions != 0) Volatile.Write(ref _current, new(before.Lattice, directory, before.Revision + 1, _summaries));
            LastPublication = new(regions, _work.Units, _work.Tables, _work.Summaries, _work.AuthorityBytes,
                _work.ReferenceBytes, _work.SummaryBytes, work);
            return _current;
        }
        finally { Discard(); }
    }

    private WsvtWord Find(GridPoint key, int word, out WsvtRegion.Builder? pending) =>
        _pending.TryGetValue(key, out pending) ? pending.Word(word) :
        _current.Directory.TryGet(key, out var region) ? region.Word(word) : new(0);

    private WsvtRegion.Builder Builder(GridPoint key, WsvtRegion.Builder? pending)
    {
        if (pending is not null) return pending;
        _current.Directory.TryGet(key, out var region);
        var builder = new WsvtRegion.Builder(_layout, _summaries, region);
        _pending.Add(key, builder);
        return builder;
    }

    private static void ValidateAligned(GridPoint min, int mask)
    {
        BrickCoordinates.ValidateCell(min);
        if (((min.X | min.Y | min.Z) & mask) != 0) throw new ArgumentException("Use an aligned finest-cell origin.", nameof(min));
    }
}

internal struct WsvtCopyWork
{
    public int Units, Tables, Summaries;
    public long AuthorityBytes, ReferenceBytes, SummaryBytes;
}

internal sealed class WsvtRegion : ITreeRoot<WsvtRegion>
{
    private readonly Words? _flat;
    private readonly Words?[]? _pages;
    private readonly Inspection? _inspection;

    private WsvtRegion(GridBounds bounds, OccupancyAuthority? authority, Words? flat, Words?[]? pages,
        Inspection? inspection, int occupied, int unavailable)
    {
        Bounds = bounds;
        Authority = authority;
        _flat = flat;
        _pages = pages;
        _inspection = inspection;
        Occupied = occupied;
        Unavailable = unavailable;
    }

    public GridBounds Bounds { get; }
    public OccupancyAuthority? Authority { get; }
    public int Occupied { get; }
    public int Unavailable { get; }
    bool ITreeRoot<WsvtRegion>.Full => Authority == OccupancyAuthority.Occupied;
    TreeMemory ITreeRoot<WsvtRegion>.Memory => new(1, 0, 0, 0, Occupied, 0, 0);
    WsvtRegion ITreeRoot<WsvtRegion>.Cursor => this;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public WsvtWord Word(int slot) => _flat is not null ? _flat.Word(slot) :
        _pages is not null ? _pages[slot >> 6]?.Word(slot & 63) ?? new(0) : WsvtWord.Uniform(Authority!.Value);

    public bool InspectPage(int page) => _inspection is null || (_inspection.Pages & (1 << page)) != 0;
    public bool InspectBrick(int slot) => _inspection is null || (_inspection.Bricks[slot >> 6] & (1UL << (slot & 63))) != 0;

    internal void Account(WsvtStorage storage)
    {
        if (!storage.Seen.Add(this)) return;
        storage.Regions++;
        if (_flat is not null) _flat.Account(storage);
        if (_pages is not null && storage.Seen.Add(_pages))
        {
            storage.Tables++;
            foreach (var page in _pages) page?.Account(storage);
        }
        if (_inspection is not null && storage.Seen.Add(_inspection)) storage.Summaries++;
    }

    [InlineArray(8)]
    private struct PageBits { private ulong _first; }

    private sealed class Inspection(PageBits bricks, byte pages)
    {
        public readonly PageBits Bricks = bricks;
        public readonly byte Pages = pages;
    }

    private sealed class Words
    {
        public static readonly Words Full = new(4096, 0);
        public static readonly Words Gap = new(0, 4096);
        private readonly ulong[]? _occupied;
        private ulong[]? _known;
        public int Occupied { get; private set; }
        public int Unavailable { get; private set; }

        private Words(int occupied, int unavailable) => (Occupied, Unavailable) = (occupied, unavailable);

        public Words(int size, Words? source, WsvtWord uniform, ref WsvtCopyWork work)
        {
            _occupied = source?._occupied is { } occupied ? (ulong[])occupied.Clone() : new ulong[size];
            if (source?._occupied is null)
            {
                if (source is not null) uniform = source.Word(0);
                if (uniform.Occupied != 0) Array.Fill(_occupied, uniform.Occupied);
            }
            Occupied = source?.Occupied ?? BitOperations.PopCount(uniform.Occupied) * size;
            Unavailable = source?.Unavailable ?? BitOperations.PopCount(~uniform.Known) * size;
            work.Units++;
            work.AuthorityBytes += size * sizeof(ulong);
            if (Unavailable == 0) return;
            _known = source?._known is { } known ? (ulong[])known.Clone() : new ulong[size];
            work.AuthorityBytes += size * sizeof(ulong);
        }

        public WsvtWord Word(int index) => _occupied is null
            ? new(Occupied != 0 ? ulong.MaxValue : 0, Unavailable != 0 ? 0 : ulong.MaxValue)
            : new(_occupied[index], _known?[index] ?? ulong.MaxValue);

        public void Write(int index, WsvtWord word, ref WsvtCopyWork work)
        {
            var before = Word(index);
            Occupied += BitOperations.PopCount(word.Occupied) - BitOperations.PopCount(before.Occupied);
            Unavailable += BitOperations.PopCount(before.Known) - BitOperations.PopCount(word.Known);
            _occupied![index] = word.Occupied;
            if (_known is null && word.Known != ulong.MaxValue)
            {
                _known = new ulong[_occupied.Length];
                Array.Fill(_known, ulong.MaxValue);
                work.AuthorityBytes += _known.Length * sizeof(ulong);
            }
            if (_known is not null) _known[index] = word.Known;
        }

        public void ClearRedundantCoverage()
        {
            if (Unavailable == 0) _known = null;
        }

        public void Account(WsvtStorage storage)
        {
            if (!storage.Seen.Add(this)) return;
            storage.Units++;
            if (_occupied is not null) storage.AuthorityBytes += storage.Directory.Array(_occupied);
            if (_known is not null) storage.CoverageBytes += storage.Directory.Array(_known);
        }
    }

    internal sealed class Builder
    {
        private readonly WsvtLayout _layout;
        private readonly bool _trackSummaries;
        private readonly WsvtRegion? _source;
        private readonly OccupancyAuthority _initial;
        private Words? _flat;
        private Words?[]? _pages;
        private byte _writable;
        private PageBits _brickBits;

        public Builder(WsvtLayout layout, bool summaries, WsvtRegion? source, OccupancyAuthority initial = OccupancyAuthority.Empty)
        {
            _layout = layout;
            _trackSummaries = summaries;
            _source = source;
            _initial = source?.Authority ?? initial;
            if (source?._inspection is { } summary) _brickBits = summary.Bricks;
            else if (summaries && _initial != OccupancyAuthority.Empty)
                for (int i = 0; i < 8; i++) _brickBits[i] = ulong.MaxValue;
        }

        public WsvtWord Word(int index) => _flat is not null ? _flat.Word(index) :
            _pages is not null ? _pages[index >> 6]?.Word(index & 63) ?? new(0) :
            _source?.Word(index) ?? WsvtWord.Uniform(_initial);

        public void Write(int index, WsvtWord word, ref WsvtCopyWork work)
        {
            int page = index >> 6;
            if (_layout == WsvtLayout.Contiguous)
            {
                _flat ??= new Words(512, _source?._flat, WsvtWord.Uniform(_initial), ref work);
                _flat.Write(index, word, ref work);
            }
            else
            {
                if (_pages is null)
                {
                    _pages = _source?._pages is { } sourcePages ? (Words?[])sourcePages.Clone() : new Words?[8];
                    var uniform = _initial == OccupancyAuthority.Occupied ? Words.Full :
                        _initial == OccupancyAuthority.Unavailable ? Words.Gap : null;
                    if (uniform is not null) Array.Fill(_pages, uniform);
                    work.Tables++;
                    work.ReferenceBytes += 8 * IntPtr.Size;
                }
                if ((_writable & (1 << page)) == 0)
                {
                    _pages[page] = new Words(64, _pages[page], new(0), ref work);
                    _writable |= (byte)(1 << page);
                }
                _pages[page]!.Write(index & 63, word, ref work);
            }
            if (!_trackSummaries) return;
            ulong bit = 1UL << (index & 63);
            if (word.Inspect == 0) _brickBits[page] &= ~bit;
            else _brickBits[page] |= bit;
        }

        public WsvtRegion? Finish(GridBounds bounds, ref WsvtCopyWork work)
        {
            int occupied = _flat?.Occupied ?? 0, unavailable = _flat?.Unavailable ?? 0;
            if (_pages is not null)
                for (int i = 0; i < 8; i++)
                {
                    if (_pages[i] is not { } words) continue;
                    occupied += words.Occupied;
                    unavailable += words.Unavailable;
                    if ((_writable & (1 << i)) == 0) continue;
                    words.ClearRedundantCoverage();
                    if (words.Occupied == 4096) _pages[i] = Words.Full;
                    else if (words.Unavailable == 4096) _pages[i] = Words.Gap;
                    else if (words.Occupied == 0 && words.Unavailable == 0) _pages[i] = null;
                }
            else if (_flat is null)
            {
                if (_source is not null) return _source;
                occupied = _initial == OccupancyAuthority.Occupied ? 32768 : 0;
                unavailable = _initial == OccupancyAuthority.Unavailable ? 32768 : 0;
            }
            _flat?.ClearRedundantCoverage();
            if (occupied == 0 && unavailable == 0) return null;
            if (occupied == 32768 || unavailable == 32768)
                return new(bounds, occupied != 0 ? OccupancyAuthority.Occupied : OccupancyAuthority.Unavailable,
                    null, null, null, occupied, unavailable);

            Inspection? summary = null;
            if (_trackSummaries)
            {
                byte pages = 0;
                for (int i = 0; i < 8; i++) if (_brickBits[i] != 0) pages |= (byte)(1 << i);
                summary = new(_brickBits, pages);
                work.Summaries++;
                work.SummaryBytes += 65;
            }
            return new(bounds, null, _flat, _pages, summary, occupied, unavailable);
        }
    }
}

internal sealed class WsvtStorage
{
    internal readonly SnapshotAccounting Directory = new();
    internal readonly HashSet<object> Seen = new(ReferenceEqualityComparer.Instance);
    public int Regions, Units, Tables, Summaries;
    public long AuthorityBytes, CoverageBytes;
    public long DirectoryBytes => Directory.ReservedBytes;
    public long RawBytes => DirectoryBytes + AuthorityBytes + CoverageBytes + Tables * 8L * IntPtr.Size + Summaries * 65L;
}
