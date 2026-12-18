namespace Baseline;
static partial class Program
{
    static Writer Scene(string s,int n=256){
        var w=new Writer();
        for(int i=0;i<n;i++)w.Set(new(i*16,5,0),Occupied);
        w.Set(new(3,1,0),Occupied);
        int count=s.StartsWith("many")?1024:s=="none"?0:1;
        for(int i=0;i<count;i++){
            GridPoint p=s switch{
                "same"=>new(14336,0,0),"next"=>new(1024,0,0),"inside"=>default,
                "manyLocal"=>new(i%16*1024,i/16%4*1024,i/64*1024),
                _=>new(100000000+i*16384,0,0)};
            w.Replace(p,14,Occupied);
        }
        w.Publish();return w;
    }
    static void OrdinaryReads(bool other){
        foreach(var s in other?new[]{"same","next","inside","manyWorld","manyLocal"}:new[]{"none","remote"}){
            var w=Scene(s);var v=w.Acquire();var b=v.Base;
            var raw=new Ordinary.Writer(true);
            for(int i=0;i<256;i++)raw.Set(new(i*16,5,0),Occupied);
            raw.Set(new(3,1,0),Occupied);raw.Publish();
            var dst=new GridPoint[512];
            var p=new GridPoint(128,128,128);
            foreach(bool test in new[]{false,true}){
                string m=test?"G3":"G0";
                void T(string op,Func<long> f)=>Timed(s,m,op,f);
                T("point",test?()=> (int)v.Point(p):()=> (int)b.GetCell(default));
                T("miss",test?()=> (int)v.Point(new(-65536,0,0)):()=> (int)b.GetCell(new(-64,0,0)));
                T("class",test?()=> (int)v.Measure(default,1).Kind:()=> (int)b.Classify(default).Occupancy);
                T("count",test?()=>v.Measure(default,1).Solid:()=>(long)b.Count(default).Count<<30);
                T("any",test?()=>v.Measure(default,1).Any?1:0:()=>b.Presence(default)==Occupied?1:0);
                T("mask",test?()=> (long)v.ReadMask(default,4).Solid:()=> (long)b.Mask(default).bits);
                T("copy",test?()=>v.Ordered(default,dst):()=>b.Copy(default,dst).Written);
                foreach(int d in new[]{16,4096}){
                    var ray=new VoxelRay(new(0,.125,.125),new(1,0,0),d);
                    T("ray"+d,test?()=> (int)v.Cast(World,ray).Proof:()=> (int)b.Cast(World,ray).Proof);
                }
                bool state=false;
                long Stage(){
                    var val=(state=!state)?Occupied:Empty;
                    if(test)w.Set(new(7,7,7),val);else raw.Set(new(7,7,7),val);
                    return 1;
                }
                long Publish()=>test?w.Publish().Revision:raw.Publish().Revision;
                T("visible",()=>{Stage();return Publish();});
                Timed(s,m,"publish",Publish,1,()=>Stage());
            }
            var costs=new Work();var answer=v.Measure(default,1,costs);
            Log(new{kind="ordinary",s,answer,costs,stats=v.Stats()});
        }
    }
    static void LocalReads(){
        foreach(string s in new[]{"ordinary","refined","mixed","move","miss","gap"}){
            var w=Scene("none",4096);
            if(s=="gap")w.Set(default,Nonresident);
            if(s is "refined" or "mixed")w.Replace(default,6,Occupied);
            var v=w.Publish();
            foreach(int n in new[]{1,4,16,64,256,1024}){
                var points=Enumerable.Range(0,n).Select(i=>new GridPoint((s switch{
                    "mixed"=>i/8%4,"move"=>i/8,"miss"=>-100,_=>0})*1024+i%8*64,1,1)).ToArray();
                long Read(bool cached){
                    long sum=0;var local=default(View.Local);
                    GridPoint c=default;
                    for(int i=0;i<n;i++){
                        var p=points[i];
                        if(!cached){sum+=(int)v.Point(p);continue;}
                        if(i==0||Cell(p)!=c){local=v.Resolve(p);c=Cell(p);}
                        sum+=(int)local.Read(p);
                    }
                    return sum;
                }
                Check(Read(false)==Read(true),"handle");
                Timed(s,"point","read"+n,()=>Read(false));
                Timed(s,"handle","read"+n,()=>Read(true));
            }
        }
    }
    static void DetailReads(bool scale){
        foreach(int n in scale?new[]{1,4,16,64,256,1024,4096}:Sweep){
            string s=(scale?"plane":"local")+n;
            GridPoint At(int i)=>scale?Plane(i):Pos(i);
            var q=At(Math.Max(n-1,0));
            foreach(var policy in All){
                var w=new Writer(policy);
                for(int i=0;i<n;i++)w.Replace(At(i),6,Occupied);
                var v=w.Publish();
                var m=policy.ToString();
                Check(v.Measure(default,0).Solid==(long)n<<24,"plane volume");
                Timed(s,m,"sample",()=> (int)v.Point(q));
                Timed(s,m,"parent",()=> (int)v.Measure(default,0).Kind);
                if(!scale)Timed(s,m,"class",()=> (int)v.Measure(default,4).Kind);
                var broad=new Work();var point=new Work();var partial=new Work();
                v.Measure(default,0,broad);v.Point(q,point);
                if(policy!=Policy.Flat||n<=64)v.Measure(default,2,partial);
                Log(new{kind="detail",s,m,broad,point,partial,storage=v.Stats()});
            }
            if(scale){
                var c=new Tuned.Writer();
                for(int i=0;i<n;i++)c.Replace(Grid.ResolveFinest(At(i),6),Occupied);
                var v=c.Publish();var region=Grid.ResolveFinest(default,0);
                var t=Now();var actual=v.Logical(region);var elapsed=Now()-t;
                Check(actual.Occupancy==RegionOccupancy.Mixed,"C");
                Log(new{kind="parent",n,elapsed});
                Timed(s,"C","sample",()=> (int)v.At(q).Value);
                Timed(s,"C","parent",()=> (int)v.Logical(region).Occupancy);
            }
        }
    }
}
