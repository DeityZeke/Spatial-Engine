namespace Micro;

public interface IBrickSource
{
    Brick Aligned(GridPoint p);
}

public sealed partial class View : IBrickSource
{
    internal Tile Ordinary(GridPoint cell)
    {
        var t=Find(Addressing.Region(cell));
        if(t.Extra!=null)throw new InvalidOperationException("Use logical class in refined regions");
        return t;
    }
    public Brick Aligned(GridPoint p)
    {
        if(((p.X|p.Y|p.Z)&3)!=0)throw new ArgumentException("Expected aligned brick");
        var t=Ordinary(p);
        int i=Addressing.Index(p)>>6;
        return new(t.Word(i),~(t.Unknown?[i]??0));
    }
    public Brick Mask(GridPoint p)=>((p.X|p.Y|p.Z)&3)==0?Aligned(p):Assemble(this,p);

    public static Brick Assemble<T>(T source,GridPoint p) where T:IBrickSource
    {
        ulong bits=0,known=0;
        int ox=(int)p.X&3,oy=(int)p.Y&3,oz=(int)p.Z&3;
        for(int z=-oz;z<4;z+=4)
        for(int y=-oy;y<4;y+=4)
        for(int x=-ox;x<4;x+=4)
        {
            var a=source.Aligned(new(p.X+x,p.Y+y,p.Z+z));
            int left=Math.Max(0,x);
            ulong mask=(1UL<<(4-Math.Abs(x)))-1;
            for(int k=Math.Max(0,z);k<Math.Min(4,z+4);k++)
            for(int j=Math.Max(0,y);j<Math.Min(4,y+4);j++){
                int dst=left+4*j+16*k,src=dst-x-4*y-16*z;
                bits|=((a.OccupiedBits>>src)&mask)<<dst;
                known|=((a.KnownBits>>src)&mask)<<dst;
            }
        }
        return new(bits,known);
    }
    private static void Validate(GridPoint p,int size)
    {
        if(size is not(1 or 2 or 4 or 8 or 16)||((p.X|p.Y|p.Z)&(size-1))!=0)
            throw new ArgumentException("Expected aligned binary cube");
    }
    private static (ulong bits,ulong gaps) Row(Tile t,GridPoint p,int size)
    {
        ulong bits=0,gaps=0;
        for(int x=0;x<size;x+=4){
            int i=Addressing.Index(p with {X=p.X+x});
            ulong mask=size<4?(1UL<<size)-1:15;
            bits|=((t.Word(i>>6)>>(i&63))&mask)<<x;
            gaps|=(((t.Unknown?[i>>6]??0)>>(i&63))&mask)<<x;
        }
        return(bits,gaps);
    }
    public RegionResult Classify(GridPoint p,int size=8)
    {
        Validate(p,size);
        var t=Ordinary(p);
        int n=size*size*size;
        if(size<4)return Decide(Scan(t,p,size,false),n);
        int start=Addressing.Index(p);
        if(t.Unknown!=null)
            for(int j=start>>6;j<(start+n)>>6;j++)if(t.Unknown[j]!=0)
                return new(RegionOccupancy.Unresolved,QueryStop.Nonresident);
        if(size==16||t.N==0)return Decide((t.Count,false),4096);
        if(t.Data==null){
            if(t.Single>=start&&t.Single<start+n)return new(RegionOccupancy.Mixed,QueryStop.Complete);
            return Decide((t.Holes?n:0,false),n);
        }
        if(t.Data is ushort[] a){
            int k=Tile.Lower(a,start);
            int c=a.Length<n?(k<a.Length&&a[k]<start+n?1:0):Tile.Lower(a,start+n)-k;
            return Decide((t.Holes?n-c:c,false),n);
        }
        ulong any=0,all=ulong.MaxValue;
        for(int i=start>>6;i<(start+n)>>6;i++){
            ulong w=t.Word(i);
            any|=w;all&=w;
            if(any!=0&&all!=ulong.MaxValue)return new(RegionOccupancy.Mixed,QueryStop.Complete);
        }
        return Decide((any==0?0:n,false),n);
    }
    private static RegionResult Decide((int Count,bool Gap) a,int n)=>a.Gap?
        new(RegionOccupancy.Unresolved,QueryStop.Nonresident):new(a.Count==0?RegionOccupancy.Empty:
        a.Count==n?RegionOccupancy.Full:RegionOccupancy.Mixed,QueryStop.Complete);

    public (int Count,bool Gap) Count(GridPoint p,int size)
    {
        Validate(p,size);
        return Scan(Ordinary(p),p,size,false);
    }
    public PointOccupancy Presence(GridPoint p,int size)
    {
        Validate(p,size);
        var (count,gap)=Scan(Ordinary(p),p,size,true);
        return count>0?Occupied:gap?Nonresident:Empty;
    }
    private static (int Count,bool Gap) Scan(Tile t,GridPoint p,int size,bool first)
    {
        if(size==16)return(t.Count,t.Unknown!=null);
        int count=0;bool gap=false;
        if(size>=4){
            int start=Addressing.Index(p)>>6;
            for(int i=start;i<start+size*size*size/64;i++){
                count+=BitOperations.PopCount(t.Word(i));
                gap|=(t.Unknown?[i]??0)!=0;
                if(first&&count!=0)break;
            }
        }else for(int z=0;z<size;z++)for(int y=0;y<size;y++){
            var row=Row(t,new(p.X,p.Y+y,p.Z+z),size);
            count+=BitOperations.PopCount(row.bits);
            gap|=row.gaps!=0;
        }
        return(count,gap);
    }
    public OccupiedCells Copy(GridPoint p,Span<GridPoint> output,int size=8)
    {
        Validate(p,size);
        var t=Ordinary(p);
        int n=0;bool gap=false;
        if(t.Count==0&&t.Unknown==null)return default;
        for(int z=0;z<size;z++)for(int y=0;y<size;y++){
            var row=Row(t,new(p.X,p.Y+y,p.Z+z),size);
            gap|=row.gaps!=0;
            for(ulong bits=row.bits;bits!=0;bits&=bits-1){
                if(n==output.Length)return new(n,OccupancyRegionStop.OutputCapacity,gap);
                output[n++]=new(p.X+BitOperations.TrailingZeroCount(bits),p.Y+y,p.Z+z);
            }
        }
        return new(n,OccupancyRegionStop.Complete,gap);
    }
}
