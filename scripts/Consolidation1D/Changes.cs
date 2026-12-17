using Micro;
namespace Baseline;

static partial class Program
{
    static void Changes()
    {
        foreach(var m in Variants.Append("A3")){
            bool dup=m is "C" or "L2";
            Timed("roots256",m,"build",1,()=>Roots(m,256).Read().Revision,dup);
            var reader=Roots(m,256);
            Timed("roots256",m,"acquire",1,()=>reader.Read().Revision,dup);
            foreach(bool pub in new[]{false,true}){
                var phase=Roots(m,256);bool bit=false;
                void Stage()=>phase.Set(new(1,0,0),(bit=!bit)?Occupied:Empty);
                if(pub)Timed("roots256",m,"publish",1,()=>phase.Read(true).Revision,dup,Stage);
                else Timed("roots256",m,"stage",1,()=>{Stage();return bit?1:0;},dup,()=>phase.Read(true));
            }
            foreach(int held in Holds){
                var s=Roots(m,256);
                bool bit=false;int head=0;
                var ring=new Observation[held];
                Timed("held"+held,m,"visible",1,()=>{
                    if(held>0)ring[head++%held]=s.Read();
                    s.Set(new(1,0,0),(bit=!bit)?Occupied:Empty);
                    return s.Read(true).Revision;
                },dup);
            }
            foreach(var op in new[]{"brick","spread","seam","burst","cancel","full","stream","repeat"}){
                var s=Roots(m,256);bool fill=false;
                var ps=Enumerable.Range(0,op=="full"?4096:op=="burst"?256:64).Select(i=>op switch{
                    "full"=>Cell(i) with {Y=16+Cell(i).Y},"brick"=>new GridPoint(i%4,1+i/4%4,i/16),
                    "seam"=>new(i%2-1,1+i/2%8,i/16),"repeat" or "cancel"=>new(1,1,1),
                    "stream"=>new(8192+i*16,0,0),_=>new(i*16,1,0)}).ToArray();
                long Cycle(){
                    fill=!fill;
                    for(int i=0;i<ps.Length;i++)s.Set(ps[i],(op=="cancel"?i%2==0:fill)?Occupied:Empty);
                    return s.Read(true).Revision;
                }
                Cycle();if(s.Path!=null)Log(new{kind="mutation",op,m,s.Path.Last,s.Path.Capacity});
                Cycle();Check(ps.All(p=>s.Read().GetCell(p)==Empty),"batch "+m);
                Timed("roots256",m,op,1,Cycle,dup);
            }
            if(m=="A3")continue;
            foreach(var scene in new[]{"brick64","spread64","two","eight","n252","n255","n3840","hole"}){
                var map=scene.StartsWith('n')?Enumerable.Range(0,4096).Select(i=>i<int.Parse(scene[1..])?Occupied:Empty).ToArray():Pattern(scene);
                var s=Load(m,map);bool fill=false;
                var p=Cell(Array.IndexOf(map,Empty));
                Timed(scene,m,"oscillate",1,()=>{
                    s.Set(p,(fill=!fill)?Occupied:Empty);return s.Read(true).Revision;
                },dup);
            }
        }
    }
    static readonly int[] Sizes=[1,16,256,4096,16384,65536];
    static void Scale()
    {
        foreach(int count in Sizes)
        foreach(var m in new[]{"L2","C"}){
            var s=Roots(m,count);bool bit=false;
            var p=new GridPoint(count*16-16,0,0);
            string scene="sites"+count;
            Check(s.Read().GetCell(p)==Occupied,"last");
            Timed(scene,m,"lookup",1,()=>(int)s.Read().GetCell(p),true);
            Timed(scene,m,"idle",1,()=>s.Read(true).Revision,true);
            Timed(scene,m,"change",1,()=>{s.Set(new(2,0,0),(bit=!bit)?Occupied:Empty);return s.Read(true).Revision;},true);
            if(count is 256 or 4096)
            foreach(int group in new[]{1,16})
            foreach(int reads in new[]{0,32}){
                var w=Roots(m,count);bool active=false;
                Timed(scene,m,$"batch{group}read{reads}",1,()=>{
                    active=!active;long result=0;
                    for(int i=0;i<16;i++){
                        w.Set(new(16*i,1,0),active?Occupied:Empty);
                        if((i+1)%group==0)result+=w.Read(true).Revision;
                    }
                    for(int j=0;j<reads;j++)result+=(int)w.Read().GetCell(new(j*16,1,0));
                    return result;
                },true);
            }
        }
        foreach(int extent in new[]{16,1024,64000,1048576})
        foreach(int sites in new[]{0,1,2}){
            var bounds=new GridBounds(default,new(extent,extent,extent));
            foreach(var m in new[]{"L2","C"}){
                var w=new Owner(m);
                if(sites>0)w.Set(new(0,1,0),Occupied);
                if(sites>1)w.Set(new(extent-1,1,0),Occupied);
                var v=w.Read(true);string scene=$"span{extent}n{sites}";
                Timed(scene,m,"point",1,()=>(int)v.GetCell(new(0,1,0)),true);
                var ray=new VoxelRay(new(0,1.5,.5),new(1,0,0),8);
                Timed(scene,m,"localRay",1,()=>(int)(v.Path?.Cast(bounds,ray).Proof??v.Chunks!.Cast(bounds,ray).Proof),true);
                if(v.Path!=null)Log(new{kind="extent",scene,storage=v.Path.Measure()});
            }
        }
        foreach(var m in new[]{"L2","C"})Timed("empty",m,"startup",1,()=>new Owner(m).Read().Revision,true);
    }
    static void Detail()
    {
        foreach(int d in Enumerable.Range(0,15)){
            var w=new Writer();
            var a=At(default,d);
            long bytes=Bytes();
            w.Replace(a,Occupied);
            var v=w.Publish();
            long traffic=Bytes()-bytes;
            Log(new{kind="branch",d,edge=16.0/(1<<d),traffic,storage=v.Measure(),w.Last});
            Timed("depth"+d,"C","sample",1,()=>(int)v.At(default).Value,true);
            Timed("depth"+d,"C","logical",1,()=>(int)v.Logical(a).Occupancy,true);
            bool filled=true;
            Timed("depth"+d,"C","cycle",1,()=>{w.Replace(a,(filled=!filled)?Occupied:Empty);return w.Publish().Revision;},true);
            var stage=new Writer();bool toggle=false;
            void Change()=>stage.Replace(a,(toggle=!toggle)?Occupied:Empty);
            Timed("depth"+d,"C","publish",1,()=>stage.Publish().Revision,true,Change);
            var other=new Writer();bool on=false;
            Timed("depth"+d,"C","stage",1,()=>{other.Replace(a,(on=!on)?Occupied:Empty);return other.Pending;},true,()=>other.Publish());
        }
        for(int mask=0;mask<8;mask++){
            var a=Values(mask);string scene="axis"+mask;
            Timed(scene,"Axes","detect",1,()=>ScalarView.Detect(a),true);
            foreach(var pack in Enum.GetValues<ScalarPacking>()){
                var w=new ScalarWriter(default,256,a,pack);var v=w.Acquire();string m=pack.ToString();
                Timed(scene,m,"sample",1,()=>v.At(new(300,600,900)),true);
                Timed(scene,m,"iterate",1,()=>{long n=0;for(int i=0;i<64;i++)n+=v.Get(i);return n;},true);
                foreach(bool restore in new[]{true,false}){
                    var phase=new ScalarWriter(default,256,a,pack);
                    void Set(bool original){phase.Set(0,original?a[0]:-1);phase.Publish();}
                    Timed(scene,m,restore?"restore":"promote",1,()=>{Set(restore);return phase.Acquire().Revision;},true,()=>Set(!restore));
                }
            }
        }
    }
}
