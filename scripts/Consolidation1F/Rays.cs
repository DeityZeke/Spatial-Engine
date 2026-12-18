using Ordinary;
using BrickRayResult=SpatialLab.BrickRayResult;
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
            foreach(var m in new[]{"F1","F2","F3"}){
                var w=new Owner(m);
                foreach(var pair in map)w.Set(pair.Key,pair.Value);
                var v=w.Read(true);
                void Test(string op,VoxelRay[] set){
                    foreach(var ray in set){
                        var truth=Oracle(map,ray);
                        Match(v.Cast(ray),truth,m+s+op);
                        var any=v.Cast(ray,RayQuery.Any);
                        Check(any.Proof==(truth.Candidate!=null?RayProof.Hit:truth.Proof),m+" any "+s);
                    }
                    Timed(s,m,op+"Any",set.Length,()=>{long n=0;foreach(var ray in set)n+=(int)v.Cast(ray,RayQuery.Any).Proof;return n;},true);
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
        foreach(int d in new[]{16,256,4096,65536,1048576})
        foreach(string scene in new[]{"approach","gap"})
        foreach(var m in new[]{"F1","F2","F3"})
        foreach(var mode in Enum.GetValues<Travel>()){
            if(m=="F3"&&mode!=Travel.Direct)continue;
            var w=new Owner(m,mode);
            if(scene=="gap")w.Set(new(0,1,0),Occupied);
            w.Set(new(d,0,0),Occupied);
            var v=w.Read(true);
            var ray=new VoxelRay(new(0,.5,.5),new(1,0,0),d+1);
            string model=m+(int)mode;
            string name=scene+d;
            var hit=new BrickRayResult(RayProof.Hit,QueryStop.Complete,new(new(d,0,0),new(d,d+1)));
            Match(v.Cast(ray),hit,model+name);
            Check(v.Cast(ray,RayQuery.Any).Proof==RayProof.Hit,"any");
            if(v.View!=null){
                var trace=new PathTrace();
                v.View.Cast(Bounds,ray,trace:trace);
                Log(new{kind="travel",name,model,trace.Probes,trace.Fine,trace.Skipped,trace.Summary});
                Check(v.View.Cast(Bounds,ray,budget:0).Stop==QueryStop.WorkBudget,"budget");
                w.Set(new(d,1,0),Occupied);
                Check(ReferenceEquals(v.View.Summary,w.Read(true).View!.Summary),"neutral");
                w.Set(new(d,1,0),Empty);w.Set(new(d,0,0),Empty);
                Check(w.Read(true).Cast(ray).Proof==RayProof.Miss,"retire");
                Match(v.Cast(ray),hit,"held");
            }
            Timed(name,model,"cast",1,()=>v.Cast(ray).Candidate!.Value.Cell.X,true);
        }
        foreach(var mode in Enum.GetValues<Travel>())
        foreach(var m in Pair){
            var w=Roots(m,4096,true,mode);
            bool[] active=new bool[2];
            long Change(bool neutral){
                w.Set(neutral?new(0,2,0):new(-4096,0,0),(active[neutral?1:0]=!active[neutral?1:0])?Occupied:Empty);
                return w.Read(true).Revision;
            }
            var model=m+(int)mode;
            Change(false);Change(false);
            Log(new{kind="index",model,w.Writer!.Last,w.Read().View!.Measure().SummarySlots});
            Timed("index",model,"buildIndex",1,()=>Roots(m,4096,true,mode).Read().Revision,true);
            Timed("index",model,"neutral",1,()=>Change(true),true);
            Timed("index",model,"membership",1,()=>Change(false),true);
        }
    }
}
