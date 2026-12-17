using System.Text.Json;
using J=System.Text.Json.JsonElement;
using System.Text;

internal static partial class Program
{
    static void FireReport(string path)
    {
        string FileAt(string name)=>Path.Combine(path,name);
        J Load(string name)=>JsonSerializer.Deserialize<J>(File.ReadAllBytes(FileAt(name+".json")));
        J Data(string name)=>Load(name).GetProperty("data");
        static double N(J j,string k)=>j.TryGetProperty(k,out var v)&&v.ValueKind==JsonValueKind.Number?v.GetDouble():0;
        static string S(J j,string k)=>j.GetProperty(k).ToString();
        static J[] Rows(J j)=>j.EnumerateArray().ToArray();
        static double Med(IEnumerable<double> a){var v=a.Order().ToArray();return (v[v.Length/2]+v[(v.Length-1)/2])/2;}
        static string Csv(params object[] items)=>string.Join(',',items);
        var costs=new List<string>{"worker,key,warm,driftPct,ms,cpuMs,frameMs,bytes,requests,median,p95,p99,max,setup,geometry,reuse,advance,heat,heatPub,smokePub,read,windSamples,heatSamples,steps,records,pubs,g0,g1,g2,pauseMs,maxLOH"};
        var hosts=new List<string>{"worker,key,stage,elapsed,cpuMs,bytes,rebindMs"};
        for(int i=1;i<=3;i++)
        {
            var j=Load("price"+i);
            double scale=1000/N(j,"Frequency");
            var data=j.GetProperty("data");
            var trials=Rows(data.GetProperty("windows"));
            foreach(var warm in Rows(data.GetProperty("warm")))
            {
                var key=S(warm,"key");
                var r=trials.Where(x=>S(x,"key")==key).ToArray();
                var details=r.Select(x=>x.GetProperty("detail")).ToArray();
                double Time(string field)=>scale*Med(details.Select(x=>N(x,field)));
                double Count(string field)=>N(details[0],field);
                double[] Series(string field)=>r.GroupBy(x=>N(x,"w")).OrderBy(g=>g.Key)
                    .Select(g=>g.Sum(x=>N(x,field))/g.Sum(x=>N(x,"batch"))).ToArray();
                var ms=Series("elapsed");
                var calls=r.SelectMany(x=>Rows(x.GetProperty("calls"))).Select(x=>scale*x.GetDouble()).Order().ToArray();
                double Tail(double p)=>calls[(int)Math.Ceiling(calls.Length*p)-1];
                costs.Add(Csv(i,key,S(warm,"stable"),100*(ms.TakeLast(2).Average()/ms.Take(2).Average()-1),
                    Med(ms),Med(Series("cpu")),Med(ms)/60,Med(Series("traffic")),calls.Length,Med(calls),Tail(.95),Tail(.99),Tail(1),
                    Time("Setup"),Time("Geometry"),Time("Reuse"),Time("SmokeTicks"),Time("HeatTicks"),Time("HeatPublish"),Time("Publish"),Time("Read"),
                    Count("Samples"),Count("TemperatureReads"),Count("Steps"),Count("Records"),Count("Publications"),
                    r.Sum(x=>N(x,"g0")),r.Sum(x=>N(x,"g1")),r.Sum(x=>N(x,"g2")),r.Sum(x=>N(x,"pause")),r.Max(x=>N(x,"loh"))));
            }
            foreach(var row in Rows(Data("room"+i)))
            {
                bool extra=row.TryGetProperty("other",out var second);
                hosts.Add(Csv(i,extra?second.ToString():S(row,"key"),extra?"scaling":S(row,"stage"),N(row,"ms"),extra?"":N(row,"cpu"),N(row,"traffic"),extra?"":N(row,"bind")*scale));
            }
        }
        File.WriteAllLines(FileAt("costs.csv"),costs);
        File.WriteAllLines(FileAt("hosts.csv"),hosts);
        var results=new List<string>{"set,id,lane,speed,t,airVolume,export,perM3,intended,other,emitted,capture,room,stream,above,ceiling,upper,depth,x,y,width,feed,lift,netStream,downStream,netLayer,downLayer,netX,backX,steps,advanceMs,peakError,centerError,depthError,exportError,failed"};
        var efficiency=new List<string>{"id,lane,speed,capture12,capture20,lateRateOver2,remaining,stream,above,ceiling,other,pointRange,sourceDistance"};
        int checks=0,failures=0;
        foreach(string name in new[]{"sensitivity","capture","temperatures","fireplace2","shear"})
        {
            var all=Rows(name=="capture"?Data(name).GetProperty("observations"):Data(name));
            foreach(var row in all)
            {
                var r=row.GetProperty("r");var ledger=row.GetProperty("Ledger");
                double D(string k)=>N(row,k);
                double m=N(ledger,"Emitted"),q=N(ledger,"Escaped"),volume=D("volume");
                var e=row.GetProperty("error");
                bool compared=e.ValueKind==JsonValueKind.Object;
                bool failed=compared&&e.GetProperty("fail").EnumerateObject().Any(x=>x.Value.GetBoolean());
                if(compared)checks++;
                if(failed)failures++;
                object Err(string key)=>compared?N(e,key):"";
                string id=S(row,"id");
                results.Add(Csv(name,id,D("lane"),D("speed"),D("sec"),volume,q,volume>0?q/volume:"",D("intended"),D("other"),m,
                    name=="capture"&&m>0?D("intended")/m:"",N(r,"room"),D("stream"),D("above"),D("ceiling"),N(r,"upper"),N(r,"depth"),N(r,"x"),N(r,"y"),N(r,"width"),
                    D("Feed"),D("Lift"),D("UpAtStream"),D("DownStream"),D("UpAtLayer"),D("DownLayer"),D("Across"),D("BackAcross"),
                    D("Steps"),D("ms"),Err("local"),Err("center"),Err("depth"),Err("net"),failed));
                if(name=="capture"&&D("sec")==20&&id is "inside" or "base" or "inlet" or "outlet" or "side")
                {
                    double At(int sec)=>N(all.Single(a=>S(a,"id")==id&&N(a,"speed")==D("speed")&&N(a,"lane")==D("lane")&&N(a,"sec")==sec),"intended");
                    efficiency.Add(Csv(id,D("lane"),D("speed"),At(12)/24,At(20)/24,(At(12)-At(6))/12,N(r,"room"),D("stream"),D("above"),D("ceiling"),D("other"),
                        D("speed")*(id=="base"?1:id=="side"?0:.625)/1.5,id=="outlet"?1:id=="inlet"?7:4));
                }
            }
        }
        File.WriteAllLines(FileAt("transport.csv"),results);
        File.WriteAllLines(FileAt("capture.csv"),efficiency);
        foreach(var r in Rows(Data("riseProbe")))
        {
            string prefix=$"{S(r,"pos")},3,{N(r,"speed")},";
            var archived=efficiency.Single(l=>l.StartsWith(prefix,StringComparison.Ordinal)).Split(',');
            if(Math.Abs(double.Parse(archived[3])-N(r,"capture"))>1e-10||Math.Abs(double.Parse(archived[5])-N(r,"late"))>1e-10)
                throw new InvalidDataException("Diagnostic drift");
        }
        var frames=Load("rendered");
        if(frames.GetRawText()!=Load("headless").GetRawText())throw new InvalidDataException("Lab changed");
        var html=new StringBuilder("""
            <!doctype html><meta charset="utf-8"><title>6D · Smoke lab</title>
            <style>body{background:#081421;color:#eaf3fb;font:16px system-ui;margin:4%}h1,a{color:#5ee2c2}img{width:100%}section{display:grid;grid-template-columns:1fr 1fr;gap:8px}h2{margin-top:3em}small{color:#ffbe70}</style>
            <h1>Smoke lab · 6D</h1><p>Each group shows one published state. Open a frame at native size. See the <a href="rendered.json">matched observations</a> and <a href="capture.csv">controlled capture estimates</a>.</p>
            """);
        foreach(var frame in Rows(frames))
        {
            string label=S(frame,"label");
            html.Append($"<h2>{label.Split('-')[0]} · {N(frame,"draftTick")/40:F2} s</h2><small>{label} · {N(frame,"smoke")} smoke records · {N(frame,"heat")} heat records</small><section>");
            foreach(string suffix in new[]{"","-raw","-heat","-wind"})
            {
                string file=label+suffix+".png";
                if(!File.Exists(FileAt(file))){if(suffix is "" or "-raw")throw new IOException(file);continue;}
                html.Append($"<a href='{file}'><img loading='lazy' src='{file}' alt='{file}'></a>");
            }
            html.Append("</section>");
        }
        File.WriteAllText(FileAt("index.html"),html.ToString());
        Console.WriteLine($"{results.Count-1} observations, {checks} comparisons, {failures} exceptions, {frames.GetArrayLength()} matched frames");
    }
}
