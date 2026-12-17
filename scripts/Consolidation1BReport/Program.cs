using System.Text.Json;
using System.Globalization;
using J=System.Text.Json.JsonElement;

CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
string root=args[0],dest=args[1];
Directory.CreateDirectory(dest);
var measurements=new List<Result>();
var facts=new List<object>();
var stages=new List<object>();
var times=new List<object>();
var runs=new List<object>();
var errors=new List<string>();
var inputs=new List<string>();
double Median(IEnumerable<double> samples){
    var sorted=samples.Order().ToArray();int i=sorted.Length/2;
    return (sorted[i]+sorted[(sorted.Length-1)/2])/2;
}
double Num(J row,string name)=>row.GetProperty(name).GetDouble();
string Str(J row,string name)=>row.GetProperty(name).GetString()!;
double P(double[] a,double q)=>a[(int)Math.Ceiling(a.Length*q)-1];
string Save(string name,object value){
    var text=JsonSerializer.Serialize(value);
    File.WriteAllText(Path.Combine(dest,name),text+"\n");return text;
}
void Record(string family,string scene,string model,string op,int worker,double cold,bool warmed,List<Window> data,double[]? requests=null)
{
    if(data.Count!=5)throw new InvalidDataException($"{family} {scene} {model}");
    double drift=100*(data.TakeLast(2).Average(x=>x.ns)/data.Take(2).Average(x=>x.ns)-1);
    var row=new Result(family,scene,model,op,worker,Median(data.Select(x=>x.ns)),Median(data.Select(x=>x.bytes)),cold,
        drift,warmed&&Math.Abs(drift)<=20,data.Sum(x=>x.cpu)/data.Sum(x=>x.operations),data.Sum(x=>x.g0),
        data.Sum(x=>x.g1),data.Sum(x=>x.g2),data.Sum(x=>x.pause),data.Max(x=>x.loh),data.Max(x=>2*x.tick/x.operations));
    measurements.Add(row);
    if(requests!=null)Tails(family,scene,model,worker,requests);
}
void Tails(string family,string scene,string model,int worker,double[] a)
{
    Array.Sort(a);
    times.Add(new{family,scene,model,worker,count=a.Length,medianMs=Median(a),p95ms=a.Length>=20?P(a,.95):(double?)null,
        p99ms=a.Length>=100?P(a,.99):(double?)null,maxMs=a[^1]});
}
void Standard(string file){
    var rows=File.ReadLines(file).Select(s=>JsonSerializer.Deserialize<J>(s)).ToArray();
    if(Str(rows[^1],"kind")!="end")throw new InvalidDataException(file);
    var family=Str(rows[0],"family");int worker=(int)Num(rows[0],"worker");
    double tick=1e9/Num(rows[0],"Frequency");
    foreach(var item in rows.Where(r=>Str(r,"kind") is not ("host" or "end" or "timing"))){
        if(Str(item,"kind")=="trajectory"){
            var calls=item.GetProperty("calls").EnumerateArray().Select(x=>x.GetDouble()*tick/1e6).ToArray();
            string label=Num(item,"sec").ToString();
            Tails(family,label,"C3",worker,calls);
            var seconds=Num(item,"sec")-Num(item,"previous");
            facts.Add(new{family,worker,item=new{kind="trajectory",sec=Num(item,"sec"),msPerSecond=Num(item,"ticks")*tick/1e6/seconds,
                records=Num(item,"Records"),links=Num(item,"Links"),bytesPerSecond=Num(item,"bytes")/seconds,cpu=Num(item,"cpuMs")/seconds}});
        }else facts.Add(new{family,worker,item});
    }
    foreach(var group in rows.Where(r=>Str(r,"kind")=="timing").GroupBy(r=>(Str(r,"Case"),Str(r,"Model"),Str(r,"Op")))){
        var (scene,m,op)=group.Key;
        var windows=group.OrderBy(x=>Num(x,"w")).ToArray();
        var data=new List<Window>();
        foreach(var x in windows.Skip(1)){
            double n=Num(x,"N")*Num(x,"calls");
            data.Add(new(Num(x,"ticks")*tick/n,Num(x,"bytes")/n,n,Num(x,"cpuMs"),Num(x,"g0"),Num(x,"g1"),Num(x,"g2"),Num(x,"pauseMs"),Num(x,"loh"),tick));
        }
        Record(family,scene,m,op,worker,Num(windows[0],"cold")*tick/Num(windows[0],"N"),true,data);
    }
}
void Original(string file,bool fire,int worker){
    var raw=JsonSerializer.Deserialize<J>(File.ReadAllText(file));
    J doc=fire?raw.GetProperty("data"):raw;
    double tick=1e9/Num(raw,"Frequency");
    string key=fire?"key":"lane",family=fire?"fire":"transfer";
    foreach(var warm in doc.GetProperty("warm").EnumerateArray()){
        string lane=Str(warm,key);
        string scene=fire?"firstSecond":lane[..1];
        string model=fire?lane=="duplicate"?"SHW-dup":lane:lane[1]=='R'?"D0-dup":"D"+lane[1];
        var w=doc.GetProperty(fire?"windows":"rows").EnumerateArray().Where(x=>Str(x,key)==lane).ToArray();
        var data=new List<Window>();
        foreach(var g in w.GroupBy(x=>Num(x,"w")).OrderBy(x=>x.Key)){
            double Sum(string p)=>g.Sum(x=>Num(x,p));
            double n=fire?Sum("batch"):g.Sum(x=>Num(x.GetProperty("run"),"Trials"));
            data.Add(new((fire?Sum("elapsed")*1e6:Sum("ticks")*tick)/n,Sum(fire?"traffic":"bytes")/n,n,Sum(fire?"cpu":"cpuMs"),
                Sum("g0"),Sum("g1"),Sum("g2"),Sum(fire?"pause":"pauseMs"),g.Max(x=>Num(x,fire?"loh":"lohAfterLastGC")),tick));
        }
        var first=warm.GetProperty("trials")[0].GetDouble();
        Record(family,scene,model,"complete",worker,first*1e6/(fire?Num(w[0],"batch"):1),warm.GetProperty("stable").GetBoolean(),data,
            fire?w.SelectMany(x=>x.GetProperty("calls").EnumerateArray().Select(y=>y.GetDouble()*tick/1e6)).ToArray():null);
        foreach(var phase in fire?new[]{"Setup","Geometry","HeatTicks","HeatPublish","SmokeTicks","Publish","Read","Reuse"}:
            new[]{"Setup","Source","Update","Publish","Read","Wind","Partition","Projection","Transfer","Reverse","Close","Bind","Worst"}){
            double Value(J x){var row=x.GetProperty(fire?"detail":"run");return Num(row,phase)*tick/1e6/(fire||phase=="Worst"?1:Num(row,"Trials"));}
            stages.Add(new{family,scene,model,worker,phase,ms=phase=="Worst"?w.Max(Value):Median(w.Select(Value))});
        }
    }
}
foreach(string csv in Directory.GetFiles(root,"launches.csv",SearchOption.AllDirectories).Order(StringComparer.Ordinal)){
    var directory=Path.GetDirectoryName(csv)!;
    foreach(string row in File.ReadLines(csv).Skip(1)){
        var fields=row.Split(',').Select(x=>x.Trim('"')).ToArray();
        string id=fields[0],state=fields[1],revision=fields[3];
        runs.Add(new{id,state,revision,peak=fields[4],seconds=fields[5]});
        if(state!="ok"){errors.Add(id+" in "+Path.GetFileName(directory));continue;}
        string file=Path.Combine(directory,id+".jsonl");
        int i=id[^1]-'0';
        if(id=="client1" && !File.Exists(file)){
            if(!File.ReadAllText(Path.Combine(directory,id+".log")).Contains("PASS shared ticks"))
                throw new InvalidDataException("Missing micro client result");
            continue;
        }
        if(id.StartsWith("transferChecks")||id.StartsWith("controls")||id.StartsWith("visual"))continue;
        if(id.StartsWith("fire")||id.StartsWith("transfer")){
            bool fire=id.StartsWith("fire");
            file=Path.Combine(directory,(fire?"price":"transferTime")+i+".json");
            Original(file,fire,i);
        }else Standard(file);
        inputs.Add(Path.GetRelativePath(root,file).Replace('\\','/'));
    }
}
var results=new List<Summary>();
foreach(var set in measurements.GroupBy(x=>(x.family,x.scene,x.op,x.model)).OrderBy(g=>g.Key)){
    var (family,scene,op,model)=set.Key;
    var a=set.OrderBy(x=>x.worker).ToArray();
    if(a.Select(x=>x.worker).Distinct().Count()!=a.Length)throw new InvalidDataException("Duplicate successful worker "+set.Key);
    var duplicate=measurements.Where(x=>x.family==family&&x.scene==scene&&x.op==op&&x.model==model+"-dup").OrderBy(x=>x.worker).ToArray();
    double? noise=duplicate.Length==a.Length?a.Zip(duplicate,(x,y)=>100*Math.Abs(y.ns/x.ns-1)).Max():null;
    results.Add(new(family,scene,op,model,a.Length,Median(a.Select(x=>x.ns)),a.Min(x=>x.ns),a.Max(x=>x.ns),
        Median(a.Select(x=>x.bytes)),Median(a.Select(x=>x.coldNs)),a.Max(x=>Math.Abs(x.drift)),noise,
        a.Length>=3&&a.All(x=>x.stable)&&duplicate.All(x=>x.stable),a.Sum(x=>x.g0),a.Sum(x=>x.g1),a.Sum(x=>x.g2),
        a.Sum(x=>x.pause),a.Max(x=>x.loh),a.Max(x=>x.floor),a.Select(x=>x.ns).ToArray(),Median(a.Select(x=>x.cpuMs))));
}
void Csv<T>(string path,List<T> list){
    var cols=typeof(T).GetProperties().Where(p=>!p.PropertyType.IsArray).ToArray();
    File.WriteAllLines(Path.Combine(dest,path),new[]{string.Join(",",cols.Select(c=>c.Name))}.Concat(
        list.Select(item=>string.Join(",",cols.Select(c=>c.GetValue(item))))));
}
Csv("summary.csv",results);Csv("workers.csv",measurements);
// Only apply the comparison screen where a matching duplicate exists.
// 'screen' reports timing only. In particular, slow changes publication cadence.
using(var pairs=new StreamWriter(Path.Combine(dest,"pairs.csv"))){
    pairs.WriteLine("family,scene,op,control,candidate,controlNs,candidateNs,deltaNs,medianPairedPct,noisePct,screen");
    foreach(var a in results.Where(x=>x.noise!=null))
    foreach(var b in results.Where(x=>x.family==a.family&&x.scene==a.scene&&x.op==a.op&&x.model!=a.model&&!x.model.EndsWith("-dup"))){
        var pct=a.perWorker.Zip(b.perWorker,(x,y)=>100*(y/x-1)).ToArray();
        var noise=Math.Max(a.noise!.Value,b.noise??0);
        double floor=Math.Max(Math.Max(a.floor,b.floor),a.op is "complete" or "doorsMesh" or "advance250" or "solve"?1000:1);
        var verdict=!a.stable||!b.stable||a.n!=b.n?"unstable":
            Math.Abs(a.ns-b.ns)>floor&&pct.All(p=>p<0)&&-Median(pct)>Math.Max(10,2*noise)?"lower":
            Math.Abs(a.ns-b.ns)>floor&&pct.All(p=>p>0)&&Median(pct)>Math.Max(10,2*noise)?"higher":"inconclusive";
        pairs.WriteLine($"{a.family},{a.scene},{a.op},{a.model},{b.model},{a.ns},{b.ns},{b.ns-a.ns},{Median(pct)},{noise},{verdict}");
    }
}
var coverage=Path.Combine(root,"coverage.csv");
var data=Save("baseline.json",new{inputs,runs,errors,results,facts,stages,times,
    coverage=File.Exists(coverage)?File.ReadAllLines(coverage):[]});
if(args.Length>2){
    var template=File.ReadAllText(args[2]);
    File.WriteAllText(Path.Combine(dest,"index.html"),template.Replace("/*DATA*/",data));
}
if(args.Length>3){
    var old=JsonSerializer.Deserialize<J>(File.ReadAllText(args[3])).GetProperty("results").Deserialize<Summary[]>()!;
    using var output=new StreamWriter(Path.Combine(dest,"comparison.csv"));
    output.WriteLine("family,scene,op,model,oldNs,newNs,deltaNs,pct,bytesDelta,screen");
    foreach(var r in old){
        var prefix=$"{r.family},{r.scene},{r.op},{r.model},{r.ns}";
        var t=results.FirstOrDefault(x=>(x.family,x.scene,x.op,x.model)==(r.family,r.scene,r.op,r.model));
        if(t==null){output.WriteLine(prefix+",,,,,missing");continue;}
        double pct=(t.ns/r.ns-1)*100;
        double noise=2*Math.Max(t.noise??100,r.noise??100);
        double limit=Math.Max(Math.Max(t.floor,r.floor),r.op is "complete" or "buildReplay" or "complete250"?1000:1);
        var screen=!r.stable||!t.stable||r.n!=t.n||Math.Abs(t.ns-r.ns)<=limit?"review":
            pct>Math.Max(5,noise)&&t.perWorker.Zip(r.perWorker).All(p=>p.First>p.Second)?"investigate":
            -pct>Math.Max(10,noise)&&t.perWorker.Zip(r.perWorker).All(p=>p.First<p.Second)?"candidate":"descriptive";
        output.WriteLine($"{prefix},{t.ns},{t.ns-r.ns},{pct},{t.bytes-r.bytes},{screen}");
    }
}
Console.WriteLine($"{results.Count} rows, {measurements.Count} worker rows, {errors.Count} failed launches");
record Window(double ns,double bytes,double operations,double cpu,double g0,double g1,double g2,double pause,double loh,double tick);
record Result(string family,string scene,string model,string op,int worker,double ns,double bytes,double coldNs,double drift,bool stable,double cpuMs,double g0,double g1,double g2,double pause,double loh,double floor);
record Summary(string family,string scene,string op,string model,int n,double ns,double min,double max,double bytes,double coldNs,double drift,double? noise,bool stable,double g0,double g1,double g2,double pause,double loh,double floor,double[] perWorker,double cpuMs);
