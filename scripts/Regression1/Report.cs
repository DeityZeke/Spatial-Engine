#:property PublishAot=false
using System.Globalization;
using System.Text.Json;
using J = System.Text.Json.JsonElement;
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
var root=args.Single();
string FileAt(string path)=>Path.Combine(root,path);
double Med(IEnumerable<double> values){
    var a=values.Order().ToArray();
    return (a[(a.Length-1)/2]+a[a.Length/2])/2;
}
double Num(J r,string key)=>r.GetProperty(key).GetDouble();
string S(J r,string key)=>r.GetProperty(key).ToString();
var states=new Dictionary<string,string>();
void Match(string key,string data,string job){
    if(!states.TryAdd(key,data)&&states[key]!=data)throw new InvalidDataException($"Diverged {key} {job}: {data} vs {states[key]}");
}
var measurements=new List<Row>();
var phases=new List<object>();
var diagnostics=new List<object>();
var windows=new List<object>();
foreach(var launch in File.ReadLines(FileAt("launches.csv")).Skip(1)){
    var fields=launch.Replace("\"","").Split(',');
    string job=fields[0];
    if(fields[3]!="0"){Console.WriteLine($"Excluded failed launch {job}, exit {fields[3]}");continue;}
    var bits=job.Split('-');
    var (series,id,service,worker)=(bits[0],bits[1],bits[2],int.Parse(bits[3]));
    if(service=="jit")continue;
    if(series=="retry")series="canonical";
    if(series=="screen" && id=="P")series="history";
    var rows=File.ReadLines(FileAt(job+".jsonl")).Select(t=>JsonSerializer.Deserialize<J>(t)).ToArray();
    if(S(rows[^1],"kind")!="end")throw new InvalidDataException(job);
    var hz=Num(rows[0],"Frequency");
    double Ms(double ticks)=>ticks*1000/hz;
    J[] Kind(string kind)=>rows.Where(r=>S(r,"kind")==kind).ToArray();
    var path=Kind("trajectory");
    if(service is "accumulation" or "full"){
        if(!path.Select(r=>(int)Num(r,"sec")).SequenceEqual(new[]{1,8,48,128,256,512,1024}))
            throw new InvalidDataException("checkpoints");
        double initMs=Ms(Num(Kind("init").Single(),"ticks"));
        foreach(var r in path){
            string key=S(r,"sec");
            Match(key,S(r,"state"),job);
            Match(key+"work",string.Join('/',new[]{"Records","Links","Steps","Splits","Merges","Evaluations","Transfers","Ledger","EdgeCapacityBytes"}.Select(k=>S(r,k))),job);
        }
        foreach(var x in Kind("phases"))Match(S(x,"sec"),S(x,"state"),job);
        foreach(var i in Enumerable.Range(0,8)){
            var end=path[Math.Min(i,6)];
            J[] part=i==7?path:[end];
            double Delta(string k)=>Num(end,k)-(i is 0 or 7?0:Num(path[i-1],k));
            double Sum(string k)=>part.Sum(x=>Num(x,k));
            var calls=part.SelectMany(x=>x.GetProperty("calls").EnumerateArray()).Select(x=>Ms(x.GetDouble())).Order().ToArray();
            int n=calls.Length;
            double P(double p)=>calls[(int)Math.Ceiling(n*p)-1];
            double ms=Ms(Sum("ticks")),seconds=n/40d;
            string phase=i==7?"total":S(end,"sec");
            phases.Add(new{job,phase,initMs,ms,cpuMs=Sum("cpuMs"),steps=n,mean=ms/n,median=P(.5),p95=P(.95),
                p99=n>=100?P(.99):(double?)null,max=calls[^1],ups=n*1000/ms,msPerSecond=ms/seconds,msPerFrame=ms/seconds/60,
                evaluations=Delta("Evaluations"),amortizedNs=ms*1e6/Delta("Evaluations"),transfers=Delta("Transfers"),
                splits=Delta("Splits"),merges=Delta("Merges"),records=Num(end,"Records"),links=Num(end,"Links"),
                capacity=Num(end,"EdgeCapacityBytes"),bytes=Sum("bytes"),gen0=Sum("g0"),gen1=Sum("g1"),gen2=Sum("g2"),pauseMs=Sum("pauseMs")});
            measurements.Add(new(series,id,worker,"advance-"+phase,"C3",ms,Sum("cpuMs"),Sum("bytes"),0));
        }
    }
    foreach(var r in rows.Where(r=>S(r,"kind") is "phases" or "trial" or "fire")){
        if(S(r,"kind")=="trial")Match(S(r,"scene"),string.Join('/',new[]{"state","Transfers","Evaluations","Records","Links","Splits","Merges","Ledger","external"}.Select(k=>S(r,k))),job);
        if(S(r,"kind")=="fire"){
            var detail=r.GetProperty("detail");
            Match("fire"+S(r,"name"),S(r,"state")+S(detail,"Balance")+S(detail,"Result"),job);
        }
        diagnostics.Add(new{job,r});
    }
    foreach(var g in Kind("timing").Where(x=>Num(x,"w")>=0).GroupBy(x=>(name:S(x,"Case")+"-"+S(x,"Op"),model:S(x,"Model")))){
        var sample=g.OrderBy(x=>Num(x,"w")).ToArray();
        if(sample.Length!=5)throw new InvalidDataException("windows");
        var costs=sample.Select(x=>Ms(Num(x,"ticks"))/Num(x,"calls")).ToArray();
        double drift=100*Math.Abs(costs.Skip(3).Average()/costs.Take(2).Average()-1);
        double Per(string key)=>sample.Sum(x=>Num(x,key))/sample.Sum(x=>Num(x,"calls"));
        measurements.Add(new(series,id,worker,g.Key.name,g.Key.model,Med(costs),Per("cpuMs"),Per("bytes"),drift));
        windows.Add(new{job,g.Key.name,g.Key.model,drift,ms=Med(costs),cpuMs=Per("cpuMs"),bytes=Per("bytes"),
            calls=sample.Sum(x=>Num(x,"calls")),g0=sample.Sum(x=>Num(x,"g0")),g1=sample.Sum(x=>Num(x,"g1")),g2=sample.Sum(x=>Num(x,"g2")),pause=sample.Sum(x=>Num(x,"pauseMs"))});
    }
}

var stats=measurements.Where(r=>!r.Lane.EndsWith("-dup")).GroupBy(r=>(r.Series,r.Id,r.Name,r.Lane)).Select(g=>{
    var (series,id,name,lane)=g.Key;
    var a=g.OrderBy(x=>x.Worker).ToArray();
    var b=measurements.Where(x=>x.Series==series && x.Id==id && x.Name==name && x.Lane==lane+"-dup").OrderBy(x=>x.Worker).ToArray();
    double[] times=a.Select(x=>x.Ms).ToArray();
    double? noise=b.Length==a.Length?a.Zip(b,(x,y)=>100*Math.Abs(y.Ms/x.Ms-1)).Max():null;
    bool Stable(IEnumerable<Row> rows)=>rows.Max(x=>x.Ms)<=rows.Min(x=>x.Ms)*1.2 && rows.Max(x=>x.Drift)<=20;
    bool stable=a.Length>=3 && Stable(a) && (b.Length==0 || Stable(b));
    return new{series,id,name,lane,n=a.Length,ms=Med(times),min=times.Min(),max=times.Max(),cpuMs=Med(a.Select(x=>x.Cpu)),
        bytes=Med(a.Select(x=>x.Bytes)),noise,stable,times};
}).ToArray();
var pairs=new List<object>();
foreach(var x in stats){
    // Compare options within identical services and revisions within identical lanes.
    var controls=stats.Where(y=>y.name==x.name && y.series==x.series &&
        ((y.lane==x.lane && (y.id=="H0" || y.id=="H2") && y.id!=x.id && x.id!="H0") ||
         (x.lane is "Hybrid" or "Patch" && y.lane=="Full" && y.id==x.id)));
    foreach(var y in controls){
        var changes=x.times.Zip(y.times,(a,b)=>100*(a/b-1)).ToArray();
        double paired=Med(changes);
        double noise=Math.Max(x.noise??100,y.noise??100);
        bool agree=changes.All(t=>t>0)||changes.All(t=>t<0);
        string screen=x.n<3||y.n<3?"descriptive":!x.stable||!y.stable?"unstable":noise>=100?"descriptive":
            agree&&Math.Abs(paired)>=Math.Max(10,2*noise)&&Math.Abs(x.ms-y.ms)>=.001?(paired<0?"lower":"higher"):
            noise<=5&&changes.All(c=>Math.Abs(c)<=10)?"within":changes.All(c=>c>5)&&paired>noise?"investigate":"open";
        var h=stats.FirstOrDefault(v=>v.series==x.series&&v.name==x.name&&v.lane==x.lane&&v.id=="H0");
        double? recovered=y.id=="H2"&&x.id=="P"&&h!=null&&y.ms>h.ms?100*(y.ms-x.ms)/(y.ms-h.ms):null;
        pairs.Add(new{x.series,x.name,control=y.id+" "+y.lane,candidate=x.id+" "+x.lane,before=y.ms,after=x.ms,
            pct=100*(x.ms/y.ms-1),paired,screen,recovered});
    }
}
void Save<T>(string file,IEnumerable<T> values){
    using var csv=File.CreateText(FileAt(file+".csv"));
    bool first=true;
    foreach(var item in values){
        var props=JsonSerializer.SerializeToElement(item).EnumerateObject().Where(p=>p.Value.ValueKind!=JsonValueKind.Array).ToArray();
        if(first)csv.WriteLine(string.Join(',',props.Select(p=>p.Name)));
        first=false;
        csv.WriteLine(string.Join(',',props.Select(p=>p.Value.ToString())));
    }
}
Save("summary",stats); Save("phases",phases); Save("windows",windows); Save("pairs",pairs);
File.WriteAllText(FileAt("diagnostics.json"),JsonSerializer.Serialize(diagnostics));
File.WriteAllText(FileAt("states.json"),JsonSerializer.Serialize(states,new JsonSerializerOptions{WriteIndented=true}));
Console.WriteLine($"Matched {states.Count} distinct state/work keys. {stats.Length} rows.");
foreach(var x in stats.Where(x=>x.name=="advance-total"||x.name=="loaded-advance250"&&x.lane=="C3"))
    Console.WriteLine($"{x.series} {x.id} {x.name} {x.ms:F4} ms {x.min:F4}..{x.max:F4} stable={x.stable}");
var tables=new Dictionary<string,object>();
foreach(var name in new[]{"summary","pairs","phases","windows"}){
    var lines=File.ReadAllLines(FileAt(name+".csv"));
    var keys=lines.FirstOrDefault()?.Split(',')??[];
    tables.Add(name,lines.Skip(1).Select(line=>keys.Zip(line.Split(',')).ToDictionary(z=>z.First,z=>z.Second)));
}
string html=File.ReadAllText("scripts/Regression1/Template.html").Replace("/*DATA*/",JsonSerializer.Serialize(tables));
File.WriteAllText(FileAt("index.html"),html);
record Row(string Series,string Id,int Worker,string Name,string Lane,double Ms,double Cpu,double Bytes,double Drift);
