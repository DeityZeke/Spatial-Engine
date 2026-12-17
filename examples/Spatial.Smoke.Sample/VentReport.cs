using System.Text;
using System.Text.Json;
using J=System.Text.Json.JsonElement;
using Pt=(double X,double Y);

internal static partial class Program
{
    static void VentReport()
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
        static J G(J x,string s)=>x.GetProperty(s);
        static string S(J x,string s)=>G(x,s).ToString();
        static J[] A(J x,string s)=>Rows(G(x,s));
        var deep=A(Data("deep"),"rows");
        var ports=A(Data("ports"),"rows");
        var supply=A(Data("supply"),"rows");
        Check(deep.Length==978&&Read("headless").GetRawText()==Read("rendered").GetRawText(),"lab and rows");
        foreach(var r in Rows(Read("rendered")))
        {
            var actual=deep.Single(x=>N(x,"lane")==3&&N(x,"law")==N(r,"model")&&N(x,"t")==N(r,"tick")/40);
            Check(Math.Abs(N(actual,"room")-N(r,"RoomQuantity"))<1e-7,"lab and standalone");
        }
        var supplyCsv=new StringBuilder("lane,law,name,t,source,room,change,patch,firstRing,layer,depth,minOriginalColumn,reach,incoming,return,out,back,netRoomOut,integralIn,integralReturn,integralOut,integralBack,patchError\n");
        foreach(var x in supply)
        {
            var q=G(x,"q");
            supplyCsv.AppendLine(string.Join(',',new object[]{N(x,"lane"),N(x,"law"),S(x,"name"),N(x,"t"),
                N(x,"generated"),N(x,"room"),N(x,"change"),G(x,"rings")[0],G(x,"rings")[1],N(x,"layer"),
                N(x,"depth"),A(x,"below").Min(j=>j.GetDouble()),N(x,"extent"),N(q,"Incoming"),N(q,"Returning"),
                N(q,"Through"),N(q,"Back"),N(x,"netRate"),N(x,"incoming"),N(x,"returned"),N(x,"through"),
                N(x,"back"),N(x,"localMax")}));
        }
        Write("replenishment.csv",supplyCsv.ToString());
        foreach(var test in A(Data("supply"),"cases").Where(x=>S(x,"name")=="halfStep"))
        {
            var c=G(test,"convergence");
            Check(N(c,"local")<=.2+.25*N(c,"peak")&&N(c,"crossing")<=.02+.05*N(c,"baseline")
                &&N(c,"supply")<=.02+.05*N(c,"coarseSupply"),"step halving");
        }
        var metrics=new StringBuilder("campaign,law,lane,fixture,input,seed,t,room,depth,rate,net,escaped,outside,first,failures\n");
        var failed=new StringBuilder("campaign,law,lane,fixture,input,t,gate,error\n");
        foreach(var group in new[]{deep,ports})
        foreach(var r in group)
        {
            string file=group==deep?"deep":"ports";
            string id=$"{file},{N(r,"law")},{N(r,"lane")},{S(r,"name")},{N(r,"input"):G8}";
            var errors=G(r,"errors");
            if(N(r,"lane")!=0)
            {
                var reference=group.Single(x=>N(x,"lane")==0&&S(x,"name")==S(r,"name")&&N(x,"input")==N(r,"input")
                    &&N(x,"law")==N(r,"law")&&N(x,"seed")==N(r,"seed")&&N(x,"t")==N(r,"t"));
                if(N(r,"first")>0&&N(reference,"first")>0)
                    Check(Math.Abs(N(r,"first")-N(reference,"first"))<=1,"first exit");
                if(N(r,"t")==group.Where(x=>N(x,"seed")==N(r,"seed")).Max(x=>N(x,"t")))
                    Check((N(reference,"first")>0)==(N(r,"first")>0),"arrival coverage");
            }
            List<string> flags=[];
            if(errors.ValueKind!=JsonValueKind.Null)
            foreach(var kind in new[]{errors,G(errors,"room")})
            foreach(var item in G(kind,"fail").EnumerateObject().Where(p=>p.Value.GetBoolean()))
            {
                flags.Add(item.Name);
                failed.AppendLine($"{id},{N(r,"t")},{item.Name},{N(kind,item.Name=="peak"?"max":item.Name)}");
            }
            metrics.AppendLine($"{id},{N(r,"seed")},{N(r,"t")},{N(r,"room")},{N(r,"Depth")},{N(r,"Rate")},{N(r,"Net")},{N(G(r,"Ledger"),"Escaped")},{N(r,"Outside")},{N(r,"first")},{string.Join('|',flags)}");
        }
        Write("series.csv",metrics.ToString());Write("exceptions.csv",failed.ToString());
        var milestones=new StringBuilder("law,lane,boundary,p25,p50,p75,p90,p99\n");
        foreach(int law in new[]{1,2})
        {
            J[] D(int lane)=>deep.Where(x=>N(x,"law")==law&&N(x,"lane")==lane).ToArray();
            foreach(int lane in Models)
            foreach(bool room in new[]{true,false})
            {
                milestones.Append($"{law},{lane},{(room?"room":"outer")}");
                foreach(double p in new[]{.25,.50,.75,.90,.99})
                {
                    var hit=D(lane).FirstOrDefault(x=>N(x,"t")%1==0&&N(x,"room")+(room?0:N(x,"Outside"))<=2048*(1-p));
                    milestones.Append(hit.ValueKind==JsonValueKind.Undefined?",NA":","+S(hit,"t"));
                }
                milestones.AppendLine();
            }
            IEnumerable<Pt> Series(int lane,string qty)=>D(lane).Select(x=>(N(x,"t"),N(x,qty)));
            Plot($"inventory{law}",$"V{law}   /   Inventory in U","Seconds after opening   •   sealed from 64 to 80",
                ("C0 room",Series(0,"room")),("C3 room",Series(3,"room")),("C0 exterior",Series(0,"Outside")),
                ("C0 escaped",D(0).Select(x=>(N(x,"t"),N(G(x,"Ledger"),"Escaped")))));
            var a=supply.Where(x=>N(x,"lane")==0&&N(x,"law")==law&&S(x,"name")=="deep").ToArray();
            IEnumerable<Pt> Supply(Func<J,double> f)=>a.Select(x=>(N(x,"t"),f(x)));
            Plot($"profile{law}",$"V{law}   /   C0 concentration in U/m³","Seconds after opening",
                ("Patch",Supply(x=>G(x,"rings")[0].GetDouble())),("First ring",Supply(x=>G(x,"rings")[1].GetDouble())),
                ("1 m below",Supply(x=>G(x,"below")[4].GetDouble())),("Layer",Supply(x=>N(x,"layer"))));
            Plot($"rates{law}",$"V{law}   /   C0 instantaneous transfers in U/s","Seconds after opening   •   detail after initial impulse",
                ("Incoming",Supply(x=>N(G(x,"q"),"Incoming")).Skip(1)),("Returning",Supply(x=>N(G(x,"q"),"Returning")).Skip(1)),
                ("Discharge",Supply(x=>N(x,"netRate")).Skip(1)),("Generated",Supply(x=>N(x,"generated")).Skip(1)));
        }
        Write("clearance.csv",milestones.ToString());
        var costs=new StringBuilder("worker,key,warm,coldTrialMs,restoreMs,drift,elapsedMsPerS,cpuMsPerS,frameMs,allocMB,advanceMs,publishMs,pointMs,regionMs,bindMs,gen0,gen1,gen2,pauseMs,lastLoh,stable\n");
        var stats=new StringBuilder("worker,key,operation,n,meanMs,medianMs,p95Ms,p99Ms,maxMs\n");
        var phases=new StringBuilder("worker,key,connect,split,inspect,transport,commit,decay,merge,source,exterior\n");
        for(int i=1;i<=3;i++)
        {
            var p=Read("price"+i);double ticks=N(p,"Frequency")/1000;
            var data=G(p,"data");
            foreach(var warm in A(data,"warm"))
            {
                string key=S(warm,"key");
                var runs=A(data,"windows").Where(x=>S(x,"key")==key).ToArray();
                var spans=runs.GroupBy(r=>N(r,"w")).Select(g=>g.Average(r=>N(r,"elapsed")/ticks)).ToArray();
                Check(spans.Length==5,"windows");
                double drift=spans.TakeLast(2).Average()/spans.Take(2).Average()-1;
                double M(string s)=>Median(runs.Select(r=>N(r,s)));
                double Sum(string s)=>runs.Sum(r=>N(r,s));
                double elapsed=Median(spans)/12;
                double Total(string s)=>Median(runs.Select(r=>A(r,s).Sum(n=>n.GetDouble())/ticks));
                costs.AppendLine($"{i},{key},{S(warm,"stable")},{G(warm,"trials")[0]},{M("restore")/ticks:F4},{drift:F4},{elapsed:F4},{M("cpuMs")/12:F4},{elapsed/60:F4},{M("allocated")/1e6:F4},{Total("steps"):F4},{M("publish")/ticks:F4},{M("point")/ticks:F4},{M("region")/ticks:F4},{Total("bind"):F4},{Sum("g0")},{Sum("g1")},{Sum("g2")},{Sum("pause"):F4},{S(runs.Last(),"loh")},{Math.Abs(drift)<=.20&&G(warm,"stable").GetBoolean()}");
                var trace=A(data,"phases").Single(x=>S(x,"key")==key);
                Check(runs.All(r=>N(r,"sum")==N(trace,"sum")),"trace checksum");
                phases.AppendLine($"{i},{key},"+string.Join(',',Rows(G(trace,"Ticks")).Select(n=>n.GetDouble()/ticks).Append(N(trace,"ExteriorTicks")/ticks)));
                void Distribution(string name,IEnumerable<double> samples)
                {
                    double[] v=samples.Select(n=>n/ticks).Order().ToArray();
                    string P(double q)=>v.Length<(q>.95?100:20)?"NA":v[(int)Math.Ceiling(q*v.Length)-1].ToString("F4");
                    stats.AppendLine($"{i},{key},{name},{v.Length},{v.Average():F4},{Median(v):F4},{P(.95)},{P(.99)},{v.Last():F4}");
                }
                Distribution("request",runs.SelectMany(r=>Rows(G(r,"times")).Select(j=>j.GetDouble())));
                foreach(var group in Enumerable.Range(0,48).GroupBy(k=>k switch{
                    0=>"open",8=>"remove",12 or 28=>"close",16=>"reopen",32=>"pair",40=>"single",
                    >32 and <40=>"two",>12 and <16 or >28 and <32=>"closed",_=>"one"}))
                    Distribution(group.Key,runs.SelectMany(r=>group.Select(k=>G(r,"times")[k].GetDouble())));
            }
        }
        Write("costs.csv",costs.ToString());Write("operations.csv",stats.ToString());Write("phases.csv",phases.ToString());
        var html=new StringBuilder("<!doctype html><meta charset=utf-8><title>Smoke Lab | 6B</title><style>body{background:#091521;color:#acf;font:16px system-ui}img{width:49%}h2{margin-top:3rem}</style><h1>Workshop · C3</h1><p>Open at zero, emission ends at 16 s. Close after 64 s, reopen after 80 s. Click for full size.</p>");
        foreach(var row in Rows(Read("rendered")))
        {
            string name=$"v{S(row,"model")}-{N(row,"tick"):0000}";
            html.AppendLine($"<h2>V{S(row,"model")} · +{N(row,"tick")/40:g} s · Room {N(row,"RoomQuantity"):F2} U</h2>");
            foreach(var image in new[]{name,name+"-supply"})
            {
                Check(File.Exists(Path.Combine(output,image+".png")),"capture");
                html.AppendLine($"<a href='{image}.png'><img loading=lazy src='{image}.png' alt='{image}'></a>");
            }
        }
        Write("index.html",html.ToString());
    }
}
