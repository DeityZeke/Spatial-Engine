using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static void HeatShop()
    {
        List<object> rows=[];
        foreach(int material in new[]{1,2,3})
        foreach(int model in material==1?new[]{0,1,2,3}:new[]{3})
        {
            var shop=new HeatWorkshop(material);
            var e=shop.E;
            var f=e.Field;
            var g=e.Grid;
            var door=new bool[g.Count];
            for(int y=1;y<=3;y++) for(int z=-2;z<=-1;z++)
                door[g.Locate(new(-14,y,z))]=true;
            for(int stage=0;stage<7;stage++)
            {
                double speed=HeatWorkshop.Speed(stage,0);
                int axis=HeatWorkshop.Axis(stage);
                var previous=f.Publish();
                var old=e.Flux;
                var wind=e.Wind?.Acquire(1);
                Vector3 point=new(-13.5f,2.5f,-1.5f);
                var oldSample=wind?.Sample(point);
                var geometry=e.Scene.Geometry;
                var cell=geometry.GetCell(new(-14,2,-2));
                var prevBalance=previous.Measure();
                shop.Begin(stage);
                if(stage is 2 or 5 or 6)
                {
                    bool rejected=false;
                    try{f.Transport(old!,1,.1,20);}catch(InvalidOperationException){rejected=true;}
                    Check(rejected,"stale");
                }
                if(stage==4) Check(f.Publish().Measure()==prevBalance,"heater removal");
                var q=e.Prepare(model,axis);
                int n=(int)Math.Ceiling(3/f.Limit(q,speed));
                n=Math.Max(n,30);
                double dt=3d/n;
                double incoming=0,outgoing=0,inJ=0,outJ=0,conducted=0;
                var work=new AirWork{Transfer=(face,volume,joules)=>{
                    if(face.Axis!=1 || !door[face.A]) return;
                    if(volume>0){incoming+=volume;inJ+=joules;}
                    else{outgoing-=volume;outJ-=joules;}
                }};
                for(int j=0;j<n;j++)
                {
                    for(int y=1;y<=3;y++) for(int z=-2;z<=-1;z++)
                    {
                        int i=g.Locate(new(-14,y,z));
                        conducted+=(f.Celsius(i)-f.Celsius(i+1))*q.Map.Faces[3*i]*dt;
                    }
                    Check(f.Transport(q,speed,dt,20,work:work)==1,"stage step");
                }
                var v=f.Publish();
                var m=v.Measure();
                Check(geometry.GetCell(new(-14,2,-2))==cell && wind?.Sample(point)==oldSample &&
                    previous.Measure()==prevBalance && v.GeometryRevision==e.Scene.Geometry.Revision,"history");
                Check(stage<4 || m.InjectedJ==prevBalance.InjectedJ,"removed source");
                Check(shop.Door!=0 || incoming+outgoing==0,"door leakage");
                Check(material!=3 || shop.Door!=0 || conducted==0,"insulation");
                double hot=0,centroid=0,inside=0,plume=0,peak=20;
                int count=0;
                for(int i=0;i<g.Count;i++)
                {
                    if(q.Map.Occupied[i]) continue;
                    var p=e.Center(i);
                    double t=f.Celsius(i);
                    double j=(t-20)*q.Map.Capacity[i];
                    if(HeatExperiment.Inside(p)){inside+=t;count++;}
                    if(p.X<-14){plume+=j;peak=Math.Max(peak,t);}
                    hot+=j;
                    centroid+=p.X*j;
                }
                rows.Add(new{model,material,stage,name=HeatWorkshop.Stages[stage],speed,axis,n,incoming,outgoing,inJ,outJ,
                    inT=incoming==0?(double?)null:20+inJ/incoming/q.Map.Empty.VolumetricCapacity,
                    outT=outgoing==0?(double?)null:20+outJ/outgoing/q.Map.Empty.VolumetricCapacity,
                    conducted,hot,centroid=centroid/hot,inside=inside/count,plume,peak,m,error=AuditHeat(e,v),
                    f.IncomingM3,f.OutgoingM3,f.IncomingJ,f.OutgoingJ,v.GeometryRevision,v.Revision,q.Iterations,
                    e.Samples,e.Builds,e.FaceTicks});
                CheckHeatBudget(n);
            }
            Save("heatShop",new{checks,heatSteps,rows,Stopwatch.Frequency});
        }
        var wall=DirectionalScenes.Get("wall");
        List<object> offsets=[];
        foreach(int model in new[]{1,2,3})
        {
            HeatExperiment Pulse()=>new(wall,p=>p.Z is >=-5 and <-2 && Math.Abs(p.X)<2 && Math.Abs(p.Y)<2?50:20);
            var a=Pulse();var b=Pulse();var c=Pulse();
            foreach(int axis in new[]{3,-3})
            foreach(double speed in new[]{.25,1,5})
            {
                var q=a.Prepare(model,axis);
                long samples=a.Samples;
                Check(a.Prepare(model,axis)==q && a.Samples==samples,"hit");
                var fresh=c.Prepare(model,axis,rebuild:true);
                Check(q.Active.SequenceEqual(fresh.Active),"F0 vs F1");
                a.Field.Transport(q,speed,1,20);
                b.Field.Transport(b.Prepare(model,axis),speed,1,20,-273.15);
                c.Field.Transport(fresh,speed,1,20);
                double difference=0;
                for(int i=0;i<a.Grid.Count;i++)
                {
                    double t=a.Field.Celsius(i);
                    Check(t==c.Field.Celsius(i),"cache parity");
                    difference=Math.Max(difference,Math.Abs(t-b.Field.Celsius(i)));
                }
                double error=AuditHeat(a,a.Field.Publish()),kelvinError=AuditHeat(b,b.Field.Publish());
                Check(model==2 || difference<=1e-6,"reference");
                offsets.Add(new{model,axis,speed,difference,error,kelvinError,a.Samples,a.Builds});
            }
            if(model!=1) Check(a.Prepare(model,-3,3)!=c.Flux && a.Builds==3,"recovery invalidation");
            CheckHeatBudget(a.Field.Substeps*3);
        }
        Save("heatShop",new{checks,heatSteps,rows,offsets,Stopwatch.Frequency});
    }
}
