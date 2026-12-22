using Spatial.Next;

#if ALT
namespace Spatial.Next;

public sealed partial class OccupancyWorld
{
    readonly record struct Delta(GridPoint Key,int Net);
#if PRIVATE
    internal Dictionary<GridPoint,int>? counts;
    Dictionary<GridPoint,int> RestoreGroups(int shift){
        var restored=new Dictionary<GridPoint,int>();
        foreach(var r in current.Entries()){
            var g=Space.Group(r.Key,shift);
            restored[g]=checked(restored.GetValueOrDefault(g)+1);
        }
        return restored;
    }
#endif
    void PrepareGroups(OccupancyView next,ReadOnlySpan<Change> changes,out int rescans){
        int shift=next.GroupShift;
        Span<Delta> small=stackalloc Delta[16];
        Dictionary<GridPoint,int>? many=null;
        int size=0;
        foreach(ref readonly var c in changes){
            bool present=c.Record.Value.Present;
            if(c.WasPresent==present)continue;
            int sign=present?1:-1;
            var g=Space.Group(c.Record.Key,shift);
            if(many==null){
                int j=0;
                while(j<size&&small[j].Key!=g)j++;
                if(j<size){small[j]=new(g,checked(small[j].Net+sign));continue;}
                if(size<small.Length){small[size++]=new(g,sign);continue;}
                many=new();
                foreach(var pair in small)many.Add(pair.Key,pair.Net);
            }
            many[g]=checked(many.GetValueOrDefault(g)+sign);
        }
        if(many!=null)size=many.Count;
        if(size==0){Maintain(next,changes,out rescans);return;}
        Span<Delta> deltas=many==null?small[..size]:new Delta[size];
        if(many!=null){
            int j=0;
            foreach(var (k,n) in many)deltas[j++]=new(k,n);
        }
        Span<Item> work=size<=16?stackalloc Item[size]:new Item[size];
        int count=0;
#if PRIVATE
        var map=counts??=RestoreGroups(shift);
        try{
#endif
        foreach(var (key,diff) in deltas){
            if(diff==0)continue;
#if PRIVATE
            int old=map.GetValueOrDefault(key);
#else
            int old=checked((int)(current.Summary?.Find(key)??0));
#endif
            int updated=checked(old+diff);
            if(updated<0||updated>1<<(3*shift))throw new InvalidDataException("population");
#if PRIVATE
            if(updated==0)map.Remove(key);else map[key]=updated;
#if FAULT
            if(FaultAt==3)throw new OutOfMemoryException("injected count mutation");
#endif
            if(old!=0&&updated!=0)continue;
#endif
            work[count++]=new(key,(ulong)updated);
        }
        if(count!=0){
            var updates=work[..count];
#if SET
            var replacement=current.Summary==null?new HashSet<GridPoint>(count):new HashSet<GridPoint>(current.Summary);
            foreach(var change in updates){
                if(change.Value==0)replacement.Remove(change.Key);else replacement.Add(change.Key);
            }
            next.Summary=replacement.Count==0?null:replacement;
#elif MASK
            next.Summary=Presence.Toggle(current.Summary,updates);
#elif PRIVATE
            next.Summary=Pages<KeyOnly>.Apply(current.Summary,updates);
#else
            next.Summary=Pages<Item>.Apply(current.Summary,updates);
#endif
        }
#if FAULT
        if(FaultAt==4)throw new OutOfMemoryException("injected after summary preparation");
#endif
#if PRIVATE
        if(map.Count==0)counts=null;
        else if(map.Capacity>64&&map.Capacity/4>map.Count)map.TrimExcess();
#endif
        // Six prepares the envelope and commits the writer state only after pending cleanup.
        Maintain(next,changes,out rescans);
#if PRIVATE
        }catch{
            counts=null;
            if(current.Summary!=null)counts=RestoreGroups(shift);
            throw;
        }
#endif
    }
}
#endif
