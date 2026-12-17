namespace Ordinary;

public readonly record struct Census(int Regions,int Slots,int DescriptorBytes,long DirectoryBytes,
    long Payload,long Coverage,int SummarySlots,int[] Population,int[] Capacity,Dictionary<string,int> Forms);

public sealed partial class Snapshot
{
    internal readonly record struct Row(GridPoint Key,Block Value);
    internal readonly Row[]?[]? Rows;
    internal readonly Dictionary<GridPoint,Block>?[]? Maps;
    internal Dictionary<GridPoint,int>? Summary;
    internal GridBounds? Envelope;
    internal readonly Travel Mode;
    static LocalOrder Order=>LocalOrder.Nested;
    public long Revision {get;}
    public static int Partition(GridPoint key)=>RootPartitioning.Index(key,RootDirectoryMode.Hash256);
    static GridPoint Key(GridPoint p)=>new(p.X>>4,p.Y>>4,p.Z>>4);
    internal Snapshot(bool sorted,Travel mode)
    {
        Mode=mode;
        if(sorted)Rows=new Row[256][];
        else Maps=new Dictionary<GridPoint,Block>[256];
    }
    internal Snapshot(Snapshot s)
    {
        Mode=s.Mode;
        Envelope=s.Envelope;Summary=s.Summary;
        Revision=checked(s.Revision+1);
        Rows=(Row[]?[]?)s.Rows?.Clone();
        Maps=(Dictionary<GridPoint,Block>?[]?)s.Maps?.Clone();
    }
    internal static int Compare(GridPoint a,GridPoint b)=>a.X!=b.X?a.X.CompareTo(b.X):
        a.Y!=b.Y?a.Y.CompareTo(b.Y):a.Z.CompareTo(b.Z);
    internal static int Search(Row[] rows,GridPoint key)
    {
        int lo=0,hi=rows.Length-1;
        while(lo<=hi){
            int mid=(lo+hi)>>1,c=Compare(rows[mid].Key,key);
            if(c==0)return mid;
            if(c<0)lo=mid+1;else hi=mid-1;
        }
        return ~lo;
    }
    internal Block Find(GridPoint key)
    {
        int b=Partition(key);
        if(Maps!=null)return Maps[b]?.GetValueOrDefault(key)??default;
        var a=Rows![b];
        if(a==null)return default;
        int i=Search(a,key);
        return i<0?default:a[i].Value;
    }
    internal IEnumerable<Row> Entries(){
        if(Maps!=null){
            foreach(var d in Maps)if(d!=null)foreach(var pair in d)yield return new(pair.Key,pair.Value);
        }else foreach(var a in Rows!)if(a!=null)foreach(var item in a)yield return item;
    }
    public Census Measure(){
        int[] pop=new int[256],cap=new int[256];
        long bytes=0,gaps=0;
        var forms=new Dictionary<string,int>();
        foreach(var (key,b) in Entries()){
            pop[Partition(key)]++;
            bytes+=b.Bytes;gaps+=b.GapBytes;
            string f=b.Count switch{0=>"gapOnly",1 when !b.Dense=>"single",4095 when !b.Dense=>"hole",_=>b.Kind};
            forms[f]=forms.GetValueOrDefault(f)+1;
        }
        for(int i=0;i<256;i++)cap[i]=Maps?[i]?.Capacity??pop[i];
        int size=System.Runtime.CompilerServices.Unsafe.SizeOf<Block>();
        return new(pop.Sum(),cap.Sum(),size,2048L+(Maps==null?24L+size:36L+size)*cap.Sum(),bytes,gaps,
            Summary?.Capacity??0,pop,cap,forms);
    }
    public (string Form,int Payload,int Coverage) Describe(GridPoint p){
        var b=Find(Key(p));return(b.Kind,b.Bytes,b.GapBytes);
    }
    public PointOccupancy GetCell(GridPoint p)=>Find(Key(p)).Point(Address.Encode(Order,p));
    public RegionResult Classify(GridPoint p,int size=8)
    {
        Validate(p,size);
        return Find(Key(p)).Region(Order,p,size,true,null);
    }
    public OccupiedCells Copy(GridPoint p,Span<GridPoint> output,int size=8){
        Validate(p,size);
        return OrderedCopy(p,output,size);
    }
    public (int Count,bool Gap) Count(GridPoint p,int size=8)=>Scan(p,size,false);
    public PointOccupancy Presence(GridPoint p,int size=8){
        var (n,gap)=Scan(p,size,true);
        return n!=0?PointOccupancy.Occupied:gap?PointOccupancy.Nonresident:PointOccupancy.Empty;
    }
    (int,bool) Scan(GridPoint p,int size,bool any){
        Validate(p,size);
        var b=Find(Key(p));
        if(size==16)return (b.Count,b.GapBytes!=0);
        int start=Address.Encode(Order,p)>>6,n=0;
        bool gap=false;
        for(int j=start;j<start+size*size*size/64;j++){
            n+=BitOperations.PopCount(b.Word(j));
            if(n!=0&&any)break;
            gap|=b.GapWord(j)!=0;
        }
        return(n,gap);
    }
    public int Physical(GridPoint p,Span<GridPoint> dst,int size=8){
        Validate(p,size);
        int n=0,start=Address.Encode(Order,p)>>6;
        var b=Find(Key(p));
        for(int j=0;j<size*size*size/64;j++)
        for(ulong w=b.Word(start+j);w!=0;w&=w-1){
            if(n==dst.Length)return n;
            var q=Address.Decode(Order,64*j+BitOperations.TrailingZeroCount(w));
            dst[n++]=new(p.X+q.X,p.Y+q.Y,p.Z+q.Z);
        }
        return n;
    }
    public (ulong bits,ulong gaps) Mask(GridPoint p)
    {
        int ox=(int)p.X&3,oy=(int)p.Y&3,oz=(int)p.Z&3;
        if((ox|oy|oz)==0)return Aligned(Find(Key(p)),p);
        ulong bits=0,gaps=0;
        for(int z=-oz;z<4;z+=4)for(int y=-oy;y<4;y+=4)for(int x=-ox;x<4;x+=4){
            GridPoint q=new(p.X+x,p.Y+y,p.Z+z);
            var a=Aligned(Find(Key(q)),q);
            int left=Math.Max(0,x);
            ulong mask=(1UL<<(4-Math.Abs(x)))-1;
            for(int k=Math.Max(0,z);k<Math.Min(4,z+4);k++)
            for(int j=Math.Max(0,y);j<Math.Min(4,y+4);j++){
                int dst=left+4*j+16*k,src=dst-x-4*y-16*z;
                bits|=((a.bits>>src)&mask)<<dst;
                gaps|=((a.gaps>>src)&mask)<<dst;
            }
        }
        return(bits,gaps);
    }
}
