using System.Globalization;
using System.Runtime.CompilerServices;
using SpatialLab.Flow;
using J=System.Text.Json.JsonElement;

internal static partial class Program
{
    static string Classify(double ratio)=>ratio<=.25?"strong":ratio<=.5?"meaningful":ratio<=.8?"limited":ratio<=1?"marginal":"regression";
    static void WebReport()
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        var profiles=Load("webcheck").EnumerateArray().Where(r=>r.TryGetProperty("p",out _)).ToArray();
        var mem=Enumerable.Range(1,3).SelectMany(i=>All(Load("resident"+i),"rows")).ToArray();
        var owners=new Dictionary<(string,int,int),double>();
        using var table=Table("ownership","fixture,d,store,payload,reader,writerPlusReader,increment,extraHistory,allocation,traceCapacity,liveRatio,liveClass,payloadRatio,payloadClass,livePerCell");
        foreach(var group in mem.GroupBy(x=>(name:Str(x,"name"),d:(int)V(x,"d"))))
        {
            var (name,d)=group.Key;
            double dense=0,bytes=0;
            for(int i=0;i<4;i++)
            {
                var rows=group.Where(x=>V(x,"mode")==i).ToArray();
                double M(string key)=>Median(rows.Select(x=>V(x,key)));
                double R(string key)=>Median(rows.Select(x=>V(x.GetProperty("r"),key)));
                double live=M("reader"),payload=R("Payload");
                if(i==0){dense=live;bytes=payload;}
                owners[(name,d,i)]=live;
                table.WriteLine(Line(name,d,"S"+i,payload,live,M("owner"),M("increment"),M("historical"),R("Traffic"),
                    R("TraceCapacity"),live/dense,Classify(live/dense),payload/bytes,Classify(payload/bytes),16*live/bytes));
            }
        }
        using var stats=Table("structure","fixture,axis,d,events,eventCapacityBytes,rawSpans,vertices,positions,edges,segments,samples,extraSamples,incidentEndpointsSaved,meanLength,medianLength,maxLength,meanBranch,maxBranch,eventsPerMetre,verticesPerMetre,edgesPerMetre,geometryRatio,responseRatio,passCells,convergentSites,topology,lookup,response,weights,web,simple,dense,webPerCell,webPerSolid,webPerMetre,packedEstimate,independentEight");
        using var phase=Table("construction","fixture,axis,d,solveMs,capturedMs,blocksMs,s2Ms,s3ProfileMs,foldMs,dedupMs,encodeMs,responseMs,lookupMs,traffic,processPeak");
        foreach(var r in profiles)
        {
            var b=r.GetProperty("b");var p=r.GetProperty("p");var s=r.GetProperty("structure");
            double A(string k)=>V(r,k);
            double P(string k)=>V(p,k);
            var counts=All(s,"Counts");
            double pass=V(s,"Writes")-counts.Skip(1).Take(4).Sum(x=>x.GetDouble());
            double l=V(b,"Length"),cells=A("dense")/16;
            // The first archive estimated a 40-byte event before runtime layout verification.
            double trace=r.TryGetProperty("eventCapacity",out var cap)?cap.GetInt64()*Unsafe.SizeOf<WindMark>():
                A("rawBytes")/40*Unsafe.SizeOf<WindMark>();
            stats.WriteLine(Line(Str(r,"name"),V(b,"Axis"),A("d"),V(s,"Total"),trace,P("RawSpans"),A("Vertices"),
                P("Positions"),A("Edges"),A("Spans"),A("Samples"),A("Samples")-A("Spans"),2*A("Edges")-A("Vertices"),
                A("average"),A("median"),A("maximum"),P("Branches")==0?0:P("Branching")/P("Branches"),P("MaxDegree"),
                V(s,"Total")/l,A("Vertices")/l,A("Edges")/l,P("RawSpans")/A("Spans"),cells/A("Samples"),pass,A("arrivals"),
                A("Topology"),A("LookupBytes"),A("ResponseBytes"),A("weights"),A("Payload"),A("simple"),A("dense"),A("Payload")/cells,
                A("solids")==0?"":A("Payload")/A("solids"),A("Payload")/l,A("Payload")-12*A("Samples"),8*A("Payload")));
            double T(string key)=>V(r.GetProperty(key),"wall");
            double Time(string key)=>1000*P(key)/System.Diagnostics.Stopwatch.Frequency;
            phase.WriteLine(Line(Str(r,"name"),V(b,"Axis"),A("d"),T("solve"),T("capture"),T("blocks"),T("s2"),T("s3"),
                Time("Fold"),Time("Index"),Time("Encode"),Time("Responses"),Time("Lookup"),
                V(r.GetProperty("s3"),"allocated"),V(r.GetProperty("s3"),"peakProcess")));
        }
        J Row(string n,int d=16)=>profiles.First(r=>Str(r,"name")==n && V(r,"d")==d);
        string[] names=["ordinary","wall","posts","checker","sparse","dense"];
        void Bars(string file,string title,string sub,string[] keys,params (string label,Func<J,double> read)[] series)
            =>Plot(file,title,sub,keys,series.Select(item=>(item.label,keys.Select(n=>item.read(Row(n))).ToArray())).ToArray());
        Bars("events","Traversal events and indexed records","E16. Each explicit edge preserves its own identity.",names,
            ("Events",r=>V(r.GetProperty("structure"),"Total")),("Vertices",r=>V(r,"Vertices")),("Edges",r=>V(r,"Edges")));
        Bars("distance","Empty passage   /   span count","8 × 8 m inlet. Independent of traversal length. 4096 m unsupported.",
            ["empty16","empty64","empty256","empty1024","empty2048"],("Retained",r=>V(r,"Spans")));
        string[] lengths=["1","2","3–4","5–8","9–16","17–32","33+"];
        int[] ends=[1,2,4,8,16,32,2048];
        Plot("lengths","Segment lengths   /   percent","Length in metres. Includes one-plane branches and blocked footprints.",lengths,
            new[]{"ordinary","posts","sparse","dense"}.Select(n=>(n,ends.Select((end,i)=>
                All(Row(n).GetProperty("p"),"Lengths").Select((v,j)=>j<=(i==0?0:ends[i-1])||j>end?0:v.GetDouble()).Sum()*100/V(Row(n),"Spans")).ToArray())).ToArray());
        Bars("topology","Topology and complete array payload   /   KiB","Ordinary +X. All E16. Includes flags and edge types.",names,
            ("Topology",r=>V(r,"Topology")/1024),("S3 reader",r=>V(r,"Payload")/1024),("Lookup",r=>V(r,"LookupBytes")/1024));
        Plot("managed","Complete managed readers   /   KiB","Median forced-collection differences, including shared inputs once per reader. E16.",names,
            Enumerable.Range(0,4).Select(i=>("S"+i,names.Select(n=>owners[(n,16,i)]/1024).ToArray())).ToArray());
        Plot("ownership","Ordinary ownership   /   KiB","E16. Compare encoded arrays with live reader and retained construction state.",["S0","S1","S2","S3"],
            new[]{"Payload","Reader","WriterAndReader"}.Select(k=>(k,Enumerable.Range(0,4).Select(i=>
                Median(mem.Where(x=>Str(x,"name")=="ordinary" && V(x,"mode")==i && V(x,"d")==16).Select(x=>V(x.GetProperty("r"),k)))/1024).ToArray())).ToArray());
        Bars("forest","Forest density   /   records","Same box. Tree spacing 16 m and 4 m respectively. E16.",["sparse","dense"],
            ("Vertices",r=>V(r,"Vertices")),("Edges",r=>V(r,"Edges")),("Segments",r=>V(r,"Spans")));
        Plot("distanceEffect","Recovery choices   /   edges","Changing duration also changes environmental behavior.",names,
            new[]{16,3}.Select(d=>("E"+d,names.Select(n=>V(Row(n,d),"Edges")).ToArray())).ToArray());
        ReportWebTime();
    }

    static void ReportWebTime()
    {
        var sets=Enumerable.Range(1,3).Select(i=>All(Load("webtime"+i),"rows")).ToArray();
        using var time=Table("timing","fixture,d,path,method,round,count,ms,cpuMs,allocated,pause,g0,g1,g2,drift,stable,ratio");
        using var summary=Table("summary","fixture,d,path,method,count,ms,usPerPoint,noise,margin,ratio,band,status,low,high");
        var costs=new Dictionary<(string,int,string,string),double>();
        foreach(var row in sets[0])
        {
            var name=Str(row,"name");
            var path=Str(row,"path");
            var method=Str(row,"method");
            int d=(int)V(row,"d");
            double count=V(row,"count");
            var group=sets.Select(set=>set.Where(x=>Str(x,"name")==name && V(x,"d")==d && Str(x,"path")==path)
                .ToDictionary(x=>Str(x,"method"))).ToArray();
            string control=path=="build"?"solve":"S0";
            double noise=0;
            List<double> ratios=[],means=[];
            bool valid=true;
            for(int i=0;i<3;i++)
            {
                var r=group[i][method];
                var a=group[i][control];var b=group[i]["repeat"];
                double best=Math.Min(V(a,"ms"),V(b,"ms"));
                noise=Math.Max(noise,Math.Max(V(a,"ms"),V(b,"ms"))/best-1);
                var windows=All(r,"windows");
                double S(string key)=>windows.Sum(x=>V(x,key));
                bool Ok(J j)=>j.GetProperty("stable").GetBoolean() && Math.Abs(V(j,"drift"))<=.1;
                bool stable=Ok(r) && Ok(a) && Ok(b);
                valid&=stable;
                double ms=V(r,"ms");
                means.Add(ms);ratios.Add(ms/best);
                time.WriteLine(Line(name,d,path,method,i+1,count,ms,Median(windows.Select(x=>V(x,"Cpu"))),
                    Median(windows.Select(x=>V(x,"Bytes"))),S("Pause"),S("G0"),S("G1"),S("G2"),V(r,"drift"),stable,ms/best));
            }
            double avg=Median(means),ratio=Median(ratios),margin=Math.Max(.1,2*noise);
            costs[(name,d,path,method)]=avg;
            summary.WriteLine(Line(name,d,path,method,count,avg,avg*1000/count,noise,margin,ratio,
                ratio<=1.1?"1.10":ratio<=1.25?"1.25":ratio<=1.5?"1.50":ratio<=2?"2.00":">2",
                !valid?"drift":path=="build"?"phase":ratios.Min()>1+margin?"material":"other",ratios.Min(),ratios.Max()));
        }
        string[] paths=["stationary","moving","random","branch"];
        double Cost(string path,string method)=>costs[("ordinary",16,path,method)];
        Plot("sampling","512 raw reads   /   microseconds","Ordinary E16. Handles exclude initial search. Reuse includes misses.",paths,
            new[]{"S0","S1","S3","reuse"}.Select(m=>(m,paths.Select(p=>1000*Cost(p,m)).ToArray())).ToArray());
        Plot("access","512 raw reads   /   microseconds","Ordinary E16. Prepared handles are checked against their footprint.",paths,
            new[]{"S0","S2","handle","S3"}.Select(m=>(m,paths.Select(p=>1000*Cost(p,m)).ToArray())).ToArray());
        using var amort=Table("amortization","fixture,d,path,store,buildMs,batchMs,one,ten,hundred,thousand");
        foreach(var ((n,d,path,id),t) in costs)
        {
            if(path=="build" || id is not ("S0" or "S1" or "S2" or "S3")) continue;
            double build=costs[(n,d,"build",id is "S0" or "S1"?"solve":"trace")]+(id=="S0"?0:costs[(n,d,"build",id)]);
            amort.WriteLine(Line(n,d,path,id,build,t,build+t,build+10*t,build+100*t,build+1000*t));
        }
        Plot("lifetime","Build and repeated batches   /   projected ms","Ordinary E16. Measured phase medians, 512 random reads per batch.",["1","10","100","1000"],
            new[]{"S0","S1","S2","S3"}.Select(m=>(m,new[]{1,10,100,1000}.Select(k=>Cost("build",m is "S0" or "S1"?"solve":"trace")+
                (m=="S0"?0:Cost("build",m))+k*Cost("random",m)).ToArray())).ToArray());
        var replay=Load("replay");
        using var trials=Table("integrated","condition,d,store,builds,meanBuild,prepare,sample,wall,cpu,allocated,pause,g0,g1,g2,checksum");
        foreach(var row in All(replay,"rows"))
        {
            var a=row.GetProperty("trial");
            double T(string k)=>V(a,k)*1000/V(replay,"Frequency");
            int count=All(a,"Builds").Length;
            var gc=All(a,"GCCounts");
            trials.WriteLine(Line(Str(row,"condition"),V(row,"d"),V(row,"id"),count,T("Prep")/count,T("Ready"),T("Sample"),
                T("Total"),V(a,"Cpu100ns")/1e4,V(a,"Alloc"),V(a,"Pause100ns")/1e4,gc[0],gc[1],gc[2],V(a,"Checksum")));
        }
        Console.WriteLine("PASS G0 reports");
    }
}
