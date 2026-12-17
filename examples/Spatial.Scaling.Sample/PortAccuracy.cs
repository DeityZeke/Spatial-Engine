using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void PortAccuracy()
    {
        List<object> rows=[];
        List<string> errors=[];
        void SaveRows()=>Save("portAccuracy",new{rows,errors,checks,portSteps,Stopwatch.Frequency});
        void Run(string label,Action test)
        {
            try { test(); }
            catch(Exception ex){errors.Add(label+" "+ex);Console.WriteLine(label+" "+ex.Message);}
            SaveRows();
            PortBudget(0);
        }
        Run("controls",PortChecks);
        foreach(string mode in new[]{"T0","T1","Fine","Mixed","T3"})
        {
            Run("uniform "+mode,()=>
            {
                var a=new Opening(mode,uniform:50);
                var b=new Opening(mode,uniform:50);
                a.Prepare(1);b.Prepare(1);
                double difference=0,drift=0;
                for(int i=0;i<1200;i++)
                {
                    var n=a.Advance(.05,1,50);
                    var m=b.Advance(.05,1,50,-273.15);
                    if(n!=1||m!=1) throw new InvalidOperationException("Common step too long");
                    if(i%4!=3) continue;
                    for(int j=0;j<a.Heat.Grid.Count;j++)
                    {
                        double u=a.Heat.Field.Celsius(j),v=b.Heat.Field.Celsius(j);
                        difference=Math.Max(difference,Math.Abs(u-v));
                        drift=Math.Max(drift,Math.Max(Math.Abs(u-50),Math.Abs(v-50)));
                    }
                }
                object Account(Opening o)
                {
                    var field=o.Heat.Field;var v=field.Publish();
                    return new{balance=v.Measure(),error=AuditHeat(o.Heat,v),field.IncomingJ,field.OutgoingJ,
                        field.IncomingM3,field.OutgoingM3,v.SimulationSeconds,v.Substeps};
                }
                rows.Add(new{mode,test="uniform",difference,drift,relative=Account(a),absolute=Account(b)});
                PortBudget(2400);
                Check(difference<=1e-6 && drift<=1e-6,"uniform");
            });
            Run("pulse "+mode,()=>
            {
                var o=new Opening(mode);
                var e=o.Heat;var f=e.Field;
                var history=new List<object>();
                var builds=new List<object>();
                double transferred=0,inward=0;
                var work=new AirWork{Transfer=(face,volume,joules)=>{
                    if(face.A==o.Hole&&face.Axis==1) {transferred+=Math.Abs(joules);inward+=joules;}
                }};
                f.RegisterSource(1,Opening.Heater,3000);
                for(int i=0;i<50;i++)
                {
                    if(i==5) f.RemoveSource(1);
                    if(i is 0 or 20 or 40)
                    {
                        var prior=e.Field.Acquire();
                        var old=o.Flux;
                        var before=prior.Measure();
                        var geo=o.World.Geometry;
                        if(i==40) o.Edit(true);
                        o.Prepare(i<20?1:-1,i==40);
                        if(i==40)
                        {
                            bool rejected=false;
                            try{f.Transport(old,1,.1,20);}catch(InvalidOperationException){rejected=true;}
                            Check(rejected&&geo.GetCell(new(0,0,0))==PointOccupancy.Empty &&
                                o.World.Geometry.GetCell(new(0,0,0))==PointOccupancy.Occupied &&
                                prior.Measure()==before && o.Aperture(o.Hole)==0,"reclosure");
                        }
                        if(mode is "Fine" or "Mixed")
                            Check(Math.Abs(o.Aperture(o.Hole)-(i==40?0:i==0?1:-1))<=1e-9,"fixed aperture");
                        builds.Add(new{i,o.ReadyTicks,o.EditTicks,o.MapTicks,o.BindTicks,o.Builds,
                            air=o.Air==null?null:PortMetrics(o.Air),o.Flux.Iterations,o.Flux.MaxOut,
                            aperture=o.Aperture(o.Hole),e.Samples,e.WeatherTicks,e.FaceTicks});
                        transferred=inward=0;
                    }
                    for(int j=0;j<4;j++) Check(o.Advance(.05,work:work)==1,"accuracy CFL");
                    var view=f.Publish();
                    var balance=view.Measure();
                    Check(Math.Abs(view.SimulationSeconds-(i+1)*.2)<1e-9 &&
                        Math.Abs(balance.InjectedJ-Math.Min(i+1,5)*600)<1e-7,"clock and source");
                    double total=0,moment=0,downstream=0,peak=double.NegativeInfinity;
                    List<double> near=[];
                    for(int j=0;j<e.Grid.Count;j++)
                    {
                        if(f.Materials.Occupied[j]) continue;
                        var p=e.Center(j);
                        double t=f.Celsius(j),energy=(t-20)*f.Materials.Capacity[j];
                        if(Math.Abs(p.X-.5)<=2 && Math.Abs(p.Y-.5)<=2 && Math.Abs(p.Z-.5)<=2) near.Add(t);
                        if(p.X>=1) downstream+=energy;
                        total+=energy;moment+=p.X*energy;
                        peak=Math.Max(peak,t);
                    }
                    history.Add(new{time=(i+1)*.2,total,peak,downstream,centroid=moment/total,near,transferred,inward,
                        probe=f.Celsius(o.Probe),balance,error=AuditHeat(e,view),f.IncomingJ,f.OutgoingJ});
                }
                rows.Add(new{mode,test="pulse",history,builds});
                PortBudget(f.Substeps);
            });
        }
        if(errors.Count!=0) throw new InvalidOperationException("Retained diagnostic failures");
    }
}
