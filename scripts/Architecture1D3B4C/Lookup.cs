using Spatial.Next;

namespace Spatial.Next;

public sealed partial class OccupancyView
{
#if POLICY
    internal int GroupShift=6;
    internal int Hierarchy;
#else
    internal int GroupShift=>6;
#endif
    internal bool Has(GridPoint g){
#if MASK
        return (Summary!.Find(Space.Parent(g))&Space.Bit(g))!=0;
#elif SET
        return Summary!.Contains(g);
#else
        return Summary!.ContainsKey(g);
#endif
    }
#if POLICY
    // Only the experimental policy build changes how intervals are subdivided.
    RayResult ParentScan(GridBounds world,VoxelRay ray,RayQuery query,RayInterval span,long budget,int depth){
        const long limit=GridPoint.Limit;
        GridBounds domain=new(new(-limit,-limit,-limit),new(limit,limit,limit));
        bool gap=false,logical=Hierarchy==2,unlimited=budget==long.MaxValue;
        var parents=new CellRayStepper(ray,domain,12,span);
        while(parents.MoveNext(out var parent,out var block)){
            if(!logical&&budget--==0)return Exhausted(gap);
            ulong bits=Summary!.Find(parent);
            if(bits==0&&(!logical||unlimited))continue;
            var groups=new CellRayStepper(ray,domain,10,block);
            while(groups.MoveNext(out var group,out var interval)){
                if(budget--==0)return Exhausted(gap);
                if((bits&Space.Bit(group))==0)continue;
                var result=Scan(world,ray,query,interval,ref gap,ref budget,depth);
                if(result.HasValue)return result.Value;
            }
        }
        return End(gap);
    }
#endif
}
