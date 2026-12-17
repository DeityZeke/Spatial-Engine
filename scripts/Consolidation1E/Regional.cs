using Tuned;
namespace Baseline;
static partial class Program
{
    static void Regional()
    {
        foreach(int depth in Enumerable.Range(0,15))
        foreach(string m in new[]{"C","Direct"}){
            var w=new Writer();bool bit=false;
            var a=At(default,depth);
            Work work=default;
            void Set(){
                var state=(bit=!bit)?Occupied:Empty;
                if(m=="Direct")work=w.Direct(a,state);else w.Replace(a,state);
            }
            Set();var v=w.Publish();
            Check(v.At(default).Value==Occupied,"direct fill");
            Log(new{kind="volume",m,depth,logical=depth<=4?1<<(12-3*depth):1,work,w.Last});
            Set();Check(w.Publish().Measure().Regions==0,"direct clear");
            Timed("depth"+depth,m,"visible",1,()=>{Set();return w.Publish().Revision;},true);
            if(depth<=4)Timed("depth"+depth,m,"stage",1,()=>{Set();return w.Pending;},true,()=>w.Publish());
        }
        foreach(var discovery in new[]{Discovery.Bounds,Discovery.Coarse})
        foreach(int n in new[]{256,4096,65536})
        foreach(string m in new[]{"C","Local"}){
            var w=new Writer(mode:discovery);
            for(int i=0;i<n;i++)w.Set(new(i*16,0,0),Occupied);
            var old=w.Publish();
            var ray=new VoxelRay(new(-100,.5,.5),new(1,0,0),128);
            bool flag=false;
            long Change(){
                w.Set(new(1,0,0),(flag=!flag)?Occupied:Empty);
                return (m=="C"?w.Publish():w.PublishLocal()).Revision;
            }
            Change();
            var v=w.Acquire();
            Check(v.Cast(Bounds,ray)==old.Cast(Bounds,ray)&&old.GetCell(new(1,0,0))==Empty&&
                (m=="C"?w.Last.Reindexed==n:w.Last.Reindexed==0&&v.Shared(old)),"membership");
            string scene=discovery.ToString()+n;
            Log(new{kind="neutral",m,scene,w.Last,storage=v.Measure(),shared=v.Shared(old)});
            Timed(scene,m,"neutral",1,Change,true);
            Timed(scene,m,"afterRay",1,()=>v.Cast(Bounds,ray).Candidate!.Value.Cell.X,true);
            Timed(scene,m,"membership",1,()=>{
                w.Set(new(-16,0,0),(flag=!flag)?Occupied:Empty);
                return (m=="C"?w.Publish():w.PublishLocal()).Revision;
            },true);
        }
    }
    static void ReplacementChecks()
    {
        var random=new Random(71623);
        foreach(string shape in new[]{"empty","full","single","checker","mixed"}){
            var map=Pattern(shape);
            var old=new Micro.Writer();
            var w=new Writer();
            var probes=Cube(new(-16,0,0),16).Select(p=>new GridPoint(p.X*1024,p.Y*1024,p.Z*1024)).ToList();
            for(int i=0;i<4096;i++){
                var cell=Cell(i) with {X=(i&15)-16};
                old.Set(cell,map[i]);w.Set(cell,map[i]);
            }
            var addresses=Enumerable.Range(0,15).Reverse().Select(d=>At(new(-16384,0,0),d))
                .Concat(Enumerable.Range(0,192).Select(i=>At(new(random.Next(-16384,0),random.Next(16384),random.Next(16384)),random.Next(15)))).ToArray();
            probes.AddRange(addresses.Select(a=>Addressing.Grid.GetFinestBounds(a).Min));
            var expected=probes.Select(p=>map[StorageFixture.Local(new(p.X>>10,p.Y>>10,p.Z>>10))]).ToArray();
            old.Publish();var first=w.Publish();
            var initial=expected.ToArray();
            for(int j=0;j<addresses.Length;j++){
                var a=addresses[j];var box=Addressing.Grid.GetFinestBounds(a);
                var state=(PointOccupancy)(j%3);
                old.Replace(a,state);w.Direct(a,state);
                for(int i=0;i<expected.Length;i++){
                    var p=probes[i];
                    if(p.X>=box.Min.X&&p.X<box.Max.X&&p.Y>=box.Min.Y&&p.Y<box.Max.Y&&p.Z>=box.Min.Z&&p.Z<box.Max.Z)expected[i]=state;
                }
                if(j>=15&&j%3!=2&&j!=addresses.Length-1)continue;
                var v=w.PublishOne();var c=old.Publish();
                for(int i=0;i<probes.Count;i++){
                    var p=probes[i];
                    Check(v.At(p).Value==expected[i]&&c.At(p).Value==expected[i]&&first.At(p).Value==initial[i],"logical differential");
                }
            }
        }
        foreach(var mode in new[]{Discovery.Bounds,Discovery.Coarse}){
            var w=new Writer(mode:mode);
            var control=new Writer(mode:mode);
            void Test(int x,PointOccupancy state,bool neutral,bool fine=false){
                var old=w.Acquire();
                foreach(var owner in new[]{w,control}){
                    if(fine)owner.Replace(At(new(x*1024,0,0),6),state);
                    else owner.Set(new(x,0,0),state);
                    if(neutral)owner.Set(new(33,0,0),Occupied);
                }
                var v=w.PublishLocal();var c=control.Publish();
                Check(v.Envelope==c.Envelope&&v.Measure()==c.Measure()&&(!neutral||v.Shared(old)&&w.Last.Reindexed==0),"summary");
                foreach(int a in new[]{-64,-8,16,31,2048}){
                    var ray=new VoxelRay(new(a,.1,.1),new(1,0,0),4096);
                    Check(v.Cast(Bounds,ray)==c.Cast(Bounds,ray),"indexed ray");
                }
                Log(new{kind="transition",mode,x,state,neutral,fine,w.Last});
            }
            Test(32,Occupied,false);Test(16,Nonresident,false);Test(-32,Occupied,false);
            Test(16,Empty,false);Test(32,Nonresident,true);Test(32,Empty,true);
            Test(32,Occupied,true,true);Test(32,Empty,true,true);Test(-32,Empty,false);
            Test(2048,Nonresident,false,true);Test(2048,Empty,false,true);
        }
        Log(new{kind="volumes",passed=true});
    }
}
