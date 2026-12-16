using SpatialLab;
using SpatialLab.Scaling;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static object Tracks(DownstreamView v,List<Vector3> release,int policy,float pitch,float wall)
    {
        int initialFallback=0,blockedStarts=0;
        int trapped=0,unresolved=0,attempts=0,stationary=0,passed=0,sharp=0;
        long reads=0,fallbacks=0,ticks=0,moves=0;
        double xsum=0,ss=0;
        foreach(var initial in release)
        {
            var p=initial;
            var last=Vector3.Zero;
            int stop=0;
            bool crossed=false;
            var at=v.Sample(p);
            if(at.State==AirState.Solid) {blockedStarts++;trapped++;continue;}
            if(policy==1)
            {
                long a=0,b=0;
                Check(WindTracks.Smooth(v,p,at.Velocity,out _)==Sampling.Read(v,p,policy,ref a,ref b),"smooth parity");
            }
            for(int i=0;i<3840;i++)
            {
                if(v.Sample(p).State<=AirState.Solid){unresolved++;break;}
                long old=fallbacks;
                long begin=Stopwatch.GetTimestamp();
                var velocity=Sampling.Read(v,p,policy,ref reads,ref fallbacks);
                ticks+=Stopwatch.GetTimestamp()-begin;
                moves++;
                if(i==0 && fallbacks!=old) initialFallback++;
                if(i==0 && velocity.Length()<=.05f) stationary++;
                if(last!=default && velocity!=default && WindTracks.Angle(last,velocity)>60) sharp++;
                last=velocity;
                var next=p+velocity/(120*pitch);
                var hit=WindTracks.Sweep(v,p,next);
                if(hit<=AirState.Solid)
                {
                    if(hit==AirState.Solid) attempts++; else unresolved++;
                    stop++;break;
                }
                if(p==next){stop++;break;}
                p=next;
                if(!crossed && p.Z*pitch>=wall+1)
                {
                    crossed=true;passed++;xsum+=p.X*pitch;ss+=p.X*p.X*pitch*pitch;
                }
                if(p.Z>=v.Box.Length) break;
                Check(v.Sample(p).State>AirState.Solid,"invalid accepted motion");
                if(i==3839 && !crossed) stop++;
            }
            if(stop>0) trapped++;
        }
        return new{policy,initialFallback,blockedStarts,points=release.Count,stationary,trapped,passed,attempts,unresolved,sharp,reads,fallbacks,moves,
            sampleMs=Ms(ticks),centroid=passed==0?0:xsum/passed,spread=passed==0?0:Math.Sqrt(Math.Max(0,ss/passed-Math.Pow(xsum/passed,2)))};
    }
    static List<Vector3> Sheet(Case c)
    {
        List<Vector3> list=[];
        for(int i=0;i<16;i++) for(int j=0;j<8;j++)
            list.Add(new Vector3((i+.5f)*c.Width/16,(j+.5f)*c.Height/8,6.5f)/(float)c.Pitch);
        return list;
    }
    static void Samplers()
    {
        var w=WindScene.Wall();
        var view=w.Bind(new SweepOptions(Upstream:2,BlendOnly:true,Spread:16,Exterior:true){Local=true});
        List<Vector3> points=[];
        foreach(var dir in new[]{Vector3.UnitX,-Vector3.UnitX,Vector3.UnitY,-Vector3.UnitY})
            for(int x=-2;x<=2;x++) for(int y=-2;y<=2;y++) for(int z=-2;z<=2;z++)
                points.Add(new Vector3(.5f,.5f,7.5f)+dir*2+new Vector3(x,y,z)*.2f);
        var check=new World(Case.Check());
        var e=new Solve(check,"E","A");
        List<object> rows=[];
        foreach(int policy in new[]{0,1,2})
        {
            rows.Add(new{fixture="wall",result=Tracks(view,points,policy,1,8)});
            rows.Add(new{fixture="checker",result=Tracks(e.View!,Sheet(check.C),policy,1,8)});
        }
        // Independently construct an isolated diagonal with very large values behind a barrier.
        foreach(var invalid in new[]{AirState.Solid,AirState.Unresolved})
        {
            AirSample[] data=Enumerable.Repeat(new AirSample(Vector3.UnitX*99,AirState.Modified),8).ToArray();
            data[0]=new(Vector3.UnitZ,AirState.Exposed);
            foreach(int j in new[]{1,2,4}) data[j]=new(default,invalid);
            var tiny=new DownstreamView(w.Geometry,w.Flow,new(0,0,2,2,2),data);
            long count=0,fall=0;
            Check(Sampling.Read(tiny,new(.99f,.99f,.99f),2,ref count,ref fall)==Vector3.UnitZ,"corner leak");
            data=(AirSample[])data.Clone();
            data[1]=new(Vector3.UnitY,AirState.Modified);
            tiny=new DownstreamView(w.Geometry,w.Flow,new(0,0,2,2,2),data);
            var sample=Sampling.Read(tiny,new(.9f,.9f,.5f),2,ref count,ref fall);
            Check(sample.X==0 && sample.Y>0 && sample.Z>0,"one-sided support");
        }
        Save("samplers",rows);
        Console.WriteLine($"Sampler and resolution checks {checks}");
    }
    static void Resolution()
    {
        List<object> results=[];
        Case spec=Case.Posts("resolution") with {Width=16,Length=32,Size=1,Pitch=.25};
        var fine=new World(spec);
        var reference=new Solve(fine,"E","A");
        double flux=0;
        foreach(double pitch in new[]{.25,.5,1,2,4})
        {
            var s=new World(spec with{Pitch=pitch});
            var a=EnvironmentRow(s,"E","A",0,null,out var adaptive);
            var u=EnvironmentRow(s,"E","U2",0,adaptive,out var candidate);
            double error=0,opening=0;
            int count=0,missed=0,extra=0,still=0;
            for(int z=0;z<spec.L;z++) for(int y=0;y<spec.H;y++) for(int x=0;x<spec.W;x++)
            {
                Vector3 p=new Vector3(x+.5f,y+.5f,z+.5f)*.25f;
                var expected=reference.View!.Sample(p*4);
                var got=candidate.View!.Sample(p/(float)pitch);
                if(expected.State==AirState.Solid)
                {
                    if(got.State!=AirState.Solid) missed++;
                    continue;
                }
                if(got.State==AirState.Solid) extra++;
                if(got.State==AirState.Still) still++;
                if(z==32 && p.X>=4.5f && p.X<11.5f) opening+=got.Velocity.Z/16;
                error+=Vector3.DistanceSquared(got.Velocity,expected.Velocity);count++;
            }
            if(pitch==.25) flux=opening;
            double rms=Math.Sqrt(error/count),falseBlock=(double)extra/count;
            Check(missed==0,"coarse erased geometry");
            results.Add(new{pitch,s.GenerationMs,s.OccupancyMs,occupied=s.Cells.Count,rms,falseBlock,missed,
                opening,stillM3=still/64d,pass=falseBlock<=.05 && rms<=.25 && Math.Abs(opening-flux)<=Math.Max(.01,.1*flux),
                a,u,motion=Tracks(candidate.View!,Sheet(s.C),1,(float)pitch,8)});
        }
        Save("resolution",results);
    }

    static void Simple()
    {
        var s=new World(Case.Posts());
        List<object> rows=[];
        foreach(bool shelter in new[]{false,true})
        {
            var m=new Meter();
            long reads=0;
            double sum=0;
            for(int k=0;k<4096;k++)
            {
                int x=k%32,y=k/32%8,z=(k*53+k/7)%48;
                bool clear=true;
                if(shelter)
                    for(int j=z;j>=0;j--)
                    {
                        reads++;
                        if(s.Geometry.GetCell(new(x,y,j))!=PointOccupancy.Empty) {clear=false;break;}
                    }
                if(clear) sum++;
            }
            rows.Add(new{shelter,reads,sum,costs=m.Stop()});
        }
        Save("simple",rows);
    }
}
