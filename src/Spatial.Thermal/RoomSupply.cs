namespace SpatialLab.Thermal;

internal sealed partial class RoomHeat
{
    internal int PitchAt(RoomPoint p)=>Find(p)?.H??throw new InvalidOperationException("Missing consumer support");

    // A same-owner face is already omitted by the eager path. For coarser
    // endpoints retain the direction until the donor is known. Rebind after
    // any change in thermal topology, even if the air observation is unchanged.
    Dictionary<RoomPoint,Node>? endpoints;
    internal long EndpointHits,EndpointMisses;
    internal long StreamPayload=>16L*streams.Capacity;
    internal int Remembered=>endpoints?.Count??0;

    void MapSupplied(RoomFlow rates)
    {
        if(rates.RememberEndpoints)
        {
            endpoints??=new();
            // A surviving node gets its new slot during Gather. Remove detached
            // descendants and subdivided ancestors before resolving addresses.
            foreach(var (point,n) in endpoints)
                if(n.Children!=null || n.Slot>=leaves.Count || leaves[n.Slot]!=n) endpoints.Remove(point);
        }
        Node? Resolve(RoomPoint p)
        {
            if(endpoints==null) return Find(p);
            if(endpoints.TryGetValue(p,out var saved)) {EndpointHits++;return saved;}
            var found=Find(p);
            if(found!=null) endpoints.Add(p,found);
            EndpointMisses++;
            return found;
        }
        var groups=new Dictionary<(int,int),int>();
        rates.Supply!(PitchAt,r=>
        {
            var left=Resolve(r.A);
            var right=r.Exterior?null:Resolve(r.B);
            if(background && r.Exterior || left is not {Solid:false} || !r.Exterior && right is not {Solid:false} ||
                !double.IsFinite(r.Rate)) throw new InvalidOperationException("Invalid supplied rate");
            int a=left.Slot,b=right?.Slot??-1;
            if(a==b || r.Rate==0) return;
            if(r.Rate<0) (a,b)=(b,a);
            double q=Math.Abs(r.Rate);
            if(a>=0) leaves[a].Out+=q;
            if(left.H>rates.Pitch && (right==null || right.H>rates.Pitch))
            {
                if(groups.TryGetValue((a,b),out int slot))
                {
                    streams[slot]=new(a,b,streams[slot].Q+q);
                    return;
                }
                groups.Add((a,b),streams.Count);
            }
            streams.Add(new(a,b,q));
        });
    }

    internal IEnumerable<(int From,int To,double Rate)> MappedRates()
    {
        foreach(var s in streams) yield return (s.From,s.To,s.Q);
    }
}
