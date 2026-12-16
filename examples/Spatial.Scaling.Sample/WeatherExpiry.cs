using SpatialLab.Downstream;
using SpatialLab.Flow;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{
    static void ExpiryScreen()
    {
        List<object> cases=[],directions=[];
        foreach(int d in new[]{16,3})
        {
            foreach(int axis in new[]{1,-1,3,-3})
            {
                var scene=WebCase.Original(axis);
                var r=new WeatherResponse(scene,d,4,1,out var unit,out _,out _);
                Check(scene.Options(d) is {Local:true,Windows:WindowMode.C,Filter:ScalarFilter.FXA} &&
                    unit.Recovery>0 && unit.Adjusted>0,"local eligibility");
                var cache=new WeatherCache(0);
                foreach(float speed in new[]{0,.0001f,.001f,.01f,.1f,MathF.BitDecrement(.25f),.25f,MathF.BitIncrement(.25f),
                    .5f,.75f,1,1.3f,2,3.7f,5,7.3f,10,17.9f,20,40})
                {
                    var v=r.Acquire(speed);
                    var full=new WeatherResponse(scene,d,0,speed,out var w,out _,out var built);
                    var alternative=speed<.25f?cache.Bind(scene,d,speed,out _):v;
                    var field=built!.Data;
                    double peak=0,sum=0,policy=0;
                    int count=0,states=0,kPeak=0;
                    for(int i=0;i<field.Length;i++)
                    {
                        var pos=CenterOf(scene.Box,i);
                        var a=field[i];var b=v.Sample(pos);var c=alternative.Sample(pos);
                        if(!WebField.Equal(a,b)) count++;
                        if(a.State!=b.State) states++;
                        if(speed<.25f) Check(WebField.Equal(c,a),"fallback");
                        double e=Vector3.Distance(a.Velocity,b.Velocity);
                        if(e>peak){peak=e;kPeak=i;}
                        sum+=e*e;
                        policy=Math.Max(policy,Vector3.Distance(a.Velocity,c.Velocity));
                    }
                    directions.Add(new{axis,d,speed,count,states,peak,kPeak,policy,local=speed==0?0:peak/speed,
                        rms=speed==0?0:Math.Sqrt(sum/field.Length)/speed,w.Exchanges,w.Tiny,w.Expired,w.Splits,w.Merges,w.Adjusted,w.Recovery,w.Supplied,w.Damped});
                }
            }
            foreach(string name in new[]{"pair","interior","roof","south"})
            {
                var s=new WindScene(name=="pair"?new(0,0,2,1,32):new(0,0,8,8,32));
                s.Put(name=="pair"?0:3,name=="pair"?0:3,4,true);
                if(name=="roof") for(int z=4;z<32;z++) s.Put(3,6,z,true);
                s.Publish();
                var scene=name=="south"?WebCase.Original(-3):WebCase.Scene(name,s);
                var b=scene.Box;
                foreach(float speed in new[]{5e-10f,MathF.BitIncrement(5e-10f),8e-10f,MathF.BitIncrement(8e-10f),.25f,1f,2f})
                {
                    var ws=new WindowStats(b.Area,true);
                    var w=new SweepWork{Windows=ws,Prescribed=speed*b.Area};
                    List<object> planes=[];
                    int lane=name=="pair"?0:27;
                    var probe=new ScalingProbe(b.Length,false,false,false,Stopwatch.GetTimestamp()){
                        InspectWindow=(k,expiry,input)=>{
                            planes.Add(new{k,remaining=Math.Max(0,expiry[lane]-k),neighbor=Math.Max(0,expiry[lane+1]-k),
                                active=expiry.Count(t=>t>k),wind=input[lane]/speed,adjacent=input[lane+1]/speed,
                                w.Exchanges,w.Recovery,w.Merges,w.Splits,w.Tiny,w.Starts,w.Expired});
                        }};
                    var cap=new WindCapture(true);
                    var field=new WindSweep(b,scene.Geometry,speed,scene.Options(d),w,probe,cap).Build();
                    var restores=cap.Records.Where(e=>e.Role==Mark.Restore).ToArray();
                    foreach(var m in restores)
                        Check(m.After==(m.Steps==1?speed:m.Before+(speed-m.Before)/m.Steps),"recovery equation");
                    if(name=="roof") Check(!restores.Any(m=>m.I==lane),"roof mask");
                    cases.Add(new{name,d,speed,planes,ws.Active,ws.PositiveExposed,ws.FinalSteps,ws.EligibilityHash,
                        supplied=w.Supplied/speed,damped=w.Damped/speed,first=cap.Records.FirstOrDefault(e=>e.Role==Mark.Exchange),
                        tail=field[^b.Area..].Max(a=>a.Velocity.Length())/speed});
                }
            }
        }
        Save("expiry",cases);Save("cardinal",directions);
        Console.WriteLine($"PASS expiry {checks}");
    }
}
