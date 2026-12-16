using System.Numerics;
using System.Diagnostics;
using SpatialLab.Flow;

namespace SpatialLab.Scaling;

internal static class WeatherRun
{
    internal static float Strength(int kind,double t)=>kind switch
    {
        0=>5, 1=>(float)(1+9*(t%45)/45),
        2 or 5=>(float)(6+3*Math.Sin(t*1.31)+1.7*Math.Cos(t*.43)),
        3=>(float)Math.Clamp(Math.Min((t%5-1)*60,(5-t%5)*6),0,12),
        4=>((int)(t*2)%4) switch {0=>0,1=>5,2=>20,_=>1},
        _=>throw new ArgumentException()
    };

    // Same frame boundaries and edits as SandboxReplay. Authoring is outside console timing.
    internal static WebCase[] Tape()
    {
        var scene=WebCase.Original();
        var world=new OccupancyWorld(scene.Geometry.Lattice);
        for(int z=-32;z<32;z++) for(int y=-8;y<24;y++) for(int x=-32;x<32;x++)
            if(SandboxSeed.Seed(new(x,y,z))) world.StageCell(new(x,y,z),true);
        scene=scene with{Geometry=world.Publish()};
        var tape=new WebCase[2700];
        int edits=0;
        for(int f=0;f<tape.Length;f++)
        {
            int stage=f/540,n=f%540/38;
            if(stage>0 && f%540%38==0)
            {
                if(stage==3)
                {
                    for(int y=1;y<=3;y++) for(int z=-2;z<=-1;z++) world.StageCell(new(-14,y,z),n%2!=0);
                }
                else
                {
                    GridPoint p=stage!=2?new(4,1,9):(n&2)==0?new(8,1,9):new(0,1,11);
                    world.StageCell(p,stage==4?n%2!=0:n%2==0);
                }
                var next=world.Publish();
                if(next.SharesPublicationWith(scene.Geometry)) throw new InvalidOperationException("Missing edit");
                scene=scene with {Geometry=next};
                edits++;
            }
            tape[f]=scene;
        }
        if(edits!=60) throw new InvalidOperationException("Edit schedule");
        return tape;
    }

    internal static Vector3[] Points(int count)
    {
        var rng=new Random(1729);
        var points=new Vector3[count];
        for(int i=0;i<count;i++) points[i]=new(rng.NextSingle()*63-31.5f,rng.NextSingle()*31-7.5f,rng.NextSingle()*63-31.5f);
        return points;
    }

    // Every method receives the same moving probe positions. Actual feedback is tested in Godot.
    internal static WeatherStats Run(WebCase[] tape,int mode,int d,int kind,int hz=10,int count=512,
        int seconds=45,bool mandatory=false,bool profile=false)
    {
        var stats=new WeatherStats();
        var cache=new WeatherCache(mode);
        var points=Points(count);
        var air=new AirSample[count];
        Vector3 sum=default;
        float speed=-1, published=-1;
        for(int frame=0;frame<seconds*60;frame++)
        {
            bool consume=frame%2==1;
            if(frame%(60/hz)==0)
            {
                float next=Strength(kind,frame/60d);
                if(speed!=next) stats.Changes++;
                speed=next;
            }
            if(!consume && (!mandatory || speed==published)) continue;
            var scene=tape[kind==5?frame:0];
            var t=profile?Stopwatch.GetTimestamp():0;
            if(cache.Current.Response is {} r && !r.Input.Geometry.SharesPublicationWith(scene.Geometry)) stats.Invalidations++;
            var v=cache.Bind(scene,d,speed,out var work);
            stats.Observe(speed,ref published,work,profile?Stopwatch.GetElapsedTime(t).TotalMilliseconds:0);
            if(!consume) continue;
            for(int i=0;i<count;i++)
            {
                float x=points[i].X+1f/30;
                points[i].X=x>=32?x-64:x;
            }
            v.Batch(points,air);
            for(int i=0;i<count;i++)
            {
                var vel=v.Smooth(points[i],air[i].Velocity,out _);
                sum+=points[i]+vel/30;
            }
            stats.Samples+=count;
        }
        stats.Checksum=sum.X+sum.Y+sum.Z;
        return stats;
    }
}
internal sealed class WeatherStats
{
    public int Changes,Rebuilds,Hits,Invalidations,Publications,Samples;
    public long Regional,Fine;
    public double WorstMs,RebuildMs,Checksum;
    internal void Observe(float speed,ref float prior,SweepWork? work,double ms)
    {
        if(work!=null)
        {
            Rebuilds++;
            Regional+=work.Queries-work.FineReads;
            Fine+=work.FineReads;
            WorstMs=Math.Max(WorstMs,ms);
            RebuildMs+=ms;
            if(work.Failure!=null) throw new Limit(work.Failure);
        }
        else Hits++;
        if(prior!=speed || work!=null) Publications++;
        prior=speed;
    }
}
