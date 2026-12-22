using System.Diagnostics;
using System.Reflection;
using System.Runtime;
using System.Runtime.InteropServices;

class Schedule
{
    static IEnumerable<string> Cases(){
        string C(string op,int n=4096,string layout="sheet",int demand=0,int batch=1,int history=0,string access="random",string mode="Direct")
            =>$"{op}/{n}/{layout}/{demand}/{batch}/{history}/{access}/{mode}";
        foreach(int n in new[]{1,16,64,256,1024,4096,16384,65536,262144}){
            yield return C("local",n,"near");
            if(n==4096||n==65536)yield return C("local",n);
        }
        foreach(var layout in new[]{"collision","line","column","clusters","two","cube","random","positive","negative","far","edges"})
            yield return C("local",4096,layout);
        foreach(int n in new[]{4096,65536}){
            foreach(int demand in new[]{1,10,100,1000,4096})yield return C("mix",n,demand:demand);
            foreach(var id in new[]{"terrain","alternate","scatter","stream","door","excavate","material","retain"})
                yield return C(id,n,demand:id=="material"?64:10,history:id=="retain"?32:0);
            foreach(int k in new[]{2,8,32,256,1024})yield return C("batch",n,batch:k);
            foreach(var id in new[]{"point","hit","mask","seam"})
                foreach(var access in new[]{"random","coherent"})yield return C(id,n,batch:0,access:access);
            yield return C("build",n,batch:0);
        }
        foreach(var op in new[]{"miss","class","copy","region","local","entries","short","empty","late","dense","gap"})
            yield return C(op,65536,batch:0);
        yield return C("voxel",1,batch:0);
        foreach(int extent in new[]{4096,1<<29})yield return C("extent",demand:extent,batch:0);
        foreach(var mode in new[]{"Direct","Clip","Coarse"})yield return C("retire",65536,mode:mode);
    }
    static (long calls,long sum,double ms,long bytes,int g0,int g1,int g2) Time(Func<int,long> f,int units,int minimum){
        int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2);
        long calls=0,sum=0,allocation=GC.GetAllocatedBytesForCurrentThread(),t=Stopwatch.GetTimestamp();
        do{sum+=f(units);calls++;}while(Stopwatch.GetElapsedTime(t).TotalMilliseconds<minimum);
        double ms=Stopwatch.GetElapsedTime(t).TotalMilliseconds;
        return(calls,sum,ms,GC.GetAllocatedBytesForCurrentThread()-allocation,GC.CollectionCount(0)-a,GC.CollectionCount(1)-b,GC.CollectionCount(2)-c);
    }
    static void Main(string[] args){
        var root=args[0];var dest=args[1];var ids=args.Skip(2).ToArray();
        int n=ids.Length;
        var entries=ids.Select(id=>Assembly.LoadFile(Path.GetFullPath($"{root}/{id}/bin/Release/net11.0/{id}.dll")).GetType("Work")!.GetMethod("Make")!.CreateDelegate<Func<string,Func<int,long>>>()).ToArray();
        var plan=new List<int[]>();
        for(int j=0;j<n;j++){
            var row=Enumerable.Range(0,n).Select(i=>(i+j)%n).ToArray();
            plan.Add(row);plan.Add(row.Reverse().ToArray());
        }
        foreach(int a in plan[0])foreach(int b in plan[0]){
            if(plan.Count(r=>r[b]==a)!=2||a!=b&&plan.Count(r=>Array.IndexOf(r,a)<Array.IndexOf(r,b))!=n)throw new Exception("schedule");
        }
        var specs=Cases().ToArray();
        if(specs.Distinct().Count()!=specs.Length)throw new Exception("duplicate");
        string[] schedule=specs.SelectMany(spec=>plan.SelectMany((r,i)=>r.Select((k,pos)=>$"{spec},{i},{pos},{ids[k]}"))).ToArray();
        if(args[1]=="check"){Console.WriteLine($"balanced {specs.Length} cases, {schedule.Length} slots");return;}
        File.WriteAllLines(dest+".plan",schedule);
        Console.WriteLine($"{RuntimeInformation.FrameworkDescription}, server {GCSettings.IsServerGC}, mode {GCSettings.LatencyMode}, CPU {Environment.ProcessorCount}");
        using(var file=new StreamWriter(dest+".csv")){
            file.WriteLine("case,round,pos,id,units,calls,sum,checksum,ms,ns,bytes,g0,g1,g2");
            foreach(string spec in specs){
                var fields=spec.Split('/');
                int units=fields[0] switch{
                    "entries" or "build" or "voxel"=>1,"empty" or "late"=>32,"retire"=>2,
                    _=>int.Parse(fields[4]) switch{0=>4096,1=>128,<=32=>16,_=>2}
                };
                var methods=entries.Select(make=>make(spec)).ToArray();
                long checksum=methods[0](units);
                void Record(int i,int round,int pos){
                    var w=Time(methods[i],units,round<0?30:20);
                    if(w.sum!=checksum*w.calls)throw new InvalidDataException(spec+" "+ids[i]);
                    long count=w.calls*units;
                    file.WriteLine($"{spec},{round},{pos},{ids[i]},{units},{w.calls},{w.sum},{checksum},{w.ms},{w.ms*1e6/count},{(double)w.bytes/count},{w.g0},{w.g1},{w.g2}");
                }
                for(int i=0;i<n;i++)Record(i,-1,i);
                for(int i=0;i<plan.Count;i++)for(int j=0;j<n;j++)Record(plan[i][j],i,j);
                file.Flush();
            }
        }
        var actual=File.ReadLines(dest+".csv").Skip(1).Select(s=>s.Split(',')).Where(f=>f[1]!="-1").Select(f=>string.Join(',',f.Take(4)));
        if(!actual.SequenceEqual(schedule))throw new InvalidDataException("execution");
        Console.WriteLine($"PASS {schedule.Length} slots and {specs.Length*n} warmups");
    }
}
