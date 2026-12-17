using ChunkLab;
namespace Baseline;
static partial class Program
{
    static void Rays()
    {
        foreach(string shape in new[]{"checker","tunnel","isolated","unknown","full"})
        {
            var map=new Dictionary<GridPoint,PointOccupancy>();
            var data=Map(shape switch{"unknown"=>"single","tunnel"=>"full",_=>shape});
            for(int i=0;i<4096;i++){
                var p=Cell(i);
                if(shape=="tunnel"&&p.Y==7&&p.Z==7)continue;
                if(data[i]==Occupied)map[p]=Occupied;
            }
            if(shape=="unknown"){map[new(2,7,7)]=Nonresident;map[new(14,7,7)]=Occupied;}
            var random=new Random(71623);
            var rays=Enumerable.Range(0,128).Select(i=>new VoxelRay(new(-.5,random.Next(16)+.5,random.Next(16)+.5),
                new(1,random.NextDouble()-.5,random.NextDouble()-.5),20)).ToArray();
            foreach(var m in Layouts)
            {
                var w=new ChunkWriter(Order(m));
                foreach(var pair in map)w.Set(pair.Key,pair.Value);
                var v=w.Publish();
                void Lane(string op,VoxelRay[] items)
                {
                    foreach(var ray in items)Match(v.Cast(Bounds,ray),Oracle(map,ray),shape+op);
                    Timed(shape,m,op,items.Length,()=>{
                        long sum=0;
                        foreach(var r in items){var h=v.Cast(Bounds,r);sum+=(int)h.Proof+(h.Candidate?.Cell.X??0);}
                        return sum;
                    },m=="L0");
                }
                Lane("random",rays);
                Lane("X",[new(new(0,7.5,7.5),new(1,0,0),16)]);
                if(shape is not ("checker" or "isolated"))continue;
                foreach(var (op,d) in new (string,DomainPoint)[]{("Y",new(0,1,0)),("Z",new(0,0,1)),
                    ("negX",new(-1,0,0)),("negY",new(0,-1,0)),("negZ",new(0,0,-1)),("diagonal",new(1,0,1)),
                    ("corner",new(1,1,1)),("oblique",new(1,.005,.125))})
                    Lane(op,[new(new(7.5,7.5,7.5),d,16)]);
            }
        }
        foreach(var m in Layouts)
        foreach(var mode in Enum.GetValues<Travel>())
        foreach(int d in new[]{4096,1048576})
        foreach(bool approach in new[]{true,false})
        {
            var w=new ChunkWriter(Order(m),mode);
            if(!approach)w.Set(new(0,1,0),Occupied);
            w.Set(new(d,0,0),Occupied);
            var v=w.Publish();
            var ray=new VoxelRay(new(0,.5,.5),new(1,0,0),d+1);
            Match(v.Cast(Bounds,ray),new(RayProof.Hit,QueryStop.Complete,new(new(d,0,0),new(d,d+1))),"far");
            Timed((approach?"approach":"gap")+d,m,mode.ToString(),1,()=>v.Cast(Bounds,ray).Candidate!.Value.Cell.X,m=="L0");
        }
    }
}
