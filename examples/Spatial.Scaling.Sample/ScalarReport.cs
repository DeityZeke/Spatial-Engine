using System.Globalization;
using System.Text.Json;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static double Pct(IEnumerable<double> vals,double quantile)
    {
        var v=vals.Order().ToArray();
        return v[(int)Math.Ceiling(v.Length*quantile)-1];
    }
    static void SelectScalar()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        string[] names=PrincipalF.Select(c=>c.Name).ToArray();
        var rounds=Enumerable.Range(1,3).Select(i=>All(Load("scalar"+i),"rows")).ToArray();
        var med=new Dictionary<(string,string),double>();
        using var timings=Table("timing","fixture,round,variant,stable,drift,coldMs,fullMs,prepareMs,handoffUs,sampleMs,cpuMs,allocated,g0,g1,g2,pauseMs,p50Build,p95Build,p99Build,maxBuild,margin,saving,roundPass");
        foreach(string name in names)
        {
            var r=rounds.Select(rows=>rows.Where(x=>Str(x,"Name")==name).ToDictionary(x=>Str(x,"layout"))).ToArray();
            double gate=Math.Max(.1,2*r.Max(set=>{
                double a=V(set["F0"],"full"),b=V(set["repeat"],"full");
                return Math.Max(a,b)/Math.Min(a,b)-1;
            }));
            foreach(var l in r[0].Keys)
            {
                med[(name,l)]=Median(r.Select(set=>V(set[l],"full")));
                for(int i=0;i<3;i++)
                {
                    var row=r[i][l];
                    var windows=All(row,"windows");
                    double M(string key)=>Median(windows.Select(x=>V(x,key)));
                    double Sum(string key)=>windows.Sum(x=>V(x,key));
                    double full=V(row,"full");
                    var times=All(row,"latency").Select(x=>x.GetDouble()).ToArray();
                    bool Stable(J x)=>x.GetProperty("stable").GetBoolean()&&Math.Abs(V(x,"drift"))<=.10;
                    double saving=1-full/Math.Min(V(r[i]["F0"],"full"),V(r[i]["repeat"],"full"));
                    timings.WriteLine(Line(name,i+1,l,Str(row,"stable"),V(row,"drift"),V(row.GetProperty("cold"),"Full"),
                        full,M("Prepare"),M("Publish")*1000,M("Sample"),M("Cpu"),M("Bytes"),
                        Sum("G0"),Sum("G1"),Sum("G2"),Sum("Pause"),Median(times),Pct(times,.95),Pct(times,.99),times.Max(),
                        gate,saving,saving>=gate&&Stable(row)&&Stable(r[i]["F0"])&&Stable(r[i]["repeat"])));
                    if(l is "FX" or "FA" or "FXA" or "U" or "UXA")
                        Check(Math.Abs(M("Value")-V(All(r[i]["F0"],"windows")[0],"Value"))<1e-7,"checksum");
                }
            }
        }
        var ranked=new[]{"FX","FA","FXA"}.Select(filter=>new{filter,
            ratio=Median(names.Take(2).SelectMany(n=>rounds.Select(r=>{
                double F(string l)=>V(r.Single(x=>Str(x,"Name")==n && Str(x,"layout")==l),"full");
                return F(filter)/Math.Min(F("F0"),F("repeat"));
            })))}).OrderBy(a=>a.ratio).ToArray();
        Save("selection",new{filter=ranked[0].filter,distance=ShortDistance,ranked});
        Console.WriteLine($"Sandbox comparison {ranked[0].filter} {ShortDistance} m");
        using var aggregate=Table("summary","fixture,variant,ms,msPerSecond60s,at10s,at1Hz,at5Hz,at10Hz");
        foreach(var ((name,l),ms) in med.OrderBy(p=>p.Key))
            aggregate.WriteLine(Line(name,l,ms,ms/60,ms/10,ms,ms*5,ms*10));
        Plot("uniformCost","Adaptive and direct uniform  /  ms","Rebuild with 4,096 reads. Median of three sustained medians. All at 16 m.",names,
            new[]{"F0","FXA","U","UXA"}.Select(l=>(l,names.Select(n=>med[(n,l)]).ToArray())).ToArray());
    }
    static void ScalarReport()
    {
        SelectScalar();
        var behavior=Load("behavior").EnumerateArray().ToArray();
        var matrix=Load("matrix").EnumerateArray().ToArray();
        var large=Load("long").EnumerateArray().ToArray();
        string[] distances=Distances.Select(x=>x.ToString()).ToArray();
        J[] For(string name)=>behavior.Where(x=>Str(x,"Name")==name && V(x,"div")==0).ToArray();
        (string,double[])[] Curves(Func<J,double> read,params string[] names)=>
            names.Select(n=>(n,For(n).Select(read).ToArray())).ToArray();
        J Work(J row)=>row.GetProperty("w");
        J View(J row)=>row.GetProperty("b");
        double Metric(J row,string key)=>V(Work(row),key);
        using var profiles=Table("profiles","fixture,metres,divisor,pass,reasons,plainMs,late,peak,units,return,exchangePlanes,restorePlanes,resplit,visits,supply,damping,opening,peakSpeed,rms,turns,jump,still");
        foreach(var r in behavior)
        {
            var b=View(r);
            profiles.WriteLine(Line(Str(r,"Name"),V(r,"d"),V(r,"div"),Str(r,"pass"),string.Join("+",All(r,"fail").Select(x=>x.ToString())),
                V(r,"plainMs"),Metric(r,"late"),Metric(r,"PeakBeams"),Metric(r,"unitFraction"),V(b,"ReturnAt"),Metric(r,"MixingPlanes"),
                Metric(r,"RestoringPlanes"),Metric(r,"Resplits"),Metric(r,"Visits"),Metric(r,"Supplied"),Metric(r,"Damped"),V(b,"Opening"),
                V(b,"Peak"),V(b,"Error"),V(b,"Sharp"),V(b,"Jump"),V(b,"Still")));
        }
        Plot("population","Late active beams","Coupled distance in metres. Second half of the domain.",distances,
            Curves(x=>Metric(x,"late"),"sparse","middle","dense"));
        Plot("rebuild","Recovery distance and preparation  /  ms","Single diagnostic without per-plane recording. See sustained short-distance results separately.",distances,
            Curves(x=>V(x,"plainMs"),"sparse","middle","dense"));
        Plot("error","Velocity RMS difference from E16  /  m/s","Distance in metres. E16 is a comparator, with additional independent gates in profiles.csv.",distances,
            Curves(x=>V(View(x),"Error"),"wall","duct","posts","dense"));
        Plot("external","Dense forest external transport","Coupled distance in metres. Separate gross supply and removal, unit lane equivalents.",distances,
            ("Supplied",For("dense").Select(x=>Metric(x,"Supplied")).ToArray()),
            ("Damped",For("dense").Select(x=>Metric(x,"Damped")).ToArray()));
        Plot("churn","Merged parents split again on the next plane","Same location and side. Coupled distance in metres.",distances,
            Curves(x=>Metric(x,"Resplits"),"sparse","middle","dense"));
        string[] worlds=["prefix2048","heightLong","longDense"];
        J Row(J[] cases,string n,string l)=>cases.First(x=>Str(x,"Name")==n&&Str(x.GetProperty("v"),"Label")==l);
        (string,double[])[] Long(Func<J,double> read,params string[] labels)=>
            labels.Select(l=>(l,worlds.Select(n=>read(Row(large,n,l))).ToArray())).ToArray();
        Plot("candidates","Exchange candidates  /  millions","Dense neighbor slots versus masked eligible edges. Same transfers within each distance.",worlds,
            Long(x=>Metric(x,"Candidates")/1e6,"F0","FXA","shortXA"));
        Plot("lookahead","Anticipation reads  /  millions","F0 counts lane probes. FXA counts row words, each carrying up to 64 lanes.",worlds,
            Long(x=>Metric(x,"Lookups")/1e6,"F0","FXA"));
        Plot("height","Long forest preparation  /  ms","First two groups differ only in height. Last has 2 m spacing. Single uninstrumented screens.",worlds,
            Long(x=>V(x,"plainMs"),"F0","FX","FA","FXA"));
        string[] phases=["geometry","window","cue","exchange","routing","split","merge","writesMs"];
        Plot("phases","Scalar phases  /  ms","64 x 32 x 2048 forest. Diagnostic subsets, continuation writes only. Excludes observer.",phases,
            new[]{"F0","FXA","shortXA"}.Select(l=>(l,phases.Select(k=>Metric(Row(large,"prefix2048",l),k)).ToArray())).ToArray());
        Plot("remaining","Remaining measured phases  /  ms","FXA at 16 m. Includes mask discovery within exchange and accessibility within routing.",phases,
            worlds.Select(n=>(n,phases.Select(k=>Metric(Row(large,n,"FXA"),k)).ToArray())).ToArray());
        using var phasesTable=Table("phases","name,variant,ms,plainMs,allocation,cpuMs,discovery,pairs,restore,window,access,routing,cue,geometry,merge,split,writesMs,observer,scratch,retained,lookups,candidates,edges,exchanges,adjusted,maskWrites");
        foreach(var row in matrix.Concat(large).Where(t=>t.TryGetProperty("plainCost",out _)))
        {
            double W(string key)=>Metric(row,key);
            var cost=row.GetProperty("plainCost");
            phasesTable.WriteLine(Line(Str(row,"Name"),Str(row.GetProperty("v"),"Label"),W("Ms"),V(row,"plainMs"),
                V(cost,"allocated"),V(cost,"cpuMs"),W("discovery"),W("pairs"),W("restore"),W("window"),W("access"),W("routing"),
                W("cue"),W("geometry"),W("merge"),W("split"),W("writesMs"),W("observer"),W("Scratch"),W("retained"),
                W("Lookups"),W("Candidates"),W("Edges"),W("Exchanges"),W("Adjusted"),W("MaskWrites")));
        }
        var samples=new Dictionary<string,List<double>>();
        using var replay=Table("replay","round,model,n,p50Ms,p95Ms,p99Ms,maxMs,wallMs,cpuMs,handoffMs,samplingMs,allocated,pauseMs,readyMs");
        for(int i=1;i<=3;i++)
        {
            var session=Load("original"+i);
            double ms=1000/V(session,"Frequency");
            foreach(var row in All(session,"rows").Take(4))
            {
                var trials=All(row,"trials");
                string label=Str(row,"model");
                var build=trials.SelectMany(t=>All(t,"Available")).Select(x=>x.GetDouble()*ms).ToArray();
                if(!samples.ContainsKey(label)) samples.Add(label,[]);
                samples[label].Add(Median(build));
                double M(string key)=>Median(trials.Select(t=>V(t,key)));
                replay.WriteLine(Line(i,label,build.Length,Median(build),Pct(build,.95),Pct(build,.99),build.Max(),
                    M("Total")*ms,M("Cpu100ns")/1e4,M("Handoff")*ms,M("Sample")*ms,M("Alloc"),M("Pause100ns")/1e4,M("Ready")*ms));
            }
        }
        Plot("original","Original sandbox publication availability  /  ms","Median of 183 rebuilds per model per process. Tails and integrated costs in replay.csv.",
            samples.Keys.ToArray(),Enumerable.Range(0,3).Select(i=>("Round "+(i+1),samples.Values.Select(x=>x[i]).ToArray())).ToArray());
    }
}
