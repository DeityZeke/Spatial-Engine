namespace Detail;

public sealed class Work
{
    public long Roots,Lookups,Groups,Records,Words,Summaries,Changed,Copied,Arrays,Payload,Promotion,Demotion,Fold,Retained,Rewritten;
    public long Steps,Refine,Resume,Fine;
    public int OrdinaryCopies;
}
internal sealed record Root(ImmutableDictionary<int,Group> Groups,Literal[]? Flat,Volume Delta)
{
    internal static Root Blank {get;}=new(ImmutableDictionary<int,Group>.Empty,null,default);
    internal bool Vacant=>Groups.Count==0&&Flat==null;
    internal Group? Find(int id,PointOccupancy basis,Work? w=null){
        if(w!=null)w.Groups++;
        if(Flat==null)return Groups.GetValueOrDefault(id);
        Dictionary<uint,PointOccupancy>? map=null;
        foreach(var f in Flat){
            if(w!=null)w.Records++;
            if(f.Index==id)(map??=[])[Key(f.Local,f.Depth)]=f.Value;
        }
        return map==null?null:new Group(map,basis,Policy.Grouped,false);
    }
}

public sealed class Writer(Policy policy=Policy.Words)
{
    readonly Ordinary.Writer ordinary=new(true);
    View current=new(new Ordinary.Writer(true).Acquire(),null,0);
    readonly Dictionary<GridPoint,Patch> edits=[];
    Work work=new();
    public Work Last {get;private set;}=new();
    public View Acquire()=>Volatile.Read(ref current);
    sealed class Patch(PointOccupancy basis,Group? source)
    {
        internal PointOccupancy Basis=basis;
        internal readonly Group? Old=source;
        internal Dictionary<uint,PointOccupancy>? Map;
        internal int Max=source?.Max??4;
        internal void Reset(PointOccupancy s){Map=null;Max=4;Basis=s;}
    }
    Patch Edit(GridPoint c,bool load){
        if(edits.TryGetValue(c,out var prior))return prior;
        var b=current.Base.GetCell(c);
        var root=current.Find(c);
        var group=root?.Find(Id(c),b,work);
        var patch=new Patch(b,group);
        if(load&&group!=null){
            patch.Map=[];
            foreach(var (key,value) in group.All()){patch.Map.Add(key,value);work.Records++;}
        }
        edits.Add(c,patch);
        return patch;
    }
    public void Set(GridPoint c,PointOccupancy state){
        const long n=DomainLattice.MaxFinestCoordinateExclusive>>10;
        if(c.X < -n||c.X>=n||c.Y < -n||c.Y>=n||c.Z < -n||c.Z>=n||(uint)state>2)
            throw new ArgumentOutOfRangeException(nameof(c));
        Edit(c,false).Reset(state);
    }
    public void Restore(GridPoint tick,int depth){
        if(depth<=4)throw new ArgumentOutOfRangeException(nameof(depth));
        Change(tick,depth,null);
    }
    public void Replace(GridPoint tick,int depth,PointOccupancy state){
        if((uint)state>2)throw new ArgumentOutOfRangeException(nameof(state));
        Change(tick,depth,state);
    }
    void Change(GridPoint tick,int depth,PointOccupancy? state){
        int e=Edge(depth);
        if(Align(tick,depth)!=tick)throw new ArgumentException("Unaligned volume");
        Grid.ResolveFinest(tick,depth);
        var c=Cell(tick);
        if(depth<=4){
            for(int z=0;z<e/1024;z++)for(int y=0;y<e/1024;y++)for(int x=0;x<e/1024;x++)
                Set(Add(c,x,y,z),state!.Value);
            return;
        }
        var a=Edit(c,true);
        var map=a.Map??=[];
        uint k=Key(tick,depth);
        if(depth<a.Max){
            foreach(var child in map.Keys){
                work.Records++;
                if(Within(child,k))map.Remove(child);
            }
        }
        map.Remove(k);
        if(state==null||state==Group.Parent(map,k>>3,a.Basis))return;
        a.Max=Math.Max(a.Max,depth);
        map[k]=state.Value;
        // Collapse only complete sibling sets with no surviving nested exceptions.
        while(k>1){
            uint first=k&~7u;
            for(uint j=0;j<8;j++)if(!map.TryGetValue(first+j,out var v)||v!=state)return;
            if(a.Max>Depth(k))foreach(uint child in map.Keys){
                work.Records++;
                if(Depth(child)>Depth(k)&&Within(child,k>>3))return;
            }
            for(uint j=0;j<8;j++)map.Remove(first+j);
            work.Fold++;k>>=3;
            if(k==1){a.Reset(state.Value);return;}
            map.Remove(k);
            if(Group.Parent(map,k>>3,a.Basis)==state)return;
            map[k]=state.Value;
        }
    }
    // One authoritative quarter-metre word over a specified base.
    public void Word(GridPoint cell,PointOccupancy basis,ulong occupied,ulong gaps=0){
        if((occupied&gaps)!=0)throw new ArgumentException("Overlapping planes");
        Set(cell,basis);
        for(int i=0;i<64;i++){
            var s=(gaps>>i&1)!=0?Nonresident:(occupied>>i&1)!=0?Occupied:Empty;
            if(s!=basis)Replace(Add(Scale(cell,10),256*(i&3),256*(i>>2&3),256*(i>>4)),6,s);
        }
    }
    public void Discard(){
        edits.Clear();if(edits.Capacity>64)edits.TrimExcess();
        ordinary.Discard();work=new();
    }
    public View Publish(){
        if(edits.Count==0)return current;
        var next=current.Detail??ImmutableDictionary<GridPoint,Root>.Empty;
        foreach(var batch in edits.GroupBy(p=>Shift(p.Key,4))){
            work.Roots++;
            var old=next.GetValueOrDefault(batch.Key)??Root.Blank;
            var groups=old.Groups;
            var delta=old.Delta;
            List<Literal>? flat=null;
            if(policy==Policy.Flat){
                flat=[];
                if(old.Flat!=null)foreach(var f in old.Flat){
                    work.Records++;
                    if(!edits.ContainsKey(Origin(batch.Key,f.Index))){flat.Add(f);work.Rewritten++;}
                }
            }
            foreach(var (cell,patch) in batch){
                int id=Id(cell);
                if(current.Base.GetCell(cell)!=patch.Basis||patch.Old==null&&patch.Map==null)
                    ordinary.Set(cell,patch.Basis);
                var prev=patch.Old;
                bool was=prev?.Data is Page[];
                var g=patch.Map is {Count:>0} map?new Group(map,patch.Basis,policy,was):null;
                if(g?.Data is Page[]&&!was)work.Promotion++;
                if(was&&g?.Data is not Page[])work.Demotion++;
                work.Changed++;
                var change=(g?.Delta??default)-(prev?.Delta??default);
                if(change!=default){delta+=change;work.Summaries++;}
                if(flat!=null){
                    if(g!=null)foreach(var (k,s) in g.All()){
                        var p=At(cell,k);
                        flat.Add(new((int)p.X&16383,(int)p.Y&16383,(int)p.Z&16383,Depth(k),s));
                    }
                }else{
                    if(prev!=null)work.Retained--;
                    if(g!=null){work.Payload+=g.Payload;work.Arrays++;}
                    groups=g==null?groups.Remove(id):groups.SetItem(id,g);
                }
            }
            if(flat is {Count:>0}){work.Payload+=20L*flat.Count;work.Arrays++;}
            work.Retained+=old.Groups.Count;
            var root=new Root(groups,flat is {Count:>0}?flat.ToArray():null,delta);
            next=root.Vacant?next.Remove(batch.Key):next.SetItem(batch.Key,root);
        }
        var b=ordinary.Publish();
        work.OrdinaryCopies=ordinary.Last.Copied;
        work.Copied=work.Payload+48L*work.OrdinaryCopies;
        var v=new View(b,next.Count==0?null:next,checked(current.Revision+1));
        Last=work;Discard();Volatile.Write(ref current,v);
        return v;
    }
}
