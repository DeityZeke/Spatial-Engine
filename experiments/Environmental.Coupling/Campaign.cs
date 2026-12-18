using System.Diagnostics;
using System.Runtime;

namespace Rooms;

static partial class Study
{
    static readonly Policy P1=Policy.Trials[0];
    static readonly Policy Whole=new("whole",Whole:true);

    static void Diagnose()
    {
        using var history=Csv("steps","policy,step,phase,events,pairs,bytes,ageColors,ageSteps,sweeps,div,poisson,speed,normal,highRate,lowRate,forwardRate,netJ,netMass,meanA,meanB,contrastA,contrastB,massB,lowB,maxUerr,maxGradErr,maxKerr,maxCellMassErr");
        using var rapid=Csv("rapid","policy,index,width,events,sweeps,div,peakVelocityError,highRate");
        using var stats=Csv("outcomes","scenario,rooms,policy,signatureMiss,firstB,firstLowB,firstFlow,reopenFlow,firstReversal,switches,sourceJ,smokeInput,netJ,netMass,arrayB,"+Audit.Totals.Header);
        using var phases=Csv("phase","policy,phase,"+Audit.Totals.Header);
        using var local=Csv("distance","scenario,rooms,policy,room,distance,firstMotion,firstMass,peak,finalSpeed,finalK,finalMass,maxVelocityError,maxMeanKerr,maxContrastErr,maxMassError");
        using var map=Csv("map","policy,step,x,y,T,M,u,v,gy,dv,dT,dM,dgy");
        using var timing=Csv("screen","scenario,rooms,policy,ms,medianUs,p95Us,allocatedB");
        using var control=Csv("reference","step,sweeps,fullHash");
        void Run(string name,int rooms,int steps,Policy[] policies)
        {
            bool fork=name=="fork",main=name=="main";
            var runs=policies.Select(p=>new Audit(new Network(rooms,p,fork,name=="order"&&p!=P1,extent:name=="large"?1000:1))).ToArray();
            var baseline=runs[0];
            var split=main?new Resolved(true,.1):null;
            var whole=main?new Resolved(false,.1):null;
            int[] budgets=new int[steps];
            for(int i=0;i<steps;i++)
            {
                Input input=At(name,i);
                ulong signature=0;
                if(main)
                {
                    split!.Step(input.Width,input.Power,input.Smoke);
                    whole!.Step(input.Width,input.Power,input.Smoke);
                    signature=whole.Fields(null,0);
                    Check(signature==split.Fields(null,0),"historical mismatch");
                    control.WriteLine($"{i+1},{split.Sweeps},{signature:X16}");
                }
                foreach(var run in runs)
                {
                    Network n=run.N;
                    string id=n.Policy.Name;
                    n.Step(i,input,budgets[i]);
                    if(run==baseline) budgets[i]=n.Sweeps;
                    bool capture=main && (i+1) is 351 or 370 or 550 or 551 or 700 or 701 or 1001 or 1070 or 1800;
                    ulong hash=run.Observe(baseline,i,input,main,capture?map:null);
                    if(name=="rapid" && i>=348 && i<400)
                        rapid.WriteLine($"{id},{i},{input.Width*.5},{n.Events},{n.Sweeps},{n.Div},{run.Error},{10*n.Doors[0].Flux.High}");
                    if(!main) continue;
                    if(hash!=signature)run.SignatureMiss++;
                    if(id is "P1" or "Thin") Check(hash==signature && n.Sweeps==split!.Sweeps,"replication");
                    var a=run.LocalState[0];var b=run.LocalState[1];var d=n.Doors[0];
                    history.WriteLine($"{id},{i+1},{Phase(i)},{n.Events},{n.Elements},{n.Copied},{n.PeakAge},{n.StepAge},{n.Sweeps},{n.Div:G8},{run.Residual:G8},{run.Speed:G8},{d.PeakNormal:G8},{10*d.Flux.High:G8},{10*d.Flux.Low:G8},{10*d.Flux.Forward:G8},{run.Total.Flow.Energy:G10},{run.Total.Flow.Mass:G10},{a.Heat/18090:G9},{b.Heat/18090:G9},{a.Contrast:G9},{b.Contrast:G9},{b.Mass:G9},{b.Low:G9},{run.Error:G8},{run.GradError:G8},{run.TempError:G8},{run.TracerError:G8}");
                    if(i==steps-1 || Phase(i)!=Phase(i+1))
                    {
                        phases.WriteLine($"{id},{Phase(i)},{run.Part}");
                        run.Part=new();
                    }
                }
            }
            foreach(var run in runs)
            {
                Network n=run.N;
                string id=n.Policy.Name;
                var total=run.Total;
                if(main && id=="P1") Check(total.Events==66152 && total.Bytes==31538688 && total.Sweeps==50288,"traffic");
                stats.WriteLine($"{name},{rooms},{id},{(main?run.SignatureMiss:-1)},{run.Arrival*.1},{run.Lower*.1},{run.FirstFlow*.1},{run.SecondFlow*.1},{run.Reversal*.1},{run.Switches},{run.HeatIn},{run.MassIn},{total.Flow.Energy},{total.Flow.Mass},{n.Payload},{total}");
                for(int j=0;j<rooms;j++)
                {
                    var r=run.LocalState[j];
                    int distance=name=="closed"&&j>0?-1:fork&&j==3?2:j;
                    local.WriteLine($"{name},{rooms},{id},{j},{distance},{r.Onset*.1},{r.Arrival*.1},{r.Peak},{r.End},{r.Heat/18090},{r.Mass},{r.MaxV},{r.MaxK},{r.MaxContrast},{r.MaxM}");
                }
                if(main)continue;
                var model=new Network(rooms,n.Policy,fork,name=="order"&&n.Policy!=P1,extent:name=="large"?1000:1);
                var times=new double[steps];
                long b=GC.GetAllocatedBytesForCurrentThread(),start=Stopwatch.GetTimestamp();
                for(int i=0;i<steps;i++)
                {
                    long tick=Stopwatch.GetTimestamp();
                    model.Step(i,At(name,i),budgets[i]);
                    times[i]=Stopwatch.GetElapsedTime(tick).TotalMicroseconds;
                }
                double ms=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                long alloc=GC.GetAllocatedBytesForCurrentThread()-b;
                Array.Sort(times);
                timing.WriteLine($"{name},{rooms},{id},{ms},{times[steps/2]},{times[steps*95/100-1]},{alloc}");
            }
            Console.WriteLine($"verified {name} {rooms}");
            stats.Flush();local.Flush();history.Flush();
        }
        Run("main",2,1800,Policy.Trials);
        foreach(string scenario in new[]{"pulse","rapid","reverse","long"})
            Run(scenario,2,scenario=="long"?3600:scenario=="reverse"?1400:800,
                scenario=="rapid"?[P1,..Selected,new("editProbe",2,Fixed:true,EditProbe:true)]:[P1,..Selected]);
        Run("order",2,1800,[P1,new("reverseOrder"),..Selected]);
        foreach(int count in new[]{2,4,8})
        {
            List<Policy> policies=[Whole,P1,..Selected];
            if(count==8)policies.Add(new("tight",Whole:true,Tolerance:2e-10,Cap:800));
            Run("line",count,1000,policies.ToArray());
        }
        Run("fork",4,1000,[P1,..Selected]);
        Run("closed",8,1000,[Whole,P1,Selected[0]]);
        Run("large",4,1000,[P1,Selected[0]]);
    }
}
