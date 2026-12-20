#if OWN_CORE
namespace OriginalLocal;
#elif OWN_NEXT
namespace NextLocal;
#else
namespace Boundary;
#endif

// Scale and frame are resolved once per operation. No default scale is valid.
public readonly record struct P3(long X, long Y, long Z);
public readonly record struct Interval(long Min, long End)
{
    public bool Valid => Min < End;
    public bool Contains(long p) => p >= Min && p < End;
    public bool Overlaps(Interval b) => Valid && b.Valid && Min < b.End && b.Min < End;
    public long Width => Valid ? checked(End-Min) : throw new ArgumentException("Invalid support");
}

public enum Policy { Exact, Down, Up, NearestEven }

public readonly struct Scale
{
    readonly long mul, div, offset;
    public Scale(long source, long target, long targetOffset=0)
    {
        if(source<=0 || target<=0) throw new ArgumentOutOfRangeException();
        long a=source,b=target;
        while(b!=0) (a,b)=(b,a%b);
        mul=target/a;
        div=source/a;
        offset=targetOffset;
    }

    public bool Try(long p, Policy policy, out long result)
    {
        result=0;
        if(div==0 || (uint)policy>3) return false;
        Int128 num=(Int128)p*mul;
        var (q,r)=Int128.DivRem(num,div);
        q+=offset;
        if(r!=0)
        {
            if(policy==Policy.Exact) return false;
            Int128 twice=2*Int128.Abs(r);
            if(policy==Policy.Down && r<0 || policy==Policy.Up && r>0 ||
                policy==Policy.NearestEven && (twice>div || twice==div && (q&1)!=0))
                q+=Int128.Sign(r);
        }
        if(q<long.MinValue || q>long.MaxValue) return false;
        result=(long)q;
        return true;
    }

    public long Exact(long x) => Try(x,Policy.Exact,out long y) ? y : throw new ArithmeticException();
    public bool Region(Interval input,bool enclose,out Interval output)
    {
        output=default;
        if(!input.Valid || !Try(input.Min,enclose?Policy.Down:Policy.Exact,out long lo) ||
            !Try(input.End,enclose?Policy.Up:Policy.Exact,out long hi)) return false;
        output=new(lo,hi);
        return true;
    }
}

public static class Ops
{
    // This method and the caller are compiled from identical files across placements.
    public static long RootKey(P3 p) => (p.X>>4)*31+(p.Y>>4)*7+(p.Z>>4);
    public static long CheckedEnd(long min,long size) =>
        size>0 ? checked(min+size) : throw new ArgumentOutOfRangeException(nameof(size));
    public static long Millimetres(long mm) => checked(mm*256);
    public static long Metres(long mm) => mm%1000==0 ? mm/1000 : throw new ArithmeticException();
}

public readonly record struct Word
{
    public readonly ulong Bits, Gaps;
    public Word(ulong bits,ulong gaps)
    {
        if((bits&gaps)!=0) throw new ArgumentException("Occupied outside coverage");
        Bits=bits; Gaps=gaps;
    }
    public static Word Known(ulong bits,ulong known) => new(bits,~known);
    public ulong Empty => ~(Bits|Gaps);
    public Word Linear() => new(Order.Linear(Bits),Order.Linear(Gaps));
    public Word Morton() => new(Order.Morton(Bits),Order.Morton(Gaps));
}

public static class Order
{
    public static int Index(int i) => (i&1)|((i&4)>>1)|((i&16)>>2)|((i&2)<<2)|((i&8)<<1)|(i&32);
    public static ulong Reference(ulong morton)
    {
        ulong result=0;
        for(int i=0;i<64;i++) result|=((morton>>Index(i))&1)<<i;
        return result;
    }
    static readonly ulong[] table=Build();
    static ulong[] Build()
    {
        var entries=new ulong[2048];
        for(int i=0;i<entries.Length;i++) entries[i]=Reference((ulong)(i&255)<<(8*(i>>8)));
        return entries;
    }
    public static ulong Lookup(ulong m)
    {
        ulong r=0;
        for(int i=0;i<2048;i+=256,m>>=8) r|=table[i+(int)(m&255)];
        return r;
    }
    // Exchange adjacent bit planes in the six-bit index.
    static ulong Swap(ulong w,int shift,ulong mask)
    {
        ulong diff=(w^(w>>shift))&mask;
        return w^diff^(diff<<shift);
    }
    static ulong A(ulong w) => Swap(w,4,0x00f000f000f000f0UL);
    static ulong B(ulong w) => Swap(w,2,0x0c0c0c0c0c0c0c0cUL);
    static ulong C(ulong w) => Swap(w,8,0x0000ff000000ff00UL);
    public static ulong Linear(ulong w) => C(B(A(w)));
    public static ulong Morton(ulong w) => A(B(C(w)));
}
