using ChunkLab;
using Micro;
namespace Baseline;
static partial class Program
{
    static PointOccupancy[] Pattern(string s)
    {
        if(s=="mixed"){var map=Map("checker");map[0]=Nonresident;return map;}
        if(s is not ("two" or "eight" or "forest" or "line" or "random64" or "layer"))return Map(s);
        var rng=new Random(71623);
        var random=Enumerable.Range(0,4096).OrderBy(_=>rng.Next()).Take(64).ToHashSet();
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            return (s switch{
                "two"=>x<8&&y<4&&z<2,"eight"=>x<8&&y<8&&z%4==0&&z<8&&x%4<2,
                "line"=>x<2&&z<2,"layer"=>x<8&&y==5&&z<8,"random64"=>random.Contains(i),
                _=>x%5==2&&z%5==2&&y<12||y>=9&&y<13&&x%5!=0&&z%5!=0&&rng.Next(3)!=0
            })?Occupied:Empty;
        }).ToArray();
    }
    static readonly string[] Cases=["empty","full","gap","single","hole","brick64","two","eight","spread64","wall64",
        "line","layer","random64","door","room","bands","columns","dense","checker","mixed","forest"];
    static void Queries()
    {
        var random=new Random(71623);
        var ps=Enumerable.Range(0,512).Select(_=>Cell(random.Next(4096))).ToArray();
        var blocks=Enumerable.Range(0,8).Select(i=>Grid.ResolveFinest(new((i&1)*8,(i&2)*4,(i&4)*2),1)).ToArray();
        foreach(var scene in Cases)
        foreach(var m in Variants.Concat(["A0","A1","A2","A3"])){
            if(scene=="mixed"&&m.StartsWith("A")&&m!="A3")continue;
            var map=Pattern(scene);
            var v=Load(m,map).Read();
            bool dup=m is "C" or "L2";
            foreach(var p in ps)Check(v.GetCell(p)==map[StorageFixture.Local(p)],"point "+scene+m);
            foreach(var a in blocks){
                var list=Cube(Grid.GetFinestBounds(a).Min,8).Select(p=>map[StorageFixture.Local(p)]).Distinct().ToArray();
                Check(v.Classify(a).Occupancy==(list.Contains(Nonresident)?RegionOccupancy.Unresolved:list.Length==2?
                    RegionOccupancy.Mixed:list[0]==Occupied?RegionOccupancy.Full:RegionOccupancy.Empty),"class "+scene+m);
            }
            Timed(scene,m,"points",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)v.GetCell(p);return n;},dup);
            Timed(scene,m,"class8",8,()=>{long n=0;foreach(var a in blocks)n+=(int)v.Classify(a).Occupancy;return n;},dup);
            if(v.Path==null&&v.Chunks==null)continue;
            if(v.Path!=null){
                var words=Cube(default,4).Select(p=>v.Path.Aligned(new(4*p.X,4*p.Y,4*p.Z)).OccupiedBits).ToArray();
                Log(new{kind="layout",scene,m,info=v.Path.Describe(default),full=words.Count(a=>a==ulong.MaxValue),
                    mixed=words.Count(a=>a!=0&&a!=ulong.MaxValue),storage=v.Path.Measure()});
            }
            if(scene is not("checker" or "brick64" or "spread64" or "mixed" or "hole" or "forest"))continue;
            Timed(scene,m,"class4",1,()=>(int)(v.Path?.Classify(default,4)??v.Chunks!.Classify(default,4)).Occupancy,dup);
            Timed(scene,m,"count8",1,()=>{
                if(v.Path!=null){var c=v.Path.Count(default,8);return c.Count+(c.Gap?512:0);}
                int n=0;bool gap=false;
                for(int i=0;i<8;i++){
                    var b=v.Chunks!.Mask(new(4*(i&1),2*(i&2),i&4));
                    n+=BitOperations.PopCount(b.bits);gap|=b.gaps!=0;
                }
                return n+(gap?512:0);
            },dup);
            Timed(scene,m,"presence8",1,()=>{
                if(v.Path!=null)return (int)v.Path.Presence(default,8);
                Span<GridPoint> one=stackalloc GridPoint[1];var a=v.Chunks!.Copy(default,one);
                return a.Written!=0?1:a.SawUnavailable?2:0;
            },dup);
            foreach(int n in new[]{16,512}){
                var buf=new GridPoint[n];
                Timed(scene,m,"copy"+n,1,()=>v.CopyOccupied(blocks[0],buf).Written,dup);
            }
        }
    }
    readonly struct FixedBrick(ChunkView v):IBrickSource
    {
        public Brick Aligned(GridPoint p){var a=v.Mask(p);return new(a.bits,~a.gaps);}
    }
    static void Masks()
    {
        foreach(var (scene,p) in new (string,GridPoint)[]{("aligned",default),("one",new(1,0,0)),("two",new(1,2,0)),
            ("three",new(1,2,3)),("seam",new(14,14,14)),("negative",new(-1,-1,-1)),("spread64",new(3,1,2)),("mixed",new(-1,-1,-1))})
        foreach(var m in Variants){
            var v=Load(m,Pattern(scene is "spread64" or "mixed"?scene:"checker")).Read();
            var truth=PointMask(v,p);
            void Bench(string op,Func<(ulong bits,ulong gaps)> get){
                Check(get()==truth,op+m);
                Timed(scene,m,op,1,()=>{var b=get();return (long)(b.bits^~b.gaps);},true);
            }
            Bench("direct",()=>Direct(v,p));
            Bench("points64",()=>PointMask(v,p));
            if(m=="L2")Bench("assembled",()=>{
                var b=View.Assemble(new FixedBrick(v.Chunks!),p);return(b.OccupiedBits,~b.KnownBits);
            });
        }
    }
}
