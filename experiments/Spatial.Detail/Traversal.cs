using Micro;
namespace Detail;
public readonly record struct Hit(RayProof Proof,QueryStop Stop,Entry? Candidate=null,RayInterval Span=default,
    QueryStop EarlierGap=QueryStop.Complete);
public readonly record struct Visit(GridPoint Tick,int Depth,RayInterval Span,PointOccupancy Value);
public sealed partial class View
{
    public Hit Cast(GridBounds world,VoxelRay ray,RayQuery query=RayQuery.Closest,long budget=long.MaxValue,
        Work? counters=null,List<Visit>? trace=null,int inspection=14,int uniform=0)
    {
        if(budget<0||inspection is <4 or >14||uniform!=0&&uniform is <4 or >14||!Enum.IsDefined(query))
            throw new ArgumentOutOfRangeException();
        if(Detail==null&&uniform==0&&trace==null&&counters==null){
            var r=Base.Cast(world,ray,query,budget);
            return r.Candidate is {} h?new(r.Proof,r.Stop,new(Scale(h.Cell,10),4,Occupied),h.Interval,r.EarlierGap):
                new(r.Proof,r.Stop,EarlierGap:r.EarlierGap);
        }
        var o=ray.Origin;var d=ray.Direction;
        static bool Valid(long lo,long hi,double origin,double dir)=>lo<hi&&((lo|hi)&15)==0&&
            lo>=-(1L<<40)&&hi<=(1L<<40)&&Math.Abs(origin)<=(1L<<40)&&
            double.IsFinite(dir*1024)&&(dir==0||Math.Abs(dir)>=1e-100);
        if(!Valid(world.Min.X,world.Max.X,o.X,d.X)||!Valid(world.Min.Y,world.Max.Y,o.Y,d.Y)||
            !Valid(world.Min.Z,world.Max.Z,o.Z,d.Z)||d==default||!double.IsFinite(ray.MaxParameter)||ray.MaxParameter<0)
            throw new ArgumentException("Finite ray and bounded aligned world required");
        if(!Stepper.Clip(ray,world,out var extent))return default;
        VoxelRay scaled=new(new(o.X*1024,o.Y*1024,o.Z*1024),new(d.X*1024,d.Y*1024,d.Z*1024),ray.MaxParameter);
        bool gap=false;
        Hit Stop(QueryStop reason)=>new(RayProof.Unresolved,reason,EarlierGap:gap?QueryStop.Nonresident:QueryStop.Complete);
        Hit Found(GridPoint p,int depth,RayInterval span)=>query==RayQuery.Any?new(RayProof.Hit,QueryStop.Complete):
            new(gap?RayProof.Unresolved:RayProof.Hit,gap?QueryStop.Nonresident:QueryStop.Complete,new(p,depth,Occupied),span);
        bool Spend(){
            if(counters!=null)counters.Steps++;
            return budget-->0;
        }
        var roots=new Stepper(ray,world,4,extent);
        while(roots.MoveNext(out var root,out var section)){
            if(!Spend())return Stop(QueryStop.WorkBudget);
            if(counters!=null){counters.Roots++;counters.Lookups++;}
            var r=Detail?.GetValueOrDefault(root);
            var p=Scale(root,4);
            if(uniform==0&&r==null&&Base.Classify(p,16).Occupancy==RegionOccupancy.Empty){
                trace?.Add(new(Scale(p,10),0,section,Empty));continue;
            }
            var cells=new Stepper(ray,new(p,Add(p,16,16,16)),0,section);
            while(cells.MoveNext(out var c,out var span)){
                if(!Spend())return Stop(QueryStop.WorkBudget);
                var b=Base.GetCell(c);
                var g=r?.Find(Id(c),b,counters);
                var low=Scale(c,10);
                int depth=uniform==0?g?.Max??4:uniform;
                if(depth>inspection||g!=null&&depth<g.Max)return Stop(QueryStop.InspectionDepth);
                if(depth==4){
                    trace?.Add(new(low,4,span,b));
                    if(b==Occupied)return Found(low,4,span);
                    gap|=b==Nonresident;continue;
                }
                if(counters!=null)counters.Refine++;
                int shift=14-depth;
                var sub=new Stepper(scaled,new(low,Add(low,1024,1024,1024)),shift,span);
                while(sub.MoveNext(out var q,out var interval)){
                    if(!Spend())return Stop(QueryStop.WorkBudget);
                    if(counters!=null)counters.Fine++;
                    var tick=Scale(q,shift);
                    var s=g==null?b:g.Resolve(Key(tick,depth),b,counters);
                    trace?.Add(new(tick,depth,interval,s));
                    if(s==Occupied)return Found(tick,depth,interval);
                    gap|=s==Nonresident;
                }
                if(counters!=null)counters.Resume++;
            }
        }
        return gap?Stop(QueryStop.Nonresident):default;
    }
}
