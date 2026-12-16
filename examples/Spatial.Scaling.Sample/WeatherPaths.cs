using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Numerics;

internal static partial class Program
{
    static void WeatherTracks()
    {
        List<object> results=[];
        foreach(string name in new[]{"wall","sealed","duct","posts"})
        foreach(int d in new[]{16,3})
        foreach(bool smooth in new[]{false,true})
        {
            var s=WebFixtures.Make(name);
            var unit=new WeatherResponse(s,d,4,1,out _,out _,out _);
            const int count=256;
            var points=new Vector3[2,count];
            var cross=new int[2,count];
            var attempts=new int[2];
            var b=s.Box;
            var random=new Random(1729);
            for(int i=0;i<count;i++)
                points[0,i]=points[1,i]=new(b.X+.01f+random.NextSingle()*(b.Width-.02f),
                    b.Y+.01f+random.NextSingle()*(b.Height-.02f),2.5f);
            double peak=0;
            for(int tick=0;tick<360;tick++)
            {
                float speed=WeatherRun.Strength(2,tick/30d);
                var reference=new WeatherResponse(s,d,0,speed,out _,out _,out _);
                var dense=reference.Dense!;
                for(int m=0;m<2;m++)
                {
                    var v=(m==0?reference:unit).Acquire(speed);
                    int stopped=0,pass=0,bypass=0,down=0;
                    double transit=0,downstream=0;
                    Vector3 sum=default;
                    double squares=0;
                    List<int> times=[];
                    for(int i=0;i<count;i++)
                    {
                        for(int sub=0;sub<2;sub++)
                        {
                            var p=points[m,i];
                            var a=v.Sample(p);
                            if(a.State<=AirState.Solid) break;
                            var vel=smooth?v.Smooth(p,a.Velocity,out _):a.Velocity;
                            var next=p+vel/60;
                            if(WindTracks.Sweep(dense,p,next)<=AirState.Solid){attempts[m]++;break;}
                            if(p.Z<8 && next.Z>=8)
                            {
                                var hit=Vector3.Lerp(p,next,(8-p.Z)/(next.Z-p.Z));
                                bool exterior=name=="wall" && (hit.X< -3 || hit.X>=4 || hit.Y< -3 || hit.Y>=4);
                                cross[m,i]=(tick*2+sub+1)*(exterior?-1:1);
                            }
                            points[m,i]=next;
                        }
                        var q=points[m,i];
                        if(m==1) peak=Math.Max(peak,Vector3.Distance(points[0,i],q));
                        if(cross[m,i]>0) pass++;
                        if(cross[m,i]<0) bypass++;
                        if(cross[m,i]!=0){transit+=Math.Abs(cross[m,i]);times.Add(Math.Abs(cross[m,i]));}
                        var sample=v.Sample(q);
                        if(sample.State==AirState.Still) stopped++;
                        if(q.Z>9 && q.Z<b.Length){down++;downstream+=sample.Velocity.Z;}
                        sum+=q;squares+=q.LengthSquared();
                    }
                    Check(name!="sealed" || pass+bypass==0,"sealed crossing");
                    times.Sort();
                    if(tick%30==29)
                    {
                        sum/=count;
                        results.Add(new{name,d,smooth,tick,speed,m,sum,spread=Math.Sqrt(Math.Max(0,squares/count-sum.LengthSquared())),
                            opening=pass/(double)count,bypass=bypass/(double)count,seconds=transit/60/Math.Max(1,pass+bypass),
                            median=times.Count==0?0:times[times.Count/2]/60d,stopped,attempts=attempts[m],acceptedBlocked=0,
                            down,downstream=downstream/Math.Max(1,down),peak});
                    }
                }
            }
        }
        Save("paths",results);
        Console.WriteLine($"PASS history and tracks {checks}");
    }
}
