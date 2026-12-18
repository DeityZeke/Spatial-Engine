namespace Baseline;
static partial class Program
{
    static void Sustained(){
        foreach(string m in worker%2==0?Orders.Reverse():Orders)RunUpdates(m,false);
        RunUpdates("Next",true);
    }
    static void RunUpdates(string m,bool paced){
        const int count=240;
        var bounds=new SandboxSize(64,32,64).Bounds;
        var ps=SandboxCells(bounds).ToArray();
        var mesh=new SandboxSurface();
        long baseline=Live(),before=Bytes(),start=Now();
        var w=new Owner(m);foreach(var p in ps)w.Set(p,Occupied);
        var current=w.Read(true);
        long load=Now()-start,loadBytes=Bytes()-before,owned=Live()-baseline;
        GridPoint[] regions=[new(-16,0,-8),new(-16,0,0),new(0,0,0),new(0,0,8)];
        var ray=new VoxelRay(SandboxWorld.DoorProbe,new(-1,0,0),4);
        var held=new Observation[8];
        long[] updates=new long[count],latency=new long[count],acquire=new long[count],consumer=new long[count];
        void Step(int i){
            long t=Now();
            held[i%8]=current;
            bool edit=i%4==0;
            if(edit){
                for(int y=1;y<=3;y++)for(int z=-2;z<0;z++)
                    w.Set(new(-14,y,z),i%8==0?Empty:Occupied);
                w.Read(true);
                latency[i]=Now()-t;
            }
            long q=Now();current=w.Read();long a=Now();acquire[i]=a-q;
            if(edit)foreach(var region in regions){
                SandboxSurfaceWork work=default;
                mesh.Extract(current,bounds,region,ref work);sink+=mesh.Faces.Count;
            }
            Check(current.Cast(ray).Proof==(i%8<4?RayProof.Miss:RayProof.Hit),"door");
            for(int j=0;j<32;j++)sink+=(int)current.GetCell(new(-16+j,1,0));
            consumer[i]=Now()-a;updates[i]=Now()-t;
        }
        for(int i=0;i<32;i++)Step(i);
        var cpu=Host.TotalProcessorTime;int a0=GC.CollectionCount(0),a1=GC.CollectionCount(1),a2=GC.CollectionCount(2);
        var pause=GC.GetTotalPauseDuration();
        long b=Bytes(),t0=Now();
        for(int i=0;i<count;i++){
            if(paced){
                double ms=1000.0*(t0+i*Stopwatch.Frequency/60-Now())/Stopwatch.Frequency;
                if(ms>0)Thread.Sleep(TimeSpan.FromMilliseconds(ms));
            }
            Step(i);
        }
        long elapsed=Now()-t0,traffic=Bytes()-b;
        var cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        Log(new{kind="paced",m,paced,count,load,loadBytes,owned,elapsed,cpuMs,traffic,
            g0=GC.CollectionCount(0)-a0,g1=GC.CollectionCount(1)-a1,g2=GC.CollectionCount(2)-a2,
            pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,updates,latency,acquire,consumer});
        GC.KeepAlive(held);
    }
}
