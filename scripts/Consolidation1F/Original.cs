namespace Baseline;
static partial class Program
{
    // New contrasts only. Keep original E1 separate from the matched dictionary implementation.
    static readonly string[] Original=["E1","F1","F2"];
    static void CapabilityCost(){
        foreach(int n in new[]{256,4096,65536}){
            var old=new Tuned.Pair<Tuned.Nested>(true);
            var a=Roots("F1",n).Writer!.Acquire();
            var b=Roots("F2",n).Writer!.Acquire();
            var e=Roots("E1",n).Custom!.Acquire();
            for(int i=0;i<n;i++)old.Set(new(16*i,0,0),Occupied);
            var c=old.Publish();
            var rng=new Random(71623);
            var ps=Enumerable.Range(0,1024).Select(i=>new GridPoint(16*rng.Next(n),0,0)).ToArray();
            foreach(var op in new[]{"random","miss","coherent"}){
                var points=op switch{
                    "random"=>ps,"miss"=>ps.Select(p=>p with {Y=-16}).ToArray(),
                    _=>Enumerable.Range(0,1024).Select(i=>new GridPoint(i,0,0)).ToArray()};
                string scene="sites"+n;
                foreach(var p in points){
                    var truth=p.Y==0&&p.X%16==0?Occupied:Empty;
                    Check(c.GetCell(p)==truth&&e.GetCell(p)==truth&&a.GetCell(p)==truth&&b.GetCell(p)==truth,"native");
                }
                Timed(scene,"M4",op,1024,()=>{long s=0;foreach(var p in points)s+=(int)c.GetCell(p);return s;},true);
                Timed(scene,"E1",op,1024,()=>{long s=0;foreach(var p in points)s+=(int)e.GetCell(p);return s;},true);
                Timed(scene,"F1",op,1024,()=>{long s=0;foreach(var p in points)s+=(int)a.GetCell(p);return s;},true);
                Timed(scene,"F2",op,1024,()=>{long s=0;foreach(var p in points)s+=(int)b.GetCell(p);return s;},true);
            }
        }
    }
}
