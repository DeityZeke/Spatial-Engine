using SpatialLab.Flow;
using SpatialLab.Wind;
using SpatialLab.Scaling;
using SpatialLab.Smoke;
using System.Reflection;

namespace Baseline;
static partial class Program
{
    static void EnvironmentCases()
    {
        var source=WindSource.Procedural(new(Vector3.UnitX,Vector3.One,.01,.2,71623));
        var field=new WindField(Grid,source,4);
        WindRegionSampler Prepare(){
            var sampler=new WindRegionSampler(WindPreparationMode.Dense,256);
            Check(sampler.TryPrepare(field,new(0,0,0,0,16,16),1),"prepare");return sampler;
        }
        var prepared=Prepare();
        Add("waves","dense","prepare",1,()=>Prepare().PreparedCount);
        var ordinary=DirectionalScenes.Get("ordinary");
        var response=new ResponsiveFlow(ordinary.Geometry,ordinary.Flow);
        foreach(int n in new[]{1,512,2048})
        {
            var points=Enumerable.Range(0,n).Select(i=>new DomainPoint(i%16+.5,2.5,i/16%16+.5)).ToArray();
            foreach(var p in points)Check(field.Evaluate(p,1)==prepared.Sample(p),"prepared wind");
            foreach(string mode in new[]{"analytical","prepared","responsive"})
                Add("samples"+n,mode,"wind",n,()=>{
                    float sum=0;foreach(var p in points)sum+=mode switch{
                    "responsive"=>response.Sample(p).Velocity.X,"prepared"=>prepared.Sample(p).X,_=>field.Evaluate(p,1).X};
                    return BitConverter.SingleToInt32Bits(sum);});
        }
        foreach(int active in new[]{0,1,64})
        {
            var owner=new ActiveLocalFlow(new LocalFlowField(new FlowField(FlowSource.Uniform(Grid,Vector3.UnitX),2,4,4)));
            owner.Advance(.025,Enumerable.Range(0,64).Select(i=>DisturbanceEdit.Set(i,
                new(Grid.ResolveFinest(Cell(i),4),Vector3.UnitY,1,i<active?.001:0))).ToArray());
            owner.Publish();
            Add("active"+active,"AHFF","stepPublish",1,()=>{owner.Advance(.025);return owner.Publish().AffectedOwners;});
        }
        foreach(var scene in new[]{new Case("sparse",Spacing:16),new Case("dense",Spacing:4),new Case("tall",Height:64,Length:256)})
        {
            var world=new World(scene);
            foreach(int d in scene.Name=="sparse"?new[]{16,3}:new[]{16})
            {
                var a=new Solve(world,"E","A",capture:false,spread:d);
                var u=new Solve(world,"E","U2",capture:false,spread:d);
                Check(a.Data.AsSpan().SequenceEqual(u.Data)&&a.Data.All(v=>float.IsFinite(v.Velocity.Length()))
                    &&a.Data.Count(v=>v.State==AirState.Solid)==world.Cells.Count,"forest "+scene.Name);
                Log(new{kind="forest",scene.Name,d,cells=a.Data.Length,solid=world.Cells.Count,a.Work.Splits,a.Work.Merges,a.Work.Queries,a.Scratch});
                foreach(string layout in new[]{"A","U2","A-dup"}){
                    var mode=layout=="U2"?"U2":"A";
                    Add(scene.Name+"E"+d,layout,"solve",1,()=>new Solve(world,"E",mode,capture:false,spread:d).Data.Length);
                }
            }
        }
        foreach(bool dense in new[]{true,false})
        foreach(int id in new[]{2,4})
        {
            string m=(dense?"dense":"blocks")+id;
            var cache=new DirectionCache(dense);
            cache.Bind(ordinary,16,id,0,1);
            long before=cache.Queries;
            int step=0;
            long Sample(double angle,float speed){
                var view=cache.Bind(ordinary,16,id,angle,speed);
                return BitConverter.SingleToInt32Bits(view.Sample(new(.5f,2.5f,.5f)).Velocity.X);
            }
            Sample(0,2);Check(before==cache.Queries,"cache invalidation");
            Log(new{kind="cache",m,cache.Queries,cache.Payload});
            Add("weather",m,"build",1,()=>{var c=new DirectionCache(dense);c.Bind(ordinary,16,id,0,1);return c.Payload;});
            Add("weather",m,"strengthSample",1,()=>Sample(0,1+(step++&3)));
            Add("weather",m,"rotateSample",1,()=>Sample(step++%360,2));
        }
    }
    static readonly Dictionary<int,byte[]> starts=[];
    static SmokeField Loaded(int lane=3,bool trace=false)
    {
        if(!starts.TryGetValue(lane,out var bytes))
            starts[lane]=bytes=File.ReadAllBytes($"docs/evidence/sandbox.6b/C{lane}-1024.br");
        using var stream=new MemoryStream(bytes);
        return (SmokeField)typeof(SmokeField).GetMethod("LoadStart",BindingFlags.NonPublic|BindingFlags.Static)!.Invoke(null,[stream,trace])!;
    }
    static SmokeField Fresh(int lane=3,bool trace=false)=>lane==0?new(SmokeMode.Fine,diagnostics:trace):
        new(SmokeMode.Adaptive,policy:Condensation.Profile,diagnostics:trace);
    static void Emit(SmokeField f){
        for(int i=0;i<4;i++)f.Set(i,new(i%2-1,1,i/2-1),.5);
    }
    static readonly Aperture[] Roof=[new(1,Surface.Ceiling,-4,-4,8)];
    static readonly Aperture[] Wall=[new(1,Surface.West,0,-4,8),new(2,Surface.East,0,-4,8)];
    static readonly string[] Rooms=["sealed","wall","roof","wet","closed","loaded"];
    static SmokeField Room(string scene,bool trace=false,int lane=3)
    {
        var f=scene is "wet" or "closed" or "loaded"?Loaded(lane,trace):Fresh(lane,trace);
        if(scene=="wall")f.Bind(Discharge.Passive,Wall);
        if(scene is "roof" or "wet" or "closed")f.Bind(Discharge.Passive,Roof);
        if(scene is "wet" or "closed"){
            f.Advance(.025);
            if(scene=="closed")f.Bind(Discharge.Sealed,[]);
        }
        return f;
    }
    static void VerifySmoke(SmokeView view){
        var air=view.Ventilation;
        Check(Math.Abs(view.Ledger.Residual)<1e-6&&Math.Abs(view.Cells.ToArray().Sum(c=>c.Mass)-view.RoomQuantity)<1e-6&&
            Math.Abs((air?.Inventory??0)+(air?.OuterExit??0)-(air?.RoofNet??0))<1e-6,"mass");
    }
    static void Exterior()
    {
        foreach(var scene in Rooms)
        foreach(int lane in scene is "sealed" or "loaded"?new[]{0,3}:new[]{3})
        {
            var f=Room(scene,lane:lane);
            var held=f.Publish();VerifySmoke(held);
            double initial=held.Ventilation?.Inventory??0;
            Check((initial>0)==(scene is "wet" or "closed"),scene);
            var m="C"+lane;
            Add(scene,m,"publish",1,()=>f.Publish().Cells.Length);
            if(lane==3&&scene=="wall")Add(scene,m+"-dup","publish",1,()=>f.Publish().Cells.Length);
            SmokeField current=f;
            void Reset()=>current=Room(scene,lane:lane);
            long Run(){
                for(int i=0;i<10;i++)current.Advance(.025);
                return current.Records;
            }
            Reset();Run();VerifySmoke(current.Publish());
            Add(scene,m,"advance250",1,Run,Reset);
            if(lane==3&&scene is "wall" or "sealed")Add(scene,m+"-dup","advance250",1,Run,Reset);
            Add(scene,m,"complete250",1,()=>{Reset();Run();return current.Publish().Cells.Length;});
        }
        foreach(int idle in new[]{0,1,2})
        {
            var owners=Enumerable.Range(0,idle+1).Select(i=>Room("wall")).ToArray();
            Add("idle"+idle,"wall","step",1,()=>{
                long n=0;foreach(var f in owners){f.Advance(.025);n+=f.Records;}return n;
            },()=>{if(owners[0].Seconds>1100)for(int i=0;i<owners.Length;i++)owners[i]=Room("wall");});
        }
    }
    static void Accumulation()
    {
        var f=Fresh();Emit(f);
        int previous=0;
        foreach(int sec in new[]{1,8,48,128,256,512,1024}){
            var calls=new long[(sec-previous)*40];
            var cpu=Host.TotalProcessorTime;var pause=GC.GetTotalPauseDuration();
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            long alloc=Bytes(),begin=Now();
            for(int i=0;i<calls.Length;i++){long t=Now();f.Advance(.025);calls[i]=Now()-t;}
            long ticks=Now()-begin,bytes=Bytes()-alloc;
            var cost=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
            var v=f.Publish();VerifySmoke(v);
            Log(new{kind="trajectory",sec,previous,f.Records,f.Links,f.EdgeCapacityBytes,f.Splits,f.Merges,f.Steps,f.Evaluations,
                v.Ledger,ticks,bytes,cpuMs=cost,calls,g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,
                g2=GC.CollectionCount(2)-c,pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds});
            Check(Math.Abs(v.Ledger.Current-2*sec)<1e-6,"emitted");
            previous=sec;
        }
        Check(f.Records==7040&&f.Links==21636,"C3 endpoint");
    }
}
