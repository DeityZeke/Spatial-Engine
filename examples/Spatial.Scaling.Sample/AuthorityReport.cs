using System.Globalization;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static void AuthorityReport()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        J[] Rows(string file)=>Load(file).EnumerateArray().ToArray();
        int[] distances=[16,3], models=[0,1,2], modes=[0,4,5];
        var labels=new[]{"A0","A1","A2"};
        var pairs=Rows("thresholdA").Where(r=>Str(r,"kind")=="exit" && !r.GetProperty("mirror").GetBoolean()
            && V(r,"d")==16 && V(r,"speed")<1).ToArray();
        string[] near=["below","equal","above"];
        double[] Outlet(int x)=>pairs.Where(r=>V(r,"model")==0).Select(r=>V(All(r,"planes")[^ (2-x)],"normal")/V(r,"speed")).ToArray();
        Plot("cutoff","A0 outlet at the exchange boundary","E16   |   Normal velocity divided by inlet speed   |   Neighboring binary64 values around 5e-10 m/s",near,
            ("sheltered",Outlet(0)),("fed",Outlet(1)));
        Plot("eligibility","Restoration at the same boundary","E16   |   Recovery events across both lanes",near,
            models.Select(m=>(labels[m],pairs.Where(r=>V(r,"model")==m).Select(r=>V(r,"Recovery")).ToArray())).ToArray());

        var errors=Rows("perturb");
        var sym=Rows("symmetry");
        double[] amplitudes=[1e-14,1e-12,1e-10,1e-9,1e-8,1e-6];
        int[] angles=[-1,90,180,270];
        using var stable=Table("stability","d,rule,peak,gain,expiry,restore,major,tinyPeak,tinyFailed");
        var lines=new List<(string,double[])>();
        foreach(var d in distances)
        foreach(bool structural in new[]{false,true})
        {
            var e=errors.Where(r=>V(r,"d")==d && r.GetProperty("structural").GetBoolean()==structural).ToArray();
            var tiny=e.Where(r=>r.GetProperty("gated").GetBoolean()).ToArray();
            string rule=structural?"A2":"A0/A1";
            stable.WriteLine(Line(d,rule,e.Max(r=>V(r,"peak")),e.Max(r=>V(r,"gain")),e.Max(r=>V(r,"expiry")),
                e.Max(r=>V(r,"restore")),e.Max(r=>V(r,"major")),tiny.Max(r=>V(r,"peak")),tiny.Count(r=>!r.GetProperty("pass").GetBoolean())));
            lines.Add(($"E{d} {rule}",amplitudes.Select(a=>1e6*e.Where(r=>Math.Abs(V(r,"delta"))==a).Max(r=>V(r,"peak"))).ToArray()));
        }
        Plot("perturbation","Peak velocity difference at unit inlet","Micrometres per second   |   Requested perturbation, either sign, including cancellation cases",
            amplitudes.Select(x=>x.ToString("G")).ToArray(),lines.ToArray());
        Plot("transforms","Maximum transformed velocity error","Peak divided by inlet speed, scaled by 1e9   |   Both recovery distances",["mirror","90°","180°","270°"],
            models.Select(m=>(labels[m],angles.Select(a=>1e9*sym.Where(r=>V(r,"m")==m && V(r,"angle")==a).Max(r=>V(r,"peak"))).ToArray())).ToArray());
        var ramp=Rows("ramp");
        Plot("strength","Continuous inlet ramp through the workshop","E16   |   Peak difference from A0 in m/s   |   Simulated seconds",
            Enumerable.Range(0,120).Select(i=>(i/10d).ToString("F1")).ToArray(),
            (from axis in new[]{-1,-3} from m in new[]{1,2}
             select ($"{(axis==-1?"−X":"−Z")} A{m}",ramp.Where(r=>V(r,"axis")==axis && V(r,"m")==m && V(r,"schedule")==1)
                .OrderBy(r=>V(r,"frame")).Select(r=>V(r,"peak")).ToArray())).ToArray());
        string[] scenes=["ordinary","reverse","north","south"];
        string[] axes=["+X","−X","+Z","−Z"];
        var dir=Rows("directionA");
        Plot("directions","Cardinal response at 0.25 m/s","Local peak difference from A0 divided by inlet speed",axes,
            (from d in distances from m in new[]{1,2}
             select ($"E{d} A{m}",scenes.Select(s=>V(dir.Single(r=>Str(r,"name")==s && V(r,"d")==d && V(r,"m")==m && V(r,"speed")==.25),"local")).ToArray())).ToArray());
        var behavior=Rows("behavior");
        Plot("recovery","Additional events under structural sharing","E16   |   Absolute count difference between A2 and A1, unit inlet",axes,
            new[]{"Recovery","Expired"}.Select(key=>(key,scenes.Select(s=>{
                var b=behavior.Where(r=>Str(r,"name")==s && V(r,"d")==16).ToArray();
                return Math.Abs(V(b[1],key)-V(b[0],key));
            }).ToArray())).ToArray());

        var access=new[]{Load("access1"),Load("access2")};
        string[] paths=["access","repeat","product","status","bound","wrapper","batch"];
        Plot("attribution","Cost of reading one dense response","Nanoseconds per sample   |   Median of six windows per process and distance   |   Cumulative paths",paths,
            (from a in access from d in distances select ($"E{d} run {Array.IndexOf(access,a)+1}",paths.Select(p=>
                Median(All(a,"rows").Where(r=>Str(r,"path")==p && V(r,"d")==d).Select(r=>V(r,"ns")))).ToArray())).ToArray());
        using var cost=Table("cost","d,mode,initialNs,editNs,scalarNs,rawNs,smoothNs,initialBytes,editBytes,scalarBytes,live,payload");
        foreach(int d in distances)
        foreach(int mode in new[]{0,4,5,1,6})
        {
            bool Match(J r)=>V(r,"d")==d && V(r,"m")==mode;
            double Stat(string p,string key="ns")=>Median(access.Select(a=>Median(All(a,"costs").Where(r=>Match(r) && Str(r,"path")==p).Select(r=>V(r,key)))));
            double Memory(string key)=>Median(access.Select(a=>V(All(a,"builds").Single(Match),key)));
            cost.WriteLine(Line(d,mode,Stat("initial"),Stat("edit"),Stat("scalar"),Stat("batch"),Stat("smooth"),
                Stat("initial","each"),Stat("edit","each"),Stat("scalar","each"),Memory("live"),Memory("Payload")));
        }

        var workers=Enumerable.Range(1,3).Select(i=>Rows("authority"+i)).ToArray();
        var hosts=Enumerable.Range(1,3).Select(i=>All(Load("host"+i),"rows")).ToArray();
        using var summary=Table("summary","d,kind,model,ms,cpu,alloc,noise,drift,minWin,minLoss,outcome,hostMs,hostCpu,hostAlloc");
        var times=new Dictionary<(int,int,int,bool),double>();
        foreach(int d in distances)
        foreach(int k in new[]{0,2,5})
        {
            bool Case(J r)=>V(r,"d")==d && V(r,"kind")==k;
            double[] Means(int id,string key="ms")=>workers.Select(w=>w.Where(r=>Case(r) && V(r,"id")==id).Average(r=>V(r,key))).ToArray();
            var low=Means(0).Zip(Means(3),Math.Min).ToArray();
            var high=Means(0).Zip(Means(3),Math.Max).ToArray();
            double noise=high.Zip(low,(a,b)=>a/b-1).Max(),gate=Math.Max(.1,2*noise);
            foreach(int m in models)
            {
                double HostMedian(string key)=>Median(hosts.Select(h=>V(h.Single(r=>Case(r) && V(r,"mode")==modes[m]),key)));
                double drift=workers.Max(w=>new[]{0,3,m}.Max(id=>{
                    var pair=w.Where(r=>Case(r) && V(r,"id")==id).OrderBy(r=>V(r,"window")).ToArray();
                    return Math.Abs(V(pair[1],"ms")/V(pair[0],"ms")-1);
                }));
                double win=Means(m).Zip(low,(v,b)=>1-v/b).Min(),loss=Means(m).Zip(high,(v,b)=>v/b-1).Min();
                string outcome=m==0?"control":drift>.15?"drift":win>gate?"win":loss>gate?"loss":"unclear";
                times[(d,k,m,false)]=Median(Means(m));
                times[(d,k,m,true)]=HostMedian("ms");
                summary.WriteLine(Line(d,k,m,Median(Means(m)),Median(Means(m,"cpu")),Median(Means(m,"alloc")),noise,drift,win,loss,outcome,
                    HostMedian("ms"),HostMedian("cpu"),HostMedian("allocation")));
            }
        }
        foreach(bool host in new[]{false,true})
            Plot(host?"integrated":"variable",host?"Godot feedback replay with 60 edits":"Changing strength with unchanged geometry",
                "Elapsed milliseconds per 45 simulated seconds   |   Median across three processes, 512 consumers",["E16","E3"],
                models.Select(m=>(labels[m],distances.Select(d=>times[(d,host?5:2,m,host)]).ToArray())).ToArray());
    }
}
