using System.Runtime.CompilerServices;
namespace Tuned;

// Closed ordinary experiment. The internal members keep scratch arrays private.
public interface ILocal<T> where T:struct,ILocal<T>
{
    internal static abstract T Freeze(ulong[] bits,ulong[]? gaps);
    internal abstract PointOccupancy Read(int i);
    internal abstract ulong Word(int i);
    internal abstract ulong Gap(int i);
    internal abstract bool Present {get;}
    internal abstract int Bytes {get;}
    internal abstract int Coverage {get;}
}
public readonly struct Nested:ILocal<Nested>
{
    readonly Block value;
    Nested(Block b)=>value=b;
    static Nested ILocal<Nested>.Freeze(ulong[] bits,ulong[]? gaps)=>new(new Block.Edit(bits,gaps).Freeze(EncodingPolicy.C2));
    PointOccupancy ILocal<Nested>.Read(int i)=>value.Point(i);
    ulong ILocal<Nested>.Word(int i)=>value.Word(i);
    ulong ILocal<Nested>.Gap(int i)=>value.GapWord(i);
    bool ILocal<Nested>.Present=>value.Present;
    int ILocal<Nested>.Bytes=>value.Bytes;
    int ILocal<Nested>.Coverage=>value.GapBytes;
}
public readonly struct Ranked:ILocal<Ranked>
{
    readonly Tile value;
    Ranked(Tile t)=>value=t;
    static Ranked ILocal<Ranked>.Freeze(ulong[] bits,ulong[]? gaps)=>new(Tile.Pack(bits,gaps,null,Packing.Adaptive));
    PointOccupancy ILocal<Ranked>.Read(int i)=>value.Base(i);
    ulong ILocal<Ranked>.Word(int i)=>value.Word(i);
    ulong ILocal<Ranked>.Gap(int i)=>value.Unknown?[i]??0;
    bool ILocal<Ranked>.Present=>value.Present;
    int ILocal<Ranked>.Bytes=>value.Info.Payload;
    int ILocal<Ranked>.Coverage=>value.Info.Coverage;
}

public sealed class Pair<T>(bool sorted) where T:struct,ILocal<T>
{
    internal readonly record struct Row(GridPoint Key,T Local);
    public sealed class Snapshot
    {
        internal readonly Dictionary<GridPoint,T>?[]? Maps;
        internal readonly Row[]?[]? Rows;
        public long Revision {get;}
        internal Snapshot(bool sorted)
        {
            if(sorted)Rows=new Row[256][];
            else Maps=new Dictionary<GridPoint,T>[256];
        }
        internal Snapshot(Snapshot v)
        {
            Revision=checked(v.Revision+1);
            Rows=(Row[]?[]?)v.Rows?.Clone();
            Maps=(Dictionary<GridPoint,T>?[]?)v.Maps?.Clone();
        }
        internal static int Search(Row[] a,GridPoint key)
        {
            int lo=0,hi=a.Length-1;
            while(lo<=hi){
                int mid=(lo+hi)>>1,c=Addressing.Compare(a[mid].Key,key);
                if(c==0)return mid;
                if(c<0)lo=mid+1;else hi=mid-1;
            }
            return ~lo;
        }
        internal T Find(GridPoint key)
        {
            int b=Addressing.Bucket(key);
            if(Maps!=null)return Maps[b]?.GetValueOrDefault(key)??default;
            var rows=Rows![b];
            int i=rows==null?-1:Search(rows,key);
            return i<0?default:rows![i].Local;
        }
        public PointOccupancy GetCell(GridPoint p)=>Find(Addressing.Region(p)).Read(Addressing.Index(p));
        public Brick Aligned(GridPoint p)
        {
            if(((p.X|p.Y|p.Z)&3)!=0)throw new ArgumentException(nameof(p));
            var t=Find(Addressing.Region(p));
            int i=Addressing.Index(p)>>6;
            return new(t.Word(i),~t.Gap(i));
        }
        internal int Population(int i)=>Maps?[i]?.Count??Rows?[i]?.Length??0;
        internal object Account()
        {
            int descriptor=Unsafe.SizeOf<T>(),slots=0,payload=0,coverage=0;
            for(int i=0;i<256;i++){
                slots+=Maps?[i]?.EnsureCapacity(0)??Population(i);
                IEnumerable<T> values=Maps?[i] is {} m?m.Values:Rows?[i]?.Select(r=>r.Local)??[];
                foreach(var t in values){payload+=t.Bytes;coverage+=t.Coverage;}
            }
            return new{descriptor,slots,payload,coverage,directory=2048L+slots*(descriptor+(Maps!=null?36:24))};
        }
    }

    sealed class Edit(GridPoint key)
    {
        internal readonly GridPoint Key=key;
        internal readonly byte Bucket=Addressing.Bucket(key);
        internal readonly ulong[] Bits=new ulong[64];
        internal ulong[]? Gaps;
        internal T Frozen;
    }
    Snapshot current=new(sorted);
    Dictionary<GridPoint,Edit> pending=new();
    public int Capacity=>pending.EnsureCapacity(0);
    public int Copied {get;private set;}
    public Snapshot Acquire()=>Volatile.Read(ref current);
    public void Discard(){if(Capacity>64)pending=new();else pending.Clear();}
    public void Set(GridPoint p,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentException(nameof(state));
        var key=Addressing.Region(p);
        if(!pending.TryGetValue(key,out var patch)){
            patch=new(key);
            var old=current.Find(key);
            if(old.Present)for(int i=0;i<64;i++){
                patch.Bits[i]=old.Word(i);
                if(old.Coverage>0)(patch.Gaps??=new ulong[64])[i]=old.Gap(i);
            }
            pending.Add(key,patch);
        }
        int bit=Addressing.Index(p),w=bit>>6;
        ulong flag=1UL<<bit;
        patch.Bits[w]=state==Occupied?patch.Bits[w]|flag:patch.Bits[w]&~flag;
        if(state==Nonresident)(patch.Gaps??=new ulong[64])[w]|=flag;
        else if(patch.Gaps!=null)patch.Gaps[w]&=~flag;
    }
    public Snapshot Publish()
    {
        if(pending.Count==0)return current;
        var next=new Snapshot(current);
        Copied=0;
        foreach(var p in pending.Values)p.Frozen=T.Freeze(p.Bits,p.Gaps);
        if(next.Maps!=null){
            foreach(var p in pending.Values){
                int b=p.Bucket;
                if(ReferenceEquals(next.Maps[b],current.Maps![b])){
                    var old=current.Maps[b];
                    Copied+=old?.Count??0;
                    next.Maps[b]=old==null?new():new(old);
                }
                if(p.Frozen.Present)next.Maps[b]![p.Key]=p.Frozen;
                else next.Maps[b]!.Remove(p.Key);
            }
        }else{
            var edits=pending.Values.ToArray();
            if(edits.Length>1)Array.Sort(edits,static(a,b)=>a.Bucket!=b.Bucket?
                a.Bucket.CompareTo(b.Bucket):Addressing.Compare(a.Key,b.Key));
            for(int start=0;start<edits.Length;){
                int b=edits[start].Bucket;
                var old=current.Rows![b]??[];
                int end=start,length=old.Length;
                while(end<edits.Length&&edits[end].Bucket==b){
                    var p=edits[end++];
                    length+=(p.Frozen.Present?1:0)-(Snapshot.Search(old,p.Key)>=0?1:0);
                }
                var rows=new Row[length];int i=0,k=0;
                for(int j=start;j<end;j++){
                    var p=edits[j];
                    while(i<old.Length&&Addressing.Compare(old[i].Key,p.Key)<0)rows[k++]=old[i++];
                    if(i<old.Length&&old[i].Key==p.Key)i++;
                    if(p.Frozen.Present)rows[k++]=new(p.Key,p.Frozen);
                }
                old.AsSpan(i).CopyTo(rows.AsSpan(k));
                next.Rows![b]=length==0?null:rows;
                Copied+=length;start=end;
            }
        }
        Discard();
        Volatile.Write(ref current,next);
        return next;
    }
}
