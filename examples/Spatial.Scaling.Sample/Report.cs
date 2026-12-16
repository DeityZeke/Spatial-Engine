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
    // Equally spaced categories. Longitudinal traces use equal distances.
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

    static void Report()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var rounds=Enumerable.Range(1,3).Select(i=>All(Load("round"+i),"rows")).ToArray();
        string[] names=["sparse","dense","posts","checker16"];
        string[] layouts=["A","duplicate","U1","U2"];
        var med=new Dictionary<(string,string),double>();
        using var timing=Table("windows","fixture,layout,round,firstMs,stable,drift,ms,cpuMs,prepMs,publishUs,sampleMs,allocated,g0,g1,g2,pauseMs,msPerSecondAt0.1Hz,at1Hz,at5Hz,at10Hz");
        using var gates=Table("gates","fixture,round,A,duplicate,U1,U2,gateFraction,U1saving,U2saving,eligible");
        foreach(var name in names)
        {
            var all=rounds.Select(r=>r.Where(a=>Str(a,"Name")==name).ToDictionary(a=>Str(a,"layout"))).ToArray();
            double gate=Math.Max(.1,2*all.Max(r=>Math.Max(V(r["A"],"full"),V(r["duplicate"],"full"))/Math.Min(V(r["A"],"full"),V(r["duplicate"],"full"))-1));
            foreach(string l in layouts) med[(name,l)]=Median(all.Select(r=>V(r[l],"full")));
            for(int i=0;i<3;i++)
            {
                var r=all[i];
                double T(string l)=>V(r[l],"full");
                gates.WriteLine(Line(name,i+1,T("A"),T("duplicate"),T("U1"),T("U2"),gate,
                    1-T("U1")/Math.Min(T("A"),T("duplicate")),1-T("U2")/Math.Min(T("A"),T("duplicate")),
                    r.Values.All(a=>a.GetProperty("stable").GetBoolean()&&Math.Abs(V(a,"drift"))<=.1)));
                foreach(var l in layouts)
                {
                    var a=r[l];
                    var windows=All(a,"windows");
                    double M(string key)=>Median(windows.Select(w=>V(w,key)));
                    double Sum(string key)=>windows.Sum(w=>V(w,key));
                    double ms=T(l);
                    timing.WriteLine(Line(name,l,i+1,V(a.GetProperty("cold"),"Full"),Str(a,"stable"),V(a,"drift"),ms,M("Cpu"),
                        M("Prepare"),1000*M("Publish"),M("Sample"),M("Bytes"),Sum("G0"),Sum("G1"),Sum("G2"),Sum("Pause"),ms*.1,ms,ms*5,ms*10));
                }
            }
        }
        Plot("cost","Complete rebuild and 4,096 reads  /  ms","Median of three sustained round medians. Occupancy prepared before timing.",names,
            layouts.Select(l=>(l,names.Select(a=>med[(a,l)]).ToArray())).ToArray());
        using var table=Table("cases","name,width,height,length,pitch,trees,occupied,bricks,mode,layout,slab,inlet,peak,end,generated,visits,queries,fine,splits,merges,terminal,openArea,unitEnd,meanActive,meanUnits,peakUnits,uniform,exchange,ms,scratch,retained,peakProcess,mergeRecovery");
        using var trends=Table("trend","case,mode,layout,slab,metric,lateMean,firstQuarter,lastQuarter,cv,plateau");
        var cases=new Dictionary<string,J>();
        foreach(string path in Directory.GetFiles(output,"*.json").Order())
        {
            string name=Path.GetFileNameWithoutExtension(path);
            if(name is "cpu" or "frames" or "initial-frames" or "headless" or "rendered" or "simple" or "resolution" or "samplers" ||name.StartsWith("round")) continue;
            var item=Load(name);
            if(!item.TryGetProperty("trials",out var trials)) continue;
            cases.Add(name,item);
            var c=item.GetProperty("c");
            foreach(var t in trials.EnumerateArray())
            {
                string mode=Str(t,"mode");
                if(mode=="edit") continue;
                var g=item.GetProperty("geometry");
                bool s=mode=="S";
                var rows=All(t,"rows");
                var end=rows[^1];
                double area=V(c,"W")*V(c,"H");
                double A(string k)=>rows.Average(x=>V(x,k));
                double inlet=V(t,s?"initial":"Initial"),peak=V(t,s?"peak":"PeakBeams");
                var costs=t.GetProperty("costs");
                string layout=s?"binary":Str(t,"layout");
                double slab=s?0:V(t,"slab");
                table.WriteLine(Line(name,V(c,"Width"),V(c,"Height"),V(c,"Length"),V(c,"Pitch"),V(g,"Trees"),V(g,"occupied"),
                    V(g,"Bricks"),mode,layout,slab,inlet,peak,V(end,"Active"),s?V(end,"Records"):V(t,"generated"),V(end,"Visits"),
                    s?V(end,"Queries"):V(t,"Queries"),s?V(end,"Fine"):V(t,"FineReads"),V(end,"Splits"),s?0:V(end,"Merges"),
                    s?V(end,"Terminal"):0,V(end,"Open"),V(end,"Units")/area,A("Active"),A("Units")/area,rows.Max(x=>V(x,"Units"))/area,
                    s?0:A("Uniform")/area,s?0:V(t,"Exchanges")/Math.Max(1,V(t,"Candidates")),V(costs,"wall"),
                    V(t,s?"buffers":"Scratch"),s?0:V(t,"retained"),V(costs,"peakProcess"),
                    !s&&peak>inlet?((peak-V(end,"Active"))/(peak-inlet)).ToString("G8"):""));
                if(name is not ("prefix2048" or "kilometre" or "heightLong" or "longDense" or "clear2048")) continue;
                var blocks=rows.Chunk(s?1:16).ToArray();
                foreach(string metric in new[]{"Active","Units","msPerM","visitsPerM"})
                {
                    double[] v=blocks.Select((b,i)=>{
                        double Sum(string key)=>V(b[^1],key)-(i==0?0:V(blocks[i-1][^1],key));
                        return metric switch {"msPerM"=>Sum(s?"ms":"Milliseconds")/16,"visitsPerM"=>Sum("Visits")/16,_=>b.Average(r=>V(r,metric))};
                    }).Skip(blocks.Length/2).ToArray();
                    double mean=v.Average(),start=v.Take(v.Length/4).Average(),last=v.TakeLast(v.Length/4).Average();
                    double cv=mean==0?0:Math.Sqrt(v.Average(x=>(x-mean)*(x-mean)))/mean;
                    trends.WriteLine(Line(name,mode,layout,slab,metric,mean,start,last,cv,Math.Abs(last-start)<=mean*.1 && cv<=.15));
                }
            }
        }
        J Trial(string name,string mode="E",string layout="A")=>All(cases[name],"trials").First(t=>Str(t,"mode")==mode && (mode=="S"||Str(t,"layout")==layout));
        J[] Trace(string name,string mode)=>All(Trial(name,mode),"rows");
        (string,double[])[] Series(string[] modes,string name,Func<J,double> read,bool delta=false)=>
            modes.Select(mode=>{
                double last=0;
                var v=Trace(name,mode).Chunk(mode=="S"?1:16).Select(b=>{
                    var a=read(b[^1]);double value=delta?(a-last)/16:a;last=a;return value;
                }).ToArray();
                return (mode,v);
            }).ToArray();
        string[] Labels(int n)=>Enumerable.Range(1,n).Select(i=>(16*i).ToString()).ToArray();
        string[] modes=["S","R","E"];
        Plot("population","Active records after each 16 m","64 x 32 m inlet. S retains open owners only. R and E include solid positions.",Labels(128),
            Series(modes,"prefix2048",t=>V(t,"Active")));
        Plot("work","Cumulative traversal visits","Prefix distance in metres. S counts volume visits. R and E count tile operations.",Labels(128),
            Series(modes,"prefix2048",t=>V(t,"Visits")));
        Plot("marginal","Additional visits per metre","Change in cumulative counts over consecutive 16 m intervals. Timing trends in trend.csv.",Labels(128),
            Series(modes,"prefix2048",t=>V(t,"Visits"),true));
        Plot("exit","From woodland to clearing","First 128 m wooded. I disables exterior supply and damping. Samples every 16 m.",Labels(16),
            Series(["S","R","I","E"],"exit",t=>V(t,"Active")));
        string[] spacing=["16","8","4","2"];
        Plot("density","Peak fragmentation ratio","64 x 32 x 128 m  /  tree spacing in metres. Each peak divided by its own inlet.",spacing,
            modes.Select(m=>(m,spacing.Select(d=>{
                var t=Trial("density"+d,m);return V(t,m=="S"?"peak":"PeakBeams")/V(t,m=="S"?"initial":"Initial");
            }).ToArray())).ToArray());
        Plot("memory","Tracked solver scratch  /  KiB","Array payloads only. Retained fields are identical within fixtures.",names,
            new[]{"A","U1","U2"}.Select(l=>(l,names.Select(n=>V(Trial(n,"E",l),"Scratch")/1024).ToArray())).ToArray());
        string[] forms=["0","1","2","3","4"];
        Plot("complexity","Forest preparation  /  ms","F0 to F4 with diagnostics. One run each, including per-plane observation.",forms,
            new[]{"A","U2"}.Select(l=>(l,forms.Select(n=>V(Trial("form"+n,"E",l),"Ms")).ToArray())).ToArray());
        var res=Load("resolution").EnumerateArray().ToArray();
        Plot("fidelity","Velocity RMS error  /  m/s","U2 pitch in metres against 0.25 m adaptive posts. See resolution.json for geometry and flux.",res.Select(x=>Str(x,"pitch")).ToArray(),
            ("RMS",res.Select(x=>V(x,"rms")).ToArray()));
        Plot("limits","Observed output storage  /  MiB","Completed E only. At 64 x 64 x 2048 the dense request stopped before allocation.",
            ["64 x 32 x 256","64 x 32 x 2048","64 x 64 x 2048"],
            ("Dense",[V(Trial("prefix256"),"retained")/1048576,V(All(cases["prefix2048"],"trials")[^1],"retained")/1048576,double.NaN]),
            ("Slab only",[double.NaN,V(Trial("prefix2048"),"slab")*2048/65536,V(Trial("heightLong"),"slab")*4096/65536]));
        using var segments=Table("segments","name,section,metres,end,peakToHere,visits,splits,merges,candidates,transfers,writes,incrementalMs");
        foreach(string name in cases.Keys.Where(n=>n.StartsWith("channel")||n.StartsWith("offset")||n.StartsWith("grid")||n=="two"||n.StartsWith("exit")))
        {
            var t=Trace(name,"E");
            var c=cases[name].GetProperty("c");
            int pos=0;
            void Segment(string title,int until)
            {
                if(until<=pos) return;
                var end=t[until-1];
                double D(string k)=>V(end,k)-(pos>0?V(t[pos-1],k):0);
                segments.WriteLine(Line(name,title,until-pos,V(end,"Active"),V(end,"Peak"),D("Visits"),D("Splits"),
                    D("Merges"),D("Candidates"),D("Transfers"),D("Writes"),D("Milliseconds")));
                pos=until;
            }
            if(name.StartsWith("channel"))
            {
                Segment("upstream",7);
                Segment("entrance",9);
                Segment("body",8+(int)V(c,"Thickness"));
                Segment("wake",pos+16);
            }
            else if(name.StartsWith("offset")||name.StartsWith("grid"))
            {
                for(int i=0;i<V(c,"Rows");i++)
                {
                    int k=8+i*(1+(int)V(c,"Interval"));
                    Segment("before"+i,k-1);Segment("row"+i,k+1);
                }
            }
            else
            {
                Segment("forest",128);Segment("recovery",144);Segment("open",252);
            }
            Segment("remaining",t.Length);
        }
        string[] scenes=["empty64","posts","checker16","sparse","dense","form4","exit"];
        Plot("use","Meaningful transfers  /  candidate edges (%)","E adaptive. Empty has no candidate edges and is omitted.",scenes[1..],
            ("Exchange",scenes[1..].Select(n=>100*V(Trial(n),"Exchanges")/V(Trial(n),"Candidates")).ToArray()));
        Plot("uniform","Exact prevailing fraction (%)","E adaptive. Includes solids in the volume denominator.",scenes,
            ("Exposed",scenes.Select(n=>100*Trace(n,"E").Sum(x=>V(x,"Uniform"))/V(Trial(n),"Writes")).ToArray()));
    }
}
