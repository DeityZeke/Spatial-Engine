using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static readonly Stopwatch HeatClock=Stopwatch.StartNew();
    static long heatSteps;
    static void CheckHeatBudget(long steps)
    {
        heatSteps+=steps;
        Host.Refresh();
        if(heatSteps>200000 || HeatClock.Elapsed.TotalMinutes>=15 || Host.WorkingSet64>3L<<30 ||
            new DirectoryInfo(output).GetFiles("heat*.json").Sum(f=>f.Length)>512L<<20)
            throw new InvalidOperationException("Heat worker budget reached. Retain previous checkpoint.");
    }
    static double Recount(HeatExperiment e,ThermalView v,double reference=20)
    {
        double total=0, correction=0;
        for(int i=0;i<e.Grid.Count;i++)
        {
            var p=e.Center(i);
            double y=(v.Sample(p)-reference)*v.CapacityAt(p)-correction;
            double t=total+y;
            correction=(t-total)-y;
            total=t;
        }
        return total;
    }
    static double AuditHeat(HeatExperiment e,ThermalView v)
    {
        var m=v.Measure();
        double error=Math.Abs(Recount(e,v)-m.ExpectedJ);
        double scale=Math.Abs(m.InitialJ)+m.InjectedJ+Math.Abs(m.ImportedJ)+Math.Abs(m.ExportedJ)+
            Math.Abs(e.Field.IncomingJ)+Math.Abs(e.Field.OutgoingJ);
        Check(Math.Max(error,m.AbsoluteErrorJ)<=Math.Max(1e-7,scale*1e-9),"independent energy "+error);
        return error;
    }

    static void HeatCheck()
    {
        var scene=HeatExperiment.Empty();
        List<object> rows=[];
        HeatExperiment LineGrid(int h,Func<double,double> profile)=>new(scene,p=>profile(p.X),h,
            grid:new(new(0,0,0),128/h,1,1,h));
        foreach(string kind in new[]{"pulse","sharp","reverse","inlet"})
        {
            double lastRms=1e6,lastL1=1e6;
            foreach(int h in new[]{4,2,1})
            {
                int sign=kind=="reverse"?-1:1;
                double center=sign>0?40:88;
                double Profile(double x)=>kind switch{
                    "sharp"=>x>=24&&x<56?50:20,"inlet"=>x<0?50:20,
                    _=>20+30*Math.Exp(-.5*Math.Pow((x-center)/6,2))};
                var e=LineGrid(h,Profile);
                var f=e.Field;
                var q=e.Prepare(1,sign,periodic:kind!="inlet");
                for(int step=0;step<32/h;step++) Check(f.Transport(q,1,h*.5,50)==1,"Courant");
                var v=f.Publish();
                var m=v.Measure();
                double[] x=Enumerable.Range(0,e.Grid.Count).Select(i=>(i+.5)*h).ToArray();
                var t=x.Select(a=>v.Sample(new(a,.5,.5))).ToArray();
                var exact=x.Select(a=>Profile(a-sign*16)).ToArray();
                var diff=t.Zip(exact,(a,b)=>Math.Abs(a-b)).ToArray();
                double centroid=x.Zip(t,(a,b)=>a*(b-20)).Sum()/t.Sum(b=>b-20);
                double sigma=Math.Sqrt(x.Zip(t,(a,b)=>(a-centroid)*(a-centroid)*(b-20)).Sum()/t.Sum(b=>b-20));
                double rms=Math.Sqrt(diff.Average(a=>a*a)),l1=diff.Average();
                Check(m.MinCelsius>=20-1e-6 && m.MaxCelsius<=50+1e-6,"maximum principle");
                if(kind is "pulse" or "reverse")
                    Check(Math.Abs(centroid-center-sign*16)<1 && rms<lastRms && l1<lastL1,"translation");
                if(kind=="inlet") Check(f.IncomingJ==16*30000*h*h && f.OutgoingJ==0,"reservoir");
                (lastRms,lastL1)=(rms,l1);
                rows.Add(new{kind,h,centroid,velocity=(centroid-center)/16,sigma,rms,l1,loss=exact.Max()-t.Max(),
                    thickness=h*t.Count(a=>a>23&&a<47),front=h*t.Count(a=>a>=35),x,t,exact,m,
                    error=AuditHeat(e,v),f.IncomingJ,f.OutgoingJ,f.Substeps});
            }
        }
        var loop=new HeatExperiment(scene,p=>p.X<1&&p.Y<1?40:20,grid:new(default,2,2,1));
        var field=loop.Field;
        var ring=new AirFlux(field.Materials,[new(0,1,1,1),new(1,3,2,1),new(3,2,-1,1),new(2,0,-2,1)],4);
        field.Transport(ring,1,.5,20);
        Check(field.Celsius(0)==30 && field.Celsius(1)==30 && field.Celsius(3)==20,"frozen donor");
        for(int i=1;i<128;i++) field.Transport(ring,1,.5,20);
        var circulation=field.Publish().Measure();
        Check(circulation.MaxCelsius-25<1e-6 && AuditHeat(loop,field.Acquire())<1e-7,"circulation");
        var multi=new AirFlux(field.Materials,[new(0,1,1,1),new(0,2,2,2),new(0,-1,-3,1)],3);
        Check(field.Limit(multi,1)==.2 && field.Transport(multi,1,.81,20)==5,"outgoing sum");
        var shop=HeatExperiment.Shop(0);
        HeatExperiment Warm()=>new(shop,p=>HeatExperiment.Inside(p)?50:20,material:1);
        var a=Warm();var b=Warm();
        foreach(var e in new[]{a,b}) e.Field.RegisterSource(77,new(-8,3,0),1234);
        a.Field.Advance(4);
        b.Field.Transport(b.Prepare(1,1),0,4,20);
        for(int i=0;i<a.Grid.Count;i++)
            Check(BitConverter.DoubleToInt64Bits(a.Field.Celsius(i))==BitConverter.DoubleToInt64Bits(b.Field.Celsius(i)),"zero");
        var zero=b.Field.Publish().Measure();
        void Reject(Action action)
        {
            try { action(); } catch(Exception ex) when(ex is ArgumentException or InvalidOperationException){checks++;return;}
            throw new Exception("invalid request accepted");
        }
        Reject(()=>_ = new HeatExperiment(shop,p=>20,2));
        Reject(()=>field.Transport(multi,40,500,20));
        Reject(()=>field.Transport(multi,double.NaN,1,20));
        Reject(()=>_ = new ThermalField(a.Grid,shop.Geometry,new(0,1),new(1,1)));
        Reject(()=>loop.Reconstruct(_=>new(default,SpatialLab.Flow.AirState.Unresolved),1,false));
        Reject(()=>_ = new AirFlux(field.Materials,[new(0,1,1,double.NaN)],1));
        List<object> seams=[];
        foreach(double speed in new[]{1d,-1})
        foreach(bool uniform in new[]{true,false})
        {
            var g=new ThermalGrid(default,2,1,1,4);
            var r=new RefinedThermalField(g,scene.Geometry,new(1000,0),new(4000,0),
                p=>uniform || (p.X<4)==(speed>0)?50:20);
            DomainPoint pin=new(5,1,1);
            r.SetRefined(pin,true);
            r.SetRefined(pin,false);
            Check(r.Merges==1 && r.MergeResidualJ==0 && r.SplitResidualJ==0,"merge");
            r.SetRefined(pin,true);
            var before=r.Publish();
            double step=.5;
            var (seam,wrap)=r.SeamStep(speed,step);
            var after=r.Publish();
            double local=0;
            for(int z=0;z<4;z++) for(int y=0;y<4;y++)
            {
                DomainPoint p=new(4.5,y+.5,z+.5);
                double expected=uniform?50:speed>0?35:50;
                local=Math.Max(local,Math.Abs(after.Sample(p)-expected));
            }
            double coarse=(after.Sample(new(2,2,2))-before.Sample(new(2,2,2)))*64000;
            Check(coarse==wrap-seam && seam==speed*240000 && local==0 && after.Measure().ResidualJ==0,"subfaces");
            if(uniform) Check(after.Measure().MinCelsius==50&&after.Measure().MaxCelsius==50,"uniform seam");
            long start=Stopwatch.GetTimestamp();
            for(int j=0;j<1024;j++) r.SeamStep(speed,step);
            long ticks=Stopwatch.GetTimestamp()-start;
            seams.Add(new{speed,uniform,local,coarse,seam,wrap,ticks,r.Splits,r.Merges,r.SplitResidualJ,
                r.MergeResidualJ,first=after.Measure(),last=r.Publish().Measure()});
        }
        CheckHeatBudget(5000);
        Save("heatCheck",new{checks,rows,zero,circulation,seams,Stopwatch.Frequency});
    }
}
