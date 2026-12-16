using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void HeatStress()
    {
        List<object> rows=[];
        var empty=HeatExperiment.Empty();
        foreach(string scene in new[]{"air","wall","duct","shop"})
        foreach(int h in scene=="air"?new[]{1,2,4}:new[]{1})
        foreach(int model in scene=="air"?new[]{1}:new[]{2,3})
        {
            var s=scene switch{"air"=>empty,"shop"=>HeatExperiment.Shop(0),_=>DirectionalScenes.Get(scene)};
            var e=new HeatExperiment(s,p=>p.X>=-6&&p.X<0?50:20,h);
            var f=e.Field;
            var q=e.Prepare(model,s.Box.Axis,profile:true);
            double maxV=0;
            if(e.Wind!=null)
            {
                var v=e.Wind.Acquire(1);
                for(int i=0;i<e.Grid.Count;i++)
                    maxV=Math.Max(maxV,v.Sample(HeatExperiment.Point(e.Center(i))).Velocity.Length());
            }
            else maxV=1;
            foreach(double speed in new[]{0,.25,1,5,10,20,40})
            {
                double limit=f.Limit(q,speed);
                var w=new AirWork();
                long start=Stopwatch.GetTimestamp();
                int steps=f.Transport(q,speed,1,20,work:w);
                long ticks=Stopwatch.GetTimestamp()-start;
                var v=f.Publish();
                double error=AuditHeat(e,v);
                var m=v.Measure();
                double outFraction=speed*q.MaxOut/(steps*h*h*h);
                Check(outFraction<=.8+1e-14 && Math.Abs(v.SimulationSeconds-Math.Round(v.SimulationSeconds))<1e-8,"CFL");
                Check(model==2 || m.MinCelsius>=20-1e-6&&m.MaxCelsius<=50+1e-6,"stress extrema");
                rows.Add(new{scene,h,model,speed,peak=speed*maxV,q.MaxOut,limit=double.IsFinite(limit)?limit:(double?)null,
                    steps,ticks,outFraction,m,error,w.LimitTicks,w.TransportTicks,w.Thermal.ExchangeTicks,
                    active=q.Active.Length,q.Inspected,e.Samples,e.SampleTicks,e.FaceTicks,e.WeatherTicks});
            }
            CheckHeatBudget(f.Substeps);
            Save("heatStress",new{rows,checks,heatSteps,Stopwatch.Frequency});
        }
    }

    static void HeatAngles()
    {
        List<object> rows=[];
        foreach(string name in new[]{"wall","sealed","room"})
        {
            var scene=DirectionalScenes.Get(name);
            var cache=new DirectionCache();
            foreach(int id in new[]{2,4})
            foreach(double angle in new[]{22.5,45,67.5})
            foreach(bool smooth in new[]{false,true})
            {
                var v=cache.Bind(scene,16,id,angle,1,false);
                AirSample Read(Vector3 p)
                {
                    var raw=v.Sample(p);
                    if(!smooth) return raw;
                    // Average the eight quarter-offset interpolants within the cell.
                    Vector3 sum=default;
                    for(int i=0;i<8;i++)
                    {
                        var r=p+new Vector3((i&1)*.5f-.25f,((i>>1)&1)*.5f-.25f,((i>>2)&1)*.5f-.25f);
                        sum+=v.Smooth(r,raw.Velocity);
                    }
                    return new(sum/8,raw.State);
                }
                var e=new HeatExperiment(scene,_=>50);
                var q=e.Reconstruct(Read,0,false);
                var div=Divergence(e,q,1);
                int aperture=e.Grid.Locate(new(.5,.5,.5));
                double normal=q.Active.Where(f=>f.B==aperture&&f.Axis==3).Sum(f=>f.Q);
                e.Field.Transport(q,1,10,50);
                var m=e.Field.Publish().Measure();
                var plume=new HeatExperiment(scene,p=>p.Z is >=-8 and <-4 && Math.Abs(p.X)<3 && Math.Abs(p.Y)<3?50:20);
                var plan=plume.Reconstruct(Read,0,false);
                plume.Field.Transport(plan,1,10,20);
                double downstream=0,interior=0;
                for(int i=0;i<e.Grid.Count;i++)
                {
                    var p=e.Center(i);
                    if(p.Z>=1) downstream+=(plume.Field.Celsius(i)-20)*1000;
                    if(Math.Abs(p.X)<4&&Math.Abs(p.Y)<4&&Math.Abs(p.Z)<4)
                        interior+=Math.Abs(plume.Field.Celsius(i)-20)*1000;
                }
                Check(name!="sealed" || downstream==0,"sealed");
                Check(name!="room" || interior==0,"isolated");
                rows.Add(new{name,id,angle,smooth,normal,div,m,drift=Math.Max(50-m.MinCelsius,m.MaxCelsius-50),
                    downstream,interior,error=AuditHeat(plume,plume.Field.Publish())});
                CheckHeatBudget(e.Field.Substeps+plume.Field.Substeps);
            }
            Save("heatAngles",new{checks,rows,heatSteps});
        }
    }
}
