namespace Baseline;
static partial class Program
{
    static void Lookup()
    {
        foreach(int n in new[]{256,4096,65536})
        foreach(string m in new[]{"F1","F2","F3","E1"}){
            var w=Roots(m,n);var v=w.Read();var rng=new Random(71623);
            GridPoint[] hits=Enumerable.Range(0,1024).Select(_=>new GridPoint(16*rng.Next(n),0,0)).ToArray();
            string scene="sites"+n;
            foreach(string op in new[]{"random","miss","same","moving"}){
                var ps=op switch{
                    "miss"=>hits.Select(q=>q with {Y=-16}).ToArray(),
                    "same"=>Enumerable.Repeat(hits[0],1024).ToArray(),
                    "moving"=>Enumerable.Range(0,1024).Select(i=>new GridPoint(i,0,0)).ToArray(),_=>hits};
                Check(ps.All(p=>v.GetCell(p)==(p.Y==0&&p.X%16==0?Occupied:Empty)),op);
                Timed(scene,m,op,ps.Length,()=>{long r=0;foreach(var p in ps)r+=(int)v.GetCell(p);return r;},true);
            }
            if(v.View is not {} snapshot)continue;
            var keys=hits.Select(p=>p with {X=p.X>>4}).ToArray();
            Timed(scene,m,"find",keys.Length,()=>{long r=0;foreach(var k in keys)r+=snapshot.Find(k).Count;return r;},true);
            var local=snapshot.Find(default);
            Timed(scene,m,"local",512,()=>{long r=0;for(int i=0;i<512;i++)r+=(int)local.Point(i&15);return r;},true);
            Log(new{kind="directory",m,n,storage=snapshot.Measure()});
        }
        foreach(string m in MainModels.Concat(["E1","L0","C"])){
            var v=Load(m,Pattern("checker")).Read();
            foreach(string op in new[]{"X","Y","Z","repeat","neighbors"}){
                var ps=Enumerable.Range(0,512).Select(i=>op switch{
                    "X"=>Cell(i),"Y"=>new(3,i&15,4),"Z"=>new(3,4,i&15),"repeat"=>Cell(124),
                    _=>new(i%3+4,i/3%3+4,i/9%3+4)}).ToArray();
                Timed("checker",m,op,512,()=>{long r=0;foreach(var p in ps)r+=(int)v.GetCell(p);return r;},true);
            }
        }
    }

    static void Queries()
    {
        var rng=new Random(71623);
        var ps=Enumerable.Range(0,512).Select(_=>Cell(rng.Next(4096))).ToArray();
        foreach(string m in MainModels)
        foreach(string shape in Cases){
            var map=Pattern(shape);
            var v=Load(m,map).Read();
            Check(ps.All(p=>v.GetCell(p)==map[StorageFixture.Local(p)]),"point");
            Timed(shape,m,"point",512,()=>{long n=0;foreach(var p in ps)n+=(int)v.GetCell(p);return n;},true);
            if(shape is not("checker" or "single" or "hole" or "mixed" or "brick64" or "spread64" or "forest" or "full"))continue;
            foreach(int d in new[]{0,1,2}){
                var a=Grid.ResolveFinest(default,d);
                Timed(shape,m,"class"+(16>>d),1,()=>(int)v.Classify(a).Occupancy,true);
            }
            Timed(shape,m,"presence",1,()=>v.Count8(default,true).Count,true);
            Timed(shape,m,"count",1,()=>v.Count8(default,false).Count,true);
            var address=Grid.ResolveFinest(default,1);
            foreach(int n in new[]{1,16,512}){
                var dst=new GridPoint[n];
                Timed(shape,m,"copy"+n,1,()=>v.CopyOccupied(address,dst).Written,true);
                if(n==512&&v.View!=null)Timed(shape,m,"physical",1,()=>v.View.Physical(default,dst),true);
            }
            Timed(shape,m,"aligned",1,()=>(long)v.Mask(default).bits,true);
        }
        foreach(string m in MainModels)
        foreach(var (name,p) in new (string,GridPoint)[]{("inside",new(1,2,3)),("one",new(14,2,3)),("two",new(14,15,3)),
            ("three",new(14,14,15)),("negative",new(-2,-1,-3))}){
            var s=new Owner(m);
            int i=0;
            foreach(var q in Cube(p,4))s.Set(q,(PointOccupancy)(i++%3));
            var v=s.Read(true);
            Check(v.Mask(p)==PointMask(v,p),"seam");
            Timed(name,m,"mask",1,()=>{var a=v.Mask(p);return (long)(a.bits^a.gaps);},true);
        }
    }
}
