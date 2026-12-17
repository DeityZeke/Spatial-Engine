using Row=Ordinary.Snapshot.Row;
namespace Ordinary;

public readonly record struct Cost(int Roots,int Copied,long OldPayload,long NewPayload,int Rescanned);

public sealed class Writer
{
    readonly Dictionary<GridPoint,Block.Edit> pending=new();
    readonly EncodingPolicy encoding;
    readonly bool bounded;
    Snapshot current;
    public Cost Last {get;private set;}
    public int Capacity=>pending.Capacity;
    public int Pending=>pending.Count;
    public Writer(bool sorted,bool dense=false,Travel mode=Travel.Direct,bool bounded=true)
    {
        if(!Enum.IsDefined(mode))throw new ArgumentOutOfRangeException(nameof(mode));
        encoding=dense?EncodingPolicy.C0:EncodingPolicy.C2;
        this.bounded=bounded;
        current=new(sorted,mode);
    }
    public Snapshot Acquire()=>Volatile.Read(ref current);
    public void Set(GridPoint p,PointOccupancy value)
    {
        const long limit=DomainLattice.MaxFinestCoordinateExclusive;
        if(p.X < -limit||p.X>=limit||p.Y < -limit||p.Y>=limit||p.Z < -limit||p.Z>=limit)
            throw new ArgumentOutOfRangeException(nameof(p));
        if((uint)value>2)throw new ArgumentOutOfRangeException(nameof(value));
        var k=new GridPoint(p.X>>4,p.Y>>4,p.Z>>4);
        if(!pending.TryGetValue(k,out var patch))pending.Add(k,patch=new(current.Find(k)));
        patch.Set(Address.Encode(LocalOrder.Nested,p),value);
    }
    public void Discard(){
        pending.Clear();
        if(bounded&&Capacity>64)pending.TrimExcess();
    }
    static void Expand(Snapshot v,GridPoint k)
    {
        var lo=new GridPoint(k.X*16,k.Y*16,k.Z*16);
        var hi=new GridPoint(lo.X+16,lo.Y+16,lo.Z+16);
        v.Envelope=v.Envelope is GridBounds b ?
            new(new(Math.Min(lo.X,b.Min.X),Math.Min(lo.Y,b.Min.Y),Math.Min(lo.Z,b.Min.Z)),
                new(Math.Max(hi.X,b.Max.X),Math.Max(hi.Y,b.Max.Y),Math.Max(hi.Z,b.Max.Z))) : new(lo,hi);
    }
    readonly record struct Change(int Bucket,Row Record,bool WasPresent);
    public Snapshot Publish()
    {
        if(pending.Count==0){Last=default;return current;}
        var next=new Snapshot(current);
        Change[]? changes=next.Rows==null?null:new Change[pending.Count];
        int copied=0,pos=0,rescans=0;
        long prior=0,frozen=0;
        bool rescan=false;
        foreach(var (key,edit) in pending){
            int bucket=Snapshot.Partition(key);
            var old=current.Find(key);
            var block=edit.Freeze(encoding);
            prior+=old.Bytes+old.GapBytes;
            frozen+=block.Bytes+block.GapBytes;
            if(changes!=null)changes[pos++]=new(bucket,new(key,block),old.Present);
            else{
                var maps=next.Maps!;
                var basis=current.Maps![bucket];
                if(ReferenceEquals(maps[bucket],basis)){
                    copied+=basis?.Count??0;
                    maps[bucket]=basis==null?new():new(basis);
                }
                if(block.Present)maps[bucket]![key]=block;
                else maps[bucket]!.Remove(key);
            }
            if(next.Mode==Travel.Direct||old.Present==block.Present)continue;
            if(block.Present)Expand(next,key);
            else if(current.Envelope is GridBounds box&&
                (key.X*16==box.Min.X||key.Y*16==box.Min.Y||key.Z*16==box.Min.Z||
                 key.X*16+16==box.Max.X||key.Y*16+16==box.Max.Y||key.Z*16+16==box.Max.Z))rescan=true;
            if(next.Mode!=Travel.Coarse)continue;
            if(ReferenceEquals(next.Summary,current.Summary))
                next.Summary=current.Summary==null?new():new(current.Summary);
            var group=new GridPoint(key.X>>6,key.Y>>6,key.Z>>6);
            int count=checked(next.Summary!.GetValueOrDefault(group)+(block.Present?1:-1));
            if(count==0)next.Summary!.Remove(group);else next.Summary![group]=count;
        }
        if(changes!=null)copied=Merge(next.Rows!,changes);
        if(rescan){
            next.Envelope=null;
            foreach(var item in next.Entries()){Expand(next,item.Key);rescans++;}
        }
        Last=new(pending.Count,copied,prior,frozen,rescans);
        Discard();
        Volatile.Write(ref current,next);
        return next;
    }
    static int Merge(Row[]?[] buckets,Change[] changes)
    {
        if(changes.Length>1)Array.Sort(changes,static(a,b)=>a.Bucket!=b.Bucket?
            a.Bucket.CompareTo(b.Bucket):Snapshot.Compare(a.Record.Key,b.Record.Key));
        int copied=0;
        for(int start=0;start<changes.Length;){
            int b=changes[start].Bucket;
            var old=buckets[b]??[];
            int end=start,length=old.Length;
            while(end<changes.Length&&changes[end].Bucket==b){
                ref readonly var c=ref changes[end++];
                length+=(c.Record.Value.Present?1:0)-(c.WasPresent?1:0);
            }
            var rows=length==0?Array.Empty<Row>():new Row[length];
            int i=0,k=0;
            for(int j=start;j<end;j++){
                var item=changes[j].Record;
                while(i<old.Length&&Snapshot.Compare(old[i].Key,item.Key)<0)rows[k++]=old[i++];
                if(changes[j].WasPresent)i++;
                if(item.Value.Present)rows[k++]=item;
            }
            old.AsSpan(i).CopyTo(rows.AsSpan(k));
            buckets[b]=length==0?null:rows;
            copied+=length;start=end;
        }
        return copied;
    }
}
