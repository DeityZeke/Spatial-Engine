using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static void MotionD()
    {
        List<object> rows=[],traces=[],particles=[];
        var shop=DirectionalScenes.Get("ordinary");
        var points=WeatherRun.Points(512);
        foreach(int d in RecoveryD)
        {
            var cache=new DirectionCache();
            cache.Bind(shop,d,4,0,1);
            int before=cache.Misses;
            foreach(int id in new[]{1,2,3,4})
            foreach(var kind in new[]{"slow","moderate","rapid","osc45","osc90","wrap","step90","step180","gradual","restart","combined","limits"})
            {
                int frames=kind switch{"slow"=>600,"moderate"=>150,"rapid"=>50,"limits"=>51,_=>100};
                List<double> deltas=[],angles=[];
                DirectionView previous=default;
                int calm=0,weak=0;
                double minimum=double.MaxValue,maximum=0,sector=0;
                for(int frame=0;frame<=frames;frame++)
                {
                    double t=frame/10d;
                    double a=kind switch{
                        "osc45"=>45+4*Math.Sin(t*3),"osc90"=>90+4*Math.Sin(t*3),
                        "wrap"=>frame%3-1,"step90"=>frame<50?0:90,"step180"=>frame<50?0:180,
                        "gradual"=>frame*1.8,"restart"=>frame<50?15:210,
                        "limits"=>(frame/3)*22.5+(frame%3-1)*1e-6,
                        _=>360d*frame/frames};
                    float speed=kind switch{"slow"=>1,"rapid"=>20,"restart" when frame is >=25 and <=75=>0,
                        "combined"=>WeatherRun.Strength(2,t),_=>5};
                    var view=cache.Bind(shop,d,id,a,speed);
                    double maxStep=0;
                    int wake=0,stopped=0;
                    foreach(var p in points)
                    {
                        var v=view.Sample(p,out var raw);
                        if(v.State<=AirState.Solid) continue;
                        var u=v.Velocity;
                        Check(Heading.Squared(u)<=16d*speed*speed,"temporal bound");
                        if(speed>0)
                        {
                            if(Vector3.Dot(u,Heading.Unit(a))<.9*speed) wake++;
                            minimum=Math.Min(minimum,u.Length()/speed);maximum=Math.Max(maximum,u.Length()/speed);
                            if(u.Length()<.01*speed)
                            {
                                stopped++;
                                if(view.First.Read(p).Velocity.Length()>.01 && view.Second.Read(p).Velocity.Length()>.01) weak++;
                            }
                        }
                        else {calm++;Check(u==default,"calm");}
                        if(frame==0 || kind=="limits" && frame%3==0) continue;
                        var old=previous.Sample(p).Velocity;
                        double diff=Vector3.Distance(old,u);
                        deltas.Add(diff);maxStep=Math.Max(maxStep,diff);
                        if(old.Length()>.01*previous.Speed && u.Length()>.01*speed) angles.Add(Degrees(old,u));
                    }
                    if(frame>0 && (previous.Weights.A!=view.Weights.A || previous.Weights.B!=view.Weights.B))
                        sector=Math.Max(sector,maxStep);
                    traces.Add(new{d,id,kind,frame,a,speed,wake,stopped,maxStep});
                    previous=view;
                }
                rows.Add(new{d,id,kind,frames,calm,weak,minimum,maximum,sector,median=PctD(deltas,.5),
                    p95=PctD(deltas,.95),peak=PctD(deltas,1),angle95=PctD(angles,.95),angleMax=PctD(angles,1)});
            }
            Check(cache.Misses==before,"warm rotation");
            Save("motionD",rows);Save("probesD",traces);
        }
        var wall=DirectionalScenes.Get("wall");
        var collision=Heading.Prepare(wall,16,90,true).Dense!;
        const int n=256;
        foreach(int d in RecoveryD)
        foreach(double angle in new[]{22.5,45,67.5})
        {
            var cache=new DirectionCache();
            var reference=Heading.Prepare(wall,d,angle).Acquire(5);
            var heading=Heading.Unit(angle);
            foreach(bool smooth in new[]{false,true})
            {
                var original=new Vector3[240,n];
                for(int id=0;id<=4;id++)
                {
                    var view=id==0?reference:cache.Bind(wall,d,id,angle,5);
                    var rng=new Random(1729);
                    var pos=new Vector3[n];
                    var last=new Vector3[n];
                    var crossed=new bool[n];
                    for(int i=0;i<n;i++)
                    {
                        float width=i%4==0?.45f:5;
                        pos[i]=new Vector3(.5f+(2*rng.NextSingle()-1)*width,.5f+(2*rng.NextSingle()-1)*width,.5f)-heading*6;
                    }
                    int attempted=0,accepted=0,turns=0,hole=0,exterior=0,first=0;
                    double divergence=0;
                    List<double> arrival=[];
                    for(int frame=0;frame<240;frame++)
                    {
                        int stopped=0;
                        Vector3 sum=default;
                        double sq=0;
                        for(int i=0;i<n;i++)
                        {
                            var p=pos[i];
                            var a=view.Sample(p);
                            var v=smooth?view.Smooth(p,a.Velocity):a.Velocity;
                            if(v.Length()<.05) stopped++;
                            if(last[i].Length()>=.05 && v.Length()>=.05 && Degrees(last[i],v)>60) turns++;
                            last[i]=v;
                            var next=p+v/120;
                            var hit=WindTracks.Sweep(collision,p,next);
                            if(hit<=AirState.Solid){if(hit==AirState.Solid) attempted++;next=p;}
                            if(next!=p && collision.Sample(next).State==AirState.Solid) accepted++;
                            if(!crossed[i] && p.Z<0 && next.Z>=0)
                            {
                                var e=Vector3.Lerp(p,next,-p.Z/(next.Z-p.Z));
                                if(e.X>=0 && e.X<1 && e.Y>=0 && e.Y<1) hole++;
                                else if(e.X< -3 || e.X>=4 || e.Y< -3 || e.Y>=4) exterior++;
                                else accepted++;
                                crossed[i]=true;
                                arrival.Add((frame+1)/120d);
                            }
                            if(first==0 && next.Z>=1) first=frame+1;
                            if(id==0) original[frame,i]=next;
                            divergence=Math.Max(divergence,Vector3.Distance(next,original[frame,i]));
                            pos[i]=next;sum+=next;sq+=next.LengthSquared();
                        }
                        if(frame%12!=11) continue;
                        var centroid=sum/n;
                        particles.Add(new{d,id,angle,smooth,frame,n,centroid,spread=Math.Sqrt(Math.Max(0,sq/n-centroid.LengthSquared())),
                            stopped,attempted,accepted,turns,hole,exterior,first=first/120d,mean=arrival.Count>0?arrival.Average():0,
                            median=PctD(arrival,.5),divergence,engulfed=0});
                    }
                    Check(accepted==0,"accepted solid");
                }
            }
            Save("particlesD",particles);
        }
        Console.WriteLine($"PASS motion {checks} checks");
    }
}
