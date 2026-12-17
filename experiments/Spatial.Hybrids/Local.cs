namespace Tuned;

public sealed partial class View
{
    // Extra is checked even on dense roots. No mutable reference leaves this class.
    public PointOccupancy ReadDense(GridPoint p)
    {
        var k=Addressing.Region(p);
        var bucket=Table[Addressing.Bucket(k)];
        if(bucket==null)return Empty;
        int slot=Search(bucket,k);
        if(slot<0)return Empty;
        ref readonly var entry=ref bucket[slot];
        var t=entry.Tile;
        if(t.Extra!=null)throw new InvalidOperationException("Use fine sampling");
        int i=Addressing.Index(p);
        if(t.Data is ulong[] {Length:64} bits&&t.Unknown==null)
            return (bits[i>>6]&(1UL<<i))!=0?Occupied:Empty;
        return t.Base(i);
    }

    internal View(Entry[]?[] next,View previous)
    {
        Table=next;
        Revision=checked(previous.Revision+1);
        Mode=previous.Mode;
        Envelope=previous.Envelope;
        summary=previous.summary;
        IndexSlots=previous.IndexSlots;
    }
    internal bool Shared(View prior)=>ReferenceEquals(summary,prior.summary)&&Envelope==prior.Envelope;

    // X-fast 8-cube. Materialize one octant just once or explicitly opt out of order.
    public OccupiedCells Octant(GridPoint p,Span<GridPoint> dst,bool physical=false)
    {
        Validate(p,8);
        var t=Ordinary(p);
        int start=Addressing.Index(p)>>6,count=0;
        Span<ulong> words=stackalloc ulong[8];
        bool gap=false;
        for(int i=0;i<8;i++){
            ulong w=words[i]=t.Word(start+i);
            if(!physical)continue;
            gap|=(t.Unknown?[start+i]??0)!=0;
            for(;w!=0;w&=w-1){
                if(count==dst.Length)return new(count,OccupancyRegionStop.OutputCapacity,gap);
                var q=Addressing.Local(i*64+BitOperations.TrailingZeroCount(w));
                dst[count++]=new(p.X+q.X,p.Y+q.Y,p.Z+q.Z);
            }
        }
        if(!physical)for(int z=0;z<8;z++)for(int y=0;y<8;y++){
            int i=(z&4)+((y&4)>>1),shift=(z&3)*16+(y&3)*4;
            ulong row=((words[i]>>shift)&15)|(((words[i+1]>>shift)&15)<<4);
            if(t.Unknown!=null)gap|=(((t.Unknown[start+i]|t.Unknown[start+i+1])>>shift)&15)!=0;
            for(;row!=0;row&=row-1){
                if(count==dst.Length)return new(count,OccupancyRegionStop.OutputCapacity,gap);
                dst[count++]=new(p.X+BitOperations.TrailingZeroCount(row),p.Y+y,p.Z+z);
            }
        }
        return new(count,OccupancyRegionStop.Complete,gap);
    }
}

public readonly record struct Work(int Assignments,int Words,int Examined,int Removed);

public sealed partial class Writer
{
    public Work Direct(CellAddress address,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        if(address.Depth is 0 or >=4){
            Replace(address,state);
            return new(1,address.Depth==4?1:0,0,0);
        }
        var p=Addressing.Grid.GetFinestBounds(address).Min;
        var cell=new GridPoint(p.X>>10,p.Y>>10,p.Z>>10);
        var patch=Change(Addressing.Region(cell));
        int n=1<<(14-address.Depth),examined=0,removed=0;
        if(patch.Basis.Extra is {} extra){
            var bounds=new Fine((int)p.X&16383,(int)p.Y&16383,(int)p.Z&16383,n,state);
            var keep=Array.FindAll(extra,f=>!bounds.Contains(f.X,f.Y,f.Z));
            examined=extra.Length;removed=examined-keep.Length;
            patch.Basis=patch.Basis with {Extra=keep.Length==0?null:keep};
        }
        if(patch.Bits==null){
            patch.Bits=new ulong[64];patch.Scratch+=512;
            if(patch.Basis.Count!=0)for(int j=0;j<64;j++)patch.Bits[j]=patch.Basis.Word(j);
            if(patch.Basis.Unknown!=null){patch.Gaps=(ulong[])patch.Basis.Unknown.Clone();patch.Scratch+=512;}
        }
        if(state==Nonresident&&patch.Gaps==null){patch.Gaps=new ulong[64];patch.Scratch+=512;}
        int start=Addressing.Index(cell),words=n==8192?8:1;
        ulong mask=n==2048?0x00330033UL<<start:ulong.MaxValue;
        for(int i=0;i<words;i++){
            int w=(start>>6)+i;
            patch.Bits[w]=state==Occupied?patch.Bits[w]|mask:patch.Bits[w]&~mask;
            if(patch.Gaps!=null)patch.Gaps[w]=state==Nonresident?patch.Gaps[w]|mask:patch.Gaps[w]&~mask;
        }
        return new(1,words,examined,removed);
    }

    // Membership belongs to keys, including coverage-only and refined roots.
    public View PublishLocal()
    {
        if(current.Mode==Discovery.Direct||staged.Count==0)return PublishOne();
        foreach(var p in staged.Values){
            if(current.Find(p.Key).Present!=p.Freeze(packing).Present)return PublishOne();
        }
        var table=(Entry[]?[])current.Table.Clone();
        int copied=0,scratch=0,frozen=0;
        foreach(var p in staged.Values){
            var t=p.Freeze(packing);
            scratch=checked(scratch+p.Scratch);
            if(!t.Present)continue;
            var bucket=table[p.Bucket]!;
            if(ReferenceEquals(bucket,current.Table[p.Bucket])){
                table[p.Bucket]=bucket=(Entry[])bucket.Clone();
                copied+=bucket.Length;
            }
            bucket[View.Search(bucket,p.Key)]=new(p.Key,t);
            frozen=checked(frozen+t.Info.Payload+t.Info.Coverage+20*t.Info.Overrides);
        }
        var result=new View(table,current);
        Last=new(staged.Count,copied,frozen,scratch,0);
        Discard();
        Volatile.Write(ref current,result);
        return result;
    }
}
