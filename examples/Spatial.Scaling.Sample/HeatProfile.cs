using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void HeatProfile()
    {
        var air=HeatExperiment.Empty();
        List<object> rows=[];
        var shop=HeatExperiment.Shop(0);
        var room=DirectionalScenes.Get("room");
        foreach(int model in new[]{0,1,2,3})
        {
            // Compact symmetric profile, the numerical domain of dependence stays inside.
            var pulse=new HeatExperiment(air,p=>20+Math.Max(0,6-Math.Abs(p.X+12)));
            var f=pulse.Field;
            var flux=pulse.Prepare(model,1);
            for(int i=0;i<16;i++) f.Transport(flux,1,.5,20);
            var view=f.Publish();
            double moment=0,excess=0;
            for(int i=0;i<pulse.Grid.Count;i++)
            {
                double j=(f.Celsius(i)-20)*1000;
                excess+=j;
                moment+=pulse.Center(i).X*j;
            }
            double centroid=moment/excess;
            Check(Math.Abs(centroid-(model==0?-12:-4))<1e-8 && Math.Abs(excess-view.InitialJ)<1e-7,"pulse");
            // Explicitly distinguish a balanced field from zero enclosed circulation.
            var closed=new HeatExperiment(room,p=>p.X is >-4 and <4 && p.Y is >-4 and <4 && p.Z is >-4 and <4?50:20);
            var seal=closed.Prepare(model,3);
            double enclosed=0;
            foreach(var face in seal.Active)
            {
                var p=closed.Center(face.A);
                if(Math.Abs(p.X)<4&&Math.Abs(p.Y)<4&&Math.Abs(p.Z)<4) enclosed+=Math.Abs(face.Q);
            }
            closed.Field.Transport(seal,1,10,20);
            var balance=closed.Field.Publish().Measure();
            Check(balance.BoundaryJ==0 && Math.Abs(balance.CurrentJ-balance.InitialJ)<1e-6,"sealed exchange");
            var e=CostField(shop);
            var q=e.Prepare(model,1,profile:true);
            var work=new AirWork();
            long start=Stopwatch.GetTimestamp();
            for(int i=0;i<60;i++) e.Field.Transport(q,5,.1,20,work:work);
            long elapsed=Stopwatch.GetTimestamp()-start;
            var v=e.Field.Publish();
            rows.Add(new{model,centroid,excess,pulse=view.Measure(),enclosed,balance,elapsed,e.Samples,e.SampleTicks,
                e.FaceTicks,e.WeatherTicks,rate=q.MaxOut,active=q.Active.Length,q.Inspected,v.Substeps,
                maxFace=q.Active.Select(x=>Math.Abs(x.Q)).DefaultIfEmpty().Max(),setupLimit=q.LimitTicks,
                work.Thermal.ExchangeTicks,work.Thermal.SourceTicks,work.LimitTicks,work.TransportTicks,error=AuditHeat(e,v)});
            CheckHeatBudget(e.Field.Substeps+f.Substeps+closed.Field.Substeps);
        }
        Save("heatProfile",new{checks,rows,heatSteps,Stopwatch.Frequency});
    }
}
