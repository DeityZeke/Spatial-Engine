using System;
using System.Collections.Generic;
using SpatialLab;

namespace ChunkLab;

internal sealed class PathTrace(bool capture=false)
{
    internal long Summary, Probes, Missing, Fine, Resident, Skipped;
    internal readonly List<(GridPoint key,bool resident)>? Visits=capture ? new() : null;
    internal readonly List<GridPoint>? Cells=capture ? new() : null;
    internal readonly List<GridPoint>? Bypassed=capture ? new() : null;
}

internal sealed partial class ChunkView
{
    // World is an aligned query envelope. Budget is physical probes, including cell tests.
    internal BrickRayResult Cast(GridBounds world,VoxelRay ray,RayQuery query=RayQuery.Closest,
        long budget=long.MaxValue,PathTrace? trace=null)
    {
        BrickRayTraversal.ValidateRay(ray);
        if (budget<0) throw new ArgumentOutOfRangeException(nameof(budget));
        if (((world.Min.X|world.Min.Y|world.Min.Z|world.Max.X|world.Max.Y|world.Max.Z)&15)!=0)
            throw new ArgumentException("Expected aligned world");
        if (!CellRayStepper.Clip(ray,world,out var span)) return default;
        if (Mode!=Travel.Direct)
        {
            if (Envelope is not GridBounds box || !CellRayStepper.Clip(ray,box,out var extent)) return default;
            span=new(Math.Max(span.Enter,extent.Enter),Math.Min(span.Exit,extent.Exit));
            if (span.Enter>=span.Exit) return default;
        }
        bool gap=false;
        if (Mode!=Travel.Coarse)
            return Scan(world,ray,query,span,ref gap,ref budget,trace) ?? End(gap);

        // Coarse grid may extend beyond world. Only the clipped interval is traversed.
        const long max=DomainLattice.MaxFinestCoordinateExclusive;
        var regions=new CellRayStepper(ray,new(new(-max,-max,-max),new(max,max,max)),10,span);
        while(regions.MoveNext(out var key,out var segment))
        {
            if (budget--==0) return Exhausted(gap);
            if (trace!=null) trace.Summary++;
            if (!Summary!.ContainsKey(key))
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

    private static BrickRayResult End(bool gap) => gap ? new(RayProof.Unresolved,QueryStop.Nonresident) : default;
    private static BrickRayResult Exhausted(bool gap) => new(RayProof.Unresolved,QueryStop.WorkBudget,null,
        gap ? QueryStop.Nonresident : QueryStop.Complete);

    private BrickRayResult? Scan(GridBounds world,VoxelRay ray,RayQuery query,RayInterval interval,
        ref bool gap,ref long budget,PathTrace? trace)
    {
        var chunks=new CellRayStepper(ray,world,4,interval);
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
            var cells=new CellRayStepper(ray,new(p,new(p.X+16,p.Y+16,p.Z+16)),0,segment);
            while (cells.MoveNext(out var cell,out var hit))
            {
                if (budget--==0) return Exhausted(gap);
                if (trace!=null) { trace.Fine++; trace.Cells?.Add(cell); }
#if LOCAL_LAYOUTS
                switch(b.Point(Address.Encode(Order,cell)))
#else
                switch(b.Point(Block.Index(cell)))
#endif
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
