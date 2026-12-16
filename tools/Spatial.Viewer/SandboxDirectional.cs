using System.Diagnostics;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Wind;
using V=System.Numerics.Vector3;

public partial class SandboxLab
{
    void DirectionalReplay(int round,List<object> rows)
    {
        using var proc=Process.GetCurrentProcess();
        var begin=Stopwatch.GetTimestamp();
        foreach(int d in new[]{16,3})
        for(int kind=0;kind<=4;kind++)
        for(int i=0;i<(kind==4?8:4);i++)
        {
            int slot=(i+round+kind)%(kind==4?8:4);
            int id=1+slot%4;
            bool eager=slot<4;
            _studyActive=true;
            _world=new SandboxWorld(_size);
            _environment=new(_effects,_world,0,reuseDisplays:_environment);
            _environment.StartDemo();
            _environment.Advance(0);
            _environment.Publish();
            UpdateDoor(6);
            _studyEdits=0;
            _stage="A-navigation";
            _nextAction=9;
            var particles=new SandboxEnvironment.WeatherParticles(_environment);
            var box=new WindBox(-32,-8,64,32,64){Inlet=-32};
            var flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(FlowSource.Uniform(_world.Lattice,V.UnitZ),0,4,4))).Acquire();
            var scene=new WebCase("directional replay",box,_world.View,flow);
            var warm=new DirectionCache();
            for(int j=0;j<6;j++) warm.Bind(scene,d,id,j*69,5);
            var cache=new DirectionCache(detail:true);
            var cpu=proc.TotalProcessorTime;
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            var pause=GC.GetTotalPauseDuration();
            long allocation=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
            double heading=0;
            float speed=0;
            for(int f=0;f<2700;f++)
            {
                if(kind==4 || f<540) OrdinaryFrame(f/60d);
                RefreshPick();
                if(f%3==2) _environment.Advance(.05);
                if(f%5==4) _environment.Publish();
                if(f%6==0) (heading,speed)=DirectionCache.Weather(kind,f/60d);
                if(f%2==0) continue;
                if(!scene.Geometry.SharesPublicationWith(_world.View)) scene=scene with{Geometry=_world.View};
                var view=cache.Bind(scene,d,id,heading,speed,eager);
                particles.Advance(view);
            }
            double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocation=GC.GetAllocatedBytesForCurrentThread()-allocation;
            if(_studyEdits!=(kind==4?60:0) || cache.Invalidations!=_studyEdits ||
                eager && cache.Misses!=(_studyEdits+1)*(id<3?4:8)) throw new InvalidOperationException("directional replay");
            double work=(proc.TotalProcessorTime-cpu).TotalMilliseconds;
            var waits=cache.Waits.Order().ToArray();
            double P(double q)=>waits[(int)Math.Ceiling(q*waits.Length)-1];
            rows.Add(new{round,d,kind,id,eager,ms,cpu=work,cpuPerSecond=work/45,frame=ms/2700,allocation,
                pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,g0=GC.CollectionCount(0)-a,
                g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c,cache.Initial,cache.Solves,cache.Waits,
                p50=P(.5),p95=P(.95),p99=P(.99),max=waits[^1],later=waits.Sum()-cache.Initial,
                residual=ms-waits.Sum(),cache.Hits,cache.Misses,cache.Invalidations,cache.Queries,samples=691200,checksum=particles.Sum()});
            if(Stopwatch.GetElapsedTime(begin).TotalMinutes>10) throw new TimeoutException();
        }
    }
}
