using System.Text;
using System.Text.Json;
using J=System.Text.Json.JsonElement;
using Pt=(double X,double Y);

internal static partial class Program
{
    static void LayerReport()
    {
        J Read(string file)=>JsonDocument.Parse(File.ReadAllBytes(Path.Combine(output,file+".json"))).RootElement;
        void Write(string file,string contents)=>File.WriteAllText(Path.Combine(output,file),contents.Replace("\r",""));
        static double N(J j,string s)=>j.TryGetProperty(s,out var v)?v.GetDouble():0;
        static J[] Rows(J j)=>j.EnumerateArray().ToArray();
        static double Median(IEnumerable<double> a){var v=a.Order().ToArray();return (v[v.Length/2]+v[(v.Length-1)/2])/2;}
        void Plot(string name,string title,string axis,params (string Label, IEnumerable<Pt> Data)[] series)
        {
            var lines=series.Select(s=>s.Data.ToArray()).ToArray();
            double x=Math.Max(.000001,lines.Max(s=>s.Max(p=>p.X)));
            double y=Math.Max(.000001,lines.Max(s=>s.Max(p=>p.Y)));
            var b=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='900' height='398' viewBox='0 0 900 398'>\n");
            b.AppendLine($"<rect width='900' height='398' fill='#0b1827'/><g font-family='Segoe UI,sans-serif' font-size='14' fill='#b6cbdc'><text x='26' y='34' font-size='21' fill='white'>{title}</text>");
            for(int i=0;i<5;i++)b.AppendLine($"<path d='M88 {333-i*60}h770' stroke='#263e51'/><text x='78' y='{338-i*60}' text-anchor='end'>{y*i/4:G4}</text><text x='{88+i*192.5}' y='357' text-anchor='middle'>{x*i/4:G5}</text>");
            b.AppendLine($"<text x='473' y='384' text-anchor='middle'>{axis}</text>");
            string[] palette=["#70ddc3","#ffbe70","#ac9afa","#65beff","#ff7996"];
            for(int i=0;i<series.Length;i++)
            {
                string c=palette[i];
                b.AppendLine($"<text x='{88+i*150}' y='69' fill='{c}'>{series[i].Label}</text>");
                string points=string.Join(" ",lines[i].Select(p=>$"{88+770*p.X/x:F2},{333-240*p.Y/y:F2}"));
                b.AppendLine($"<polyline fill='none' stroke='{c}' stroke-width='2.2' points='{points}'/>");
                if(lines[i].Length<40)foreach(var p in lines[i])b.AppendLine($"<circle fill='{c}' r='3.5' cx='{88+770*p.X/x:F2}' cy='{333-240*p.Y/y:F2}'/>");
            }
            Write(name+".svg",b+"</g></svg>\n");
        }
        J Data(string s)=>Read(s).GetProperty("data");
        var all=Rows(Data("controls").GetProperty("rows")).Concat(Rows(Data("alternatives").GetProperty("rows"))).ToArray();
        J[] By(int i)=>all.Where(r=>N(r,"lane")==i).ToArray();
        var c1=By(1);var c3=By(3);
        IEnumerable<Pt> Line(J[] lane,string value,string axis="t")=>lane.Select(r=>(N(r,axis),N(r,value)));
        const string time="Simulated seconds   /   input off 1024   •   decay 1144";
        Plot("mass","Sealed inventory • U",time,("C1",Line(c1,"Current")),("C3",Line(c3,"Current")));
        Plot("depth","Contiguous depth • m",time,("C1",Line(c1,"depth")),("C3",Line(c3,"depth")));
        Plot("records","Active emission • authoritative records","Layer depth (m), chronological path",("C1",Line(c1[..1024],"Records","depth")),("C3",Line(c3[..1024],"Records","depth")));
        Plot("sizes","C3 • authoritative counts",time,("Fine",Line(c3,"fine")),("Slab",Line(c3,"slab")),("Meter",Line(c3,"meter")),("Root",Line(c3,"root")));
        Plot("changes","Cumulative topology changes",time,("C1 splits",Line(c1,"Splits")),("C1 merges",Line(c1,"Merges")),("C3 splits",Line(c3,"Splits")),("C3 merges",Line(c3,"Merges")),("C3 loaded",Line(c3,"LoadedMerges")));
        Plot("holds","C1 • overlapping reasons at last inspection",time,new[]{"Vertical","Horizontal","Incoming","Gradient","Nested"}.Select(s=>(s,c1.Select(r=>(N(r,"t"),N(r.GetProperty("Groups"),s))))).ToArray());
        Plot("work","C3 • last-step participation and present flux",time,("Retained",Line(c3,"Records")),("Active",Line(c3,"active")),("Links",Line(c3,"Links")),("Above floor",Line(c3,"meaningful")));
        Plot("front","Internal threshold interface • m²",time,("C1",Line(c1,"area")),("C3",Line(c3,"area")));
        foreach(string key in new[]{"centroid","profile"})
            Plot(key,key=="centroid"?"Absolute height error vs C0 • m":"Max plane mean error vs C0 • U/m³",time,
                new[]{1,3}.Select(i=>($"C{i}",By(i).Select(r=>(N(r,"t"),N(r.GetProperty("vs0"),key))))).ToArray());
        Plot("profile-end","Mean concentration at 1024 s • U/m³","Height (m)",new[]{0,1,3}.Select(i=>($"C{i}",Rows(By(i)[1023].GetProperty("profile")).Select((r,y)=>((y+.5)/4,r.GetDouble())))).ToArray());
        var disturbance=Rows(Data("disturb"));
        Plot("disturbance","Local edit • maximum concentration error vs C0","Time since first source move (s)",new[]{1,3}.Select(i=>($"C{i}",disturbance.Where(r=>N(r,"lane")==i).Select(r=>((N(r,"t")+1)/4,N(r,"near"))))).ToArray());
        var accuracy=new StringBuilder("lane,ref,gate,maximum,failedSamples,firstFail,lastFail\n");
        foreach(int i in new[]{1,2,3})
        foreach(string name in i==1?new[]{"vs0"}:new[]{"vs0","vs1"})
        foreach(var gate in By(i)[0].GetProperty(name).GetProperty("fail").EnumerateObject())
        {
            var failures=By(i).Where(r=>r.GetProperty(name).GetProperty("fail").GetProperty(gate.Name).GetBoolean()).Select(r=>N(r,"t")).ToArray();
            string key=gate.Name switch{"peak"=>"max","relevant"=>"centroid",_=>gate.Name};
            double max=By(i).Where(r=>gate.Name!="relevant"||N(r,"Current")>=.01).Max(r=>N(r.GetProperty(name),key));
            accuracy.AppendLine($"{i},{name},{gate.Name},{max:G9},{failures.Length},{failures.FirstOrDefault()},{failures.LastOrDefault()}");
        }
        Write("accuracy.csv",accuracy.ToString());
        var milestones=new StringBuilder("lane,depth,firstSecond,records,mass,merges,loaded\n");
        for(int i=0;i<4;i++)
        for(int d=1;d<=32;d++)
        {
            var hits=By(i)[..1024].Where(r=>N(r,"depth")>=d*.25).ToArray();
            milestones.AppendLine($"{i},{d*.25},"+(hits.Length==0?"unreached,,,,":string.Join(",",new[]{"t","Records","Current","Merges","LoadedMerges"}.Select(s=>N(hits[0],s).ToString("G9")))));
        }
        Write("depths.csv",milestones.ToString());
        var costs=new StringBuilder("worker,start,key,stable,drift,ms,cpuMs,advance,publish,point,region,build,restore,allocated,worstUpdate,worstOperation,g0,g1,g2,pauseMs,loh,cold\n");
        for(int worker=1;worker<=3;worker++)
        {
            var doc=Read("cost"+worker);
            var run=doc.GetProperty("data");double hz=N(doc,"Frequency")/1000;
            foreach(var warm in Rows(run.GetProperty("warm")))
            {
                double offset=N(warm,"offset");string key=warm.GetProperty("key").ToString();
                var trials=Rows(run.GetProperty("rows")).Where(j=>N(j,"offset")==offset&&j.GetProperty("key").ToString()==key).ToArray();
                double[] Values(string s,double scale)=>trials.GroupBy(j=>N(j,"window")).Select(g=>g.Average(j=>N(j,s))/scale).ToArray();
                var ms=Values("elapsed",hz);
                double drift=Math.Abs(ms.TakeLast(2).Average()/ms.Take(2).Average()-1);
                var values=new[]{"elapsed","cpuMs","advance","publish","point","region","build","restore","allocated"}
                    .Select(s=>Median(Values(s,s is "cpuMs" or "allocated"?1:hz))).Concat(
                    new[]{trials.Max(j=>N(j,"maxStep"))/hz,trials.Max(j=>N(j,"worst"))/hz})
                    .Concat(new[]{"g0","g1","g2","pauses"}.Select(s=>trials.Sum(j=>N(j,s))))
                    .Concat(new[]{trials.Max(j=>N(j,"loh")),warm.GetProperty("trials")[0].GetDouble()});
                costs.AppendLine($"{worker},{offset},{key},{warm.GetProperty("stable")},{drift:F5},"+string.Join(",",values.Select(v=>v.ToString("G9"))));
            }
        }
        Write("costs.csv",costs.ToString());
        var fixedArea=new StringBuilder("lane,depth,volume,records,live,links,area,meaningful,buildMs,condenseMs,advanceMs,publishMs,sampleMs,pulseMs,after,pulsed\n");
        var records=new List<(int lane,double volume,double bytes,double advance)>();
        var samples=Enumerable.Range(1,2).SelectMany(i=>Rows(Data("owner"+i).GetProperty("fixedArea"))).ToArray();
        double scale=N(Read("owner1"),"Frequency")/1000;
        for(int i=0;i<4;i++)
        foreach(int depth in new[]{2,4,8,12,16,24})
        {
            var rows=samples.Where(j=>N(j,"lane")==i&&N(j,"depth")==depth).ToArray();
            double M(string s)=>Median(rows.Select(j=>N(j,s)));
            fixedArea.AppendLine($"{i},{depth*.25},{depth*16},{M("records")},{M("retained")},{M("links")},{M("area")},{M("meaningful")},"+
                string.Join(",",new[]{"build","condense","advance","publish","read","react"}.Select(s=>(M(s)/scale).ToString("G8")))+$",{M("after")},{M("pulsed")}");
            records.Add((i,depth*16,M("retained"),M("advance")/scale));
        }
        Write("fixed.csv",fixedArea.ToString());
        foreach(bool memory in new[]{true,false})
            Plot(memory?"memory":"advance",memory?"Manufactured • live owner MB":"Manufactured • first 25 ms update cost (ms)","Filled volume (m³)   /   fixed 64 m² plane",
                new[]{0,1,2,3}.Select(i=>($"C{i}",records.Where(r=>r.lane==i).Select(r=>(r.volume,memory?r.bytes/1e6:r.advance)))).ToArray());
        var html=new StringBuilder("<!doctype html><meta charset=utf-8><title>Extended smoke replay</title><style>body{background:#081421;color:#cce0ef;font:16px system-ui;margin:2%}img{width:49.5%}a{color:#72e4c8}h2{color:#72e4c8}</style><h1>Extended smoke • C1 left / C3 right</h1><p>Scroll in time order. Open any frame at full resolution. Each pair uses the same physical time.</p>");
        foreach(string item in new[]{"0000","0001","0003","0018","0053","0054","0415","0419","1024","1025","1144","1148","1176","pulse"})
        {
            html.AppendLine(item=="pulse"?"<h2>Separate 128.25 s disturbance</h2>":$"<h2>{int.Parse(item)} s</h2>");
            foreach(string suffix in new[]{"","-section","-wire","-work","-change"})
            foreach(int i in new[]{1,3})
            {
                string file=$"c{i}-{item}{suffix}.png";
                if(File.Exists(Path.Combine(output,file)))html.AppendLine($"<a href='{file}'><img loading='lazy' alt='{file}' src='{file}'></a>");
            }
        }
        Write("sequence.html",html.ToString());
    }
}
