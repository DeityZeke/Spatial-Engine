using ChunkLab;
namespace Baseline;

static partial class Program
{
    static readonly string[] Orders=["L0","L0M","L1","L2","L3"];
    static PointOccupancy[] Data(string scene)
    {
        if(scene is "mixed" or "oneGap")
        {
            var map=Map(scene=="mixed"?"checker":"empty");
            map[0]=Nonresident;
            return map;
        }
        if(!scene.StartsWith('n'))return Map(scene);
        var a=new PointOccupancy[4096];
        for(int i=0;i<int.Parse(scene.AsSpan(1));i++)a[i*1571&4095]=Occupied;
        return a;
    }
    static void Points()
    {
        var random=new Random(71623);
        var shuffle=Enumerable.Range(0,4096).ToArray();
        random.Shuffle(shuffle);
        int walk=0;
        var directions=new[]{1,-1,16,-16,256,-256};
        foreach(string scene in new[]{"random","x","y","z","reverse","stationary","coherent","stencil","walk","mixedChunks","brick","boundary","sparse"})
        {
            var points=Enumerable.Range(0,1024).Select(i=>scene switch{
                "x"=>Cell(i),"y"=>new GridPoint(i/16%16,i%16,i/256),"z"=>new(i/16%16,i/256,i%16),
                "reverse"=>Cell(4095-i),"stationary"=>new(7,7,7),
                "coherent"=>new(i%16,(i/16)%16,(i/64)%16),
                "stencil"=>Cell(1911+directions[i%6]),
                "walk"=>Cell(walk=(walk+directions[random.Next(6)])&4095),
                "mixedChunks"=>new(i%32-16,i/32%16,i/512),
                "brick"=>new(i%4,i/4%4,i/16%4),"boundary"=>new(2+i%4,i/4%4,i/16%4),
                _=>Cell(shuffle[i])}).ToArray();
            foreach(var m in Layouts.Concat(["A1","A3"]))
            {
                var map=Map(scene=="sparse"?"spread64":"checker");
                var s=Load(m,map);
                if(scene=="mixedChunks")for(int i=0;i<4096;i++)if(map[i]==Occupied){
                    var q=Cell(i);s.Set(q with{X=q.X-16},Occupied);
                }
                var v=s.Read(true);
                foreach(var p in points)Check(v.GetCell(p)==map[StorageFixture.Local(p)],scene+m);
                Timed(scene,m,"points",points.Length,()=>{
                    long n=0;foreach(var p in points)n+=(int)v.GetCell(p);return n;
                },m=="L0"||m=="L2"&&scene is "random" or "coherent");
                if(scene!="random"||v.Chunks==null)continue;
                var order=Order(m);
                var ids=points.Select(p=>Address.Encode(order,p)).ToArray();
                var b=v.Chunks.Find(default);
                Timed(scene,m,"index",points.Length,()=>{
                    long n=0;foreach(var p in points)n+=Address.Encode(order,p);return n;
                },true);
                Timed(scene,m,"preindexed",points.Length,()=>{
                    long n=0;foreach(int i in ids)n+=(int)b.Point(i);return n;
                },m=="L0");
                if(m=="L3")Timed(scene,"table","index",points.Length,()=>{
                    long n=0;foreach(var p in points)n+=Address.Lookup(p);return n;
                },true);
            }
        }
    }

    // Diagnostic fallback for arbitrary shapes outside the aligned classification API.
    static RegionOccupancy Box(Observation v,GridPoint p,int dx,int dy,int dz)
    {
        int n=0;
        for(int z=0;z<dz;z++)for(int y=0;y<dy;y++)for(int x=0;x<dx;x++)
        {
            var state=v.GetCell(new(p.X+x,p.Y+y,p.Z+z));
            if(state==Nonresident)return RegionOccupancy.Unresolved;
            if(state==Occupied)n++;
        }
        return n==0?RegionOccupancy.Empty:n==dx*dy*dz?RegionOccupancy.Full:RegionOccupancy.Mixed;
    }
    static void Regions()
    {
        string[] scenes=["empty","full","single","hole","n2","n8","brick64","spread64","n128","n252","n255","n256",
            "checker","random","dense","plane","bands","columns","oneGap","mixed"];
        var regions=Enumerable.Range(0,8).Select(i=>Grid.ResolveFinest(new((i&1)*8,(i&2)*4,(i&4)*2),1)).ToArray();
        foreach(var scene in scenes)
        foreach(var m in Orders.Concat(["A3","L2all"]))
        {
            var owner=Load(m=="L2all"?"L2":m,Data(scene));
            var v=owner.Read();
            bool raw=m=="L2all";
            RegionResult Read(CellAddress a)=>raw?v.Chunks!.Inspect(Grid.GetFinestBounds(a).Min,8,false):v.Classify(a);
            foreach(var a in regions)
            {
                var p=Grid.GetFinestBounds(a).Min;
                var expected=Box(v,p,8,8,8);
                Check(Read(a).Occupancy==expected,scene+m+" regions");
                if(v.Chunks!=null)
                {
                    var work=new QueryWork();
                    Check(v.Chunks.Inspect(p,8,!raw,work).Occupancy==expected,"trace");
                    Log(new{kind="class",scene,m,p,work});
                }
            }
            Timed(scene,m,"class8",8,()=>{
                long sum=0;foreach(var a in regions)sum+=(int)Read(a).Occupancy;return sum;
            },m=="L0"||scene is "checker" or "spread64" or "single" or "mixed");
            if(m is "A3" or "L2all" || scene is not ("checker" or "spread64" or "mixed" or "full"))continue;
            foreach(int size in new[]{4,16})
                Timed(scene,m,"class"+size,1,()=>(int)v.Chunks!.Classify(default,size).Occupancy,m=="L0");
            if(m=="L0M")continue;
            Timed(scene,m,"count8",1,()=>{var a=Count(v,default,8);return a.n+(a.gap?512:0);},m=="L0");
            Timed(scene,m,"presence8",1,()=>{
                Span<GridPoint> buf=stackalloc GridPoint[1];
                var a=v.Chunks!.Copy(default,buf,8);return a.Written!=0?1:a.SawUnavailable?-1:0;
            },m=="L0");
            foreach(int n in new[]{16,512})
            {
                var dst=new GridPoint[n];
                Timed(scene,m,"copy"+n,1,()=>v.Chunks!.Copy(default,dst).Written,m=="L0");
            }
        }
        foreach(var m in Layouts)
        {
            var v=Load(m,Map("checker")).Read();
            foreach(var (id,p,x,y,z) in new (string,GridPoint,int,int,int)[]{
                ("two",default,2,2,2),("offset4",new(1,2,3),4,4,4),("offset8",new(1,2,3),8,8,8),
                ("crossX",new(14,0,0),8,8,8),("crossXY",new(14,14,0),8,8,8),("crossXYZ",new(14,14,14),8,8,8),
                ("thin",new(0,0,3),3,13,1),("slab",default,16,1,16),("column",default,1,16,1)})
            {
                Check(Box(v,p,x,y,z)==RegionOccupancy.Mixed,id);
                Timed(id,m,"fallback",1,()=>(int)Box(v,p,x,y,z),m=="L0");
            }
        }
    }

    static (ulong bits,ulong gaps) ViaCopy(Observation v,GridPoint p)
    {
        Span<GridPoint> cells=stackalloc GridPoint[64];
        var a=v.Chunks!=null?v.Chunks.Copy(p,cells,4):v.Existing.Core.CopyOccupied(Grid.ResolveFinest(p,2),cells);
        if(!a.IsExact)return PointMask(v,p);
        ulong mask=0;
        foreach(var q in cells[..a.Written])mask|=1UL<<(int)(q.X-p.X+4*(q.Y-p.Y)+16*(q.Z-p.Z));
        return(mask,0);
    }
    static (ulong bits,ulong gaps) Direct(Observation v,GridPoint p)
    {
        if(v.Chunks!=null)return v.Chunks.Mask(p);
        var brick=((BrickGridSnapshot)v.Existing.Core.Backing).GetBrick(BrickCoordinates.OfCell(p));
        return brick.Nonresident?(0UL,ulong.MaxValue):(Address.ToXyz(brick.Block.Mask),0UL);
    }
    static void MaskLanes()
    {
        foreach(var scene in new[]{"empty","single","hole","full","spread64","checker","mixed","gap","offset","crossX","crossXY","crossXYZ"})
        foreach(var m in Layouts.Concat(["A0","A1","A3"]))
        {
            if(scene=="mixed" && m is "A0" or "A1")continue;
            var p=scene switch{"offset"=>new GridPoint(3,1,2),"crossX"=>new(14,4,4),"crossXY"=>new(14,14,4),"crossXYZ"=>new(14,14,14),_=>default};
            var v=Load(m,Data(p==default?scene:"checker")).Read();
            var truth=PointMask(v,p);
            void Test(string op,Func<(ulong bits,ulong gaps)> read)
            {
                Check(read()==truth,"mask "+scene+m+op);
                Timed(scene,m,op,1,()=>{var a=read();return (long)(a.bits^~a.gaps);},
                    m=="L0"||scene=="checker"&&m is "L2" or "A1" or "A0");
            }
            Test("points64",()=>PointMask(v,p));
            if(v.Chunks!=null||m=="A1"&&p==default)Test("direct",()=>Direct(v,p));
            if(m=="A3"||p!=default)continue;
            Test("classThen",()=>Classified(v,p));
            if(m!="A1")Test("copy",()=>ViaCopy(v,p));
        }
    }
}
