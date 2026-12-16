using System.Globalization;
using J=System.Text.Json.JsonElement;
internal static partial class Program
{
    static void WeatherReport()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        J[] Read(string name)=>Load(name).EnumerateArray().ToArray();
        int[] rounds=[1,2,3],modes=[0,1,2,4,3];
        var held=Read("held");
        var bench=rounds.SelectMany(i=>Read("weather"+i)).ToArray();
        var hosts=rounds.SelectMany(i=>All(Load("host"+i),"rows")).ToArray();
        var mem=rounds.SelectMany(i=>All(Load("ownership"+i),"rows")).ToArray();
        var micro=All(Load("weatherdiag"),"micro");
        var diagnostics=All(Load("weatherdiag"),"rows");
        var dirs=Read("cardinal");
        double Ns(int d,int m,string path)=>Median(micro.Where(x=>V(x,"mode")==m && V(x,"d")==d && Str(x,"path")==path)
            .Select(x=>V(x,"ms")*1e6/V(x,"n")));
        using var decisions=Table("decisions","d,kind,N,wallMs,noise,drift,slowestSpeedup,status,hostMs,hostCpuMs,hostCpuMsPerSecond,hostCpuUsFrame,alloc,pauseMs,rebuilds,queries,worstDiagnosticMs");
        using var prep=Table("cost","d,N,buildMs,scalarUs,rawNs,batchNs,smoothNs,reader,alloc,extraReader,packed,changesToWin");
        using var usage=Table("storage","fixture,d,axis,N,reader,payload,coexistingUpper,allocation,completedAdditional,directTemporary,scratch,packed");
        foreach(var g in mem.GroupBy(x=>(name:Str(x,"name"),d:V(x,"d"),axis:V(x,"axis"),m:V(x,"mode"))))
        {
            double M(string k)=>Median(g.Select(r=>V(r,k)));
            double A(string k)=>Median(g.Select(r=>V(r.GetProperty("detail"),k)));
            usage.WriteLine(Line(g.Key.name,g.Key.d,g.Key.axis,g.Key.m,M("live"),M("Payload"),M("history"),A("allocation"),A("completed"),A("temp"),A("ScratchBytes"),M("packed")));
        }
        string[] labels=["N0 full","N1 dense","N2 blocks","N4 direct","N3 graph"];
        foreach(int d in new[]{16,3})
        {
            double Cost(int k,int m)=>Median(rounds.Select(r=>bench.Where(x=>V(x,"round")==r && V(x,"d")==d && V(x,"id")==m && V(x,"kind")==k).Average(x=>V(x,"ms"))));
            foreach(int k in new[]{0,2,5})
            {
                var group=bench.Where(x=>V(x,"d")==d && V(x,"kind")==k).ToArray();
                double Ms(int r,int id)=>group.Where(x=>V(x,"round")==r && V(x,"id")==id).Average(x=>V(x,"ms"));
                double noise=rounds.Max(r=>Math.Max(Ms(r,0),Ms(r,5))/Math.Min(Ms(r,0),Ms(r,5))-1);
                double Drift(int id)=>rounds.Max(r=>{
                    var pair=group.Where(x=>V(x,"round")==r && V(x,"id")==id).ToArray();
                    return Math.Abs(V(pair[1],"ms")/V(pair[0],"ms")-1);});
                foreach(int m in modes)
                {
                    double min=rounds.Min(r=>Math.Min(Ms(r,0),Ms(r,5))/Ms(r,m));
                    double drift=Math.Max(Drift(m),Math.Max(Drift(0),Drift(5)));
                    var status=m==0?"reference":drift>.15?"drift":1-1/min>Math.Max(.1,2*noise)?"material":"no win";
                    var h=hosts.Where(x=>V(x,"kind")==k && V(x,"d")==d && V(x,"mode")==m);
                    double H(string key)=>Median(h.Select(x=>V(x,key)));
                    var st=diagnostics.Single(x=>V(x,"kind")==k && V(x,"mode")==m && V(x,"d")==d && V(x,"seconds")==45).GetProperty("stats");
                    decisions.WriteLine(Line(d,k,m,Cost(k,m),noise,drift,min,status,H("ms"),H("cpu"),H("cpu")/45,H("cpu")/2.7,H("allocation"),H("pause"),
                        V(st,"Rebuilds"),V(st,"Regional")+V(st,"Fine"),V(st,"WorstMs")));
                }
            }
            foreach(int m in modes)
            {
                var rows=mem.Where(x=>Str(x,"name")=="ordinary" && V(x,"axis")==1 && V(x,"mode")==m && V(x,"d")==d);
                double M(string key)=>Median(rows.Select(x=>V(x,key)));
                double avoided=(Ns(d,0,"scalar")-Ns(d,m,"scalar"))/1e6;
                // Constant complete workload already includes one preparation and all consumer reads.
                double need=avoided<=0?-1:Math.Max(0,Math.Floor((Cost(0,m)-Cost(0,0))/avoided)+1);
                prep.WriteLine(Line(d,m,Ns(d,m,"build")/1e6,Ns(d,m,"scalar")/1e3,Ns(d,m,"raw"),Ns(d,m,"batch"),Ns(d,m,"smooth"),
                    M("live"),Median(rows.Select(x=>V(x.GetProperty("detail"),"allocation"))),V(held.Single(x=>Str(x,"name")=="ordinary" && V(x,"d")==d && V(x,"m")==m),"extra"),M("packed"),need));
            }
        }
        double[] speeds=[.25,.5,.75,1,1.3,2,3.7,5,7.3,10,20];
        double[] Series(int axis,string metric)=>speeds.Select(s=>V(dirs.Single(x=>V(x,"axis")==axis && V(x,"d")==16 && V(x,"speed")==s),metric)).ToArray();
        var xlabels=speeds.Select(v=>v.ToString()).ToArray();
        Plot("error","Original sandbox · maximum vector error / inlet speed","E16 at each strength in m/s. Reference is an independent reconstruction.",xlabels,
            ("+X",Series(1,"local")),("−X",Series(-1,"local")),("+Z",Series(3,"local")),("−Z",Series(-3,"local")));
        Plot("topology","Original sandbox · merges at each strength","E16, inlet speed in m/s. Equal totals need not imply identical paths.",xlabels,
            ("+X",Series(1,"Merges")),("−X",Series(-1,"Merges")),("+Z",Series(3,"Merges")),("−Z",Series(-3,"Merges")));
        var expiry=Read("expiry");
        double[] Wake(int i)=>All(expiry[i],"planes").Select(x=>V(x,"wind")).ToArray();
        Plot("threshold","One accepted exchange changes the downstream wake","Two lanes, E16. Normal speed behind the obstacle divided by inlet speed. Horizontal axis in metres.",
            Enumerable.Range(0,32).Select(i=>i.ToString()).ToArray(),("Just below cutoff",Wake(0)),("Just above cutoff",Wake(1)));
        Plot("sampling","Point access · ns per sample","Original E16. Smooth uses a supplied raw sample.",labels,
            ("Random",modes.Select(m=>Ns(16,m,"raw")).ToArray()),("Batch",modes.Select(m=>Ns(16,m,"batch")).ToArray()),("Interpolation",modes.Select(m=>Ns(16,m,"smooth")).ToArray()));
        Plot("updates","Strength change · log10 nanoseconds","Includes reconstruction for N0 and binding for caches. Diagnostic timing.",labels,
            ("E16",modes.Select(m=>Math.Log10(Ns(16,m,"scalar"))).ToArray()),("E3",modes.Select(m=>Math.Log10(Ns(3,m,"scalar"))).ToArray()));
        var sweep=diagnostics.Where(x=>V(x,"seconds")==4 && Str(x,"mandatory")=="False").ToArray();
        foreach(bool rate in new[]{true,false})
        {
            int[] xs=rate?[1,5,10,30,60]:[512,2048,8192];
            double[] Data(int m)=>xs.Select(n=>V(sweep.Single(x=>V(x,"mode")==m && V(x,"hz")== (rate?n:10) && V(x,"count")== (rate?512:n)),"ms")/4).ToArray();
            Plot(rate?"frequency":"population",rate?"Weather updates per second":"Particle count","Elapsed ms per simulated second · E16 variable weather · latest input at 30 Hz",
                xs.Select(x=>x.ToString()).ToArray(),("Full solve",Data(0)),("Direct blocks",Data(4)));
        }
        Plot("prepare","Initial construction · ms","Includes solver, output and capture when required. Diagnostic medians.",labels,
            ("E16",modes.Select(m=>Ns(16,m,"build")/1e6).ToArray()),("E3",modes.Select(m=>Ns(3,m,"build")/1e6).ToArray()));
        var ordinary=mem.Where(x=>Str(x,"name")=="ordinary" && V(x,"axis")==1 && V(x,"d")==16).ToArray();
        Plot("memory","Original E16 · decimal MB","Construction allocation is cumulative. Live ownership includes observation inputs.",labels,
            ("Live reader",modes.Select(m=>Median(ordinary.Where(x=>V(x,"mode")==m).Select(x=>V(x,"live")))/1e6).ToArray()),
            ("Build allocation",modes.Select(m=>Median(ordinary.Where(x=>V(x,"mode")==m).Select(x=>V(x.GetProperty("detail"),"allocation")))/1e6).ToArray()));
        var blocks=mem.Where(x=>V(x,"mode")==4 && (Str(x,"name")!="ordinary" || V(x,"axis")==1)).Take(8).ToArray();
        double[] Block(string key)=>blocks.Select(x=>V(x.GetProperty("detail").GetProperty("blocks"),key)).ToArray();
        Plot("blocks","Uniform and mixed blocks","Direct output, four cells on each edge. Labels show fixture and recovery distance.",
            blocks.Select(x=>Str(x,"name")[..3]+" "+Str(x,"d")).ToArray(),("Uniform",Block("uniform")),("Mixed",Block("Mixed")));
        Plot("reuse","Field preparations over 45 seconds","Original E16 at 10 Hz. Sixty edits, twenty coincident with strength updates.",["Fixed","Variable","Variable + edits"],
            ("Full solve",new[]{0,2,5}.Select(k=>V(diagnostics.First(x=>V(x,"kind")==k && V(x,"mode")==0).GetProperty("stats"),"Rebuilds")).ToArray()),
            ("Direct blocks",new[]{0,2,5}.Select(k=>V(diagnostics.First(x=>V(x,"kind")==k && V(x,"mode")==4).GetProperty("stats"),"Rebuilds")).ToArray()));
        var large=Read("corridor");
        Plot("large","2,048 m corridors · decimal MB","Direct block arrays and temporary pages plus slab. Excludes geometry and sweep scratch.",
            large.Select(x=>Str(x,"name")+" "+Str(x,"d")).ToArray(),("Reader",large.Select(x=>V(x,"Payload")/1e6).ToArray()),("Temporary",large.Select(x=>V(x,"temporary")/1e6).ToArray()));
        Plot("breakeven","Projected complete cost with infrequent changes","Original E16, ms / 45 seconds. Diagnostic scalar costs added to drift-affected W0 medians.",
            new[]{"0","1","5","10","20","40"},new[]{0,1,4,3}.Select(m=>("N"+m,new[]{0,1,5,10,20,40}.Select(n=>
            Median(rounds.Select(r=>bench.Where(x=>V(x,"round")==r && V(x,"d")==16 && V(x,"id")==m && V(x,"kind")==0).Average(x=>V(x,"ms"))))+n*Ns(16,m,"scalar")/1e6).ToArray())).ToArray());
        Console.WriteLine("PASS weather reports");
    }
}
