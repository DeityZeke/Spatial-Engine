using SpatialLab;
using SpatialLab.Downstream;
using SpatialLab.Flow;
using Spatial.Carrier;

namespace EF;

static partial class Study
{
    const int Side=11, PlaneSize=121, Cells=17*PlaneSize;
    static int Index(int x,int y,int z)=>x+5+(y+5)*Side+z*PlaneSize;

    static (double[] U,double[] W,BalancedFlux? Flux) Wind(WindScene scene,bool project)
    {
        double[] u=new double[Cells], w=new double[Cells];
        bool[] air=new bool[Cells];
        List<Face> faces=[];
        ResponsiveFlow ray=new(scene.Geometry,scene.Flow);
        for(int z=0;z<17;z++)
        for(int y=-5;y<=5;y++)
        for(int x=-5;x<=5;x++)
        {
            int i=Index(x,y,z);
            var cell=scene.Geometry.GetCell(scene.Box.Cell(x,y,z));
            if(cell==PointOccupancy.Occupied) continue;
            if(cell!=PointOccupancy.Empty) throw new InvalidDataException("missing wind cell");
            air[i]=true;
            if (!project)
            {
                var sample=ray.Sample(new(x+.5,y+.5,z+.5));
                if (!sample.Resolved) throw new InvalidDataException("unresolved ray");
                var velocity=scene.Box.Local(sample.Velocity);
                u[i]=velocity.X;
                w[i]=velocity.Z;
                continue;
            }
            if(x>-5 && air[i-1]) faces.Add(new(i-1,i,1,0));
            if(y>-5 && air[i-Side]) faces.Add(new(i-Side,i,1,0));
            if(z>0 && air[i-PlaneSize]) faces.Add(new(i-PlaneSize,i,1,1));
            if(z==0 || z==16)
            {
                faces.Add(new(i,-1,0,z==0?-1:1));
                w[i]=.5;
            }
        }
        if(!project) return (u,w,null);
        BalancedFlux flux=new(Cells,faces.ToArray());
        foreach(var f in flux.Faces)
        {
            if(f.B<0 || f.B-f.A==Side) continue;
            var field=f.B-f.A==1?u:w;
            field[f.A]+=f.Rate*.5;
            field[f.B]+=f.Rate*.5;
        }
        return (u,w,flux);
    }

    static void Obstacle()
    {
        using var log=Table("wind","scene,method,approach,outward,bypass,throat,rear,farRear,minAxial,reverseCells,faces,iterations,residual");
        using var map=Table("windMap","scene,method,x,z,u,w");
        var scene=WindScene.Wall(shut:true);
        void Wall(bool solid)
        {
            for(int y=-3;y<=3;y++)
            for(int x=-3;x<=3;x++) scene.Put(x,y,8,solid);
            scene.Publish();
        }
        foreach(string stage in new[]{"clear","block","gap","removed"})
        {
            if(stage=="gap") { scene.Put(0,0,8,false); scene.Publish(); }
            else Wall(stage=="block");
            foreach(int id in Order(2))
            {
                bool projected=id==1;
                string name=projected?"balance":"rays";
                var (u,w,flux)=Wind(scene,projected);
                double Axial(int x,int z)=>w[Index(x,0,z)];
                if(stage is "clear" or "removed")
                    Check(w.All(v=>Math.Abs(v-1)<1e-8) && u.All(v=>Math.Abs(v)<1e-8),"uniform");
                if(flux!=null)
                {
                    Check(flux.Residual<=1e-8,"wind balance");
                    for(int z=0;z<17;z++) Near(w.Skip(z*121).Take(121).Sum(),121,"plane throughput");
                    for(int z=0;z<17;z++)
                    for(int x=0;x<=5;x++) Near(u[Index(x,0,z)],-u[Index(-x,0,z)],"reflection");
                    if(stage=="block") Check(Axial(0,8)==0,"obstruction");
                }
                log.WriteLine($"{stage},{name},{Axial(2,7)},{u[Index(3,0,7)]},{Axial(4,8)},{Axial(0,8)},{Axial(2,9)},{Axial(2,14)},{w.Min()},{w.Count(v=>v< -1e-8)},{flux?.Faces.Length},{flux?.Iterations},{flux?.Residual}");
                for(int z=0;z<17;z++)
                for(int x=-5;x<=5;x++)
                    map.WriteLine($"{stage},{name},{x},{z},{u[Index(x,0,z)]:G7},{Axial(x,z):G7}");
                Bench($"F.{stage}.{name}",()=>Wind(scene,projected).W[Index(4,0,8)],1,11);
            }
        }
    }
}
