using Spatial.Next;
using static Spatial.Next.PointOccupancy;
using System.Runtime.CompilerServices;

// Same statically bound consumer in each isolated assembly. Reflection is used only to create delegates.
public sealed class Work
{
    readonly OccupancyWorld world;
    readonly GridPoint[] points;
    readonly string op;
    readonly int demand;
    readonly GridBounds area;
    readonly OccupancyView[] ring;
    readonly GridPoint[] output=new GridPoint[64];
    readonly OccupancyView.Local local;
    readonly VoxelRay ray;
    readonly int batch;
    readonly bool shuffled;
    public Work(string spec)
    {
        var f=spec.Split('/');
        op=f[0];
        int n=int.Parse(f[1]);
        string shape=f[2];
        points=Layouts.Make(shape,n).Select(Layouts.Cell).ToArray();
        demand=int.Parse(f[3]);batch=int.Parse(f[4]);
        ring=new OccupancyView[int.Parse(f[5])];
        shuffled=f[6]=="random";
        world=new(Enum.Parse<Travel>(f[7]));
        var p=points[0];
        if(op!="build"){
            foreach(var k in points)world.Set(k,Occupied);
            if(op=="late")world.Set(p,Empty);
            if(op=="gap")world.Set(p,Nonresident);
            if(op=="dense")world.Replace(p,16,Occupied);
            world.Publish();
        }
        local=world.Acquire().Resolve(p);
        long extent=op=="extent"?demand:1L<<44;
        area=new(new(-extent,-extent,-extent),new(extent,extent,extent));
        ray=op switch{
            "empty"=>new(new(.5,7.5,-1024),new(0,0,1),2048),
            "late"=>new(new(.5,.5,-1024),new(0,0,1),2048),
            _=>new(new(p.X+.5,p.Y+.5,p.Z-2),new(0,0,1),8)
        };
    }
    long Probe(OccupancyView v,int j){
        int k=(shuffled?j*7919:j)&(points.Length-1);
        var p=points[k];
        switch(op){
            case "hit": return v.Find(p.Root).Count;
            case "miss": return v.Find(new(p.X>>4,123456789,p.Z>>4)).Count;
            case "point": return (int)v.GetCell(p);
            case "mask":return (long)v.Mask(p).bits;
            case "seam":return (long)v.Mask(new(p.X-1,p.Y-1,p.Z-1)).bits;
            case "class":return (int)v.Classify(p).Occupancy;
            case "region":return v.Count(p).Count;
            case "copy":return v.Copy(p,output).Written;
            case "local":return (int)local.GetCell(points[0]);
            case "entries":long total=0;foreach(var r in v.Entries())total+=r.Value.Count;return total;
            case "voxel":return Tunnel.Run(0);
            case "build":
                var w=new OccupancyWorld();
                foreach(var a in points)w.Set(a,Occupied);
                return w.Publish().Revision;
            default:
                var hit=v.Cast(area,ray);
                return (int)hit.Proof*7+(int)hit.Stop;
        }
    }
    long Edit(int j){
        int k=(j>>1)&(points.Length-1);
        var p=points[op switch{
            "scatter"=>k*7919&(points.Length-1),
            "terrain"=>k,
            "alternate"=>k%2*(points.Length-1),
            "excavate"=>k%64,
            _=>0
        }];
        bool add=(j&1)==0;
        if(op=="stream"){
            var remote=new GridPoint(p.X+123456,p.Y+10000,p.Z);
            world.Set(remote,add?Occupied:Empty);
            world.Set(p,add?Empty:Occupied);
        }else if(op=="door"||op=="excavate"){
            world.Replace(p with {X=p.X+4},4,add?Occupied:Empty);
        }else if(op=="retire")world.Set(p,add?Empty:Occupied);
        else for(int i=0;i<batch;i++){
            var key=i==0?p:points[(i*7919)&(points.Length-1)];
            world.Set(key with {X=key.X+1},add?Occupied:Empty);
        }
        world.Publish();
        var view=world.Acquire();
        long sum=(int)view.GetCell(p with {X=p.X+1});
        if(ring.Length>0){
            int s=j%ring.Length;
            ring[s]=view;
            // Independent held reader. Full even blocks leave a deterministic ring.
            sum+=(int)ring[s^1].GetCell(points[0]);
        }
        for(int i=0;i<demand;i++){
            var key=points[(i*7919+j*31)&(points.Length-1)];
            sum+=op=="material"?(long)view.Mask(key).bits:(int)view.GetCell(key);
        }
        return sum;
    }
    // Every invocation starts in the same logical state. Edit blocks always end with their inverse.
    public long Run(int units){
        long sum=0;
        if(batch>0){
            for(int i=0;i<units;i++)sum+=Edit(i);
        }else{
            var v=world.Acquire();
            for(int i=0;i<units;i++)sum+=Probe(v,i);
        }
        return sum;
    }
    public static Func<int,long> Make(string spec){
        var task=new Work(spec);
        Array.Fill(task.ring,task.world.Acquire());
        return task.Run;
    }
}
