namespace Micro;

public readonly record struct Publication(int Touched,int Copied,int FrozenBytes,int ScratchBytes,int Reindexed);
public readonly record struct Storage(int Regions,int Partitions,int ValueBytes,int CoverageBytes,int FineRecords,
    int EntrySize,int DirectoryBytes,int IndexSlots,int ArrayPayloads);

public sealed partial class View
{
    internal readonly Entry[]?[] Table;
    public long Revision {get;}
    public Discovery Mode {get;}
    internal View(Entry[]?[] table,long revision,Discovery mode)
    {
        Table=table;
        Revision=revision;
        Mode=mode;
        PrepareIndex();
    }
    partial void PrepareIndex();
    internal int IndexSlots=0;
    internal static int Search(Entry[] a,GridPoint key)
    {
        int lo=0,hi=a.Length-1;
        while(lo<=hi){
            int m=(lo+hi)>>1;
            int c=Addressing.Compare(a[m].Key,key);
            if(c==0)return m;
            if(c<0)lo=m+1;else hi=m-1;
        }
        return ~lo;
    }
    internal Tile Find(GridPoint key)
    {
        var a=Table[Addressing.Bucket(key)];
        if(a==null)return default;
        int i=Search(a,key);
        return i<0?default:a[i].Tile;
    }
    public PointOccupancy GetCell(GridPoint cell)
    {
        var t=Find(Addressing.Region(cell));
        if(t.Extra!=null)throw new InvalidOperationException("Use fine sampling in refined regions");
        return t.Base(Addressing.Index(cell));
    }
    public RegionInfo Describe(GridPoint cell)=>Find(Addressing.Region(cell)).Info;
    public ReadOnlySpan<Fine> Details(GridPoint cell)=>Find(Addressing.Region(cell)).Extra;
    public Storage Measure()
    {
        int n=0,b=0,p=0,g=0,f=0,a=0;
        checked{
            foreach(var bucket in Table)if(bucket!=null){
                b++;
                foreach(var entry in bucket){
                    var t=entry.Tile;
                    n++;
                    p+=t.Info.Payload;
                    g+=t.Info.Coverage;
                    f+=t.Extra?.Length??0;
                    a+=(t.Data!=null?1:0)+(t.Unknown!=null?1:0)+(t.Extra!=null?1:0);
                }
            }
            int size=System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>();
            return new(n,b,p,g,f,size,256*IntPtr.Size+n*size,IndexSlots,a);
        }
    }
}

public sealed partial class Writer
{
    private sealed partial class Patch(GridPoint key,Tile original)
    {
        internal readonly GridPoint Key=key;
        internal readonly byte Bucket=Addressing.Bucket(key);
        internal Tile Basis=original;
        internal ulong[]? Bits,Gaps;
        internal int Scratch;
        internal void Fill(PointOccupancy state)
        {
            Bits=Gaps=null;
            Basis=state switch {
                Empty=>default,Occupied=>new(null,null,null,4096,0,true),
                _=>new(null,Enumerable.Repeat(ulong.MaxValue,64).ToArray(),null,0,0,false)};
        }
        internal void ClearChildren(GridPoint cell)
        {
            var keep=Array.FindAll(Basis.Extra!,d=>d.X>>10!=(cell.X&15)||d.Y>>10!=(cell.Y&15)||d.Z>>10!=(cell.Z&15));
            Basis=Basis with { Extra=keep.Length==0?null:keep };
        }
        internal void Set(int i,PointOccupancy state)
        {
            if(Bits==null)
            {
                if(Basis.Unknown==null&&state!=Nonresident&&Basis.N==0)
                {
                    if((state==Occupied)!=Basis.Holes)
                        Basis=Basis with {Single=(ushort)i,Count=(ushort)(Basis.Holes?4095:1)};
                    return;
                }
                Bits=new ulong[64];
                Scratch+=512;
                for(int j=0;j<64;j++)Bits[j]=Basis.Word(j);
                if(Basis.Unknown!=null){Gaps=(ulong[])Basis.Unknown.Clone();Scratch+=512;}
            }
            int w=i>>6;
            ulong bit=1UL<<i;
            Bits[w]=state==Occupied?Bits[w]|bit:Bits[w]&~bit;
            if(state==Nonresident&&Gaps==null){Gaps=new ulong[64];Scratch+=512;}
            if(Gaps!=null)Gaps[w]=state==Nonresident?Gaps[w]|bit:Gaps[w]&~bit;
        }
        internal Tile Freeze(Packing packing)=>Bits==null?Basis:Tile.Pack(Bits,Gaps,Basis.Extra,packing);
    }
    private View current;
    private readonly Packing packing;
    private Dictionary<GridPoint,Patch> staged=new();
    public Writer(Packing packing=Packing.Adaptive,Discovery mode=Discovery.Direct)
    {
        if(!Enum.IsDefined(packing)||!Enum.IsDefined(mode))throw new ArgumentException();
        this.packing=packing;
        current=new(new Entry[256][],0,mode);
    }
    public View Acquire()=>Volatile.Read(ref current);
    public Publication Last {get;private set;}
    public int Capacity=>staged.EnsureCapacity(0);
    public int Pending=>staged.Count;
    private Patch Change(GridPoint key)
    {
        if(!staged.TryGetValue(key,out var p))staged.Add(key,p=new(key,current.Find(key)));
        return p;
    }
    public void Set(GridPoint cell,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        var patch=Change(Addressing.Region(cell));
        if(patch.Basis.Extra!=null)patch.ClearChildren(cell);
        patch.Set(Addressing.Index(cell),state);
    }
    public void FillRegion(GridPoint cell,PointOccupancy state)
    {
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        Change(Addressing.Region(cell)).Fill(state);
    }
    public void Discard()
    {
        if(Capacity>64)staged=new();
        else staged.Clear();
    }
    public View Publish()
    {
        if(staged.Count==0){Last=default;return current;}
        var next=(Entry[]?[])current.Table.Clone();
        var changes=new Patch[staged.Count];
        staged.Values.CopyTo(changes,0);
        if(changes.Length>1)Array.Sort(changes,static(a,b)=>a.Bucket!=b.Bucket?
            a.Bucket.CompareTo(b.Bucket):Addressing.Compare(a.Key,b.Key));
        int copied=0,frozen=0,scratch=0;
        for(int start=0;start<changes.Length;)
        {
            byte bucket=changes[start].Bucket;
            var old=next[bucket]??Array.Empty<Entry>();
            int end=start,length=old.Length;
            while(end<changes.Length&&changes[end].Bucket==bucket){
                var p=changes[end++];
                p.Basis=p.Freeze(packing);
                scratch=checked(scratch+p.Scratch);
                var t=p.Basis;
                frozen=checked(frozen+t.Info.Payload+t.Info.Coverage+20*t.Info.Overrides);
                length+=(t.Present?1:0)-(SearchOld(old,p.Key)?1:0);
            }
            var entries=length==0?Array.Empty<Entry>():new Entry[length];
            int i=0,k=0;
            for(int j=start;j<end;j++){
                var p=changes[j];
                while(i<old.Length&&Addressing.Compare(old[i].Key,p.Key)<0)entries[k++]=old[i++];
                if(i<old.Length&&old[i].Key==p.Key)i++;
                if(p.Basis.Present)entries[k++]=new(p.Key,p.Basis);
            }
            old.AsSpan(i).CopyTo(entries.AsSpan(k));
            next[bucket]=length==0?null:entries;
            copied+=length;
            start=end;
        }
        var v=new View(next,checked(current.Revision+1),current.Mode);
        Last=new(changes.Length,copied,frozen,scratch,v.Mode==Discovery.Direct?0:v.Measure().Regions);
        Discard();
        Volatile.Write(ref current,v);
        return v;
    }
    private static bool SearchOld(Entry[] a,GridPoint key)=>View.Search(a,key)>=0;
}
