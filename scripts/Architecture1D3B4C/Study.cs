using Spatial.Next;
using static Spatial.Next.PointOccupancy;
using static Scene;

static class Study
{
    public static OccupancyWorld World(string variant){
        var w=new OccupancyWorld(variant switch{"Direct"=>Travel.Direct,"Clip"=>Travel.Clip,_=>Travel.Coarse});
#if POLICY
        var initial=w.Acquire();
        if(variant.StartsWith("W"))initial.GroupShift=BitOperations.Log2(uint.Parse(variant[1..]));
        initial.Hierarchy=variant=="Parent"?1:variant=="Logical"?2:0;
#endif
        return w;
    }
    public static GridPoint[] Keys(string name,int n){
        if(name=="sparse"){
            var rng=new Random(5831);
            var points=new HashSet<GridPoint>{default};
            while(points.Count<n)points.Add(new(rng.Next(-5000,5001),rng.Next(-500,501),rng.Next(-5000,5001)));
            return points.ToArray();
        }
        int s=(int)Math.Sqrt(n);
        long x=0;
        GridPoint Bad(){
            GridPoint g;
            do{g=new(x++,0,0);}while(Space.Bin(g)!=0);
            return new(g.X*64,0,0);
        }
        return Enumerable.Range(0,n).Select(i=>name switch{
            "packed"=>new GridPoint(i%64,i/64%64,i/4096),
            "neighbors"=>new(64L*(i%64),64L*(i/64%64),64L*(i/4096)),
            "sheet"=>new(i/s,0,i%s),
            "offset"=>new(i/s-1,0,i%s-1),
            "column"=>new(0,i,0),
            "layers"=>new(i%64,i/64%2,i/128),
            "line"=>new(i,0,0),
            "diagonal"=>new(i*64L,-i*64L,i*64L),
            "collision"=>Bad(),
            "shared"=>new((i/2)*64L+(i&1),0,0),
            "distant"=>new(i*256L,0,0),
            "remote"=>i<64?new(i,0,0):new((1L<<38)+i*64L,1,1),
            _=>new(i*64L,0,0)
        }).ToArray();
    }
    public static readonly GridBounds All=new(new(-GridPoint.Limit,-GridPoint.Limit,-GridPoint.Limit),new(GridPoint.Limit,GridPoint.Limit,GridPoint.Limit));
    public static VoxelRay Along(double start,double length,double y=.5,double z=.5)=>new(new(start,y,z),new(1,0,0),length);
    public static (OccupancyWorld world,VoxelRay ray) Corridor(string variant,int groups,string scene){
        var w=World(variant);
        long x=1024L*groups;
        w.Set(new(0,64,0),Occupied);
        w.Set(new(x,0,0),Occupied);
        if(scene=="gap")w.Set(new(1024,0,0),Nonresident);
        if(scene=="early")w.Set(default,Occupied);
        if(scene is "dense" or "tunnel")for(int i=0;i<groups*64;i++)w.Set(new(16L*i,1,0),Occupied);
        if(scene=="partial")for(int i=0;i<groups;i+=3)w.Set(new(1024L*i,16,0),Occupied);
        if(scene=="near")w.Set(new(8,0,0),Occupied);
        w.Publish();
        return (w,scene switch{
            "outside"=>Along(-x-40,x),
            "exterior"=>Along(-x,x+40,64.5),
            "miss"=>Along(0,x+16,2.5),
            "near"=>Along(.5,12),
            _=>Along(.5,x+16)
        });
    }
    // Independent mathematical floor for the signed, half-open group ownership oracle.
    public static GridPoint Floor(GridPoint p,int shift){
        long Q(long x){long width=1L<<shift;return x<0?(x+1)/width-1:x/width;}
        return new(Q(p.X),Q(p.Y),Q(p.Z));
    }
    public static int Slots(OccupancyWorld w){
#if PRIVATE
        return w.counts?.Capacity??0;
#else
        return 0;
#endif
    }
    public static void Verify(OccupancyView v,Dictionary<GridPoint,PointOccupancy> keys,OccupancyWorld? writer=null){
        var counts=new Dictionary<GridPoint,int>();
        foreach(var (key,state) in keys){
            Require(v.GetCell(Cell(key))==state,"occupancy");
            var group=Floor(key,v.GroupShift);
            counts[group]=counts.GetValueOrDefault(group)+1;
        }
        Require(v.Entries().Count()==keys.Count&&v.Envelope==Oracle(keys.Keys),"roots");
        foreach(var (key,n) in counts){
            Require(v.Has(key),"missing group");
#if PRIVATE
            if(writer!=null)Require(writer.counts![key]==n,"count");
#elif ALT
            Require(v.Summary!.Find(key)==(ulong)n,"published count");
#else
            Require(v.Summary![key]==n,"original count");
#endif
        }
#if PRIVATE
        if(writer!=null)Require((writer.counts?.Count??0)==counts.Count,"orphan");
#endif
#if MASK
        var masks=new Dictionary<GridPoint,ulong>();
        foreach(var k in counts.Keys){
            var p=Floor(k,2);
            int bit=(int)(k.X-4*p.X+4*(k.Y-4*p.Y)+16*(k.Z-4*p.Z));
            masks[p]=masks.GetValueOrDefault(p)|(1UL<<bit);
        }
        Require((v.Summary?.Capacity??0)==masks.Count,"parent count");
        if(v.Summary!=null)foreach(var e in v.Summary.All())Require(e.Value!=0&&masks[e.Key]==e.Value,"mask");
#elif ALT && !SET
        Require((v.Summary?.Capacity??0)==counts.Count,"keys");
#else
        Require((v.Summary?.Count??0)==counts.Count,"groups");
#endif
    }
}
