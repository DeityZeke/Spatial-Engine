namespace Tuned;

public sealed partial class View
{
    // Closest only. Ordinary cell plus the first occupied traversal interval.
    // Dyadic directions and tick origins keep the plane intersections exact.
    public CastResult FineCast(GridBounds world,VoxelRay ray,long budget=65536)
    {
        const long limit=1<<20;
        static bool Valid(long lo,long hi,double o,double d)=>
            lo>=-limit&&hi<=limit&&lo<hi&&Math.Abs(o)<=limit&&o*1024==Math.Truncate(o*1024)&&
            (d==0||Math.Abs(d) is >=1.0/1024 and <=1024&&Math.ScaleB(1,Math.ILogB(Math.Abs(d)))==Math.Abs(d));
        if(budget<0)throw new ArgumentOutOfRangeException(nameof(budget));
        var o=ray.Origin;var d=ray.Direction;
        if(!Valid(world.Min.X,world.Max.X,o.X,d.X)||!Valid(world.Min.Y,world.Max.Y,o.Y,d.Y)||
            !Valid(world.Min.Z,world.Max.Z,o.Z,d.Z)||d==default||!(ray.MaxParameter>=0&&double.IsFinite(ray.MaxParameter)))
            return new(RayProof.Unresolved,QueryStop.InspectionDepth);
        if(!Stepper.Clip(ray,world,out var span))return default;
        var cells=new Stepper(ray,world,0,span);
        var scaled=new VoxelRay(new(o.X*1024,o.Y*1024,o.Z*1024),new(d.X*1024,d.Y*1024,d.Z*1024),ray.MaxParameter);
        bool gap=false;
        while(cells.MoveNext(out var cell,out var hit)){
            if(budget--==0)return Exhausted(gap);
            var t=Find(Addressing.Region(cell));
            int edge=1024;
            if(t.Extra!=null)foreach(var f in t.Extra){
                if(budget--==0)return Exhausted(gap);
                if((f.X>>10)==(cell.X&15)&&(f.Y>>10)==(cell.Y&15)&&(f.Z>>10)==(cell.Z&15))
                    edge=Math.Min(edge,f.Edge);
            }
            if(edge==1024){
                var state=t.Base(Addressing.Index(cell));
                if(state==Nonresident)gap=true;
                if(state==Occupied)return Found(cell,hit,gap);
                continue;
            }
            int shift=BitOperations.Log2((uint)edge);
            var p=new GridPoint(cell.X*1024,cell.Y*1024,cell.Z*1024);
            var sub=new Stepper(scaled,new(p,new(p.X+1024,p.Y+1024,p.Z+1024)),shift,hit);
            while(sub.MoveNext(out var tick,out var interval)){
                if(budget<1L+t.Extra!.Length)return Exhausted(gap);
                budget-=1L+t.Extra.Length;
                var s=Value(t,(int)(tick.X<<shift)&16383,(int)(tick.Y<<shift)&16383,(int)(tick.Z<<shift)&16383);
                if(s.Value==Nonresident)gap=true;
                if(s.Value==Occupied)return Found(cell,interval,gap);
            }
        }
        return End(gap);
    }
    static CastResult Found(GridPoint cell,RayInterval span,bool gap)=>gap?
        new(RayProof.Unresolved,QueryStop.Nonresident,new(cell,span)):new(RayProof.Hit,QueryStop.Complete,new(cell,span));
}
