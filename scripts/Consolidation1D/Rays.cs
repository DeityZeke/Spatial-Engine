using Micro;
using ChunkLab;
namespace Baseline;
static partial class Program
{
    static void Rays()
    {
        foreach(var s in new[]{"checker","isolated","tunnel","unknown","signed"}){
            var map=new Dictionary<GridPoint,PointOccupancy>();
            var data=Map(s switch{"unknown"=>"single","signed"=>"isolated","tunnel"=>"full",_=>s});
            int origin=s=="signed"?-16:0;
            for(int i=0;i<4096;i++){
                var p=Cell(i);
                if(data[i]==Occupied&&!(s=="tunnel"&&p.Y==7&&p.Z==7))map[new(p.X+origin,p.Y,p.Z)]=Occupied;
            }
            if(s=="unknown"){map[new(3,7,7)]=Nonresident;map[new(14,7,7)]=Occupied;}
            var rng=new Random(71623);
            var rays=Enumerable.Range(0,128).Select(_=>new VoxelRay(new(origin-.5,rng.Next(16)+.5,rng.Next(16)+.5),
                new(1,rng.NextDouble()-.5,rng.NextDouble()-.5),20)).ToArray();
            foreach(var m in new[]{"L2","C"}){
                var w=new Owner(m);
                foreach(var pair in map)w.Set(pair.Key,pair.Value);
                var v=w.Read(true);
                void Test(string op,VoxelRay[] set){
                    foreach(var ray in set)Match(v.Cast(ray),Oracle(map,ray),op);
                    Timed(s,m,op,set.Length,()=>{long n=0;foreach(var ray in set)n+=(int)v.Cast(ray).Proof;return n;},true);
                }
                Test("X",[new(new(origin,7.5,7.5),new(1,0,0),16)]);
                Test("random",rays);
                if(s is "signed" or "checker" or "isolated"){
                    Test("edge",[new(new(origin+.5,.5,.5),new(1,0,1),16)]);
                    Test("corner",[new(new(origin+15.5,15.5,15.5),new(-1,-1,-1),16)]);
                }
            }
        }
        foreach(int d in new[]{4096,1048576})
        foreach(string scene in new[]{"approach","gap","near","remote"})
        foreach(var mode in Enum.GetValues<Discovery>())
        foreach(bool path in new[]{false,true}){
            var c=path?new Writer(mode:mode):null;
            var l=path?null:new ChunkWriter(LocalOrder.Nested,(Travel)mode);
            void Set(GridPoint p,PointOccupancy value){if(path)c!.Set(p,value);else l!.Set(p,value);}
            Observation Publish()=>path?new(default,null,c!.Publish()):new(default,l!.Publish());
            if(scene!="approach")Set(new(0,1,0),Occupied);
            if(scene is "near" or "remote")for(int i=0;i<64;i++)
                Set(new((long)i*d/64,scene=="near"?32:2048,0),Occupied);
            Set(new(d,0,0),Occupied);
            var v=Publish();
            var ray=new VoxelRay(new(0,.5,.5),new(1,0,0),d+1);
            string model=(path?"C":"L2")+(int)mode;
            string name=scene+d;
            Match(v.Cast(ray),new(RayProof.Hit,QueryStop.Complete,new(new(d,0,0),new(d,d+1))),name);
            if(path){
                var trace=new Micro.Trace();c!.Acquire().Cast(Bounds,ray,trace:trace);
                Log(new{kind="travel",model,name,d,trace.Probes,trace.Fine,trace.Summary,trace.Skipped,c.Last,storage=c.Acquire().Measure()});
            }
            Timed(name,model,"cast",1,()=>v.Cast(ray).Candidate!.Value.Cell.X,true);
            if(scene!="near")continue;
            foreach(int reads in new[]{0,1,8}){
                bool bit=false;
                long Cycle(){
                    Set(new(d/2,0,0),(bit=!bit)?Occupied:Empty);
                    var now=Publish();long n=now.Revision;
                    for(int i=0;i<reads;i++)n+=now.Cast(ray).Candidate!.Value.Cell.X;
                    return n;
                }
                Cycle();Check(Publish().Cast(ray).Candidate?.Cell.X==d/2,"insert");
                Cycle();Check(Publish().Cast(ray).Candidate?.Cell.X==d,"remove");
                Timed(name,model,"edit"+reads,1,Cycle,true);
            }
        }
    }
}
