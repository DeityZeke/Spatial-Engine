using J=System.Text.Json.JsonElement;
using System.Globalization;

internal static partial class Program
{
    static void HeatReport()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var u=All(Load("heatUniform"),"rows");
        var a=Load("heatCheck");
        var p=All(a,"rows").Where(x=>Str(x,"kind")=="pulse").ToArray();
        var s=All(Load("heatShop"),"rows");
        var w=s.Where(x=>V(x,"material")==1&&V(x,"model")==3).ToArray();
        var stress=All(Load("heatStress"),"rows");
        var stages=w.Select(x=>Str(x,"name")).ToArray();
        double[] Values(J[] data,string key)=>data.Select(x=>V(x,key)).ToArray();
        string[] speeds=["0","0.25","1","5","10","20","40"];
        J[] Cases(int model)=>u.Where(x=>V(x,"model")==model&&V(x,"temperature")==50&&V(x,"reference")==20&&Str(x,"name")!="turn").ToArray();
        var names=Cases(2).Select(x=>Str(x,"name")).ToArray();
        double[] Drift(int model)=>Cases(model).Select(x=>V(All(x,"times")[3],"drift")).ToArray();
        Plot("drift","Artificial temperature change at 60 seconds  /  K","50 °C throughout with matching inflow, 0.25 m/s. Zero-height bars include values below display precision.",names,
            ("T2 direct",Drift(2)),("T3 corrected",Drift(3)));
        Plot("divergence","Maximum absolute discrete divergence  /  s⁻¹","Shared air faces before and after projection, one-metre cells at 0.25 m/s.",names,
            ("T2 direct",Cases(2).Select(x=>V(x.GetProperty("div"),"max")).ToArray()),
            ("T3 corrected",Cases(3).Select(x=>V(x.GetProperty("div"),"max")).ToArray()));
        Plot("ledger","Independent ledger discrepancy  /  microjoules","Original workshop, 50 °C, 60 simulated seconds. Reconstructed from temperatures and capacities.",
            ["T0","T1","T2","T3"],("Absolute error",Enumerable.Range(0,4).Select(i=>V(All(Cases(i).Single(x=>Str(x,"name")=="ordinary"),"times")[3],"errorJ")*1e6).ToArray()));
        Plot("excess","Translated pulse excess  /  kJ per square metre","Periodic Gaussian, cross-section normalized by h².",["4 m","2 m","1 m"],
            ("Initial",p.Select(x=>V(x.GetProperty("m"),"InitialJ")/1e3/Math.Pow(V(x,"h"),2)).ToArray()),
            ("Final",p.Select(x=>V(x.GetProperty("m"),"CurrentJ")/1e3/Math.Pow(V(x,"h"),2)).ToArray()));
        var fine=p[^1];
        Plot("translation","Pulse after 16 seconds  /  K above ambient","Cell centers in metres, 1 m/s to the right, Courant 0.5.",All(fine,"x").Select(x=>x.ToString()).ToArray(),
            ("Analytical",All(fine,"exact").Select(x=>x.GetDouble()-20).ToArray()),
            ("Upwind",All(fine,"t").Select(x=>x.GetDouble()-20).ToArray()));
        Plot("diffusion","Numerical diffusion at matched Courant number","Smooth pulse. Initial width σ = 6 m.",["4 m","2 m","1 m"],
            ("Final σ (m)",Values(p,"sigma")),("Peak loss (K)",Values(p,"loss")),("RMS (K)",Values(p,"rms")));
        double[] Stress(string scene,int model,string key)=>Values(stress.Where(x=>Str(x,"scene")==scene&&V(x,"model")==model&&V(x,"h")==1).ToArray(),key);
        Plot("cfl","Substeps for one second  /  prevailing speed in m/s","Maximum used step is 1000 divided by bar height in ms. Each case advances a full second.",speeds,
            ("Air T1",Stress("air",1,"steps")),("Workshop T2",Stress("shop",2,"steps")),("Workshop T3",Stress("shop",3,"steps")),("Duct T3",Stress("duct",3,"steps")));
        Plot("door","Corrected doorway energy  /  kJ per 3 s","West entrance, inside face. Conduction can continue after closure.",stages,
            ("Air entering",w.Select(x=>V(x,"inJ")/1000).ToArray()),("Air leaving",w.Select(x=>V(x,"outJ")/1000).ToArray()),
            ("Absolute conduction",w.Select(x=>Math.Abs(V(x,"conducted"))/1000).ToArray()));
        Plot("reverse","Reversal and partial obstruction  /  m³","Through the represented doorway in each 3 s stage.",stages,("East into room",Values(w,"incoming")),("West out",Values(w,"outgoing")));
        Plot("edits","Replacement energy  /  cumulative kJ","T3 workshop. Replacement air and walls enter at 20 °C.",stages,
            ("Imported",w.Select(x=>V(x.GetProperty("m"),"ImportedJ")/1e3).ToArray()),("Exported",w.Select(x=>V(x.GetProperty("m"),"ExportedJ")/1e3).ToArray()));
        var seams=All(a,"seams");
        Plot("seam","Coarse to fine seam  /  kJ","Absolute energy over 16 subfaces. Local departure from the analytical first step was zero in all four cases.",
            ["+ uniform","+ pulse","− uniform","− pulse"],("Expected",[240,240,240,240]),("Subface sum",seams.Select(x=>Math.Abs(V(x,"seam"))/1000).ToArray()));
        Plot("correction","Downstream influence of the correction  /  kJ","Excess west of the workshop, air only. T2 fails uniform equilibrium.",stages,
            ("Direct A1",s.Where(x=>V(x,"material")==1&&V(x,"model")==2).Select(x=>V(x,"plume")/1000).ToArray()),
            ("Corrected",w.Select(x=>V(x,"plume")/1000).ToArray()));
        using var uniform=Table("equilibrium","model,scene,celsius,reference,seconds,peakDivergence,rmsDivergence,maxK,rmsK,minC,maxC,ledgerJ,worstX,worstY,worstZ");
        foreach(var r in u)
        foreach(var t in All(r,"times"))
        {
            var d=t.GetProperty("changed");
            if(d.ValueKind==System.Text.Json.JsonValueKind.Null) d=r.GetProperty("div");
            var loc=t.GetProperty("at");
            uniform.WriteLine(Line(V(r,"model"),Str(r,"name"),V(r,"temperature"),V(r,"reference"),V(t,"until"),
                V(d,"max"),V(d,"rms"),V(t,"drift"),V(t,"rms"),V(t.GetProperty("m"),"MinCelsius"),V(t.GetProperty("m"),"MaxCelsius"),
                V(t,"errorJ"),V(loc,"X"),V(loc,"Y"),V(loc,"Z")));
        }
        using var rates=Table("limits","scene,h,model,speed,peakWind,limitS,steps,usedS,outFraction,wallMs,transportMs");
        foreach(var r in stress) rates.WriteLine(Line(Str(r,"scene"),V(r,"h"),V(r,"model"),V(r,"speed"),V(r,"peak"),
            Str(r,"limit"),V(r,"steps"),1/V(r,"steps"),V(r,"outFraction"),V(r,"ticks")/1e4,V(r,"TransportTicks")/1e4));

        var runs=Enumerable.Range(1,3).Select(i=>Load("heatTime"+i)).ToArray();
        var hosts=Enumerable.Range(1,3).Select(i=>Load("host"+i)).ToArray();
        foreach(var r in runs.Concat(hosts).Append(a).Append(Load("heatStress")))
            Check(V(r,"Frequency")==1e7,"tick conversion");
        using var cost=Table("cost","round,key,h,speed,stepsPerS,wallMsPerS,cpuMsPerS,cpuUsPerStep,cpuMsPerFrame,bytesPerS,prepMs,reads,active,inspected,wallNsPerActiveVisit,p50Ms,p99Ms,maxMs,gc0,gc1,gc2,pauseMs,lateOverEarly");
        using var gate=Table("gate","round,speed,duplicateGap,transition,wallSaving,cpuSaving");
        using var replay=Table("replay","host,model,steps,wallMsPerS,cpuMsPerS,cpuUsPerStep,cpuMsPerFrame,bytesPerS,advanceMs,windMs,facesMs,editsMs,publishMs,sampleMs,reads,builds,gc0,gc1,gc2,pauseMs,peakMs");
        double Sum(J[] rows,string key)=>rows.Sum(x=>V(x,key));
        double Collections(J[] data,string k,int g)=>data.Sum(x=>All(x,k)[g].GetDouble());
        for(int i=0;i<3;i++)
        {
            var r=All(runs[i],"rows");
            foreach(var group in r.GroupBy(x=>(Str(x,"key"),V(x,"h"),V(x,"speed"))))
            {
                var b=group.OrderBy(x=>V(x,"window")).ToArray();
                var t=b.SelectMany(x=>All(x,"ticks")).Select(x=>x.GetDouble()/1e4).Order().ToArray();
                var first=b[0];
                double cpu=Sum(b,"cpu")/1e4,elapsed=Sum(b,"elapsed")/1e4,steps=Sum(b,"Substeps"),active=V(first,"active");
                cost.WriteLine(Line(i+1,group.Key.Item1,group.Key.Item2,group.Key.Item3,steps/12,elapsed/12,cpu/12,
                    cpu*1000/steps,cpu/720,Sum(b,"alloc")/12,Median(Values(b,"initialFace"))/1e4,Sum(b,"wind"),active,V(first,"Inspected"),
                    active==0?"":(elapsed*1e6/(active*steps)).ToString("G8"),Median(t),t[^2],t[^1],
                    Collections(b,"counts",0),Collections(b,"counts",1),Collections(b,"counts",2),Sum(b,"pause")/1e4,Shift(b)+1));
            }
            double Shift(J[] data)=>Sum(data[2..],"elapsed")/Sum(data[..2],"elapsed")-1;
            foreach(int speed in new[]{1,5})
            {
                J[] Pick(string key)=>r.Where(x=>Str(x,"key")==key && V(x,"speed")==speed).ToArray();
                var fresh=Pick("F0");var cached=Pick("F1");var duplicate=Pick("dup");
                Check(fresh.Concat(cached).Concat(duplicate).Select(x=>Str(x,"checksum")).Distinct().Count()==1,"window parity");
                gate.WriteLine(Line(i+1,speed,Math.Abs(Sum(duplicate,"elapsed")/Sum(cached,"elapsed")-1),
                    new[]{fresh,cached,duplicate}.Max(x=>Math.Abs(Shift(x))),
                    1-Sum(cached,"elapsed")/Sum(fresh,"elapsed"),1-Sum(cached,"cpu")/Sum(fresh,"cpu")));
            }
            for(int j=0;j<4;j++)
            {
                var b=All(hosts[i],"rows").Where(x=>V(x,"model")==j).ToArray();
                Check(b.Length==9 && b.All(x=>All(x,"latency").Length==20),"complete host");
                var control=All(hosts[0],"rows").Where(x=>V(x,"model")==j).ToArray();
                Check(b.Select(x=>(Str(x,"m"),V(x,"sum"))).SequenceEqual(control.Select(x=>(Str(x,"m"),V(x,"sum")))),"host parity");
                double cpu=Sum(b,"cpu")/1e4,steps=Sum(b,"steps");
                replay.WriteLine(Line(i+1,j,steps,Sum(b,"elapsed")/18e4,cpu/18,cpu*1000/steps,cpu/1080,Sum(b,"alloc")/18,
                    Sum(b,"advance")/1e4,Sum(b,"wind")/1e4,Sum(b,"faces")/1e4,Sum(b,"edit")/1e4,Sum(b,"pub")/1e4,Sum(b,"sample")/1e4,
                    Sum(b,"queries"),Sum(b,"builds"),Collections(b,"gc",0),Collections(b,"gc",1),Collections(b,"gc",2),Sum(b,"pause")/1e4,
                    b.Max(x=>All(x,"latency").Max(y=>y.GetDouble()))/1e4));
            }
        }
        double Cost(string key,int speed,int h=1)=>Median(runs.Select(r=>Sum(All(r,"rows").Where(x=>Str(x,"key")==key&&V(x,"speed")==speed&&V(x,"h")==h).ToArray(),"elapsed")/12e4));
        Plot("cache","Thermal advancement with A1  /  elapsed ms per simulated second","Median worker total, 10 advancements per second. Initial setup excluded.",["1 m/s","5 m/s"],
            ("F0 reconstruct",[Cost("F0",1),Cost("F0",5)]),("F1 reuse",[Cost("F1",1),Cost("F1",5)]));
        double[] Air(int speed)=>new[]{1,2,4}.Select(h=>Cost("air",speed,h)).ToArray();
        Plot("resolution","Homogeneous T1  /  elapsed ms per simulated second","64 × 32 × 64 m, same 10 Hz calls. See limits.csv for CFL stress.",["1 m","2 m","4 m"],("1 m/s",Air(1)),("5 m/s",Air(5)));
        double[] HostSeries(string key,double divisor)=>Enumerable.Range(0,4).Select(j=>Median(hosts.Select(x=>Sum(All(x,"rows").Where(y=>V(y,"model")==j).ToArray(),key)/divisor))).ToArray();
        Plot("complete","Integrated 18-second replay  /  per simulated second","Median of three Godot hosts. Includes edits, weather, thermal advancement, publication and reads.",
            ["T0","T1","T2","T3"],("CPU ms",HostSeries("cpu",18e4)),("Allocated MiB",HostSeries("alloc",18*1048576)));
        Plot("setup","Face preparation  /  median elapsed ms","First unit-flux construction excluding wind generation. Original workshop, 1 m/s.",
            ["T0","T1","T2","T3"],("Preparation",new[]{"T0","T1","F1","T3"}.Select(k=>Median(runs.SelectMany(x=>All(x,"rows")).Where(y=>Str(y,"key")==k&&V(y,"speed")==1).Select(x=>V(x,"initialFace")/1e4))).ToArray()));
        Console.WriteLine($"5A report PASS {checks} checks");
    }
}
