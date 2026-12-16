using System.Diagnostics;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Wind;
using V=System.Numerics.Vector3;

internal sealed partial class SandboxEnvironment
{
    internal sealed class WeatherParticles
    {
        readonly DomainPoint[] points=new DomainPoint[WindParticles+FlowParticles];
        readonly DomainBounds bounds;
        public WeatherParticles(SandboxEnvironment env)
        {
            env._wind.CopyTo(points,0);
            env._flow.CopyTo(points,WindParticles);
            bounds=env._particleBounds;
        }
        public void Advance(WeatherView v)
        {
            for(int i=0;i<points.Length;i++)
            {
                var q=points[i];
                V p=new((float)q.X,(float)q.Y,(float)q.Z);
                var a=v.Sample(p);
                if(a.State==AirState.Unresolved) throw new InvalidOperationException("unavailable");
                var wind=v.Smooth(p,a.Velocity,out _);
                WindAdvection.AdvanceUniform(points.AsSpan(i,1),wind,bounds,1.0/30);
            }
        }
        public void Advance(DirectionView v)
        {
            for(int i=0;i<points.Length;i++)
            {
                var q=points[i];
                V p=new((float)q.X,(float)q.Y,(float)q.Z);
                var a=v.Sample(p);
                if(a.State==AirState.Unresolved) throw new InvalidOperationException("unavailable");
                var wind=v.Smooth(p,a.Velocity);
                WindAdvection.AdvanceUniform(points.AsSpan(i,1),wind,bounds,1.0/30);
            }
        }
        public double Sum()=>points.Sum(p=>p.X+p.Y+p.Z);
    }
}

public partial class SandboxLab
{
    void WeatherReplay(int round,List<object> rows,bool authority=false)
    {
        using var proc=Process.GetCurrentProcess();
        foreach(int d in new[]{16,3})
        foreach(int kind in new[]{0,2,5})
        for(int i=0;i<(authority?3:5);i++)
        {
            int mode=authority?Eligibility.Reader((i+round+kind)%3):(i+round*2+kind)%5;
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
            var cache=new WeatherCache(mode);
            var box=new WindBox(-32,-8,64,32,64,1){Inlet=-32};
            var flow=new ActiveLocalFlow(new LocalFlowField(new FlowField(FlowSource.Uniform(_world.Lattice,V.UnitX),0,4,4))).Acquire();
            var scene=new WebCase("replay",box,_world.View,flow);
            for(int j=0;j<6;j++) cache.Bind(scene,d,j+1,out _);
            cache=new(mode);
            var stats=new WeatherStats();
            float speed=0,prior=-1;
            var cpu=proc.TotalProcessorTime;
            int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
            var pause=GC.GetTotalPauseDuration();
            long allocation=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
            for(int f=0;f<2700;f++)
            {
                if(kind==5 || f<540) OrdinaryFrame(f/60d);
                RefreshPick();
                if(f%3==2) _environment.Advance(.05);
                if(f%5==4) _environment.Publish();
                if(f%6==0)
                {
                    speed=WeatherRun.Strength(kind,f/60d);
                    if(speed!=prior) stats.Changes++;
                }
                if(f%2==0) continue;
                if(!scene.Geometry.SharesPublicationWith(_world.View))
                {
                    scene=scene with{Geometry=_world.View};
                    stats.Invalidations++;
                }
                var v=cache.Bind(scene,d,speed,out var work);
                stats.Observe(speed,ref prior,work,0);
                particles.Advance(v);
                stats.Samples+=512;
            }
            double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            allocation=GC.GetAllocatedBytesForCurrentThread()-allocation;
            if(_studyEdits!=(kind==5?60:0) || stats.Invalidations!=_studyEdits ||
                stats.Rebuilds!=(mode==0 && kind!=0?450+(kind==5?40:0):1+_studyEdits))
                throw new InvalidOperationException($"weather replay {kind} {_studyEdits} {stats.Invalidations} {stats.Rebuilds}");
            rows.Add(new{round,d,kind,mode,ms,cpu=(proc.TotalProcessorTime-cpu).TotalMilliseconds,allocation,
                pause=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,g0=GC.CollectionCount(0)-a,
                g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c,stats,checksum=particles.Sum()});
        }
    }
}
