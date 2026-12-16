using SpatialLab.Flow;
using SpatialLab.Scaling;
using SpatialLab.Downstream;
using System.Numerics;

internal static partial class Program
{
    static void AuthorityPaths()
    {
        List<object> rows=[],steps=[];
        const int n=256;
        foreach(int axis in new[]{-1,-3})
        {
            var closed=WebCase.Original(axis);
            var open=WebCase.Original(axis,true);
            var b=closed.Box;
            int face=axis==-1?33:25;
            float left=axis==-1?-9:-14,right=axis==-1?7:-1;
            var local=b with{Inlet=0,Axis=3};
            // Same occupied bit for a given local cell index. Only the state
            // is consumed by WindTracks.Sweep. No world-facing lookup here.
            DownstreamView Collision(WebCase s)=>new(s.Geometry,s.Flow,local,s.Solve(16,false).Data);
            var fixedWall=Collision(closed);
            var door=Collision(open);
            foreach(int schedule in new[]{0,1,3,4,5})
            {
                var random=new Random(1729);
                var tracks=new Vector3[6,n];
                var times=new int[6,n];
                int[] attempts=new int[6],entered=new int[6],engulfed=new int[6];
                double[] divergence=new double[6];
                for(int i=0;i<n;i++)
                {
                    float x=i%4==0?(axis==-1?1:-11)+2*random.NextSingle():left-3+(right-left+6)*random.NextSingle();
                    var pos=new Vector3(x,i%4==0?4+2*random.NextSingle():1.2f+6.5f*random.NextSingle(),face-5.5f);
                    for(int j=0;j<6;j++) tracks[j,i]=pos;
                }
                var caches=new[]{new WeatherCache(0),new WeatherCache(4),new WeatherCache(5)};
                WeatherView[] current=new WeatherView[3];
                for(int frame=0;frame<120;frame++)
                {
                    double t=frame/10d;
                    float speed=schedule==1?(float)(.25+19.75*(1-Math.Cos(t*Math.PI/6))*.5):
                        schedule==4?new[]{0,.25f,.5f,.75f,1,2,3.7f,5,10,20,1,0}[frame/10]:WeatherRun.Strength(schedule,t);
                    bool edit=schedule==5 && frame is >=30 and <80;
                    var scene=edit?open:closed;
                    var collision=edit?door:fixedWall;
                    for(int m=0;m<3;m++)
                    {
                        var old=current[m];
                        var v=current[m]=caches[m].Bind(scene,16,speed,out var work);
                        if(m!=0) Check((work!=null)==(frame==0 || schedule==5 && frame is 30 or 80),"history edit");
                        double jump=0,shape=0,peak=0,past=0;
                        for(int i=0;i<b.Area*b.Length;i++)
                        {
                            var pos=CenterOf(b,i);
                            var a=v.Sample(pos).Velocity;
                            peak=Math.Max(peak,Vector3.Distance(a,current[0].Sample(pos).Velocity));
                            if(frame==0) continue;
                            var prior=old.Sample(pos).Velocity;
                            double e=Vector3.Distance(prior,a);
                            jump=Math.Max(jump,e);
                            if(i/b.Area>face) past=Math.Max(past,e);
                            if(speed>0 && old.Strength>0) shape=Math.Max(shape,Vector3.Distance(prior/old.Strength,a/speed));
                        }
                        steps.Add(new{axis,schedule,frame,m,edit,speed,peak,jump,past,shape,build=work!=null});
                    }

                    for(int sub=0;sub<12;sub++)
                    for(int j=0;j<6;j++)
                    {
                        int m=j%3;
                        var v=current[m];
                        int stopped=0,passed=0,bypass=0,inside=0,down=0;
                        Vector3 total=default;
                        double squares=0,mean=0;
                        List<int>? arrivals=sub==11?new():null;
                        for(int i=0;i<n;i++)
                        {
                            var p=tracks[j,i];
                            var world=b.World(p+Vector3.UnitZ*b.Inlet);
                            var sample=v.Sample(world);
                            if(sample.State==AirState.Solid && sub==0 && frame is 30 or 80 && schedule==5) engulfed[j]++;
                            var vel=sample.State<=AirState.Solid?default:b.Local(j<3?sample.Velocity:v.Smooth(world,sample.Velocity,out _));
                            if(vel==default) stopped++;
                            var next=p+vel/120;
                            if(WindTracks.Sweep(collision,p,next)<=AirState.Solid){attempts[j]++;next=p;}
                            if(next!=p && collision.Sample(next).State==AirState.Solid) entered[j]++;
                            if(speed==0 && next!=p) throw new InvalidDataException("calm motion");
                            if(p.Z<face && next.Z>=face && times[j,i]==0)
                            {
                                var xy=Vector3.Lerp(p,next,(face-p.Z)/(next.Z-p.Z));
                                bool exterior=xy.X<left || xy.X>=right || xy.Y>=9;
                                times[j,i]=(frame*12+sub+1)*(exterior?-1:1);
                            }
                            tracks[j,i]=next;
                            divergence[j]=Math.Max(divergence[j],Vector3.Distance(next,tracks[j-j%3,i]));
                            if(sub!=11) continue;
                            if(times[j,i]>0) passed++;
                            if(times[j,i]<0) bypass++;
                            if(times[j,i]!=0){arrivals!.Add(Math.Abs(times[j,i]));mean+=Math.Abs(times[j,i]);}
                            if(next.Z>=face+1) down++;
                            if(next.Z>face && next.X>=left && next.X<right && next.Y<9) inside++;
                            total+=next;squares+=next.LengthSquared();
                        }
                        if(sub!=11) continue;
                        arrivals!.Sort();
                        var centroid=total/n;
                        int count=arrivals.Count;
                        double median=count==0?0:(arrivals[count/2]+arrivals[(count-1)/2])/240d;
                        rows.Add(new{axis,schedule,frame,m,smooth=j>=3,speed,centroid,spread=Math.Sqrt(Math.Max(0,squares/n-centroid.LengthSquared())),
                            stopped,passed,bypass,inside,down,mean=mean/(120*Math.Max(1,count)),median,divergence=divergence[j],
                            attempted=attempts[j],accepted=entered[j],engulfed=engulfed[j]});
                    }
                }
                Check(entered.All(v=>v==0),"accepted solid crossing");
                Console.WriteLine($"PASS paths {axis} W{schedule}");
            }
            Save("sheets",rows);Save("ramp",steps);
        }
    }
}
