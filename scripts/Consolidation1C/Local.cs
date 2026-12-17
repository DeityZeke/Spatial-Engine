using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly string[] Extra=["single","brick64","spread64","wall64","room","door"];
    static PointOccupancy[] Map(string scene)
    {
        if(!Extra.Contains(scene))return Truth(scene);
        return Enumerable.Range(0,4096).Select(i=>{
            var (x,y,z)=Cell(i);
            bool wall=x is 0 or 15||y is 0 or 15||z is 0 or 15;
            bool hit=scene switch{
                "single"=>i==0,"brick64"=>x<4&&y<4&&z<4,"spread64"=>(x|y|z)%4==0,
                "wall64"=>x<8&&y<8&&z==0,"room"=>wall,
                _=>wall&&!(x==0&&z==7&&y is >=1 and <5)};
            return hit?Occupied:Empty;
        }).ToArray();
    }
    static void Timed(string scene,string m,string op,int n,Func<long> fn,bool duplicate,Action? reset=null)
    {
        Add(scene,m,op,n,fn,reset);
        if(duplicate)Add(scene,m+"-dup",op,n,fn,reset);
    }
    static readonly int[] Samples=Enumerable.Range(0,4096).OrderBy(_=>0).ToArray();
    static void Local(bool threshold)
    {
        var rng=new Random(71623);
        rng.Shuffle(Samples);
        var points=Samples.Take(1024).Select(Cell).ToArray();
        var regions=Enumerable.Range(0,8).Select(i=>Grid.ResolveFinest(new((i&1)*8,(i&2)*4,(i&4)*2),1)).ToArray();
        foreach(string scene in threshold?Counts.Select(i=>"n"+i):Shapes.Except(["inherited"]).Concat(Extra))
        {
            var map=threshold?new PointOccupancy[4096]:Map(scene);
            if(threshold)foreach(int i in Samples.Take(int.Parse(scene.AsSpan(1))))map[i]=Occupied;
            foreach(string m in threshold?new[]{"C0","C1","C2"}:All)
            {
                var owner=Load(m,map);
                var view=owner.Read();
                for(int i=0;i<4096;i++)Check(view.GetCell(Cell(i))==map[i],scene+m);
                bool dup=threshold?m=="C0"&&scene is "n255" or "n256" or "n4095":
                    m is "A3" or "C0" or "C1" && scene is "checker" or "single" or "hole" or "dense" or "full";
                Timed(scene,m,"points",points.Length,()=>{
                    long sum=0;foreach(var p in points)sum+=(int)view.GetCell(p);return sum;
                },dup);
                if(threshold)
                {
                    var b=view.Chunks!.Find(default);
                    Log(new{kind="shape",scene,m,state=b.Kind,b.Bytes,b.Count,b.Exceptions});
                    continue;
                }
                foreach(var a in regions)
                {
                    var p=Grid.GetFinestBounds(a).Min;
                    int n=0;bool unknown=false;
                    for(int j=0;j<512;j++){
                        var x=map[Block.Index(new(p.X+j%8,p.Y+j/8%8,p.Z+j/64))];
                        if(x==Occupied)n++;
                        unknown|=x==Nonresident;
                    }
                    Check(view.Classify(a).Occupancy==(unknown?RegionOccupancy.Unresolved:n==0?RegionOccupancy.Empty:
                        n==512?RegionOccupancy.Full:RegionOccupancy.Mixed),scene+m+" class");
                }
                Timed(scene,m,"class8",8,()=>{
                    long sum=0;foreach(var a in regions)sum+=(int)view.Classify(a).Occupancy;return sum;
                },dup);
                if(scene is "single" or "hole" or "checker" or "dense" or "brick64" or "spread64" or "wall64")
                {
                    bool flag=map[0]==Occupied;
                    Timed(scene,m,"toggle",1,()=>{owner.Set(default,(flag=!flag)?Occupied:Empty);return owner.Read(true).Revision;},dup);
                }
            }
        }
        if(threshold)return;
        var fixture=StorageFixture.Parse("c1");
        var keys=Enumerable.Range(0,fixture.Locations).Select(i=>StorageFixture.Cell(fixture.Key(i),0)).ToArray();
        var words=new ulong[64];
        for(int i=0;i<keys.Length;i++){
            fixture.Fill(i,words);
            int w=Array.FindIndex(words,b=>b!=0);
            keys[i]=StorageFixture.Cell(fixture.Key(i),w*64+BitOperations.TrailingZeroCount(words[w]));
        }
        var frozen=new FrozenChunks(fixture);
        Check(keys.All(frozen.Point),"frozen");
        Timed("c1","A5","hits",keys.Length,()=>{long n=0;foreach(var p in keys)if(frozen.Point(p))n++;return n;},true);
        foreach(var m in All)
        {
            var s=new Owner(m);foreach(var p in keys)s.Set(p,Occupied);
            var v=s.Read(true);
            Check(keys.All(p=>v.GetCell(p)==Occupied),"c1");
            Add("c1",m,"hits",keys.Length,()=>{long n=0;foreach(var p in keys)if(v.GetCell(p)==Occupied)n++;return n;});
        }
    }

    static (ulong bits,ulong gaps) PointMask(Observation v,GridPoint p)
    {
        ulong b=0,g=0;
        for(int i=0;i<64;i++)
        {
            var q=v.GetCell(new(p.X+i%4,p.Y+i/4%4,p.Z+i/16));
            if(q==Occupied)b|=1UL<<i;
            if(q==Nonresident)g|=1UL<<i;
        }
        return (b,g);
    }
    // RoomHeat.MaterialMask acquisition, with explicit evidence in the diagnostic.
    static (ulong bits,ulong gaps) Classified(Observation v,GridPoint p)
    {
        var r=v.Chunks!=null?v.Chunks.Classify(p,4):v.Existing.Core.Classify(Grid.ResolveFinest(p,2));
        return r.Occupancy switch{RegionOccupancy.Full=>(ulong.MaxValue,0UL),RegionOccupancy.Empty=>(0UL,0UL),_=>PointMask(v,p)};
    }
    static void Masks()
    {
        foreach(var scene in new[]{"empty","full","gap","spread64","checker","cross"})
        foreach(var m in All.Except(["A4"]))
        {
            var map=Map(scene=="cross"?"checker":scene);
            var v=Load(m,map).Read();
            GridPoint p=scene=="cross"?new(14,14,14):default;
            var truth=PointMask(v,p);
            void Test(string op,Func<(ulong bits,ulong gaps)> mask)
            {
                Check(mask()==truth,m+op+scene);
                Timed(scene,m,op,1,()=>{var (b,g)=mask();return (long)(b^g);},op=="points64");
            }
            Test("points64",()=>PointMask(v,p));
            if(v.Chunks!=null)Test("direct",()=>v.Chunks.Mask(p));
            if(scene=="cross"||m=="A3")continue;
            Test("classThen",()=>Classified(v,p));
            if(m=="A1")continue;
            Test("copy",()=>{
                Span<GridPoint> cells=stackalloc GridPoint[64];
                var result=v.Chunks!=null?v.Chunks.Copy(p,cells,4):v.Existing.Core.CopyOccupied(Grid.ResolveFinest(p,2),cells);
                if(!result.IsExact)return PointMask(v,p);
                ulong mask=0;foreach(var q in cells[..result.Written])mask|=1UL<<(int)(q.X+4*q.Y+16*q.Z);
                return(mask,0UL);
            });
        }
    }
}
