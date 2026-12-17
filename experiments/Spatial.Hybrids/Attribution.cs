namespace Tuned;

public sealed partial class Writer
{
    // Isolated diagnostic fixtures. None publishes into a measured world.
    internal IEnumerable<(string,Func<long>)> Phases(GridPoint key)
    {
        var old=current.Find(key);
        var patch=Change(key);
        patch.Set(1,Occupied);
        var bucket=current.Table[patch.Bucket]!;
        var copy=new Entry[bucket.Length];
        var many=Enumerable.Range(0,64).Select(i=>new Patch(new(i,0,0),old)).ToArray();
        var sorted=new Patch[64];
        object? escape=null;
        View handoff=current;
        long Save(object x){escape=x;return ReferenceEquals(escape,x)?1:0;}
        yield return ("staged",()=>Change(key).Bucket);
        yield return ("patch",()=>Save(new Patch(key,old)));
        yield return ("basis",()=>current.Find(key).Count);
        yield return ("decode",()=>{
            var p=new Patch(key,old);
            p.Set(1,Occupied);
            return Save(p)+p.Scratch;
        });
        yield return ("freeze",()=>patch.Freeze(packing).Count);
        yield return ("dirty",()=>{
            var a=new Patch[staged.Count];
            staged.Values.CopyTo(a,0);
            return Save(a)+a.Length;
        });
        yield return ("sort64",()=>{
            many.CopyTo(sorted,0);
            Array.Sort(sorted,static(a,b)=>a.Bucket!=b.Bucket?a.Bucket.CompareTo(b.Bucket):Addressing.Compare(a.Key,b.Key));
            return sorted[0].Bucket;
        });
        yield return ("length",()=>SearchOld(bucket,key)?1:0);
        yield return ("merge",()=>{
            int i=0;
            while(i<bucket.Length&&Addressing.Compare(bucket[i].Key,key)<0){copy[i]=bucket[i];i++;}
            copy[i]=new(key,old);
            bucket.AsSpan(i+1).CopyTo(copy.AsSpan(i+1));
            return copy.Length;
        });
        yield return ("outer",()=>Save(current.Table.Clone()));
        yield return ("handoff",()=>{Volatile.Write(ref handoff,current);return Volatile.Read(ref handoff).Revision;});
    }
}
