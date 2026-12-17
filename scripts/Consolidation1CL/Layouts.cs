using System;
using System.Numerics;
using System.Runtime.CompilerServices;
using SpatialLab;

namespace ChunkLab;

internal enum LocalOrder { Linear, LinearMeta, Octants, Nested, Morton }

internal static class Address
{
    private static readonly ushort[] Table=Build();
    private static ushort[] Build()
    {
        var a=new ushort[16];
        for(int i=0;i<16;i++)a[i]=(ushort)Spread(i);
        return a;
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static int Spread(int x)=>(x&1)|((x&2)<<2)|((x&4)<<4)|((x&8)<<6);
    internal static int Lookup(GridPoint p)=>Table[p.X&15]|Table[p.Y&15]<<1|Table[p.Z&15]<<2;
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int Encode(LocalOrder order,GridPoint p)
    {
        if(order<=LocalOrder.LinearMeta)return Block.Index(p);
        int x=(int)(p.X&15),y=(int)(p.Y&15),z=(int)(p.Z&15);
        int oct=((x&8)<<6)|((y&8)<<7)|((z&8)<<8);
        if(order==LocalOrder.Octants)return oct|(x&7)|((y&7)<<3)|((z&7)<<6);
        if(order==LocalOrder.Nested)return oct|((x&4)<<4)|((y&4)<<5)|((z&4)<<6)|(x&3)|((y&3)<<2)|((z&3)<<4);
        return Spread(x)|(Spread(y)<<1)|(Spread(z)<<2);
    }
    internal static GridPoint Decode(LocalOrder order,int i)
    {
        int Axis(int a)=>order switch{
            LocalOrder.Octants=>((i>>(3*a))&7)|((i>>(6+a))&8),
            LocalOrder.Nested=>((i>>(2*a))&3)|((i>>(4+a))&4)|((i>>(6+a))&8),
            LocalOrder.Morton=>((i>>a)&1)|((i>>(a+2))&2)|((i>>(a+4))&4)|((i>>(a+6))&8),
            _=>(i>>(4*a))&15};
        return new(Axis(0),Axis(1),Axis(2));
    }
    internal static ulong ToXyz(ulong w)
    {
        if(w is 0 or ulong.MaxValue)return w;
        ulong result=0;
        for(;w!=0;w&=w-1)
        {
            int i=BitOperations.TrailingZeroCount(w);
            int j=(i&1)|((i&8)>>2)|((i&2)<<1)|((i&16)>>1)|((i&4)<<2)|(i&32);
            result|=1UL<<j;
        }
        return result;
    }
}

internal sealed partial class ChunkWriter
{
    internal ChunkWriter(LocalOrder order,Travel mode=Travel.Direct):this(EncodingPolicy.C2,mode)
    {
        current=new(mode){Order=order};
    }
    internal void TrimIdleForMeasurement()
    {
        if(pending.Count!=0)throw new InvalidOperationException();
        pending.TrimExcess();
    }
}

internal sealed class QueryWork
{
    public int Words,Rows,Searches,Indices,Coverage;
    public ulong Touched;
    internal void Touch(int w,bool coverage=false)
    {
        Touched|=1UL<<w;
        if(coverage)Coverage++;else Words++;
    }
}

internal readonly partial struct Block
{
    internal ReadOnlySpan<ushort> List=>data as ushort[];
    internal ulong GapWord(int w)=>unknown?[w]??0;
    internal ulong Word(int w)
    {
        if(data is ulong[] words)return words[w];
        ulong mask=Holes?ulong.MaxValue:0;
        int first=w<<6;
        if(data is ushort[] list)
        {
            for(int i=Lower(list,first,null);i<list.Length&&list[i]<first+64;i++)mask^=1UL<<list[i];
        }
        else if(Exceptions==1&&Single>>6==w)mask^=1UL<<Single;
        return mask;
    }
    private static int Lower(ushort[] list,int target,QueryWork? work)
    {
        if(work!=null)work.Searches++;
        int lo=0,hi=list.Length;
        while(lo<hi)
        {
            int mid=(lo+hi)>>1;
            if(work!=null)work.Indices++;
            if(list[mid]<target)lo=mid+1;else hi=mid;
        }
        return lo;
    }
    private static RegionResult Result(int n,int volume)=>new(n==0?RegionOccupancy.Empty:
        n==volume?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
    private static RegionResult Missing=>new(RegionOccupancy.Unresolved,QueryStop.Nonresident);

    internal RegionResult Region(LocalOrder order,GridPoint p,int size,bool shortcuts,QueryWork? work)
    {
        if(!Present)return default;
        int volume=size*size*size;
        if(shortcuts)
        {
            if(size==16)return unknown!=null?Missing:Result(Count,4096);
            if(unknown==null&&Exceptions==0)return Result(Count,4096);
            if(unknown==null&&Exceptions==1)
            {
                var q=Address.Decode(order,Single);
                int mask=16-size;
                bool inside=(((p.X^q.X)|(p.Y^q.Y)|(p.Z^q.Z))&mask)==0;
                return inside?new(RegionOccupancy.Mixed,QueryStop.Complete):Result(Holes?volume:0,volume);
            }
        }
        int start=Address.Encode(order,p);
        if(order<=LocalOrder.LinearMeta || order==LocalOrder.Octants&&size<8)
        {
            ulong any=0,all=(1UL<<size)-1;
            int stride=order==LocalOrder.Octants?8:16;
            for(int z=0;z<size;z++)
            for(int y=0;y<size;y++)
            {
                int offset=start+stride*(y+stride*z);
                var row=Row(offset,size);
                if(work!=null)
                {
                    work.Rows++;
                    if(Dense)work.Touch(offset>>6);
                    if(unknown!=null)work.Touch(offset>>6,true);
                    if(data is ushort[] a)
                    {
                        // Replay binary search probes only in instrumented runs.
                        int lo=0,hi=a.Length-1;work.Searches++;
                        while(lo<=hi){
                            int mid=(lo+hi)>>1;work.Indices++;
                            if(a[mid]==offset){lo=mid;break;}
                            if(a[mid]<offset)lo=mid+1;else hi=mid-1;
                        }
                        while(lo<a.Length){work.Indices++;if(a[lo++]>=offset+size)break;}
                    }
                }
                if(row.gaps!=0)return Missing;
                any|=row.bits;all&=row.bits;
            }
            return new(any==0?RegionOccupancy.Empty:all==(1UL<<size)-1?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
        }
        int first=start>>6,end=(start+volume)>>6;
        if(unknown!=null)
            for(int w=first;w<end;w++)
            {
                work?.Touch(w,true);
                if(unknown[w]!=0)return Missing;
            }
        if(data is ulong[] plane)
        {
            ulong any=0,all=ulong.MaxValue;
            for(int w=first;w<end;w++)
            {
                work?.Touch(w);
                any|=plane[w];all&=plane[w];
                if(shortcuts&&any!=0&&all!=ulong.MaxValue)return new(RegionOccupancy.Mixed,QueryStop.Complete);
            }
            return new(any==0?RegionOccupancy.Empty:all==ulong.MaxValue?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);
        }
        int n=0;
        if(data is ushort[] indices)
        {
            int k=Lower(indices,start,work);
            if(shortcuts&&indices.Length<volume)
            {
                if(k<indices.Length&&work!=null)work.Indices++;
                if(k<indices.Length&&indices[k]<start+volume)n=1;
            }
            else n=Lower(indices,start+volume,work)-k;
        }
        else if(Exceptions==1&&Single>=start&&Single<start+volume)n=1;
        return Result(Holes?volume-n:n,volume);
    }
}

internal sealed partial class ChunkView
{
    internal LocalOrder Order {get;init;}
    internal RegionResult Inspect(GridPoint p,int size,bool shortcuts=true,QueryWork? work=null)
    {
        Validate(p,size);
        return Find(Key(p)).Region(Order,p,size,shortcuts&&Order!=LocalOrder.Linear,work);
    }
    private (ulong bits,ulong gaps) Extract(GridPoint p)
    {
        if(((p.X|p.Y|p.Z)&3)==0)return Aligned(Find(Key(p)),p);
        ulong bits=0,gaps=0;
        for(int i=0;i<64;i++)
        {
            var state=GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(state==PointOccupancy.Occupied)bits|=1UL<<i;
            if(state==PointOccupancy.Nonresident)gaps|=1UL<<i;
        }
        return(bits,gaps);
    }
    private (ulong bits,ulong gaps) Aligned(Block b,GridPoint p)
    {
        int i=Address.Encode(Order,p);
        if(Order==LocalOrder.Octants)
        {
            ulong bits=0,gaps=0;
            for(int j=0;j<16;j++)
            {
                var row=b.Row(i+8*(j%4)+64*(j/4),4);
                bits|=row.bits<<(4*j);gaps|=row.gaps<<(4*j);
            }
            return(bits,gaps);
        }
        ulong w=b.Word(i>>6),g=b.GapWord(i>>6);
        return Order==LocalOrder.Morton?(Address.ToXyz(w),Address.ToXyz(g)):(w,g);
    }
    private OccupiedCells OrderedCopy(GridPoint p,Span<GridPoint> output,int size)
    {
        var b=Find(Key(p));
        if(!b.Present)return default;
        int n=0;
        bool gap=false;
        Span<(ulong bits,ulong gaps)> tiles=stackalloc (ulong,ulong)[64];
        int side=size/4;
        for(int i=0;i<side*side*side;i++)
            tiles[i]=Aligned(b,new(p.X+4*(i%side),p.Y+4*(i/side%side),p.Z+4*(i/(side*side))));
        for(int z=0;z<size;z++)
        for(int y=0;y<size;y++)
        {
            ulong row=0;
            int shift=4*(y&3)+16*(z&3);
            for(int x=0;x<side;x++)
            {
                var t=tiles[x+side*(y/4+side*(z/4))];
                row|=((t.bits>>shift)&15)<<(4*x);
                gap|=((t.gaps>>shift)&15)!=0;
            }
            for(;row!=0;row&=row-1)
            {
                if(n==output.Length)return new(n,OccupancyRegionStop.OutputCapacity,gap);
                output[n++]=new(p.X+BitOperations.TrailingZeroCount(row),p.Y+y,p.Z+z);
            }
        }
        return new(n,OccupancyRegionStop.Complete,gap);
    }
}
