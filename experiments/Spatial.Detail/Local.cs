global using SpatialLab;
global using static SpatialLab.PointOccupancy;
global using System.Numerics;
global using System.Collections.Immutable;
global using static Detail.Space;
namespace Detail;

public enum Policy { Flat, Grouped, Words, Adaptive, Sticky, Dense }
public static class Space
{
    public static readonly DomainLattice Grid=new(14,4,4,4);
    public static GridPoint Shift(GridPoint p,int n)=>new(p.X>>n,p.Y>>n,p.Z>>n);
    public static GridPoint Scale(GridPoint p,int n)=>new(p.X<<n,p.Y<<n,p.Z<<n);
    public static GridPoint Add(GridPoint p,long x,long y,long z)=>new(p.X+x,p.Y+y,p.Z+z);
    public static GridPoint Cell(GridPoint p)=>Shift(p,10);
    internal static int Id(GridPoint c)=>(int)((c.X&15)|((c.Y&15)<<4)|((c.Z&15)<<8));
    internal static GridPoint Origin(GridPoint root,int i)=>Add(Scale(root,4),i&15,i>>4&15,i>>8);
    public static int Edge(int d)=>d is >=0 and <=14?1<<(14-d):throw new ArgumentOutOfRangeException(nameof(d));
    public static GridPoint Align(GridPoint p,int d){int n=-Edge(d);return new(p.X&n,p.Y&n,p.Z&n);}
    internal static uint Key(GridPoint p,int d){
        uint key=1;
        for(int i=9;i>=14-d;i--)key=key*8+(uint)(((p.X>>i)&1)|((p.Y>>i&1)<<1)|((p.Z>>i&1)<<2));
        return key;
    }
    internal static int Depth(uint k)=>4+BitOperations.Log2(k)/3;
    internal static GridPoint At(GridPoint c,uint key){
        var p=Scale(c,10);
        for(int e=Edge(Depth(key));key>1;e*=2,key>>=3)p=Add(p,e*(key&1),e*(key>>1&1),e*(key>>2&1));
        return p;
    }
    internal static long Size(uint k)=>1L<<(30-3*(Depth(k)-4));
    internal static bool Within(uint a,uint parent)=>a>=parent&&a>>(3*(Depth(a)-Depth(parent)))==parent;
    internal static int Slot(uint k)=> (int)((k>>3&1)|(k&1)<<1|(k>>2&4)|(k&2)<<2|(k>>1&16)|(k&4)<<3);
    internal static uint Suffix(int i)=>(uint)(((i&1)<<3)|((i&2)>>1)|((i&4)<<2)|((i&8)>>2)|((i&16)<<1)|((i&32)>>3));
}

public readonly record struct Volume(long Solid,long Unknown,long Total)
{
    public bool Any=>Solid>0;
    public RegionOccupancy Kind=>Unknown>0?RegionOccupancy.Unresolved:
        Solid==0?RegionOccupancy.Empty:Solid==Total?RegionOccupancy.Full:RegionOccupancy.Mixed;
    public static Volume Of(PointOccupancy s,long n)=>new(s==Occupied?n:0,s==Nonresident?n:0,n);
    public static Volume operator +(Volume a,Volume b)=>new(a.Solid+b.Solid,a.Unknown+b.Unknown,a.Total+b.Total);
    public static Volume operator -(Volume a,Volume b)=>new(a.Solid-b.Solid,a.Unknown-b.Unknown,a.Total-b.Total);
}
public readonly record struct Entry(GridPoint Tick,int Depth,PointOccupancy Value);
internal readonly record struct Literal(int X,int Y,int Z,int Depth,PointOccupancy Value){
    internal GridPoint Local=>new(X,Y,Z);
    internal int Index=>Id(Cell(Local));
}
internal struct Page
{
    internal uint Prefix;
    internal ulong Present,Solid,Gap;
    internal void Set(int i,PointOccupancy s){
        ulong b=1UL<<i;Present|=b;
        if(s==Occupied)Solid|=b;
        if(s==Nonresident)Gap|=b;
    }
    internal readonly PointOccupancy Get(int i)=>(Gap>>i&1)!=0?Nonresident:(Solid>>i&1)!=0?Occupied:Empty;
}
internal sealed record Bytes(uint Prefix,byte[] States);

// The sentinel at the head of an octant path encodes length without a node chain.
// A page groups the last two octants. Depth 5 uses a virtual zero prefix.
internal sealed class Group
{
    internal readonly object Data;
    internal readonly int Max,Count;
    internal readonly Volume Delta;
    internal long Payload=>Data switch{ulong[] a=>a.Length*8L,Page[] a=>a.Length*32L,Bytes[] a=>a.Length*68L,_=>0};
    internal string Form=>Data is ulong[]?"list":Data is Page[]?"word":"bytes";
    internal Group(Dictionary<uint,PointOccupancy> map,PointOccupancy basis,Policy policy,bool wasPage){
        Count=map.Count;
        int depth=4;
        Volume delta=default;
        foreach(var (key,value) in map){
            depth=Math.Max(depth,Depth(key));
            var inherited=Parent(map,key>>3,basis);
            delta+=Volume.Of(value,Size(key))-Volume.Of(inherited,Size(key));
        }
        Delta=delta;Max=depth;
        if(policy is Policy.Grouped or Policy.Flat||policy is Policy.Adaptive or Policy.Sticky&&Count<=
            (wasPage&&policy==Policy.Sticky?2:4)*map.Keys.Select(k=>k>>6).Distinct().Count()){
            var list=new ulong[Count];int j=0;
            foreach(var (k,v) in map)list[j++]=((ulong)k<<2)|(uint)v;
            Array.Sort(list);Data=list;return;
        }
        var pages=new SortedDictionary<uint,Page>();
        foreach(var (k,v) in map){
            uint prefix=k>>6;
            var page=pages.GetValueOrDefault(prefix);
            page.Prefix=prefix;page.Set(Slot(k),v);pages[prefix]=page;
        }
        if(policy!=Policy.Dense){Data=pages.Values.ToArray();return;}
        Data=pages.Values.Select(page=>{
            var states=new byte[64];
            for(int i=0;i<64;i++)if((page.Present>>i&1)!=0)states[i]=(byte)(1+(int)page.Get(i));
            return new Bytes(page.Prefix,states);
        }).ToArray();
    }
    internal static PointOccupancy Parent(Dictionary<uint,PointOccupancy> m,uint k,PointOccupancy basis){
        for(;k>1;k>>=3)if(m.TryGetValue(k,out var s))return s;
        return basis;
    }
    internal PointOccupancy Resolve(uint k,PointOccupancy basis,Work? work=null){
        for(;k>1;k>>=3){
            if(Data is ulong[] list){
                int lo=0,hi=list.Length;
                while(lo<hi){
                    int j=(lo+hi)/2;
                    if(work!=null)work.Records++;
                    uint key=(uint)(list[j]>>2);
                    if(key==k)return (PointOccupancy)(list[j]&3);
                    if(key<k)lo=j+1;else hi=j;
                }
            }else if(Data is Page[] pages){
                int lo=0,hi=pages.Length;
                while(lo<hi){
                    int j=(lo+hi)/2;
                    if(work!=null)work.Words++;
                    ref readonly var page=ref pages[j];
                    if(page.Prefix==k>>6){
                        int i=Slot(k);if((page.Present>>i&1)!=0)return page.Get(i);
                        break;
                    }
                    if(page.Prefix<k>>6)lo=j+1;else hi=j;
                }
            }else foreach(var b in (Bytes[])Data){
                if(work!=null)work.Records++;
                if(b.Prefix!=k>>6)continue;
                byte v=b.States[Slot(k)];if(v!=0)return (PointOccupancy)(v-1);break;
            }
        }
        return basis;
    }
    internal IEnumerable<(uint key,PointOccupancy value)> All(){
        if(Data is ulong[] list){foreach(ulong x in list)yield return ((uint)(x>>2),(PointOccupancy)(x&3));}
        else if(Data is Page[] pages){
            foreach(var page in pages)
            for(ulong bits=page.Present;bits!=0;bits&=bits-1){
                int i=BitOperations.TrailingZeroCount(bits);
                yield return ((page.Prefix<<6)|Suffix(i),page.Get(i));
            }
        }else foreach(var b in (Bytes[])Data)for(int i=0;i<64;i++)
            if(b.States[i]!=0)yield return ((b.Prefix<<6)|Suffix(i),(PointOccupancy)(b.States[i]-1));
    }
    internal Volume Measure(uint k,PointOccupancy basis,Work? work){
        if(k==1)return Volume.Of(basis,1L<<30)+Delta;
        Volume result=Volume.Of(Resolve(k,basis,work),Size(k));
        if(Depth(k)>=Max)return result;
        foreach(var (child,value) in All()){
            if(work!=null)work.Records++;
            if(child==k||!Within(child,k))continue;
            result+=Volume.Of(value,Size(child))-Volume.Of(Resolve(child>>3,basis,work),Size(child));
        }
        return result;
    }
}
