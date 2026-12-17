// Adapted from the 1C traversal control. Index and occupied evidence belong to this observation.
namespace Micro;

public readonly record struct CastResult(RayProof Proof,QueryStop Stop,WorldVoxelHit? Candidate=null,QueryStop EarlierGap=QueryStop.Complete);
public sealed class Trace
{
    public long Summary,Probes,Skipped,Fine,Resident,Missing;
    public readonly List<(GridPoint Key,bool Resident)> Visits=new();
    public readonly List<GridPoint> Cells=new(),Bypassed=new();
}
public sealed partial class View
{
    public GridBounds? Envelope {get;private set;}
    private HashSet<GridPoint>? summary;
    partial void PrepareIndex()
    {
        if(Mode==Discovery.Direct)return;
        if(Mode==Discovery.Coarse)summary=new();
        foreach(var bucket in Table)if(bucket!=null)foreach(var e in bucket)
        {
            var k=e.Key;
            long x=k.X<<4,y=k.Y<<4,z=k.Z<<4;
            summary?.Add(new(k.X>>6,k.Y>>6,k.Z>>6));
            Envelope=Envelope is GridBounds b?new(
                new(Math.Min(b.Min.X,x),Math.Min(b.Min.Y,y),Math.Min(b.Min.Z,z)),
                new(Math.Max(b.Max.X,x+16),Math.Max(b.Max.Y,y+16),Math.Max(b.Max.Z,z+16))):
                new(new(x,y,z),new(x+16,y+16,z+16));
        }
        IndexSlots=summary?.EnsureCapacity(0)??0;
    }
    // World is an aligned query envelope. Budget is physical probes, including cell tests.
    public CastResult Cast(GridBounds world,VoxelRay ray,RayQuery query=RayQuery.Closest,
        long budget=long.MaxValue,Trace? trace=null)
    {
        const long limit=Addressing.Limit;
        if(!(Math.Abs(ray.Origin.X)<=limit&&Math.Abs(ray.Origin.Y)<=limit&&Math.Abs(ray.Origin.Z)<=limit)
            || !double.IsFinite(ray.Direction.X)||!double.IsFinite(ray.Direction.Y)||!double.IsFinite(ray.Direction.Z)
            || ray.Direction==default||!double.IsFinite(ray.MaxParameter)||ray.MaxParameter<0
            || world.Min.X < -limit||world.Min.Y < -limit||world.Min.Z < -limit
            || world.Max.X>limit||world.Max.Y>limit||world.Max.Z>limit
            || world.Max.X<=world.Min.X||world.Max.Y<=world.Min.Y||world.Max.Z<=world.Min.Z)
            throw new ArgumentOutOfRangeException();
        if (budget<0) throw new ArgumentOutOfRangeException(nameof(budget));
        if (((world.Min.X|world.Min.Y|world.Min.Z|world.Max.X|world.Max.Y|world.Max.Z)&15)!=0)
            throw new ArgumentException("Expected aligned world");
        if (!Stepper.Clip(ray,world,out var span)) return default;
        if (Mode!=Discovery.Direct)
        {
            if (Envelope is not GridBounds box || !Stepper.Clip(ray,box,out var extent)) return default;
            span=new(Math.Max(span.Enter,extent.Enter),Math.Min(span.Exit,extent.Exit));
            if (span.Enter>=span.Exit) return default;
        }
        bool gap=false;
        if (Mode!=Discovery.Coarse)
            return Scan(world,ray,query,span,ref gap,ref budget,trace) ?? End(gap);

        // Coarse grid may extend beyond world. Only the clipped interval is traversed.
        const long max=DomainLattice.MaxFinestCoordinateExclusive;
        var regions=new Stepper(ray,new(new(-max,-max,-max),new(max,max,max)),10,span);
        while(regions.MoveNext(out var key,out var segment))
        {
            if (budget--==0) return Exhausted(gap);
            if (trace!=null) trace.Summary++;
            if (!summary!.Contains(key))
            {
                if (trace!=null)
                {
                    trace.Skipped++;
                    trace.Bypassed?.Add(key);
                }
                continue;
            }
            var result=Scan(world,ray,query,segment,ref gap,ref budget,trace);
            if (result.HasValue) return result.Value;
        }
        return End(gap);
    }

    private static CastResult End(bool gap) => gap ? new(RayProof.Unresolved,QueryStop.Nonresident) : default;
    private static CastResult Exhausted(bool gap) => new(RayProof.Unresolved,QueryStop.WorkBudget,null,
        gap ? QueryStop.Nonresident : QueryStop.Complete);

    private CastResult? Scan(GridBounds world,VoxelRay ray,RayQuery query,RayInterval interval,
        ref bool gap,ref long budget,Trace? trace)
    {
        var chunks=new Stepper(ray,world,4,interval);
        while (chunks.MoveNext(out var key,out var segment))
        {
            if (budget--==0) return Exhausted(gap);
            var b=Find(key);
            if (trace!=null)
            {
                trace.Probes++;
                if (b.Present) trace.Resident++; else trace.Missing++;
                trace.Visits?.Add((key,b.Present));
            }
            if (!b.Present) continue;
            var p=new GridPoint(key.X<<4,key.Y<<4,key.Z<<4);
            var cells=new Stepper(ray,new(p,new(p.X+16,p.Y+16,p.Z+16)),0,segment);
            while (cells.MoveNext(out var cell,out var hit))
            {
                if (budget--==0) return Exhausted(gap);
                if (trace!=null) { trace.Fine++; trace.Cells?.Add(cell); }
                if(b.Extra!=null)return new(RayProof.Unresolved,QueryStop.InspectionDepth,null,
                    gap?QueryStop.Nonresident:QueryStop.Complete);
                switch(b.Base(Addressing.Index(cell)))
                {
                    case PointOccupancy.Nonresident: gap=true; break;
                    case PointOccupancy.Occupied:
                        if (query==RayQuery.Any) return new(RayProof.Hit,QueryStop.Complete);
                        return gap ? new(RayProof.Unresolved,QueryStop.Nonresident,new(cell,hit)) :
                            new(RayProof.Hit,QueryStop.Complete,new(cell,hit));
                }
            }
        }
        return null;
    }
}
