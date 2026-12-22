using Spatial.Next;
using static Study;
using static Spatial.Next.PointOccupancy;
using static Scene;

public sealed class Workload
{
    readonly OccupancyWorld world;
    readonly string op,variant;
    readonly GridPoint[] points=[];
    readonly VoxelRay[] rays=[];
    readonly GridPoint p;
    readonly int demand;
    int cursor;
    static string Policy(string id)=>id is "Direct" or "Clip" or "Parent" or "Logical"||id.StartsWith('W')?id:"Coarse";
    public static Func<int,long> Make(string spec){
        var f=spec.Split('/');
        string op=f[1],mode=Policy(f[0]);
        if(op is "retire" or "axis" or "perRoot" or "perStrip" or "diagonal" or "follow" or "voxel")
            return Work.Make($"{op}/{f[2]}/0/{mode}");
        return new Workload(f,mode).Run;
    }
    Workload(string[] f,string mode){
        variant=mode;op=f[1];
        int n=int.Parse(f[2]);demand=int.Parse(f[3]);
        if(op is "near" or "early" or "late" or "outside" or "exterior" or "miss" or "gap" or "dense" or "partial" or "random"){
            var c=Corridor(mode,n,op);
            world=c.world;rays=[c.ray];
            if(op=="random"){
                var rng=new Random(34584);
                rays=Enumerable.Range(0,128).Select(i=>new VoxelRay(new(.5,.5,.5),new(1,rng.NextDouble()*60/(1024*n),0),1024*n+16)).ToArray();
            }
            return;
        }
        world=World(mode);
        var shape=op switch{
            "sparse" or "packed" or "shared" or "collision" or "remote"=>op,
            "sheetBuild"=>"sheet","burst" or "many" or "bulkContent"=>"neighbors",
            _=>"isolated"};
        points=Keys(shape,n).Select(Cell).ToArray();
        if(op=="shuffle")new Random(7819).Shuffle(points);
        if(op is "mixed" or "stable" or "variable"){
            for(int i=0;i<points.Length;i++)points[i]=points[i] with {Y=1024,Z=1024};
            world.Set(new(0,64,0),Occupied);
            world.Set(new(8192,0,0),Occupied);
            rays=[Along(.5,8200),Along(0,8200,2.5),Along(-1024,9216),Along(8192,8)];
        }
        p=points[op=="sparse"?0:op=="remote"?32:n/2];
        if(op is "build" or "sheetBuild")return;
        world.SetCells(points,Occupied);
        if(op=="stable")world.Set(p with {X=p.X+16},Occupied);
        world.Publish();
    }
    static int Observe(OccupancyView view,VoxelRay r){
        var hit=view.Cast(All,r);
        return (int)hit.Proof*7+(int)hit.Stop+(int)hit.EarlierGap*19+(hit.Candidate?.Cell.X is long x?(int)(x&1023):0);
    }
    long Run(int units){
        long sum=0;
        if(op is "build" or "sheetBuild"){
            var w=World(variant);w.SetCells(points,Occupied);
            w.Publish();return (int)w.Acquire().GetCell(p);
        }
        if(points.Length==0){
            var v=world.Acquire();
            for(int j=0;j<units;j++)sum+=Observe(v,rays[j&(rays.Length-1)]);
            return sum;
        }
        if(op is "sweep" or "advance" or "hot" or "shuffle" or "lookup"){
            var v=world.Acquire();
            for(int i=0;i<units;i++){
                int k=(op=="hot"?cursor+(i%4)*points.Length/4+i/4%128:cursor+i)&(points.Length-1);
                sum+=op=="lookup"?(v.Has(Space.Group(points[k].Root))?1:0):(int)v.GetCell(points[k]);
            }
            cursor=(cursor+(op=="hot"?128:units))&(points.Length-1);
            return sum;
        }
        for(int j=0;j<units;j++){
            bool remove=(j&1)==0;
            var value=remove?Empty:Occupied;
            switch(op){
                case "noop":world.Set(p,Empty);world.Set(p,Occupied);break;
                case "content":world.Set(p with {X=p.X+1},remove?Occupied:Empty);break;
                case "coverage":world.Set(p,remove?Nonresident:Occupied);break;
                case "swap":world.Set(p,value);world.Set(p with {X=p.X+16},remove?Occupied:Empty);break;
                case "many":case "burst":case "bulkContent":
                    for(int i=0;i<demand;i++){
                        var point=points[(i*7919+33)&(points.Length-1)];
                        world.Set(point,op=="bulkContent"&&remove?Nonresident:value);
                        if(op=="many")world.Set(point with {X=point.X+16},remove?Occupied:Empty);
                    }
                    break;
                default:world.Set(p,value);break;
            }
            world.Publish();var view=world.Acquire();
            sum+=(int)view.GetCell(p);
            if(rays.Length>0)for(int i=0;i<demand;i++)sum+=Observe(view,rays[op=="variable"?i&3:0]);
        }
        return sum;
    }
}
