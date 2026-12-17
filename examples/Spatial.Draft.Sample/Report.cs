using System.Text;
using System.Text.Json;
using J=System.Text.Json.JsonElement;
using Pt=(double X,double Y);

internal static partial class Program
{
    static void Report(string output)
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
        static J G(J j,string name)=>j.GetProperty(name);
        static string S(J j,string name)=>G(j,name).ToString();
        static J[] A(J j,string name)=>Rows(G(j,name));
        var room=A(Data("room"),"rows");var outdoors=A(Data("outdoor"),"rows");
        var csv=new StringBuilder("scene,lane,hz,t,room,outside,escaped,emitted,depth,upper,x,y,z,width,lowX,highX,peak,stream,nearWindow,rate,net,vertical5.5,across,centerError,peakError,netError,fail\n");
        var fails=new StringBuilder("fixture,lane,hz,t,gate,error\n");
        foreach(var row in room.Concat(outdoors))
        {
            var r=G(row,"r");var l=G(row,"Ledger");var error=G(row,"error");
            var fail=G(error,"fail").EnumerateObject().Where(x=>x.Value.GetBoolean()).Select(x=>x.Name).ToArray();
            string id=$"{S(row,"name")},{S(row,"lane")},{Math.Max(40,N(row,"hz"))},{S(row,"t")}";
            foreach(string gate in fail)fails.AppendLine($"{id},{gate},{N(error,gate=="peak"?"local":gate)}");
            csv.AppendLine(string.Join(',',new object[]{id,N(r,"room"),N(r,"outside"),N(l,"Escaped"),N(l,"Emitted"),
                N(r,"depth"),N(r,"upper"),N(r,"x"),N(r,"y"),N(r,"z"),N(r,"width"),N(r,"lowX"),N(r,"highX"),
                N(r,"peak"),N(r,"stream"),N(r,"nearWindow"),N(row,"CurrentRate"),N(row,"net")+N(row,"RoofNet"),
                row.TryGetProperty("UpAtLayer",out _)?S(row,"UpAtLayer"):"",row.TryGetProperty("Across",out _)?S(row,"Across"):"",
                N(error,"center"),N(error,"local"),N(error,"net"),string.Join('|',fail)}));
        }
        Write("observations.csv",csv.ToString());Write("exceptions.csv",fails.ToString());
        IEnumerable<Pt> Series(string key,bool indoor,string q)=> (indoor?room:outdoors)
            .Where(x=>N(x,"lane")==0&&S(x,"name")==key&&N(x,"hz")<=40)
            .Select(x=>(N(x,"t"),q=="net"?N(x,q):N(G(x,"r"),q)));
        Plot("crossing","C0   /   Cumulative wall export in U","Time since opening in seconds",
            ("Direct",Series("high",true,"net")),("Direct passive",Series("passiveHigh",true,"net")),
            ("Arch",Series("arch",true,"net")),("Lower",Series("low",true,"net")));
        Plot("lower","C0   /   Low and near-layer export in U","Time since opening in seconds",
            ("Near",Series("near",true,"net")),("One-cell gap",Series("gap",true,"net")),
            ("Lower",Series("low",true,"net")),("W2",Series("balanced",true,"net")));
        Plot("bend","C0   /   Plume center X in m","Seconds of continuous emission",
            ("Constant",Series("constant",false,"x")),("Stepped",Series("bands",false,"x")),
            ("Smooth",Series("smooth",false,"x")),("Shear",Series("shear",false,"x")));
        var times=new StringBuilder("worker,key,warm,drift,cold,restore,msPerS,cpu,frame,allocMB,bind,acquire,advance,publish,sample,n,mean,p50,p95,p99,max,g0,g1,g2,pause,lastLOH\n");
        var hosts=new StringBuilder("worker,provider,stage,bind,geometry,formation,acquire,advance,publish,sample,total,cpu,bytes,payload,steps,west,mid,east,div\n");
        for(int i=1;i<=3;i++)
        {
            var c=Read("cost"+i);var data=G(c,"data");double ticks=N(c,"Frequency")/1000;
            foreach(var item in A(data,"warm"))
            {
                string key=S(item,"key");
                var w=A(data,"windows").Where(r=>S(r,"key")==key).ToArray();
                var means=w.GroupBy(r=>N(r,"w")).Select(g=>g.Average(x=>N(x,"elapsed"))).ToArray();
                double drift=means.TakeLast(2).Average()/means.Take(2).Average()-1;
                double ms=Median(means);
                double M(string col)=>Median(w.Select(x=>N(x,col)));
                var calls=w.SelectMany(r=>A(r,"calls")).Select(x=>x.GetDouble()/ticks).Order().ToArray();
                double P(double q)=>calls[(int)Math.Ceiling(calls.Length*q)-1];
                var trace=A(data,"trace").Single(x=>S(x,"key")==key);
                Expect(means.Length==5&&calls.Length>=100&&w.All(x=>N(x,"sum")==N(trace,"sum")),"windows");
                times.AppendLine($"{i},{key},{S(item,"stable")},{drift:F4},{G(item,"trials")[0]},{M("restore"):F4},{ms:F4},{M("cpuMs"):F4},{ms/60:F4},{M("traffic")/1e6:F4},{M("bind")/ticks:F5},{M("acquire")/ticks:F5},{M("advance")/ticks:F4},{M("publish")/ticks:F4},{M("sample")/ticks:F4},{calls.Length},{calls.Average():F5},{Median(calls):F5},{P(.95):F5},{P(.99):F5},{calls.Last():F5},{w.Sum(x=>N(x,"g0"))},{w.Sum(x=>N(x,"g1"))},{w.Sum(x=>N(x,"g2"))},{w.Sum(x=>N(x,"pause")):F4},{S(w.Last(),"loh")}");
            }
            foreach(var r in Rows(Data("host"+i)))
            {
                var flux=G(r,"flux");
                var fields=new[]{"bind","scene","form","acquire","advance","publish","sample","total"};
                hosts.AppendLine($"{i},{S(r,"provider")},{S(r,"stage")},"+string.Join(',',fields.Select(k=>(N(r,k)/ticks).ToString("F5")))+
                    $",{N(r,"cpuMs")},{N(r,"traffic")},{N(r,"Payload")},{N(r,"steps")},{N(flux,"west")},{N(flux,"mid")},{N(flux,"east")},{N(flux,"max")}");
            }
        }
        Write("costs.csv",times.ToString());Write("integrated.csv",hosts.ToString());
        var html=new StringBuilder("<!doctype html><meta charset=utf-8><title>Draft lab</title><style>body{background:#081420;color:#accada;font:16px system-ui;margin:2vw}img{width:32%}a{color:#65e9cb}h2{margin:2rem 0 .5rem}</style><h1>Smoke Lab · 6C</h1><p>C3 · Volume / raw concentration / air. Select a frame to enlarge. Times are relative to each preset.</p>");
        Expect(Read("headless").GetRawText()==Read("rendered").GetRawText(),"replay");
        foreach(var row in Rows(Read("rendered")))
        {
            double t=N(row,"draftTick")/40;
            string scene=S(row,"scene"),label=S(row,"label");
            string equivalent=scene switch{"lower"=>"low","cross"=>"constant","shaft"=>"shaftBands","sealed"=>"closed","reverse"=>"sequence",_=>scene};
            if(scene!="reverse"&&scene!="sealed")
            {
                var reference=room.Concat(outdoors).Single(x=>N(x,"lane")==3&&N(x,"hz")<=40&&N(x,"t")==t&&S(x,"name")==equivalent);
                Expect(Math.Abs(N(G(row,"Ledger"),"Current")-N(G(reference,"Ledger"),"Current"))<1e-7&&
                    Math.Abs(N(row,"CurrentRate")-N(reference,"CurrentRate"))<1e-7,"lab comparison "+label);
            }
            html.AppendLine($"<h2>{scene} · +{t:g} s · {N(G(row,"Ledger"),"Current"):F3} U retained</h2>");
            foreach(string suffix in new[]{"","-raw","-air"})
            {
                string file=label+suffix+".png";
                Expect(File.Exists(Path.Combine(output,file)),file);
                html.AppendLine($"<a href='{file}'><img loading=lazy src='{file}' alt='{file}'></a>");
            }
        }
        Write("index.html",html.ToString());
        Console.WriteLine($"PASS report {checks}");
    }
}
