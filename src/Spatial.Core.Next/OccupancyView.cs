namespace Spatial.Next;

public readonly record struct Census(int Regions, int EntryBytes, long DirectoryBytes,
    long Payload, long Coverage, int SummarySlots, int[] Population, Dictionary<string, int> Forms);

/// <summary>Immutable publication. Reference identity is a valid cache key for this world.</summary>
public sealed partial class OccupancyView
{
    internal readonly record struct Row(GridPoint Key, Block Value);
    internal readonly Row[]?[] Rows;
    internal Dictionary<GridPoint, int>? Summary;
    internal GridBounds? Envelope;
    internal readonly Travel Mode;
    public long Revision { get; }
    internal static int Partition(GridPoint key)
    {
        unchecked
        {
            ulong value = (ulong)(key.X) * 0x9E3779B185EBCA87UL
                ^ BitOperations.RotateLeft((ulong)(key.Y) * 0xC2B2AE3D27D4EB4FUL, 21)
                ^ BitOperations.RotateLeft((ulong)(key.Z) * 0x165667B19E3779F9UL, 42);
            value ^= value >> 33;
            value *= 0xFF51AFD7ED558CCDUL;
            return (int)(value ^ (value >> 33)) & 255;
        }
    }
    internal OccupancyView(Travel mode)
    {
        Mode = mode;
        Rows = new Row[256][];
    }
    internal OccupancyView(OccupancyView s)
    {
        Mode = s.Mode;
        Envelope = s.Envelope; Summary = s.Summary;
        Revision = checked(s.Revision + 1);
        Rows = (Row[]?[])s.Rows.Clone();
    }
    internal static int Compare(GridPoint a, GridPoint b) => a.X != b.X ? a.X.CompareTo(b.X) :
        a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.Z.CompareTo(b.Z);
    internal static int Search(Row[] rows, GridPoint key)
    {
        int lo = 0, hi = rows.Length - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1, c = Compare(rows[mid].Key, key);
            if (c == 0) return mid;
            if (c < 0) lo = mid + 1; else hi = mid - 1;
        }
        return ~lo;
    }
    internal Block Find(GridPoint key)
    {
        int b = Partition(key);
        var a = Rows[b];
        if (a == null) return default;
        int i = Search(a, key);
        return i < 0 ? default : a[i].Value;
    }
    internal IEnumerable<Row> Entries()
    {
        foreach (var a in Rows) if (a != null) foreach (var item in a) yield return item;
    }
    public Census Measure()
    {
        int[] pop = new int[256];
        long bytes = 0, gaps = 0;
        var forms = new Dictionary<string, int>();
        foreach (var (key, b) in Entries())
        {
            pop[Partition(key)]++;
            bytes += b.Bytes; gaps += b.GapBytes;
            string f = b.Count switch { 0 => "gapOnly", 1 when !b.Dense => "single", 4095 when !b.Dense => "hole", _ => b.Kind };
            forms[f] = forms.GetValueOrDefault(f) + 1;
        }
        int size = System.Runtime.CompilerServices.Unsafe.SizeOf<Row>();
        int count = pop.Sum();
        return new(count, size, Rows.Length * IntPtr.Size + (long)size * count, bytes, gaps,
            Summary?.Capacity ?? 0, pop, forms);
    }
    public (string Form, int Payload, int Coverage) Describe(GridPoint p)
    {
        p.Validate();
        var b = Find(p.Root); return (b.Kind, b.Bytes, b.GapBytes);
    }
    public PointOccupancy GetCell(GridPoint p)
    {
        p.Validate();
        return Find(p.Root).Point(Address.Encode(p));
    }

    /// <summary>One immutable 16-cell region, valid across publications.</summary>
    public readonly struct Local
    {
        readonly GridPoint root;
        readonly Block block;
        readonly bool valid;
        internal Local(GridPoint key, Block value) { root = key; block = value; valid = true; }
        public bool Contains(GridPoint p) => valid && p.Root == root;
        public PointOccupancy GetCell(GridPoint p)
        {
            if (!Contains(p)) throw new ArgumentOutOfRangeException(nameof(p));
            return block.Point(Address.Encode(p));
        }
    }
    public Local Resolve(GridPoint p)
    {
        p.Validate();
        return new(p.Root, Find(p.Root));
    }
    public RegionResult Classify(GridPoint p, int size = 8)
    {
        Validate(p, size);
        return Find(p.Root).Region(p, size);
    }
    public OccupiedCells Copy(GridPoint p, Span<GridPoint> output, int size = 8)
    {
        Validate(p, size);
        return OrderedCopy(p, output, size);
    }
    public (int Count, bool Gap) Count(GridPoint p, int size = 8) => Scan(p, size, false);
    public PointOccupancy Presence(GridPoint p, int size = 8)
    {
        var (n, gap) = Scan(p, size, true);
        return n != 0 ? PointOccupancy.Occupied : gap ? PointOccupancy.Nonresident : PointOccupancy.Empty;
    }
    (int, bool) Scan(GridPoint p, int size, bool any)
    {
        Validate(p, size);
        var b = Find(p.Root);
        if (size == 16) return (b.Count, b.GapBytes != 0);
        int start = Address.Encode(p) >> 6, n = 0;
        bool gap = false;
        for (int j = start; j < start + size * size * size / 64; j++)
        {
            n += BitOperations.PopCount(b.Word(j));
            if (n != 0 && any) break;
            gap |= b.GapWord(j) != 0;
        }
        return (n, gap);
    }
    /// <summary>Four cells per axis starting at p. Bits are indexed by x + 4y + 16z.</summary>
    public (ulong bits, ulong gaps) Mask(GridPoint p)
    {
        p.Validate(4);
        int ox = (int)p.X & 3, oy = (int)p.Y & 3, oz = (int)p.Z & 3;
        if ((ox | oy | oz) == 0) return Aligned(Find(p.Root), p);
        ulong bits = 0, gaps = 0;
        for (int z = -oz; z < 4; z += 4) for (int y = -oy; y < 4; y += 4) for (int x = -ox; x < 4; x += 4)
        {
            GridPoint q = new(p.X + x, p.Y + y, p.Z + z);
            var a = Aligned(Find(q.Root), q);
            int left = Math.Max(0, x);
            ulong mask = (1UL << (4 - Math.Abs(x))) - 1;
            for (int k = Math.Max(0, z); k < Math.Min(4, z + 4); k++)
                for (int j = Math.Max(0, y); j < Math.Min(4, y + 4); j++)
                {
                    int dst = left + 4 * j + 16 * k, src = dst - x - 4 * y - 16 * z;
                    bits |= ((a.bits >> src) & mask) << dst;
                    gaps |= ((a.gaps >> src) & mask) << dst;
                }
        }
        return (bits, gaps);
    }

    private static void Validate(GridPoint p, int size)
    {
        p.Validate(size);
        if (size is not (4 or 8 or 16) || ((p.X | p.Y | p.Z) & (size - 1)) != 0) throw new ArgumentException("Aligned region required");
    }
    private static (ulong bits, ulong gaps) Aligned(Block b, GridPoint p)
    {
        int index = Address.Encode(p) >> 6;
        return (b.Word(index), b.GapWord(index));
    }
    private OccupiedCells OrderedCopy(GridPoint p, Span<GridPoint> output, int size)
    {
        var b = Find(p.Root);
        if (!b.Present) return default;
        int n = 0;
        bool gap = false;
        Span<(ulong bits, ulong gaps)> tiles = stackalloc (ulong, ulong)[64];
        int side = size / 4;
        for (int i = 0; i < side * side * side; i++)
            tiles[i] = Aligned(b, new(p.X + 4 * (i % side), p.Y + 4 * (i / side % side), p.Z + 4 * (i / (side * side))));
        for (int z = 0; z < size; z++)
            for (int y = 0; y < size; y++)
            {
                ulong row = 0;
                int shift = 4 * (y & 3) + 16 * (z & 3);
                for (int x = 0; x < side; x++)
                {
                    var t = tiles[x + side * (y / 4 + side * (z / 4))];
                    row |= ((t.bits >> shift) & 15) << (4 * x);
                    gap |= ((t.gaps >> shift) & 15) != 0;
                }
                for (; row != 0; row &= row - 1)
                {
                    if (n == output.Length) return new(n, OccupancyRegionStop.OutputCapacity, gap);
                    output[n++] = new(p.X + BitOperations.TrailingZeroCount(row), p.Y + y, p.Z + z);
                }
            }
        return new(n, OccupancyRegionStop.Complete, gap);
    }
}
