using System.Diagnostics;
using System.Runtime;
using System.Runtime.Loader;
using static System.Diagnostics.Stopwatch;

var root=Path.GetFullPath(args[0]);
int worker=int.Parse(args[1]);
var time=StartNew();
using var process=Process.GetCurrentProcess();
var lanes=new Dictionary<string,Dictionary<string,Func<long>>>();
Console.WriteLine($"{DateTime.UtcNow:O} {Environment.Version} frequency {Frequency} server {GCSettings.IsServerGC} limit {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
var ids = new[]{"A","B","C"};
foreach(var id in ids.Skip(worker%3).Concat(ids.Take(worker%3)).Append("H")){
    var start=GetTimestamp();
    var context=new AssemblyLoadContext(id);
    var path=Path.Combine(root,id);
    foreach(var module in id=="H"?new[]{"Spatial.Core","Spatial.Wind"}:new[]{"Dynamics"})
        context.LoadFromAssemblyPath(Path.Combine(path,module+".dll"));
    var assembly=context.LoadFromAssemblyPath(Path.Combine(path,id=="A"?"Comparison.dll":"Consumer.dll"));
    var build=assembly.GetType("Work")!.GetMethod("Cases")!.CreateDelegate<Func<Dictionary<string,Func<long>>>>();
    lanes[id]=build();
    if(context.Assemblies.Any(a=>Path.GetDirectoryName(a.Location)!=path))throw new Exception("wrong lane");
    Console.WriteLine($"load and setup {id} {GetTimestamp()-start} ticks");
}
// Same historical delegate in each slot. Its three placements are technical repeats.
foreach(var pair in lanes["H"])
    foreach(var id in ids)lanes[id].Add("Legacy"+pair.Key,pair.Value);
lanes.Remove("H");
var names=lanes["A"].Keys.ToArray();
if(ids.Any(id=>!names.SequenceEqual(lanes[id].Keys)))throw new Exception("jobs");
string[] permutations=["ABC","CBA","BCA","ACB","CAB","BAC"];
var plan=new List<(int round,int slot,string job,string lane)>();
for(int r=0;r<6;r++)
for(int j=0;j<names.Length;j++){
    int k=((r%2==0?j:names.Length-1-j)+r/2*7+worker*3)%names.Length;
    string order=permutations[2*((r/2+k+worker)%3)+(r+k+worker)%2];
    for(int slot=0;slot<3;slot++)plan.Add((r,slot,names[k],order[slot].ToString()));
}
void Audit(List<(int round,int slot,string job,string lane)> rows){
    foreach(var job in names){
        var tape=rows.Where(x=>x.job==job).ToArray();
        if(tape.Length!=18||tape.GroupBy(x=>(x.slot,x.lane)).Any(g=>g.Count()!=2)||
            !tape.GroupBy(x=>x.round).Select(g=>string.Concat(g.Select(x=>x.lane))).Order().SequenceEqual(permutations.Order()))
            throw new Exception("balance");
    }
}
Audit(plan);
var prefix=Path.Combine(root,"worker"+worker);
File.WriteAllLines(prefix+".plan",plan.Select(x=>$"{x.round},{x.slot},{x.job},{x.lane}"));
if(worker==0){
    foreach(var name in names){
        long expected=lanes["A"][name.Replace("Legacy","")]();
        foreach(var id in ids)if(lanes[id][name]()!=expected)throw new Exception(name);
    }
    Console.WriteLine("PASS setup, answers and balance");
    return;
}
using var csv=new StreamWriter(prefix+".csv"){AutoFlush=true};
csv.WriteLine("round,slot,job,lane,phase,n,ticks,cpu100ns,bytes,g0,g1,g2,answer");
(long ticks,long answer) Measure(string job,string lane,int n,string phase,int round=-1,int slot=-1){
    var run=lanes[lane][job];
    var cpu=process.TotalProcessorTime.Ticks;
    int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
    long bytes=GC.GetAllocatedBytesForCurrentThread();
    long start=GetTimestamp();
    var sum=Repeat(run,n);
    // Capture every block in the window. Use equal block sizes and compare block
    // checksums even when the faster lane completes more blocks in the same time.
    int block=n;
    if(phase=="run"){
        while(GetTimestamp()-start < Frequency*32/1000){
            if(Repeat(run,block)!=sum)throw new Exception("non-repeatable block "+job);
            n=checked(n+block);
        }
    }
    var ticks=GetTimestamp()-start;
    bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
    cpu=process.TotalProcessorTime.Ticks-cpu;
    csv.WriteLine($"{round},{slot},{job},{lane},{phase},{n},{ticks},{cpu},{bytes},{GC.CollectionCount(0)-a},{GC.CollectionCount(1)-b},{GC.CollectionCount(2)-c},{sum}");
    if(phase=="run"&&ticks<Frequency*12/1000)throw new Exception("short");
    if(time.Elapsed.TotalSeconds>195)throw new TimeoutException();
    return(ticks,sum);
}
var loops=new Dictionary<string,int>();
foreach(var name in names){
    int count=2;
    foreach(string id in lanes.Keys){
        Measure(name,id,1,"cold");
        int n=2;
        long elapsed;
        do{
            elapsed=Measure(name,id,n,"warm").ticks;
            if(elapsed<Frequency/80)n*=2;
        }while(elapsed<Frequency/80);
        for(int pass=0;pass<3;pass++)elapsed=Measure(name,id,n,"pilot").ticks;
        count=Math.Max(count,checked((int)(n*0.032*Frequency/Math.Max(elapsed,1)))&~1);
    }
    loops[name]=count;
}
// Recalibrate only after all lanes of every workload have warmed up.
foreach(var name in names){
    int count=2;
    foreach(string id in lanes.Keys){
        int n=loops[name];
        var fastest=Enumerable.Range(0,3).Min(_=>Measure(name,id,n,"calibrate").ticks);
        count=Math.Max(count,checked((int)(n*0.003*Frequency/Math.Max(fastest,1)))&~1);
    }
    loops[name]=count;
}
var executed=new List<(int,int,string,string)>();
long answer=0;
foreach(var row in plan){
    var trial=Measure(row.job,row.lane,loops[row.job],"run",row.round,row.slot);
    if(row.slot>0&&trial.answer!=answer)throw new Exception(row.job);
    answer=trial.answer;
    executed.Add(row);
}
Audit(executed);
if(!plan.SequenceEqual(executed))throw new Exception("order");
Console.WriteLine($"PASS {executed.Count} windows elapsed {time.Elapsed.TotalSeconds:F3}s peakWS={process.PeakWorkingSet64} processCPU={process.TotalProcessorTime.TotalSeconds} pause={GC.GetTotalPauseDuration().TotalMilliseconds}ms");
static long Repeat(Func<long> run,int n){
    long sum=0;
    for(int i=0;i<n;i++)sum=unchecked(sum+run());
    return sum;
}
