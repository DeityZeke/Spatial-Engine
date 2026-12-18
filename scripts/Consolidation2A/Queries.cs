using N=Spatial.Next;
namespace Baseline;
static partial class Program
{
    static void Queries(){
        foreach(var m in Orders.Concat(new[]{"Lean","E1"})){
            var w=Roots(m,4096);
            var map=Pattern("checker");
            for(int i=0;i<4096;i++)w.Set(Cell(i),map[i]);
            var v=w.Read(true);
            var rng=new Random(71623);
            var positions=Enumerable.Range(0,256).Select(i=>new GridPoint(rng.Next(4096)*16,0,0)).ToArray();
            var native=positions.Select(p=>new N.GridPoint(p.X,p.Y,p.Z)).ToArray();
            long Points(){
                long total=0;
                if(v.Native!=null){foreach(var p in native)total+=(int)v.Native.GetCell(p);}
                else if(v.View!=null){foreach(var p in positions)total+=(int)v.View.GetCell(p);}
                else foreach(var p in positions)total+=(int)v.GetCell(p);
                return total;
            }
            Check(Points()==256,"point");
            Timed("sites4096",m,"random",256,Points,true);
            if(m=="Next")Timed("sites4096","Adapter","random",256,()=>{
                long total=0;foreach(var p in positions)total+=(int)v.GetCell(p);return total;
            },true);
            void Test(string op,Func<long> f)=>Timed("sites4096",m,op,1,f,true);
            var key=Grid.ResolveFinest(default,1);
            if(m=="E1")continue;
            Test("miss",v.Native!=null?()=>(int)v.Native.GetCell(new(-16,0,0)):v.View!=null?()=>(int)v.View.GetCell(new(-16,0,0)):()=>(int)v.GetCell(new(-16,0,0)));
            Test("class",v.Native!=null?()=>(int)v.Native.Classify(default).Occupancy:v.View!=null?()=>(int)v.View.Classify(default).Occupancy:()=>(int)v.Classify(key).Occupancy);
            foreach(bool offset in new[]{false,true}){
                var p=offset?new GridPoint(-1,-1,-1):default;
                Check(v.Mask(p)==PointMask(v,p),"word "+m);
                Test(offset?"offset":"mask",v.Native!=null?()=>(long)v.Native.Mask(new(p.X,p.Y,p.Z)).bits:
                    v.View!=null?()=>(long)v.View.Mask(p).bits:()=>(long)v.Mask(p).bits);
            }
            if(m=="Lean")continue;
            var dst=new GridPoint[512];var buf=new N.GridPoint[512];
            Check(v.CopyOccupied(key,dst).Written==256,"copy "+m);
            Test("copy",v.Native!=null?()=>v.Native.Copy(default,buf).Written:v.View!=null?()=>v.View.Copy(default,dst).Written:()=>v.CopyOccupied(key,dst).Written);
            if(m=="Next")Timed("sites4096","Adapter","copy",1,()=>v.CopyOccupied(key,dst).Written,true);
            Test("count",v.Native!=null?()=>v.Native.Count(default).Count:v.View!=null?()=>v.View.Count(default).Count:m=="F0"?()=>(long)v.Existing.Core.CountOccupied(key).KnownOccupied:()=>v.Count8(default,false).Count);
            Test("presence",v.Native!=null?()=>(int)v.Native.Presence(default):v.View!=null?()=>(int)v.View.Presence(default):m=="F0"?()=>v.Existing.Core.HasOccupied(key).Found?1:0:()=>v.Count8(default,true).Count);
        }
    }

    static void Local(){
        foreach(string scene in new[]{"stationary","move","random","gap"}){
            foreach(int n in new[]{1,4,16,64,256,1024}){
                var rng=new Random(71623);
                var ps=Enumerable.Range(0,n).Select(i=>new GridPoint(scene switch {
                    "random"=>16*rng.Next(4096),"move"=>i,_=>i%4},0,0)).ToArray();
                var qs=ps.Select(p=>new N.GridPoint(p.X,p.Y,p.Z)).ToArray();
                long? gold=null;
                foreach(var m in new[]{"F2","F3","Next"}){
                    var w=Roots(m,4096);
                    if(scene=="gap")w.Set(default,Nonresident);
                    var v=w.Read(true);
                    w.Set(default,Empty);w.Read(true);
                    void T(string name,Func<long> f){
                        long result=f();gold??=result;Check(result==gold,"resolved "+scene);
                        Timed(scene,name,"read"+n,1,f,true);
                    }
                    T(m,()=>{
                        long sum=0;
                        if(v.Native!=null){foreach(var p in qs)sum+=(int)v.Native.GetCell(p);}
                        else if(v.View!=null){foreach(var p in ps)sum+=(int)v.View.GetCell(p);}
                        else foreach(var p in ps)sum+=(int)v.GetCell(p);
                        return sum;
                    });
                    if(v.Native==null)continue;
                    T("Local",()=>{
                        long sum=0;N.OccupancyView.Local h=default;
                        foreach(var q in qs){
                            if(!h.Contains(q))h=v.Native.Resolve(q);
                            sum+=(int)h.GetCell(q);
                        }
                        return sum;
                    });
                    T("Word",()=>{
                        long sum=0,prior=-1; (ulong bits,ulong gaps) word=default;
                        foreach(var q in qs){
                            long start=q.X&~3L;
                            if(start!=prior){prior=start;word=v.Native.Mask(new(start,0,0));}
                            ulong mask=1UL<<(int)(q.X&3);
                            sum+=(word.bits&mask)!=0?1:(word.gaps&mask)!=0?2:0;
                        }
                        return sum;
                    });
                }
            }
        }
    }
}
