using System.Globalization;
using System.Text;
using System.Text.Json;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static string Str(J a,string key)=>a.GetProperty(key).ToString();
    static double V(J a,string key)=>a.GetProperty(key).ValueKind==JsonValueKind.Null?0:a.GetProperty(key).GetDouble();
    static J[] All(J a,string key)=>a.GetProperty(key).EnumerateArray().ToArray();
    static J Load(string name)
    {
        using var doc=JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output,name+".json")));
        return doc.RootElement.Clone();
    }
    static string Line(params object[] data)=>string.Join(',',data.Select(x=>x is double d?d.ToString("G9"):x));
    static StreamWriter Table(string name,string header)
    {
        var writer=new StreamWriter(Path.Combine(output,name+".csv"));
        writer.WriteLine(header);
        return writer;
    }
    // Same standalone SVG template as the scaling sample. Equally spaced categories. Longitudinal traces use equal distances.
    static void Plot(string name,string title,string subtitle,string[] labels,params (string label,double[] values)[] series)
    {
        string[] colors=["#168376","#cb542d","#3755b4","#724baa"];
        double top=Math.Max(.0001,series.Max(s=>s.values.Where(double.IsFinite).Max()))*1.06;
        StringBuilder svg=new();
        svg.AppendLine("<svg xmlns='http://www.w3.org/2000/svg' width='960' height='470' viewBox='0 0 960 470'>");
        svg.AppendLine("<rect width='960' height='470' fill='#f5f8fb'/><g font-family='Segoe UI, sans-serif' font-size='14' fill='#182e47'>");
        svg.AppendLine($"<text x='36' y='40' font-size='23' font-weight='600'>{title}</text><text x='36' y='68'>{subtitle}</text>");
        float X(int i)=>126+766f*i/(labels.Length-1);
        double Y(double v)=>392-258*v/top;
        for(int g=0;g<=4;g++)
        {
            double v=top*g/4;
            svg.AppendLine($"<path d='M96 {Y(v)} H925' stroke='#ced9e6'/><text x='85' y='{Y(v)+5}' text-anchor='end'>{v:G4}</text>");
        }
        for(int i=0;i<labels.Length;i++)
            if(i==0 || i==labels.Length-1 || (labels.Length<12 || (i+1)%(labels.Length/8)==0) && (labels.Length<12 || i>labels.Length/15))
                svg.AppendLine($"<text x='{X(i)}' y='425' text-anchor='middle'>{labels[i]}</text>");
        for(int j=0;j<series.Length;j++)
        {
            var (legend,values)=series[j];
            if(values.Length!=labels.Length) throw new InvalidDataException(name);
            var color=colors[j];
            svg.AppendLine($"<text x='{98+212*j}' y='106' fill='{color}' font-weight='bold'>{legend}</text>");
            if(labels.Length>12)
            {
                string points=string.Join(" ",values.Select((v,i)=>$"{X(i):F2},{Y(v):F2}"));
                svg.AppendLine($"<polyline points='{points}' fill='none' stroke='{color}' stroke-width='2'/>");
            }
            else for(int i=0;i<values.Length;i++)
            {
                if(!double.IsFinite(values[i])) continue;
                float w=Math.Min(36,650f/labels.Length/series.Length);
                svg.AppendLine($"<rect fill='{color}' x='{X(i)+w*(j-.5*series.Length)}' y='{Y(values[i])}' width='{w-2}' height='{392-Y(values[i])}'/>");
            }
        }
        svg.AppendLine("</g></svg>");
        File.WriteAllText(Path.Combine(output,name+".svg"),svg.ToString());
    }
    static double Median(IEnumerable<double> input)
    {
        var v=input.Order().ToArray();
        return v[v.Length/2];
    }
    static void Report()
    {
        J Data(string name)=>Load(name).GetProperty("data");
        J[] Rows(string name,int d)=>All(Data(name),"rows").Where(a=>V(a,"d")==d).ToArray();
        double[] Select(J[] r,string key)=>r.Select(a=>V(a,key)).ToArray();
        double[] Values(J[] r,string key)=>r.Select(a=>V(a.GetProperty("Ledger"),key)).ToArray();
        double[] ArrayOf(J r,string key)=>All(r,key).Select(x=>x.GetDouble()).ToArray();
        string[] Labels(J[] r)=>r.Select(a=>Str(a,"second")).ToArray();
        var air=Rows("plume",2);var room=Rows("room",2);var fine=Rows("room",0);
        var seconds=Labels(room);
        Plot("mass","Central source and sealed inventory","S2 / U by second   •   removal at 48 s, decay from 52 s",seconds,
            ("Total emitted",Values(room,"Emitted")),("Stored",Values(room,"Current")),("Dissipated",Values(room,"Dissipated")));
        Plot("profile","Concentration by height","S2 / plane mean U per cubic meter against height in meters",
            Enumerable.Range(0,32).Select(i=>((i+.5)/4).ToString("F2")).ToArray(),
            ("4 s",ArrayOf(room[3],"profile")),("12 s",ArrayOf(room[11],"profile")),
            ("24 s",ArrayOf(room[23],"profile")),("48 s",ArrayOf(room[47],"profile")));
        Plot("rise","Open plume height","Meters by second / mass quantiles and centroid",Labels(air),
            ("S2 P10",Select(air,"p10")),("S2 centroid",Select(air,"cy")),("S2 P90",Select(air,"p90")),("S0 centroid",Select(Rows("plume",0),"cy")));
        (string,double[])[] Compare(string file,string key)=>Enumerable.Range(0,4).Select(i=>("S"+i,Select(Rows(file,i),key))).ToArray();
        Plot("spread","Horizontal spread in open air","RMS radius in meters by second",Labels(air),Compare("plume","spread"));
        Plot("cover","Ceiling coverage","Fraction above 0.10 U per cubic meter by second / top quarter meter",seconds,
            ("S0",fine.Select(r=>ArrayOf(r,"cover")[31]).ToArray()),("S2",room.Select(r=>ArrayOf(r,"cover")[31]).ToArray()),
            ("S2 outside floor",Select(room,"bottom")));
        Plot("layer","Smoke layer depth","Meters from ceiling with contiguous 50% coverage by second",seconds,Compare("room","thickness"));
        Plot("splits","Subdivision and retreat","S2 / cumulative changes by second",seconds,("Splits",Select(room,"Splits")),("Merges",Select(room,"Merges")));
        Plot("records","Authoritative records","S2 / volume count by second. Active and retained curves overlap through most of the replay.",seconds,
            ("Retained",Select(room,"Records")),("Transfer active",Select(room,"active")),("All sites",Select(room,"Sites")));
        Plot("errors","Local error relative to S0","Maximum absolute concentration error in U per cubic meter by second",seconds,Compare("room","local"));
        Plot("tail","S2 late clearance","Height centroid error in meters by second / no mass weighting of the acceptance gate",seconds,
            ("Error",Select(room,"heightError")),("Limit",seconds.Select(_=>.5).ToArray()));
        using var gates=Table("accuracy","fixture,mode,arrivalTopS,clearS,first2m,first4m,first7m,peakMAE,peakLocal,peakSeam,peakCentroidError,peakLayerError,peakLedger,failedSeconds,failedAlive,firstFailure,failedMean,failedLocal,failedSeam,failedHeight,failedLayer");
        foreach(string file in new[]{"plume","room","features"})
        for(int d=0;d<=3;d++)
        {
            var a=Rows(file,d);
            int Arrival(int h)=>a.Where(r=>ArrayOf(r,"profile").Skip(4*h).Sum()*16>=.01).Select(r=>(int)V(r,"second")).DefaultIfEmpty(0).Min();
            double Max(string k)=>a.Max(r=>V(r,k));
            var failed=a.Where(r=>!r.GetProperty("accurate").GetBoolean()).ToArray();
            gates.WriteLine(Line(file,d,All(Data(file),"hits")[d],All(Data(file),"clears")[d],Arrival(2),Arrival(4),Arrival(7),
                Max("mae"),Max("local"),Max("seam"),Max("heightError"),Max("layerError"),Max("error"),failed.Length,
                failed.Count(r=>V(r.GetProperty("Ledger"),"Current")>=.01),failed.Length==0?0:V(failed[0],"second"),
                a.Count(r=>V(r,"mae")>V(r,"meanLimit")),a.Count(r=>V(r,"local")>V(r,"localLimit")),
                a.Count(r=>V(r,"seam")>V(r,"seamLimit")),a.Count(r=>V(r,"heightError")>.5),a.Count(r=>V(r,"layerError")>.5)));
        }
        using var behavior=Table("behavior","mode,gainAt4sMeters,rmsAt4sMeters,openMaxDrift,escape12,topArrival,coverageIncrease,topMeanReached,floorReached,deepening,topCV12,topCV48,upperMass48,still48,retained52,retired76,below4,above4,old5,new5,qualitative");
        for(int d=0;d<4;d++)
        {
            var a=Rows("plume",d);var r=Rows("room",d);var obstacles=Rows("features",d);
            double gain=V(a[3],"cy")-.375,spread=V(a[3],"spread"),drift=Select(a,"drift").Max();
            double escape=Values(a,"Escaped").Last();
            double contact=All(Data("room"),"hits")[d].GetDouble();
            double coverage=ArrayOf(r[47],"cover")[31]-ArrayOf(r[3],"cover")[31];
            int top=Array.FindIndex(r,k=>V(k,"roof")>=6.4)+1;
            int floor=Array.FindIndex(r,k=>V(k,"bottom")>=.25)+1;
            double deeper=V(r[47],"thickness")-V(r[11],"thickness");
            double below=V(obstacles[3],"below"),above=V(obstacles[3],"above");
            bool passes=gain>=1 && gain>spread && drift<=.02 && escape>0 && contact>.5 && contact<=12 &&
                coverage>=.25 && top>0 && (floor==0 || floor>top) && deeper>=.25 && below>0 && above>0;
            behavior.WriteLine(Line(d,gain,spread,drift,escape,contact,coverage,top,floor,deeper,V(r[11],"cv"),
                V(r[47],"cv"),V(r[47],"roof"),Values(r,"Current")[47],Values(r,"Current")[51],
                Values(r,"Retired")[75],below,above,V(obstacles[4],"left"),V(obstacles[4],"right"),passes));
            if(d==0 && !passes) Console.WriteLine("Reference behavior failed");
        }
        using var costs=Table("cost","worker,lane,warm,drift,coldMs,wallMs,cpuMs,wallPerSec,cpuPerSec,amort60Ms,stepCallMs,peakAdvanceMs,worstMs,bytes,g0,g1,g2,pausesMs,lohLast,setupMs,registerMs,moveMs,removeMs,earlyMs,layerMs,redistributeMs,fadeMs,publishMs,pointMs,regionMs,steps,floor,saving,pass");
        using var trace=Table("phases","worker,key,connectMs,splitMs,testMs,fluxMs,commitMs,decayMs,mergeMs,injectMs,peakSites,peakLinks,capacityB,transfers,evaluations");
        string[] keys=["0","R","1","2","3"];
        List<(string,double[])> totals=[];
        for(int i=1;i<=3;i++)
        {
            var file=Load("time"+i);var data=file.GetProperty("data");
            double u=1000/V(file,"Frequency");
            J[] Windows(string k)=>All(data,"rows").Where(r=>Str(r,"key")==k).ToArray();
            J Warm(string k)=>All(data,"warm").Single(r=>Str(r,"key")==k);
            J Run(J r)=>r.GetProperty("total");
            double Per(J r)=>V(r,"elapsed")*u/V(Run(r),"Trials");
            double Drift(string k)=>Windows(k).TakeLast(2).Average(Per)/Windows(k).Take(2).Average(Per)-1;
            bool Stable(string k)=>Warm(k).GetProperty("stable").GetBoolean() && Math.Abs(Drift(k))<=.2;
            double Wall(string k)=>Median(Windows(k).Select(Per));
            double floor=Math.Max(.1,2*Math.Abs(Wall("R")/Wall("0")-1));
            totals.Add(("Worker "+i,keys.Select(Wall).ToArray()));
            foreach(var key in keys)
            {
                var w=Windows(key);
                var wall=Wall(key);
                double cpu=Median(w.Select(a=>V(a,"cpuMs")/V(Run(a),"Trials")));
                double M(string k)=>Median(w.Select(a=>V(Run(a),k)*u/V(Run(a),"Trials")));
                double saving=1-wall/Wall("0");
                if(i==1 && key=="2")
                    Plot("periods","Complete S2 replay by phase","Worker 1 / median milliseconds per replay. Small costs remain in the table.",
                        ["Setup","Initial","Layer","Redistribute","Decay on","Publish","Queries"],
                        ("Milliseconds",new[]{M("Setup")+M("Register")+M("Move")+M("Remove"),M("Plume"),M("Layer"),
                            M("Redistribute"),M("Fade"),M("Publish"),M("Region")+M("Point")}));
                costs.WriteLine(Line(i,key,Str(Warm(key),"stable"),Drift(key),All(Warm(key),"trials")[0],wall,cpu,wall/12,cpu/12,wall/720,
                    (M("Plume")+M("Layer")+M("Redistribute")+M("Fade"))/48,w.Max(a=>V(Run(a),"PeakStep"))*u,
                    w.Max(a=>V(Run(a),"Worst"))*u,Median(w.Select(a=>V(a,"allocated")/V(Run(a),"Trials"))),
                    w.Sum(r=>V(r,"g0")),w.Sum(r=>V(r,"g1")),w.Sum(r=>V(r,"g2")),w.Sum(r=>V(r,"pauses")),w.Max(r=>V(r,"loh")),
                    M("Setup"),M("Register"),M("Move"),M("Remove"),M("Plume"),M("Layer"),M("Redistribute"),M("Fade"),
                    M("Publish"),M("Point"),M("Region"),M("Steps")/u,floor,saving,saving>floor&&Stable("0")&&Stable("R")&&Stable(key)));
                var run=All(data,"details").Single(r=>Str(r,"key")==key).GetProperty("run");var s=run.GetProperty("Sample");
                var times=ArrayOf(s,"Ticks").Select(x=>x*u).ToArray();
                trace.WriteLine(Line(i,key)+","+Line(times.Cast<object>().ToArray())+","+Line(V(s,"PeakSites"),V(s,"PeakEdges"),
                    V(s,"EdgeCapacityBytes"),V(s,"Transfers"),V(s,"Evaluations")));
                if(i==1 && key=="2") Plot("work","S2 measured phase breakdown","Instrumented milliseconds / worker 1. Flux includes the incoming distribution estimate.",
                    ["Connect","Split","Inspect","Flux","Commit","Decay","Merge","Deposit"],("Milliseconds",times));
            }
        }
        Plot("replay","Complete native replay","Elapsed milliseconds for 12 simulated seconds including 48 publications / R repeats S0",
            ["S0","R","S1","S2","S3"],totals.ToArray());

        using var scale=Table("scale","worker,width,count,overlap,mode,live,history,complete,empty,records,active,sites,links,linkCapacityBytes,scratch,bytesPerRecord,liveTraffic,wallMs,buildMs,registerMs,firstMs,nextMs,publishMs,readMs,cpuMs,allocated,filledM3,reachTicks,checksum");
        List<(string,double[])> extent=[],sources=[];
        for(int i=1;i<=2;i++)
        {
            var file=Load("scale"+i);var data=file.GetProperty("data");
            double u=1000/V(file,"Frequency");
            var all=All(data,"live");
            if(i==1)
            {
                var roomLive=all.Where(a=>V(a.GetProperty("c"),"Width")==8).ToArray();
                Plot("memory","Managed storage after eight seconds","KiB after collection / components are separate",["S0","S1","S2","S3"],
                    ("Owner",roomLive.Select(a=>V(a,"live")/1024).ToArray()),("One view",roomLive.Select(a=>V(a,"history")/1024).ToArray()));
            }
            double[] spans=new double[3],groups=new double[4];
            foreach(var r in all)
            {
                var c=r.GetProperty("c");
                var windows=All(data,"rows").Where(a=>Str(a,"c")==c.ToString()).ToArray();
                string baseLine=Line(i,V(c,"Width"),V(c,"Count"),Str(c,"Overlap"),V(c,"Mode"),V(r,"live"),V(r,"history"),
                    V(r,"complete"),V(r,"empty"),V(r,"Records"),V(r,"active"),V(r,"Sites"),V(r,"Links"),V(r,"EdgeCapacityBytes"),
                    V(r,"ScratchBytes"),V(r,"live")/V(r,"Records"),V(r,"traffic"));
                if(V(c,"Width")==8){scale.WriteLine(baseLine+new string(',',12));continue;}
                double Med(string k)=>Median(windows.Select(a=>V(a,k)/V(a,"n")));
                double Ms(string k)=>Med(k)*u;
                if(V(c,"Count")==1) spans[(int)Math.Log2(V(c,"Width")/512)]=Ms("elapsed");
                if(V(c,"Width")==512) groups[c.GetProperty("Overlap").GetBoolean()?3:(int)Math.Log(V(c,"Count"),4)]=Ms("elapsed");
                scale.WriteLine(baseLine+","+Line(Ms("elapsed"),Ms("build"),Ms("register"),Ms("emit"),Ms("propagate"),
                    Ms("publish"),Ms("sample"),Med("cpuMs"),Med("allocated"),V(windows[0],"filled"),V(windows[0],"reach"),Med("checksum")));
            }
            extent.Add(("Worker "+i,spans));sources.Add(("Worker "+i,groups));
        }
        Plot("extent","One plume and unrelated clear extent","Milliseconds / fixed half-second schedule / horizontal length",["512 m","1024 m","2048 m"],extent.ToArray());
        Plot("population","Increasing actual content","Milliseconds / same 512 m length and half-second duration",["1","4","16","16 together"],sources.ToArray());
    }
}
