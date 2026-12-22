namespace Spatial.Next;

#if FAST || SIX || TABLE
public sealed partial class OccupancyWorld
{
    internal static Faces Scan(OccupancyView v,out int rows)
    {
        Faces f=default;
#if SEG
        foreach(var page in v.Rows)if(page!=null)
        foreach(var bucket in page)
#else
        foreach(var bucket in v.Rows)
#endif
        if(bucket!=null)foreach(ref readonly var r in bucket.AsSpan()){
#if FAST
            var p=r.Key;
            if(f.Count++==0){
                f.X.Min=f.X.Max=p.X;f.Y.Min=f.Y.Max=p.Y;f.Z.Min=f.Z.Max=p.Z;
            }else{
                f.X.Min=Math.Min(f.X.Min,p.X);f.X.Max=Math.Max(f.X.Max,p.X);
                f.Y.Min=Math.Min(f.Y.Min,p.Y);f.Y.Max=Math.Max(f.Y.Max,p.Y);
                f.Z.Min=Math.Min(f.Z.Min,p.Z);f.Z.Max=Math.Max(f.Z.Max,p.Z);
            }
#else
            f.Add(r.Key);
#endif
        }
        rows=f.Count;
        return f;
    }
#if SIX || TABLE
    internal Faces support;
#if TABLE
    internal Maps? maps;
    internal int coordinates;
    Maps Restore(){
        var restored=new Maps();
        foreach(var row in current.Entries())restored.Apply(row.Key,1);
        return restored;
    }
#endif
#if FAULT
    internal int FaultAt;
    void Check(int point){if(FaultAt==point)throw new IOException();}
#endif
    void Maintain(OccupancyView next,ReadOnlySpan<Change> changes,out int rows){
        rows=0;
        var f=support;
#if TABLE
        var index=maps??=Restore();
        try{
#endif
        // Two passes over effective changes. New supports can resolve a lost extremum.
        foreach(ref readonly var c in changes)if(c.WasPresent&&!c.Record.Value.Present){
            f.Drop(c.Record.Key);
#if TABLE
            index.Apply(c.Record.Key,-1);
#endif
#if FAULT
            Check(1);
#endif
        }
        foreach(ref readonly var c in changes)if(!c.WasPresent&&c.Record.Value.Present){
            f.Add(c.Record.Key);
#if TABLE
            index.Apply(c.Record.Key,1);
#endif
        }
#if TABLE
        int work=f.Lost?index.Repair(ref f):0;
        index.Trim();
#else
        if(f.Lost)f=Scan(next,out rows);
#endif
        next.Envelope=f.Bounds;
#if FAULT
        Check(2);
#endif
        Discard();
        support=f;
#if TABLE
        coordinates=work;
        if(f.Count==0)maps=null;
        }catch{
            // No reader aliases the index. Invalidate before attempting reconstruction.
            maps=null;
            if(support.Count>0)maps=Restore();
            throw;
        }
#endif
    }
#endif
}
#endif
