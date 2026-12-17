global using SpatialLab;
global using System.Numerics;
global using static SpatialLab.PointOccupancy;

namespace Micro;

public static class Addressing
{
    public static readonly DomainLattice Grid = new(14,4,4,4);
    public const long Limit = DomainLattice.MaxFinestCoordinateExclusive >> 10;
    public static GridPoint Region(GridPoint cell)
    {
        if ((ulong)(cell.X+Limit)>=2*Limit || (ulong)(cell.Y+Limit)>=2*Limit || (ulong)(cell.Z+Limit)>=2*Limit)
            throw new ArgumentOutOfRangeException(nameof(cell));
        return new(cell.X>>4,cell.Y>>4,cell.Z>>4);
    }
    public static int Index(GridPoint cell)
    {
        int x=(int)cell.X&15,y=(int)cell.Y&15,z=(int)cell.Z&15;
        return (x&3)|((y&3)<<2)|((z&3)<<4)|((x&4)<<4)|((y&4)<<5)|((z&4)<<6)
            |((x&8)<<6)|((y&8)<<7)|((z&8)<<8);
    }
    public static GridPoint Local(int i)
    {
        if((uint)i>=4096)throw new ArgumentOutOfRangeException(nameof(i));
        int Axis(int n)=>((i>>(2*n))&3)|((i>>(4+n))&4)|((i>>(6+n))&8);
        return new(Axis(0),Axis(1),Axis(2));
    }
    internal static byte Bucket(GridPoint k)
    {
        ulong h=unchecked((ulong)k.X*0x9e3779b97f4a7c15UL ^ (ulong)k.Y*0xc2b2ae3d27d4eb4fUL ^ (ulong)k.Z*0x165667b19e3779f9UL);
        return (byte)((h^(h>>31))>>24);
    }
    internal static int Compare(GridPoint a,GridPoint b)=>a.X!=b.X?a.X.CompareTo(b.X):
        a.Y!=b.Y?a.Y.CompareTo(b.Y):a.Z.CompareTo(b.Z);
}

public enum Packing { Adaptive, WithoutBricks }
public enum Discovery { Direct, Bounds, Coarse }
public enum Form { Absent, Uniform, Single, Cells, Ranked, Dense }
public readonly record struct Brick(ulong OccupiedBits,ulong KnownBits);
public readonly record struct Fine(int X,int Y,int Z,int Edge,PointOccupancy State)
{
    public bool Contains(int x,int y,int z)=>(uint)(x-X)<Edge&&(uint)(y-Y)<Edge&&(uint)(z-Z)<Edge;
}
public readonly record struct RegionInfo(Form Form,int BaseCount,bool Holes,int Payload,int Coverage,
    int Overrides,ulong Presence,int InlineIndex);
internal readonly record struct Entry(GridPoint Key,Tile Tile);

internal readonly record struct Tile(Array? Data,ulong[]? Unknown,Fine[]? Extra,ushort Count,ushort Single,bool Holes)
{
    internal int N=>Holes?4096-Count:Count;
    internal bool Present=>Count!=0||Unknown!=null||Extra!=null;
    internal Form Kind=>Data switch {
        ushort[]=>Form.Cells,ulong[] w=>w.Length==64?Form.Dense:Form.Ranked,
        _=>N==1?Form.Single:Present?Form.Uniform:Form.Absent};
    internal RegionInfo Info=>new(Kind,Count,Holes,Data==null?0:Buffer.ByteLength(Data),
        Unknown==null?0:512,Extra?.Length??0,Kind==Form.Ranked?((ulong[])Data!)[0]:0,N==1?Single:-1);

    internal static Tile Pack(ulong[] bits,ulong[]? gaps,Fine[]? extra,Packing policy)
    {
        if(gaps!=null && Array.TrueForAll(gaps,x=>x==0))gaps=null;
        int count=0;
        foreach(ulong w in bits)count+=BitOperations.PopCount(w);
        bool holes=count>2048;
        int n=holes?4096-count:count;
        var tile=new Tile(null,gaps,extra,(ushort)count,0,holes);
        if(n==0)return tile;
        ulong invert=holes?ulong.MaxValue:0;
        ulong present=0;
        for(int i=0;i<64;i++)
            if(bits[i]!=invert)present|=1UL<<i;
        if(n==1){
            int i=BitOperations.TrailingZeroCount(present);
            return tile with {Single=(ushort)(64*i+BitOperations.TrailingZeroCount(bits[i]^invert))};
        }
        int ranked=policy==Packing.Adaptive?1+BitOperations.PopCount(present):65;
        int cells=(n+3)/4;
        if(Math.Min(ranked,cells)>=64)return tile with {Data=bits,Holes=false};
        if(ranked<cells)
        {
            var words=new ulong[ranked];
            words[0]=present;
            int at=1;
            for(ulong p=present;p!=0;p&=p-1)
                words[at++]=bits[BitOperations.TrailingZeroCount(p)]^invert;
            return tile with {Data=words};
        }
        var ids=new ushort[n];
        int k=0;
        for(int i=0;i<64;i++)
            for(ulong w=bits[i]^invert;w!=0;w&=w-1)
                ids[k++]=(ushort)((i<<6)+BitOperations.TrailingZeroCount(w));
        return tile with {Data=ids};
    }
    internal static int Lower(ushort[] a,int key)
    {
        int lo=0,hi=a.Length;
        while(lo<hi){
            int m=(lo+hi)>>1;
            if(a[m]<key)lo=m+1;else hi=m;
        }
        return lo;
    }
    internal ulong Word(int i)
    {
        ulong value=Holes?ulong.MaxValue:0;
        if(Data is ulong[] words)
        {
            if(words.Length==64)return words[i];
            ulong flag=1UL<<i;
            return (words[0]&flag)==0?value:value^words[1+BitOperations.PopCount(words[0]&(flag-1))];
        }
        if(Data is ushort[] a){
            for(int k=Lower(a,i*64);k<a.Length&&(a[k]>>6)==i;k++)value^=1UL<<(a[k]&63);
        }else if(N==1&&Single>>6==i)value^=1UL<<(Single&63);
        return value;
    }
    internal PointOccupancy Base(int i)
    {
        if(Unknown!=null&&(Unknown[i>>6]&(1UL<<i))!=0)return Nonresident;
        if(Data is ushort[] a){
            int k=Lower(a,i);
            return (Holes^(k<a.Length&&a[k]==i))?Occupied:Empty;
        }
        if(Data==null)return (Holes^(N==1&&Single==i))?Occupied:Empty;
        return (Word(i>>6)&(1UL<<i))!=0?Occupied:Empty;
    }
}
