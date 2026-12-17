using Tuned;
using ChunkLab;
namespace Baseline;
static partial class Program
{
    static readonly string[] Factorial=["L2","E1","C","M1","M2","M3","M4"];
    static readonly int[] Sizes=[1,16,256,1024,4096,8192,16384,32768,65536];
    static GridPoint[] Sites(string scene,int n)
    {
        if(scene=="hot")return Enumerable.Range(0,1000000).Where(i=>Addressing.Bucket(new(i,0,0))==0)
            .Take(n).Select(i=>new GridPoint(16L*i,0,0)).ToArray();
        return Enumerable.Range(0,n).Select(i=>scene switch {
            "terrain"=>new GridPoint((i%32-16)*16,(i%5-2)*16,(i/32-8)*16),
            "cluster"=>new GridPoint(i%8*16-64,i/8%8*16-64,i/64*16-64),
            _=>new GridPoint(16*i,0,0)
        }).ToArray();
    }
    static void Reads(string scene,string m,string op,Observation v,GridPoint[] ps)
    {
        long Run(){
            long n=0;
            if(v.N!=null){foreach(var p in ps)n+=(int)v.N.GetCell(p);}
            else if(v.R!=null){foreach(var p in ps)n+=(int)v.R.GetCell(p);}
            else if(v.Path!=null){foreach(var p in ps)n+=(int)v.Path.GetCell(p);}
            else {foreach(var p in ps)n+=(int)v.Chunks!.GetCell(p);}
            return n;
        }
        Timed(scene,m,op,ps.Length,Run,true);
    }
    static void Matrix(bool large)
    {
        var fixtures=Sizes.Where(n=>(n>=8192)==large).Select(n=>("sites"+n,n)).ToList();
        if(!large)fixtures.AddRange([("terrain",512),("cluster",512),("hot",256)]);
        foreach(var (scene,count) in fixtures)
        foreach(string m in Factorial){
            var ps=Sites(scene,count);
            Owner Build(){
                var w=new Owner(m);
                foreach(var p in ps)w.Set(p,Occupied);
                w.Read(true);return w;
            }
            var s=Build();var v=s.Read();
            Check(ps.Length==count&&ps.All(p=>v.GetCell(p)==Occupied),scene+m);
            var rng=new Random(71623);
            var sample=Enumerable.Range(0,512).Select(_=>ps[rng.Next(count)]).ToArray();
            Reads(scene,m,"lookup",v,sample);
            if(count is 256 or 512 or 65536){
                Reads(scene,m,"absent",v,sample.Select(p=>p with {Y=8192}).ToArray());
                Reads(scene,m,"repeatKey",v,Enumerable.Repeat(ps[0],512).ToArray());
                Timed(scene,m,"build",1,()=>Build().Read().Revision,true);
            }
            var key=ps[0] with {X=ps[0].X+2};
            bool fill=false;
            long Change(){
                s.Set(key,(fill=!fill)?Occupied:Empty);
                return s.Read(true).Revision;
            }
            Change();
            Check(s.Read().GetCell(key)==Occupied&&v.GetCell(key)==Empty,"held");
            int[] populations=Enumerable.Range(0,256).Select(i=>v.N?.Population(i)??v.R?.Population(i)??
                v.Path?.Table[i]?.Length??v.Chunks?.Table[i]?.Count??0).ToArray();
            int copied=s.Custom?.Copied??s.N?.Copied??s.R?.Copied??s.Path!.Last.Copied;
            bool dict=m is "M1" or "M3" or "L2" or "E1";
            int stride=(dict?36:24)+(m is "L2" or "E1" or "M1" or "M4"?24:32);
            double avgTests=populations.Sum(n=>Enumerable.Range(1,n).Sum(i=>1+BitOperations.Log2((uint)i)))/(double)count;
            Log(new{kind="partition",scene,m,count,max=populations.Max(),mean=populations.Average(),populations,
                avgBinary=dict?(double?)null:avgTests,copied,stride,logicalBytes=copied*stride,slots=s.Slots,account=Details(v)});
            Timed(scene,m,"change",1,Change,true);
            if(count==256){
                bool stream=false;
                Timed(scene,m,"stream",1,()=>{
                    stream=!stream;
                    for(int i=0;i<128;i++)s.Set(new(i*16,4096,0),stream?Occupied:Empty);
                    return s.Read(true).Revision;
                },true);
            }
        }
        if(large)return;
        foreach(string m in Factorial)
        foreach(string shape in new[]{"checker","brick64","spread64","mixed","hole"}){
            var map=Pattern(shape);var s=Load(m,map);
            var v=s.Read();
            for(int i=0;i<4096;i++)Check(v.GetCell(Cell(i))==map[i],"payload "+m+shape);
            Reads(shape,m,"point",v,Positions("checker"));
        }
    }
}
