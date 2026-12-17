global using SpatialLab;




global using System.Diagnostics;
global using System.Numerics;
global using System.Text.Json;
using System.Runtime;

namespace Baseline;

static partial class Program
{
    static readonly Process Host=Process.GetCurrentProcess();
    static readonly JsonSerializerOptions Json=new(){IncludeFields=true};
    static StreamWriter output=null!;
    static int worker;
    static long sink;
    static void Check(bool ok,string key){if(!ok)throw new InvalidDataException(key);}
    static void Log(object data)=>output.WriteLine(JsonSerializer.Serialize(data,Json));
    static long Now()=>Stopwatch.GetTimestamp();
    static long Bytes()=>GC.GetAllocatedBytesForCurrentThread();
    static long Loh()=>GC.GetGCMemoryInfo().GenerationInfo[3].SizeAfterBytes;
    sealed record Job(string Case,string Model,string Op,int N,Func<long> Action,Action? Reset=null);
    static readonly List<Job> jobs=[];
    static void Add(string scene,string model,string op,int n,Func<long> action,Action? reset=null)=>
        jobs.Add(new(scene,model,op,n,action,reset));
    static void Main(string[] args)
    {
        worker=int.Parse(args[1]);
        using var file=new StreamWriter(new FileStream(args[2],FileMode.CreateNew)){AutoFlush=true};
        output=file;
        Log(new{kind="host",family=args[0],worker,Stopwatch.Frequency,Environment.Version,
            Environment.ProcessId,GCSettings.IsServerGC,GCSettings.LatencyMode,settings=GC.GetConfigurationVariables()});
        switch(args[0])
        {
            case "core":MathCases();Queries();break;
            case "edits":Edits();break;
            case "objects":Objects();break;
            case "environment":EnvironmentCases();break;
            case "terrain":Terrain();break;
            case "exterior":Exterior();break;
            case "memory":Memory();break;
            case "retention":Retention();break;
            case "diagnostics":Diagnostics();break;
            case "accumulation":Accumulation();break;
            default:throw new ArgumentException();
        }
        for(int w=-1;w<5;w++)
        for(int slot=0;slot<jobs.Count;slot++)
        {
            int i=((w%2==0?slot:jobs.Count-1-slot)+(worker-1)*Math.Max(1,jobs.Count/3)+w+1)%jobs.Count;
            var j=jobs[i];
            if(w<0)
            {
                j.Reset?.Invoke();
                long t=Now(),result=j.Action(),cold=Now()-t;
                sink^=result;
                for(int k=0;k<2;k++){j.Reset?.Invoke();sink^=j.Action();}
                Window(j,w,slot,10,cold);
            }
            else Window(j,w,slot,15,0);
        }
        Log(new{kind="end",sink,Host.PeakWorkingSet64,cpu=Host.TotalProcessorTime.TotalMilliseconds,allocated=GC.GetTotalAllocatedBytes()});
    }
    static void Window(Job j,int w,int slot,int ms,long cold)
    {
        var cpu=Host.TotalProcessorTime;
        int a=GC.CollectionCount(0),b=GC.CollectionCount(1),c=GC.CollectionCount(2),calls=0;
        var pause=GC.GetTotalPauseDuration();
        long ticks=0,bytes=0,value=0,limit=Stopwatch.Frequency*ms/1000;
        // Separate reset costs only where a named isolated phase requires a fresh input.
        if(j.Reset==null)
        {
            long alloc=Bytes(),t=Now();
            do{value+=j.Action();calls++;}while(Now()-t<limit);
            ticks=Now()-t;bytes=Bytes()-alloc;
        }
        else do
        {
            j.Reset();
            long alloc=Bytes(),t=Now();
            value+=j.Action();
            ticks+=Now()-t;bytes+=Bytes()-alloc;calls++;
        }while(ticks<limit);
        var cpuMs=(Host.TotalProcessorTime-cpu).TotalMilliseconds;
        sink^=value;
        Log(new{kind="timing",j.Case,j.Model,j.Op,j.N,w,slot,calls,ticks,cold,bytes,value,cpuMs,
            reset=j.Reset!=null,g0=GC.CollectionCount(0)-a,g1=GC.CollectionCount(1)-b,g2=GC.CollectionCount(2)-c,
            pauseMs=(GC.GetTotalPauseDuration()-pause).TotalMilliseconds,loh=Loh()});
    }
}
