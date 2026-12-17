using ChunkLab;
using Tuned;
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
    static IEnumerable<GridPoint> Cube(GridPoint p,int n){
        for(int z=0;z<n;z++)for(int y=0;y<n;y++)for(int x=0;x<n;x++)yield return new(p.X+x,p.Y+y,p.Z+z);
    }
    static void QueryJobs()
    {
        Masks();
        foreach(var shape in Cases)
        foreach(string m in new[]{"C","L2","Cells"}){
            var map=Pattern(shape);
            var v=Load(m,map).Read();
            var ps=Positions("checker");
            Reads(shape,m,"point",v,ps);
            if(m=="Cells")continue;
            Timed(shape,m,"class8",1,()=>(int)(v.Path?.Classify(default,8)??v.Chunks!.Classify(default,8)).Occupancy,true);
            if(shape is not ("checker" or "dense" or "mixed" or "brick64" or "spread64" or "full" or "random64"))continue;
            Timed(shape,m,"class4",1,()=>(int)(v.Path?.Classify(default,4)??v.Chunks!.Classify(default,4)).Occupancy,true);
            var expected=Cube(default,8).Where(p=>map[StorageFixture.Local(p)]==Occupied).ToArray();
            var c=v.Path;
            if(c!=null){
                Check(c.Count(default,8).Count==expected.Length,"quantity");
                Timed(shape,m,"presence",1,()=>(int)c.Presence(default,8),true);
                Timed(shape,m,"count",1,()=>c.Count(default,8).Count,true);
            }
            foreach(int n in new[]{0,1,4,8,16,32,64,512}){
                var dst=new GridPoint[n];
                void Prefix(string model,Func<OccupiedCells> copy){
                    var a=copy();
                    Check(a.Written==Math.Min(n,expected.Length)&&(a.Stop==OccupancyRegionStop.OutputCapacity)==(expected.Length>n),"length");
                    if(model=="Physical"){
                        Check(dst.Take(a.Written).Distinct().Count()==a.Written&&dst.Take(a.Written).All(expected.Contains),"physical");
                    }else Check(expected.Take(n).SequenceEqual(dst.Take(a.Written)),"prefix");
                    if(c!=null&&model=="Tile")Check(a==c.Copy(default,new GridPoint[n]),"gap prefix");
                    Timed(shape,model,"copy"+n,1,()=>copy().Written,true);
                }
                if(c==null)Prefix(m,()=>v.Chunks!.Copy(default,dst));
                else{
                    Prefix(m,()=>c.Copy(default,dst));
                    Prefix("Tile",()=>c.Octant(default,dst));
                    Prefix("Physical",()=>c.Octant(default,dst,true));
                }
            }
        }
        var a=new Owner("C");var b=new Owner("L2");
        foreach(var p in Cube(default,16).Where(p=>(p.X+p.Y+p.Z)%2==0))
        for(int x=-16;x<16;x++){
            var pos=p with {X=x*16+p.X};a.Set(pos,Occupied);b.Set(pos,Occupied);
        }
        var cview=a.Read(true).Path!;
        var lview=b.Read(true).Chunks!;
        foreach(string scene in new[]{"checker","world","moving","near","repeat","sequential"}){
            var ps=Positions(scene);
            foreach(var p in ps)Check(cview.ReadDense(p)==lview.GetCell(p),"fast point");
            Timed(scene,"C","integrated",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)cview.GetCell(p);return n;},true);
            Timed(scene,"Dense","integrated",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)cview.ReadDense(p);return n;},true);
            Timed(scene,"L2","integrated",ps.Length,()=>{long n=0;foreach(var p in ps)n+=(int)lview.GetCell(p);return n;},true);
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
