namespace Baseline;

static partial class Program
{
    static readonly DomainLattice Grid=new(4,4,4,4);
    static GridPoint Cell(int i)=>new(i&15,(i>>4)&15,i>>8);
    static void MathCases()
    {
        foreach(string pattern in new[]{"sequential","coherent","random","far"})
        foreach(int depth in new[]{3,4})
        {
            var rng=new Random(71623);
            var grid=new DomainLattice(4,4,3,5);
            var q=grid.PrepareQuantization(depth);
            var points=Enumerable.Range(0,1024).Select(i=>{
                long v=pattern switch{"random"=>rng.Next(-65536,65536),"coherent"=>i%8-4,
                    "far"=>(i%2==0?1L:-1L)*(1L<<42)+i,_=>i-512};
                return new DomainPoint(v+.25,(i%8-4)*.5,i%16*2);
            }).ToArray();
            var ids=points.Select(p=>grid.Resolve(p,depth)).ToArray();
            var scene=pattern+depth;
            for(int i=0;i<1024;i++)
            {
                var id=ids[i];var p=points[i];
                Check(grid.GetCenter(id)==q.QuantizeToCenter(p)&&grid.Resolve(grid.GetCenter(id),depth)==id&&
                    grid.GetBounds(id).Min.X==Math.Floor(p.X/(1<<(4-depth)))*(1<<(4-depth)),scene);
            }
            void Loop(string name,Func<int,long> read)=>Add(scene,"math",name,1024,()=>{
                long r=0;for(int i=0;i<1024;i++)r+=read(i);return r;});
            Loop("resolve",i=>grid.Resolve(points[i],depth).Local.X);
            Loop("bounds",i=>(long)grid.GetBounds(ids[i]).Min.X);
            Loop("resolveCenter",i=>(long)grid.GetCenter(grid.Resolve(points[i],depth)).X);
            Loop("quantize",i=>(long)grid.QuantizeToCenter(points[i],depth).X);
            Loop("prepared",i=>(long)q.QuantizeToCenter(points[i]).X);
            Loop("parentChild",i=>grid.TryGetParent(ids[i],out var p)?grid.GetChild(p,3).Local.X:-1);
            Loop("neighbor",i=>{var a=grid.GetFinestBounds(ids[i]);return grid.ResolveFinest(a.Min with{X=a.Max.X},depth).Local.X;});
            Loop("mixedOverlap",i=>{grid.TryGetParent(ids[i],out var p);
                return WorkloadGeometry.Intersects(grid.GetFinestBounds(p),grid.GetFinestBounds(ids[(i+1)&1023]))?1:0;});
        }
    }
    static readonly string[] Models=["Compact","Lean","Uniform","published","octree","w1","w2"];
    static readonly string[] Shapes=["empty","full","gap","inherited","hole","isolated","cluster","detail",
        "distributed","bands","columns","plane","checker","random","dense"];
    static PointOccupancy[] Truth(string shape)
    {
        var rng=new Random(71623);
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            if(shape=="gap")return PointOccupancy.Nonresident;
            bool full=shape switch{
                "empty"=>false,"full" or "inherited"=>true,"hole"=>i!=0,"isolated"=>i%257==0,
                "cluster"=>x<3&&y<3&&z<3,"detail"=>x<4&&y<4&&z<4&&i%3==0,
                "distributed"=>x%8<4&&y%8<4&&z%8<4&&i%3==0,"bands"=>y%4<2,
                "columns"=>x%4==0&&z%4==0,"plane"=>z==7,"checker"=>(x+y+z)%2==0,
                "random"=>rng.Next(2)==0,"dense"=>rng.Next(8)!=0,_=>throw new ArgumentException()};
            return full?PointOccupancy.Occupied:PointOccupancy.Empty;
        }).ToArray();
    }
    sealed class Store
    {
        public readonly OccupancyWorld? world;
        public readonly SandboxChunks? chunks;
        public readonly HierarchicalBrickGrid? tree;
        public readonly WsvtWorld? wide;
        public Store(string model)
        {
            switch(model){
                case "published":case "mutable":chunks=new(model=="published");break;
                case "octree":tree=new(Grid,TreeLayout.Octree,true);break;
                case "w1":case "w2":wide=new(Grid,model=="w1"?WsvtLayout.Contiguous:WsvtLayout.Paged);break;
                default:world=new(Grid,Enum.Parse<OccupancyProfile>(model));break;
            }
        }
        public void Set(GridPoint p,bool fill)
        {
            if(world!=null)world.StageCell(p,fill);
            else if(chunks!=null)chunks.Set(p,fill?PointOccupancy.Occupied:PointOccupancy.Empty);
            else if(wide!=null)wide.StageCell(p,fill);
            else tree!.SetCell(p,fill);
        }
        public SandboxRead Read(bool publish=false)
        {
            if(world!=null)return publish?world.Publish():world.Acquire();
            if(chunks!=null)return new(publish?chunks.Publish():chunks.Acquire(),Grid,new(new(-8192,-8192,-8192),new(8192,8192,8192)));
            if(wide!=null)return new OccupancyView(publish?wide.Publish():wide.Acquire());
            return new OccupancyView(publish?tree!.Publish():tree!.Published);
        }
        public void Fill(string shape,PointOccupancy[] values)
        {
            if(shape=="gap"&&chunks==null)
            {
                for(int i=0;i<4096;i++){
                    var p=Cell(i);if(((p.X|p.Y|p.Z)&3)!=0)continue;
                    if(wide!=null)wide.StageWord(p,default);
                    else if(tree!=null)tree.SetNonresident(new(p.X>>2,p.Y>>2,p.Z>>2));
                    else world!.StageRegion(Grid.ResolveFinest(p,2),OccupancyAuthority.Unavailable);
                }
            }
            else if(shape=="inherited")world!.StageRegion(Grid.ResolveFinest(default,0),OccupancyAuthority.Occupied);
            else for(int i=0;i<values.Length;i++)
                if(values[i]==PointOccupancy.Nonresident)chunks!.Set(Cell(i),values[i]);
                else if(values[i]==PointOccupancy.Occupied)Set(Cell(i),true);
            Read(true);
        }
    }
    static IEnumerable<(string,string,PointOccupancy[])> Content()
    {
        foreach(string shape in Shapes)
        foreach(var m in Models)
            if(shape=="inherited"?m=="Uniform":m is not ("octree" or "w1" or "w2")||shape is "empty" or "gap" or "full" or "checker" or "random")
                yield return (shape,m,Truth(shape));
    }
    static void Queries()
    {
        var rnd=new Random(71623);
        var ps=Enumerable.Range(0,1024).Select(_=>Cell(rnd.Next(4096))).ToArray();
        var address=Grid.ResolveFinest(default,1);
        foreach(var (shape,m,truth) in Content())
        {
            var s=new Store(m);s.Fill(shape,truth);var view=s.Read();
            for(int i=0;i<4096;i++)Check(view.GetCell(Cell(i))==truth[i],m+shape);
            int count=Enumerable.Range(0,4096).Count(i=>Cell(i) is {X:<8,Y:<8,Z:<8}&&truth[i]==PointOccupancy.Occupied);
            var region=view.Classify(address);
            Check(region.Occupancy==(shape=="gap"?RegionOccupancy.Unresolved:count==0?RegionOccupancy.Empty:count==512?RegionOccupancy.Full:RegionOccupancy.Mixed),m+shape+" class");
            long Points(){long n=0;foreach(var p in ps)n+=(int)view.GetCell(p);return n;}
            Add(shape,m,"points",ps.Length,Points);
            if(shape=="checker"&&m is "Compact" or "published")Add(shape,m+"-dup","points",ps.Length,Points);
            Add(shape,m,"class8",1,()=>(int)view.Classify(address).Occupancy);
            if(shape is "checker" or "full" or "empty" or "gap" or "isolated")
            {
                Add(shape,m,"sequential",1024,()=>{long n=0;for(int i=0;i<1024;i++)n+=(int)view.GetCell(Cell(i));return n;});
                var buffer=new GridPoint[32];
                if(view.Chunks!=null||view.Core.SupportsRegionalCells)
                {
                    if(view.Chunks==null){
                        var n=view.Core.CountOccupied(address);
                        Check(n.KnownOccupied==(UInt128)count&&n.IsExact==(shape!="gap"),"count");
                        Add(shape,m,"count8",1,()=>(long)view.Core.CountOccupied(address).KnownOccupied);
                        Add(shape,m,"presence8",1,()=>view.Core.HasOccupied(address).Found?1:0);
                    }
                    if(view.Chunks==null||shape!="gap"){
                        Check(view.CopyOccupied(address,new GridPoint[512]).Written==count,"enumeration");
                        if(view.Chunks==null)Add(shape,m,"copy32",1,()=>view.CopyOccupied(address,buffer).Written);
                    }
                }
                foreach(var (id,ray) in new (string,VoxelRay)[]{
                    ("axis",new(new(-1,.5,.5),new(1,0,0),18)),("diagonal",new(new(-1,-1,-1),new(1,1,1),19)),
                    ("boundary",new(new(-1,0,0),new(1,0,0),18)),("long",new(new(-4096,.5,.5),new(1,0,0),4112))})
                {
                    var r=view.Cast(ray);
                    GridPoint? expected=Enumerable.Range(0,16).Select(x=>id=="diagonal"?new GridPoint(x,x,x):new GridPoint(x,0,0))
                        .Where(p=>truth[p.X+16*p.Y+256*p.Z]==PointOccupancy.Occupied).Cast<GridPoint?>().FirstOrDefault();
                    Check(r.Candidate?.Cell==expected,m+shape+id);
                    Add(shape,m,id,1,()=>view.Cast(ray).Candidate?.Cell.X??-1);
                    if(view.Chunks==null&&id=="axis")Add(shape,m,"any",1,()=>(int)view.Core.Cast(ray,RayQuery.Any).Proof);
                }
                if(m=="Uniform"&&shape!="gap"){
                    var snap=(UniformSnapshot)view.Core.Backing;
                    snap.FindNearestOccupied(default,out var n);
                    Check(n.Cell==(shape=="empty"?null:new GridPoint()),"nearest");
                    Add(shape,m,"nearest",1,()=>{snap.FindNearestOccupied(new(5,7,1),out var near);return near.Cell?.X??-1;});
                }
            }
        }
    }
}
