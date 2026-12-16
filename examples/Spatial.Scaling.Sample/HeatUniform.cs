using SpatialLab.Thermal;
using SpatialLab;
using SpatialLab.Flow;
using SpatialLab.Downstream;
using SpatialLab.Scaling;
using System.Diagnostics;
using System.Numerics;

internal static partial class Program
{

    static object Divergence(HeatExperiment e,AirFlux flux,double speed)
    {
        var net=new double[e.Grid.Count];
        var solid=flux.Map.Occupied;
        double boundary=0,raw=0;
        int leaks=0;
        foreach(var f in flux.Active)
        {
            net[f.A]+=f.Q*speed;
            if(f.B>=0) net[f.B]-=f.Q*speed; else boundary+=f.Q*speed;
            if(solid[f.A] || f.B>=0 && solid[f.B]) leaks++;
        }
        Check(leaks==0,"solid leak");
        double max=0,sq=0,positive=0,negative=0;
        int count=0,worst=0;
        int[] counts=new int[4];
        double[] peaks=new double[4],squares=new double[4];
        void Zone(int j,double d)
        {
            counts[j]++;
            peaks[j]=Math.Max(peaks[j],Math.Abs(d));
            squares[j]+=d*d;
        }
        var g=e.Grid;
        int w=g.Width,plane=w*g.Height;
        var view=e.Wind?.Acquire(1);
        int dir=Math.Abs(e.Scene.Box.Axis)==1?1:plane;
        for(int i=0;i<net.Length;i++)
        {
            if(solid[i]) continue;
            var p=e.Center(i);
            double d=net[i],length=view?.Sample(HeatExperiment.Point(p)).Velocity.Length()??0;
            raw=Math.Max(raw,length*speed);
            count++;
            if(Math.Abs(d)>max){max=Math.Abs(d);worst=i;}
            sq+=d*d;
            if(d>=0) positive+=d;else negative+=d;
            int x=i%w,y=i/w%g.Height;
            if(x>0&&solid[i-1] || x<w-1&&solid[i+1] || y>0&&solid[i-w] ||
               y<g.Height-1&&solid[i+w] || i>=plane&&solid[i-plane] ||
               i+plane<net.Length&&solid[i+plane]) Zone(0,d);
            if(p.X is >-1 and <1 && p.Y is >-1 and <1 && p.Z is >-1 and <2 ||
               p.X is >-15 and <-12 && p.Y is >1 and <4 && p.Z is >-2 and <0) Zone(1,d);
            int back=dir==1?x:i/plane;
            for(int k=1;k<=Math.Min(16,back);k++)
                if(solid[i-k*dir]){Zone(2,d);break;}
            if(length>=3.99999) Zone(3,d);
        }
        return new{positive,negative,max,rms=Math.Sqrt(sq/count),l1=positive-negative,boundary,
            at=e.Center(worst),raw,leaks,count,counts,peaks,squares,flux.Inspected,active=flux.Active.Length,
            flux.Iterations,flux.CorrectionSquared,flux.MaxOut};
    }

    static void HeatUniform()
    {
        List<object> rows=[];
        bool failed=false;
        foreach(int model in new[]{0,1,2,3})
        {
            if(model==3&&!failed) break;
            foreach(string name in new[]{"empty","block","closed","wall","ordinary","door","posts","room","sparse","duct","E3","turn"})
            {
                bool turn=name=="turn";
                var scene=name is "ordinary" or "E3"?HeatExperiment.Shop(0):
                    name=="door"?HeatExperiment.Shop(1):DirectionalScenes.Get(turn?"wall":name);
                int axis=scene.Box.Axis,distance=name=="E3"?3:16;
                foreach(double temperature in new[]{50d,-10,20})
                foreach(double reference in temperature==50 && name is ("wall" or "ordinary" or "turn")?
                    new[]{20d,-273.15}:new[]{20d})
                {
                    var e=new HeatExperiment(scene,_=>temperature);
                    var f=e.Field;
                    var flux=e.Prepare(model,axis,distance);
                    double speed=.25;
                    object div=Divergence(e,flux,speed);
                    var times=new List<object>();
                    double last=0;
                    foreach(double until in new[]{Math.Min(.1,f.Limit(flux,speed)),1,10,60,120})
                    {
                        if(turn && last>=1)
                        {
                            speed=last==1?1:.5;
                            flux=e.Prepare(model,last==1?axis:-axis,distance);
                            div=Divergence(e,flux,speed);
                        }
                        int steps=f.Transport(flux,speed,until-last,temperature,reference);
                        var v=f.Publish();
                        var m=v.Measure();
                        double rms=0,drift=0;
                        int worst=0;
                        for(int i=0;i<e.Grid.Count;i++)
                        {
                            double error=f.Celsius(i)-temperature;
                            if(Math.Abs(error)>drift){drift=Math.Abs(error);worst=i;}
                            rms+=error*error;
                        }
                        rms=Math.Sqrt(rms/flux.Map.Occupied.Count(o=>!o));
                        double errorJ=AuditHeat(e,v);
                        if(model==2 && until==60 && drift>1e-6) failed=true;
                        Check(model==2 || drift<=1e-6,"uniform T"+model+" "+name+" "+drift);
                        Check(Math.Abs(v.SimulationSeconds-until)<1e-9 && (last!=0 || steps==1),"elapsed");
                        times.Add(new{until,steps,speed,drift,rms,m,at=e.Center(worst),errorJ,
                            f.IncomingJ,f.OutgoingJ,f.IncomingM3,f.OutgoingM3,changed=turn?div:null});
                        last=until;
                    }
                    rows.Add(new{model,name,distance,temperature,reference,div,times,e.FaceTicks,e.WeatherTicks});
                    CheckHeatBudget(f.Substeps);
                }
                Save("heatUniform",new{checks,failed,rows,heatSteps,Stopwatch.Frequency});
                Console.WriteLine($"T{model} {name}");
            }
        }
    }
}
