using Spatial.Next;
using static Scene;
using static Study;
using static Spatial.Next.PointOccupancy;

static class Geometry
{
    public static void Validate(){
        foreach(var id in new[]{"W4","W8","W16","W32","W64","W128","W256","Parent","Logical"}){
            int finite=0,tests=0;
            foreach(long o in new[]{0L,1L<<42,-(1L<<42),GridPoint.Limit-65536,-GridPoint.Limit+65536}){
                var w=World(id);var control=World("Coarse");
                Dictionary<GridPoint,PointOccupancy> map=new();
                foreach(long dx in new[]{-16384L,-4096,-1024,-64,-16,0,16,64,1024,4096,16384}){
                    var k=new GridPoint((o+dx)/16,0,0);
                    var s=dx is -4096 or 1024?Nonresident:Occupied;
                    w.Set(Cell(k),s);control.Set(Cell(k),s);map[k]=s;
                }
                var view=w.Publish();var baseline=control.Publish();Verify(view,map,w);
                foreach(int sign in new[]{1,-1})foreach(double y in new[]{0,.5,-double.Epsilon,1,15.5})
                foreach(int x in new[]{-24000,-8200,-4100,-4095,-1030,-66,-12,0,34,257,2000,8200,20000}){
                    double origin=o+x+.5;
                    VoxelRay ray=new(new(origin,y,.5),new(sign,-0d,0),42000);
                    // Independent one-dimensional intersections with the actual occupied unit cells.
                    foreach(var kind in Enum.GetValues<RayQuery>()){
                        RayResult truth=default;bool gap=false;
                        if(y>=0&&y<1){
                            foreach(var kv in map.OrderBy(kv=>sign*kv.Key.X)){
                                var p=Cell(kv.Key);
                                double t=(p.X-origin+(sign<0?1:0))*sign;
                                if(t+1<=0||t>=42000)continue;
                                if(kv.Value==Nonresident){gap=true;truth=new(RayProof.Unresolved,QueryStop.Nonresident);continue;}
                                truth=kind==RayQuery.Any?new(RayProof.Hit,QueryStop.Complete):
                                    new(gap?RayProof.Unresolved:RayProof.Hit,gap?QueryStop.Nonresident:QueryStop.Complete,
                                        new(p,new(Math.Max(0,t),Math.Min(42000,t+1))));
                                break;
                            }
                        }
                        Require(view.Cast(All,ray,kind)==truth&&baseline.Cast(All,ray,kind)==truth,"geometric "+id);
                        tests++;
                        foreach(int budget in new[]{0,1,2,3,5,8,16,32,64,127,256}){
                            if(view.Cast(All,ray,kind,budget)!=baseline.Cast(All,ray,kind,budget))finite++;
                        }
                    }
                }
            }
            var edges=World(id);
            var end=GridPoint.Limit/16;
            edges.Set(new(-GridPoint.Limit,0,0),Nonresident);
            edges.Set(new(GridPoint.Limit-16,0,0),Occupied);
            Verify(edges.Publish(),new(){[new(-end,0,0)]=Nonresident,[new(end-1,0,0)]=Occupied},edges);
            foreach(var scene in new[]{"dense","late","partial","gap","miss"}){
                var a=Corridor(id,24,scene).world.Acquire();
                var b=Corridor("Clip",24,scene).world.Acquire();
                var rng=new Random(981);
                for(int j=0;j<128;j++){
                    VoxelRay r=new(new(.5,.5,.5),new(1,rng.NextDouble()/1000,0),30000);
                    Require(a.Cast(All,r)==b.Cast(All,r),"oblique "+id);tests++;
                }
            }
            if(id is "W64" or "Logical")Require(finite==0,"finite");
            Console.WriteLine($"GEOMETRY {id} {tests} exact, {finite} of 14300 finite differences");
        }
    }
}
