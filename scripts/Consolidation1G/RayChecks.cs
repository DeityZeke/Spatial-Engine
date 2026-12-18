namespace Baseline;
static partial class Program
{
    static RayInterval? Box(VoxelRay ray,GridPoint p,int e){
        double a=0,b=ray.MaxParameter;
        bool Clip(double o,double d,long x){
            double lo=x/1024.0,hi=(x+e)/1024.0;
            if(d==0)return o>=lo&&o<hi;
            double near=(lo-o)/d,far=(hi-o)/d;
            a=Math.Max(a,Math.Min(near,far));b=Math.Min(b,Math.Max(near,far));
            return a<b;
        }
        var o=ray.Origin;var v=ray.Direction;
        return Clip(o.X,v.X,p.X)&&Clip(o.Y,v.Y,p.Y)&&Clip(o.Z,v.Z,p.Z)&&a<b?new(a,b):null;
    }
    static void RayChecks(){
        int tested=0;
        foreach(var policy in All){
            var w=new Writer(policy);
            var rng=new Random(71623);
            var boxes=new List<Entry>();
            foreach(int x in new[]{-2,-1,0,1}){
                var c=new GridPoint(x,0,0);
                w.Set(c,x<0?Occupied:Empty);
                for(int j=0;j<64;j++){
                    var p=Space.Add(Pos(j),x*1024,0,0);
                    var state=(PointOccupancy)rng.Next(3);
                    w.Replace(p,6,state);
                    if(state!=Empty)boxes.Add(new(p,6,state));
                }
            }
            var v=w.Publish();
            w.Replace(default,0,Empty);w.Publish();
            for(int j=0;j<500;j++){
                double U()=>rng.NextDouble();
                int sign=(j&1)*2-1;
                var ray=(j%5) switch{
                    0=>new VoxelRay(new(-3*sign,.25,.5),new(sign,0,0),6),
                    1=>new VoxelRay(new(-.5,.5,.5),new(sign,sign,-sign),3),
                    2=>new VoxelRay(new(U(),-2,U()),new(1e-9,1,.01),4),
                    3=>new VoxelRay(new(U(),U(),U()),new(U()-.5,U()-.5,U()-.5),U()*4),
                    _=>new VoxelRay(new(-2*sign,U(),U()),new(sign,U()-.5,U()-.5),4)
                };
                var hits=boxes.Select(e=>(e,h:Box(ray,e.Tick,256))).Where(x=>x.h.HasValue).OrderBy(x=>x.h!.Value.Enter).ToArray();
                var closest=hits.FirstOrDefault(t=>t.e.Value==Occupied);
                bool gap=hits.Length>0&&hits[0].e.Value==Nonresident;
                var expected=gap?RayProof.Unresolved:closest.h==null?RayProof.Miss:RayProof.Hit;
                var actual=v.Cast(World,ray);
                Check(actual.Proof==expected&&actual==v.Cast(World,ray)&&actual==v.Cast(World,ray,uniform:6),"closest "+j);
                Check((actual.Candidate!=null)==closest.h.HasValue,"candidate");
                if(closest.h is {} h)Check(actual.Candidate==closest.e&&Math.Abs(actual.Span.Enter-h.Enter)<1e-9&&
                    Math.Abs(actual.Span.Exit-h.Exit)<1e-9,"interval");
                Check(v.Cast(World,ray,RayQuery.Any).Proof==(closest.h==null?expected:RayProof.Hit),"any");
                Check(v.Cast(World,ray,budget:0).Stop==QueryStop.WorkBudget,"budget");
                tested++;
            }
            var probe=new VoxelRay(new(-3,.125,.125),new(1,0,0),8);
            Check(v.Cast(World,probe,inspection:5).Stop==QueryStop.InspectionDepth,"depth");
            for(int axis=0;axis<3;axis++)foreach(int sign in new[]{1,-1}){
                var one=new Writer(policy);
                one.Replace(default,14,Occupied);
                var view=one.Publish();
                double q=1.0/2048,x=sign<0?1:-1;
                VoxelRay ray=new(new(axis==0?x:q,axis==1?x:q,axis==2?x:q),new(axis==0?sign:0,axis==1?sign:0,axis==2?sign:0),2);
                Check(view.Cast(World,ray).Span==Box(ray,default,1),"rotate");
                Check(view.Cast(World,ray with{MaxParameter=view.Cast(World,ray).Span.Enter}).Proof==RayProof.Miss,"limit");
            }
        }
        Log(new{kind="rayProofs",tested});
    }
}
