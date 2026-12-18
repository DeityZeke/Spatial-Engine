using System.Runtime.CompilerServices;
namespace Spatial.Next;

internal static class Address
{
    // Low six bits are XYZ within a 4³ word. Eight adjacent words form an 8³ octant.
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Encode(GridPoint p)
    {
        int x = (int)(p.X & 15), y = (int)(p.Y & 15), z = (int)(p.Z & 15);
        int oct = ((x & 8) << 6) | ((y & 8) << 7) | ((z & 8) << 8);
        return oct | ((x & 4) << 4) | ((y & 4) << 5) | ((z & 4) << 6) | (x & 3) | ((y & 3) << 2) | ((z & 3) << 4);
    }
}

// Descriptor lives inside a directory entry. No mutable arrays escape the owner.
internal readonly struct Block
{
    private readonly Array? data;
    private readonly ulong[]? unknown;
    public readonly ushort Count;
    public readonly ushort Single;
    public readonly bool Holes;
    public bool Dense => data is ulong[];
    public bool Present => Count != 0 || unknown != null;
    public int Exceptions => Holes ? 4096 - Count : Count;
    public int GapBytes => unknown == null ? 0 : 512;
    public int Bytes => data is ushort[] a ? 2 * a.Length : Dense ? 512 : 0;
    public string Kind => !Present ? "air" : Count == 0 ? "coverage" : Count == 4096 ? "full" :
        Dense ? "dense" : Holes ? "holes" : Count == 1 ? "single" : "sparse";

    internal Block(Array? payload, ulong[]? gaps, int count, bool holes, ushort one = 0)
    {
        data = payload;
        unknown = gaps;
        Count = checked((ushort)count);
        Holes = holes;
        Single = one;
    }

    internal PointOccupancy Point(int i)
    {
        bool hit = data is ulong[] bits ? (bits[i >> 6] & (1UL << i)) != 0 :
            Holes ^ (data is ushort[] a ? Array.BinarySearch(a, (ushort)i) >= 0 : Exceptions == 1 && i == Single);
        if (hit) return PointOccupancy.Occupied;
        return unknown != null && (unknown[i >> 6] & (1UL << i)) != 0 ? PointOccupancy.Nonresident : PointOccupancy.Empty;
    }
    internal ulong GapWord(int w) => unknown?[w] ?? 0;
    internal ulong Word(int w)
    {
        if (data is ulong[] words) return words[w];
        ulong mask = Holes ? ulong.MaxValue : 0;
        int first = w << 6;
        if (data is ushort[] list)
        {
            for (int i = Lower(list, first); i < list.Length && list[i] < first + 64; i++) mask ^= 1UL << list[i];
        }
        else if (Exceptions == 1 && Single >> 6 == w) mask ^= 1UL << Single;
        return mask;
    }
    private static int Lower(ushort[] list, int target)
    {

        int lo = 0, hi = list.Length;
        while (lo < hi)
        {
            int mid = (lo + hi) >> 1;

            if (list[mid] < target) lo = mid + 1; else hi = mid;
        }
        return lo;
    }
    private static RegionResult Result(int n, int volume) => new(n == 0 ? RegionOccupancy.Empty :
        n == volume ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    private static RegionResult Missing => new(RegionOccupancy.Unresolved, QueryStop.Nonresident);

    internal RegionResult Region(GridPoint origin, int size)
    {
        if (size == 16 || unknown == null && Exceptions == 0) return unknown != null ? Missing : Result(Count, 4096);
        int first = Address.Encode(origin);
        int volume = size * size * size;
        if (data is not ulong[] && unknown == null)
        {
            int n;
            if (data is ushort[] list) n = Lower(list, first + volume) - Lower(list, first);
            else n = (Single >= first && Single < first + volume) ? 1 : 0;
            return Result(Holes ? volume - n : n, volume);
        }
        ulong any = 0, all = ulong.MaxValue;
        for (int w = first >> 6; w < (first + volume) >> 6; w++)
        {
            if (GapWord(w) != 0) return Missing;
            ulong bits = Word(w);
            any |= bits;
            all &= bits;
            if (unknown == null && any != 0 && all != ulong.MaxValue) break;
        }
        return new(any == 0 ? RegionOccupancy.Empty : all == ulong.MaxValue ? RegionOccupancy.Full : RegionOccupancy.Mixed, QueryStop.Complete);
    }

    // Freezing chooses a unique encoding from the logical state. Compare only touched roots.
    internal bool Same(Block other)
    {
        if (Count != other.Count || Single != other.Single || !unknown.AsSpan().SequenceEqual(other.unknown)) return false;
        return data switch
        {
            ushort[] list => list.AsSpan().SequenceEqual(other.data as ushort[]),
            ulong[] words => words.AsSpan().SequenceEqual(other.data as ulong[]),
            _ => other.data == null
        };
    }

    internal sealed class Edit
    {
        private readonly ulong[] bits = new ulong[64];
        private ulong[]? gaps;
        private int count;

        public Edit(Block before)
        {
            count = before.Count;

            if (before.unknown != null) gaps = (ulong[])before.unknown.Clone();
            if (before.data is ulong[] plane) plane.CopyTo(bits, 0);
            else
            {
                if (before.Holes) Array.Fill(bits, ulong.MaxValue);
                if (before.data is ushort[] a)
                    foreach (int i in a) bits[i >> 6] ^= 1UL << i;
                else if (before.Exceptions == 1) bits[before.Single >> 6] ^= 1UL << before.Single;
            }
        }

        public void Set(int i, PointOccupancy state)
        {
            ulong mask = 1UL << i;
            ref ulong word = ref bits[i >> 6];
            if ((word & mask) != 0) count--;
            word &= ~mask;
            if (gaps != null) gaps[i >> 6] &= ~mask;
            if (state == PointOccupancy.Occupied) { word |= mask; count++; }
            if (state == PointOccupancy.Nonresident) (gaps ??= new ulong[64])[i >> 6] |= mask;
        }

        // Freeze transfers ownership. The pending table drops this edit on successful publication.
        public void Fill(int first, int length, PointOccupancy state)
        {
            if (state == PointOccupancy.Nonresident) gaps ??= new ulong[64];
            for (int j = first; j < first + length; j++)
            {
                count -= BitOperations.PopCount(bits[j]);
                bits[j] = state == PointOccupancy.Occupied ? ulong.MaxValue : 0;
                if (gaps != null) gaps[j] = state == PointOccupancy.Nonresident ? ulong.MaxValue : 0;
            }
            if (state == PointOccupancy.Occupied) count += 64 * length;
        }

        public Block Freeze()
        {
            if (gaps != null && Array.TrueForAll(gaps, w => w == 0)) gaps = null;
            if (count is 0 or 4096) return new(null, gaps, count, count == 4096);
            bool holes = count > 2048;
            int n = holes ? 4096 - count : count;
            // At 256 two-byte offsets the full plane costs the same.
            if (n >= 256) return new(bits, gaps, count, false);
            ushort[]? a = n == 1 ? null : new ushort[n];
            int cursor = 0;
            for (int w = 0; w < 64; w++)
                for (ulong b = holes ? ~bits[w] : bits[w]; b != 0; b &= b - 1)
                {
                    ushort index = (ushort)(64 * w + BitOperations.TrailingZeroCount(b));
                    if (a == null) return new(null, gaps, count, holes, index);
                    a[cursor++] = index;
                }
            return new(a, gaps, count, holes);
        }
    }
}
