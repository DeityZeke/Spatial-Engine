using System.Globalization;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static void ReportD()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        J[] Rows(string file)=>Load(file).EnumerateArray().ToArray();
        var headings=Rows("anglesD");
        var results=Rows("accuracyD").Concat(Rows("forestD")).ToArray();
        var motion=Rows("motionD");
        using var gates=Table("fidelity","d,id,name,heading,rms,near,median,p95,peak,flowErrorPP,widthErrorPercent,gatePass");
        foreach(var r in results)
        {
            var a0=r.GetProperty("reference");var b0=r.GetProperty("actual");
            string flow=r.GetProperty("wall").GetBoolean()?(100*(V(b0,"Fraction")-V(a0,"Fraction"))).ToString("G7"):"";
            string width=r.GetProperty("wake").GetBoolean()?(100*(V(b0,"width")/V(a0,"width")-1)).ToString("G7"):"";
            gates.WriteLine(Line(V(r,"d"),V(r,"id"),Str(r,"name"),V(r,"angle"),V(r,"rms"),V(r,"nearRms"),V(r,"median"),
                V(r,"p95"),V(r,"peak"),flow,width,Str(r,"pass")));
        }
        var tracks=Rows("particlesD");
        var storage=new[]{Load("retained1"),Load("retained2")};
        var hosts=Enumerable.Range(1,3).SelectMany(i=>All(Load("host"+i),"rows")).ToArray();
        var timing=Enumerable.Range(1,3).Select(i=>Load("directed"+i)).ToArray();
        if(hosts.Length!=144 || timing.Any(t=>All(t,"micro").Any(x=>V(x,"bytes")!=0)) ||
            tracks.Any(x=>V(x,"accepted")!=0)) throw new InvalidDataException("Missing rows, allocation or crossing");
        foreach(var x in hosts.Where(r=>V(r,"kind")==4 && !r.GetProperty("eager").GetBoolean()))
        {
            var pair=hosts.Single(r=>r.GetProperty("eager").GetBoolean() && V(r,"kind")==4 &&
                V(r,"round")==V(x,"round") && V(r,"d")==V(x,"d") && V(r,"id")==V(x,"id"));
            if(V(pair,"checksum")!=V(x,"checksum")) throw new InvalidDataException("Edit replay mismatch");
        }
        int[] ids=[1,2,3,4];
        string[] names=["block","wall","posts","ordinary"];
        string[] labels=["D1","D2","D3","D4"];
        var a=Enumerable.Range(0,361).ToArray();
        double[] Empty(int id,string key)=>headings.Where(r=>V(r,"id")==id && V(r,"d")==16).Take(361).Select(r=>V(r,key)).ToArray();
        Plot("heading","Heading reconstruction in empty air","Actual degrees by requested degree   |   A wrap from 360 to zero is continuous",a.Select(i=>i.ToString()).ToArray(),
            ("Requested",a.Select(i=>(double)i).ToArray()),("D1",Empty(1,"actual")),("D3",Empty(3,"actual")),("D4",Empty(4,"actual")));
        Plot("magnitude","Unobstructed speed ratio","D2 and D4 overlap at unit speed   |   Linear control uses the same enclosing cardinal pair",
            a.Select(i=>i.ToString()).ToArray(),("D2",Empty(2,"mag")),("D4",Empty(4,"mag")),
            ("Linear",a.Select(i=>{double t=i%90/90d;return Math.Sqrt(t*t+(1-t)*(1-t));}).ToArray()));
        Plot("angular","Unobstructed angular deviation","Degrees   |   Ties select the next heading",a.Select(i=>i.ToString()).ToArray(),
            ids.Select(i=>("D"+i,Empty(i,"error"))).ToArray());

        bool Match(J x,int d,int id)=>V(x,"d")==d && V(x,"id")==id;
        J Field(string name,int d,int id,double angle)=>results.Single(x=>Match(x,d,id) && Str(x,"name")==name && V(x,"angle")==angle);
        (string,double[])[] Blends(string[] scenes,Func<J,double> f,double[] angles)=>
            (from d in RecoveryD from id in new[]{2,4} select ($"E{d} D{id}",
                scenes.Select(n=>angles.Average(t=>f(Field(n,d,id,t)))).ToArray())).ToArray();
        Plot("diagonal","45° versus independent transport","RMS velocity error at unit strength   |   D4 is an identity control here",names,
            Blends(names,x=>V(x,"rms"),[45]));
        Plot("intermediate","Independent intermediate headings","Mean of 22.5° and 67.5° RMS at unit strength",names,Blends(names,x=>V(x,"rms"),[22.5,67.5]));
        string[] wake=["block","wall","offset","twin","duct"];
        Plot("wake","Shelter behind isolated geometry","Absolute difference in wake span, metres   |   Mean of the two intermediate headings",wake,
            Blends(wake,x=>Math.Abs(V(x.GetProperty("actual"),"width")-V(x.GetProperty("reference"),"width")),[22.5,67.5]));
        string[] openings=["wall","offset","twin","duct"];
        Plot("aperture","Opening and exterior partition","Absolute error in positive normal flow share, percentage points   |   Mean of intermediate headings",openings,
            Blends(openings,x=>100*Math.Abs(V(x.GetProperty("actual"),"Fraction")-V(x.GetProperty("reference"),"Fraction")),[22.5,67.5]));
        Plot("still","Spurious stagnation and false motion","Misclassified cells at the 1% speed threshold   |   Mean of intermediate headings",names,
            Blends(names,x=>V(x,"falseStill")+V(x,"falseMoving"),[22.5,67.5]));
        Plot("clamp","Resultant speed ceiling","Clamped cells per million air samples   |   Mean of intermediate headings",names,
            Blends(names,x=>1e6*V(x,"clamp")/V(x,"air"),[22.5,67.5]));
        double Limit(int d,int id)=>V(motion.Single(x=>Match(x,d,id) && Str(x,"kind")=="limits"),"peak");
        Plot("sectors","Worst step across sector boundaries","Workshop velocity step in m/s   |   5 m/s inlet, one millionth of a degree either side",labels,
            RecoveryD.Select(d=>("E"+d,ids.Select(i=>Limit(d,i)).ToArray())).ToArray());
        Plot("prepare","Directional preparation","Mean milliseconds per direct response after ownership checks   |   Original workshop",
            Enumerable.Range(0,8).Select(i=>$"{i*45}°").ToArray(),RecoveryD.Select(d=>("E"+d,
            Enumerable.Range(0,8).Select(i=>storage.Average(r=>V(All(r,"costs").Single(x=>Str(x,"name")=="ordinary" &&
                V(x,"d")==d && V(x,"i")==i),"ms"))).ToArray())).ToArray());
        double Memory(string name,int d,int count,bool dense=false)=>storage.Average(r=>V(All(r,"rows").Single(x=>Str(x,"name")==name &&
            V(x,"count")==count && V(x,"d")==d && x.GetProperty("dense").GetBoolean()==dense),"live"));
        string[] scenes=["ordinary","sparse","dense","tall"];
        Plot("ownership","Complete directional ownership","Managed MiB, direct condensed readers including shared inputs",scenes,
            (from d in RecoveryD from count in new[]{4,8} select ($"E{d} × {count}",scenes.Select(s=>Memory(s,d,count)/1048576).ToArray())).ToArray());
        double Micro(int d,int id,string path)=>Median(timing.Select(t=>All(t,"micro").Where(x=>Match(x,d,id) && Str(x,"path")==path).Average(x=>V(x,"ns"))));
        Plot("throughput","Sampling throughput","Millions of positions per second   |   100,000 seeded positions",labels,
            (from d in RecoveryD from p in new[]{"raw","smooth"} select ($"E{d} {p}",ids.Select(i=>1000/Micro(d,i,p)).ToArray())).ToArray());
        using var host=Table("workload","d,kind,id,eager,ms,cpu,cpuSec,frame,alloc,pause,g0,g1,g2,initial,later,residual,max,median,p95,p99,hits,solves,queries");
        double Replay(int d,int kind,int id,bool eager,string key)=>Median(hosts.Where(x=>Match(x,d,id) &&
            V(x,"kind")==kind && x.GetProperty("eager").GetBoolean()==eager).Select(x=>V(x,key)));
        foreach(int d in RecoveryD)
        foreach(int k in Enumerable.Range(0,5))
        foreach(int id in ids)
        foreach(bool eager in k==4?new[]{true,false}:new[]{true})
        {
            double Stat(string key)=>Replay(d,k,id,eager,key);
            host.WriteLine(Line(d,k,id,eager,Stat("ms"),Stat("cpu"),Stat("cpuPerSecond"),Stat("frame"),Stat("allocation"),
                Stat("pause"),Stat("g0"),Stat("g1"),Stat("g2"),Stat("Initial"),Stat("later"),Stat("residual"),Stat("max"),
                Stat("p50"),Stat("p95"),Stat("p99"),Stat("Hits"),Stat("Misses"),Stat("Queries")));
        }
        foreach(int k in new[]{3,4}) Plot(k==3?"changing":"edits",k==3?"Combined weather":"Combined weather with 60 geometry edits",
            "Elapsed milliseconds per 45 simulated seconds   |   Median of three hosts",labels,
            (from d in RecoveryD from eager in k==4?new[]{true,false}:new[]{true}
             select ($"E{d} {(eager?"eager":"lazy")}",ids.Select(i=>Replay(d,k,i,eager,"ms")).ToArray())).ToArray());

        using var summary=Table("summary","d,id,initialMs,live,selectNs,updateNs,combinedNs,rawNs,smoothNs,w2,w3,w4,lazy,diagonal,mean,near,pass,step,consoleMs,noise,drift,minGain,minLoss");
        using var paths=Table("passage","d,id,angle,smooth,hole,bypass,mean,stopped,attempted,accepted,turns,divergence");
        foreach(var x in tracks.Where(x=>V(x,"frame")==239))
            paths.WriteLine(Line(V(x,"d"),V(x,"id"),V(x,"angle"),Str(x,"smooth"),V(x,"hole"),V(x,"exterior"),V(x,"mean"),V(x,"stopped"),
                V(x,"attempted"),V(x,"accepted"),V(x,"turns"),V(x,"divergence")));
        foreach(int d in RecoveryD)
        foreach(int id in ids)
        {
            double HostTime(int k,bool eager=true)=>Replay(d,k,id,eager,"ms");
            double Ns(string path)=>Micro(d,id,path);
            var cases=results.Where(x=>Match(x,d,id) && names.Contains(Str(x,"name")) && V(x,"angle") is 22.5 or 67.5).ToArray();
            double noise=0,drift=0,gain=1,loss=10;
            List<double> times=[];
            foreach(var t in timing)
            {
                double[] Pair(int slot)=>All(t,"rows").Where(x=>V(x,"d")==d && V(x,"slot")==slot).OrderBy(x=>V(x,"window")).Select(x=>V(x,"ms")).ToArray();
                double a0=Pair(1).Average(),a1=Pair(4).Average(),v=Pair(id-1).Average();
                times.Add(v);
                noise=Math.Max(noise,Math.Max(a0,a1)/Math.Min(a0,a1)-1);
                foreach(int slot in new[]{1,4,id-1}) drift=Math.Max(drift,Math.Abs(Pair(slot)[1]/Pair(slot)[0]-1));
                gain=Math.Min(gain,1-v/Math.Min(a0,a1));loss=Math.Min(loss,v/Math.Max(a0,a1)-1);
            }
            summary.WriteLine(Line(d,id,Replay(d,3,id,true,"Initial"),Memory("ordinary",d,id<=2?4:8),Ns("select"),Ns("direction"),Ns("combined"),
                Ns("raw"),Ns("smooth"),HostTime(2),HostTime(3),HostTime(4),HostTime(4,false),names.Average(n=>V(Field(n,d,id,45),"rms")),
                cases.Average(x=>V(x,"rms")),cases.Average(x=>V(x,"nearRms")),cases.Count(x=>x.GetProperty("pass").GetBoolean()),Limit(d,id),
                Median(times),noise,drift,gain,loss));
        }
    }
}
