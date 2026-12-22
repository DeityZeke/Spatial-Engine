using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;

class Schedule
{
    record Case(string Name,string[] Ids,int Units);
    static IEnumerable<Case> Cases(){
        string[] main=["Next","Fast","Six","Index"],segment=["S64","S64Six","S64Index"],lower=["Direct","Next","Six","Index"];
        Case C(string op,int n=4096,int reads=0,string mode="Clip",string[]? ids=null,int units=2,string group="ordinary")
            =>new($"{group}/{op}/{n}/{reads}/{mode}",ids??main,units);
        foreach(int n in new[]{4096,65536}){
            foreach(string op in new[]{"center","tower","content","build","axis","diagonal"})
                yield return C(op,n,units:op switch{"axis" or "diagonal"=>16,"build"=>1,"content"=>64,_=>2});
            foreach(string op in new[]{"center","tower","content","diagonal","build"})
                yield return C(op,n,ids:segment,units:op=="diagonal"?16:op=="build"?1:2,group:"segment");
        }
        foreach(var op in new[]{"noop","gap","cube","density","corner","outlier","basement","swap","bulk","settlements","perStrip","perRoot","shrink","follow","held"})
            yield return C(op,units:op switch{"shrink" or "held"=>64,"perRoot" or "perStrip" or "follow"=>16,_=>2});
        foreach(int n in new[]{16,256})yield return C("center",n,units:64);
        foreach(var mode in new[]{"Direct","Clip","Coarse"}){
            yield return C("retire",65536,mode:mode);
            yield return C("retire",65536,mode:mode,ids:segment,group:"segment");
        }
        foreach(var op in new[]{"center","tower","content"})
            yield return C(op,65536,ids:["S256","S256Six"],group:"wide");
        foreach(var op in new[]{"late","short","miss","budget","fixed","advance","hot","shuffle","sweep","acquire"})
            yield return C(op,65536,ids:op is "late" or "short" or "miss"?lower:main,
                units:op switch{"sweep" or "shuffle"=>65536,"late" or "miss"=>16,_=>4096});
        foreach(int n in new[]{4096,65536})foreach(int count in new[]{0,1,10,100})
            yield return C("outside",n,count,ids:lower);
        foreach(int count in new[]{1,10,100})yield return C("tower",4096,count,ids:lower,group:"demand");
        yield return C("mixed",65536,40,ids:lower);
        yield return C("material",65536,64);
        yield return C("voxel",1,mode:"Direct",units:1);
    }
    static IEnumerable<string> Plan(Case c){
        int n=c.Ids.Length;
        var rows=new List<int[]>();
        for(int j=0;j<n;j++){
            var order=Enumerable.Range(0,n).Select(i=>(i+j)%n).ToArray();
            rows.Add(order);rows.Add(order.Reverse().ToArray());
        }
        foreach(int a in rows[0])foreach(int b in rows[0])
            if(rows.Count(r=>r[b]==a)!=2||a!=b&&rows.Count(r=>Array.IndexOf(r,a)<Array.IndexOf(r,b))!=n)
                throw new Exception("balance");
        for(int i=0;i<rows.Count;i++)for(int j=0;j<n;j++)yield return $"{c.Name},{i},{j},{c.Ids[rows[i][j]]}";
    }
    static void Main(string[] args){
        var cases=Cases().ToArray();
        if(cases.DistinctBy(c=>c.Name).Count()!=cases.Length)throw new Exception("duplicates");
        var plan=cases.SelectMany(Plan).ToArray();
        string root=args[0],dest=root+"/"+args[1];
        Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, server {GCSettings.IsServerGC}, mode {GCSettings.LatencyMode}, CPU {Environment.ProcessorCount}, heap {GC.GetGCMemoryInfo().TotalAvailableMemoryBytes}");
        var factories=cases.SelectMany(c=>c.Ids).Except(["Direct"]).Distinct().ToDictionary(id=>id,id=>
            Assembly.LoadFile(Path.GetFullPath($"{root}/canonical/{id}/bin/Release/net11.0/{id}.dll")).GetType("Work")!.GetMethod("Make")!.CreateDelegate<Func<string,Func<int,long>>>());
        File.WriteAllLines(dest+".plan",plan);
        var check=args[1]=="check";
        using(var log=new StreamWriter(dest+".csv")){
            log.WriteLine("case,round,pos,id,units,calls,sum,checksum,ms,ns,bytes,g0,g1,g2");
            var timer=Stopwatch.StartNew();
            foreach(var c in cases){
                string spec=c.Name[(c.Name.IndexOf('/')+1)..];
                var methods=c.Ids.ToDictionary(id=>id,id=>id=="Direct"?factories["Next"](spec.Replace("/Clip","/Direct")):factories[id](spec));
                long checksum=methods[c.Ids[0]](c.Units);
                void Record(string row,int minimum){
                    var method=methods[row.Split(',')[3]];
                    int a=GC.CollectionCount(0),b=GC.CollectionCount(1),d=GC.CollectionCount(2);
                    long calls=0,sum=0,allocation=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
                    do{sum+=method(c.Units);calls++;}while(Stopwatch.GetElapsedTime(t).TotalMilliseconds<minimum);
                    double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                    long bytes=GC.GetAllocatedBytesForCurrentThread()-allocation;
                    if(sum!=checksum*calls)throw new InvalidDataException(row+" checksum");
                    long count=calls*c.Units;
                    log.WriteLine($"{row},{c.Units},{calls},{sum},{checksum},{ms},{ms*1e6/count},{(double)bytes/count},{GC.CollectionCount(0)-a},{GC.CollectionCount(1)-b},{GC.CollectionCount(2)-d}");
                }
                for(int j=0;j<c.Ids.Length;j++)Record($"{c.Name},-1,{j},{c.Ids[j]}",check?0:40);
                if(!check)foreach(var row in Plan(c))Record(row,20);
                log.Flush();
                if(timer.Elapsed.TotalMinutes>7)throw new TimeoutException();
            }
        }
        if(!check){
            var actual=File.ReadLines(dest+".csv").Skip(1).Select(s=>s.Split(',')).Where(f=>f[1]!="-1").Select(f=>string.Join(',',f.Take(4)));
            if(!actual.SequenceEqual(plan))throw new InvalidDataException("execution");
        }
        Console.WriteLine($"PASS {args[1]} {cases.Length} cases {plan.Length} balanced slots");
    }
}
